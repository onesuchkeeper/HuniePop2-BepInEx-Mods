using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiAppLevelMeter))]
public partial class UiAppLevelMeterUiHandler : LevelMeterUiHandler
{
    public IExpInfo ExpDisplay;

    public override void Populate(UiAppLevelMeter meter)
    {
        if (ExpDisplay == null) return;

        _core.meterFront.fillAmount = ExpDisplay.Percentage;
    }

    public override void TooltipPreShow(UiAppLevelMeter meter)
    {
        if (ExpDisplay == null) return;

        _core.smoothieSlot.itemSlot.tooltip.categoryLabel.text = ExpDisplay.ExpDesc;
    }
}
