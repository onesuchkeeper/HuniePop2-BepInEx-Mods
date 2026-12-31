using System;
using Hp2BaseMod.Ui;
using UnityEngine;

namespace RogueDate.UI;

/// <summary>
/// Describes the sprites and tint color used to render a <see cref="RogueActionBubbleButton"/>,
/// replacing closed enums so custom actions and date types can provide arbitrary visuals.
/// </summary>
public sealed class RogueBubbleVisual
{
    public static RogueBubbleVisual Date { get; } = new(
        "ui_action_date",
        "ui_action_date_icon",
        new Color(1.00f, 0.36f, 0.62f, 1f));

    public static RogueBubbleVisual SoloDate { get; } = new(
        "ui_action_girls",
        "ui_action_girls_icon",
        new Color(0.95f, 0.36f, 0.68f, 1f),
        () => RogueUiSprites.GetRogueActionSoloIcon() ?? RogueUiSprites.FindSprite("ui_action_girls_icon"));

    public static RogueBubbleVisual TalkLeft { get; } = new(
        "ui_action_talk",
        "ui_action_talk_icon_left",
        new Color(0.28f, 0.72f, 1.00f, 1f));

    public static RogueBubbleVisual TalkRight { get; } = new(
        "ui_action_talk",
        "ui_action_talk_icon_right",
        new Color(0.28f, 0.72f, 1.00f, 1f));

    public static RogueBubbleVisual Gifts { get; } = new(
        "ui_action_gifts",
        "ui_action_gifts_icon",
        new Color(0.76f, 0.44f, 0.96f, 1f));

    public static RogueBubbleVisual Rest { get; } = new(
        "ui_action_finder",
        "ui_action_finder_icon",
        new Color(0.32f, 0.88f, 0.62f, 1f),
        () => RogueUiSprites.GetRogueActionRestIcon() ?? RogueUiSprites.GetHeaderMoves() ?? RogueUiSprites.FindSprite("ui_action_finder_icon"));

    public static RogueBubbleVisual Continue { get; } = new(
        "ui_action_finder",
        "ui_action_finder_icon",
        new Color(0.36f, 0.82f, 1.00f, 1f),
        () => RogueUiSprites.GetRogueActionContinueIcon() ?? RogueUiSprites.FindSprite("ui_action_finder_icon"));

    public static RogueBubbleVisual Store { get; } = new(
        "ui_action_store",
        "ui_action_store_icon",
        new Color(0.34f, 0.84f, 0.56f, 1f));

    public static RogueBubbleVisual Finder { get; } = new(
        "ui_action_finder",
        "ui_action_finder_icon",
        new Color(0.30f, 0.66f, 0.96f, 1f));

    public static RogueBubbleVisual Girls { get; } = new(
        "ui_action_girls",
        "ui_action_girls_icon",
        new Color(0.92f, 0.44f, 0.72f, 1f));

    public static RogueBubbleVisual Stats { get; } = new(
        "ui_action_stats",
        "ui_action_stats_icon",
        new Color(0.36f, 0.82f, 0.60f, 1f));

    public string FallbackPrefix { get; }
    public string FallbackIconName { get; }
    public Color TintColor { get; }
    public Func<Sprite> CustomIconResolver { get; }
    public Func<Sprite> CustomBubbleResolver { get; }
    public Func<Sprite> CustomBubbleOverResolver { get; }
    public Func<Sprite> CustomShineResolver { get; }

    public RogueBubbleVisual(
        string fallbackPrefix,
        string fallbackIconName,
        Color tintColor,
        Func<Sprite> customIconResolver = null,
        Func<Sprite> customBubbleResolver = null,
        Func<Sprite> customBubbleOverResolver = null,
        Func<Sprite> customShineResolver = null)
    {
        FallbackPrefix = fallbackPrefix ?? "ui_action_date";
        FallbackIconName = fallbackIconName ?? "ui_action_date_icon";
        TintColor = tintColor;
        CustomIconResolver = customIconResolver;
        CustomBubbleResolver = customBubbleResolver;
        CustomBubbleOverResolver = customBubbleOverResolver;
        CustomShineResolver = customShineResolver;
    }

    internal ActionBubbleStyle ToActionBubbleStyle()
    {
        Resolve(out var bubble, out var bubbleOver, out var icon, out var shine, out var tintColor);
        return new ActionBubbleStyle
        {
            NormalSprite = bubble,
            OverSprite = bubbleOver,
            IconSprite = icon,
            ShineSprite = shine,
            MaskSprite = RogueUiSprites.FindSprite("ui_action_mask_big"),
            BlurSprite = RogueUiSprites.FindSprite("ui_action_bgblur"),
            TintColor = tintColor
        };
    }

    internal void Resolve(
        out Sprite bubble,
        out Sprite bubbleOver,
        out Sprite icon,
        out Sprite shine,
        out Color tintColor)
    {
        icon = CustomIconResolver != null
            ? CustomIconResolver()
            : RogueUiSprites.FindSprite(FallbackIconName);

        if (CustomBubbleResolver != null)
        {
            bubble = CustomBubbleResolver();
            bubbleOver = CustomBubbleOverResolver?.Invoke() ?? bubble;
            shine = CustomShineResolver?.Invoke() ?? RogueUiSprites.GetRogueActionShine() ?? RogueUiSprites.FindSprite(FallbackPrefix + "_shine");
            tintColor = TintColor;
            return;
        }

        var greyBubble = RogueUiSprites.GetRogueActionBubble();
        if (greyBubble != null)
        {
            bubble = greyBubble;
            bubbleOver = RogueUiSprites.GetRogueActionBubbleOver() ?? greyBubble;
            shine = CustomShineResolver?.Invoke() ?? RogueUiSprites.GetRogueActionShine() ?? RogueUiSprites.FindSprite(FallbackPrefix + "_shine");
            tintColor = TintColor;
        }
        else
        {
            bubble = RogueUiSprites.FindSprite(FallbackPrefix + "_bubble");
            bubbleOver = RogueUiSprites.FindSprite(FallbackPrefix + "_bubble_over");
            shine = CustomShineResolver?.Invoke() ?? RogueUiSprites.FindSprite(FallbackPrefix + "_shine");
            tintColor = Color.white;
        }
    }
}
