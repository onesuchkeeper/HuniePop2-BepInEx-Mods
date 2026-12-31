using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Hp2BaseMod;
using RogueDate.Data;
using UnityEngine;

namespace RogueDate.States;

/// <summary>
/// Rogue Date Nymphojinn Gauntlet (Design Doc 4.10):
/// 3 consecutive regular double dates followed by a Nymphojinn (Moxie & Jewn) bonus round,
/// playing Date.IntroNymphojinnRepeat before Pair 1 and rendering the Nymphojinn as holograms.
/// </summary>
public sealed class PuzzleStateRogueBoss : PuzzleStateRogueBase
{
    private static readonly FieldInfo F_CURRENT_PAIR = AccessTools.Field(typeof(LocationManager), "_currentGirlPair");

    public static PuzzleStateRogueBoss ActiveBossInstance { get; private set; }

    private HologramDollController _leftBossHolo;
    private HologramDollController _rightBossHolo;
    private bool _setTemporaryBossPair;
    private bool _wasSingleRound;

    public class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new PuzzleStateRogueBoss(gameState);
    }

    public PuzzleStateRogueBoss(IGameStateLocation owner) : base(owner)
    {
        ActiveBossInstance = this;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (ReferenceEquals(ActiveBossInstance, this))
            {
                ActiveBossInstance = null;
            }
            CleanupBossHolograms();
            ClearTemporaryBossPair();
        }
        base.Dispose(disposing);
    }

    public override RelativeId DateTypeId => Ids.DateTypes.BossGauntlet;
    public override PuzzleStatusType ConditionDateType => PuzzleStatusType.BOSS;

    public override bool IsCurrentRoundSingle
    {
        get
        {
            var status = Game.Session?.Puzzle?.puzzleStatus;
            return status != null
                && !status.bonusRound
                && (!IsRealGirl(status.girlStatusLeft?.girlDefinition) || !IsRealGirl(status.girlStatusRight?.girlDefinition));
        }
    }

    public override bool SingleTargetIsRight
    {
        get
        {
            var status = Game.Session?.Puzzle?.puzzleStatus;
            return status == null || IsRealGirl(status.girlStatusRight?.girlDefinition);
        }
    }

    public override bool? LockedAltGirlFocus => IsCurrentRoundSingle ? SingleTargetIsRight : null;
    protected override int GridShiftDirection => IsCurrentRoundSingle ? (SingleTargetIsRight ? -1 : 1) : 0;
    protected override int BaseGridRows => IsCurrentRoundSingle ? 8 : PuzzleManager.GRID_ROWS;

    public override bool IsBonusRound(int roundIndex, int girlsRemaining) => girlsRemaining <= 2;

    public override void OnLocationArrived(LocationArriveArgs args)
    {
        if (Setup?.Pairs == null || Setup.Pairs.Count == 0)
        {
            ModInterface.Log.Error("RogueDate: PuzzleStateRogueBoss requires Setup.Pairs.");
            return;
        }

        var girls = new List<GirlDefinition>(Setup.Pairs.Count * 2);
        foreach (var entry in Setup.Pairs)
        {
            if (entry == null) continue;
            entry.ResolveGirls(out var left, out var right);
            if (left != null && right != null)
            {
                girls.Add(left);
                girls.Add(right);
            }
        }

        SetTemporaryBossPair(Game.Session?.Puzzle?.bossGirlPairDefinition);
        Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(girls);
        ApplySetupAfterStatusReset(roundIndex: 0);
        _wasSingleRound = IsCurrentRoundSingle;
        if (!IsCurrentRoundSingle)
        {
            ApplyDoubleDateCoffeeStamina();
        }
        ApplyGridDimensions();
        SyncAllBossHolograms();
        RogueSaveManager.SaveGame();

        if (args != null && (Setup?.PlayIntroCutscene ?? false))
        {
            var introCutscene = Content.Cutscenes.BossGauntletCutscenes.BuildIntroCutscene()
                ?? ResolveSetupCutscene(
                    PuzzleCutsceneSlot.Intro,
                    ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossIntro));
            if (introCutscene != null)
            {
                args.arrivalCutscene = introCutscene;
            }
        }
    }

    public override void OnArrivalCompleted(ArrivalCompletedArgs args)
    {
        if (Setup?.PlayIntroCutscene ?? false)
        {
            args.ArrivalCutscene = Content.Cutscenes.BossGauntletCutscenes.BuildIntroCutscene()
                ?? ResolveSetupCutscene(
                    PuzzleCutsceneSlot.Intro,
                    ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossIntro));
            return;
        }
        args.ArrivalCutscene = null;
    }

    public override void OnLocationSettled(LocationSettledArgs args)
    {
        if (IsCurrentRoundSingle)
        {
            ApplySingleSideVisuals(SingleTargetIsRight);
        }

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid != null
            && puzzleGrid.gameObject.activeSelf
            && puzzleGrid.canvasGroup != null
            && puzzleGrid.canvasGroup.alpha >= 0.95f)
        {
            ApplyRoguePhoneLocks();
            SyncPuzzleGridDimensionsBeforeShow(puzzleGrid);
            puzzleGrid.ailmentsContainer.Deactivate();
            puzzleGrid.ailmentsContainer.Activate();
            puzzleGrid.ailmentsContainer.RePopulate();
            if (Game.Session?.Puzzle?.isPuzzleActive != true)
            {
                Game.Session?.Puzzle?.StartPuzzle();
            }
            return;
        }

        base.OnLocationSettled(args);
    }

    public override bool TryResolveDollStyles(ResolveDollStylesArgs args)
    {
        var roundIdx = Game.Session?.Puzzle?.puzzleStatus?.roundIndex ?? 0;
        return ApplyConfiguredDollStyles(args, roundIdx) || true;
    }

    public override void OnPuzzleStarting()
    {
        base.OnPuzzleStarting();
        if (IsCurrentRoundSingle)
        {
            _wasSingleRound = true;
            SetStaminaSuppressed(true);
            MakeStaminaTokensInvalid(SingleTargetIsRight);
        }
        else
        {
            ApplyDoubleDateCoffeeStamina();
        }
        SyncAllBossHolograms();
    }

    public override void OnNextRound()
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (Setup != null && status != null && !status.bonusRound)
        {
            ApplySetupAfterStatusReset(status.roundIndex);
            Game.Session?.Puzzle?.puzzleGrid?.ailmentsContainer?.RePopulate();
        }

        var isSingle = IsCurrentRoundSingle;
        if (_wasSingleRound && !isSingle)
        {
            _wasSingleRound = false;
            RestoreSingleSideVisuals();
            SetStaminaSuppressed(false);
            Patches.RogueSingleStatusAppHandler.ActiveHandler?.RestoreIfApplied();
            RecenterGridAndPhoneInPlace(keepPhoneHidden: true);
        }
        else if (!_wasSingleRound && isSingle)
        {
            _wasSingleRound = true;
        }

        ApplyGridDimensions();
        Game.Session?.Puzzle?.puzzleGrid?.GetExpansion()?.SyncDimensionsBetweenRounds();

        base.OnNextRound();
        if (status != null && status.bonusRound)
        {
            Game.Session.Location.ResetDolls(false);
        }
        else if (isSingle)
        {
            _wasSingleRound = true;
            SetStaminaSuppressed(true);
            MakeStaminaTokensInvalid(SingleTargetIsRight);
        }
        else
        {
            ApplyDoubleDateCoffeeStamina();
        }
        SyncAllBossHolograms();
    }

    public override void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
    {
        bonusDrainDelay = bonusRound ? 0.04f : -1f;
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        affectionGoal = RogueBalanceConfig.GetDateAffectionGoal(
            run,
            DateTypeId,
            roundIndex,
            bonusRound);
    }

    public override bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status?.bonusRound == true)
        {
            label = new PuzzleHeaderLabel(PuzzleHeaderIcon.Daytime, "BONUS");
            return true;
        }
        var round = (status?.roundIndex ?? 0) + 1;
        var regularRounds = Math.Max(1, (Setup?.Pairs?.Count ?? 4) - 1);
        if (IsCurrentRoundSingle)
        {
            label = new PuzzleHeaderLabel(PuzzleHeaderIcon.Alpha, $"SOLO {round}/{regularRounds}");
            return true;
        }
        label = new PuzzleHeaderLabel(PuzzleHeaderIcon.Daytime, $"BOSS {round}/{regularRounds}");
        return true;
    }

    public override void OnRoundOver(PuzzleRoundOverContext context)
    {
        SyncReserveToRun();

        var status = Game.Session.Puzzle.puzzleStatus;
        if (!context.RoundSucceeded)
        {
            context.GameOver = true;
            context.RoundOverCutscene = Content.Cutscenes.BossGauntletCutscenes.BuildFailureCutscene()
                ?? ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossFailure)
                ?? Game.Session.Puzzle.cutsceneFailure;
            return;
        }

        var hasMoreRounds = status.girlListCount >= 2;
        if (hasMoreRounds)
        {
            var closeGrid = ShouldCloseGridForNextRound(status, out var closePhone);
            Content.Cutscenes.BossGauntletCutscenes.PendingCloseGridOnRoundSuccess = closeGrid;
            Content.Cutscenes.BossGauntletCutscenes.PendingClosePhoneOnRoundSuccess = closePhone;

            context.GameOver = false;
            context.RoundOverCutscene = Content.Cutscenes.BossGauntletCutscenes.BuildRoundSuccessCutscene(closeGrid, closePhone)
                ?? ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossSuccess)
                ?? Game.Session.Puzzle.cutsceneSuccessBoss;
            context.NewRoundCutscene = status.girlListCount <= 2
                ? Content.Cutscenes.BossGauntletCutscenes.BuildBonusNewRoundCutscene()
                    ?? ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossBonusNewRound)
                    ?? Game.Session.Puzzle.cutsceneNewroundBossBonus
                : Content.Cutscenes.BossGauntletCutscenes.BuildNewRoundCutscene()
                    ?? ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossNewRound)
                    ?? Game.Session.Puzzle.cutsceneNewroundBoss;
        }
        else
        {
            context.GameOver = true;
            context.RoundOverCutscene = Content.Cutscenes.BossGauntletCutscenes.BuildBonusSuccessCutscene()
                ?? ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossBonusSuccess)
                ?? Game.Session.Puzzle.cutsceneSuccessBonus;
        }
    }

    public override void OnPuzzleEnded(bool succeeded)
    {
        Modding.RogueModInterface.Events.NotifyPuzzleEnded(
            new Modding.RoguePuzzleEndedArgs(RogueSaveManager.CurrentProfile?.ActiveRun, this, succeeded));
        CleanupBossHolograms();
        ClearTemporaryBossPair();
        HidePuzzleGridImmediate();
        RestoreGridDimensions();
        if (IsExitingToHolodeck) return;
        if (HandleSetupPuzzleEnded(succeeded)) return;

        var hotel = ModInterface.GameData.GetLocation(LocationId.HotelRoom);
        Owner.QueueTransition(new GameStateHolodeck.Payload());
        Game.Session.Location.Depart(hotel, null, false);
    }

    private bool ShouldCloseGridForNextRound(PuzzleStatus status, out bool closePhone)
    {
        var currentIsSingle = IsCurrentRoundSingle;
        var nextRoundIndex = status.roundIndex + 1;
        var nextIsBonus = status.girlListCount <= 2;
        var nextPair = Setup?.Pairs != null && nextRoundIndex < Setup.Pairs.Count
            ? Setup.Pairs[nextRoundIndex]
            : null;
        var nextIsSingle = !nextIsBonus && nextPair != null
            && (!IsRealGirl(nextPair.LeftGirl) || !IsRealGirl(nextPair.RightGirl));

        closePhone = currentIsSingle && !nextIsSingle;

        var run = RogueSaveManager.CurrentProfile?.ActiveRun;
        var relicColDelta = Modding.RogueModInterface.Relics.GetGridColumnDelta(run, DateTypeId);
        var relicRowDelta = Modding.RogueModInterface.Relics.GetGridRowDelta(run, DateTypeId);
        var baggageColDelta = nextIsBonus
            ? 0
            : Content.Ailments.MinimalismAilment.GetColumnDeltaForSetup(nextPair?.LeftSetup, nextPair?.RightSetup);

        var nextBaseRows = nextIsSingle ? 8 : PuzzleManager.GRID_ROWS;
        var nextCols = Math.Max(4, BaseGridCols + relicColDelta + baggageColDelta);
        var nextRows = Math.Max(4, nextBaseRows + relicRowDelta);

        var expandedGrid = Game.Session?.Puzzle?.puzzleGrid?.GetExpansion();
        var curCols = expandedGrid != null ? expandedGrid.Cols : (ModInterface.State?.EffectivePuzzleGridCols ?? BaseGridCols);
        var curRows = expandedGrid != null ? expandedGrid.Rows : (ModInterface.State?.EffectivePuzzleGridRows ?? BaseGridRows);

        return closePhone || nextCols != curCols || nextRows != curRows;
    }

    protected override void On_PostMatchReward(AilmentTriggerArgs.PostMatchReward args)
    {
        base.On_PostMatchReward(args);
        if (IsCurrentRoundSingle)
        {
            ApplySingleBrokenHeartRule(args, SingleTargetIsRight);
        }
        else
        {
            ApplyDoubleDateResourceBoosts(args);
        }
    }

    internal void RefreshPhoneAndHudForNewRound()
    {
        ApplyRoguePhoneLocks();
        SyncInitialMoves();
    }

    internal void OnDollLoaded(UiDoll doll, GirlDefinition girlDef, GirlDefinition soulGirlDef)
    {
        if (doll == null) return;
        var isRight = doll == Game.Session?.gameCanvas?.dollRight;
        if (IsBossCharacter(girlDef)
            || (RogueSaveManager.SaveData.HologramAllGirls && Patches.UiDollDialogAndBossPatch.IsRealGirl(girlDef)))
        {
            AttachHologramToDoll(doll, isRight);
        }
        else
        {
            DetachHologramFromDoll(isRight);
        }
    }

    internal HologramDollController GetBossHologram(bool isRight)
        => isRight ? _rightBossHolo : _leftBossHolo;

    internal HologramDollController EnsureBossHologram(UiDoll doll, bool isRight, float initialPower)
    {
        if (doll == null || Plugin.HologramMaterial == null) return null;
        var existing = isRight ? _rightBossHolo : _leftBossHolo;
        if (existing == null || existing.IsDisposed)
        {
            existing = HologramDollController.Attach(doll, Plugin.HologramMaterial, Plugin.HologramShader);
            if (isRight) _rightBossHolo = existing;
            else _leftBossHolo = existing;
        }

        existing?.SetPowerImmediate(initialPower);
        return existing;
    }

    internal void ReleaseBossHolograms()
    {
        CleanupBossHolograms();
    }

    private void SyncAllBossHolograms()
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;
        OnDollLoaded(canvas.dollLeft, canvas.dollLeft?.girlDefinition, canvas.dollLeft?.soulGirlDefinition);
        OnDollLoaded(canvas.dollRight, canvas.dollRight?.girlDefinition, canvas.dollRight?.soulGirlDefinition);
    }

    private static bool IsBossCharacter(GirlDefinition def)
    {
        if (def == null) return false;
        var id = def.ModId();
        if (id == GirlId.Moxie || id == GirlId.Jewn) return true;
        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        return bossPair != null && (def == bossPair.girlDefinitionOne || def == bossPair.girlDefinitionTwo);
    }

    private void AttachHologramToDoll(UiDoll doll, bool isRight)
    {
        if (doll == null || Plugin.HologramMaterial == null) return;
        var existing = isRight ? _rightBossHolo : _leftBossHolo;
        if (existing != null && !existing.IsDisposed)
        {
            existing.SetPowerImmediate(1f);
            return;
        }

        var ctrl = HologramDollController.Attach(doll, Plugin.HologramMaterial, Plugin.HologramShader);
        ctrl?.SetPowerImmediate(1f);
        if (isRight) _rightBossHolo = ctrl;
        else _leftBossHolo = ctrl;
    }

    private void DetachHologramFromDoll(bool isRight)
    {
        var existing = isRight ? _rightBossHolo : _leftBossHolo;
        if (existing == null) return;
        existing.Cleanup();
        UnityEngine.Object.Destroy(existing);
        if (isRight) _rightBossHolo = null;
        else _leftBossHolo = null;
    }

    private void CleanupBossHolograms()
    {
        DetachHologramFromDoll(isRight: false);
        DetachHologramFromDoll(isRight: true);
    }

    private void SetTemporaryBossPair(GirlPairDefinition bossPair)
    {
        if (bossPair == null || Game.Session?.Location == null || F_CURRENT_PAIR == null) return;
        F_CURRENT_PAIR.SetValue(Game.Session.Location, bossPair);
        _setTemporaryBossPair = true;
    }

    private void ClearTemporaryBossPair()
    {
        if (!_setTemporaryBossPair) return;
        _setTemporaryBossPair = false;
        if (Game.Session?.Location != null && F_CURRENT_PAIR != null)
        {
            F_CURRENT_PAIR.SetValue(Game.Session.Location, null);
        }
    }
}
