namespace Hp2BaseMod;

/// <summary>
/// Event arguments for cancelable UI hooks targeting a specific UI component instance.
/// </summary>
public class CancelableUiArgs<T>
{
    /// <summary>
    /// Initializes a new instance of <see cref="CancelableUiArgs{T}"/>.
    /// </summary>
    public CancelableUiArgs(T instance)
    {
        Instance = instance;
    }

    /// <summary>
    /// The UI component instance.
    /// </summary>
    public T Instance { get; }

    /// <summary>
    /// Set to <see langword="true"/> to skip the vanilla method body.
    /// </summary>
    public bool Cancel { get; set; }
}

/// <summary>
/// Event arguments for cancelable button-press UI hooks targeting a component and button.
/// </summary>
public class CancelableButtonArgs<T> : CancelableUiArgs<T>
{
    /// <summary>
    /// Initializes a new instance of <see cref="CancelableButtonArgs{T}"/>.
    /// </summary>
    public CancelableButtonArgs(T instance, ButtonBehavior button) : base(instance)
    {
        Button = button;
    }

    /// <summary>
    /// The pressed button.
    /// </summary>
    public ButtonBehavior Button { get; }
}

/// <summary>
/// Arguments for <see cref="FavAnswerUiHandler.PrePopulate"/>.
/// </summary>
public class FavAnswerPopulateArgs : CancelableUiArgs<UiAppFavAnswer>
{
    /// <summary>
    /// Initializes a new instance of <see cref="FavAnswerPopulateArgs"/>.
    /// </summary>
    public FavAnswerPopulateArgs(
        UiAppFavAnswer instance,
        PlayerFileGirl playerFileGirl,
        PlayerFileGirl otherFileGirl) : base(instance)
    {
        PlayerFileGirl = playerFileGirl;
        OtherFileGirl = otherFileGirl;
    }

    /// <summary>
    /// The primary girl's save state.
    /// </summary>
    public PlayerFileGirl PlayerFileGirl { get; }

    /// <summary>
    /// The compared girl's save state (may be null).
    /// </summary>
    public PlayerFileGirl OtherFileGirl { get; }
}

/// <summary>
/// Arguments for <see cref="StatusPortraitUiHandler.PrePopulate"/>.
/// </summary>
public class StatusPortraitPopulateArgs : CancelableUiArgs<UiStatusPortrait>
{
    /// <summary>
    /// Initializes a new instance of <see cref="StatusPortraitPopulateArgs"/>.
    /// </summary>
    public StatusPortraitPopulateArgs(
        UiStatusPortrait instance,
        GirlDefinition girlDef,
        bool showTraitIcons) : base(instance)
    {
        GirlDef = girlDef;
        ShowTraitIcons = showTraitIcons;
    }

    /// <summary>
    /// The girl definition being populated.
    /// </summary>
    public GirlDefinition GirlDef { get; set; }

    /// <summary>
    /// Whether trait icons should be shown.
    /// </summary>
    public bool ShowTraitIcons { get; set; }
}

/// <summary>
/// Arguments for <see cref="LevelPlateUiHandler.PreShowFavArrow"/>.
/// </summary>
public class LevelPlateFavArrowArgs : CancelableUiArgs<UiAppLevelPlate>
{
    /// <summary>
    /// Initializes a new instance of <see cref="LevelPlateFavArrowArgs"/>.
    /// </summary>
    public LevelPlateFavArrowArgs(UiAppLevelPlate instance, GirlDefinition girlDef) : base(instance)
    {
        GirlDef = girlDef;
    }

    /// <summary>
    /// The girl definition checked for favorite match arrows.
    /// </summary>
    public GirlDefinition GirlDef { get; set; }
}

/// <summary>
/// Arguments for <see cref="ActionBubblesUiHandler.ActionBubbleEnter"/>.
/// </summary>
public class ActionBubbleEventArgs : CancelableUiArgs<UiWindowActionBubbles>
{
    /// <summary>
    /// Initializes a new instance of <see cref="ActionBubbleEventArgs"/>.
    /// </summary>
    public ActionBubbleEventArgs(UiWindowActionBubbles instance, UiActionBubble actionBubble) : base(instance)
    {
        ActionBubble = actionBubble;
    }

    /// <summary>
    /// The action bubble entered by the pointer.
    /// </summary>
    public UiActionBubble ActionBubble { get; }
}

/// <summary>
/// Arguments for <see cref="BackgroundBarUiHandler.Refresh"/>.
/// </summary>
public class BackgroundBarRefreshArgs
{
    /// <summary>
    /// Initializes a new instance of <see cref="BackgroundBarRefreshArgs"/>.
    /// </summary>
    public BackgroundBarRefreshArgs(
        UiBackgroundBar instance,
        LocationDefinition locationDef,
        int daytimeElapsed,
        GirlPairDefinition girlPairDef,
        bool sidesFlipped)
    {
        Instance = instance;
        LocationDef = locationDef;
        DaytimeElapsed = daytimeElapsed;
        GirlPairDef = girlPairDef;
        SidesFlipped = sidesFlipped;
    }

    /// <summary>
    /// The background bar instance.
    /// </summary>
    public UiBackgroundBar Instance { get; }

    /// <summary>
    /// The active location.
    /// </summary>
    public LocationDefinition LocationDef { get; }

    /// <summary>
    /// Current daytime elapsed.
    /// </summary>
    public int DaytimeElapsed { get; }

    /// <summary>
    /// The active girl pair (may be null).
    /// </summary>
    public GirlPairDefinition GirlPairDef { get; }

    /// <summary>
    /// Whether pair sides are flipped.
    /// </summary>
    public bool SidesFlipped { get; }
}

/// <summary>
/// Arguments for <see cref="PhotosWindowUiHandler.GetDefaultViewMode"/>.
/// </summary>
public class PhotosDefaultViewModeArgs
{
    /// <summary>
    /// Initializes a new instance of <see cref="PhotosDefaultViewModeArgs"/>.
    /// </summary>
    public PhotosDefaultViewModeArgs(UiWindowPhotos instance, int viewMode = 0)
    {
        Instance = instance;
        ViewMode = viewMode;
    }

    /// <summary>
    /// The photos window instance.
    /// </summary>
    public UiWindowPhotos Instance { get; }

    /// <summary>
    /// The current default view mode result; mutate or set <see cref="ViewModeOverride"/> to change it.
    /// </summary>
    public int ViewMode { get; set; }

    /// <summary>
    /// If set, overrides the return value of <c>UiWindowPhotos.GetDefaultPhotoViewMode()</c>.
    /// </summary>
    public int? ViewModeOverride
    {
        get => ViewMode;
        set
        {
            if (value.HasValue) ViewMode = value.Value;
        }
    }
}
