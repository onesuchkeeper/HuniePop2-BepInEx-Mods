using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Systems;
using RogueDate.UI;

namespace RogueDate.Modding;

/// <summary>
/// Context passed to <see cref="IRogueDateType.GetBaseAffectionGoal"/>.
/// </summary>
public sealed class RogueDateGoalContext
{
    public RogueRunState Run { get; }
    public int CompletedDates { get; }
    public int RoundIndex { get; }
    public bool BonusRound { get; }
    public int HighMaintenancePriorDates { get; }
    public int GoalEscalationPerDate { get; }

    public RogueDateGoalContext(
        RogueRunState run,
        int completedDates,
        int roundIndex,
        bool bonusRound,
        int highMaintenancePriorDates,
        int goalEscalationPerDate)
    {
        Run = run;
        CompletedDates = completedDates;
        RoundIndex = roundIndex;
        BonusRound = bonusRound;
        HighMaintenancePriorDates = highMaintenancePriorDates;
        GoalEscalationPerDate = goalEscalationPerDate;
    }
}

/// <summary>
/// Context passed to <see cref="IRogueDateType.GetChoiceOptions"/> during the Date Choice phase.
/// </summary>
public sealed class RogueDateChoiceContext
{
    public RogueRunState Run { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueLocationOffer Offer { get; }
    public RogueGirlMetadata LeftMeta { get; }
    public RogueGirlMetadata RightMeta { get; }

    public RogueDateChoiceContext(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RogueLocationOffer offer,
        RogueGirlMetadata leftMeta,
        RogueGirlMetadata rightMeta)
    {
        Run = run;
        Catalog = catalog;
        Offer = offer;
        LeftMeta = leftMeta;
        RightMeta = rightMeta;
    }
}

/// <summary>
/// One selectable date bubble rendered during the Date Choice phase.
/// </summary>
public sealed class RogueDateChoiceOption
{
    public string Key { get; set; }
    public string Label { get; set; }
    public string Tooltip { get; set; }
    public RogueBubbleVisual Visual { get; set; } = RogueBubbleVisual.Date;
    public bool IsAvailable { get; set; } = true;
    public RelativeId TargetGirlId { get; set; }
    public bool SingleTargetIsRight { get; set; } = true;
}

/// <summary>
/// Context passed to <see cref="IRogueDateType.BuildPuzzleSetup"/> and <see cref="IRogueDateType.LaunchInPlace"/>.
/// </summary>
public sealed class RogueDateLaunchContext
{
    public RogueRunState Run { get; }
    public RogueProfileData Profile { get; }
    public RogueLocationOffer Offer { get; }
    public RogueDateChoiceOption ChosenOption { get; }
    public LocationDefinition Location { get; }
    public LocationDefinition ReturnLocation { get; }
    public IGameStatePayload ReturnStatePayload { get; }
    public Action<bool> OnPuzzleEnded { get; }
    public Func<RelativeId, bool, LocationDefinition, PuzzleCharacterSetup> BuildCharacterSetup { get; }
    public Action<PuzzleSetup, LocationDefinition, bool> StartPuzzleInPlace { get; }
    public Action<bool, Action> PlaySoloValedictionAndSlideOut { get; }

    public RogueDateLaunchContext(
        RogueRunState run,
        RogueProfileData profile,
        RogueLocationOffer offer,
        RogueDateChoiceOption chosenOption,
        LocationDefinition location,
        LocationDefinition returnLocation,
        IGameStatePayload returnStatePayload,
        Action<bool> onPuzzleEnded,
        Func<RelativeId, bool, LocationDefinition, PuzzleCharacterSetup> buildCharacterSetup,
        Action<PuzzleSetup, LocationDefinition, bool> startPuzzleInPlace,
        Action<bool, Action> playSoloValedictionAndSlideOut)
    {
        Run = run;
        Profile = profile;
        Offer = offer;
        ChosenOption = chosenOption;
        Location = location;
        ReturnLocation = returnLocation;
        ReturnStatePayload = returnStatePayload;
        OnPuzzleEnded = onPuzzleEnded;
        BuildCharacterSetup = buildCharacterSetup;
        StartPuzzleInPlace = startPuzzleInPlace;
        PlaySoloValedictionAndSlideOut = playSoloValedictionAndSlideOut;
    }
}

/// <summary>
/// Context passed to <see cref="IRogueDateType.CompleteDate"/> after winning a date.
/// </summary>
public sealed class RogueDateCompleteContext
{
    public RogueRunState Run { get; }
    public RogueProfileData Profile { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueLocationOffer Offer { get; }
    public RelativeId LeftGirlId { get; }
    public RelativeId RightGirlId { get; }
    public bool SingleTargetIsRight { get; }
    public RelativeId? SelectedTargetGirlId { get; }

    public RogueDateCompleteContext(
        RogueRunState run,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        RogueLocationOffer offer,
        RelativeId leftGirlId,
        RelativeId rightGirlId,
        bool singleTargetIsRight,
        RelativeId? selectedTargetGirlId = null)
    {
        Run = run;
        Profile = profile;
        Catalog = catalog;
        Offer = offer;
        LeftGirlId = leftGirlId;
        RightGirlId = rightGirlId;
        SingleTargetIsRight = singleTargetIsRight;
        SelectedTargetGirlId = selectedTargetGirlId;
    }
}

/// <summary>
/// Encapsulates a Rogue Date encounter mode (Double Date, Solo Date, Boss Gauntlet, or mod-added modes),
/// replacing closed mode strings and conditional checks across puzzle setup, goals, fruits, and completion.
/// </summary>
public interface IRogueDateType : IRogueIdentifiable
{
    string Name { get; }
    RelativeId PuzzleTypeId { get; }
    bool ShowInDateChoice { get; }
    int Order { get; }
    bool IsBossEncounter { get; }
    int MinimumGoal { get; }

    int GetBaseAffectionGoal(RogueDateGoalContext context);
    int GetBasePostDateFruitsPerGirl(RogueGirlState girlState);
    IReadOnlyList<RogueDateChoiceOption> GetChoiceOptions(RogueDateChoiceContext context);
    PuzzleSetup BuildPuzzleSetup(RogueDateLaunchContext context);
    void LaunchInPlace(RogueDateLaunchContext context);
    RogueDateOutcome CompleteDate(RogueDateCompleteContext context);
}
