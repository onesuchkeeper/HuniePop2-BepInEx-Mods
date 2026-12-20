using System;
using System.Collections.Generic;
using Hp2BaseMod.GameDataInfo;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class GameStateLocationAndLogicTests
{
    private class StubLocationState : GameStateLocation
    {
        public override RelativeId Id => new RelativeId(1, 1);
        public override bool IsSavable => true;
        public override bool AllowsStore => false;
        public override bool StoreShowsNotice => false;
        public override bool AllowsPairApp => true;
        public override bool HasGirlsPresent => true;
        public override bool DialogIgnoresCellphone => false;
        public override bool DollFocusIsInteractive => true;
        public override bool HintsSimStaminaCost => false;
        public override bool AutosavesOnArrival => true;
        public override bool ShowsHubMenu => false;
        public override bool AllowsPause => true;
        public override bool UseStylesOnDatesFlag => false;
        public override void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback) { }
        public override FinderStatus GetFinderStatus() => default;
        public override string GetGiftError(ItemDefinition item) => null;
        public override bool HidesCellphone(UiCellphone cellphone) => false;
        public override bool OnFinderSlotChosen(UiCellphoneAppFinder app, UiAppFinderSlot slot) => false;
        public override IGameStatePayload GeneratePayload() => null;
    }

    private class StubPayload : IGameStatePayload
    {
        public string Name;
    }

    [Fact]
    public void GameStateLocation_ResolveGirlDefinitions_RespectsSidesFlipped()
    {
        var state = new StubLocationState();
        var g1 = TestFixtures.CreateUninitialized<GirlDefinition>();
        var g2 = TestFixtures.CreateUninitialized<GirlDefinition>();
        var pair = TestFixtures.CreateUninitialized<GirlPairDefinition>();
        pair.girlDefinitionOne = g1;
        pair.girlDefinitionTwo = g2;

        state.ResolveGirlDefinitions(pair, sidesFlipped: false, out var left, out var right);
        Assert.Same(g1, left);
        Assert.Same(g2, right);

        state.ResolveGirlDefinitions(pair, sidesFlipped: true, out left, out right);
        Assert.Same(g2, left);
        Assert.Same(g1, right);
    }

    [Fact]
    public void GameStateLocation_ResolveMeetingAndDefaultStyles_Work()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.GirlPair, 1);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 2);

        var pair = TestFixtures.CreateUninitialized<GirlPairDefinition>();
        pair.id = 1;
        pair.introductionPair = true;

        var style1 = new GirlStyleInfo(new RelativeId(1, 0), new RelativeId(1, 1));
        var style2 = new GirlStyleInfo(new RelativeId(2, 0), new RelativeId(2, 1));
        pair.GetExpansion().PairStyle = new PairStyleInfo
        {
            MeetingGirlOne = style1,
            MeetingGirlTwo = style2,
        };

        var location = TestFixtures.CreateUninitialized<LocationDefinition>();
        location.id = 2;
        location.GetExpansion().DefaultStyle = new RelativeId(-1, (int)GirlStyleType.PARTY);

        var playerPair = TestFixtures.CreateUninitialized<PlayerFileGirlPair>();
        playerPair.relationshipType = GirlPairRelationshipType.UNKNOWN;

        var state = new StubLocationState();

        // UNKNOWN relationship uses meeting styles (flipped)
        var (left, right, isCutscene) = state.ResolveDefaultStyles(pair, playerPair, location, sidesFlipped: true);
        Assert.Same(style2, left);
        Assert.Same(style1, right);
        Assert.True(isCutscene);

        // Known relationship uses location DefaultStyle
        playerPair.relationshipType = GirlPairRelationshipType.COMPATIBLE;
        (left, right, isCutscene) = state.ResolveDefaultStyles(pair, playerPair, location, sidesFlipped: false);
        Assert.NotNull(left);
        Assert.Same(left, right);
        Assert.False(isCutscene);

        // No location DefaultStyle falls back to (null, null, false)
        location.GetExpansion().DefaultStyle = null;
        (left, right, isCutscene) = state.ResolveDefaultStyles(pair, playerPair, location, sidesFlipped: false);
        Assert.Null(left);
        Assert.Null(right);
        Assert.False(isCutscene);
    }

    [Fact]
    public void GameStateLocation_QueueTransitionAndTryConsumePendingState_LastWriteWinsAndConsumesOnce()
    {
        var state = new StubLocationState();
        Assert.False(state.TryConsumePendingState(out _));

        var first = new StubPayload { Name = "first" };
        var second = new StubPayload { Name = "second" };
        state.QueueTransition(first);
        state.QueueTransition(second);

        Assert.True(state.TryConsumePendingState(out var consumed));
        Assert.Same(second, consumed);
        Assert.False(state.TryConsumePendingState(out _));
    }

    [Fact]
    public void NormalGirlState_TransitionsToUpsetOnBrokenHeartAndStaysNormalOtherwise()
    {
        var state = new NormalGirlState();
        Assert.Equal(PuzzleStatusGirlStateId.Normal, state.Id);
        Assert.Equal(PuzzleStatusGirlStateId.Upset, state.OnBrokenHeartMatched(null, null, 1));
        Assert.Equal(state.Id, state.OnMoveCompleted(null, null));
        Assert.Equal(state.Id, state.OnRevive(null, null));
        Assert.False(state.SatisfiesCondition((AbilityStepConditionType)0));
        Assert.False(state.SatisfiesCondition((GirlConditionType)0));
    }

    [Fact]
    public void Commands_EchoAndHelp_WorkAsExpected()
    {
        ModInterface.ResetForTesting();
        var echo = new EchoCommand();
        ModInterface.AddCommand(echo);

        Assert.True(echo.Invoke(new[] { "hello", "world" }, out var echoResult));
        Assert.Equal("hello world", echoResult);

        var help = new HelpCommand();
        Assert.False(help.Invoke(new string[0], out var badArgCount));
        Assert.Contains("Expected 1 input", badArgCount);

        Assert.True(help.Invoke(new[] { "ECHO" }, out var helpResult));
        Assert.Equal(echo.Help, helpResult);

        Assert.False(help.Invoke(new[] { "NOPE" }, out var notFound));
        Assert.Contains("No command", notFound);
    }
}
