using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages world-space UI panels that track 3D GameObjects.
/// Handles floating damage numbers, card stat overlays, and target indicators.
/// </summary>
public class WorldUISystem
{
    private readonly Canvas _worldCanvas;
    private readonly UIPrefabRegistry _registry;

    // Track all world UI handles per target
    private readonly Dictionary<GameObject, List<WorldUIHandle>> _attached
        = new Dictionary<GameObject, List<WorldUIHandle>>();

    // Floating label pool
    private readonly Queue<FloatingLabel> _labelPool = new();
    private const int PoolSize = 20;
    private Transform _labelPoolParent;

    public WorldUISystem(Canvas worldCanvas, UIPrefabRegistry registry)
    {
        _worldCanvas = worldCanvas;
        _registry = registry;
        InitLabelPool();
    }

    // Attach Panel to GameObject

    public WorldUIHandle Attach(string prefabKey, GameObject target,
        Vector3 offset, object data)
    {
        if (!_registry.TryGet(prefabKey, out var prefab))
        {
            Debug.LogError($"[WorldUISystem] Unknown world UI key: {prefabKey}");
            return null;
        }

        var go = UnityEngine.Object.Instantiate(prefab, _worldCanvas.transform);
        var view = go.GetComponent<WorldUIView>();
        view?.Initialize(target, offset, data);

        var handle = new WorldUIHandle(prefabKey, go, target, this);

        if (!_attached.TryGetValue(target, out var list))
        {
            list = new List<WorldUIHandle>();
            _attached[target] = list;
        }
        list.Add(handle);

        return handle;
    }

    // Floating Labels

    public void SpawnFloatingLabel(string text, Vector3 worldPos,
        FloatingLabelStyle style)
    {
        if (_worldCanvas == null) return;

        var label = GetPooledLabel();
        label.gameObject.SetActive(true);
        label.Play(text, worldPos, style, _worldCanvas);
    }

    // Target Indicators

    public WorldUIHandle ShowTargetIndicator(GameObject target,
        TargetIndicatorStyle style)
    {
        var handle = Attach(WorldUIKeys.TargetRing, target, Vector3.zero, style);
        if (handle?.View is TargetIndicatorView indicator)
            indicator.SetStyle(style);
        return handle;
    }

    // Detach

    public void DetachAll(GameObject target)
    {
        if (!_attached.TryGetValue(target, out var list)) return;
        foreach (var h in list)
            h.DestroyInternal();
        _attached.Remove(target);
    }

    internal void RemoveHandle(WorldUIHandle handle)
    {
        if (_attached.TryGetValue(handle.Target, out var list))
            list.Remove(handle);
    }

    // Label Pool

    private void InitLabelPool()
    {
        if (_worldCanvas == null) return;

        var poolGO = new GameObject("_FloatingLabelPool");
        poolGO.transform.SetParent(_worldCanvas.transform, false);
        poolGO.SetActive(false);
        _labelPoolParent = poolGO.transform;

        for (int i = 0; i < PoolSize; i++)
        {
            var lbl = CreateLabelInstance();
            _labelPool.Enqueue(lbl);
        }
    }

    private FloatingLabel GetPooledLabel()
    {
        if (_labelPool.Count > 0) return _labelPool.Dequeue();
        return CreateLabelInstance();
    }

    internal void ReturnLabel(FloatingLabel label)
    {
        label.gameObject.SetActive(false);
        label.transform.SetParent(_labelPoolParent, false);
        _labelPool.Enqueue(label);
    }

    private FloatingLabel CreateLabelInstance()
    {
        var go = new GameObject("FloatingLabel", typeof(RectTransform),
                                   typeof(TMPro.TextMeshProUGUI), typeof(FloatingLabel));
        go.transform.SetParent(_labelPoolParent, false);
        go.SetActive(false);
        return go.GetComponent<FloatingLabel>();
    }
}

// World UI Handle

public class WorldUIHandle
{
    public string Key { get; }
    public GameObject GameObject { get; }
    public GameObject Target { get; }
    public WorldUIView View => GameObject?.GetComponent<WorldUIView>();

    private readonly WorldUISystem _system;

    internal WorldUIHandle(string key, GameObject go, GameObject target, WorldUISystem system)
    {
        Key = key;
        GameObject = go;
        Target = target;
        _system = system;
    }

    public void Detach()
    {
        _system.RemoveHandle(this);
        DestroyInternal();
    }

    internal void DestroyInternal()
    {
        if (GameObject != null)
            UnityEngine.Object.Destroy(GameObject);
    }
}

// World UI View Base

/// <summary>
/// Base for all world-space UI panels. Handles billboard tracking of a target.
/// </summary>
public abstract class WorldUIView : MonoBehaviour
{
    protected GameObject _target;
    protected Vector3 _offset;

    private Camera _cam;
    private Canvas _canvas;

    public virtual void Initialize(GameObject target, Vector3 offset, object data)
    {
        _target = target;
        _offset = offset;
        _cam = Camera.main;
        _canvas = GetComponentInParent<Canvas>();
        OnInit(data);
    }

    protected abstract void OnInit(object data);

    protected virtual void LateUpdate()
    {
        if (_target == null || _cam == null || _canvas == null) return;

        var worldPos = _target.transform.position + _offset;
        var screenPos = _cam.WorldToScreenPoint(worldPos);

        if (screenPos.z < 0)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        // Convert to canvas-local space
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas.transform as RectTransform,
            screenPos,
            _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _cam,
            out var localPoint);

        (transform as RectTransform).anchoredPosition = localPoint;
    }
}

// Target Indicator View

public class TargetIndicatorView : WorldUIView
{
    [SerializeField] private Image _ring;

    private static readonly Color ValidColor = new Color(0.2f, 1f, 0.3f, 0.8f);
    private static readonly Color InvalidColor = new Color(1f, 0.2f, 0.2f, 0.8f);
    private static readonly Color SelectColor = Color.yellow;
    private static readonly Color HoverColor = Color.white;

    protected override void OnInit(object data)
    {
        if (data is TargetIndicatorStyle style)
            SetStyle(style);
    }

    public void SetStyle(TargetIndicatorStyle style)
    {
        if (_ring == null) return;
        _ring.color = style switch
        {
            TargetIndicatorStyle.ValidTarget => ValidColor,
            TargetIndicatorStyle.InvalidTarget => InvalidColor,
            TargetIndicatorStyle.Selected => SelectColor,
            TargetIndicatorStyle.Hover => HoverColor,
            _ => Color.white
        };
    }
}

// Floating Label

/// <summary>Animates a text label floating up from a world position.</summary>
[RequireComponent(typeof(TMPro.TextMeshProUGUI))]
public class FloatingLabel : MonoBehaviour
{
    private TMPro.TextMeshProUGUI _text;
    private WorldUISystem _system;
    private Coroutine _routine;

    private void Awake() => _text = GetComponent<TMPro.TextMeshProUGUI>();

    public void Play(string message, Vector3 worldPos, FloatingLabelStyle style, Canvas canvas)
    {
        // Convert world → screen → canvas local
        var cam = Camera.main;
        if (cam == null) return;

        var screenPos = cam.WorldToScreenPoint(worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.transform as RectTransform, screenPos,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam,
            out var localPos);

        var rt = transform as RectTransform;
        rt.SetParent(canvas.transform, false);
        rt.anchoredPosition = localPos;

        ApplyStyle(style);
        _text.text = message;

        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(AnimateFloat());
    }

    private void ApplyStyle(FloatingLabelStyle style)
    {
        if (_text == null) return;
        (_text.color, _text.fontSize) = style switch
        {
            FloatingLabelStyle.Damage => (new Color(1f, 0.25f, 0.25f), 36f),
            FloatingLabelStyle.Heal => (new Color(0.3f, 1f, 0.4f), 32f),
            FloatingLabelStyle.Critical => (new Color(1f, 0.85f, 0f), 48f),
            FloatingLabelStyle.Miss => (Color.gray, 28f),
            FloatingLabelStyle.Mana => (new Color(0.4f, 0.6f, 1f), 30f),
            FloatingLabelStyle.Gold => (new Color(1f, 0.8f, 0.1f), 30f),
            FloatingLabelStyle.Status => (Color.white, 26f),
            _ => (Color.white, 30f)
        };
    }

    private IEnumerator AnimateFloat()
    {
        var startPos = (transform as RectTransform).anchoredPosition;
        float t = 0;

        while (t < 1f)
        {
            t += Time.deltaTime / 1.2f;

            // Arc: rise then slow
            float eased = 1 - Mathf.Pow(1 - t, 3);
            (transform as RectTransform).anchoredPosition =
                startPos + Vector2.up * (eased * 80f);

            // Fade out in last 40%
            if (_text)
                _text.alpha = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);

            yield return null;
        }

        // Return to pool via system — if system reference not set, just disable
        gameObject.SetActive(false);
    }
}

// Card Stats World View (example)

public class CardStatsWorldView : WorldUIView
{
    [SerializeField] private TMPro.TextMeshProUGUI _attackText;
    [SerializeField] private TMPro.TextMeshProUGUI _healthText;
    [SerializeField] private TMPro.TextMeshProUGUI _nameText;

    protected override void OnInit(object data)
    {
        if (data is CardData card) SetCard(card);
    }

    public void SetCard(CardData card)
    {
        if (_attackText) _attackText.text = card.Power.ToString();
        if (_healthText) _healthText.text = card.Toughness.ToString();
        if (_nameText) _nameText.text = card.Name;
    }

    public void SetAttack(int v) { if (_attackText) _attackText.text = v.ToString(); }
    public void SetHealth(int v) { if (_healthText) _healthText.text = v.ToString(); }
}