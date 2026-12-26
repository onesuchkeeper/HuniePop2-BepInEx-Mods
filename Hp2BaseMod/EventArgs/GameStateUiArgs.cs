using System;

namespace Hp2BaseMod;

/// <summary>
/// Args for querying whether the cellphone is kept hidden off-screen while closed.
/// </summary>
public class CellphoneVisibilityArgs(UiCellphone cellphone) : EventArgs
{
    public UiCellphone Cellphone { get; } = cellphone;

    /// <summary>
    /// Whether the cellphone is kept off-screen when closed. Defaults to true when no state opts in.
    /// </summary>
    public bool Hidden { get; set; } = true;
}

/// <summary>
/// Args for querying the cellphone finder app's availability and slot readiness.
/// </summary>
public class FinderStatusQueryArgs : EventArgs
{
    /// <summary>
    /// Status shown by the finder app. Defaults to unavailable.
    /// </summary>
    public FinderStatus Status { get; set; } = FinderStatus.Unavailable(3);
}

/// <summary>
/// Args raised when a finder slot is chosen, allowing a state to handle the pick directly.
/// </summary>
public class FinderSlotChosenArgs(UiCellphoneAppFinder app, UiAppFinderSlot slot) : EventArgs
{
    public UiCellphoneAppFinder App { get; } = app;
    public UiAppFinderSlot Slot { get; } = slot;

    /// <summary>
    /// Set to true if the active state handled the pick completely and standard departure should be skipped.
    /// </summary>
    public bool Handled { get; set; }
}

/// <summary>
/// Args for querying whether the cellphone store app is enabled and shows its browse-only notice.
/// </summary>
public class StoreAppQueryArgs : EventArgs
{
    public bool Allowed { get; set; }
    public bool ShowNotice { get; set; }
}

/// <summary>
/// Args for querying whether the cellphone pair app is enabled and shows the current pair.
/// </summary>
public class PairAppQueryArgs : EventArgs
{
    public bool Allowed { get; set; }
    public bool ShowCurrentPair { get; set; }
}

/// <summary>
/// Args for querying gift-giving availability, UI head visibility, and direct-gift error messages.
/// </summary>
public class GiftAvailabilityArgs(ItemDefinition item = null) : EventArgs
{
    public ItemDefinition Item { get; } = item;
    public bool AllowGifts { get; set; }
    public bool ShowGirlHeads { get; set; }
    public bool FocusGirlOnGift { get; set; }
    public string DirectGiftError { get; set; } = "There are no girls nearby to give gifts to.";
}

/// <summary>
/// Args for querying state-dependent doll UI behavior.
/// </summary>
public class DollBehaviorArgs(UiDoll doll) : EventArgs
{
    public UiDoll Doll { get; } = doll;
    public bool DialogIgnoresCellphone { get; set; }
    public bool FocusIsInteractive { get; set; }
}

/// <summary>
/// Args for querying a custom stamina-hint cost before falling back to puzzle move hints.
/// </summary>
public class StaminaHintQueryArgs(UiPuzzleStaminaHint hint) : EventArgs
{
    public UiPuzzleStaminaHint Hint { get; } = hint;
    public bool AltGirl => Hint.altGirl;
    public int? CostOverride { get; set; }
}

/// <summary>
/// Args for configuring the hub menu during <see cref="HubManager.PrepHub"/>.
/// </summary>
public class PrepHubArgs : EventArgs
{
    public bool ShowHubMenu { get; set; }
}

/// <summary>
/// Args for querying whether <see cref="HubManager.CanPause"/> allows pausing.
/// </summary>
public class CanPauseArgs : EventArgs
{
    public bool CanPause { get; set; } = true;
}
