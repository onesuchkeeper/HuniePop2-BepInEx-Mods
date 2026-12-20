namespace Hp2BaseMod;

/// <summary>
/// Handler for <see cref="UiAppPairSlot"/> sessions.
/// </summary>
public abstract class PairSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this pair slot session.</summary>
    public virtual bool Claim(UiAppPairSlot slot) => true;

    /// <summary>Called after <see cref="UiAppPairSlot"/> initializes.</summary>
    public virtual void Start(UiAppPairSlot slot) { }

    /// <summary>Called after <see cref="UiAppPairSlot.Refresh"/>.</summary>
    public virtual void Refresh(UiAppPairSlot slot) { }

    /// <summary>Called after <see cref="UiAppPairSlot.ShowTooltip"/>.</summary>
    public virtual void ShowTooltip(UiAppPairSlot slot) { }

    /// <summary>Called when <see cref="UiAppPairSlot"/> is destroyed.</summary>
    public virtual void Destroy(UiAppPairSlot slot) { }
}

/// <summary>
/// Handler for <see cref="UiAppFinderSlot"/> population sessions.
/// </summary>
public abstract class FinderSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this finder slot population.</summary>
    public virtual bool Claim(UiAppFinderSlot slot, bool settled) => true;

    /// <summary>Called after <see cref="UiAppFinderSlot.Populate"/>.</summary>
    public virtual void Populated(UiAppFinderSlot slot, bool settled) { }
}

/// <summary>
/// Handler for <see cref="UiGirlSlot"/> population sessions.
/// </summary>
public abstract class GirlSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this girl slot population.</summary>
    public virtual bool Claim(UiGirlSlot slot) => true;

    /// <summary>Called after <see cref="UiGirlSlot.Populate"/>.</summary>
    public virtual void Populated(UiGirlSlot slot) { }
}

/// <summary>
/// Handler for <see cref="UiAppSaveFile"/> refresh sessions.
/// </summary>
public abstract class SaveFileSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this save file slot refresh.</summary>
    public virtual bool Claim(UiAppSaveFile slot) => true;

    /// <summary>Called after <see cref="UiAppSaveFile.Refresh"/>.</summary>
    public virtual void Refresh(UiAppSaveFile slot) { }
}

/// <summary>
/// Handler for <see cref="UiAppRelationshipSlot"/> sessions.
/// </summary>
public abstract class RelationshipSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this relationship slot session.</summary>
    public virtual bool Claim(UiAppRelationshipSlot slot) => true;

    /// <summary>Called before <see cref="UiAppRelationshipSlot.Refresh"/>.</summary>
    public virtual void PreRefresh(CancelableUiArgs<UiAppRelationshipSlot> args) { }

    /// <summary>Called after <see cref="UiAppRelationshipSlot.Refresh"/>.</summary>
    public virtual void Refresh(UiAppRelationshipSlot slot) { }

    /// <summary>Called after <see cref="UiAppRelationshipSlot.ShowTooltip"/>.</summary>
    public virtual void ShowTooltip(UiAppRelationshipSlot slot) { }
}

/// <summary>
/// Handler for <see cref="UiPhotoSlot"/> sessions.
/// </summary>
public abstract class PhotoSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this photo slot session.</summary>
    public virtual bool Claim(UiPhotoSlot slot) => true;

    /// <summary>Called after <see cref="UiPhotoSlot"/> Awake.</summary>
    public virtual void Awake(UiPhotoSlot slot) { }

    /// <summary>Called after <see cref="UiPhotoSlot.Refresh"/>.</summary>
    public virtual void Refresh(UiPhotoSlot slot, int thumbnailIndex) { }
}

/// <summary>
/// Handler for <see cref="ItemSlotBehavior"/> sessions.
/// </summary>
public abstract class ItemSlotUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this item slot session.</summary>
    public virtual bool Claim(ItemSlotBehavior slot) => true;

    /// <summary>Called after <see cref="ItemSlotBehavior"/> initializes.</summary>
    public virtual void Start(ItemSlotBehavior slot) { }
}

/// <summary>
/// Handler for <see cref="UiAppFavAnswer"/> population sessions.
/// </summary>
public abstract class FavAnswerUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this favorite answer population.</summary>
    public virtual bool Claim(UiAppFavAnswer answer, PlayerFileGirl playerFileGirl, PlayerFileGirl otherFileGirl) => true;

    /// <summary>Called before <see cref="UiAppFavAnswer.Populate"/>.</summary>
    public virtual void PrePopulate(FavAnswerPopulateArgs args) { }

    /// <summary>Called after <see cref="UiAppFavAnswer.Populate"/>.</summary>
    public virtual void Populated(UiAppFavAnswer answer, PlayerFileGirl playerFileGirl, PlayerFileGirl otherFileGirl) { }
}

/// <summary>
/// Handler for <see cref="UiAppStyleSelectList"/> sessions.
/// </summary>
public abstract class StyleSelectListUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this style select list session.</summary>
    public virtual bool Claim(UiAppStyleSelectList list) => true;

    /// <summary>Called after <see cref="UiAppStyleSelectList"/> Awake.</summary>
    public virtual void Awake(UiAppStyleSelectList list) { }

    /// <summary>Called before <see cref="UiAppStyleSelectList"/> Refresh.</summary>
    public virtual void PreRefresh(CancelableUiArgs<UiAppStyleSelectList> args) { }

    /// <summary>Called before <see cref="UiAppStyleSelectList"/> OnBuyButtonPressed.</summary>
    public virtual void PreBuyButtonPressed(CancelableButtonArgs<UiAppStyleSelectList> args) { }

    /// <summary>Called when <see cref="UiAppStyleSelectList"/> is destroyed.</summary>
    public virtual void Destroy(UiAppStyleSelectList list) { }
}

/// <summary>
/// Handler for <see cref="UiAppLevelMeter"/> sessions.
/// </summary>
public abstract class LevelMeterUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this level meter session.</summary>
    public virtual bool Claim(UiAppLevelMeter meter) => true;

    /// <summary>Called after <see cref="UiAppLevelMeter.Populate"/>.</summary>
    public virtual void Populate(UiAppLevelMeter meter) { }

    /// <summary>Called after <see cref="UiAppLevelMeter"/> OnTooltipPreShow.</summary>
    public virtual void TooltipPreShow(UiAppLevelMeter meter) { }

    /// <summary>Called when <see cref="UiAppLevelMeter"/> is destroyed.</summary>
    public virtual void Destroy(UiAppLevelMeter meter) { }
}

/// <summary>
/// Handler for <see cref="UiAppLevelPlate"/> sessions.
/// </summary>
public abstract class LevelPlateUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this level plate session.</summary>
    public virtual bool Claim(UiAppLevelPlate plate) => true;

    /// <summary>Called after <see cref="UiAppLevelPlate.Populate()"/>.</summary>
    public virtual void Populate(UiAppLevelPlate plate) { }

    /// <summary>Called after <see cref="UiAppLevelPlate.Populate(PlayerFileGirl)"/>.</summary>
    public virtual void PopulateGirl(UiAppLevelPlate plate, PlayerFileGirl playerFileGirl) { }

    /// <summary>Called before <see cref="UiAppLevelPlate.ShowFavArrow"/>.</summary>
    public virtual void PreShowFavArrow(LevelPlateFavArrowArgs args) { }

    /// <summary>Called after <see cref="UiAppLevelPlate"/> OnButtonEnter.</summary>
    public virtual void ButtonEnter(UiAppLevelPlate plate, ButtonBehavior button) { }

    /// <summary>Called when <see cref="UiAppLevelPlate"/> is destroyed.</summary>
    public virtual void Destroy(UiAppLevelPlate plate) { }
}

/// <summary>
/// Handler for <see cref="UiStatusPortrait"/> population sessions.
/// </summary>
public abstract class StatusPortraitUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this status portrait population.</summary>
    public virtual bool Claim(UiStatusPortrait portrait, GirlDefinition girlDef, bool showTraitIcons) => true;

    /// <summary>Called before <see cref="UiStatusPortrait.Populate"/>.</summary>
    public virtual void PrePopulate(StatusPortraitPopulateArgs args) { }

    /// <summary>Called after <see cref="UiStatusPortrait.Populate"/>.</summary>
    public virtual void Populate(UiStatusPortrait portrait) { }
}
