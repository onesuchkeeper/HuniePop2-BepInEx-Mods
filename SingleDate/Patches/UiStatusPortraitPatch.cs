using Hp2BaseMod;

namespace SingleDate;

/// <summary>Hides the trait icons for Nobody on status portraits.</summary>
[UiHandler(typeof(UiStatusPortrait))]
internal sealed partial class UiStatusPortraitHandler : StatusPortraitUiHandler
{
    public override int Priority => 10;

    /// <summary>Claims portraits displaying Nobody.</summary>
    public override bool Claim(UiStatusPortrait portrait, GirlDefinition girlDef, bool showTraitIcons)
        => girlDef.ModId() == Girls.Nobody;

    /// <summary>Nobody has no traits to show, so the icons are turned off for her portrait.</summary>
    public override void PrePopulate(StatusPortraitPopulateArgs args)
        => args.ShowTraitIcons = false;
}
