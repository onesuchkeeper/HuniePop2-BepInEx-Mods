using UnityEngine;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Screen-aware positioning, inward-direction resolution, and viewport bounds clamping
/// helpers for HuniePop 2's <see cref="UiTooltipSimple"/> and <see cref="UiTooltipItem"/>.
/// </summary>
public static class UiTooltipUtility
{
    private const float DEFAULT_EDGE_MARGIN_1080P = 300f;
    private static readonly Vector3[] _corners = new Vector3[4];

    /// <summary>
    /// Flips <paramref name="preferredDir"/> inward to <see cref="CardinalDirection.EAST"/> or <see cref="CardinalDirection.WEST"/>
    /// when <paramref name="anchor"/> sits within the screen-edge margin.
    /// </summary>
    public static CardinalDirection ResolveInwardDirection(
        Transform anchor,
        CardinalDirection preferredDir,
        float edgeMarginAt1080p = DEFAULT_EDGE_MARGIN_1080P)
    {
        if (anchor is not RectTransform rt) return preferredDir;

        rt.GetWorldCorners(_corners);
        var centerX = (_corners[0].x + _corners[2].x) * 0.5f;
        return ResolveInwardDirectionForScreenX(centerX, Screen.width, preferredDir, edgeMarginAt1080p);
    }

    /// <summary>
    /// Pure screen-X inward direction check used by <see cref="ResolveInwardDirection"/>.
    /// </summary>
    public static CardinalDirection ResolveInwardDirectionForScreenX(
        float screenCenterX,
        float screenWidth,
        CardinalDirection preferredDir,
        float edgeMarginAt1080p = DEFAULT_EDGE_MARGIN_1080P)
    {
        if (screenWidth <= 0f) return preferredDir;

        var edgeMargin = edgeMarginAt1080p * (screenWidth / 1920f);
        if (screenCenterX < edgeMargin) return CardinalDirection.EAST;
        if (screenCenterX > screenWidth - edgeMargin) return CardinalDirection.WEST;
        return preferredDir;
    }

    /// <summary>
    /// Computes the world/screen position of the center of the edge on <paramref name="anchor"/> facing <paramref name="dir"/>.
    /// </summary>
    public static Vector3 GetAnchorEdgeScreenPos(Transform anchor, CardinalDirection dir)
    {
        if (anchor is RectTransform rt)
        {
            rt.GetWorldCorners(_corners);
            // corners: 0=bottomLeft, 1=topLeft, 2=topRight, 3=bottomRight
            return dir switch
            {
                CardinalDirection.SOUTH => (_corners[0] + _corners[3]) * 0.5f,
                CardinalDirection.EAST => (_corners[2] + _corners[3]) * 0.5f,
                CardinalDirection.WEST => (_corners[0] + _corners[1]) * 0.5f,
                _ => (_corners[1] + _corners[2]) * 0.5f
            };
        }

        return anchor != null ? anchor.position : Vector3.zero;
    }

    /// <summary>
    /// Formats standard HTML color tags into HuniePop 2 SuperText tags and colorizes them via <see cref="UiManager"/>.
    /// </summary>
    public static string FormatSuperTextTooltip(string message)
    {
        if (string.IsNullOrEmpty(message)) return message;

        var formatted = message
            .Replace("<color=", "<c=")
            .Replace("</color>", "</c>");
        return Game.Manager?.Ui != null
            ? Game.Manager.Ui.ColorizeText(formatted, true)
            : formatted;
    }

    /// <summary>
    /// Shows a <see cref="UiTooltipSimple"/> anchored outside <paramref name="anchor"/> and clamped within screen bounds.
    /// </summary>
    public static void ShowClampedSimpleTooltip(
        Transform anchor,
        string text,
        CardinalDirection dir = CardinalDirection.NORTH,
        int styleIndex = 0)
    {
        if (string.IsNullOrEmpty(text) || Game.Manager?.Ui == null || anchor == null) return;

        var tooltip = Game.Manager.Ui.GetTooltip<UiTooltipSimple>(TooltipType.SIMPLE);
        if (tooltip == null) return;

        if (tooltip.textLabel != null) tooltip.textLabel.richText = true;
        tooltip.Populate(FormatSuperTextTooltip(text), styleIndex, 1f, 1920f);
        var edgePos = GetAnchorEdgeScreenPos(anchor, dir);
        tooltip.Show(edgePos, Vector2.zero, false);

        ClampTooltipPosition(tooltip.rectTransform, edgePos, dir);
    }

    /// <summary>
    /// Shows a <see cref="UiTooltipItem"/> anchored to <paramref name="anchor"/> with optional inward-direction resolution
    /// and optional cost line override.
    /// </summary>
    public static void ShowItemTooltipAtAnchor(
        Transform anchor,
        ItemDefinition itemDef,
        string costLine = null,
        Color? costColor = null,
        CardinalDirection dir = CardinalDirection.NORTH,
        bool resolveInward = true)
    {
        if (itemDef == null || Game.Manager?.Ui == null || anchor == null) return;

        var tooltip = Game.Manager.Ui.GetTooltip<UiTooltipItem>(TooltipType.ITEM);
        if (tooltip == null) return;

        var resolvedDir = resolveInward ? ResolveInwardDirection(anchor, dir) : dir;
        tooltip.Populate(itemDef, resolvedDir);
        if (!string.IsNullOrEmpty(costLine))
        {
            tooltip.costLabel.text = costLine;
            tooltip.costLabel.color = costColor ?? tooltip.categoryLabel.color;
        }

        var anchorPos = GetAnchorEdgeScreenPos(anchor, resolvedDir);
        tooltip.Show(anchorPos, MathUtils.DirectionToVector(resolvedDir) * 20f, false);
    }

    /// <summary>
    /// Hides both <see cref="UiTooltipItem"/> and <see cref="UiTooltipSimple"/> if active.
    /// </summary>
    public static void HideAllTooltips()
    {
        if (Game.Manager?.Ui == null) return;

        Game.Manager.Ui.GetTooltip<UiTooltipItem>(TooltipType.ITEM)?.Hide(false);
        Game.Manager.Ui.GetTooltip<UiTooltipSimple>(TooltipType.SIMPLE)?.Hide(false);
    }

    private static void ClampTooltipPosition(RectTransform tooltipRect, Vector3 edgePos, CardinalDirection dir)
    {
        if (tooltipRect == null) return;

        // UiTooltipSimple starts its scale tween from 0.25 -> 1.0 inside Show(), so read full canvas scale from its parent.
        var parentScale = tooltipRect.parent != null ? tooltipRect.parent.lossyScale : Vector3.one;
        var scaleX = Mathf.Max(0.01f, parentScale.x);
        var scaleY = Mathf.Max(0.01f, parentScale.y);
        var halfW = tooltipRect.sizeDelta.x * 0.5f * scaleX + 16f;
        var halfH = tooltipRect.sizeDelta.y * 0.5f * scaleY + 16f;
        var offset = dir switch
        {
            CardinalDirection.SOUTH => new Vector3(0f, -halfH, 0f),
            CardinalDirection.EAST => new Vector3(halfW, 0f, 0f),
            CardinalDirection.WEST => new Vector3(-halfW, 0f, 0f),
            _ => new Vector3(0f, halfH, 0f)
        };
        var clamped = edgePos + offset;
        clamped.x = Mathf.Clamp(clamped.x, halfW, Mathf.Max(halfW, Screen.width - halfW));
        clamped.y = Mathf.Clamp(clamped.y, halfH, Mathf.Max(halfH, Screen.height - halfH));
        tooltipRect.position = clamped;
    }
}
