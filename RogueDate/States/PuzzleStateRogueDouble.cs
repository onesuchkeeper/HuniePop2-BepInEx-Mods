using System;
using System.Reflection;
using HarmonyLib;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Systems;
using UnityEngine;

namespace RogueDate.States;

/// <summary>
/// Rogue Date double date rules (Design Doc 4.6 & 4.7):
/// Faster pacing than vanilla HP2, 3/6 starting stamina (6/6 with Coffee), two-pool move drain,
/// bonus round when earning Wings (using native HP2 pre-sex/bonus/post-sex cutscenes and optional
/// RepeatThreesome nude outfits), and post-date fruit particle rewards.
/// </summary>
public sealed class PuzzleStateRogueDouble : PuzzleStateRogueBase
{
    private static readonly FieldInfo F_CURRENT_PAIR = AccessTools.Field(typeof(LocationManager), "_currentGirlPair");
    private bool _setTemporaryGirlPair;

    public class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new PuzzleStateRogueDouble(gameState);
    }

    public override RelativeId DateTypeId => DateTypes.Double;

    public PuzzleStateRogueDouble(IGameStateLocation owner) : base(owner)
    {
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClearTemporaryGirlPair();
        }
        base.Dispose(disposing);
    }

    public override void OnLocationArrived(LocationArriveArgs args)
    {
        var left = Setup?.LeftGirl;
        var right = Setup?.RightGirl;
        if (left != null && right != null)
        {
            SetTemporaryGirlPair(FindMatchingPair(left, right));
            Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(left, right);
            ApplySetupAfterStatusReset(roundIndex: 0);
            ApplyDoubleDateCoffeeStamina();
            ApplyGridDimensions();
            return;
        }

        if (args.girlPairDef != null)
        {
            SetTemporaryGirlPair(args.girlPairDef);
            Owner.ResolveGirlDefinitions(args.girlPairDef, args.sidesFlipped, out var resLeft, out var resRight);
            Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(resLeft, resRight);
            ApplyDoubleDateCoffeeStamina();
        }
        ApplyGridDimensions();
    }

    public override void OnNextRound()
    {
        base.OnNextRound();
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status?.bonusRound == true)
        {
            var canvas = Game.Session?.gameCanvas;
            if (canvas != null)
            {
                if (status.girlStatusLeft?.girlDefinition != null)
                {
                    RogueGirlStyleHelper.TryApplyBonusRoundNudeOutfit(canvas.dollLeft, status.girlStatusLeft.girlDefinition);
                }
                if (status.girlStatusRight?.girlDefinition != null)
                {
                    RogueGirlStyleHelper.TryApplyBonusRoundNudeOutfit(canvas.dollRight, status.girlStatusRight.girlDefinition);
                }
            }
        }
    }

    public override void OnPuzzleStarting()
    {
        base.OnPuzzleStarting();
        ApplyDoubleDateCoffeeStamina();
    }

    public override bool IsBonusRound(int roundIndex, int girlsRemaining) => roundIndex > 0;

    public override void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
    {
        bonusDrainDelay = bonusRound ? 0.08f : -1f;
        if (Setup?.AffectionGoalOverride is int goalOverride)
        {
            affectionGoal = Math.Max(1, bonusRound ? goalOverride + 80 : goalOverride);
            return;
        }

        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var hmDates = 0;
        if (run != null)
        {
            if (Setup?.LeftGirl != null)
            {
                var leftState = run.GetGirl(Setup.LeftGirl.ModId());
                if (leftState != null && leftState.UnlockedBaggage.Contains(Items.BaggageHighMaintenance))
                {
                    hmDates += leftState.TimesDated;
                }
            }
            if (Setup?.RightGirl != null)
            {
                var rightState = run.GetGirl(Setup.RightGirl.ModId());
                if (rightState != null && rightState.UnlockedBaggage.Contains(Items.BaggageHighMaintenance))
                {
                    hmDates += rightState.TimesDated;
                }
            }
        }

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
            PuzzleHeaderIcon.Daytime,
            run != null ? $"ROUND {run.RoundNumber}" : "ROGUE");
        return true;
    }

    public override void OnRoundOver(PuzzleRoundOverContext context)
    {
        SyncReserveToRun();
        var status = Game.Session?.Puzzle?.puzzleStatus;
        var puzzle = Game.Session?.Puzzle;

        if (context.RoundSucceeded && status != null && !status.bonusRound && WillEarnWingsOnCurrentDoubleDate())
        {
            context.GameOver = false;
            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                var skip = ModInterface.GameData.GetCutscene(Cutscenes.RogueSilentSkip);
                context.RoundOverCutscene = skip ?? puzzle.cutsceneSuccess;
                context.NewRoundCutscene = skip ?? puzzle.cutsceneNewroundBonus;
                return;
            }

            context.RoundOverCutscene = puzzle.cutsceneSuccessAttracted ?? puzzle.cutsceneSuccess;
            context.NewRoundCutscene = puzzle.cutsceneNewroundBonus;
            return;
        }

        context.GameOver = true;
        if (!context.RoundSucceeded)
        {
            context.RoundOverCutscene = puzzle.cutsceneFailure;
            return;
        }

        if (status?.bonusRound == true)
        {
            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                var fastPostReward = BuildFastPostRewardCutscene(puzzle.cutsceneSuccessBonus);
                if (fastPostReward != null)
                {
                    context.RoundOverCutscene = fastPostReward;
                    return;
                }
            }

            context.RoundOverCutscene = puzzle.cutsceneSuccessBonus ?? puzzle.cutsceneSuccess;
            return;
        }

        context.RoundOverCutscene = puzzle.cutsceneSuccess;
    }

    private static CutsceneDefinition BuildFastPostRewardCutscene(CutsceneDefinition source)
    {
        if (source?.steps == null) return null;
        var postRewardSteps = new System.Collections.Generic.List<CutsceneStepSubDefinition>();
        for (var i = 0; i < source.steps.Count; i++)
        {
            var step = source.steps[i];
            if (step != null && step.stepType == CutsceneStepType.SPECIAL_STEP && step.specialStepPrefab is CutsceneStepSpecialPostRewards)
            {
                postRewardSteps.Add(step);
            }
        }
        if (postRewardSteps.Count == 0) return null;

        var fast = ScriptableObject.CreateInstance<CutsceneDefinition>();
        fast.name = "RogueDate_FastBonusPostReward";
        fast.cleanUpType = CutsceneCleanUpType.NONE;
        fast.steps = postRewardSteps;
        return fast;
    }

    private void SetTemporaryGirlPair(GirlPairDefinition pairDef)
    {
        if (pairDef == null || Game.Session?.Location == null || F_CURRENT_PAIR == null) return;
        F_CURRENT_PAIR.SetValue(Game.Session.Location, pairDef);
        _setTemporaryGirlPair = true;
    }

    private void ClearTemporaryGirlPair()
    {
        if (!_setTemporaryGirlPair) return;
        _setTemporaryGirlPair = false;
        if (Game.Session?.Location != null && F_CURRENT_PAIR != null)
        {
            F_CURRENT_PAIR.SetValue(Game.Session.Location, null);
        }
    }

    private static GirlPairDefinition FindMatchingPair(GirlDefinition a, GirlDefinition b)
    {
        if (a == null || b == null || Game.Data?.GirlPairs == null) return null;
        var all = Game.Data.GirlPairs.GetAll();
        for (var i = 0; i < all.Count; i++)
        {
            var p = all[i];
            if (p == null || p.specialPair) continue;
            if ((p.girlDefinitionOne == a && p.girlDefinitionTwo == b)
                || (p.girlDefinitionOne == b && p.girlDefinitionTwo == a))
            {
                return p;
            }
        }
        return null;
    }

    private static bool WillEarnWingsOnCurrentDoubleDate()
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (run == null || status?.girlStatusLeft?.girlDefinition == null || status?.girlStatusRight?.girlDefinition == null)
        {
            return false;
        }

        var leftId = status.girlStatusLeft.girlDefinition.ModId();
        var rightId = status.girlStatusRight.girlDefinition.ModId();
        var leftState = run.GetGirl(leftId);
        var rightState = run.GetGirl(rightId);
        if (leftState == null || rightState == null || run.HasWingsForPair(leftId, rightId))
        {
            return false;
        }

        var catalog = RogueGirlCatalog.FromGameData();
        return leftState.RelationshipLevel >= 1
            && rightState.RelationshipLevel >= 1
            && catalog.AreCompatible(leftId, rightId);
    }

    public override void OnPuzzleEnded(bool succeeded)
    {
        Modding.RogueModInterface.Events.NotifyPuzzleEnded(
            new Modding.RoguePuzzleEndedArgs(RogueSaveManager.CurrentProfile?.ActiveRun, this, succeeded));
        ClearTemporaryGirlPair();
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
        ApplyDoubleDateResourceBoosts(args);
    }
}
