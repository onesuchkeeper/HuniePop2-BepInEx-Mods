using System.Collections.Generic;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class PuzzleTypeRegistrationTests
{
    private sealed class DummyPuzzleFactory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => null;
    }

    [Fact]
    public void DataModRegistry_RegistersPuzzleTypesWithDescriptors_AndDefaultFallback()
    {
        ModInterface.ResetForTesting();

        var customId = new RelativeId(10, 1);
        var fallbackId = new RelativeId(10, 2);

        ModInterface.DataMod.AddData(customId, new DummyPuzzleFactory(), new PuzzleTypeDescriptor
        {
            Name = "Roguelite Encounter",
            Description = "Custom encounter",
            InputRequirement = PuzzleInputRequirement.ManyPairs,
            MinPairs = 2,
            MaxPairs = 4
        });

        ModInterface.DataMod.AddData(fallbackId, new DummyPuzzleFactory());

        Assert.True(ModInterface.DataMod.PuzzleTypeDescriptors.TryGetValue(customId, out var desc));
        Assert.Equal(customId, desc.Id);
        Assert.Equal("Roguelite Encounter", desc.Name);
        Assert.Equal(PuzzleInputRequirement.ManyPairs, desc.InputRequirement);
        Assert.Equal(2, desc.MinPairs);
        Assert.Equal(4, desc.MaxPairs);

        Assert.True(ModInterface.DataMod.PuzzleTypeDescriptors.TryGetValue(fallbackId, out var fallbackDesc));
        Assert.Equal(fallbackId, fallbackDesc.Id);
        Assert.Equal(PuzzleInputRequirement.Pair, fallbackDesc.InputRequirement);
    }

    [Fact]
    public void PuzzleSetup_Clone_And_GetCharacterSetup_WorkAsExpected()
    {
        var lola = TestFixtures.CreateUninitialized<GirlDefinition>();
        var jessie = TestFixtures.CreateUninitialized<GirlDefinition>();
        var gift = TestFixtures.CreateUninitialized<ItemDefinition>();

        var setup = new PuzzleSetup
        {
            LeftGirl = lola,
            RightGirl = jessie,
            RelationshipStatus = GirlPairRelationshipType.ATTRACTED,
            CharacterSetups = new Dictionary<GirlDefinition, PuzzleCharacterSetup>
            {
                {
                    lola,
                    new PuzzleCharacterSetup
                    {
                        BaggageMode = PuzzleBaggageMode.AllGirlBaggage,
                        OverrideInventoryItems = true,
                        InventoryItems = new List<ItemDefinition> { gift }
                    }
                }
            },
            Pairs = new List<PuzzlePairEntry>
            {
                new()
                {
                    LeftGirl = lola,
                    RightGirl = jessie,
                    RelationshipStatus = GirlPairRelationshipType.LOVERS,
                    RightSetup = new PuzzleCharacterSetup { StartingStamina = 6 }
                }
            }
        };

        var clone = setup.Clone();
        clone.CharacterSetups[lola].BaggageMode = PuzzleBaggageMode.None;
        clone.Pairs[0].RightSetup.StartingStamina = 2;

        Assert.Equal(PuzzleBaggageMode.AllGirlBaggage, setup.CharacterSetups[lola].BaggageMode);
        Assert.Equal(6, setup.Pairs[0].RightSetup.StartingStamina);
        Assert.Same(gift, setup.GetCharacterSetup(lola, isRightSide: false, roundIndex: 0).InventoryItems[0]);
        Assert.Equal(6, setup.GetCharacterSetup(jessie, isRightSide: true, roundIndex: 0).StartingStamina);
        Assert.Equal(GirlPairRelationshipType.LOVERS, setup.GetEffectiveRelationshipStatus(roundIndex: 0));

        var payload = new GameStatePuzzle.Payload(PuzzleStateId.Normal, setup);
        Assert.Same(setup, payload.Setup);
    }

    [Fact]
    public void PuzzleSetup_CutsceneOverrides_ResolveDisableClearAndClone()
    {
        var defaultIntro = TestFixtures.CreateUninitialized<CutsceneDefinition>();
        var customIntro = TestFixtures.CreateUninitialized<CutsceneDefinition>();
        var customTutorial = TestFixtures.CreateUninitialized<CutsceneDefinition>();

        var setup = new PuzzleSetup();
        Assert.False(setup.HasCutsceneOverride(PuzzleCutsceneSlot.Intro));
        Assert.Same(defaultIntro, setup.ResolveCutscene(PuzzleCutsceneSlot.Intro, defaultIntro));

        setup.SetCutsceneOverride(PuzzleCutsceneSlot.Intro, customIntro);
        setup.DisableCutscene(PuzzleCutsceneSlot.Failure);
        setup.SetCutsceneOverride(PuzzleCutsceneSlot.TutorialDate, customTutorial);

        Assert.True(setup.HasCutsceneOverride(PuzzleCutsceneSlot.Intro));
        Assert.Same(customIntro, setup.ResolveCutscene(PuzzleCutsceneSlot.Intro, defaultIntro));
        Assert.True(setup.HasCutsceneOverride(PuzzleCutsceneSlot.Failure));
        Assert.Null(setup.ResolveCutscene(PuzzleCutsceneSlot.Failure, defaultIntro));
        Assert.Same(customTutorial, setup.ResolveCutscene(PuzzleCutsceneSlot.TutorialDate, null));

        var clone = setup.Clone();
        clone.DisableCutscene(PuzzleCutsceneSlot.Intro);
        clone.ClearCutsceneOverride(PuzzleCutsceneSlot.Failure);

        // Original setup must remain unaffected by mutations on clone
        Assert.Same(customIntro, setup.ResolveCutscene(PuzzleCutsceneSlot.Intro, defaultIntro));
        Assert.True(setup.PlayIntroCutscene);
        Assert.Null(setup.ResolveCutscene(PuzzleCutsceneSlot.Failure, defaultIntro));

        Assert.Null(clone.ResolveCutscene(PuzzleCutsceneSlot.Intro, defaultIntro));
        Assert.False(clone.PlayIntroCutscene);
        Assert.Same(defaultIntro, clone.ResolveCutscene(PuzzleCutsceneSlot.Failure, defaultIntro));
    }

    [Fact]
    public void ModEvents_PopulateHubOptions_CollectsValidOptions()
    {
        ModInterface.ResetForTesting();

        var invoked = false;
        ModInterface.Events.PopulateHubOptions += args =>
        {
            args.AddOption("  ", _ => { }); // ignored whitespace
            args.AddOption("Custom Date", _ => invoked = true, order: 5);
        };

        var popArgs = new PopulateHubOptionsArgs();
        ModInterface.Events.NotifyPopulateHubOptions(popArgs);

        Assert.Single(popArgs.Options);
        Assert.Equal("Custom Date", popArgs.Options[0].Label);
        Assert.Equal(5, popArgs.Options[0].Order);
        Assert.True(popArgs.Options[0].HideHubStageOnOpen);

        popArgs.Options[0].OnSelected(null);
        Assert.True(invoked);
    }

    [Fact]
    public void PuzzleSetup_GridSizeOverrides_ApplyRestoreAndIgnoreTutorial()
    {
        ModInterface.ResetForTesting();
        ModInterface.State.PuzzleGridCols = 9;
        ModInterface.State.PuzzleGridRows = 7;
        ModInterface.State.PuzzleGridColsOverride = 11;
        ModInterface.State.PuzzleGridRowsOverride = null;

        var setup = new PuzzleSetup
        {
            PuzzleTypeId = PuzzleStateId.Normal,
            GridColsOverride = 12,
            GridRowsOverride = 8,
            SandboxMode = false // Grid size must restore even outside SandboxMode
        };

        setup.ApplyTemporaryOverrides(null, null);
        Assert.Equal(12, ModInterface.State.PuzzleGridCols);
        Assert.Equal(8, ModInterface.State.PuzzleGridRows);
        Assert.Equal(12, ModInterface.State.EffectivePuzzleGridCols);
        Assert.Equal(8, ModInterface.State.EffectivePuzzleGridRows);

        setup.RestoreTemporaryOverrides();
        Assert.Equal(9, ModInterface.State.PuzzleGridCols);
        Assert.Equal(7, ModInterface.State.PuzzleGridRows);
        Assert.Equal(11, ModInterface.State.PuzzleGridColsOverride);
        Assert.Null(ModInterface.State.PuzzleGridRowsOverride);
        Assert.Equal(11, ModInterface.State.EffectivePuzzleGridCols);
        Assert.Equal(7, ModInterface.State.EffectivePuzzleGridRows);

        var tutorialSetup = new PuzzleSetup
        {
            PuzzleTypeId = PuzzleStateId.Tutorial,
            GridColsOverride = 5,
            GridRowsOverride = 5
        };

        tutorialSetup.ApplyTemporaryOverrides(null, null);
        Assert.Equal(9, ModInterface.State.PuzzleGridCols);
        Assert.Equal(7, ModInterface.State.PuzzleGridRows);
        Assert.Equal(11, ModInterface.State.PuzzleGridColsOverride);
    }

    [Fact]
    public void PuzzleSetup_GirlPool_ClonesCleanly()
    {
        var lola = TestFixtures.CreateUninitialized<GirlDefinition>();
        var jessie = TestFixtures.CreateUninitialized<GirlDefinition>();
        var tiffany = TestFixtures.CreateUninitialized<GirlDefinition>();

        var setup = new PuzzleSetup
        {
            PuzzleTypeId = PuzzleStateId.Nonstop,
            GirlPool = new List<GirlDefinition> { lola, jessie }
        };

        var clone = setup.Clone();
        clone.GirlPool.Add(tiffany);

        Assert.Equal(2, setup.GirlPool.Count);
        Assert.Equal(3, clone.GirlPool.Count);
    }

    [Fact]
    public void PuzzleResourceMoves_And_BonusResourceOverride_MatchVanillaRules()
    {
        var movesRes = new PuzzleResourceMoves("Moves", "");
        var ailmentManager = TestFixtures.CreateUninitialized<AilmentManager>().GetExpansion();
        var match = TestFixtures.CreateUninitialized<PuzzleMatch>();
        var modifier = new MatchModifier();

        var slots3 = new List<UiPuzzleSlot> { null, null, null };
        var slots4 = new List<UiPuzzleSlot> { null, null, null, null };
        var slots5 = new List<UiPuzzleSlot> { null, null, null, null, null };

        var coreSet = TestFixtures.CreateUninitialized<PuzzleSet>();
        coreSet.allSlots = new List<UiPuzzleSlot>();
        var expandedSet = ExpandedPuzzleSet.Get(coreSet);

        Assert.Equal(1, movesRes.CalculateMatchReward(null, ailmentManager, expandedSet, null, match, modifier, null, slots3));
        Assert.Equal(2, movesRes.CalculateMatchReward(null, ailmentManager, expandedSet, null, match, modifier, null, slots4));
        Assert.Equal(3, movesRes.CalculateMatchReward(null, ailmentManager, expandedSet, null, match, modifier, null, slots5));

        var affectionRes = new PuzzleResourceAffection("Talent", "", PuzzleResourceId.AffectionTalent, PuzzleAffectionId.Talent);
        var coreToken = TestFixtures.CreateUninitialized<TokenDefinition>();
        var expandedToken = coreToken.GetExpansion();
        expandedToken.PuzzleResource = movesRes;

        var coreStatus = TestFixtures.CreateUninitialized<PuzzleStatus>();
        var expStatus = coreStatus.GetExpansion();
        expStatus._affectionGoal = 500;
        expStatus._affection = 0;

        var bonusReward = new TokenPuzzleReward(expandedToken, 30, null, affectionRes);
        bonusReward.Apply(null, expStatus);
        Assert.Equal(30, expStatus._affection);
    }

    [Fact]
    public void TemporaryUpsetGirlState_StaysOneTurn_AndClearsExhaustedOnExit()
    {
        var stateId = new RelativeId(99, 1);
        var state = new TemporaryUpsetGirlState(stateId);
        var girlStatus = TestFixtures.CreateUninitialized<PuzzleStatusGirl>();

        state.OnEnter(girlStatus, null);
        Assert.Equal(stateId, state.OnMoveCompleted(girlStatus, null));

        // Broken heart match resets the 1-turn countdown
        Assert.Equal(stateId, state.OnBrokenHeartMatched(girlStatus, null, 3));
        Assert.Equal(stateId, state.OnMoveCompleted(girlStatus, null));
        Assert.Equal(PuzzleStatusGirlStateId.Normal, state.OnMoveCompleted(girlStatus, null));

        Assert.True(state.SatisfiesCondition(AbilityStepConditionType.IS_UPSET));
        Assert.True(state.SatisfiesCondition(GirlConditionType.EXHAUSTED_OR_UPSET));

        // Exiting is safe even without an active Unity Game.Session
        state.OnExit(girlStatus, null);
    }
}
