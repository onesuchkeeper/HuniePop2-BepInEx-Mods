using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.States;
using RogueDate.Systems;

namespace RogueDate.Modding;

/// <summary>
/// Base class for all Rogue Date events carrying the active <see cref="RogueRunState"/>.
/// </summary>
public abstract class RogueRunEventArgs : EventArgs
{
    /// <summary>
    /// The run associated with this event (may be null for global queries outside a run).
    /// </summary>
    public RogueRunState Run { get; }

    protected RogueRunEventArgs(RogueRunState run)
    {
        Run = run;
    }
}

/// <summary>
/// Event arguments for calculating or modifying an integer run value (e.g. moves, wings, escalation).
/// </summary>
public sealed class RogueIntModifierArgs : RogueRunEventArgs
{
    /// <summary>
    /// Current value; handlers modify this directly.
    /// </summary>
    public int Value { get; set; }

    /// <summary>
    /// Optional human-readable modifier notes for HUD/tooltip display.
    /// </summary>
    public List<string> ModifierLabels { get; } = new();

    public RogueIntModifierArgs(RogueRunState run, int initialValue) : base(run)
    {
        Value = initialValue;
    }
}

/// <summary>
/// Event arguments for calculating a date's affection goal.
/// </summary>
public sealed class RogueDateGoalArgs : RogueRunEventArgs
{
    public IRogueDateType DateType { get; }
    public int CompletedDates { get; }
    public int RoundIndex { get; }
    public bool BonusRound { get; }
    public int HighMaintenancePriorDates { get; }
    public int BaseGoal { get; set; }
    public int FlatBonus { get; set; }
    public float Multiplier { get; set; } = 1f;
    public int MinGoal { get; set; }
    public List<string> ModifierLabels { get; } = new();

    public RogueDateGoalArgs(
        RogueRunState run,
        IRogueDateType dateType,
        int completedDates,
        int roundIndex,
        bool bonusRound,
        int highMaintenancePriorDates,
        int baseGoal,
        int minGoal) : base(run)
    {
        DateType = dateType;
        CompletedDates = completedDates;
        RoundIndex = roundIndex;
        BonusRound = bonusRound;
        HighMaintenancePriorDates = highMaintenancePriorDates;
        BaseGoal = baseGoal;
        MinGoal = minGoal;
    }

    /// <summary>
    /// Computes the final goal rounded to the nearest 5 and clamped to <see cref="MinGoal"/>.
    /// </summary>
    public int ComputeFinalGoal()
    {
        var raw = (BaseGoal + FlatBonus) * Multiplier;
        return Math.Max(MinGoal, (int)Math.Round(raw / 5f) * 5);
    }
}

/// <summary>
/// Event arguments for modifying puzzle grid column and row counts.
/// </summary>
public sealed class RogueGridDimensionsArgs : RogueRunEventArgs
{
    public RelativeId DateTypeId { get; }
    public int ColumnDelta { get; set; }
    public int RowDelta { get; set; }

    public RogueGridDimensionsArgs(RogueRunState run, RelativeId dateTypeId) : base(run)
    {
        DateTypeId = dateTypeId;
    }
}

/// <summary>
/// Event arguments for modifying the effective shop discount percentage.
/// </summary>
public sealed class RogueShopDiscountArgs : RogueRunEventArgs
{
    public int DiscountPercent { get; set; }

    public RogueShopDiscountArgs(RogueRunState run, int baseDiscountPercent) : base(run)
    {
        DiscountPercent = baseDiscountPercent;
    }
}

/// <summary>
/// Event arguments for modifying post-date fruit counts per girl.
/// </summary>
public sealed class RoguePostDateFruitsArgs : RogueRunEventArgs
{
    public IRogueDateType DateType { get; }
    public RogueGirlState GirlState { get; }
    public int FruitCount { get; set; }

    public RoguePostDateFruitsArgs(
        RogueRunState run,
        IRogueDateType dateType,
        RogueGirlState girlState,
        int baseFruitCount) : base(run)
    {
        DateType = dateType;
        GirlState = girlState;
        FruitCount = baseFruitCount;
    }
}

/// <summary>
/// Event arguments for modifying a girl's starting stamina on a date.
/// </summary>
public sealed class RogueStaminaArgs : RogueRunEventArgs
{
    public IRogueDateType DateType { get; }
    public PuzzleStatusGirl GirlStatus { get; }
    public RogueGirlState GirlState { get; }
    public int Stamina { get; set; }
    public int MaxStamina { get; }
    public bool OverriddenByPassive { get; set; }

    public RogueStaminaArgs(
        RogueRunState run,
        IRogueDateType dateType,
        PuzzleStatusGirl girlStatus,
        RogueGirlState girlState,
        int stamina,
        int maxStamina) : base(run)
    {
        DateType = dateType;
        GirlStatus = girlStatus;
        GirlState = girlState;
        Stamina = stamina;
        MaxStamina = maxStamina;
    }
}

/// <summary>
/// Event arguments for modifying token stat level gains from Talk or Smoothies.
/// </summary>
public sealed class RogueStatGainArgs : RogueRunEventArgs
{
    public RelativeId SourceId { get; }
    public RelativeId TokenAffectionId { get; }
    public RelativeId GirlId { get; }
    public int Gain { get; set; }

    public RogueStatGainArgs(
        RogueRunState run,
        RelativeId sourceId,
        RelativeId tokenAffectionId,
        RelativeId girlId,
        int baseGain) : base(run)
    {
        SourceId = sourceId;
        TokenAffectionId = tokenAffectionId;
        GirlId = girlId;
        Gain = baseGain;
    }
}

/// <summary>
/// Event arguments for modifying a <see cref="PuzzleCharacterSetup"/> before a Rogue Date puzzle begins.
/// </summary>
public sealed class RogueCharacterSetupArgs : RogueRunEventArgs
{
    public RelativeId GirlId { get; }
    public RogueGirlState GirlState { get; }
    public LocationDefinition Location { get; }
    public PuzzleCharacterSetup CharacterSetup { get; }
    public bool IsBossGauntlet { get; }

    public RogueCharacterSetupArgs(
        RogueRunState run,
        RelativeId girlId,
        RogueGirlState girlState,
        LocationDefinition location,
        PuzzleCharacterSetup characterSetup,
        bool isBossGauntlet) : base(run)
    {
        GirlId = girlId;
        GirlState = girlState;
        Location = location;
        CharacterSetup = characterSetup;
        IsBossGauntlet = isBossGauntlet;
    }
}

/// <summary>
/// Event arguments for querying whether a custom token may spawn during a Rogue Date puzzle.
/// </summary>
public sealed class RogueTokenSpawnArgs : RogueRunEventArgs
{
    public RelativeId TokenId { get; }
    public PuzzleStatus PuzzleStatus { get; }
    public bool Allowed { get; set; }

    public RogueTokenSpawnArgs(
        RogueRunState run,
        RelativeId tokenId,
        PuzzleStatus puzzleStatus,
        bool allowed = false) : base(run)
    {
        TokenId = tokenId;
        PuzzleStatus = puzzleStatus;
        Allowed = allowed;
    }
}

/// <summary>
/// Event arguments for filtering or altering candidate relics when drafting relic choices.
/// </summary>
public sealed class RogueRelicPoolArgs : RogueRunEventArgs
{
    public List<IRogueRelic> Candidates { get; }

    public RogueRelicPoolArgs(RogueRunState run, List<IRogueRelic> candidates) : base(run)
    {
        Candidates = candidates;
    }
}

/// <summary>
/// Event arguments raised when a relic is acquired during a run.
/// </summary>
public sealed class RogueRelicAcquiredArgs : RogueRunEventArgs
{
    public IRogueRelic Relic { get; }

    public RogueRelicAcquiredArgs(RogueRunState run, IRogueRelic relic) : base(run)
    {
        Relic = relic;
    }
}

/// <summary>
/// Event arguments raised when a new Rogue Date run starts.
/// </summary>
public sealed class RogueRunLifecycleArgs : RogueRunEventArgs
{
    public RogueProfileData Profile { get; }
    public RogueGirlCatalog Catalog { get; }

    public RogueRunLifecycleArgs(RogueRunState run, RogueProfileData profile, RogueGirlCatalog catalog) : base(run)
    {
        Profile = profile;
        Catalog = catalog;
    }
}

/// <summary>
/// Event arguments raised when a Rogue Date run completes (victory or defeat).
/// </summary>
public sealed class RogueRunCompletedArgs : RogueRunEventArgs
{
    public RogueProfileData Profile { get; }
    public RogueRunRecord Record { get; }
    public bool Victory { get; }

    public RogueRunCompletedArgs(
        RogueRunState run,
        RogueProfileData profile,
        RogueRunRecord record,
        bool victory) : base(run)
    {
        Profile = profile;
        Record = record;
        Victory = victory;
    }
}

/// <summary>
/// Event arguments raised when advancing to a new round.
/// </summary>
public sealed class RogueRoundArgs : RogueRunEventArgs
{
    public RogueGirlCatalog Catalog { get; }

    public RogueRoundArgs(RogueRunState run, RogueGirlCatalog catalog) : base(run)
    {
        Catalog = catalog;
    }
}

/// <summary>
/// Event arguments raised when the shop is restocked.
/// </summary>
public sealed class RogueShopArgs : RogueRunEventArgs
{
    public RogueProfileData Profile { get; }
    public RogueGirlCatalog Catalog { get; }
    public bool IsBonusRefresh { get; }

    public RogueShopArgs(RogueRunState run, RogueProfileData profile, RogueGirlCatalog catalog, bool isBonusRefresh) : base(run)
    {
        Profile = profile;
        Catalog = catalog;
        IsBonusRefresh = isBonusRefresh;
    }
}

/// <summary>
/// Event arguments raised after a shop offer is purchased.
/// </summary>
public sealed class RogueShopPurchaseEventArgs : RogueRunEventArgs
{
    public RogueShopOffer Offer { get; }
    public RelativeId TargetGirlId { get; }

    public RogueShopPurchaseEventArgs(RogueRunState run, RogueShopOffer offer, RelativeId targetGirlId) : base(run)
    {
        Offer = offer;
        TargetGirlId = targetGirlId;
    }
}

/// <summary>
/// Event arguments raised after a round action completes.
/// </summary>
public sealed class RogueActionExecutedArgs : RogueRunEventArgs
{
    public RelativeId ActionId { get; }

    public RogueActionExecutedArgs(RogueRunState run, RelativeId actionId) : base(run)
    {
        ActionId = actionId;
    }
}

/// <summary>
/// Event arguments raised after a date completes in <see cref="RogueRunManager"/>.
/// </summary>
public sealed class RogueDateCompletedArgs : RogueRunEventArgs
{
    public IRogueDateType DateType { get; }
    public RogueDateOutcome Outcome { get; }

    public RogueDateCompletedArgs(RogueRunState run, IRogueDateType dateType, RogueDateOutcome outcome) : base(run)
    {
        DateType = dateType;
        Outcome = outcome;
    }
}

/// <summary>
/// Event arguments raised when a Rogue Date puzzle starts.
/// </summary>
public sealed class RoguePuzzleLifecycleArgs : RogueRunEventArgs
{
    public PuzzleStateRogueBase PuzzleState { get; }

    public RoguePuzzleLifecycleArgs(RogueRunState run, PuzzleStateRogueBase puzzleState) : base(run)
    {
        PuzzleState = puzzleState;
    }
}

/// <summary>
/// Event arguments raised on <see cref="ExpandedAilmentManager.PostMatchReward"/> during a Rogue Date puzzle.
/// </summary>
public sealed class RoguePuzzleMatchArgs : RogueRunEventArgs
{
    public PuzzleStateRogueBase PuzzleState { get; }
    public AilmentTriggerArgs.PostMatchReward MatchArgs { get; }

    public RoguePuzzleMatchArgs(
        RogueRunState run,
        PuzzleStateRogueBase puzzleState,
        AilmentTriggerArgs.PostMatchReward matchArgs) : base(run)
    {
        PuzzleState = puzzleState;
        MatchArgs = matchArgs;
    }
}

/// <summary>
/// Event arguments raised on <see cref="ExpandedAilmentManager.PostMove"/> during a Rogue Date puzzle.
/// </summary>
public sealed class RoguePuzzleMoveArgs : RogueRunEventArgs
{
    public PuzzleStateRogueBase PuzzleState { get; }
    public AilmentTriggerArgs.PostMove MoveArgs { get; }

    public RoguePuzzleMoveArgs(
        RogueRunState run,
        PuzzleStateRogueBase puzzleState,
        AilmentTriggerArgs.PostMove moveArgs) : base(run)
    {
        PuzzleState = puzzleState;
        MoveArgs = moveArgs;
    }
}

/// <summary>
/// Event arguments raised on <see cref="ExpandedAilmentManager.ResourceChanged"/> during a Rogue Date puzzle.
/// </summary>
public sealed class RoguePuzzleResourceArgs : RogueRunEventArgs
{
    public PuzzleStateRogueBase PuzzleState { get; }
    public AilmentTriggerArgs.ResourceChanged ResourceArgs { get; }

    public RoguePuzzleResourceArgs(
        RogueRunState run,
        PuzzleStateRogueBase puzzleState,
        AilmentTriggerArgs.ResourceChanged resourceArgs) : base(run)
    {
        PuzzleState = puzzleState;
        ResourceArgs = resourceArgs;
    }
}

/// <summary>
/// Event arguments raised when a Rogue Date puzzle ends.
/// </summary>
public sealed class RoguePuzzleEndedArgs : RogueRunEventArgs
{
    public PuzzleStateRogueBase PuzzleState { get; }
    public bool Succeeded { get; }

    public RoguePuzzleEndedArgs(
        RogueRunState run,
        PuzzleStateRogueBase puzzleState,
        bool succeeded) : base(run)
    {
        PuzzleState = puzzleState;
        Succeeded = succeeded;
    }
}
