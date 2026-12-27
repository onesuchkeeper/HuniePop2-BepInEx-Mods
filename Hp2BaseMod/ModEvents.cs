using System;
using System.Collections;
using System.Diagnostics;
using Hp2BaseMod.GameDataInfo;

namespace Hp2BaseMod;

/// <summary>
/// Events raised by the base mod for dependents.
/// </summary>
public class ModEvents
{
    public event Action<ResolveStatePayloadArgs> ResolveStatePayload;

    public class ResolveStatePayloadArgs : EventArgs
    {
        public IGameStatePayload Payload;
        public GirlPairDefinition GirlPair;
        public LocationDefinition Location;
    }

    internal void NotifyResolveStatePayload(ResolveStatePayloadArgs args) 
        => ResolveStatePayload?.Invoke(args);

    public delegate void PurifyDialogTextHandler(UiDoll doll, ref string text);
    public event PurifyDialogTextHandler PurifyDialogText;
    internal void NotifyPurifyDialogText(UiDoll doll, ref string text) => PurifyDialogText?.Invoke(doll, ref text);

    public event Action<UiTitleCanvas> PreTitleCanvasStart;
    internal void NotifyPreTitleCanvasStart(UiTitleCanvas canvas) => PreTitleCanvasStart?.Invoke(canvas);

    public event Action<UiTitleCanvas> TitleCanvasReady;
    internal void NotifyTitleCanvasReady(UiTitleCanvas canvas) => TitleCanvasReady?.Invoke(canvas);

    public event Action<UiTitleCanvas> TitleInitialAnimationComplete;
    internal void NotifyTitleInitialAnimationComplete(UiTitleCanvas canvas) => TitleInitialAnimationComplete?.Invoke(canvas);

    public event Action<UiTitleCanvas> TitleCanvasDestroyed;
    internal void NotifyTitleCanvasDestroyed(UiTitleCanvas canvas) => TitleCanvasDestroyed?.Invoke(canvas);

    public event Action<GameSession> GameSessionBegan;
    internal void NotifyGameSessionBegan() => GameSessionBegan?.Invoke(Game.Session);

    public event Action<GirlStateTransitionArgs> RequestGirlStateTransition;

    internal GirlStateTransitionArgs NotifyRequestGirlStateTransition(PuzzleStatusGirl statusGirl, RelativeId currentStateId, RelativeId targetStateId)
    {
        var args = new GirlStateTransitionArgs(statusGirl, currentStateId, targetStateId);
        RequestGirlStateTransition?.Invoke(args);
        return args;
    }

    /// <summary>
    /// Notifies before the game is saved
    /// </summary>
    public event Action PreGameSave;
    internal void NotifyPreSave() => PreGameSave?.Invoke();

    /// <summary>
    /// Notifies after the game is saved
    /// </summary>
    public event Action PostGameSave;
    internal void NotifyPostSave() => PostGameSave?.Invoke();

    /// <summary>
    /// Notifies before the save file is loaded
    /// </summary>
    public event Action<PlayerFile> PreLoadPlayerFile;
    internal void NotifyPreLoadSaveFile(PlayerFile file) => PreLoadPlayerFile?.Invoke(file);

    /// <summary>
    /// Notifies before data mods are implemented
    /// </summary>
    public event Action PreDataMods;
    internal void NotifyPreDataMods() => PreDataMods?.Invoke();
    internal Delegate[] GetPreDataModsInvocationList() => PreDataMods?.GetInvocationList();

    /// <summary>
    /// Delegate for coroutine loading steps run after <see cref="PreDataMods"/> so heavy imports can yield frames.
    /// </summary>
    public delegate IEnumerator PreDataModsStepHandler(Action<string> setStatus, Stopwatch frameTimer, int frameBudgetMs);

    /// <summary>
    /// Raised during the startup loading state after <see cref="PreDataMods"/> handlers and before data mods are applied.
    /// </summary>
    public event PreDataModsStepHandler PreDataModsSteps;
    internal Delegate[] GetPreDataModsStepsInvocationList() => PreDataModsSteps?.GetInvocationList();

    /// <summary>
    /// Notifies after data mods have been implemented
    /// </summary>
    public event Action PostDataMods;
    internal void NotifyPostDataMods() => PostDataMods?.Invoke();

    /// <summary>
    /// Notifies when a girl's style will potentially change<br/>
    /// </summary>
    public event Action<RequestStyleChangeEventArgs> RequestStyleChange;
    internal RequestStyleChangeEventArgs NotifyRequestStyleChange(GirlDefinition girl, LocationDefinition loc, float percentage, GirlStyleInfo style, bool isCutsceneStyle)
    {
        var args = new RequestStyleChangeEventArgs(girl, loc, percentage, style, isCutsceneStyle);
        RequestStyleChange?.Invoke(args);
        return args;
    }

    /// <summary>
    /// Triggers before SaveData is applied to the persistence<br/>
    /// This can be used to add additional data or unlock things
    /// </summary>
    public event Action<SaveData> PrePersistenceReset;
    internal void NotifyPrePersistenceReset(SaveData playerData) => PrePersistenceReset?.Invoke(playerData);

    /// <summary>
    /// Notifies after SaveData is applied to the persistence
    /// </summary>
    public event Action<SaveData> PostPersistenceReset;
    internal void NotifyPostPersistenceReset(SaveData playerData) => PostPersistenceReset?.Invoke(playerData);

    /// <summary>
    /// Notifies after a code is submitted
    /// </summary>
    public event Action<CodeDefinition> PostCodeSubmitted;
    internal void NotifyPostCodeSubmitted(CodeDefinition codeDefinition) => PostCodeSubmitted?.Invoke(codeDefinition);

    public event Action<UiPuzzleGrid> PrePuzzleStart;
    internal void NotifyPrePuzzleStart(UiPuzzleGrid grid) => PrePuzzleStart?.Invoke(grid);

    public event Action<UiPuzzleGrid> PostPuzzleStart;
    internal void NotifyPostPuzzleStart(UiPuzzleGrid grid) => PostPuzzleStart?.Invoke(grid);

    public event Action<PuzzleRoundOverArgs> PuzzleRoundOver;
    internal void NotifyPuzzleRoundOver(PuzzleRoundOverArgs args) => PuzzleRoundOver?.Invoke(args);

    public event Action<PostPuzzleRoundOverArgs> PostPuzzleRoundOver;
    internal void NotifyPostPuzzleRoundOver(PostPuzzleRoundOverArgs args) => PostPuzzleRoundOver?.Invoke(args);

    public event Action<TalkManager, int> PreTalkWith;
    internal void NotifyPreTalkWith(TalkManager manager, int dollIndex) => PreTalkWith?.Invoke(manager, dollIndex);

    public event Action<TalkManager, int> PostTalkWith;
    internal void NotifyPostTalkWith(TalkManager manager, int dollIndex) => PostTalkWith?.Invoke(manager, dollIndex);

    public event Action<LocationManager> LocationManagerReady;
    internal void NotifyLocationManagerReady(LocationManager manager) => LocationManagerReady?.Invoke(manager);

    public event Action<UiCellphoneTrashZone, ItemDefinition> ItemTrashed;
    internal void NotifyItemTrashed(UiCellphoneTrashZone trashZone, ItemDefinition itemDef) => ItemTrashed?.Invoke(trashZone, itemDef);

    public event Action<FinderSlotPopulateEventArgs> FinderSlotsPopulate;
    internal void NotifyPreFinderSlotPopulatePairs(FinderSlotPopulateEventArgs args) => FinderSlotsPopulate?.Invoke(args);

    public event Action<PlayerFile> PostFinderSlotsPopulate;
    internal void NotifyPostFinderSlotsPopulate(PlayerFile playerFile) => PostFinderSlotsPopulate?.Invoke(playerFile);

    public event Action<RequestUnlockedPhotosEventArgs> RequestUnlockedPhotos;
    internal void NotifyRequestUnlockedPhotos(RequestUnlockedPhotosEventArgs args) => RequestUnlockedPhotos?.Invoke(args);

    public event Action<RandomDollSelectedArgs> RandomDollSelected;
    internal void NotifyRandomDollSelected(RandomDollSelectedArgs args) => RandomDollSelected?.Invoke(args);

    public event Action<DateLocationSelectedArgs> DateLocationSelected;
    internal void NotifyDateLocationSelected(DateLocationSelectedArgs args) => DateLocationSelected?.Invoke(args);

    public event Action<SinglePhotoDisplayArgs> SinglePhotoDisplayed;
    internal void NotifySinglePhotoDisplayed(SinglePhotoDisplayArgs args) => SinglePhotoDisplayed?.Invoke(args);

    public event Action<PreDateDollResetArgs> PreDateDollReset;
    internal void NotifyPreDateDollReset(PreDateDollResetArgs args) => PreDateDollReset?.Invoke(args);

    public event Action<TalkFavQuestionResponseArgs> FavQuestionResponse;
    internal void NotifyFavQuestionResponse(TalkFavQuestionResponseArgs args) => FavQuestionResponse?.Invoke(args);

    public event Action<StoreProductsPopulateArgs> PopulateStoreProducts;
    internal void NotifyPopulateStoreProducts(StoreProductsPopulateArgs args) => PopulateStoreProducts?.Invoke(args);

    public event Action<PopulateHubOptionsArgs> PopulateHubOptions;
    internal void NotifyPopulateHubOptions(PopulateHubOptionsArgs args) => PopulateHubOptions?.Invoke(args);

    public event Action<UiAppFinderSlot> FinderSlotSelected;
    internal void NotifyFinderSlotSelected(UiAppFinderSlot finderSlot) => FinderSlotSelected?.Invoke(finderSlot);

    public event Action<int> SaveFileReset;
    internal void NotifySaveFileReset(int index) => SaveFileReset?.Invoke(index);

    public event Action<CellphoneVisibilityArgs> QueryCellphoneVisibility;
    internal CellphoneVisibilityArgs NotifyQueryCellphoneVisibility(UiCellphone cellphone)
    {
        var args = new CellphoneVisibilityArgs(cellphone);
        QueryCellphoneVisibility?.Invoke(args);
        return args;
    }

    public event Action<FinderStatusQueryArgs> QueryFinderStatus;
    internal FinderStatusQueryArgs NotifyQueryFinderStatus()
    {
        var args = new FinderStatusQueryArgs();
        QueryFinderStatus?.Invoke(args);
        return args;
    }

    public event Action<FinderSlotChosenArgs> FinderSlotChosen;
    internal FinderSlotChosenArgs NotifyFinderSlotChosen(UiCellphoneAppFinder app, UiAppFinderSlot slot)
    {
        var args = new FinderSlotChosenArgs(app, slot);
        FinderSlotChosen?.Invoke(args);
        return args;
    }

    public event Action<StoreAppQueryArgs> QueryStoreApp;
    internal StoreAppQueryArgs NotifyQueryStoreApp()
    {
        var args = new StoreAppQueryArgs();
        QueryStoreApp?.Invoke(args);
        return args;
    }

    public event Action<PairAppQueryArgs> QueryPairApp;
    internal PairAppQueryArgs NotifyQueryPairApp()
    {
        var args = new PairAppQueryArgs();
        QueryPairApp?.Invoke(args);
        return args;
    }

    public event Action<GiftAvailabilityArgs> QueryGiftAvailability;
    internal GiftAvailabilityArgs NotifyQueryGiftAvailability(ItemDefinition item = null)
    {
        var args = new GiftAvailabilityArgs(item);
        QueryGiftAvailability?.Invoke(args);
        return args;
    }

    public event Action<DollBehaviorArgs> QueryDollBehavior;
    internal DollBehaviorArgs NotifyQueryDollBehavior(UiDoll doll)
    {
        var args = new DollBehaviorArgs(doll);
        QueryDollBehavior?.Invoke(args);
        return args;
    }

    public event Action<StaminaHintQueryArgs> QueryStaminaHint;
    internal StaminaHintQueryArgs NotifyQueryStaminaHint(UiPuzzleStaminaHint hint)
    {
        var args = new StaminaHintQueryArgs(hint);
        QueryStaminaHint?.Invoke(args);
        return args;
    }

    public event Action<CutsceneStartArgs> PreCutsceneStart;
    internal CutsceneStartArgs NotifyPreCutsceneStart(
        CutsceneManager cutsceneManager,
        CutsceneDefinition cutsceneDefinition,
        CutsceneDefinition innerCutsceneDefinition)
    {
        var args = new CutsceneStartArgs(cutsceneManager, cutsceneDefinition, innerCutsceneDefinition);
        PreCutsceneStart?.Invoke(args);
        return args;
    }

    public class CutsceneStartArgs : EventArgs
    {
        public CutsceneManager CutsceneManager { get; }
        public CutsceneDefinition CutsceneDefinition { get; set; }
        public CutsceneDefinition InnerCutsceneDefinition { get; set; }
        public bool Cancel { get; set; }

        public CutsceneStartArgs(
            CutsceneManager cutsceneManager,
            CutsceneDefinition cutsceneDefinition,
            CutsceneDefinition innerCutsceneDefinition)
        {
            CutsceneManager = cutsceneManager;
            CutsceneDefinition = cutsceneDefinition;
            InnerCutsceneDefinition = innerCutsceneDefinition;
        }
    }
}
