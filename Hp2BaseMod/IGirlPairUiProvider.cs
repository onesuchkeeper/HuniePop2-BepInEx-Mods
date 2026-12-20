namespace Hp2BaseMod;

/// <summary>
/// Custom UI provider for a <see cref="GirlPairDefinition"/>, allowing pairings with any number of girls
/// or non-standard presentation to customize how they appear across UI slots and headers.
/// </summary>
public interface IGirlPairUiProvider
{
    /// <summary>
    /// Customizes a finder slot populated with <paramref name="pair"/>.
    /// Return true if this provider handled the slot's layout/content.
    /// </summary>
    bool PopulateFinderSlot(UiAppFinderSlot slot, GirlPairDefinition pair, bool settled);

    /// <summary>
    /// Restores any layout or parent changes applied by <see cref="PopulateFinderSlot"/> when the slot is reused by another pairing.
    /// </summary>
    void ResetFinderSlot(UiAppFinderSlot slot);

    /// <summary>
    /// Customizes a pair slot in the Pairs or Profile app.
    /// Return true to skip default refresh logic.
    /// </summary>
    bool RefreshPairSlot(UiAppPairSlot slot, PlayerFileGirlPair pairFile);

    /// <summary>
    /// Restores any layout or transition changes applied by <see cref="RefreshPairSlot"/> when the slot is reused by another pairing.
    /// </summary>
    void ResetPairSlot(UiAppPairSlot slot);

    /// <summary>
    /// Customizes the tooltip shown for a pair slot.
    /// Return true to skip default tooltip logic.
    /// </summary>
    bool ShowPairSlotTooltip(UiAppPairSlot slot, PlayerFileGirlPair pairFile);

    /// <summary>
    /// Customizes a relationship slot.
    /// Return true to skip default refresh logic.
    /// </summary>
    bool RefreshRelationshipSlot(UiAppRelationshipSlot slot, PlayerFileGirlPair pairFile);

    /// <summary>
    /// Customizes the tooltip shown for a relationship slot.
    /// Return true to skip default tooltip logic.
    /// </summary>
    bool ShowRelationshipSlotTooltip(UiAppRelationshipSlot slot, PlayerFileGirlPair pairFile);

    /// <summary>
    /// Returns a custom display name string for the pairing, or null to use the default girl name join.
    /// </summary>
    string GetDisplayNames(GirlPairDefinition pair, bool sidesFlipped);

    /// <summary>
    /// Customizes the background location/daytime bar for this pairing.
    /// Return true to skip default bar label formatting.
    /// </summary>
    bool RefreshBackgroundBar(UiBackgroundBar bar, LocationDefinition locationDef, int daytimeElapsed, GirlPairDefinition pair, bool sidesFlipped);

    /// <summary>
    /// Customizes a save file slot's display for this pairing.
    /// Return true to skip default pair label formatting.
    /// </summary>
    bool RefreshSaveFileSlot(UiAppSaveFile slot, PlayerFile file);
}

/// <summary>
/// Convenience base implementation of <see cref="IGirlPairUiProvider"/> with no-op defaults.
/// </summary>
public abstract class GirlPairUiProvider : IGirlPairUiProvider
{
    /// <inheritdoc/>
    public virtual bool PopulateFinderSlot(UiAppFinderSlot slot, GirlPairDefinition pair, bool settled) => false;

    /// <inheritdoc/>
    public virtual void ResetFinderSlot(UiAppFinderSlot slot) { }

    /// <inheritdoc/>
    public virtual bool RefreshPairSlot(UiAppPairSlot slot, PlayerFileGirlPair pairFile) => false;

    /// <inheritdoc/>
    public virtual void ResetPairSlot(UiAppPairSlot slot) { }

    /// <inheritdoc/>
    public virtual bool ShowPairSlotTooltip(UiAppPairSlot slot, PlayerFileGirlPair pairFile) => false;

    /// <inheritdoc/>
    public virtual bool RefreshRelationshipSlot(UiAppRelationshipSlot slot, PlayerFileGirlPair pairFile) => false;

    /// <inheritdoc/>
    public virtual bool ShowRelationshipSlotTooltip(UiAppRelationshipSlot slot, PlayerFileGirlPair pairFile) => false;

    /// <inheritdoc/>
    public virtual string GetDisplayNames(GirlPairDefinition pair, bool sidesFlipped) => null;

    /// <inheritdoc/>
    public virtual bool RefreshBackgroundBar(UiBackgroundBar bar, LocationDefinition locationDef, int daytimeElapsed, GirlPairDefinition pair, bool sidesFlipped) => false;

    /// <inheritdoc/>
    public virtual bool RefreshSaveFileSlot(UiAppSaveFile slot, PlayerFile file) => false;
}
