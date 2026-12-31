namespace Hp2BaseMod;

/// <summary>
/// Shared 1-turn pseudo-upset girl state for single dates (where stamina is inactive):
/// entering plays upset feedback and triggers <see cref="AilmentTriggerType.ON_EXHAUSTION"/> without
/// permanently locking the doll at an exhausted/unfocused position after the state clears on the next move.
/// </summary>
public class TemporaryUpsetGirlState : IPuzzleStatusGirlState
{
    private readonly RelativeId _id;
    private int _movesInState;

    public TemporaryUpsetGirlState(RelativeId id)
    {
        _id = id;
    }

    public RelativeId Id => _id;

    public virtual void OnEnter(PuzzleStatusGirl statusGirl, ExpandedPuzzleStatusGirl expansion)
    {
        _movesInState = 0;

        var doll = Game.Session?.gameCanvas?.GetDoll(statusGirl.altGirl);
        if (doll != null)
        {
            doll.SetMood(GirlExpressionType.UPSET, 4f);
            doll.upsetEmitter?.Init();
            doll.ReadDialogTrigger(Game.Session.Puzzle.dtBrokenExhausted, DialogLineFormat.UNCHECKED, -1);
        }

        Game.Session?.Ailment?.Trigger(AilmentTriggerType.ON_EXHAUSTION);
    }

    public virtual void OnExit(PuzzleStatusGirl statusGirl, ExpandedPuzzleStatusGirl expansion)
    {
        // Clear vanilla exhaustion/upset flags caused by Broken Heart stamina zeroing so RefreshGirlDolls
        // restores normal focus (verticalLayer Y = 0) instead of keeping the doll lowered.
        if (statusGirl != null && Game.Session?.Puzzle != null)
        {
            statusGirl.stamina = 6;
        }

        var doll = Game.Session?.gameCanvas?.GetDoll(statusGirl?.altGirl ?? true);
        if (doll != null)
        {
            doll.ClearMood();
            doll.upsetEmitter?.Stop();
        }

        if (Game.Session?.Puzzle?.isPuzzleActive == true)
        {
            Game.Session.Puzzle.puzzleGrid?.RefreshGirlDolls();
        }
    }

    public virtual RelativeId OnStaminaChanged(PuzzleStatusGirl statusGirl, ExpandedPuzzleStatusGirl expansion, int newStamina) => Id;

    public virtual RelativeId OnBrokenHeartMatched(PuzzleStatusGirl statusGirl, ExpandedPuzzleStatusGirl expansion, int brokenCount)
    {
        _movesInState = 0;

        var doll = Game.Session?.gameCanvas?.GetDoll(statusGirl.altGirl);
        if (doll != null)
        {
            doll.SetMood(GirlExpressionType.UPSET, 4f);
            doll.upsetEmitter?.Init();
            doll.ReadDialogTrigger(Game.Session.Puzzle.dtBrokenExhausted, DialogLineFormat.UNCHECKED, -1);
        }

        return Id;
    }

    public virtual RelativeId OnMoveCompleted(PuzzleStatusGirl statusGirl, ExpandedPuzzleStatusGirl expansion)
    {
        _movesInState++;
        return _movesInState >= 2 ? PuzzleStatusGirlStateId.Normal : Id;
    }

    public virtual bool SatisfiesCondition(AbilityStepConditionType abilityStepConditionType)
        => abilityStepConditionType == AbilityStepConditionType.IS_UPSET;

    public virtual bool SatisfiesCondition(GirlConditionType girlConditionType)
        => girlConditionType == GirlConditionType.UPSET
        || girlConditionType == GirlConditionType.EXHAUSTED_OR_UPSET;

    public virtual RelativeId OnRevive(PuzzleStatusGirl statusGirl, ExpandedPuzzleStatusGirl expansion)
        => PuzzleStatusGirlStateId.Normal;
}
