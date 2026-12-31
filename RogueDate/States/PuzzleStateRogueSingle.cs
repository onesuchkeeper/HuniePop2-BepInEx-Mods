using System;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Systems;
using SingleCore;

namespace RogueDate.States;

/// <summary>
/// Rogue Date single date rules (Design Doc 1.4 & 4.4):
/// HuniePop 1 mechanics (8x8 grid, no stamina, stamina tokens invalid, Broken Hearts reduce Affection,
/// stamina/partner baggage disabled) with HP2 date gifts and two-pool moves.
/// </summary>
public sealed class PuzzleStateRogueSingle : PuzzleStateRogueBase
{
    public class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new PuzzleStateRogueSingle(gameState);
    }

    public static bool PendingTargetIsRight { get; set; } = true;

    private readonly bool _targetIsRight;

    public override RelativeId DateTypeId => DateTypes.Single;
    public override bool IsCurrentRoundSingle => true;
    public override bool SingleTargetIsRight => _targetIsRight;
    public override bool? LockedAltGirlFocus => _targetIsRight;
    protected override int GridShiftDirection => _targetIsRight ? -1 : 1;
    protected override int BaseGridCols => 8;
    protected override int BaseGridRows => 8;

    public PuzzleStateRogueSingle(IGameStateLocation owner) : base(owner)
    {
        _targetIsRight = PendingTargetIsRight;
    }

    public override void OnLocationArrived(LocationArriveArgs args)
    {
        var emptyGirl = ModInterface.GameData.GetGirl(SingleCoreIds.Girls.EmptySlot);
        var targetGirl = Setup?.SingleGirl ?? args.girlPairDef?.girlDefinitionTwo;

        if (emptyGirl != null && targetGirl != null)
        {
            if (_targetIsRight)
            {
                Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(emptyGirl, targetGirl);
            }
            else
            {
                Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(targetGirl, emptyGirl);
            }
            ApplySetupAfterStatusReset(roundIndex: 0);
            ApplyGridDimensions();
            return;
        }

        if (args.girlPairDef != null)
        {
            Owner.ResolveGirlDefinitions(args.girlPairDef, args.sidesFlipped, out var left, out var right);
            Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(left, right);
        }

        ApplyGridDimensions();
    }

    protected override void PrepareDollsInPlace()
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        var emptyGirl = ModInterface.GameData.GetGirl(SingleCoreIds.Girls.EmptySlot);
        var chosenDoll = _targetIsRight ? canvas.dollRight : canvas.dollLeft;
        var emptyDoll = _targetIsRight ? canvas.dollLeft : canvas.dollRight;

        if (emptyGirl != null && emptyDoll != null)
        {
            emptyDoll.LoadGirl(emptyGirl, emptyGirl.defaultExpressionIndex, emptyGirl.defaultHairstyleIndex, emptyGirl.defaultOutfitIndex, null);
        }
        else
        {
            emptyDoll?.UnloadGirl();
        }

        if (Setup?.SingleGirl != null && chosenDoll != null)
        {
            RogueGirlStyleHelper.LoadDollWithLocationStyle(chosenDoll, Setup.SingleGirl, Game.Session?.Location?.currentLocation);
            if (chosenDoll.slideLayer != null)
            {
                chosenDoll.slideLayer.anchoredPosition = chosenDoll.GetPositionByType(DollPositionType.INNER);
            }
        }

        ApplySingleSideVisuals(_targetIsRight);
    }

    public override void OnPuzzleStarting()
    {
        base.OnPuzzleStarting();
        SetStaminaSuppressed(true);
        MakeStaminaTokensInvalid(_targetIsRight);
    }

    public override void OnNextRound()
    {
        base.OnNextRound();
        MakeStaminaTokensInvalid(_targetIsRight);
    }

    public override void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
    {
        bonusDrainDelay = -1f;
        if (Setup?.AffectionGoalOverride is int goalOverride)
        {
            affectionGoal = Math.Max(1, goalOverride);
            return;
        }

        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var targetGirlId = Setup?.SingleGirl != null ? Setup.SingleGirl.ModId() : RelativeId.Default;
        var girlState = run?.GetGirl(targetGirlId);
        var hasHighMaintenance = girlState != null && girlState.UnlockedBaggage.Contains(Items.BaggageHighMaintenance);
        var hmDates = hasHighMaintenance ? girlState.TimesDated : 0;

        affectionGoal = RogueBalanceConfig.GetDateAffectionGoal(
            run,
            DateTypeId,
            roundIndex,
            bonusRound,
            hmDates);
    }

    public override bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        label = new PuzzleHeaderLabel(
            PuzzleHeaderIcon.Alpha,
            run != null ? $"SOLO R{run.RoundNumber}" : "SOLO");
        return true;
    }

    public override void OnRoundOver(PuzzleRoundOverContext context)
    {
        SyncReserveToRun();
        context.GameOver = true;
        context.RoundOverCutscene = context.RoundSucceeded
            ? Game.Session.Puzzle.cutsceneSuccess
            : Game.Session.Puzzle.cutsceneFailure;
    }

    public override void OnPuzzleEnded(bool succeeded)
    {
        Modding.RogueModInterface.Events.NotifyPuzzleEnded(
            new Modding.RoguePuzzleEndedArgs(RogueSaveManager.CurrentProfile?.ActiveRun, this, succeeded));
        HidePuzzleGridImmediate();
        RestoreGridDimensions();
        if (IsExitingToHolodeck) return;
        if (HandleSetupPuzzleEnded(succeeded)) return;

        var hotel = ModInterface.GameData.GetLocation(LocationId.HotelRoom);
        Owner.QueueTransition(new GameStateHolodeck.Payload());
        Game.Session.Location.Depart(hotel, null, false);
    }

    protected override void On_PostMatchReward(AilmentTriggerArgs.PostMatchReward args)
    {
        base.On_PostMatchReward(args);
        ApplySingleBrokenHeartRule(args, _targetIsRight);
    }
}
