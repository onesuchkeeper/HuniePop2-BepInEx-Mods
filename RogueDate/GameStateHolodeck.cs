using System;
using System.Linq;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using RogueDate.Ids;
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

    private HologramDollController _hologramController;
    private HolodeckMenuPanel _menuPanel;
    private Action _continueTransitionCallback;
    private UiDoll _targetDoll;
    private bool _disposed;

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
            _hologramController.AddFlickerInTweens(args.Sequence, 2.55f);
        }
    }

    private void On_LocationDepartSequence(LocationDepartSequenceArgs args)
    {
        if (args == null) return;

        args.SlideRightDollOut = false;

        if (args.Sequence != null && _hologramController != null)
        {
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
            int outfitIndex = celesteDef.defaultOutfitIndex;
            int hairstyleIndex = celesteDef.defaultHairstyleIndex;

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

    private void On_PreLocationSettled(LocationSettledArgs args)
    {
        if (!args.hasArrivalCutscene)
        {
            PlayGreeting();
        }

        _menuPanel = HolodeckMenuPanel.Create(ReturnToHub);
    }

    private void PlayGreeting()
    {
        var dollRight = Game.Session?.gameCanvas?.GetDoll(DollOrientationType.RIGHT);
        if (dollRight == null || dollRight.girlDefinition == null) return;

        var dtGreetings = Game.Session.Location.dtGreetings;
        if (dtGreetings == null || dtGreetings.Length == 0) return;

        int greetingIndex = Mathf.Clamp(Game.Persistence.playerFile.daytimeElapsed % 4, 0, dtGreetings.Length - 1);
        var greetingTrigger = dtGreetings[greetingIndex];

        if (HasDialogLines(dollRight.girlDefinition, greetingTrigger))
        {
            dollRight.ReadDialogTrigger(greetingTrigger, DialogLineFormat.PASSIVE, -1);
        }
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

    private static bool HasDialogLines(GirlDefinition girlDef, DialogTriggerDefinition triggerDef)
    {
        if (girlDef == null || triggerDef == null) return false;

        return triggerDef.GetExpansion().TryGetLineSet(triggerDef, girlDef.ModId(), out var lineSet)
            && lineSet?.dialogLines != null
            && lineSet.dialogLines.Any(x => x != null);
    }

    public override IGameStatePayload GeneratePayload() => new Payload();
}
