using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo.Interface;
using UnityEngine.UI;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiAppLevelPlate))]
public partial class UiAppLevelPlateUiHandler : LevelPlateUiHandler
{
    public IExpInfo ExpDisplay;

    public override void PopulateGirl(UiAppLevelPlate plate, PlayerFileGirl playerFileGirl)
        => Populate(plate);

    public override void Populate(UiAppLevelPlate plate)
    {
        if (ExpDisplay == null) return;

        _core.iconImage.sprite = ExpDisplay.IconImage;
        _core.nameLabel.text = ExpDisplay.PlateTitle;

        _core.valueLabelPro.color = ExpDisplay.TextColor;
        _core.valueLabelPro.fontSharedMaterial = UnityEngine.Object.Instantiate(_core.valueLabelPro.fontSharedMaterial);
        _core.valueLabelPro.fontSharedMaterial.SetColor("_UnderlayColor", ExpDisplay.OutlineColor);

        _core.valueLabelPro.text = $"{ExpDisplay.CurrentLevel}/{ExpDisplay.MaxLevel}";

        _core.itemDefinition = ExpDisplay.LevelPlateItemDef;

        if (_core.TryGetComponent<Image>(out var plateImage))
        {
            plateImage.sprite = ExpDisplay.PlateImage;
        }
    }

    public override void PreShowFavArrow(LevelPlateFavArrowArgs args)
    {
        if (ExpDisplay == null) return;

        args.Cancel = true;
    }

    public override void ButtonEnter(UiAppLevelPlate plate, ButtonBehavior button)
    {
        if (ExpDisplay == null) return;

        var tooltip = _core.GetTooltip();

        tooltip.descriptionLabel.text = ExpDisplay.PlateDesc;
        tooltip.nameLabel.text = ExpDisplay.ExpTitle;
        tooltip.InvokeResize();
    }
}
