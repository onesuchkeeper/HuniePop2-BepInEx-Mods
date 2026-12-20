using Hp2BaseMod;

namespace SingleDate;

/// <summary>
/// Custom <see cref="IGirlPairUiProvider"/> implementation for single-girl pairings.
/// </summary>
internal sealed class SinglePairUiProvider : GirlPairUiProvider
{
    public static readonly SinglePairUiProvider Instance = new();

    private SinglePairUiProvider() { }

    public override bool PopulateFinderSlot(UiAppFinderSlot slot, GirlPairDefinition pair, bool settled)
    {
        UiAppFinderSlotUiHandler.Get(slot)?.ApplySingleLayout(pair);
        return true;
    }

    public override void ResetFinderSlot(UiAppFinderSlot slot)
        => UiAppFinderSlotUiHandler.Get(slot)?.ResetSingleLayout();

    public override bool RefreshPairSlot(UiAppPairSlot slot, PlayerFileGirlPair pairFile)
    {
        UiAppPairSlotUiHandler.Get(slot)?.ApplySingleLook(pairFile);
        return false;
    }

    public override void ResetPairSlot(UiAppPairSlot slot)
        => UiAppPairSlotUiHandler.Get(slot)?.ResetDoubleLook();

    public override bool ShowPairSlotTooltip(UiAppPairSlot slot, PlayerFileGirlPair pairFile)
    {
        UiAppPairSlotUiHandler.Get(slot)?.ApplySingleTooltip(pairFile);
        return true;
    }

    public override bool RefreshRelationshipSlot(UiAppRelationshipSlot slot, PlayerFileGirlPair pairFile)
        => UiAppRelationshipSlotHandler.RefreshSingle(slot, pairFile);

    public override bool ShowRelationshipSlotTooltip(UiAppRelationshipSlot slot, PlayerFileGirlPair pairFile)
        => UiAppRelationshipSlotHandler.ShowTooltip(slot, pairFile);

    public override string GetDisplayNames(GirlPairDefinition pair, bool sidesFlipped)
        => pair?.girlDefinitionTwo?.girlName;

    public override bool RefreshBackgroundBar(
        UiBackgroundBar bar,
        LocationDefinition locationDef,
        int daytimeElapsed,
        GirlPairDefinition pair,
        bool sidesFlipped)
        => UiBackgroundBarHandler.Refresh(bar, locationDef, daytimeElapsed, pair, sidesFlipped);

    public override bool RefreshSaveFileSlot(UiAppSaveFile slot, PlayerFile file)
        => UiAppSaveFileHandler.Refresh(slot, file);
}
