using Hp2BaseMod;

namespace SingleCore;

/// <summary>
/// Hides trait icons for the canonical empty placeholder girl on status portraits.
/// </summary>
[UiHandler(typeof(UiStatusPortrait))]
internal sealed partial class EmptySlotPortraitHandler : StatusPortraitUiHandler
{
    public override int Priority => 10;

    public override bool Claim(UiStatusPortrait portrait, GirlDefinition girlDef, bool showTraitIcons)
        => girlDef != null && girlDef.ModId() == SingleCoreIds.Girls.EmptySlot;

    public override void PrePopulate(StatusPortraitPopulateArgs args)
        => args.ShowTraitIcons = false;
}
