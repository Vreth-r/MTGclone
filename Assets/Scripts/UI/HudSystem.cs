using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the game overlay HUD (mana, health, card counts, end-turn button, banners).
/// Widgets are registered on the canvas and queried by key.
/// </summary>
public class HUDSystem
{
    private readonly Canvas _canvas;
    private readonly UIPrefabRegistry _registry;
    private readonly Dictionary<string, HUDWidget> _widgets = new();

    private ManaWidget _mana;
    private HealthWidget _playerHealth;
    private HealthWidget _opponentHealth;
    private CardCountWidget _cardCounts;
    private EndTurnWidget _endTurn;
    private StatusBannerWidget _banner;

    private bool _visible = true;

    public HUDSystem(Canvas canvas, UIPrefabRegistry registry)
    {
        _canvas = canvas;
        _registry = registry;
        SpawnDefaultWidgets();
    }

    // Widget Spawning

    private void SpawnDefaultWidgets()
    {
        _mana = SpawnWidget<ManaWidget>(HUDKeys.ManaBar);
        _playerHealth = SpawnWidget<HealthWidget>(HUDKeys.PlayerLife);
        _opponentHealth = SpawnWidget<HealthWidget>(HUDKeys.OpponentLife);
        _cardCounts = SpawnWidget<CardCountWidget>(HUDKeys.HandCount);
        _endTurn = SpawnWidget<EndTurnWidget>(HUDKeys.EndTurnButton);
        _banner = SpawnWidget<StatusBannerWidget>(HUDKeys.TurnBanner);
    }

    private T SpawnWidget<T>(string key) where T : HUDWidget
    {
        if (!_registry.TryGet(key, out var prefab))
        {
            Debug.LogWarning($"[HUDSystem] No prefab for widget key: {key}");
            return null;
        }

        var go = UnityEngine.Object.Instantiate(prefab, _canvas.transform);
        var widget = go.GetComponent<T>();

        if (widget == null)
        {
            Debug.LogError($"[HUDSystem] Prefab '{key}' missing component {typeof(T).Name}");
            return null;
        }

        _widgets[key] = widget;
        return widget;
    }

    // Public API

    public void SetMana(int current, int max)
        => _mana?.SetMana(current, max);

    public void SetHealth(int current, int max, bool isPlayer)
    {
        var widget = isPlayer ? _playerHealth : _opponentHealth;
        widget?.SetHealth(current, max);
    }

    public void SetCardCounts(int hand, int deck, int graveyard)
        => _cardCounts?.SetCounts(hand, deck, graveyard);

    public void SetEndTurnButton(bool active, Action onClick)
        => _endTurn?.Configure(active, onClick);

    public void ShowStatusBanner(string message, float duration)
        => _banner?.Show(message, duration);

    public void SetVisible(bool visible)
    {
        _visible = visible;
        if (_canvas != null)
            _canvas.gameObject.SetActive(visible);
    }

    public T GetWidget<T>(string key) where T : HUDWidget
    {
        if (_widgets.TryGetValue(key, out var w) && w is T typed) return typed;
        return null;
    }
}

// HUD Widget Base

/// <summary>Base class for all HUD widgets. Attach to the root of each HUD prefab.</summary>
public abstract class HUDWidget : MonoBehaviour
{
    public virtual void Show() => gameObject.SetActive(true);
    public virtual void Hide() => gameObject.SetActive(false);
}

// Mana Widget

public class ManaWidget : HUDWidget
{
    [SerializeField] private TMPro.TextMeshProUGUI _label;
    [SerializeField] private Image _fillBar;
    [SerializeField] private Transform _crystalParent;

    // Crystal objects (optional pooled display)
    private readonly List<GameObject> _crystals = new();

    public void SetMana(int current, int max)
    {
        if (_label) _label.text = $"{current} / {max}";
        if (_fillBar) _fillBar.fillAmount = max > 0 ? (float)current / max : 0;
        RefreshCrystals(current, max);
    }

    private void RefreshCrystals(int current, int max)
    {
        if (_crystalParent == null) return;

        // Adjust pool size
        while (_crystals.Count < max)
        {
            var c = new GameObject($"Crystal_{_crystals.Count}", typeof(RectTransform), typeof(Image));
            c.transform.SetParent(_crystalParent, false);
            _crystals.Add(c);
        }

        for (int i = 0; i < _crystals.Count; i++)
        {
            _crystals[i].SetActive(i < max);
            var img = _crystals[i].GetComponent<Image>();
            if (img) img.color = i < current ? Color.cyan : new Color(0.2f, 0.2f, 0.4f);
        }
    }
}

// Health Widget

public class HealthWidget : HUDWidget
{
    [SerializeField] private TMPro.TextMeshProUGUI _label;
    [SerializeField] private Image _fillBar;
    [SerializeField] private Image _damageBar; // Trails behind for damage flash

    private int _currentMax = 1;
    private float _displayFill;

    private Coroutine _damageRoutine;

    public void SetHealth(int current, int max)
    {
        _currentMax = max;
        float target = max > 0 ? (float)current / max : 0;

        if (_label) _label.text = $"{current}";
        if (_fillBar) _fillBar.fillAmount = target;

        if (_damageBar != null && target < _displayFill)
        {
            if (_damageRoutine != null) StopCoroutine(_damageRoutine);
            _damageRoutine = StartCoroutine(AnimateDamageBar(_damageBar.fillAmount, target));
        }

        _displayFill = target;
    }

    private IEnumerator AnimateDamageBar(float from, float to)
    {
        yield return new WaitForSeconds(0.3f);
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.4f;
            _damageBar.fillAmount = Mathf.Lerp(from, to, t);
            yield return null;
        }
        _damageBar.fillAmount = to;
    }
}

// Card Count Widget

public class CardCountWidget : HUDWidget
{
    [SerializeField] private TMPro.TextMeshProUGUI _handLabel;
    [SerializeField] private TMPro.TextMeshProUGUI _deckLabel;
    [SerializeField] private TMPro.TextMeshProUGUI _graveyardLabel;

    public void SetCounts(int hand, int deck, int graveyard)
    {
        if (_handLabel) _handLabel.text = hand.ToString();
        if (_deckLabel) _deckLabel.text = deck.ToString();
        if (_graveyardLabel) _graveyardLabel.text = graveyard.ToString();
    }
}

// End Turn Widget

public class EndTurnWidget : HUDWidget
{
    [SerializeField] private Button _button;
    [SerializeField] private TMPro.TextMeshProUGUI _label;

    public void Configure(bool active, Action onClick)
    {
        if (_button == null) return;

        _button.interactable = active;
        if (_label) _label.text = active ? "End Turn" : "Waiting...";

        _button.onClick.RemoveAllListeners();
        if (onClick != null)
            _button.onClick.AddListener(() => onClick());
    }
}

// Status Banner Widget

public class StatusBannerWidget : HUDWidget
{
    [SerializeField] private TMPro.TextMeshProUGUI _text;
    [SerializeField] private CanvasGroup _group;

    private Coroutine _routine;

    public void Show(string message, float duration)
    {
        if (_text) _text.text = message;
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(ShowRoutine(duration));
    }

    private IEnumerator ShowRoutine(float duration)
    {
        gameObject.SetActive(true);

        // Fade in
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.2f;
            if (_group) _group.alpha = Mathf.SmoothStep(0, 1, t);
            yield return null;
        }

        yield return new WaitForSeconds(duration);

        // Fade out
        t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.25f;
            if (_group) _group.alpha = Mathf.SmoothStep(1, 0, t);
            yield return null;
        }

        gameObject.SetActive(false);
    }
}