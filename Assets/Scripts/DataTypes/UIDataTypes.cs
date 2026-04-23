using System;
using UnityEngine;

// Placeholder Card Data

[Serializable]
public class CardData
{
    public string Id;
    public string Name;
    public string Description;
    public int ManaCost;
    public int Power;
    public int Toughness;
    public Sprite Art;
    public CardType Type;
    public CardRarity Rarity;
    public string[] Keywords;
}

public enum CardType { Creature, Spell, Artifact, Land }
public enum CardRarity { Common, Uncommon, Rare, Mythic }

// Tooltip

[Serializable]
public class TooltipData
{
    public string Title;
    public string Body;
    public Sprite Icon;
    public TooltipStyle Style;
    public string[] Keywords;

    public TooltipData(string title, string body,
        Sprite icon = null, TooltipStyle style = TooltipStyle.Default)
    {
        Title = title;
        Body = body;
        Icon = icon;
        Style = style;
        Keywords = Array.Empty<string>();
    }
}

public enum TooltipStyle { Default, Card, Keyword, Damage }

// Floating Labels

public enum FloatingLabelStyle
{
    Damage,
    Heal,
    Mana,
    Gold,
    Miss,
    Critical,
    Status
}

// Target Indicators 

public enum TargetIndicatorStyle
{
    Default,
    ValidTarget,
    InvalidTarget,
    Selected,
    Hover
}

// Status Banner

public enum BannerPriority { Low, Normal, High, Critical }

[Serializable]
public class BannerData
{
    public string Message;
    public float Duration = 2f;
    public BannerPriority Priority = BannerPriority.Normal;
    public Color OverrideColor = Color.clear; // clear = use style default
}

// Popup Result

public enum PopupResult { Confirmed, Cancelled, Closed }

// HUD Widget Key Constants 

public static class HUDKeys
{
    public const string ManaBar = "mana_bar";
    public const string PlayerLife = "player_life";
    public const string OpponentLife = "opponent_life";
    public const string HandCount = "hand_count";
    public const string DeckCount = "deck_count";
    public const string GraveyardCount = "graveyard_count";
    public const string TurnBanner = "turn_banner";
    public const string EndTurnButton = "end_turn_button";
    public const string Timer = "timer";
}

// Popup Key Constants

public static class PopupKeys
{
    public const string Alert = "popup_alert";
    public const string Confirm = "popup_confirm";
    public const string CardDetail = "popup_card_detail";
    public const string DeckViewer = "popup_deck_viewer";
    public const string Settings = "popup_settings";
    public const string EndGame = "popup_end_game";
}

// World UI Key Constants

public static class WorldUIKeys
{
    public const string CardStats = "world_card_stats";
    public const string HealthBar = "world_health_bar";
    public const string TargetRing = "world_target_ring";
    public const string AttackArrow = "world_attack_arrow";
    public const string StatusEffect = "world_status_effect";
}
