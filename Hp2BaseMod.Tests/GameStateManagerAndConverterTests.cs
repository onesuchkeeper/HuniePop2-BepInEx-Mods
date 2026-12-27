using System.Collections.Generic;
using Newtonsoft.Json;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class GameStateManagerAndConverterTests
{
    private class PayloadOne : IGameStatePayload
    {
        public string Label { get; set; }
    }

    private class PayloadTwo : IGameStatePayload
    {
        public int Count { get; set; }
    }

    private class UnregisteredPayload : IGameStatePayload { }

    private class TrackedState : IGameState
    {
        public RelativeId Id { get; set; }
        public bool Disposed { get; private set; }
        public bool IsSavable => true;
        public void DepartTransition(IGameStatePayload nextState, System.Action onFinish) { }
        public void DepartTransition(System.Action onFinish) { }
        public IGameStatePayload GeneratePayload() => null;
        public void Dispose() => Disposed = true;
    }

    private class HubStubFactory : IGameStateFactory<GameStateHub.Payload>
    {
        public IGameState Create(GameStateHub.Payload payload) => new TrackedState { Id = GameStateId.Hub };
        public string GetProfileString(PlayerFile playerFile) => "Hub";
        public bool ValidateSave(SaveFile save, out string error) { error = null; return true; }
    }

    private class PayloadOneFactory : IGameStateFactory<PayloadOne>
    {
        public bool ReturnNull = false;
        public IGameState Create(PayloadOne payload) => ReturnNull ? null : new TrackedState { Id = new RelativeId(1, 1) };
        public string GetProfileString(PlayerFile playerFile) => "One";
        public bool ValidateSave(SaveFile save, out string error) { error = null; return true; }
    }

    private class PayloadTwoFactory : IGameStateFactory<PayloadTwo>
    {
        public IGameState Create(PayloadTwo payload) => new TrackedState { Id = new RelativeId(1, 2) };
        public string GetProfileString(PlayerFile playerFile) => "Two";
        public bool ValidateSave(SaveFile save, out string error) { error = null; return true; }
    }

    private static void SetupRegistry(out PayloadOneFactory oneFactory)
    {
        ModInterface.ResetForTesting();
        oneFactory = new PayloadOneFactory();

        var registry = new GameStateFactoryRegistry();
        registry.Register(GameStateId.Hub, new HubStubFactory());
        registry.Register(new RelativeId(1, 1), oneFactory);
        registry.Register(new RelativeId(1, 2), new PayloadTwoFactory());

        var provider = new GameDefinitionProvider(
            TestFixtures.CreateUninitialized<GameData>(),
            new(), new(), new(), new(), new(), new(), new(),
            registry,
            new(), new());
        ModInterface.SetGameDataForTesting(provider);
    }

    [Fact]
    public void ChangeState_SubstitutesPayloadDisposesPreviousFiresEventAndHandlesNull()
    {
        SetupRegistry(out _);
        var manager = ModInterface.GameState;
        var transitions = new List<(RelativeId? prev, RelativeId curr)>();
        manager.GameStateChanged += t => transitions.Add(t);

        // Initial transition to PayloadOne
        manager.ChangeState(new PayloadOne { Label = "start" });
        var firstState = Assert.IsType<TrackedState>(manager.CurrentState);
        Assert.Equal(new RelativeId(1, 1), firstState.Id);

        // Substitute PayloadOne -> PayloadTwo via ResolveStatePayload
        ModInterface.Events.ResolveStatePayload += args =>
        {
            if (args.Payload is PayloadOne)
            {
                args.Payload = new PayloadTwo { Count = 7 };
            }
        };

        manager.ChangeState(new PayloadOne());
        Assert.True(firstState.Disposed);
        var secondState = Assert.IsType<TrackedState>(manager.CurrentState);
        Assert.Equal(new RelativeId(1, 2), secondState.Id);

        // Null resolved payload is ignored and does not dispose current state
        ModInterface.Events.ResolveStatePayload += args => args.Payload = null;
        manager.ChangeState(new PayloadTwo());
        Assert.False(secondState.Disposed);
        Assert.Same(secondState, manager.CurrentState);

        Assert.Equal(new (RelativeId?, RelativeId)[]
        {
            (null, new RelativeId(1, 1)),
            (new RelativeId(1, 1), new RelativeId(1, 2)),
        }, transitions);
    }

    [Fact]
    public void ChangeState_FallsBackToHubWhenFactoryReturnsNull()
    {
        SetupRegistry(out var oneFactory);
        oneFactory.ReturnNull = true;

        ModInterface.GameState.ChangeState(new PayloadOne());
        Assert.Equal(GameStateId.Hub, ModInterface.GameState.CurrentState.Id);
    }

    [Fact]
    public void GameStateLoading_CanBeEnteredBeforeGameDataInitialized()
    {
        ModInterface.ResetForTesting();
        Assert.Null(ModInterface.GameData);
        Assert.False(ModInterface.IsDataLoaded);

        ModInterface.GameState.ChangeState(new GameStateLoading.Payload());

        Assert.NotNull(ModInterface.GameState.CurrentState);
        Assert.Equal(GameStateId.Loading, ModInterface.GameState.CurrentState.Id);
        Assert.IsType<GameStateLoading>(ModInterface.GameState.CurrentState);
    }

    [Fact]
    public void ModLog_RecordsRecentLinesAndRaisesLogWritten()
    {
        var log = new ModLog("Hp2BaseMod.TestLog");
        var streamed = new List<string>();
        log.LogWritten += line => streamed.Add(line);

        log.Message("Hello log");
        log.Warning("Careful");
        log.SaveChange("Cleaned item");

        var recent = log.GetRecentLines();
        Assert.Equal(3, recent.Length);
        Assert.Equal(recent, streamed);
        Assert.Contains("Hello log", recent[0]);
        Assert.Contains("WARNING", recent[1]);
        Assert.Contains("SAVE_CHANGE", recent[2]);
    }

    [Fact]
    public void GameStatePayloadConverter_RoundTripsAndHandlesUnknownOrUnregistered()
    {
        SetupRegistry(out _);
        var settings = new JsonSerializerSettings();
        settings.Converters.Add(new GameStatePayloadConverter());

        IGameStatePayload payload = new PayloadTwo { Count = 99 };
        var json = JsonConvert.SerializeObject(payload, typeof(IGameStatePayload), settings);
        var roundTripped = JsonConvert.DeserializeObject<IGameStatePayload>(json, settings);

        var typed = Assert.IsType<PayloadTwo>(roundTripped);
        Assert.Equal(99, typed.Count);

        // Unknown GameStateId deserializes to null
        var unknown = JsonConvert.DeserializeObject<IGameStatePayload>(@"{ ""GameStateId"": ""99.99"" }", settings);
        Assert.Null(unknown);

        // Unregistered payload type throws JsonSerializationException
        Assert.Throws<JsonSerializationException>(() =>
            JsonConvert.SerializeObject(new UnregisteredPayload(), typeof(IGameStatePayload), settings));
    }

    [Fact]
    public void ModEvents_StateUiQueries_ReturnSafeDefaultsAndSupportTitleState()
    {
        ModInterface.ResetForTesting();

        using var title = new GameStateTitle();
        Assert.Equal(GameStateId.Title, title.Id);
        Assert.False(title.IsSavable);

        var cellphoneVis = ModInterface.Events.NotifyQueryCellphoneVisibility(null);
        Assert.True(cellphoneVis.Hidden);

        var finderStatus = ModInterface.Events.NotifyQueryFinderStatus();
        Assert.False(finderStatus.Status.Available);
        Assert.False(finderStatus.Status.SlotsReady);
        Assert.Equal(3, finderStatus.Status.MessageIndex);

        var finderChosen = ModInterface.Events.NotifyFinderSlotChosen(null, null);
        Assert.False(finderChosen.Handled);

        var storeArgs = ModInterface.Events.NotifyQueryStoreApp();
        Assert.False(storeArgs.Allowed);
        Assert.False(storeArgs.ShowNotice);

        var pairArgs = ModInterface.Events.NotifyQueryPairApp();
        Assert.False(pairArgs.Allowed);
        Assert.False(pairArgs.ShowCurrentPair);

        var giftArgs = ModInterface.Events.NotifyQueryGiftAvailability();
        Assert.False(giftArgs.AllowGifts);
        Assert.False(giftArgs.ShowGirlHeads);
        Assert.False(giftArgs.FocusGirlOnGift);
        Assert.Equal("There are no girls nearby to give gifts to.", giftArgs.DirectGiftError);

        var dollArgs = ModInterface.Events.NotifyQueryDollBehavior(null);
        Assert.False(dollArgs.DialogIgnoresCellphone);
        Assert.False(dollArgs.FocusIsInteractive);

        var arriveArgs = new LocationArriveArgs();
        Assert.False(arriveArgs.autosave);
    }

    [Fact]
    public void ModEvents_StateUiQueries_RespectSubscribersAndCleanup()
    {
        ModInterface.ResetForTesting();

        void OnStore(StoreAppQueryArgs args)
        {
            args.Allowed = true;
            args.ShowNotice = true;
        }

        ModInterface.Events.QueryStoreApp += OnStore;
        var active = ModInterface.Events.NotifyQueryStoreApp();
        Assert.True(active.Allowed);
        Assert.True(active.ShowNotice);

        ModInterface.Events.QueryStoreApp -= OnStore;
        var afterDispose = ModInterface.Events.NotifyQueryStoreApp();
        Assert.False(afterDispose.Allowed);
        Assert.False(afterDispose.ShowNotice);
    }
}
