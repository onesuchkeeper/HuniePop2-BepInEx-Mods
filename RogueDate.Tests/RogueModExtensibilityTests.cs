using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;
using Xunit;

namespace RogueDate.Tests;

public class RogueModExtensibilityTests : IDisposable
{
    private const int ADDON_SOURCE_ID = 77;

    public RogueModExtensibilityTests()
    {
        RogueModInterface.ResetForTesting();
    }

    public void Dispose()
    {
        RogueModInterface.ResetForTesting();
    }

    private sealed class CustomAddonRelic : RogueRelicBase
    {
        public static readonly RelativeId RelicId = new(ADDON_SOURCE_ID, 1);
        public int DateCompletedNotifications { get; private set; }

        public override RelativeId Id => RelicId;
        public override string Name => "Quantum Rose";
        public override string Category => "Addon";
        public override string ShortBadge => "QR";
        public override string Description => "+2 grid rows, -25% goal, +3 Talk XP, and +10% shop discount.";
        public override uint BadgeColorRgba => 0xFF44AAFF;

        public override void OnAcquired(RogueRunState run)
        {
            run.AddCurrency(PuzzleAffectionId.Romance, 7);
        }

        public override void Subscribe(RogueEventSubscription events)
        {
            events.CalculateGridDimensions += args => args.RowDelta += 2;
            events.CalculateDateGoal += args =>
            {
                args.Multiplier *= 0.75f;
                args.ModifierLabels.Add("-25% Quantum Rose");
            };
            events.ModifyTokenStatGain += args =>
            {
                if (args.SourceId == StatGainSources.Talk)
                {
                    args.Gain += 3;
                }
            };
            events.CalculateShopDiscount += args => args.DiscountPercent += 10;
            events.DateCompleted += _ => DateCompletedNotifications++;
        }
    }

    private sealed class CustomBlitzDateType : IRogueDateType
    {
        public static readonly RelativeId TypeId = new(ADDON_SOURCE_ID, 2);
        public static readonly RelativeId CustomPhaseId = new(ADDON_SOURCE_ID, 99);

        public RelativeId Id => TypeId;
        public string Name => "Blitz Date";
        public RelativeId PuzzleTypeId => PuzzleStateIds.RogueDouble;
        public bool ShowInDateChoice => true;
        public int Order => 50;
        public bool IsBossEncounter => false;
        public int MinimumGoal => 40;

        public int GetBaseAffectionGoal(RogueDateGoalContext context) => 120;

        public int GetBasePostDateFruitsPerGirl(RogueGirlState girlState) => 4;

        public IReadOnlyList<RogueDateChoiceOption> GetChoiceOptions(RogueDateChoiceContext context)
        {
            return new[]
            {
                new RogueDateChoiceOption
                {
                    Key = "BubbleBlitz",
                    Label = "Blitz Date",
                    Visual = RogueBubbleVisual.Date,
                    IsAvailable = true
                }
            };
        }

        public PuzzleSetup BuildPuzzleSetup(RogueDateLaunchContext context) => new();

        public void LaunchInPlace(RogueDateLaunchContext context)
        {
        }

        public RogueDateOutcome CompleteDate(RogueDateCompleteContext context)
        {
            var left = context.Run.GetGirl(context.LeftGirlId);
            if (left != null) left.RelationshipLevel += 2;
            return new RogueDateOutcome
            {
                NextPhaseId = CustomPhaseId
            };
        }
    }

    private sealed class CustomMeditationAction : IRogueAction
    {
        public static readonly RelativeId ActionId = new(ADDON_SOURCE_ID, 3);
        public int Order => 5;
        public RelativeId Id => ActionId;

        public IEnumerable<RogueActionChoice> GetChoices(RogueActionContext context)
        {
            yield return new RogueActionChoice
            {
                Key = "ActMeditate",
                Label = "Meditate",
                Tooltip = "Gain +5 Reserve Moves",
                Visual = RogueBubbleVisual.Continue,
                IsAvailable = true,
                Execute = exec =>
                {
                    exec.Run.ReserveMoves += 5;
                    exec.ProceedToShop();
                }
            };
        }
    }

    private sealed class CustomChallenge : IRogueChallenge
    {
        public static readonly RelativeId ChallengeId = new(ADDON_SOURCE_ID, 4);

        public RelativeId Id => ChallengeId;
        public int Order => 5;
        public string Name => "Challenge 5";
        public string ShortBadge => "C5";
        public string Description => "Challenge 5: Requires 5 wings.";

        public bool IsUnlocked(RogueProfileData profile) => true;

        public void Subscribe(RogueEventSubscription events)
        {
            events.CalculateRequiredWings += args => args.Value = Math.Max(args.Value, 5);
        }
    }

    [Fact]
    public void DependentModRelic_RegistersEncapsulatedLogicAndOnlyAppliesWhenOwned()
    {
        var relic = new CustomAddonRelic();
        RogueModInterface.Relics.Register(relic);

        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var unownedRun = RogueRunManager.StartNewRun(profile, catalog, seed: 1);
        var ownedRun = RogueRunManager.StartNewRun(profile, catalog, seed: 2);

        // Before owning the relic, its scoped handlers do not affect either run
        Assert.Equal(0, RogueModInterface.Relics.GetGridRowDelta(unownedRun));
        Assert.Equal(0, unownedRun.GetShopDiscountPercent());
        Assert.Equal(1, RogueRunManager.GetTokenStatGain(unownedRun, StatGainSources.Talk, PuzzleAffectionId.Talent, RelativeId.Default, 1));

        // Grant relic to ownedRun via RelicChoice
        ownedRun.PhaseId = Phases.RelicChoice;
        ownedRun.PendingRelicChoices.Add(CustomAddonRelic.RelicId);
        var romanceBefore = ownedRun.GetCurrency(PuzzleAffectionId.Romance);
        Assert.True(RogueRunManager.SelectRelic(ownedRun, CustomAddonRelic.RelicId));
        Assert.Equal(romanceBefore + 7, ownedRun.GetCurrency(PuzzleAffectionId.Romance));

        // Owned run gets all relic modifiers; unowned run remains untouched
        Assert.Equal(2, RogueModInterface.Relics.GetGridRowDelta(ownedRun));
        Assert.Equal(0, RogueModInterface.Relics.GetGridRowDelta(unownedRun));
        Assert.Equal(10, ownedRun.GetShopDiscountPercent());
        Assert.Equal(0, unownedRun.GetShopDiscountPercent());
        Assert.Equal(4, RogueRunManager.GetTokenStatGain(ownedRun, StatGainSources.Talk, PuzzleAffectionId.Talent, RelativeId.Default, 1));
        Assert.Equal(1, RogueRunManager.GetTokenStatGain(unownedRun, StatGainSources.Talk, PuzzleAffectionId.Talent, RelativeId.Default, 1));

        var goalArgs = RogueBalanceConfig.CalculateDateGoal(ownedRun, RogueModInterface.DateTypes.Get(DateTypes.Double));
        Assert.Contains("-25% Quantum Rose", goalArgs.ModifierLabels);
        Assert.True(goalArgs.ComputeFinalGoal() < RogueBalanceConfig.GetDateAffectionGoal(unownedRun, DateTypes.Double));

        // DateCompleted only triggers for the run that owns the relic
        var offerUnowned = unownedRun.CurrentOffers[0];
        RogueRunManager.CompleteDate(unownedRun, profile, catalog, DateTypes.Double, offerUnowned.LeftGirlId, offerUnowned.RightGirlId, true, unownedRun.ReserveMoves);
        Assert.Equal(0, relic.DateCompletedNotifications);

        var offerOwned = ownedRun.CurrentOffers[0];
        RogueRunManager.CompleteDate(ownedRun, profile, catalog, DateTypes.Double, offerOwned.LeftGirlId, offerOwned.RightGirlId, true, ownedRun.ReserveMoves);
        Assert.Equal(1, relic.DateCompletedNotifications);
    }

    [Fact]
    public void DependentModDateTypeActionAndChallenge_IntegrateSeamlessly()
    {
        RogueModInterface.DateTypes.Register(new CustomBlitzDateType());
        RogueModInterface.Actions.Register(new CustomMeditationAction());
        RogueModInterface.Challenges.Register(new CustomChallenge());

        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, new[] { CustomChallenge.ChallengeId }, seed: 9);

        Assert.Equal(5, run.RequiredWings);
        Assert.Equal(120, RogueBalanceConfig.GetDateAffectionGoal(run, CustomBlitzDateType.TypeId));
        Assert.Equal(4, RogueBalanceConfig.GetPostDateFruitCountForGirl(run, RogueModInterface.DateTypes.Get(CustomBlitzDateType.TypeId), new RogueGirlState()));

        // Actions registry surfaces custom action alongside built-in Rest & Talk
        var offer = run.CurrentOffers[0];
        var actionCtx = new RogueActionContext(run, catalog, offer, null, null, catalog.GetGirl(offer.LeftGirlId), catalog.GetGirl(offer.RightGirlId));
        var actionChoices = RogueModInterface.Actions.All.OrderBy(a => a.Order).SelectMany(a => a.GetChoices(actionCtx)).ToList();
        Assert.Contains(actionChoices, c => c.Label == "Meditate");
        Assert.Contains(actionChoices, c => c.Label == "Rest");

        // Selecting and completing the custom date type delegates to its implementation
        Assert.True(RogueRunManager.SelectLocationOffer(run, 0));
        Assert.True(RogueRunManager.SelectDateMode(run, CustomBlitzDateType.TypeId));
        Assert.Equal(CustomBlitzDateType.TypeId, run.SelectedOffer.SelectedDateTypeId);

        RogueRunManager.CompleteDate(run, profile, catalog, CustomBlitzDateType.TypeId, offer.LeftGirlId, offer.RightGirlId, true, run.ReserveMoves);
        Assert.Equal(2, run.GetGirl(offer.LeftGirlId).RelationshipLevel);
        Assert.Equal(CustomBlitzDateType.CustomPhaseId, run.PhaseId);
    }

    [Fact]
    public void GlobalRogueEvents_FireAcrossRunLifecycle()
    {
        var runStartedCount = 0;
        var runCompletedCount = 0;
        RogueModInterface.Events.RunStarted += _ => runStartedCount++;
        RogueModInterface.Events.RunCompleted += _ => runCompletedCount++;

        var catalog = TestCatalogFactory.CreateStandard(6);
        var profile = new RogueProfileData();
        RogueRunManager.StartNewRun(profile, catalog, seed: 3);
        RogueRunManager.CompleteRun(profile, victory: true);

        Assert.Equal(1, runStartedCount);
        Assert.Equal(1, runCompletedCount);
    }

    [Fact]
    public void PrismHeartRelic_AllowsNeutralPrismTokenOnlyWhenOwned()
    {
        RogueModInterface.EnsureBuiltInRegistered();
        var catalog = TestCatalogFactory.CreateStandard(6);
        var profile = new RogueProfileData();
        var runWithoutRelic = RogueRunManager.StartNewRun(profile, catalog, seed: 11);

        var argsWithout = new RogueTokenSpawnArgs(runWithoutRelic, Tokens.NeutralPrism, null, allowed: false);
        RogueModInterface.Events.NotifyQueryTokenCanSpawn(argsWithout);
        Assert.False(argsWithout.Allowed);

        RogueRunManager.GrantRelic(runWithoutRelic, Relics.PrismHeart);
        var argsWith = new RogueTokenSpawnArgs(runWithoutRelic, Tokens.NeutralPrism, null, allowed: false);
        RogueModInterface.Events.NotifyQueryTokenCanSpawn(argsWith);
        Assert.True(argsWith.Allowed);

        var otherTokenArgs = new RogueTokenSpawnArgs(runWithoutRelic, new RelativeId(-1, 1), null, allowed: false);
        RogueModInterface.Events.NotifyQueryTokenCanSpawn(otherTokenArgs);
        Assert.False(otherTokenArgs.Allowed);
    }
}
