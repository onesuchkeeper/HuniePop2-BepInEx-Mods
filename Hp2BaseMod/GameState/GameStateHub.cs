using System;
using Hp2BaseMod.GameDataInfo;

namespace Hp2BaseMod;

/// <summary>
/// Active at the hub. The hub has no girls to be with: the only girl is the one who runs it.
/// </summary>
public sealed class GameStateHub : GameStateLocation
{
    public class Factory : IGameStateFactory<Payload>
    {
        public IGameState Create(Payload payload) => new GameStateHub();

        public string GetProfileString(PlayerFile playerFile) => "Kyu";

        public bool ValidateSave(SaveFile saveFile, out string error)
        {
            error = string.Empty;
            return true;
        }
    }

    [Serializable]
    public class Payload : IGameStatePayload
    {
        
    }

    public override RelativeId Id => GameStateId.Hub;
    public override bool IsSavable => true;

    public GameStateHub()
        : base()
    {
        var locationManager = Game.Session.Location.GetExpansion();
        locationManager.PreLocationArrive += On_PreLocationArrive;
        locationManager.LocationArrived += On_LocationArrived;
        locationManager.PreLocationSettled += OnPreLocationSettled;
        locationManager.ResolveDollStyles += OnResolveDollStyles;

        var hubManager = Game.Session.Hub.GetExpansion();
        hubManager.StateDeparting += On_StateDeparting;
        hubManager.PrePrepHub += On_PrePrepHub;
        hubManager.QueryCanPause += On_QueryCanPause;

        ModInterface.Events.FinderSlotSelected += On_FinderSlotSelected;
        ModInterface.Events.QueryCellphoneVisibility += On_QueryCellphoneVisibility;
        ModInterface.Events.QueryFinderStatus += On_QueryFinderStatus;
        ModInterface.Events.FinderSlotChosen += On_FinderSlotChosen;
        ModInterface.Events.QueryStoreApp += On_QueryStoreApp;
        ModInterface.Events.QueryPairApp += On_QueryPairApp;
        ModInterface.Events.QueryDollBehavior += On_QueryDollBehavior;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pendingState = null;

            if (Game.Session?.Location != null)
            {
                var locationManager = Game.Session.Location.GetExpansion();
                locationManager.PreLocationArrive -= On_PreLocationArrive;
                locationManager.LocationArrived -= On_LocationArrived;
                locationManager.PreLocationSettled -= OnPreLocationSettled;
                locationManager.ResolveDollStyles -= OnResolveDollStyles;
            }

            if (Game.Session?.Hub != null)
            {
                var hubManager = Game.Session.Hub.GetExpansion();
                hubManager.StateDeparting -= On_StateDeparting;
                hubManager.PrePrepHub -= On_PrePrepHub;
                hubManager.QueryCanPause -= On_QueryCanPause;
            }

            ModInterface.Events.FinderSlotSelected -= On_FinderSlotSelected;
            ModInterface.Events.QueryCellphoneVisibility -= On_QueryCellphoneVisibility;
            ModInterface.Events.QueryFinderStatus -= On_QueryFinderStatus;
            ModInterface.Events.FinderSlotChosen -= On_FinderSlotChosen;
            ModInterface.Events.QueryStoreApp -= On_QueryStoreApp;
            ModInterface.Events.QueryPairApp -= On_QueryPairApp;
            ModInterface.Events.QueryDollBehavior -= On_QueryDollBehavior;
        }

        base.Dispose(disposing);
    }

    private void On_PrePrepHub(PrepHubArgs args)
    {
        args.ShowHubMenu = true;
    }

    private void On_QueryCanPause(CanPauseArgs args)
    {
        args.CanPause = Game.Session.Hub.hubStepType == HubStepType.ROOT;
    }

    private void On_QueryCellphoneVisibility(CellphoneVisibilityArgs args)
    {
        args.Hidden = args.Cellphone.hideOnHub;
    }

    /// <summary>
    /// The finder is always there. Its slots are ready while the root menu is showing, or while the player still has to pick
    /// the first location (the finder is how they do it).
    /// </summary>
    private void On_QueryFinderStatus(FinderStatusQueryArgs args)
    {
        var rootMenuShowing = Game.Session.Hub.hubStepType == HubStepType.ROOT
            && Game.Manager.Windows.IsWindowActive(Game.Session.Dialog.dialogOptionsWindow, true, false);

        var firstLocationPending = Game.Persistence.playerFile.GetFlagValue(Game.Session.Hub.firstLocationFlag) < 0;

        args.Status = FinderStatus.Present(rootMenuShowing || firstLocationPending, 2);
    }

    /// <summary>
    /// The first location pick is only recorded: the flag is set to the place and the phone closes, and the player stays.
    /// Every pick after that has the player leave, after the hub has been wound down.
    /// </summary>
    private void On_FinderSlotChosen(FinderSlotChosenArgs args)
    {
        if (Game.Persistence.playerFile.GetFlagValue(Game.Session.Hub.firstLocationFlag) < 0)
        {
            Game.Persistence.playerFile.SetFlagValue(Game.Session.Hub.firstLocationFlag, args.Slot.locationDefinition.id);
            args.App.cellphone.Close();
            args.Handled = true;
            return;
        }

        Game.Session.Hub.BailHub();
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
        // the hub girl talks beside the phone as much as without it
        args.DialogIgnoresCellphone = true;
    }

    private void On_PreLocationArrive(LocationArriveArgs args)
    {
        args.cellphoneOnLeft = true;
        args.autosave = true;
    }

    private void OnPreLocationSettled(LocationSettledArgs args)
    {
        ModInterface.Log.Message("Hub pre location settled");
        if (!args.hasArrivalCutscene)
        {
            Game.Session.gameCanvas
                .GetDoll(DollOrientationType.RIGHT)
                .ReadDialogTrigger(Game.Session.Hub.GetGreeting(), DialogLineFormat.PASSIVE, -1);
        }

        ModInterface.Log.Message("GameState.Hub: settled - starting hub");
        Game.Session.Hub.StartHub();
    }

    private void OnResolveDollStyles(ResolveDollStylesArgs args)
    {
        var hubDef = Game.Session.Hub.hubGirlDefinition;
        var expansion = hubDef.GetExpansion();

        // the hub girl is the only girl, on the right
        Game.Session.gameCanvas.dollLeft.UnloadGirl();
        Game.Session.gameCanvas.dollRight.LoadGirl(hubDef, -1, -1, -1, null);

        int outfitIndex = GetRandomValidIndex(hubDef.outfits);
        var outfit = hubDef.outfits[outfitIndex];

        // For the normal hub randomization, skip nsfw outfits entirely.
        if (outfit.GetExpansion().IsNSFW) return;

        var style = new GirlStyleInfo
        {
            OutfitId = expansion.OutfitLookup[outfitIndex],
            HairstyleId = outfit.pairHairstyleIndex != -1
                ? expansion.HairstyleLookup[outfit.pairHairstyleIndex]
                : expansion.HairstyleLookup[GetRandomValidIndex(hubDef.hairstyles)]
        };

        var requestArgs = ModInterface.Events.NotifyRequestStyleChange(hubDef, args.Location, 0.1f, style, false);

        if (ShouldApply(requestArgs.ApplyChance))
        {
            requestArgs.Style.Apply(
                Game.Session.gameCanvas.dollRight,
                hubDef.defaultOutfitIndex,
                hubDef.defaultHairstyleIndex);
        }
    }

    private void On_StateDeparting(IGameStatePayload id)
    {
        _pendingState = id;
    }

    private void On_FinderSlotSelected(UiAppFinderSlot slot)
    {
        _pendingState = new GameStateSim.Payload(slot.playerFileFinderSlot.girlPairDefinition.ModId());
    }

    private Action _continueTransitionCallback;
    private UiDoll _targetDoll;

    public override void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback)
    {
        if (payload != null)
        {
            _pendingState = payload;
        }

        var dialogTriggerDefinition = Game.Session.Hub.GetValediction();

        if (dialogTriggerDefinition != null)
        {
            _continueTransitionCallback = continueTransitionCallback;
            _targetDoll = Game.Session.gameCanvas.GetDoll(DollOrientationType.RIGHT);
            _targetDoll.DialogBoxHiddenEvent += OnValedictionDialogRead;
            _targetDoll.ReadDialogTrigger(dialogTriggerDefinition, DialogLineFormat.ACTIVE, -1);
            return;
        }
        else
        {
            continueTransitionCallback();
        }
    }

    private void OnValedictionDialogRead(UiDoll doll)
    {
        if (_targetDoll == null)
        {
            ModInterface.Log.Warning("Valediction triggered with no target doll");
            return;
        }

        _targetDoll.DialogBoxHiddenEvent -= OnValedictionDialogRead;
        _continueTransitionCallback?.Invoke();
        _continueTransitionCallback = null;
    }

    private void On_LocationArrived(LocationArriveArgs args)
    {
        Game.Session.Puzzle.puzzleStatus.Clear();
        FinishArrival(args);
    }

    public override IGameStatePayload GeneratePayload() => new Payload();
}