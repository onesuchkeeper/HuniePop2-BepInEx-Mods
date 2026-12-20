using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine;

namespace Hp2BaseModTweaks;

/// <summary>
/// Even in the base game the item tooltip is too narrow for some items
/// This just makes it 24 pixels wider
/// </summary>
[UiHandler(typeof(UiTooltipItem))]
internal sealed partial class UiTooltipItemHandler : TooltipItemUiHandler
{
    private float _northDescriptionWidth;
    private const float TooltipWidthAdd = 24f;

    public override void Start(UiTooltipItem tooltip)
    {
        var bgSizeDelta = tooltip.styleInfos[(int)CardinalDirection.NORTH].bgSizeDelta;
        tooltip.styleInfos[(int)CardinalDirection.NORTH].bgSizeDelta = new Vector2(bgSizeDelta.x + TooltipWidthAdd, bgSizeDelta.y);
        _northDescriptionWidth = tooltip.descriptionLabel.GetComponent<RectTransform>().sizeDelta.x + TooltipWidthAdd;
    }

    public override void PreResize(CancelableUiArgs<UiTooltipItem> args)
    {
        var tooltip = args.Instance;
        if (tooltip.GetDirection() == CardinalDirection.NORTH)
        {
            var descriptionRect = tooltip.descriptionLabel.GetComponent<RectTransform>();
            descriptionRect.sizeDelta = new Vector2(_northDescriptionWidth, descriptionRect.sizeDelta.y);
        }
    }
}