namespace Hp2BaseMod;

/// <summary>
/// Registry of priority-claimed UI handler pools exposed via <see cref="ModInterface.Ui"/>.
/// </summary>
public class UiHandlerRegistry
{
    /// <summary>Pool of <see cref="CreditsAppUiHandler"/> instances.</summary>
    public UiHandlerPool<CreditsAppUiHandler> CreditsApp { get; } = new();

    /// <summary>Pool of <see cref="FinderAppUiHandler"/> instances.</summary>
    public UiHandlerPool<FinderAppUiHandler> FinderApp { get; } = new();

    /// <summary>Pool of <see cref="FinderSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<FinderSlotUiHandler> FinderSlot { get; } = new();

    /// <summary>Pool of <see cref="GirlsAppUiHandler"/> instances.</summary>
    public UiHandlerPool<GirlsAppUiHandler> GirlsApp { get; } = new();

    /// <summary>Pool of <see cref="GirlSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<GirlSlotUiHandler> GirlSlot { get; } = new();

    /// <summary>Pool of <see cref="PairsAppUiHandler"/> instances.</summary>
    public UiHandlerPool<PairsAppUiHandler> PairsApp { get; } = new();

    /// <summary>Pool of <see cref="PairSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<PairSlotUiHandler> PairSlot { get; } = new();

    /// <summary>Pool of <see cref="PairAppUiHandler"/> instances.</summary>
    public UiHandlerPool<PairAppUiHandler> PairApp { get; } = new();

    /// <summary>Pool of <see cref="ProfileAppUiHandler"/> instances.</summary>
    public UiHandlerPool<ProfileAppUiHandler> ProfileApp { get; } = new();

    /// <summary>Pool of <see cref="FavAnswerUiHandler"/> instances.</summary>
    public UiHandlerPool<FavAnswerUiHandler> FavAnswer { get; } = new();

    /// <summary>Pool of <see cref="NewAppUiHandler"/> instances.</summary>
    public UiHandlerPool<NewAppUiHandler> NewApp { get; } = new();

    /// <summary>Pool of <see cref="SaveFileSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<SaveFileSlotUiHandler> SaveFileSlot { get; } = new();

    /// <summary>Pool of <see cref="WardrobeAppUiHandler"/> instances.</summary>
    public UiHandlerPool<WardrobeAppUiHandler> WardrobeApp { get; } = new();

    /// <summary>Pool of <see cref="StyleSelectListUiHandler"/> instances.</summary>
    public UiHandlerPool<StyleSelectListUiHandler> StyleSelectList { get; } = new();

    /// <summary>Pool of <see cref="LevelMeterUiHandler"/> instances.</summary>
    public UiHandlerPool<LevelMeterUiHandler> LevelMeter { get; } = new();

    /// <summary>Pool of <see cref="LevelPlateUiHandler"/> instances.</summary>
    public UiHandlerPool<LevelPlateUiHandler> LevelPlate { get; } = new();

    /// <summary>Pool of <see cref="StatusAppUiHandler"/> instances.</summary>
    public UiHandlerPool<StatusAppUiHandler> StatusApp { get; } = new();

    /// <summary>Pool of <see cref="GiftsAppUiHandler"/> instances.</summary>
    public UiHandlerPool<GiftsAppUiHandler> GiftsApp { get; } = new();

    /// <summary>Pool of <see cref="StatusPortraitUiHandler"/> instances.</summary>
    public UiHandlerPool<StatusPortraitUiHandler> StatusPortrait { get; } = new();

    /// <summary>Pool of <see cref="RelationshipSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<RelationshipSlotUiHandler> RelationshipSlot { get; } = new();

    /// <summary>Pool of <see cref="ActionBubblesUiHandler"/> instances.</summary>
    public UiHandlerPool<ActionBubblesUiHandler> ActionBubbles { get; } = new();

    /// <summary>Pool of <see cref="BackgroundBarUiHandler"/> instances.</summary>
    public UiHandlerPool<BackgroundBarUiHandler> BackgroundBar { get; } = new();

    /// <summary>Pool of <see cref="PuzzleDateGiftsContainerUiHandler"/> instances.</summary>
    public UiHandlerPool<PuzzleDateGiftsContainerUiHandler> PuzzleDateGiftsContainer { get; } = new();

    /// <summary>Pool of <see cref="PhotosWindowUiHandler"/> instances.</summary>
    public UiHandlerPool<PhotosWindowUiHandler> PhotosWindow { get; } = new();

    /// <summary>Pool of <see cref="PhotoSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<PhotoSlotUiHandler> PhotoSlot { get; } = new();

    /// <summary>Pool of <see cref="ItemSlotUiHandler"/> instances.</summary>
    public UiHandlerPool<ItemSlotUiHandler> ItemSlot { get; } = new();

    /// <summary>Pool of <see cref="TooltipItemUiHandler"/> instances.</summary>
    public UiHandlerPool<TooltipItemUiHandler> TooltipItem { get; } = new();

    /// <summary>Pool of <see cref="ItemNotifierUiHandler"/> instances.</summary>
    public UiHandlerPool<ItemNotifierUiHandler> ItemNotifier { get; } = new();

    /// <summary>Pool of <see cref="DollPartUiHandler"/> instances.</summary>
    public UiHandlerPool<DollPartUiHandler> DollPart { get; } = new();

    /// <summary>Pool of <see cref="CursorUiHandler"/> instances.</summary>
    public UiHandlerPool<CursorUiHandler> Cursor { get; } = new();

    /// <summary>Pool of <see cref="BackgroundArtUiHandler"/> instances.</summary>
    public UiHandlerPool<BackgroundArtUiHandler> BackgroundArt { get; } = new();

    /// <summary>Pool of <see cref="BackgroundBlurUiHandler"/> instances.</summary>
    public UiHandlerPool<BackgroundBlurUiHandler> BackgroundBlur { get; } = new();
}
