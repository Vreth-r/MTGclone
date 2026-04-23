using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages a stack of modal popup panels.
/// Handles blocker dimming, animation hooks, and data injection.
/// </summary>
public class PopupSystem
{
    private readonly Canvas _canvas;
    private readonly UIPrefabRegistry _registry;
    private readonly Stack<PopupHandle> _stack = new();

    private GameObject _blockerInstance;

    public PopupSystem(Canvas canvas, UIPrefabRegistry registry)
    {
        _canvas = canvas;
        _registry = registry;
    }

    // Public Methods

    public PopupHandle Show(string key, object data = null)
    {
        if (!_registry.TryGet(key, out var prefab))
        {
            Debug.LogError($"[PopupSystem] Unknown popup key: {key}");
            return null;
        }

        EnsureBlocker();

        var go = UnityEngine.Object.Instantiate(prefab, _canvas.transform);
        go.transform.SetAsLastSibling();

        var view = go.GetComponent<IPopupView>();
        view?.OnOpen(data);

        var handle = new PopupHandle(key, go, this);
        _stack.Push(handle);

        UpdateBlocker();
        return handle;
    }

    public void ShowAlert(string title, string message, Action onConfirm)
    {
        var handle = Show(PopupKeys.Alert);
        if (handle?.View is AlertPopupView alert)
            alert.Populate(title, message, () => { onConfirm?.Invoke(); handle.Close(); });
    }

    public void ShowConfirm(string title, string message, Action onConfirm, Action onCancel)
    {
        var handle = Show(PopupKeys.Confirm);
        if (handle?.View is ConfirmPopupView confirm)
            confirm.Populate(title, message,
                () => { onConfirm?.Invoke(); handle.Close(); },
                () => { onCancel?.Invoke(); handle.Close(); });
    }

    public void ShowCardDetail(CardData card, Action<CardData> onPlay)
    {
        var handle = Show(PopupKeys.CardDetail, card);
        if (handle?.View is CardDetailPopupView detail)
            detail.Populate(card, () => { onPlay?.Invoke(card); handle.Close(); });
    }

    public void CloseTop()
    {
        if (_stack.Count == 0) return;
        var handle = _stack.Pop();
        handle.DestroyInternal();
        UpdateBlocker();
    }

    public void CloseAll()
    {
        while (_stack.Count > 0)
        {
            var h = _stack.Pop();
            h.DestroyInternal();
        }
        UpdateBlocker();
    }

    internal void RemoveFromStack(PopupHandle handle)
    {
        // Rebuild stack without the removed handle (order-preserving removal)
        var tmp = new List<PopupHandle>(_stack);
        tmp.Remove(handle);
        _stack.Clear();
        for (int i = tmp.Count - 1; i >= 0; i--)
            _stack.Push(tmp[i]);
        UpdateBlocker();
    }

    // Private Helpers

    private void EnsureBlocker()
    {
        if (_blockerInstance != null) return;

        _blockerInstance = new GameObject("Blocker", typeof(RectTransform), typeof(Image), typeof(Button));
        _blockerInstance.transform.SetParent(_canvas.transform, false);

        var rt = _blockerInstance.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = _blockerInstance.GetComponent<Image>();
        img.color = new Color(0, 0, 0, 0.55f);

        var btn = _blockerInstance.GetComponent<Button>();
        btn.onClick.AddListener(CloseTop);
    }

    private void UpdateBlocker()
    {
        if (_blockerInstance == null) return;

        bool hasPopups = _stack.Count > 0;
        _blockerInstance.SetActive(hasPopups);

        if (hasPopups)
        {
            // Keep blocker just below the topmost popup
            _blockerInstance.transform.SetSiblingIndex(
                _stack.Peek().GameObject.transform.GetSiblingIndex() - 1);
        }
    }
}

// Popup Handle

/// <summary>
/// Returned when a popup is shown. Use to pass data, listen for close, or force-close.
/// </summary>
public class PopupHandle
{
    public string Key { get; }
    public GameObject GameObject { get; }
    public IPopupView View => GameObject?.GetComponent<IPopupView>();

    private readonly PopupSystem _system;
    private bool _closed;

    public event Action<PopupResult> OnClosed;

    internal PopupHandle(string key, GameObject go, PopupSystem system)
    {
        Key = key;
        GameObject = go;
        _system = system;
    }

    public void Close(PopupResult result = PopupResult.Closed)
    {
        if (_closed) return;
        _closed = true;
        View?.OnClose();
        _system.RemoveFromStack(this);
        DestroyInternal();
        OnClosed?.Invoke(result);
    }

    internal void DestroyInternal()
    {
        if (GameObject != null)
            UnityEngine.Object.Destroy(GameObject);
    }
}

// Popup View Interface

public interface IPopupView
{
    void OnOpen(object data);
    void OnClose();
}

// Base Popup View

/// <summary>Base class for all popup MonoBehaviours. Override OnPopupOpen/Close.</summary>
[RequireComponent(typeof(CanvasGroup))]
public abstract class BasePopupView : MonoBehaviour, IPopupView
{
    private CanvasGroup _group;

    protected virtual void Awake()
    {
        _group = GetComponent<CanvasGroup>();
    }

    public void OnOpen(object data)
    {
        gameObject.SetActive(true);
        OnPopupOpen(data);
        PlayOpenAnimation();
    }

    public void OnClose()
    {
        OnPopupClose();
    }

    protected abstract void OnPopupOpen(object data);
    protected virtual void OnPopupClose() { }

    private void PlayOpenAnimation()
    {
        if (_group == null) return;
        _group.alpha = 0;
        // Lightweight tween via coroutine — no extra dependency required
        StartCoroutine(FadeIn());
    }

    private System.Collections.IEnumerator FadeIn()
    {
        float t = 0;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.15f;
            _group.alpha = Mathf.SmoothStep(0, 1, t);
            yield return null;
        }
        _group.alpha = 1;
    }
}

// Concrete Popup Views

public class AlertPopupView : BasePopupView
{
    [SerializeField] private TMPro.TextMeshProUGUI _titleText;
    [SerializeField] private TMPro.TextMeshProUGUI _bodyText;
    [SerializeField] private Button _confirmButton;

    protected override void OnPopupOpen(object data) { }

    public void Populate(string title, string body, Action onConfirm)
    {
        if (_titleText) _titleText.text = title;
        if (_bodyText) _bodyText.text = body;
        if (_confirmButton)
        {
            _confirmButton.onClick.RemoveAllListeners();
            _confirmButton.onClick.AddListener(() => onConfirm?.Invoke());
        }
    }
}

public class ConfirmPopupView : BasePopupView
{
    [SerializeField] private TMPro.TextMeshProUGUI _titleText;
    [SerializeField] private TMPro.TextMeshProUGUI _bodyText;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;

    protected override void OnPopupOpen(object data) { }

    public void Populate(string title, string body, Action onConfirm, Action onCancel)
    {
        if (_titleText) _titleText.text = title;
        if (_bodyText) _bodyText.text = body;

        _confirmButton.onClick.RemoveAllListeners();
        _confirmButton.onClick.AddListener(() => onConfirm?.Invoke());

        _cancelButton.onClick.RemoveAllListeners();
        _cancelButton.onClick.AddListener(() => onCancel?.Invoke());
    }
}

public class CardDetailPopupView : BasePopupView
{
    [SerializeField] private TMPro.TextMeshProUGUI _nameText;
    [SerializeField] private TMPro.TextMeshProUGUI _descriptionText;
    [SerializeField] private TMPro.TextMeshProUGUI _statsText;
    [SerializeField] private Image _cardArt;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _closeButton;

    protected override void OnPopupOpen(object data)
    {
        if (data is CardData card) Populate(card, null);
    }

    public void Populate(CardData card, Action onPlay)
    {
        if (_nameText) _nameText.text = card.Name;
        if (_descriptionText) _descriptionText.text = card.Description;
        if (_statsText) _statsText.text = $"{card.Power} / {card.Toughness}  ({card.ManaCost} mana)";
        if (_cardArt && card.Art) _cardArt.sprite = card.Art;

        if (_playButton)
        {
            _playButton.gameObject.SetActive(onPlay != null);
            _playButton.onClick.RemoveAllListeners();
            _playButton.onClick.AddListener(() => onPlay?.Invoke());
        }

        if (_closeButton)
        {
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(() => UIManager.CloseTopPopup());
        }
    }
}