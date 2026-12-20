using System.Collections.Generic;
using Hp2BaseMod.GameDataInfo.Interface;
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
        public bool AllowGifts => false;
        public bool AllowsStore => false;
        public bool StoreShowsNotice => false;
        public bool AllowsPairApp => false;
        public bool HasGirlsPresent => false;
        public bool DialogIgnoresCellphone => false;
        public bool DollFocusIsInteractive => false;
        public bool HintsSimStaminaCost => false;
        public bool AutosavesOnArrival => false;
        public bool ShowsHubMenu => false;
        public bool AllowsPause => false;
        public bool UseStylesOnDatesFlag => false;
        public void DepartTransition(IGameStatePayload nextState, System.Action onFinish) { }
        public void DepartTransition(System.Action onFinish) { }
        public IGameStatePayload GeneratePayload() => null;
        public string GetGiftError(ItemDefinition item) => null;
        public bool HidesCellphone(UiCellphone cellphone) => false;
        public FinderStatus GetFinderStatus() => default;
        public bool OnFinderSlotChosen(UiCellphoneAppFinder finder, UiAppFinderSlot slot) => false;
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
}
