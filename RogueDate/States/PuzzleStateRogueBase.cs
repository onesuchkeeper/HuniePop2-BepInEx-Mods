using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using HarmonyLib;
using Hp2BaseMod;
using Hp2BaseMod.Ui;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;
using SingleCore;
using UnityEngine;

namespace RogueDate.States;

/// <summary>
/// Shared puzzle behavior for all Rogue Date encounters (Single, Double, and Nymphojinn Gauntlet):
/// manages the two-pool move counter, run-scoped Smoothie/Talk token stat multipliers,
/// cellphone disablement, in-place puzzle start, and visible puzzle grid reveal.
/// </summary>
public abstract class PuzzleStateRogueBase : PuzzleStateBase
{
    public static PuzzleStateRogueBase ActiveInstance { get; private set; }
    public static RogueMovePoolTracker ActiveMoveTracker { get; private set; }
    public static int LastFinishedReserveMoves { get; private set; }

    private static readonly MethodInfo M_END_PUZZLE = AccessTools.Method(typeof(PuzzleManager), "EndPuzzle");

    private bool _disposed;
    private int _lastSyncedTotal;
    private PuzzleMovePoolHud _hud;
    private bool _inPlaceMode;
    private bool _dateGreetingPlayed;
    private bool _zeroMoveAlertActive;
    private Tween _zeroMovePulseTween;
    private bool _hasSavedGridDimensions;
    private int _savedGridCols;
    private int _savedGridRows;
    private bool _dropZoneShifted;
    private bool _dropZoneTargetIsRight;
    public virtual RelativeId DateTypeId => DateTypes.Double;
    public IRogueDateType DateType => RogueModInterface.DateTypes.Get(DateTypeId);
    public virtual bool IsCurrentRoundSingle => false;
    public virtual bool SingleTargetIsRight => true;
    protected bool IsExitingToHolodeck { get; private set; }
    protected RogueMovePoolTracker MoveTracker { get; private set; }
    protected virtual int GridShiftDirection => 0;
    protected virtual int BaseGridCols => PuzzleManager.GRID_COLS;
    protected virtual int BaseGridRows => PuzzleManager.GRID_ROWS;

    protected PuzzleStateRogueBase(IGameStateLocation owner) : base(owner)
    {
        ActiveInstance = this;

        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var startInDate = RogueBalanceConfig.GetStartingInDateMoves(run);
        var startReserve = run?.ReserveMoves ?? RogueBalanceConfig.BASE_STARTING_RESERVE_MOVES;
        MoveTracker = new RogueMovePoolTracker(startInDate, startReserve);
        ActiveMoveTracker = MoveTracker;

        var ailmentManager = Game.Session.Ailment.GetExpansion();
        ailmentManager.PreAilmentEnable += On_PreAilmentEnable;
        ailmentManager.PostMatchReward += On_PostMatchReward;
        ailmentManager.ResourceChanged += On_ResourceChanged;
        ailmentManager.PostMove += On_PostMove;
        ModInterface.Events.RequestGirlStateTransition += On_RequestGirlStateTransition;

        if (Game.Session?.Location != null)
        {
            Game.Session.Location.GetExpansion().LocationDepartSequence += On_LocationDepartSequence;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;

        if (disposing)
        {
            if (ReferenceEquals(ActiveInstance, this))
            {
                ActiveInstance = null;
            }

            KillZeroMoveAlert();
            var activePhase = RogueSaveManager.CurrentProfile?.ActiveRun != null
                ? RogueModInterface.Phases.Get(RogueSaveManager.CurrentProfile.ActiveRun.PhaseId)
                : null;
            var keepInPlaceHolos = activePhase?.PreserveInPlaceHologramsOnPuzzleExit == true;
            if (!keepInPlaceHolos)
            {
                Patches.UiDollDialogAndBossPatch.DetachNonBossHologramsOnExit();
            }

            if (_hud != null)
            {
                UnityEngine.Object.Destroy(_hud.gameObject);
                _hud = null;
            }

            RestoreSingleSideVisuals();
            SetStaminaSuppressed(false);
            RestoreGridDimensions();
            RestoreGridAndPhonePosition();

            if (Game.Session?.Location != null)
            {
                Game.Session.Location.GetExpansion().LocationDepartSequence -= On_LocationDepartSequence;
            }

            if (ReferenceEquals(ActiveMoveTracker, MoveTracker))
            {
                ActiveMoveTracker = null;
            }

            ModInterface.Events.RequestGirlStateTransition -= On_RequestGirlStateTransition;

            if (Game.Session?.Ailment != null)
            {
                var ailmentManager = Game.Session.Ailment.GetExpansion();
                ailmentManager.PreAilmentEnable -= On_PreAilmentEnable;
                ailmentManager.PostMatchReward -= On_PostMatchReward;
                ailmentManager.ResourceChanged -= On_ResourceChanged;
                ailmentManager.PostMove -= On_PostMove;
            }

            UiHudSuppressionUtility.SetVanillaPhoneAppsLocked(false, hideOpenButton: false);
            UiHudSuppressionUtility.SetVanillaHeaderSuppressed(false);
        }

        base.Dispose(disposing);
    }

    public override bool ProcessesLocationArriveBundles => false;
    public override bool AllowsForfeit => false;
    public override bool UnlocksStylesAfterRewards => false;
    public override bool UnlocksStylesAfterRoundClear => false;
    public override bool IsBonusRound(int roundIndex, int girlsRemaining) => false;
    public override PuzzleStatusType ConditionDateType => PuzzleStatusType.NORMAL;

    public override bool TryResolveDollStyles(ResolveDollStylesArgs args)
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        var roundIdx = status?.roundIndex ?? 0;
        ApplyConfiguredDollStyles(args, roundIdx);

        if (status?.bonusRound == true)
        {
            var canvas = Game.Session?.gameCanvas;
            if (canvas != null)
            {
                if (IsRealGirl(status.girlStatusLeft?.girlDefinition))
                {
                    RogueGirlStyleHelper.TryApplyBonusRoundNudeOutfit(canvas.dollLeft, status.girlStatusLeft.girlDefinition);
                }
                if (IsRealGirl(status.girlStatusRight?.girlDefinition))
                {
                    RogueGirlStyleHelper.TryApplyBonusRoundNudeOutfit(canvas.dollRight, status.girlStatusRight.girlDefinition);
                }
            }
        }

        return true;
    }

    public override int GetInitialMoves(SettingDifficulty difficulty) => MoveTracker.TotalMoves;

    public override int GetMaxMoves(SettingDifficulty difficulty)
        => Math.Max(MoveTracker.TotalMoves + 99, 999);

    public override int GetPostRewardFruitCount(int baseFruitCount, out bool failed)
    {
        failed = Game.Session?.Puzzle?.puzzleGrid?.roundState == PuzzleRoundState.FAILURE;
        if (failed || (DateType?.IsBossEncounter ?? false)) return 0;

        var focusedCount = GetSideFruitCount(focusedSide: true);
        var unfocusedCount = GetSideFruitCount(focusedSide: false);
        return 2 * Math.Max(focusedCount, unfocusedCount);
    }

    public override void GetPostRewardFruits(int rewardIndex, out ItemDefinition forFocused, out ItemDefinition forUnfocused)
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status == null || (DateType?.IsBossEncounter ?? false))
        {
            forFocused = null;
            forUnfocused = null;
            return;
        }

        forFocused = IsRealGirl(status.girlStatusFocused?.girlDefinition) && rewardIndex < GetSideFruitCount(focusedSide: true)
            ? status.girlStatusFocused.girlDefinition.GetExpansion().GetRandomFruit()
            : null;
        forUnfocused = IsRealGirl(status.girlStatusUnfocused?.girlDefinition) && rewardIndex < GetSideFruitCount(focusedSide: false)
            ? status.girlStatusUnfocused.girlDefinition.GetExpansion().GetRandomFruit()
            : null;
    }

    private int GetSideFruitCount(bool focusedSide)
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        var girlStatus = focusedSide ? status?.girlStatusFocused : status?.girlStatusUnfocused;
        if (!IsRealGirl(girlStatus?.girlDefinition)) return 0;

        var run = RogueSaveManager.CurrentProfile?.ActiveRun;
        var girlState = run?.GetGirl(girlStatus.girlDefinition.ModId());
        return RogueBalanceConfig.GetPostDateFruitCountForGirl(run, DateType, girlState);
    }

    public override bool TryConsumePostRewardFruit(ItemDefinition fruitItem)
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        if (run != null && fruitItem != null)
        {
            var tokenId = RogueQuestionHelper.AffectionTypeToRelativeId(fruitItem.affectionType);
            run.AddCurrency(tokenId, 1);
        }
        return true;
    }

    protected static bool IsRealGirl(GirlDefinition girlDef)
        => SingleDollLayoutHelper.IsRealGirl(girlDef);

    /// <summary>
    /// Starts the puzzle at the current location without departing/fading the background.
    /// Prepares puzzle status, updates dolls if needed, and fades in the puzzle grid.
    /// </summary>
    public void BeginInPlace(LocationDefinition currentLocation)
    {
        _inPlaceMode = true;
        var arriveArgs = new LocationArriveArgs
        {
            locationDef = currentLocation,
            girlPairDef = null,
            sidesFlipped = false,
            initialArrive = false,
            cellphoneOnLeft = GridShiftDirection < 0
        };

        OnLocationArrived(arriveArgs);
        PrepareDollsInPlace();
        ApplyRoguePhoneLocks();

        if (_hud == null)
        {
            _hud = PuzzleMovePoolHud.AttachToCanvas(ExitPuzzleRunToHolodeck);
        }

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid != null)
        {
            InPlacePuzzleTransition.SyncPuzzleGridBeforeShow(puzzleGrid, repopulateAilments: true);
            ShowPuzzleGridAndStart(puzzleGrid, GridShiftDirection);
        }
        else
        {
            Game.Session?.Puzzle?.StartPuzzle();
        }
    }

    protected virtual void PrepareDollsInPlace()
    {
    }

    protected static void SyncPuzzleGridDimensionsBeforeShow(UiPuzzleGrid puzzleGrid)
        => InPlacePuzzleTransition.SyncPuzzleGridBeforeShow(puzzleGrid, repopulateAilments: false);

    protected static void ShowPuzzleGridAndStart(UiPuzzleGrid puzzleGrid, int gridShiftDirection)
    {
        InPlacePuzzleTransition.ShowPuzzleGridAndStart(
            puzzleGrid,
            gridShiftDirection,
            onBeforeSlidePhone: () =>
            {
                ApplyRoguePhoneLocks();
                var statusApp = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppStatus>(true);
                var singleHandler = ModInterface.Ui.StatusApp.GetSession(statusApp) as Patches.RogueSingleStatusAppHandler;
                singleHandler?.ApplySingleLayout();
            },
            customDollReveal: EnsureDollVisibleInSequence,
            onStarted: () =>
            {
                ModInterface.Log.Message("RogueDate: ShowPuzzleGridAndStart complete -> StartPuzzle.");
                Game.Session?.Puzzle?.StartPuzzle();
            });
    }

    private static void EnsureDollVisibleInSequence(Sequence seq, UiDoll doll, DollPositionType targetPosType)
    {
        if (doll?.slideLayer == null || !IsRealGirl(doll.girlDefinition)) return;
        var holo = HologramDollController.GetActive(doll);
        var hiddenX = doll.GetPositionByType(DollPositionType.HIDDEN).x;
        var isAtHidden = Mathf.Abs(doll.slideLayer.anchoredPosition.x - hiddenX) < 120f;

        if (holo != null)
        {
            if (isAtHidden)
            {
                doll.slideLayer.anchoredPosition = doll.GetPositionByType(targetPosType);
            }
            if (holo.Power <= 0.001f)
            {
                if (Plugin.HologramOpenSfxClip != null)
                {
                    seq.InsertCallback(0f, () =>
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, doll.pauseDefinition, 1f));
                }
                holo.AddFlickerInTweens(seq, 0f);
            }
            else if (!isAtHidden && targetPosType == DollPositionType.INNER)
            {
                seq.Insert(0f, doll.slideLayer
                    .DOAnchorPos(doll.GetPositionByType(targetPosType), 0.45f, false)
                    .SetEase(Ease.OutCubic));
            }
            return;
        }

        InPlacePuzzleTransition.EnsureDollVisible(seq, doll, targetPosType);
    }

    private static void RestoreGridAndPhonePosition()
        => InPlacePuzzleTransition.RestoreGridAndPhonePosition();

    private void On_LocationDepartSequence(LocationDepartSequenceArgs args)
    {
        if (_hud != null)
        {
            _hud.HideForTransition();
        }

        var canvas = Game.Session?.gameCanvas;
        if (canvas != null && args != null)
        {
            var holoLeft = HologramDollController.GetActive(canvas.dollLeft);
            var holoRight = HologramDollController.GetActive(canvas.dollRight);
            if (holoLeft != null) args.SlideLeftDollOut = false;
            if (holoRight != null) args.SlideRightDollOut = false;

            if (args.Sequence != null)
            {
                if (holoLeft != null || holoRight != null)
                {
                    args.Sequence.InsertCallback(0f, () =>
                    {
                        if (Plugin.HologramCloseSfxClip != null)
                        {
                            var pauseDef = canvas.dollLeft?.pauseDefinition ?? canvas.dollRight?.pauseDefinition;
                            Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, pauseDef, 1f);
                        }
                    });
                    holoLeft?.AddFlickerOutTweens(args.Sequence, 0f);
                    holoRight?.AddFlickerOutTweens(args.Sequence, 0.05f);
                }

                if (canvas.cellphone != null)
                {
                    args.Sequence.Insert(0f, canvas.cellphone.rectTransform
                        .DOAnchorPosY(canvas.cellphone.yValues.x, 0.45f, false)
                        .SetEase(Ease.InCubic));
                }
            }
        }
    }

    protected void HidePuzzleGridImmediate()
    {
        if (_hud != null)
        {
            _hud.HideForTransition();
            UnityEngine.Object.Destroy(_hud.gameObject, 0.38f);
            _hud = null;
        }

        var canvas = Game.Session?.gameCanvas;
        if (canvas?.cellphone != null)
        {
            var singleHandler = ModInterface.Ui.StatusApp.GetSession(canvas.cellphone.GetComponentInChildren<UiCellphoneAppStatus>(true)) as Patches.RogueSingleStatusAppHandler;
            singleHandler?.RestoreIfApplied();
        }

        InPlacePuzzleTransition.HidePuzzleGridImmediate(onNoPhoneFallback: RestoreGridDimensions);
    }

    public override void OnArrivalCompleted(ArrivalCompletedArgs args)
    {
        if (HasExplicitCutsceneOverride(PuzzleCutsceneSlot.Intro))
        {
            args.ArrivalCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Intro, null);
            ModInterface.Log.Message($"RogueDate: Playing explicit arrival cutscene '{args.ArrivalCutscene?.name ?? "null"}'.");
            return;
        }

        // Never fall back to vanilla cutsceneIntro (which expects vanilla pairs);
        // OnLocationSettled handles showing the puzzle grid cleanly.
        args.ArrivalCutscene = null;
    }

    public override void OnLocationSettled(LocationSettledArgs args)
    {
        ModInterface.Log.Message($"RogueDate: Puzzle OnLocationSettled ({GetType().Name}).");
        ApplyRoguePhoneLocks();
        if (_hud == null)
        {
            _hud = PuzzleMovePoolHud.AttachToCanvas(ExitPuzzleRunToHolodeck);
        }

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid != null)
        {
            SyncPuzzleGridDimensionsBeforeShow(puzzleGrid);
            puzzleGrid.ailmentsContainer.Deactivate();
            puzzleGrid.ailmentsContainer.Activate();
            puzzleGrid.ailmentsContainer.RePopulate();
            ShowPuzzleGridAndStart(puzzleGrid, GridShiftDirection);
        }
        else
        {
            Game.Session.Puzzle.StartPuzzle();
        }
    }

    public override void OnPuzzleStarting()
    {
        base.OnPuzzleStarting();
        ApplyRoguePhoneLocks();
        SyncInitialMoves();
        Patches.UiDollDialogAndBossPatch.RefreshLiveDollHolograms();

        if (_hud == null)
        {
            _hud = PuzzleMovePoolHud.AttachToCanvas(ExitPuzzleRunToHolodeck);
        }

        if (!_dateGreetingPlayed && !(DateType?.IsBossEncounter ?? false))
        {
            _dateGreetingPlayed = true;
            PlayDateStartGreeting();
        }

        RogueModInterface.Events.NotifyPuzzleStarting(
            new RoguePuzzleLifecycleArgs(RogueSaveManager.CurrentProfile?.ActiveRun, this));
    }

    private static void PlayDateStartGreeting()
    {
        var locMgr = Game.Session?.Location;
        var canvas = Game.Session?.gameCanvas;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        var currentLoc = locMgr?.currentLocation;
        if (canvas == null || status == null || currentLoc == null) return;

        UiDoll primary = null;
        UiDoll secondary = null;
        if (IsRealGirl(status.girlStatusFocused?.girlDefinition))
        {
            primary = canvas.GetDoll(status.altGirlFocused);
            if (IsRealGirl(status.girlStatusUnfocused?.girlDefinition))
            {
                secondary = canvas.GetDoll(!status.altGirlFocused);
            }
        }
        else if (IsRealGirl(status.girlStatusUnfocused?.girlDefinition))
        {
            primary = canvas.GetDoll(!status.altGirlFocused);
        }

        var dtDateGreeting = locMgr.dtDateGreeting;
        var locId = currentLoc.ModId();
        var candidates = new[] { primary, secondary };
        if (dtDateGreeting != null)
        {
            foreach (var candidate in candidates)
            {
                if (candidate?.girlDefinition == null) continue;
                var girlExp = candidate.girlDefinition.GetExpansion();
                if (girlExp?.DateGreetingLocIdToDtIndex != null
                    && girlExp.DateGreetingLocIdToDtIndex.TryGetIndex(locId, out var dtIdx)
                    && GameStateHolodeck.HasDialogLineAt(candidate.girlDefinition, dtDateGreeting, dtIdx))
                {
                    candidate.ReadDialogTrigger(dtDateGreeting, DialogLineFormat.PASSIVE, dtIdx);
                    return;
                }
            }
        }

        var dtGreetings = locMgr.dtGreetings;
        if (primary?.girlDefinition != null && dtGreetings != null && dtGreetings.Length > 0)
        {
            DialogTriggerDefinition fallbackTrigger;
            if (primary.girlDefinition.ModId() == ExternalIds.Celeste)
            {
                fallbackTrigger = GameStateHolodeck.GetCelesteGreetingTrigger(primary.girlDefinition, dtGreetings);
            }
            else
            {
                var greetingIdx = Mathf.Clamp((Game.Persistence?.playerFile?.daytimeElapsed ?? 0) % 4, 0, dtGreetings.Length - 1);
                fallbackTrigger = dtGreetings[greetingIdx];
            }

            if (fallbackTrigger != null && GameStateHolodeck.HasDialogLines(primary.girlDefinition, fallbackTrigger))
            {
                primary.ReadDialogTrigger(fallbackTrigger, DialogLineFormat.PASSIVE, -1);
            }
        }
    }

    public override void OnNextRound()
    {
        base.OnNextRound();
        ApplyRoguePhoneLocks();
        if (Game.Session?.Puzzle?.puzzleStatus?.bonusRound == true)
        {
            var statusApp = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppStatus>(true);
            SyncAppStatusMoveRollers(statusApp, instant: true);
            return;
        }
        var run = RogueSaveManager.CurrentProfile?.ActiveRun;
        MoveTracker.ResetForNextRound(RogueBalanceConfig.GetStartingInDateMoves(run));
        SyncInitialMoves();
    }

    protected void ApplyGridDimensions()
    {
        if (ModInterface.State == null) return;
        if (!_hasSavedGridDimensions)
        {
            _savedGridCols = ModInterface.State.PuzzleGridCols;
            _savedGridRows = ModInterface.State.PuzzleGridRows;
            _hasSavedGridDimensions = true;
        }

        var run = RogueSaveManager.CurrentProfile?.ActiveRun;
        var colDelta = RogueModInterface.Relics.GetGridColumnDelta(run, DateTypeId)
            + Content.Ailments.MinimalismAilment.GetColumnDeltaForStatus(Game.Session?.Puzzle?.puzzleStatus);
        var rowDelta = RogueModInterface.Relics.GetGridRowDelta(run, DateTypeId);
        ModInterface.State.PuzzleGridCols = Math.Max(4, BaseGridCols + colDelta);
        ModInterface.State.PuzzleGridRows = Math.Max(4, BaseGridRows + rowDelta);
    }

    protected void RestoreGridDimensions()
    {
        if (!_hasSavedGridDimensions) return;
        _hasSavedGridDimensions = false;

        if (ModInterface.State != null)
        {
            ModInterface.State.PuzzleGridCols = _savedGridCols;
            ModInterface.State.PuzzleGridRows = _savedGridRows;
        }
    }

    protected static void ApplyRoguePhoneLocks()
    {
        UiHudSuppressionUtility.SetVanillaPhoneAppsLocked(true, hideOpenButton: true);
        var statusApp = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppStatus>(true);
        if (statusApp != null)
        {
            EnsureReserveMovesRoller(statusApp);
        }

        // Keep vanilla header hidden since PuzzleMovePoolHud replaces the top bar during Rogue dates
        UiHudSuppressionUtility.SetVanillaHeaderSuppressed(true);
    }

    protected void ExitPuzzleRunToHolodeck()
    {
        IsExitingToHolodeck = true;
        if (Game.Session?.Puzzle != null && Game.Session.Puzzle.isPuzzleActive)
        {
            M_END_PUZZLE?.Invoke(Game.Session.Puzzle, null);
        }
        HidePuzzleGridImmediate();

        UiHudSuppressionUtility.SetVanillaPhoneAppsLocked(false, hideOpenButton: false);
        var statusApp = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppStatus>(true);
        RestoreStatusOpenButton(statusApp);
        UiHudSuppressionUtility.SetVanillaHeaderSuppressed(false);

        var holodeckLoc = ModInterface.GameData.GetLocation(Locations.Holodeck);
        if (holodeckLoc == null) return;

        var current = ModInterface.GameState.CurrentState as IGameStateLocation ?? Owner;
        current.QueueTransition(new GameStateHolodeck.Payload());
        Game.Session.Location.Depart(holodeckLoc, null, false);
    }

    protected void SyncInitialMoves()
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status == null) return;
        _lastSyncedTotal = MoveTracker.TotalMoves;
        status.movesRemaining = _lastSyncedTotal;
        var statusApp = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppStatus>(true);
        SyncAppStatusMoveRollers(statusApp, instant: true);
    }

    protected void SyncMovesWithStatus()
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status == null) return;

        var current = status.movesRemaining;
        var delta = current - _lastSyncedTotal;
        if (delta != 0)
        {
            MoveTracker.ApplyDelta(delta);
            var expected = MoveTracker.TotalMoves;
            if (status.movesRemaining != expected)
            {
                status.movesRemaining = expected;
            }
            _lastSyncedTotal = expected;
        }

        var statusApp = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppStatus>(true);
        SyncAppStatusMoveRollers(statusApp, instant: false);
    }

    private const string RESERVE_ROLLER_NAME = "RogueReserveMovesRoller";

    private static int GetCurrentReserveMoves()
    {
        if (ModInterface.GameState.CurrentState is PuzzleStateRogueBase puzzleState && puzzleState.MoveTracker != null)
        {
            return puzzleState.MoveTracker.ReserveMoves;
        }
        return RogueSaveManager.CurrentProfile?.ActiveRun?.ReserveMoves ?? 0;
    }

    private static void EnsureReserveMovesRoller(UiCellphoneAppStatus statusApp)
    {
        if (statusApp == null || statusApp.groupCenter == null || statusApp.movesRoller == null) return;

        var existing = statusApp.groupCenter.Find(RESERVE_ROLLER_NAME);
        MeterRollerBehavior reserveRoller;
        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            reserveRoller = existing.GetComponent<MeterRollerBehavior>();
        }
        else
        {
            var clone = UnityEngine.Object.Instantiate(statusApp.movesRoller.gameObject, statusApp.groupCenter);
            clone.name = RESERVE_ROLLER_NAME;
            var cloneRt = clone.GetComponent<RectTransform>();
            var openRt = statusApp.openButtonBehavior != null
                ? statusApp.openButtonBehavior.GetComponent<RectTransform>()
                : null;
            cloneRt.localScale = Vector3.one;
            if (openRt != null)
            {
                cloneRt.anchorMin = openRt.anchorMin;
                cloneRt.anchorMax = openRt.anchorMax;
                cloneRt.pivot = openRt.pivot;
                cloneRt.anchoredPosition = openRt.anchoredPosition;
                cloneRt.sizeDelta = openRt.sizeDelta;
            }
            else
            {
                cloneRt.anchoredPosition = new Vector2(0f, -167f);
            }

            reserveRoller = clone.GetComponent<MeterRollerBehavior>();
            if (reserveRoller != null)
            {
                reserveRoller.valueName = "RESERVE";
                if (reserveRoller.nameLabel != null)
                {
                    reserveRoller.nameLabel.text = "RESERVE";
                }
            }

            var texts = clone.GetComponentsInChildren<UnityEngine.UI.Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && string.Equals(texts[i].text?.Trim(), "MOVES", StringComparison.OrdinalIgnoreCase))
                {
                    texts[i].text = "RESERVE";
                }
            }

            var tmps = clone.GetComponentsInChildren<TMPro.TMP_Text>(true);
            for (var i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] != null && string.Equals(tmps[i].text?.Trim(), "MOVES", StringComparison.OrdinalIgnoreCase))
                {
                    tmps[i].text = "RESERVE";
                }
            }
        }

        reserveRoller?.Reset(GetCurrentReserveMoves(), 999);
    }

    internal void SyncAppStatusMoveRollers(UiCellphoneAppStatus statusApp, bool instant)
    {
        if (statusApp == null || MoveTracker == null) return;

        var isBonusRound = Game.Session?.Puzzle?.puzzleStatus?.bonusRound == true;
        if (isBonusRound)
        {
            if (statusApp.movesRoller != null)
            {
                statusApp.movesRoller.Lock(string.Empty);
            }
            var rTr = statusApp.groupCenter != null ? statusApp.groupCenter.Find(RESERVE_ROLLER_NAME) : null;
            var rRoller = rTr != null ? rTr.GetComponent<MeterRollerBehavior>() : null;
            if (rRoller != null)
            {
                rRoller.Lock(string.Empty);
            }
            _zeroMoveAlertActive = false;
            KillZeroMoveAlert();
            if (rTr != null) rTr.localScale = Vector3.one;
            return;
        }

        if (statusApp.movesRoller != null)
        {
            var baseInDate = Math.Max(1, RogueBalanceConfig.GetStartingInDateMoves(RogueSaveManager.CurrentProfile?.ActiveRun));
            var maxInDate = Math.Max(baseInDate, MoveTracker.InDateMoves);
            if (instant)
            {
                statusApp.movesRoller.Reset(MoveTracker.InDateMoves, maxInDate);
            }
            else
            {
                statusApp.movesRoller.maxValue = maxInDate;
                statusApp.movesRoller.RollTo(MoveTracker.InDateMoves, false, false);
            }
        }

        if (statusApp.groupCenter != null)
        {
            var tr = statusApp.groupCenter.Find(RESERVE_ROLLER_NAME);
            if (tr == null)
            {
                EnsureReserveMovesRoller(statusApp);
                tr = statusApp.groupCenter.Find(RESERVE_ROLLER_NAME);
            }

            var reserveRoller = tr != null ? tr.GetComponent<MeterRollerBehavior>() : null;
            if (reserveRoller != null)
            {
                if (instant)
                {
                    reserveRoller.Reset(MoveTracker.ReserveMoves, 999);
                }
                else
                {
                    reserveRoller.RollTo(MoveTracker.ReserveMoves, false, false);
                }
            }
        }

        UpdateZeroMoveVisualAlert(statusApp);
    }

    private void UpdateZeroMoveVisualAlert(UiCellphoneAppStatus statusApp)
    {
        if (statusApp == null || MoveTracker == null) return;
        var isZero = MoveTracker.InDateMoves <= 0 && MoveTracker.ReserveMoves > 0;
        var movesBg = statusApp.movesRoller != null ? statusApp.movesRoller.GetComponent<UnityEngine.UI.Image>() : null;
        var reserveTr = statusApp.groupCenter != null ? statusApp.groupCenter.Find(RESERVE_ROLLER_NAME) : null;
        var reserveBg = reserveTr != null ? reserveTr.GetComponent<UnityEngine.UI.Image>() : null;

        if (isZero)
        {
            if (movesBg != null) movesBg.color = new Color(1f, 0.50f, 0.42f, 1f);
            if (reserveBg != null) reserveBg.color = new Color(1f, 0.72f, 0.45f, 1f);
            if (statusApp.movesRoller?.valueLabelPro != null)
            {
                statusApp.movesRoller.valueLabelPro.color = new Color(1f, 0.38f, 0.32f, 1f);
            }

            if (!_zeroMoveAlertActive)
            {
                _zeroMoveAlertActive = true;
                KillZeroMoveAlert();
                if (reserveTr != null)
                {
                    reserveTr.localScale = Vector3.one;
                    _zeroMovePulseTween = reserveTr.DOScale(new Vector3(1.08f, 1.08f, 1f), 0.42f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetTarget(reserveTr);
                    _zeroMovePulseTween.Play();
                }
            }
        }
        else if (_zeroMoveAlertActive || (movesBg != null && movesBg.color != Color.white))
        {
            _zeroMoveAlertActive = false;
            KillZeroMoveAlert();
            if (movesBg != null) movesBg.color = Color.white;
            if (reserveBg != null) reserveBg.color = Color.white;
            if (statusApp.movesRoller?.valueLabelPro != null)
            {
                statusApp.movesRoller.valueLabelPro.color = new Color(1f, 0.9882353f, 0.92941177f, 1f);
            }
            if (reserveTr != null) reserveTr.localScale = Vector3.one;
        }
    }

    private void KillZeroMoveAlert()
    {
        if (_zeroMovePulseTween != null && _zeroMovePulseTween.active)
        {
            _zeroMovePulseTween.Kill(false);
        }
        _zeroMovePulseTween = null;
    }

    internal static void RestoreStatusOpenButton(UiCellphoneAppStatus statusApp)
    {
        if (statusApp == null) return;

        var movesBg = statusApp.movesRoller != null ? statusApp.movesRoller.GetComponent<UnityEngine.UI.Image>() : null;
        if (movesBg != null) movesBg.color = Color.white;
        if (statusApp.movesRoller?.valueLabelPro != null)
        {
            statusApp.movesRoller.valueLabelPro.color = new Color(1f, 0.9882353f, 0.92941177f, 1f);
        }

        var reserveTr = statusApp.groupCenter != null ? statusApp.groupCenter.Find(RESERVE_ROLLER_NAME) : null;
        if (reserveTr != null)
        {
            DOTween.Kill(reserveTr, false);
            UnityEngine.Object.Destroy(reserveTr.gameObject);
        }

        if (statusApp.openButtonBehavior != null)
        {
            statusApp.openButtonBehavior.gameObject.SetActive(true);
            statusApp.openButtonBehavior.Enable();
        }
    }

    protected void SyncReserveToRun()
    {
        SyncMovesWithStatus();
        LastFinishedReserveMoves = MoveTracker.ReserveMoves;
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        if (run != null)
        {
            run.ReserveMoves = MoveTracker.ReserveMoves;
        }
    }

    protected bool IsInPlaceMode => _inPlaceMode;

    private void On_PostMove(AilmentTriggerArgs.PostMove args)
    {
        RogueModInterface.Events.NotifyPostMove(
            new RoguePuzzleMoveArgs(RogueSaveManager.CurrentProfile?.ActiveRun, this, args));
        SyncMovesWithStatus();
    }

    private void On_ResourceChanged(AilmentTriggerArgs.ResourceChanged args)
    {
        RogueModInterface.Events.NotifyResourceChanged(
            new RoguePuzzleResourceArgs(RogueSaveManager.CurrentProfile?.ActiveRun, this, args));
        SyncMovesWithStatus();
    }

    protected virtual void On_PostMatchReward(AilmentTriggerArgs.PostMatchReward args)
    {
        if (args?.Rewards == null) return;
        var run = RogueSaveManager.CurrentProfile?.ActiveRun;
        if (run == null) return;

        var statusExp = Game.Session.Puzzle.puzzleStatus.GetExpansion();
        var bonusAffection = 0;

        for (var i = 0; i < args.Rewards.Count; i++)
        {
            var entry = args.Rewards[i];
            var res = entry.Reward?.TokenDefinition?.PuzzleResource;
            if (res == null) continue;

            if (RogueTokenResourceHelper.TryGetAffectionId(res.Id, out var affectionId))
            {
                var statLevel = run.GetTokenStatLevel(affectionId);
                if (statLevel > 0 && entry.Reward.ResourceValue > 0)
                {
                    var extra = Mathf.Max(1, Mathf.RoundToInt(entry.Reward.ResourceValue * (0.12f * statLevel)));
                    entry.Reward.ResourceValue += extra;
                    bonusAffection += extra;
                }
            }
        }

        if (bonusAffection > 0)
        {
            statusExp.AddResourceValue(
                PuzzleResourceId.AffectionTalent,
                bonusAffection,
                args.StatusGirl?.altGirl ?? true);
        }

        RogueModInterface.Events.NotifyPostMatchReward(new RoguePuzzleMatchArgs(run, this, args));

        SyncMovesWithStatus();
    }

    protected void ApplySingleSideVisuals(bool targetIsRight)
        => SingleDollLayoutHelper.ApplySingleSideVisuals(targetIsRight, ref _dropZoneShifted, ref _dropZoneTargetIsRight);

    protected void RestoreSingleSideVisuals()
        => SingleDollLayoutHelper.RestoreSingleSideVisuals(ref _dropZoneShifted, _dropZoneTargetIsRight);

    protected void RecenterGridAndPhoneInPlace(bool keepPhoneHidden = false)
        => InPlacePuzzleTransition.RecenterGridAndPhoneInPlace(keepPhoneHidden);

    protected static void SetStaminaSuppressed(bool suppressed)
        => SingleDatePuzzleRulesHelper.SetStaminaSuppressed(suppressed, suppressUpsetWarning: true);

    protected static void MakeStaminaTokensInvalid(bool targetIsRight)
        => SingleDatePuzzleRulesHelper.MakeStaminaTokensInvalid(targetIsRight);

    protected static void ApplySingleBrokenHeartRule(AilmentTriggerArgs.PostMatchReward args, bool targetIsRight)
    {
        if (args?.Rewards == null || Game.Session?.Puzzle?.puzzleStatus?.bonusRound == true) return;

        // HP1 Broken Heart rule: reduce accumulated Affection on single dates while entering 1-turn pseudo-upset.
        SingleDatePuzzleRulesHelper.ApplyBrokenHeartAffectionLoss(args, 0.12f, targetIsRight);
    }

    private void On_RequestGirlStateTransition(GirlStateTransitionArgs args)
    {
        if (IsCurrentRoundSingle && args != null && args.TargetStateId == PuzzleStatusGirlStateId.Upset)
        {
            args.TargetStateId = SingleCoreIds.PuzzleStatusGirlStates.SingleUpset;
        }
    }

    private void On_PreAilmentEnable(AilmentTriggerArgs.PreAilmentEnable args)
    {
        if (!IsCurrentRoundSingle || args?.Ailment?.definition == null) return;

        if (SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(args.Ailment.definition))
        {
            args.Cancel = true;
        }
    }

    protected static void ApplyDoubleDateResourceBoosts(AilmentTriggerArgs.PostMatchReward args)
    {
        if (args?.Rewards == null) return;

        var statusExp = Game.Session.Puzzle.puzzleStatus.GetExpansion();
        var sentimentExtra = 0;
        var passionExtra = 0;

        for (var i = 0; i < args.Rewards.Count; i++)
        {
            var entry = args.Rewards[i];
            var resId = entry.Reward?.TokenDefinition?.PuzzleResource?.Id;
            if (!resId.HasValue || entry.Reward.ResourceValue <= 0) continue;

            if (resId.Value == PuzzleResourceId.Sentiment)
            {
                var add = Mathf.Max(1, Mathf.RoundToInt(entry.Reward.ResourceValue * (RogueBalanceConfig.DOUBLE_DATE_SENTIMENT_MULT - 1f)));
                entry.Reward.ResourceValue += add;
                sentimentExtra += add;
            }
            else if (resId.Value == PuzzleResourceId.Passion)
            {
                var add = Mathf.Max(1, Mathf.RoundToInt(entry.Reward.ResourceValue * (RogueBalanceConfig.DOUBLE_DATE_PASSION_MULT - 1f)));
                entry.Reward.ResourceValue += add;
                passionExtra += add;
            }
        }

        var altGirl = args.StatusGirl?.altGirl ?? true;
        if (sentimentExtra > 0) statusExp.AddResourceValue(PuzzleResourceId.Sentiment, sentimentExtra, altGirl);
        if (passionExtra > 0) statusExp.AddResourceValue(PuzzleResourceId.Passion, passionExtra, altGirl);
    }

    protected void ApplyDoubleDateCoffeeStamina()
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (run == null || status == null) return;

        ApplySideStamina(run, DateType, status.girlStatusLeft);
        ApplySideStamina(run, DateType, status.girlStatusRight);
    }

    private static void ApplySideStamina(RogueRunState run, IRogueDateType dateType, PuzzleStatusGirl girlStatus)
    {
        if (girlStatus?.girlDefinition == null) return;
        var state = run.GetGirl(girlStatus.girlDefinition.ModId());
        var stamina = RogueBalanceConfig.DEFAULT_DOUBLE_START_STAMINA;
        var overridden = false;

        if (state != null)
        {
            var passives = RogueModInterface.PassiveGifts.All;
            for (var i = 0; i < passives.Count; i++)
            {
                var modified = passives[i].ModifyStartingStamina(run, state, stamina);
                if (modified.HasValue)
                {
                    stamina = modified.Value;
                    overridden = true;
                }
            }
        }

        var args = new RogueStaminaArgs(run, dateType, girlStatus, state, stamina, RogueBalanceConfig.MAX_STAMINA)
        {
            OverriddenByPassive = overridden
        };
        RogueModInterface.Events.NotifyCalculateStartingStamina(args);
        girlStatus.stamina = Math.Min(RogueBalanceConfig.MAX_STAMINA, Math.Max(0, args.Stamina));
    }
}
