using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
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
/// Active while inside a Rogue Date simulation run (outside the match-3 puzzle itself).
/// Keeps holographic Celeste on the right doll during Location Select in The Holodeck
/// (with no screen transition when starting/continuing from the Holodeck menu),
/// plays Celeste's valediction + hologram close when selecting a location, transitions
/// via LocationManager.Depart, and walks Actions -> Shop -> Date Choice at the location.
/// </summary>
public sealed class GameStateRogueRound : GameStateLocation
{
    public class Factory : IGameStateFactory<Payload>
    {
        public IGameState Create(Payload payload) => new GameStateRogueRound();

        public string GetProfileString(PlayerFile playerFile) => "Kyu";

        public bool ValidateSave(SaveFile saveFile, out string error)
        {
            error = "Cannot load directly into a Rogue Date run via normal Continue.";
            return false;
        }
    }

    [Serializable]
    public class Payload : IGameStatePayload
    {
    }

    public override RelativeId Id => GameStateIds.RogueRound;
    public override bool IsSavable => false;

    private RogueGirlCatalog _catalog;
    private RogueRoundOverlay _overlay;
    private HologramDollController _hologramController;
    private Sequence _soloTransitionSeq;
    private UiDoll _valedictionDoll;
    private UiDoll.UiDollDelegate _valedictionHandler;
    private Action _continueTransitionCallback;
    private UiDoll _celesteValedictionDoll;
    private bool _disposed;
    private bool _handingOffToHolodeckInPlace;
    private bool _transferringToPuzzleInPlace;

    public GameStateRogueRound() : base()
    {
        var locationManager = Game.Session.Location.GetExpansion();
        locationManager.PreLocationArrive += On_PreLocationArrive;
        locationManager.LocationArrived += On_LocationArrived;
        locationManager.LocationArriveSequence += On_LocationArriveSequence;
        locationManager.LocationDepartSequence += On_LocationDepartSequence;
        locationManager.PreLocationSettled += On_PreLocationSettled;
        locationManager.ResolveDollStyles += On_ResolveDollStyles;

        var hubManager = Game.Session.Hub.GetExpansion();
        hubManager.PrePrepHub += On_PrePrepHub;
        hubManager.QueryCanPause += On_QueryCanPause;

        ModInterface.Events.QueryCellphoneVisibility += On_QueryCellphoneVisibility;
        ModInterface.Events.QueryStoreApp += On_QueryStoreApp;
        ModInterface.Events.QueryPairApp += On_QueryPairApp;
        ModInterface.Events.QueryFinderStatus += On_QueryFinderStatus;
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;

        if (disposing)
        {
            _pendingState = null;
            CleanupSoloTransition();
            CleanupCelesteValediction();

            if (_overlay != null)
            {
                UnityEngine.Object.Destroy(_overlay.gameObject);
                _overlay = null;
            }

            if (!_handingOffToHolodeckInPlace)
            {
                if (_hologramController != null)
                {
                    _hologramController.Cleanup();
                    UnityEngine.Object.Destroy(_hologramController);
                    _hologramController = null;
                }

                var holodeckLoc = ModInterface.GameData?.GetLocation(Locations.Holodeck);
                if (holodeckLoc != null && Game.Session?.Location?.currentLocation == holodeckLoc)
                {
                    var dollRight = Game.Session?.gameCanvas?.dollRight;
                    if (dollRight?.slideLayer != null)
                    {
                        dollRight.slideLayer.anchoredPosition = dollRight.GetPositionByType(DollPositionType.HIDDEN);
                    }
                }
            }

            if (Game.Session?.Location != null)
            {
                var locationManager = Game.Session.Location.GetExpansion();
                locationManager.PreLocationArrive -= On_PreLocationArrive;
                locationManager.LocationArrived -= On_LocationArrived;
                locationManager.LocationArriveSequence -= On_LocationArriveSequence;
                locationManager.LocationDepartSequence -= On_LocationDepartSequence;
                locationManager.PreLocationSettled -= On_PreLocationSettled;
                locationManager.ResolveDollStyles -= On_ResolveDollStyles;
            }

            if (Game.Session?.Hub != null)
            {
                var hubManager = Game.Session.Hub.GetExpansion();
                hubManager.PrePrepHub -= On_PrePrepHub;
                hubManager.QueryCanPause -= On_QueryCanPause;
            }

            ModInterface.Events.QueryCellphoneVisibility -= On_QueryCellphoneVisibility;
            ModInterface.Events.QueryStoreApp -= On_QueryStoreApp;
            ModInterface.Events.QueryPairApp -= On_QueryPairApp;
            ModInterface.Events.QueryFinderStatus -= On_QueryFinderStatus;

            if (_pendingState is not GameStatePuzzle.Payload && !_handingOffToHolodeckInPlace && !_transferringToPuzzleInPlace)
            {
                Patches.UiDollDialogAndBossPatch.DetachNonBossHologramsOnExit();
                RestoreVanillaPhones();
            }
        }

        base.Dispose(disposing);
    }

    internal void EnterInPlaceFromHolodeck()
    {
        if (GameStateHolodeck.HandoffHologramController != null)
        {
            _hologramController = GameStateHolodeck.HandoffHologramController;
            GameStateHolodeck.HandoffHologramController = null;
        }

        DisableVanillaPhones();
        _catalog = RogueGirlCatalog.FromGameData();
        EnsureOverlayCreated();
        _overlay?.RefreshView();
        RogueSaveManager.SaveGame();
    }

    private void On_PrePrepHub(PrepHubArgs args) => args.ShowHubMenu = false;
    private void On_QueryCanPause(CanPauseArgs args) => args.CanPause = false;
    private void On_QueryCellphoneVisibility(CellphoneVisibilityArgs args) => args.Hidden = true;
    private void On_QueryStoreApp(StoreAppQueryArgs args) => args.Allowed = false;
    private void On_QueryPairApp(PairAppQueryArgs args) => args.Allowed = false;
    private void On_QueryFinderStatus(FinderStatusQueryArgs args) => args.Status = FinderStatus.Unavailable(0);

    private void On_PreLocationArrive(LocationArriveArgs args)
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        if (run != null)
        {
            if (IsHolodeckPhase(run.PhaseId))
            {
                var holodeckLoc = ModInterface.GameData?.GetLocation(Locations.Holodeck);
                if (holodeckLoc != null)
                {
                    args.locationDef = holodeckLoc;
                    args.girlPairDef = null;
                    args.sidesFlipped = false;
                }
            }
            else if (run.SelectedOffer != null)
            {
                var offerLoc = ModInterface.GameData?.GetLocation(run.SelectedOffer.LocationId);
                if (offerLoc != null)
                {
                    args.locationDef = offerLoc;
                    args.girlPairDef = null;
                    args.sidesFlipped = false;
                }
            }
        }

        args.cellphoneOnLeft = false;
        args.autosave = false;
    }

    private void On_LocationDepartSequence(LocationDepartSequenceArgs args)
    {
        _overlay?.HideAllForTransition();
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null || args == null) return;

        if (_hologramController != null)
        {
            args.SlideRightDollOut = false;
            if (args.Sequence != null)
            {
                args.Sequence.InsertCallback(0f, () =>
                {
                    if (Plugin.HologramCloseSfxClip != null)
                    {
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, canvas.dollRight?.pauseDefinition, 1f);
                    }
                });
                _hologramController.AddFlickerOutTweens(args.Sequence, 0f);
            }
        }
        else
        {
            var holoLeft = HologramDollController.GetActive(canvas.dollLeft);
            var holoRight = HologramDollController.GetActive(canvas.dollRight);
            if (holoLeft != null) args.SlideLeftDollOut = false;
            if (holoRight != null) args.SlideRightDollOut = false;

            if ((holoLeft != null || holoRight != null) && args.Sequence != null)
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
        }

        if (args.Sequence != null)
        {
            if (canvas.header != null)
            {
                args.Sequence.Insert(0f, canvas.header.rectTransform.DOAnchorPosY(canvas.header.yValues.x, 0.45f, false).SetEase(Ease.InCubic));
            }
            if (canvas.cellphone != null)
            {
                args.Sequence.Insert(0f, canvas.cellphone.rectTransform.DOAnchorPosY(canvas.cellphone.yValues.x, 0.45f, false).SetEase(Ease.InCubic));
            }
        }
    }

    private void On_LocationArrived(LocationArriveArgs args)
    {
        DisableVanillaPhones();
        Game.Session.Puzzle.puzzleStatus.Clear();
        if (!args.initialArrive)
        {
            RogueSaveManager.SaveGame();
        }
        FinishArrival(args, processArriveBundles: false);
    }

    private void On_ResolveDollStyles(ResolveDollStylesArgs args)
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        if (run == null || IsHolodeckPhase(run.PhaseId))
        {
            LoadCelesteHologramOnRight(canvas, args.Location);
            return;
        }

        var offer = run.SelectedOffer;
        if (offer != null)
        {
            LoadDollOnSide(canvas.dollLeft, offer.LeftGirlId, args.Location);
            LoadDollOnSide(canvas.dollRight, offer.RightGirlId, args.Location);
            PrepareArrivalHologram(canvas.dollLeft);
            PrepareArrivalHologram(canvas.dollRight);
        }
    }

    private static void PrepareArrivalHologram(UiDoll doll)
    {
        if (doll?.girlDefinition == null) return;
        var holo = HologramDollController.GetActive(doll);
        if (holo == null) return;

        if (doll.slideLayer != null)
        {
            doll.slideLayer.anchoredPosition = doll.GetPositionByType(DollPositionType.OUTER);
        }
        holo.SetPowerImmediate(0f);
    }

    private void LoadCelesteHologramOnRight(UiGameCanvas canvas, LocationDefinition location)
    {
        if (_hologramController != null)
        {
            _hologramController.Cleanup();
            UnityEngine.Object.Destroy(_hologramController);
            _hologramController = null;
        }

        canvas.dollLeft?.UnloadGirl();
        if (canvas.dollLeft?.slideLayer != null)
        {
            canvas.dollLeft.slideLayer.anchoredPosition = canvas.dollLeft.GetPositionByType(DollPositionType.HIDDEN);
        }

        var celesteDef = ModInterface.GameData?.GetGirl(ExternalIds.Celeste);
        if (celesteDef == null || canvas.dollRight == null)
        {
            canvas.dollRight?.UnloadGirl();
            return;
        }

        canvas.dollRight.LoadGirl(celesteDef, -1, -1, -1, null);
        var expansion = celesteDef.GetExpansion();
        if (celesteDef.outfits.Count > 0 && celesteDef.hairstyles.Count > 0)
        {
            var pfg = Game.Persistence?.playerFile?.GetPlayerFileGirl(celesteDef);
            var outfitIndex = pfg != null
                ? Mathf.Clamp(pfg.outfitIndex, 0, celesteDef.outfits.Count - 1)
                : celesteDef.defaultOutfitIndex;
            var hairstyleIndex = pfg != null
                ? Mathf.Clamp(pfg.hairstyleIndex, 0, celesteDef.hairstyles.Count - 1)
                : celesteDef.defaultHairstyleIndex;

            var style = new GirlStyleInfo
            {
                OutfitId = expansion.OutfitLookup[outfitIndex],
                HairstyleId = expansion.HairstyleLookup[hairstyleIndex]
            };
            var resolvedStyle = ApplyStyleOverride(celesteDef, location, style, false);
            ApplyStyleToDoll(resolvedStyle, canvas.dollRight, celesteDef);
        }

        if (canvas.dollRight.slideLayer != null)
        {
            canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(DollPositionType.INNER);
        }

        if (Plugin.HologramMaterial != null)
        {
            _hologramController = HologramDollController.Attach(
                canvas.dollRight,
                Plugin.HologramMaterial,
                Plugin.HologramShader);
            _hologramController?.SetPowerImmediate(0f);
        }
    }

    private void On_LocationArriveSequence(LocationArriveSequenceArgs args)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null || args?.Sequence == null) return;

        if (canvas.bgLocations?.savedNotification != null)
        {
            var origY = canvas.bgLocations.savedNotificationOrigY;
            args.Sequence.Insert(0f, canvas.bgLocations.savedNotification.DOAnchorPosY(origY + 96f, 0.25f, false).SetEase(Ease.InOutSine));
            args.Sequence.Insert(1.25f, canvas.bgLocations.savedNotification.DOAnchorPosY(origY, 0.25f, false).SetEase(Ease.InOutSine));
        }

        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        if (run != null && IsHolodeckPhase(run.PhaseId))
        {
            if (_hologramController != null)
            {
                args.Sequence.InsertCallback(2.55f, () =>
                {
                    if (Plugin.HologramOpenSfxClip != null)
                    {
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, canvas.dollRight?.pauseDefinition, 1f);
                    }
                });
                _hologramController.AddFlickerInTweens(args.Sequence, 2.55f);
            }
            return;
        }

        var holoLeft = canvas.dollLeft?.girlDefinition != null ? HologramDollController.GetActive(canvas.dollLeft) : null;
        var holoRight = canvas.dollRight?.girlDefinition != null ? HologramDollController.GetActive(canvas.dollRight) : null;

        if (holoLeft != null || holoRight != null)
        {
            args.Sequence.InsertCallback(2.55f, () =>
            {
                if (Plugin.HologramOpenSfxClip != null)
                {
                    var pauseDef = canvas.dollLeft?.pauseDefinition ?? canvas.dollRight?.pauseDefinition;
                    Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, pauseDef, 1f);
                }
            });
        }

        if (canvas.dollLeft != null && canvas.dollLeft.girlDefinition != null)
        {
            if (holoLeft != null)
            {
                if (canvas.dollLeft.slideLayer != null)
                {
                    canvas.dollLeft.slideLayer.anchoredPosition = canvas.dollLeft.GetPositionByType(DollPositionType.OUTER);
                }
                holoLeft.AddFlickerInTweens(args.Sequence, 2.55f);
            }
            else
            {
                args.Sequence.Insert(3f, canvas.dollLeft.slideLayer
                    .DOAnchorPos(canvas.dollLeft.GetPositionByType(DollPositionType.OUTER), 1f, false)
                    .SetEase(Ease.InOutCubic));
            }
        }

        if (canvas.dollRight != null && canvas.dollRight.girlDefinition != null)
        {
            if (holoRight != null)
            {
                if (canvas.dollRight.slideLayer != null)
                {
                    canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(DollPositionType.OUTER);
                }
                holoRight.AddFlickerInTweens(args.Sequence, holoLeft != null ? 2.63f : 2.55f);
            }
            else
            {
                args.Sequence.Insert(3f, canvas.dollRight.slideLayer
                    .DOAnchorPos(canvas.dollRight.GetPositionByType(DollPositionType.OUTER), 1f, false)
                    .SetEase(Ease.InOutCubic));
            }
        }
    }

    private void On_PreLocationSettled(LocationSettledArgs args)
    {
        DisableVanillaPhones();
        _catalog = RogueGirlCatalog.FromGameData();
        var profile = RogueSaveManager.CurrentProfile;
        if (profile.ActiveRun == null)
        {
            ReturnToHolodeck();
            return;
        }

        EnsureOverlayCreated();
        _overlay?.RefreshView();

        if (IsHolodeckPhase(profile.ActiveRun.PhaseId)
            && !args.hasArrivalCutscene)
        {
            PlayCelesteGreeting();
        }
        else if ((RogueModInterface.Phases.Get(profile.ActiveRun.PhaseId)?.PlayLocationArrivalGreeting ?? false)
            && !args.hasArrivalCutscene)
        {
            PlayRandomLocationGreeting();
        }
    }

    private static void PlayCelesteGreeting()
    {
        var dollRight = Game.Session?.gameCanvas?.GetDoll(DollOrientationType.RIGHT);
        var dtGreetings = Game.Session?.Location?.dtGreetings;
        if (dollRight?.girlDefinition == null || dtGreetings == null || dtGreetings.Length == 0) return;

        var trigger = GameStateHolodeck.GetCelesteGreetingTrigger(dollRight.girlDefinition, dtGreetings);
        if (trigger != null)
        {
            dollRight.ReadDialogTrigger(trigger, DialogLineFormat.PASSIVE, -1);
        }
    }

    private static int _locationArrivalTimeSlot;

    private static void PlayRandomLocationGreeting()
    {
        var canvas = Game.Session?.gameCanvas;
        var locMgr = Game.Session?.Location;
        if (canvas == null || locMgr == null) return;

        var leftReady = canvas.dollLeft != null && canvas.dollLeft.girlDefinition != null;
        var rightReady = canvas.dollRight != null && canvas.dollRight.girlDefinition != null;
        if (!leftReady && !rightReady) return;

        var doll = (leftReady && rightReady)
            ? canvas.GetDoll(MathUtils.RandomBool())
            : (leftReady ? canvas.dollLeft : canvas.dollRight);

        // Arrival at a date location plays a time-of-day sim greeting;
        // the location-specific greeting plays once the date puzzle actually starts.
        var dtGreetings = locMgr.dtGreetings;
        if (dtGreetings == null || dtGreetings.Length == 0) return;

        DialogTriggerDefinition greetingTrigger;
        if (doll.girlDefinition != null && doll.girlDefinition.ModId() == ExternalIds.Celeste)
        {
            greetingTrigger = GameStateHolodeck.GetCelesteGreetingTrigger(doll.girlDefinition, dtGreetings);
        }
        else
        {
            var startIdx = ((Game.Persistence?.playerFile?.daytimeElapsed ?? 0) + _locationArrivalTimeSlot) % 4;
            _locationArrivalTimeSlot = (_locationArrivalTimeSlot + 1) % 4;
            greetingTrigger = dtGreetings[Mathf.Clamp(startIdx, 0, dtGreetings.Length - 1)];
            if (!GameStateHolodeck.HasDialogLines(doll.girlDefinition, greetingTrigger))
            {
                for (var offset = 1; offset < dtGreetings.Length; offset++)
                {
                    var candidate = dtGreetings[(startIdx + offset) % dtGreetings.Length];
                    if (GameStateHolodeck.HasDialogLines(doll.girlDefinition, candidate))
                    {
                        greetingTrigger = candidate;
                        break;
                    }
                }
            }
        }

        if (greetingTrigger != null && GameStateHolodeck.HasDialogLines(doll.girlDefinition, greetingTrigger))
        {
            doll.ReadDialogTrigger(greetingTrigger, DialogLineFormat.PASSIVE, -1);
        }
    }

    private void EnsureOverlayCreated()
    {
        if (_overlay != null) return;
        _overlay = RogueRoundOverlay.Create(
            RogueSaveManager.CurrentProfile,
            _catalog,
            TravelToOfferLocation,
            LaunchDateInPlace,
            LaunchBossGauntlet,
            ReturnToLocationSelectAtHolodeck,
            ReturnToHolodeck);
    }

    private static void DisableVanillaPhones()
    {
        UiHudSuppressionUtility.SetVanillaPhoneHidden(true);
        UiHudSuppressionUtility.SetVanillaHeaderSuppressed(true);
    }

    private static void RestoreVanillaPhones()
    {
        UiHudSuppressionUtility.SetVanillaPhoneHidden(false);
        UiHudSuppressionUtility.SetVanillaHeaderSuppressed(false);
    }

    private static void LoadDollOnSide(UiDoll doll, RelativeId girlId, LocationDefinition location = null)
    {
        if (doll == null) return;
        var def = ModInterface.GameData?.GetGirl(girlId);
        if (def == null)
        {
            doll.UnloadGirl();
            return;
        }

        RogueGirlStyleHelper.LoadDollWithLocationStyle(doll, def, location ?? Game.Session?.Location?.currentLocation);
    }

    private void TravelToOfferLocation(int offerIndex)
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        if (run == null) return;
        if (!RogueRunManager.SelectLocationOffer(run, offerIndex)) return;

        var offer = run.SelectedOffer;
        var targetLoc = ModInterface.GameData?.GetLocation(offer.LocationId)
            ?? ModInterface.GameData?.GetLocation(LocationId.MassageSpa);
        if (targetLoc == null) return;

        if (_overlay != null)
        {
            _overlay.BeginSlideOutAndSelfDestroy();
            _overlay = null;
        }

        QueueTransition(new Payload());
        Game.Session.Location.Depart(targetLoc, null, false);
    }

    private void ReturnToLocationSelectAtHolodeck()
    {
        var holodeckLoc = ModInterface.GameData?.GetLocation(Locations.Holodeck);
        if (holodeckLoc == null) return;

        if (_overlay != null)
        {
            _overlay.BeginSlideOutAndSelfDestroy();
            _overlay = null;
        }

        var current = ModInterface.GameState.CurrentState as IGameStateLocation ?? this;
        current.QueueTransition(new Payload());
        Game.Session.Location.Depart(holodeckLoc, null, false);
    }

    private void LaunchDateInPlace(IRogueDateType dateType, RogueDateChoiceOption option)
    {
        var profile = RogueSaveManager.CurrentProfile;
        var run = profile.ActiveRun;
        var offer = run?.SelectedOffer;
        if (run == null || offer == null || dateType == null) return;

        var leftId = offer.LeftGirlId;
        var rightId = offer.RightGirlId;
        var singleTargetIsRight = option?.SingleTargetIsRight ?? offer.SingleTargetIsRight;
        RelativeId? targetGirlId = option != null && option.TargetGirlId != RelativeId.Default
            ? option.TargetGirlId
            : null;

        var currentLoc = Game.Session?.Location?.currentLocation
            ?? ModInterface.GameData.GetLocation(offer.LocationId)
            ?? ModInterface.GameData.GetLocation(LocationId.MassageSpa);
        var returnLoc = ModInterface.GameData.GetLocation(Locations.Holodeck);

        Action<bool> onPuzzleEnded = succeeded =>
        {
            var finalReserve = PuzzleStateRogueBase.LastFinishedReserveMoves;
            if (!succeeded)
            {
                var lossRecord = RogueRunManager.CompleteRun(profile, victory: false);
                ShowSummaryInHolodeck(
                    victory: false,
                    $"Completed {lossRecord.DatesCompleted} date(s), earned {lossRecord.WingsEarned} wing(s).",
                    lossRecord);
                return;
            }

            RogueRunManager.CompleteDate(
                run,
                profile,
                _catalog ?? RogueGirlCatalog.FromGameData(),
                dateType.Id,
                leftId,
                rightId,
                singleTargetIsRight,
                finalReserve,
                targetGirlId);

            var nextPhase = RogueModInterface.Phases.Get(run.PhaseId);
            if (nextPhase != null && !nextPhase.IsHolodeckPhase)
            {
                ModInterface.GameState.ChangeState(new Payload());
                if (ModInterface.GameState.CurrentState is GameStateRogueRound roundState)
                {
                    roundState.BeginPostSoloRemovalInPlace();
                }
                return;
            }

            ReturnToLocationSelectAtHolodeck();
        };

        if (_overlay != null)
        {
            _overlay.BeginSlideOutAndSelfDestroy();
            _overlay = null;
        }

        var launchContext = new RogueDateLaunchContext(
            run,
            profile,
            offer,
            option,
            currentLoc,
            returnLoc,
            new Payload(),
            onPuzzleEnded,
            (girlId, applySpark, loc) => BuildCharacterSetup(run, girlId, applySpark, loc),
            StartPuzzleStateNow,
            PlaySoloValedictionAndSlideOut);

        dateType.LaunchInPlace(launchContext);
    }

    private void PlaySoloValedictionAndSlideOut(bool singleTargetIsRight, Action onFinished)
    {
        CleanupSoloTransition();
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null)
        {
            onFinished?.Invoke();
            return;
        }

        var unchosenDoll = singleTargetIsRight ? canvas.dollLeft : canvas.dollRight;
        var chosenDoll = singleTargetIsRight ? canvas.dollRight : canvas.dollLeft;

        void SlideAndFinish()
        {
            if (_disposed) return;
            _soloTransitionSeq = DOTween.Sequence();
            var unchosenHolo = unchosenDoll != null ? HologramDollController.GetActive(unchosenDoll) : null;
            if (unchosenHolo != null)
            {
                if (Plugin.HologramCloseSfxClip != null)
                {
                    _soloTransitionSeq.InsertCallback(0f, () =>
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, unchosenDoll.pauseDefinition, 1f));
                }
                unchosenHolo.AddFlickerOutTweens(_soloTransitionSeq, 0f);
            }
            else if (unchosenDoll?.slideLayer != null)
            {
                _soloTransitionSeq.Insert(0f, unchosenDoll.slideLayer
                    .DOAnchorPos(unchosenDoll.GetPositionByType(DollPositionType.HIDDEN), 0.75f, false)
                    .SetEase(Ease.InOutCubic));
            }
            if (chosenDoll?.slideLayer != null)
            {
                _soloTransitionSeq.Insert(0f, chosenDoll.slideLayer
                    .DOAnchorPos(chosenDoll.GetPositionByType(DollPositionType.INNER), 0.75f, false)
                    .SetEase(Ease.InOutCubic));
            }
            _soloTransitionSeq.OnComplete(() =>
            {
                _soloTransitionSeq = null;
                if (!_disposed) onFinished?.Invoke();
            });
            _soloTransitionSeq.Play();
        }

        var dtValediction = Game.Session?.Location?.dtValediction;
        if (unchosenDoll != null
            && unchosenDoll.girlDefinition != null
            && dtValediction != null
            && GameStateHolodeck.HasDialogLines(unchosenDoll.girlDefinition, dtValediction))
        {
            _valedictionDoll = unchosenDoll;
            _valedictionHandler = _ =>
            {
                if (_valedictionDoll != null && _valedictionHandler != null)
                {
                    _valedictionDoll.DialogBoxHiddenEvent -= _valedictionHandler;
                }
                _valedictionDoll = null;
                _valedictionHandler = null;
                SlideAndFinish();
            };
            unchosenDoll.DialogBoxHiddenEvent += _valedictionHandler;
            unchosenDoll.ReadDialogTrigger(dtValediction, DialogLineFormat.ACTIVE, -1);
            return;
        }

        SlideAndFinish();
    }

    private void StartPuzzleStateNow(PuzzleSetup setup, LocationDefinition currentLoc, bool singleTargetIsRight)
    {
        if (_disposed) return;
        _transferringToPuzzleInPlace = true;
        PuzzleStateRogueSingle.PendingTargetIsRight = singleTargetIsRight;
        ModInterface.GameState.ChangeState(new GameStatePuzzle.Payload(setup.PuzzleTypeId, setup));
        PuzzleStateRogueBase.ActiveInstance?.BeginInPlace(currentLoc);
    }

    private void CleanupSoloTransition()
    {
        if (_valedictionDoll != null && _valedictionHandler != null)
        {
            _valedictionDoll.DialogBoxHiddenEvent -= _valedictionHandler;
        }
        _valedictionDoll = null;
        _valedictionHandler = null;
        if (_soloTransitionSeq != null && _soloTransitionSeq.active)
        {
            _soloTransitionSeq.Kill(false);
        }
        _soloTransitionSeq = null;
    }

    internal void BeginPostSoloRemovalInPlace()
    {
        DisableVanillaPhones();
        Patches.UiDollDialogAndBossPatch.RefreshLiveDollHolograms();
        _catalog = RogueGirlCatalog.FromGameData();
        EnsureOverlayCreated();
        _overlay?.RefreshView();
        RogueSaveManager.SaveGame();
    }

    private void LaunchBossGauntlet(RogueGauntletMatchups matchups)
    {
        var profile = RogueSaveManager.CurrentProfile;
        var run = profile.ActiveRun;
        if (run == null || matchups == null || matchups.TotalGirlRounds == 0) return;

        var bossLoc = Game.Session?.Puzzle?.bossLocationDefinition
            ?? ModInterface.GameData.GetLocation(LocationId.OuterSpace)
            ?? ModInterface.GameData.GetLocation(LocationId.RoyalSuite);
        var holodeckLoc = ModInterface.GameData.GetLocation(Locations.Holodeck);

        var pairNames = new List<string>();
        var setup = new PuzzleSetup
        {
            PuzzleTypeId = PuzzleStateIds.RogueBoss,
            Location = bossLoc,
            SandboxMode = true,
            PlayIntroCutscene = true,
            ReturnLocation = holodeckLoc,
            ReturnStatePayload = new Payload()
        };

        var bossIntroCutscene = ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossIntro)
            ?? FindCutsceneByName("Date.IntroNymphojinnRepeat")
            ?? FindFallbackRepeatBossCutscene(bossLoc);
        if (bossIntroCutscene != null)
        {
            setup.SetCutsceneOverride(PuzzleCutsceneSlot.Intro, bossIntroCutscene);
        }
        ModInterface.Log.Message($"RogueDate: Launching Boss Gauntlet at {bossLoc?.locationName}, introCutscene={(bossIntroCutscene != null ? bossIntroCutscene.name : "null")}.");

        if (matchups.SoloOpeningGirl.HasValue)
        {
            var soloId = matchups.SoloOpeningGirl.Value;
            var emptyDef = ModInterface.GameData.GetGirl(SingleCoreIds.Girls.EmptySlot);
            var soloDef = ModInterface.GameData.GetGirl(soloId);
            pairNames.Add($"{soloDef?.girlName ?? soloId.ToString()} (Solo)");

            setup.Pairs.Add(new PuzzlePairEntry
            {
                LeftGirl = emptyDef,
                RightGirl = soloDef,
                RightSetup = BuildCharacterSetup(run, soloId, applySpark: false, bossLoc)
            });
        }

        foreach (var (leftId, rightId) in matchups.Pairs)
        {
            var leftDef = ModInterface.GameData.GetGirl(leftId);
            var rightDef = ModInterface.GameData.GetGirl(rightId);
            pairNames.Add($"{leftDef?.girlName} + {rightDef?.girlName}");

            setup.Pairs.Add(new PuzzlePairEntry
            {
                LeftGirl = leftDef,
                RightGirl = rightDef,
                LeftSetup = BuildCharacterSetup(run, leftId, applySpark: false, bossLoc),
                RightSetup = BuildCharacterSetup(run, rightId, applySpark: false, bossLoc)
            });
        }

        // Final bonus round pair: Nymphojinn (Moxie & Jewn), matching the base game finale
        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        var moxieDef = bossPair?.girlDefinitionOne ?? ModInterface.GameData.GetGirl(GirlId.Moxie);
        var jewnDef = bossPair?.girlDefinitionTwo ?? ModInterface.GameData.GetGirl(GirlId.Jewn);
        if (moxieDef != null && jewnDef != null)
        {
            setup.Pairs.Add(new PuzzlePairEntry
            {
                LeftGirl = moxieDef,
                RightGirl = jewnDef
            });
        }

        setup.OnPuzzleEnded = succeeded =>
        {
            run.ReserveMoves = PuzzleStateRogueBase.LastFinishedReserveMoves;
            var record = RogueRunManager.CompleteRun(profile, victory: succeeded, bossPairNames: pairNames);
            ShowSummaryInHolodeck(
                succeeded,
                $"Completed {record.DatesCompleted} date(s), earned {record.WingsEarned} wing(s).",
                record);
        };

        if (_overlay != null)
        {
            _overlay.BeginSlideOutAndSelfDestroy();
            _overlay = null;
        }

        var payload = new GameStatePuzzle.Payload(PuzzleStateIds.RogueBoss, setup);
        QueueTransition(payload);
        Game.Session.Location.Depart(bossLoc, null, false);
    }

    private void ShowSummaryInHolodeck(bool victory, string summary, RogueRunRecord record = null)
    {
        ModInterface.Log.Message($"RogueDate: Run ended (victory={victory}) - {summary}");
        GameStateHolodeck.PendingRunSummary = new RoguePendingRunSummary
        {
            Victory = victory,
            Summary = summary,
            Record = record
        };
        ReturnToHolodeck();
    }

    private static CutsceneDefinition FindCutsceneByName(string cutsceneName)
    {
        var all = Game.Data?.Cutscenes?.GetAll();
        if (all != null)
        {
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, cutsceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
        }
        return null;
    }

    private static CutsceneDefinition FindFallbackRepeatBossCutscene(LocationDefinition bossLoc)
    {
        var bundles = bossLoc?.arriveBundleList;
        if (bundles == null) return null;

        // OuterSpace's repeat arrival bundle has no conditions and triggers Date.IntroNymphojinnRepeat
        for (var i = 0; i < bundles.Count; i++)
        {
            var bundle = bundles[i];
            if (bundle == null || (bundle.conditions != null && bundle.conditions.Count > 0) || bundle.actions == null)
            {
                continue;
            }
            for (var j = 0; j < bundle.actions.Count; j++)
            {
                var action = bundle.actions[j];
                if (action?.type == LogicActionType.START_CUTSCENE && action.cutsceneDefinition != null)
                {
                    return action.cutsceneDefinition;
                }
            }
        }
        return null;
    }

    private static PuzzleCharacterSetup BuildCharacterSetup(RogueRunState run, RelativeId girlId, bool applySpark, LocationDefinition location)
    {
        var state = run.GetGirl(girlId);
        var charSetup = new PuzzleCharacterSetup
        {
            BaggageMode = PuzzleBaggageMode.Specific,
            OverrideInventoryItems = true,
            InitialPassion = applySpark ? run.NextDateModifiers.StartingPassion : 0,
            InitialSentiment = applySpark ? run.NextDateModifiers.StartingSentiment : 0
        };

        RogueModInterface.Events.NotifyModifyCharacterSetup(
            new RogueCharacterSetupArgs(run, girlId, state, location, charSetup, isBossGauntlet: !applySpark));

        var girlDef = ModInterface.GameData?.GetGirl(girlId);
        RogueGirlStyleHelper.ApplyToCharacterSetup(charSetup, girlDef, location);

        if (state != null)
        {
            foreach (var bagId in state.UnlockedBaggage)
            {
                var bagItem = ModInterface.GameData.GetItem(bagId);
                if (bagItem != null) charSetup.SpecificBaggageItems.Add(bagItem);
            }

            foreach (var itemId in state.HeldItems)
            {
                if (Items.IsPassiveGift(itemId)) continue;
                var giftDef = ModInterface.GameData.GetItem(itemId);
                if (giftDef != null) charSetup.InventoryItems.Add(giftDef);
            }
        }

        return charSetup;
    }

    private void ReturnToHolodeck()
    {
        var holodeckLoc = ModInterface.GameData.GetLocation(Locations.Holodeck);
        if (holodeckLoc == null) return;

        // If already standing at The Holodeck (e.g. Location Select), return to the Holodeck Menu in-place with no fade.
        if (Game.Session?.Location?.currentLocation == holodeckLoc)
        {
            if (_overlay != null)
            {
                UnityEngine.Object.Destroy(_overlay.gameObject);
                _overlay = null;
            }

            _handingOffToHolodeckInPlace = true;
            GameStateHolodeck.HandoffHologramController = _hologramController;
            _hologramController = null;
            RestoreVanillaPhones();
            ModInterface.GameState.ChangeState(new GameStateHolodeck.Payload());
            if (ModInterface.GameState.CurrentState is GameStateHolodeck holoState)
            {
                holoState.AdoptInPlaceFromRogueRound();
            }
            return;
        }

        RestoreVanillaPhones();
        var current = ModInterface.GameState.CurrentState as IGameStateLocation ?? this;
        current.QueueTransition(new GameStateHolodeck.Payload());
        Game.Session.Location.Depart(holodeckLoc, null, false);
    }

    public override void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback)
    {
        if (payload != null)
        {
            _pendingState = payload;
        }

        if (_overlay != null)
        {
            _overlay.HideAllForTransition();
            UnityEngine.Object.Destroy(_overlay.gameObject);
            _overlay = null;
        }

        // If departing from The Holodeck with Celeste standing on the right, have her say a valediction line first.
        var dollRight = Game.Session?.gameCanvas?.GetDoll(DollOrientationType.RIGHT);
        var valedictionTrigger = Game.Session?.Location?.dtValediction;
        if (dollRight?.girlDefinition != null
            && dollRight.girlDefinition.ModId() == ExternalIds.Celeste
            && GameStateHolodeck.HasDialogLines(dollRight.girlDefinition, valedictionTrigger))
        {
            CleanupCelesteValediction();
            _continueTransitionCallback = continueTransitionCallback;
            _celesteValedictionDoll = dollRight;
            _celesteValedictionDoll.DialogBoxHiddenEvent += On_CelesteValedictionRead;
            _celesteValedictionDoll.ReadDialogTrigger(valedictionTrigger, DialogLineFormat.ACTIVE, -1);
            return;
        }

        continueTransitionCallback?.Invoke();
    }

    private void On_CelesteValedictionRead(UiDoll doll)
    {
        CleanupCelesteValediction();
        _continueTransitionCallback?.Invoke();
        _continueTransitionCallback = null;
    }

    private void CleanupCelesteValediction()
    {
        if (_celesteValedictionDoll != null)
        {
            _celesteValedictionDoll.DialogBoxHiddenEvent -= On_CelesteValedictionRead;
            _celesteValedictionDoll = null;
        }
    }

    private static bool IsHolodeckPhase(RelativeId phaseId)
        => RogueModInterface.Phases.Get(phaseId)?.IsHolodeckPhase == true;

    public override IGameStatePayload GeneratePayload() => new Payload();
}
