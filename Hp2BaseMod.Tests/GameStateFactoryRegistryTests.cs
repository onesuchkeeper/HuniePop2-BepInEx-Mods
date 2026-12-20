using System;
using Xunit;

namespace Hp2BaseMod.Tests;

public class GameStateFactoryRegistryTests
{
    private class PayloadA : IGameStatePayload
    {
        public string Value;
    }

    private class PayloadB : IGameStatePayload { }

    private class StubState : IGameState
    {
        public string Value;
        public RelativeId Id => RelativeId.Default;
        public bool IsSavable => false;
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
        public void DepartTransition(IGameStatePayload nextState, Action onFinish) { }
        public void DepartTransition(Action onFinish) { }
        public IGameStatePayload GeneratePayload() => null;
        public string GetGiftError(ItemDefinition item) => null;
        public bool HidesCellphone(UiCellphone cellphone) => false;
        public FinderStatus GetFinderStatus() => default;
        public bool OnFinderSlotChosen(UiCellphoneAppFinder finder, UiAppFinderSlot slot) => false;
        public void Dispose() { }
    }

    private class FactoryA : IGameStateFactory<PayloadA>
    {
        public IGameState Create(PayloadA payload) => new StubState { Value = payload.Value };
        public string GetProfileString(PlayerFile playerFile) => string.Empty;
        public bool ValidateSave(SaveFile save, out string error)
        {
            error = null;
            return true;
        }
    }

    [Fact]
    public void RegisterAndCreate_WorkAndSupportReverseLookups()
    {
        var registry = new GameStateFactoryRegistry();
        var id = new RelativeId(1, 10);
        var factory = new FactoryA();

        registry.Register(id, factory);

        var state = Assert.IsType<StubState>(registry.Create(new PayloadA { Value = "ok" }));
        Assert.Equal("ok", state.Value);

        Assert.True(registry.TryGetFactory(id, out var byId));
        Assert.Same(factory, byId);

        Assert.True(registry.TryGetFactory(typeof(PayloadA), out var byType));
        Assert.Same(factory, byType);

        Assert.True(registry.TryGetId(typeof(PayloadA), out var resolvedId));
        Assert.Equal(id, resolvedId);

        Assert.True(registry.TryGetPayloadType(id, out var resolvedType));
        Assert.Equal(typeof(PayloadA), resolvedType);

        Assert.False(registry.TryGetFactory(new RelativeId(9, 9), out _));
        Assert.False(registry.TryGetId(typeof(PayloadB), out var missingId));
        Assert.Equal(RelativeId.Default, missingId);
    }

    [Fact]
    public void RegisterAndCreate_ThrowOnDuplicatesNullOrUnregistered()
    {
        var registry = new GameStateFactoryRegistry();
        var id = new RelativeId(1, 1);
        var factory = new FactoryA();

        registry.Register(id, factory);

        Assert.Throws<InvalidOperationException>(() => registry.Register(new RelativeId(1, 2), factory));
        Assert.Throws<InvalidOperationException>(() => registry.Register(id, new DummyFactoryB()));
        Assert.Throws<ArgumentNullException>(() => registry.Create(null));
        Assert.Throws<InvalidOperationException>(() => registry.Create(new PayloadB()));
    }

    private class DummyFactoryB : IGameStateFactory<PayloadB>
    {
        public IGameState Create(PayloadB payload) => new StubState();
        public string GetProfileString(PlayerFile playerFile) => string.Empty;
        public bool ValidateSave(SaveFile save, out string error)
        {
            error = null;
            return true;
        }
    }
}
