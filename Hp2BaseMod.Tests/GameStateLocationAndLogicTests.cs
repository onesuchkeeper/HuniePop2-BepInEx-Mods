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
        public override void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback) { }
        public override IGameStatePayload GeneratePayload() => null;
    }

    private class StubPayload : IGameStatePayload
    {
        public string Name;
    }

    private class StubPuzzleState(PuzzleStatusType conditionDateType) : StubLocationState, IPuzzleState
    {
        public PuzzleStatusType ConditionDateType { get; } = conditionDateType;
        public int MinMovesRemaining => 0;
        public bool ChecksStaminaFreezeOnStart => false;
        public bool PopulatesRandomAilments => false;
        public bool? LockedAltGirlFocus => null;
        public bool FailsWhenOutOfMoves => true;
        public bool AllowsGift => false;
        public bool AllowsForfeit => false;
        public bool CreatesReplacementTokens => true;
        public bool SwitchesFocusInBonusRound => false;
        public bool IsRepeatDate => false;
        public bool SuppressesDollDialog => false;
        public bool UnlocksStylesAfterRewards => false;
        public bool UnlocksStylesAfterRoundClear => false;
        public int GetInitialMoves(SettingDifficulty difficulty) => 0;
        public int GetMaxMoves(SettingDifficulty difficulty) => 0;
        public bool IsBonusRound(int roundIndex, int girlsRemaining) => false;
        public void TakeRoundGirls(List<GirlDefinition> girlList, GirlDefinition[] roundGirls) { }
        public void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
        {
            affectionGoal = 0;
            bonusDrainDelay = -1f;
        }
        public bool MatchesTutorialCondition(bool requireScripted) => false;
        public bool AllowsMove(UiPuzzleSlot from, UiPuzzleSlot to) => true;
        public bool AllowsAction(PuzzleTutorialStepType action) => true;
        public bool AllowsTokenPickup(UiPuzzleSlot slot) => true;
        public bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
        {
            label = null;
            return false;
        }
        public void OnPhotoWindowClosed() { }
        public void OnPuzzleStarting() { }
        public void OnRoundOver(PuzzleRoundOverContext context) { }
        public void OnNextRound() { }
        public void OnPuzzleStateChanged() { }
        public void OnPuzzleEnded(bool succeeded) { }
        public int GetPostRewardFruitCount(int baseFruitCount, out bool failed)
        {
            failed = false;
            return baseFruitCount;
        }
        public void GetPostRewardFruits(int rewardIndex, out ItemDefinition forFocused, out ItemDefinition forUnfocused)
        {
            forFocused = null;
            forUnfocused = null;
        }
        public bool TryConsumePostRewardFruit(ItemDefinition fruitItem) => false;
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
    public void UiBackgroundBarStatePatch_IsNonstopBanner_HandlesPendingAndCurrentState()
    {
        // When a girl pair is present, never show the nonstop banner
        var nonstopState = new StubPuzzleState(PuzzleStatusType.NONSTOP);
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(nonstopState, hasGirlPair: true));

        // Without a girl pair and no pending state, uses current state's ConditionDateType
        Assert.True(UiBackgroundBarStatePatch.IsNonstopBanner(nonstopState, hasGirlPair: false));
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(new StubPuzzleState(PuzzleStatusType.NORMAL), hasGirlPair: false));
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(new StubPuzzleState(PuzzleStatusType.BOSS), hasGirlPair: false));
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(new StubLocationState(), hasGirlPair: false));

        // Pending transition overrides departing state (e.g. leaving nonstop puzzle for hub/special)
        nonstopState.QueueTransition(new GameStateHub.Payload());
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(nonstopState, hasGirlPair: false));

        nonstopState.QueueTransition(new GameStateSpecial.Payload());
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(nonstopState, hasGirlPair: false));

        nonstopState.QueueTransition(new GameStatePuzzle.Payload(PuzzleStateId.Normal));
        Assert.False(UiBackgroundBarStatePatch.IsNonstopBanner(nonstopState, hasGirlPair: false));

        // Leaving hub/sim/location for a nonstop puzzle shows nonstop banner
        var hubLike = new StubLocationState();
        hubLike.QueueTransition(new GameStatePuzzle.Payload(PuzzleStateId.Nonstop));
        Assert.True(UiBackgroundBarStatePatch.IsNonstopBanner(hubLike, hasGirlPair: false));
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

    [Fact]
    public void BossPairArrival_DoesNotUnloadOrOverrideSoulsOutsideVanillaBossPuzzle()
    {
        var bossPair = TestFixtures.CreateUninitialized<GirlPairDefinition>();
        var regularPair = TestFixtures.CreateUninitialized<GirlPairDefinition>();

        var normalPuzzle = new StubPuzzleState(PuzzleStatusType.NORMAL);
        var bossPuzzle = new StubPuzzleState(PuzzleStatusType.BOSS);
        var nonPuzzle = new StubLocationState();

        Assert.False(GameStateLocation.ShouldUnloadDollsOnArrival(bossPair, bossPair, normalPuzzle));
        Assert.False(GameStateLocation.ShouldUnloadDollsOnArrival(bossPair, bossPair, nonPuzzle));
        Assert.False(GameStateLocation.ShouldUnloadDollsOnArrival(regularPair, bossPair, bossPuzzle));
        Assert.False(GameStateLocation.ShouldUnloadDollsOnArrival(null, bossPair, bossPuzzle));
        Assert.True(GameStateLocation.ShouldUnloadDollsOnArrival(bossPair, bossPair, bossPuzzle));

        Assert.False(ExpandedLocationManager.IsBossSoulOverrideActive(bossPair, bossPair, normalPuzzle));
        Assert.False(ExpandedLocationManager.IsBossSoulOverrideActive(bossPair, bossPair, nonPuzzle));
        Assert.False(ExpandedLocationManager.IsBossSoulOverrideActive(regularPair, bossPair, bossPuzzle));
        Assert.True(ExpandedLocationManager.IsBossSoulOverrideActive(bossPair, bossPair, bossPuzzle));
    }

    [Fact]
    public void ExpandedUiWindowDialogOptions_ShouldShowScrollbar_OnlyWhenContentOverflowsViewport()
    {
        Assert.False(ExpandedUiWindowDialogOptions.ShouldShowScrollbar(300f, 300f));
        Assert.False(ExpandedUiWindowDialogOptions.ShouldShowScrollbar(300f, 300.4f));
        Assert.True(ExpandedUiWindowDialogOptions.ShouldShowScrollbar(300f, 374f));
    }
}
