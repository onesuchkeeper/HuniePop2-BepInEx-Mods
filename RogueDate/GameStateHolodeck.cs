using System;
using System.Linq;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.States;
using RogueDate.Systems;
using RogueDate.UI;
using UnityEngine;

namespace RogueDate;

/// <summary>
/// Active while the player is in The Holodeck. Shows holographic Celeste on the right doll
/// and drives the Holodeck's floating button menu.
/// </summary>
public sealed class GameStateHolodeck : GameStateLocation
{
    public class Factory : IGameStateFactory<Payload>
    {
        public IGameState Create(Payload payload) => new GameStateHolodeck();

        public string GetProfileString(PlayerFile playerFile)
            => ModInterface.GameData?.GetGirl(ExternalIds.Celeste)?.girlName ?? "Celeste";

        public bool ValidateSave(SaveFile saveFile, out string error)
        {
            var holodeckLoc = ModInterface.GameData.GetLocation(Locations.Holodeck);
            if (holodeckLoc == null || saveFile.locationId != holodeckLoc.id)
            {
                error = "The Holodeck location is not available.";
                return false;
            }

            if (ModInterface.GameData.GetGirl(ExternalIds.Celeste) == null)
            {
                error = "Celeste from HuniePop Ultimate is not available.";
                return false;
            }

            error = string.Empty;
            return true;
        }
    }

    [Serializable]
    public class Payload : IGameStatePayload
    {
    }

    public override RelativeId Id => GameStateIds.Holodeck;
    public override bool IsSavable => true;

    internal static HologramDollController HandoffHologramController { get; set; }
    internal static RoguePendingRunSummary PendingRunSummary { get; set; }
    internal static bool PendingOpenStartRunModal { get; set; }

    private HologramDollController _hologramController;
    private HolodeckMenuPanel _menuPanel;
    private Action _continueTransitionCallback;
    private UiDoll _targetDoll;
    private bool _disposed;
    private bool _transferringInPlace;

    public GameStateHolodeck() : base()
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
        ModInterface.Events.QueryDollBehavior += On_QueryDollBehavior;
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;

        if (disposing)
        {
            _pendingState = null;

            if (_menuPanel != null)
            {
                UnityEngine.Object.Destroy(_menuPanel.gameObject);
                _menuPanel = null;
            }

            if (!_transferringInPlace)
            {
                if (_hologramController != null)
                {
                    _hologramController.Cleanup();
                    UnityEngine.Object.Destroy(_hologramController);
                    _hologramController = null;
                }

                // Since departure skips sliding the right doll out so Celeste can flicker off in place,
                // move slideLayer back to HIDDEN when leaving this state so the next state slides in normally.
                var dollRight = Game.Session?.gameCanvas?.dollRight;
                if (dollRight != null && dollRight.slideLayer != null)
                {
                    dollRight.slideLayer.anchoredPosition = dollRight.GetPositionByType(DollPositionType.HIDDEN);
                }
            }

            if (_targetDoll != null)
            {
                _targetDoll.DialogBoxHiddenEvent -= On_ValedictionDialogRead;
                _targetDoll = null;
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
            ModInterface.Events.QueryDollBehavior -= On_QueryDollBehavior;
        }

        base.Dispose(disposing);
    }

    private void On_PrePrepHub(PrepHubArgs args)
    {
        args.ShowHubMenu = false;
    }

    private void On_QueryCanPause(CanPauseArgs args)
    {
        args.CanPause = true;
    }

    private void On_QueryCellphoneVisibility(CellphoneVisibilityArgs args)
    {
        args.Hidden = args.Cellphone.hideOnHub;
    }

    private void On_QueryStoreApp(StoreAppQueryArgs args)
    {
        args.Allowed = true;
    }

    private void On_QueryPairApp(PairAppQueryArgs args)
    {
        args.Allowed = true;
        args.ShowCurrentPair = false;
    }

    private void On_QueryDollBehavior(DollBehaviorArgs args)
    {
        args.DialogIgnoresCellphone = true;
    }

    private void On_PreLocationArrive(LocationArriveArgs args)
    {
        if (PendingOpenStartRunModal)
        {
            var holodeckLoc = ModInterface.GameData?.GetLocation(Locations.Holodeck);
            if (holodeckLoc != null)
            {
                args.locationDef = holodeckLoc;
                args.girlPairDef = null;
                args.sidesFlipped = false;
            }
        }

        args.cellphoneOnLeft = true;
        args.autosave = true;
    }

    private void On_LocationArrived(LocationArriveArgs args)
    {
        Game.Session.Puzzle.puzzleStatus.Clear();
        FinishArrival(args);
    }

    private void On_LocationArriveSequence(LocationArriveSequenceArgs args)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null || args?.Sequence == null) return;

        if (canvas.header != null)
        {
            args.Sequence.Insert(2f, canvas.header.rectTransform
                .DOAnchorPosY(canvas.header.yValues.y, 1.25f, false)
                .SetEase(Ease.InOutCubic));
        }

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
    }

    private void On_LocationDepartSequence(LocationDepartSequenceArgs args)
    {
        if (args == null) return;

        args.SlideRightDollOut = false;

        if (args.Sequence != null && _hologramController != null)
        {
            args.Sequence.InsertCallback(0f, () =>
            {
                if (Plugin.HologramCloseSfxClip != null)
                {
                    var pauseDef = Game.Session?.gameCanvas?.dollRight?.pauseDefinition;
                    Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, pauseDef, 1f);
                }
            });
            _hologramController.AddFlickerOutTweens(args.Sequence, 0f);
        }
    }

    private void On_ResolveDollStyles(ResolveDollStylesArgs args)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        canvas.dollLeft.UnloadGirl();

        var celesteDef = ModInterface.GameData.GetGirl(ExternalIds.Celeste);
        if (celesteDef == null)
        {
            ModInterface.Log.Error("RogueDate: Could not find Celeste GirlDefinition from HuniePopUltimate.");
            canvas.dollRight.UnloadGirl();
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

            var resolvedStyle = ApplyStyleOverride(celesteDef, args.Location, style, false);
            ApplyStyleToDoll(resolvedStyle, canvas.dollRight, celesteDef);
        }

        // Keep Celeste in place rather than sliding in from offscreen so she flickers on like a hologram.
        canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(DollPositionType.INNER);

        if (Plugin.HologramMaterial != null)
        {
            _hologramController = HologramDollController.Attach(
                canvas.dollRight,
                Plugin.HologramMaterial,
                Plugin.HologramShader);
            _hologramController?.SetPowerImmediate(0f);
        }
    }

    internal void AdoptInPlaceFromRogueRound()
    {
        if (HandoffHologramController != null)
        {
            _hologramController = HandoffHologramController;
            HandoffHologramController = null;
        }
        CreateHolodeckMenuPanel();
        ShowPendingRunSummaryIfAny();
        if (PendingOpenStartRunModal)
        {
            PendingOpenStartRunModal = false;
            OpenStartRunModal();
        }
        RogueSaveManager.SaveGame();
    }

    private void On_PreLocationSettled(LocationSettledArgs args)
    {
        if (!args.hasArrivalCutscene)
        {
            PlayGreeting();
        }

        CreateHolodeckMenuPanel();
        ShowPendingRunSummaryIfAny();
        if (PendingOpenStartRunModal)
        {
            PendingOpenStartRunModal = false;
            OpenStartRunModal();
        }
        RogueSaveManager.SaveGame();
    }

    private void ShowPendingRunSummaryIfAny()
    {
        var pending = PendingRunSummary;
        if (pending == null) return;
        PendingRunSummary = null;

        var parent = _menuPanel?.transform ?? Game.Session?.gameCanvas?.windowContainerLow;
        HolodeckModals.ShowRunSummaryModal(parent, pending);
    }

    private void OpenStartRunModal()
    {
        var profile = RogueSaveManager.CurrentProfile;
        HolodeckModals.ShowStartRunModal(_menuPanel?.transform, profile, config =>
        {
            var catalog = RogueGirlCatalog.FromGameData()
                .CreateFiltered(config.ExcludeUnpairedGirls, config.ExcludeNonBasePairGirls, config.SelectedGirlIds);
            RogueRunManager.StartNewRun(profile, catalog, config.Challenges, config.Seed);
            EnterRogueRound();
        });
    }

    private void CreateHolodeckMenuPanel()
    {
        if (_menuPanel != null)
        {
            UnityEngine.Object.Destroy(_menuPanel.gameObject);
            _menuPanel = null;
        }

        var profile = RogueSaveManager.CurrentProfile;
        _menuPanel = HolodeckMenuPanel.Create(
            onStartNewRun: OpenStartRunModal,
            onContinueRun: EnterRogueRound,
            canContinueRun: profile.ActiveRun != null,
            onTutorial: () => HolodeckModals.ShowTutorialModal(_menuPanel?.transform),
            onRunHistory: () => HolodeckModals.ShowRunHistoryModal(_menuPanel?.transform, profile),
            onReturnToHub: ReturnToHub);
    }

    private void EnterRogueRound()
    {
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        if (run == null) return;

        // When starting or continuing in a Holodeck phase (Location Select / Relic Choice / Boss Gauntlet),
        // stay right at The Holodeck with Celeste on the right and no screen transition / fade.
        var phase = RogueModInterface.Phases.Get(run.PhaseId);
        if (phase != null && phase.IsHolodeckPhase)
        {
            if (_menuPanel != null)
            {
                UnityEngine.Object.Destroy(_menuPanel.gameObject);
                _menuPanel = null;
            }

            _transferringInPlace = true;
            HandoffHologramController = _hologramController;
            _hologramController = null;

            ModInterface.GameState.ChangeState(new GameStateRogueRound.Payload());
            if (ModInterface.GameState.CurrentState is GameStateRogueRound roundState)
            {
                roundState.EnterInPlaceFromHolodeck();
            }
            return;
        }

        if (run.SelectedOffer != null)
        {
            var targetLoc = ModInterface.GameData.GetLocation(run.SelectedOffer.LocationId)
                ?? ModInterface.GameData.GetLocation(Locations.Holodeck);
            if (targetLoc != null)
            {
                QueueTransition(new GameStateRogueRound.Payload());
                Game.Session.Location.Depart(targetLoc, null, false);
                return;
            }
        }

        var holodeckLoc = ModInterface.GameData.GetLocation(Locations.Holodeck);
        if (holodeckLoc == null) return;

        QueueTransition(new GameStateRogueRound.Payload());
        Game.Session.Location.Depart(holodeckLoc, null, false);
    }

    private void PlayGreeting()
    {
        var dollRight = Game.Session?.gameCanvas?.GetDoll(DollOrientationType.RIGHT);
        if (dollRight == null || dollRight.girlDefinition == null) return;

        var dtGreetings = Game.Session.Location.dtGreetings;
        var greetingTrigger = GetCelesteGreetingTrigger(dollRight.girlDefinition, dtGreetings);
        if (greetingTrigger != null)
        {
            dollRight.ReadDialogTrigger(greetingTrigger, DialogLineFormat.PASSIVE, -1);
        }
    }

    private static bool _alternateNightGreeting;

    internal static DialogTriggerDefinition GetCelesteGreetingTrigger(
        GirlDefinition celesteDef,
        DialogTriggerDefinition[] dtGreetings)
    {
        if (celesteDef == null || dtGreetings == null || dtGreetings.Length == 0) return null;

        // Celeste only has dialog lines for Evening (2) and Night (3).
        // daytimeElapsed does not increment during Rogue Date runs, so alternate explicitly between both.
        var preferNight = _alternateNightGreeting;
        var firstIdx = preferNight ? 3 : 2;
        var secondIdx = preferNight ? 2 : 3;

        if (firstIdx < dtGreetings.Length && HasDialogLines(celesteDef, dtGreetings[firstIdx]))
        {
            _alternateNightGreeting = !preferNight;
            return dtGreetings[firstIdx];
        }
        if (secondIdx < dtGreetings.Length && HasDialogLines(celesteDef, dtGreetings[secondIdx]))
        {
            _alternateNightGreeting = preferNight;
            return dtGreetings[secondIdx];
        }
        return null;
    }

    private void ReturnToHub()
    {
        var hotelRoom = ModInterface.GameData.GetLocation(LocationId.HotelRoom);
        if (hotelRoom == null)
        {
            ModInterface.Log.Error("RogueDate: Could not find Hub location (HotelRoom).");
            return;
        }

        QueueTransition(new GameStateHub.Payload());
        Game.Session.Location.Depart(hotelRoom, null, false);
    }

    public override void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback)
    {
        if (payload != null)
        {
            _pendingState = payload;
        }

        _menuPanel?.Hide();

        var dollRight = Game.Session?.gameCanvas?.GetDoll(DollOrientationType.RIGHT);
        var valedictionTrigger = Game.Session?.Location?.dtValediction;

        if (dollRight != null
            && dollRight.girlDefinition != null
            && HasDialogLines(dollRight.girlDefinition, valedictionTrigger))
        {
            _continueTransitionCallback = continueTransitionCallback;
            _targetDoll = dollRight;
            _targetDoll.DialogBoxHiddenEvent += On_ValedictionDialogRead;
            _targetDoll.ReadDialogTrigger(valedictionTrigger, DialogLineFormat.ACTIVE, -1);
            return;
        }

        continueTransitionCallback?.Invoke();
    }

    private void On_ValedictionDialogRead(UiDoll doll)
    {
        if (_targetDoll != null)
        {
            _targetDoll.DialogBoxHiddenEvent -= On_ValedictionDialogRead;
        }

        _continueTransitionCallback?.Invoke();
        _continueTransitionCallback = null;
    }

    internal static bool HasDialogLines(GirlDefinition girlDef, DialogTriggerDefinition triggerDef)
    {
        if (girlDef == null || triggerDef == null) return false;

        return triggerDef.GetExpansion().TryGetLineSet(triggerDef, girlDef.ModId(), out var lineSet)
            && lineSet?.dialogLines != null
            && lineSet.dialogLines.Any(x => x != null);
    }

    internal static bool HasDialogLineAt(GirlDefinition girlDef, DialogTriggerDefinition triggerDef, int lineIndex)
    {
        if (girlDef == null || triggerDef == null || lineIndex < 0) return false;

        return triggerDef.GetExpansion().TryGetLineSet(triggerDef, girlDef.ModId(), out var lineSet)
            && lineSet?.dialogLines != null
            && lineIndex < lineSet.dialogLines.Count
            && lineSet.dialogLines[lineIndex] != null;
    }

    public override IGameStatePayload GeneratePayload() => new Payload();
}
