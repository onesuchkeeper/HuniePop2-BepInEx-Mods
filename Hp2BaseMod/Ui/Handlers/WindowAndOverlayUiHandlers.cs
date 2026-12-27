namespace Hp2BaseMod;

/// <summary>
/// Handler for <see cref="UiWindowPhotos"/> sessions.
/// </summary>
public abstract class PhotosWindowUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this photos window session.</summary>
    public virtual bool Claim(UiWindowPhotos window) => true;

    /// <summary>Called after <see cref="UiWindowPhotos.Init"/>.</summary>
    public virtual void Init(UiWindowPhotos window) { }

    /// <summary>Called before <see cref="UiWindowPhotos"/> Refresh.</summary>
    public virtual void PreRefresh(CancelableUiArgs<UiWindowPhotos> args) { }

    /// <summary>Called after <see cref="UiWindowPhotos"/> Refresh.</summary>
    public virtual void Refresh(UiWindowPhotos window, bool initial) { }

    /// <summary>Called after <see cref="UiWindowPhotos.Show(DG.Tweening.Sequence)"/>.</summary>
    public virtual void Show(UiWindowPhotos window, DG.Tweening.Sequence sequence) { }

    /// <summary>Called after <see cref="UiWindowPhotos.Hide(DG.Tweening.Sequence)"/>.</summary>
    public virtual void Hide(UiWindowPhotos window, DG.Tweening.Sequence sequence) { }

    /// <summary>Called after <see cref="UiWindowPhotos.OnHidden"/>.</summary>
    public virtual void OnHidden(UiWindowPhotos window) { }

    /// <summary>Called after <see cref="UiWindowPhotos"/> RefreshBigPhoto.</summary>
    public virtual void RefreshBigPhoto(UiWindowPhotos window) { }

    /// <summary>Called after <see cref="UiWindowPhotos"/> OnCloseButtonPressed.</summary>
    public virtual void ClosePressed(UiWindowPhotos window) { }

    /// <summary>Called on <see cref="UiWindowPhotos"/> GetDefaultPhotoViewMode.</summary>
    public virtual void GetDefaultViewMode(PhotosDefaultViewModeArgs args) { }
}

/// <summary>
/// Handler for <see cref="UiWindowActionBubbles"/> sessions.
/// </summary>
public abstract class ActionBubblesUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this action bubbles window session.</summary>
    public virtual bool Claim(UiWindowActionBubbles window) => true;

    /// <summary>Called before <see cref="UiWindowActionBubbles"/> OnActionBubbleEnter.</summary>
    public virtual void ActionBubbleEnter(ActionBubbleEventArgs args) { }

    /// <summary>Called after <see cref="UiWindowActionBubbles"/> OnActionBubbleExit.</summary>
    public virtual void ActionBubbleExit(UiWindowActionBubbles window, UiActionBubble actionBubble) { }

    /// <summary>Called before <see cref="UiWindowActionBubbles"/> OnActionBubblePressed.</summary>
    public virtual void ActionBubblePressed(ActionBubbleEventArgs args) { }
}

/// <summary>
/// Handler for <see cref="UiBackgroundBar"/> refresh sessions.
/// </summary>
public abstract class BackgroundBarUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this background bar refresh.</summary>
    public virtual bool Claim(BackgroundBarRefreshArgs args) => true;

    /// <summary>Called after <see cref="UiBackgroundBar.Refresh"/>.</summary>
    public virtual void Refresh(BackgroundBarRefreshArgs args) { }
}

/// <summary>
/// Handler for <see cref="UiPuzzleDateGiftsContainer"/> sessions.
/// </summary>
public abstract class PuzzleDateGiftsContainerUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this puzzle date gifts container session.</summary>
    public virtual bool Claim(UiPuzzleDateGiftsContainer container) => true;

    /// <summary>Called after <see cref="UiPuzzleDateGiftsContainer"/> initializes.</summary>
    public virtual void Start(UiPuzzleDateGiftsContainer container) { }
}

/// <summary>
/// Handler for <see cref="UiTooltipItem"/> sessions.
/// </summary>
public abstract class TooltipItemUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this item tooltip session.</summary>
    public virtual bool Claim(UiTooltipItem tooltip) => true;

    /// <summary>Called after <see cref="UiTooltipItem"/> OnStart.</summary>
    public virtual void Start(UiTooltipItem tooltip) { }

    /// <summary>Called before <see cref="UiTooltipItem"/> Resize.</summary>
    public virtual void PreResize(CancelableUiArgs<UiTooltipItem> args) { }
}

/// <summary>
/// Handler for <see cref="UiWindowItemNotifier"/> sessions.
/// </summary>
public abstract class ItemNotifierUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this item notifier session.</summary>
    public virtual bool Claim(UiWindowItemNotifier notifier) => true;

    /// <summary>Called after <see cref="UiWindowItemNotifier.Init"/>.</summary>
    public virtual void Init(UiWindowItemNotifier notifier) { }
}

/// <summary>
/// Handler for <see cref="UiDollPart"/> load sessions.
/// </summary>
public abstract class DollPartUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this doll part load.</summary>
    public virtual bool Claim(UiDollPart part, GirlPartSubDefinition girlPart, float durationOverride) => true;

    /// <summary>Called after <see cref="UiDollPart.LoadPart"/>.</summary>
    public virtual void LoadPart(UiDollPart part, GirlPartSubDefinition girlPart, float durationOverride) { }
}

/// <summary>
/// Handler for <see cref="CursorBehavior"/> sessions.
/// </summary>
public abstract class CursorUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this cursor session.</summary>
    public virtual bool Claim(CursorBehavior cursor) => true;

    /// <summary>Called after <see cref="CursorBehavior"/> Awake.</summary>
    public virtual void Awake(CursorBehavior cursor) { }
}

/// <summary>
/// Handler for <see cref="UiBackgroundArt"/> sessions.
/// </summary>
public abstract class BackgroundArtUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this background art session.</summary>
    public virtual bool Claim(UiBackgroundArt bg) => true;

    /// <summary>Called after <see cref="UiBackgroundArt"/> Start.</summary>
    public virtual void Start(UiBackgroundArt bg) { }

    /// <summary>Called after <see cref="UiBackgroundArt.Refresh"/>.</summary>
    public virtual void Refresh(UiBackgroundArt bg) { }
}

/// <summary>
/// Handler for <see cref="UiBackgroundBlur"/> sessions.
/// </summary>
public abstract class BackgroundBlurUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this background blur session.</summary>
    public virtual bool Claim(UiBackgroundBlur blur) => true;

    /// <summary>Called after <see cref="UiBackgroundBlur"/> Start.</summary>
    public virtual void Start(UiBackgroundBlur blur) { }
}
