using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central singleton API for the CardGame UI Framework.
/// All UI interactions go through this class.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Layer References")]
    [SerializeField] private Canvas _worldCanvas;
    [SerializeField] private Canvas _hudCanvas;
    [SerializeField] private Canvas _popupCanvas;
    [SerializeField] private Canvas _tooltipCanvas;

    [Header("Prefab Registry")]
    [SerializeField] private UIPrefabRegistry _prefabRegistry;

    // Sub-systems
    private PopupSystem _popupSystem;
    private HUDSystem _hudSystem;
    private WorldUISystem _worldUISystem;
    // private TooltipSystem _tooltipSystem;

    // Lifecycle 

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Bootstrap();
    }

    private void Bootstrap()
    {
        _popupSystem = new PopupSystem(_popupCanvas, _prefabRegistry);
        _hudSystem = new HUDSystem(_hudCanvas, _prefabRegistry);
        _worldUISystem = new WorldUISystem(_worldCanvas, _prefabRegistry);
        // _tooltipSystem = new TooltipSystem(_tooltipCanvas, _prefabRegistry);
    }

    private void Update()
    {
        // _tooltipSystem?.Tick();
    }

    // Popup API

    /// <summary>Show a simple message dialog.</summary>
    public static void ShowAlert(string title, string message, Action onConfirm = null)
        => Instance._popupSystem.ShowAlert(title, message, onConfirm);

    /// <summary>Show a yes/no confirmation dialog.</summary>
    public static void ShowConfirm(string title, string message,
        Action onConfirm, Action onCancel = null)
        => Instance._popupSystem.ShowConfirm(title, message, onConfirm, onCancel);

    /// <summary>Show a card detail popup for a specific card.</summary>
    public static void ShowCardDetail(CardData card, Action<CardData> onPlay = null)
        => Instance._popupSystem.ShowCardDetail(card, onPlay);

    /// <summary>Show a custom popup by key. Returned handle lets you pass data and close it.</summary>
    public static PopupHandle ShowPopup(string popupKey, object data = null)
        => Instance._popupSystem.Show(popupKey, data);

    /// <summary>Close the topmost popup.</summary>
    public static void CloseTopPopup()
        => Instance._popupSystem.CloseTop();

    /// <summary>Close all open popups.</summary>
    public static void CloseAllPopups()
        => Instance._popupSystem.CloseAll();

    // HUD API

    /// <summary>Update the player's mana crystals.</summary>
    public static void SetMana(int current, int max)
        => Instance._hudSystem.SetMana(current, max);

    /// <summary>Update the player's life total.</summary>
    public static void SetHealth(int current, int max, bool isPlayer = true)
        => Instance._hudSystem.SetHealth(current, max, isPlayer);

    /// <summary>Update card counts (hand / deck / graveyard).</summary>
    public static void SetCardCounts(int hand, int deck, int graveyard)
        => Instance._hudSystem.SetCardCounts(hand, deck, graveyard);

    /// <summary>Show/hide the end-turn button and register a callback.</summary>
    public static void SetEndTurnButton(bool active, Action onClick = null)
        => Instance._hudSystem.SetEndTurnButton(active, onClick);

    /// <summary>Push a status message to the turn/phase banner.</summary>
    public static void ShowStatusBanner(string message, float duration = 2f)
        => Instance._hudSystem.ShowStatusBanner(message, duration);

    /// <summary>Show/hide the entire HUD.</summary>
    public static void SetHUDVisible(bool visible)
        => Instance._hudSystem.SetVisible(visible);

    /// <summary>Get a HUD widget by key for direct manipulation.</summary>
    public static T GetHUDWidget<T>(string key) where T : HUDWidget
        => Instance._hudSystem.GetWidget<T>(key);

    // World-space UI API

    /// <summary>Attach a world-space UI panel to a GameObject (e.g. card stat overlay).</summary>
    public static WorldUIHandle AttachWorldUI(string prefabKey, GameObject target,
        Vector3 offset = default, object data = null)
        => Instance._worldUISystem.Attach(prefabKey, target, offset, data);

    /// <summary>Spawn a floating world-space label at a world position (e.g. damage numbers).</summary>
    public static void SpawnFloatingLabel(string text, Vector3 worldPos,
        FloatingLabelStyle style = FloatingLabelStyle.Damage)
        => Instance._worldUISystem.SpawnFloatingLabel(text, worldPos, style);

    /// <summary>Show a targeting arrow / highlight ring on a game object.</summary>
    public static WorldUIHandle ShowTargetIndicator(GameObject target,
        TargetIndicatorStyle style = TargetIndicatorStyle.Default)
        => Instance._worldUISystem.ShowTargetIndicator(target, style);

    /// <summary>Remove all world UI attached to a specific GameObject.</summary>
    public static void DetachWorldUI(GameObject target)
        => Instance._worldUISystem.DetachAll(target);

    // // Tooltip API

    // /// <summary>Register a UI element as a tooltip trigger.</summary>
    // public static void RegisterTooltip(RectTransform target, TooltipData data)
    //     => Instance._tooltipSystem.Register(target, data);

    // /// <summary>Unregister a tooltip trigger.</summary>
    // public static void UnregisterTooltip(RectTransform target)
    //     => Instance._tooltipSystem.Unregister(target);

    // /// <summary>Force-show a tooltip at a specific screen position.</summary>
    // public static void ShowTooltip(TooltipData data, Vector2 screenPos)
    //     => Instance._tooltipSystem.ShowAt(data, screenPos);

    // /// <summary>Hide the active tooltip.</summary>
    // public static void HideTooltip()
    //     => Instance._tooltipSystem.Hide();
}