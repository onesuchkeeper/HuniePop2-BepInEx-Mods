using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using Xunit;

namespace RogueDate.Tests;

public class RogueRunManagerTests
{
    [Fact]
    public void ResolveSeedFromString_HashesArbitraryTextDeterministicallyIntoValidRange()
    {
        var seedA = RogueRunManager.ResolveSeedFromString("CelesteHoloRun!");
        var seedA2 = RogueRunManager.ResolveSeedFromString("CelesteHoloRun!");
        var seedB = RogueRunManager.ResolveSeedFromString("AnotherSeed123");

        Assert.Equal(seedA, seedA2);
        Assert.NotEqual(seedA, seedB);
        Assert.InRange(seedA, 0, int.MaxValue);
        Assert.InRange(seedB, 0, int.MaxValue);

        // Should never throw on System.Random construction
        var _ = new System.Random(seedA);

        // Numeric seed parses directly; Int32.MinValue is safely avoided
        Assert.Equal(424242, RogueRunManager.ResolveSeedFromString("424242"));
        Assert.NotEqual(int.MinValue, RogueRunManager.ResolveSeedFromString(int.MinValue.ToString()));
    }

    [Fact]
    public void Wings_RequireBothGirlsAlreadyAtLeastLevelOne()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 10);

        var a = new RelativeId(-1, 1);
        var b = new RelativeId(-1, 2);

        // First double date: both are Lv 0 -> no wings yet, both become Lv 1.
        var first = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, a, b, true, run.ReserveMoves);
        Assert.False(first.AwardedWings);
        Assert.Equal(1, run.GetGirl(a).RelationshipLevel);
        Assert.Equal(1, run.GetGirl(b).RelationshipLevel);

        // Second double date: both already Lv 1 -> earns wings!
        var second = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, a, b, true, run.ReserveMoves);
        Assert.True(second.AwardedWings);
        Assert.Single(run.WingedPairs);

        // Reusing Lv 2 girl A with Lv 0 girl C -> no wings yet (C was Lv 0).
        var c = new RelativeId(-1, 3);
        var third = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, a, c, true, run.ReserveMoves);
        Assert.False(third.AwardedWings);

        // Reusing Lv 3 girl A with now Lv 1 girl C -> earns wings immediately!
        var fourth = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, a, c, true, run.ReserveMoves);
        Assert.True(fourth.AwardedWings);
        Assert.Equal(2, run.WingedPairs.Count);
    }

    [Fact]
    public void Rap_PresentsOneBaggagePerGirlAndTransitionsToTalkOrRestActions()
    {
        var catalog = TestCatalogFactory.CreateStandard(6);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 10);

        Assert.True(RogueRunManager.SelectLocationOffer(run, 0));
        Assert.Equal(Phases.Rap, run.PhaseId);

        var offer = run.SelectedOffer;
        Assert.NotNull(offer.RapLeftBaggageId);
        Assert.NotNull(offer.RapRightBaggageId);

        var leftGirl = run.GetGirl(offer.LeftGirlId);
        Assert.Equal(1, leftGirl.UnlockedSlots);
        Assert.Equal(3, leftGirl.BaggagePool.Count);

        // Cannot take Talk or Rest before completing Rap
        Assert.False(RogueRunManager.ApplyRest(run));

        // Pick Left girl's offered baggage -> unlocks slot & transitions to ACTIONS
        Assert.True(RogueRunManager.ApplyRap(run, offer.LeftGirlId, offer.RapLeftBaggageId.Value));
        Assert.Equal(2, leftGirl.UnlockedSlots);
        Assert.Single(leftGirl.UnlockedBaggage);
        Assert.Equal(Phases.Actions, run.PhaseId);
        Assert.False(run.ActionTakenThisRound);

        // Player can now take Talk or Rest
        Assert.True(RogueRunManager.ApplyRest(run));
        Assert.True(run.ActionTakenThisRound);
        Assert.False(RogueRunManager.ApplyTalk(run, PuzzleAffectionId.Talent, true));
    }

    [Fact]
    public void ShoppingBag_RefreshesAndDiscountsWithoutResettingThreeDateTimer()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData { RunsCompleted = 2 };
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 15);

        var girlA = run.GetGirl(new RelativeId(-1, 1));
        girlA.HeldItems.Add(Items.ShoppingBag);
        var girlB = new RelativeId(-1, 2);

        // Mark an item sold before dating
        run.Shop.Stock[0].Sold = true;
        Assert.Equal(3, run.Shop.DatesUntilRestock);

        RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Single, girlA.GirlId, girlB, false, run.ReserveMoves);

        Assert.Equal(2, run.Shop.DatesUntilRestock);
        Assert.True(run.PendingShopBonusRefresh);

        RogueRunManager.ProceedToShop(run, profile, catalog);

        // Restocked & discounted, yet DatesUntilRestock remained 2 (not reset to 3)!
        Assert.Equal(2, run.Shop.DatesUntilRestock);
        Assert.Equal(RogueBalanceConfig.SHOPPING_BAG_DISCOUNT_PERCENT, run.Shop.DiscountPercent);
        Assert.All(run.Shop.Stock, offer => Assert.False(offer.Sold));
    }

    [Fact]
    public void BonkHammer_DefersRemovalUntilAfterRoundCompletes()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 22);

        RogueRunManager.SelectLocationOffer(run, 0);
        var offer = run.SelectedOffer;
        var targetId = offer.RightGirlId;
        var target = run.GetGirl(targetId);

        run.AddCurrency(PuzzleAffectionId.Talent, 20);
        run.Shop.Stock.Add(new RogueShopOffer
        {
            OfferId = "bonk_test",
            HandlerId = ShopOfferTypes.PassiveGift,
            ItemId = Items.BonkHammer,
            CurrencyId = PuzzleAffectionId.Talent,
            BasePrice = 5
        });

        var bought = RogueRunManager.PurchaseShopOffer(run, catalog, "bonk_test", targetId, null, out var err);
        Assert.True(bought, err);
        Assert.False(target.Removed);
        Assert.True(target.PendingBonkRemoval);

        var outcome = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, offer.LeftGirlId, offer.RightGirlId, true, run.ReserveMoves);
        Assert.True(target.Removed);
        Assert.Contains(targetId, outcome.BonkRemovedGirls);
    }

    [Fact]
    public void Challenges_ModifyWingsReserveEscalationAndRest()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(
            profile,
            catalog,
            new[]
            {
                Challenges.FourWings,
                Challenges.LeanReserves,
                Challenges.SteepEscalation,
                Challenges.ShortRest
            },
            seed: 5);

        Assert.Equal(RogueBalanceConfig.CHALLENGE_1_REQUIRED_WINGS, run.RequiredWings);
        Assert.Equal(RogueBalanceConfig.CHALLENGE_2_STARTING_RESERVE_MOVES, run.ReserveMoves);

        RogueRunManager.SelectLocationOffer(run, 0);
        var offer = run.SelectedOffer;
        Assert.True(RogueRunManager.ApplyRap(run, offer.LeftGirlId, offer.RapLeftBaggageId.Value));

        var beforeRest = run.ReserveMoves;
        Assert.True(RogueRunManager.ApplyRest(run));
        Assert.Equal(beforeRest + RogueBalanceConfig.CHALLENGE_4_REST_MOVES, run.ReserveMoves);

        var baseRun = new RogueRunState { CompletedDates = 3 };
        var challRun = new RogueRunState { CompletedDates = 3, ActiveChallenges = { Challenges.SteepEscalation } };
        var normalGoal = RogueBalanceConfig.GetDateAffectionGoal(baseRun, DateTypes.Double);
        var challenge3Goal = RogueBalanceConfig.GetDateAffectionGoal(challRun, DateTypes.Double);
        Assert.True(challenge3Goal > normalGoal);
    }

    [Fact]
    public void WingsAndFruits_DraftThreeRelicsOnWingsAndDeferAllPostDateCurrencyToFruits()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 10);

        var a = new RelativeId(-1, 1);
        var b = new RelativeId(-1, 2);
        var initialCurrencies = RogueBalanceConfig.AllTokenAffectionIds.ToDictionary(id => id, id => run.GetCurrency(id));

        // Lv 0 double date -> no wings, no silent currency added in CompleteDate
        var first = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, a, b, true, run.ReserveMoves);
        Assert.False(first.AwardedWings);
        Assert.Equal(Phases.LocationSelect, run.PhaseId);
        foreach (var id in RogueBalanceConfig.AllTokenAffectionIds)
        {
            Assert.Equal(initialCurrencies[id], run.GetCurrency(id));
        }

        // Lv 1+ compatible double date -> earns Wings & enters RelicChoice with 3 distinct relics
        var second = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Double, a, b, true, run.ReserveMoves);
        Assert.True(second.AwardedWings);
        Assert.Equal(Phases.RelicChoice, run.PhaseId);
        Assert.Equal(3, run.PendingRelicChoices.Count);
        Assert.Equal(3, run.PendingRelicChoices.Distinct().Count());

        var picked = run.PendingRelicChoices[0];
        Assert.True(RogueRunManager.SelectRelic(run, picked));
        Assert.True(run.HasRelic(picked));
        Assert.Empty(run.PendingRelicChoices);
        Assert.Equal(Phases.LocationSelect, run.PhaseId);
    }

    [Fact]
    public void Relics_TenDefined_CoverColumnsEconLevelingMovesRestAndGoals()
    {
        Assert.Equal(10, RogueModInterface.Relics.All.Count);
        Assert.Equal(10, RogueModInterface.Relics.All.Select(r => r.Id).Distinct().Count());

        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 11);

        // Grid columns: WideLens (+1) and TightFocus (-1)
        run.TryAddRelic(Relics.WideLens);
        Assert.Equal(1, RogueModInterface.Relics.GetGridColumnDelta(run));
        run.TryAddRelic(Relics.TightFocus);
        Assert.Equal(0, RogueModInterface.Relics.GetGridColumnDelta(run));

        // Econ: GoldenLedger (-15% shop discount, +2 fruits per girl)
        run.TryAddRelic(Relics.GoldenLedger);
        Assert.Equal(15, run.GetShopDiscountPercent());
        var doubleType = RogueModInterface.DateTypes.Get(DateTypes.Double);
        var girlLv1 = new RogueGirlState { RelationshipLevel = 1 };
        Assert.Equal(
            RogueBalanceConfig.BASE_DOUBLE_POST_DATE_FRUITS + 1 + RogueBalanceConfig.GOLDEN_LEDGER_BONUS_FRUITS,
            RogueBalanceConfig.GetPostDateFruitCountForGirl(run, doubleType, girlLv1));

        // Leveling: SmoothieBlender (+1 level on Smoothie & Talk)
        run.TryAddRelic(Relics.SmoothieBlender);
        RogueRunManager.SelectLocationOffer(run, 0);
        var offer = run.SelectedOffer;
        RogueRunManager.ApplyRap(run, offer.LeftGirlId, offer.RapLeftBaggageId.Value);
        Assert.True(RogueRunManager.ApplyTalk(run, PuzzleAffectionId.Talent, answeredCorrectly: true));
        Assert.Equal(2, run.GetTokenStatLevel(PuzzleAffectionId.Talent));

        // Moves & Rest: ChronoWatch (+3 in-date, +6 reserve on pickup) & EspressoShot (+4 rest)
        run.PhaseId = Phases.RelicChoice;
        run.PendingRelicChoices.Add(Relics.ChronoWatch);
        var reserveBefore = run.ReserveMoves;
        Assert.True(RogueRunManager.SelectRelic(run, Relics.ChronoWatch));
        Assert.Equal(reserveBefore + RogueBalanceConfig.CHRONO_WATCH_IMMEDIATE_RESERVE_MOVES, run.ReserveMoves);
        Assert.Equal(
            RogueBalanceConfig.STARTING_IN_DATE_MOVES + RogueBalanceConfig.CHRONO_WATCH_BONUS_IN_DATE_MOVES,
            RogueBalanceConfig.GetStartingInDateMoves(run));

        run.TryAddRelic(Relics.EspressoShot);
        Assert.Equal(
            RogueBalanceConfig.BASE_REST_MOVES + RogueBalanceConfig.ESPRESSO_REST_BONUS_MOVES,
            RogueBalanceConfig.GetRestMoves(run));

        // Goal reduction: VelvetRibbon
        var baseRun = new RogueRunState { CompletedDates = 2 };
        var velvetRun = new RogueRunState { CompletedDates = 2 };
        velvetRun.TryAddRelic(Relics.VelvetRibbon);
        var baseGoal = RogueBalanceConfig.GetDateAffectionGoal(baseRun, DateTypes.Double);
        var velvetGoal = RogueBalanceConfig.GetDateAffectionGoal(velvetRun, DateTypes.Double);
        Assert.True(velvetGoal < baseGoal);
    }

    [Fact]
    public void MovePoolTracker_SpendsInDateFirstAddsUncappedJoyAndResetsWithoutCarryOver()
    {
        var tracker = new RogueMovePoolTracker(startingInDateMoves: 5, startingReserveMoves: 10);

        // Spend 3 moves -> comes from In-Date only
        tracker.ApplyDelta(-3);
        Assert.Equal(2, tracker.InDateMoves);
        Assert.Equal(10, tracker.ReserveMoves);

        // Earn 18 Joy moves -> uncapped
        tracker.ApplyDelta(18);
        Assert.Equal(20, tracker.InDateMoves);

        // Spend 22 moves -> drains remaining 20 In-Date, then 2 from Reserve
        tracker.ApplyDelta(-22);
        Assert.Equal(0, tracker.InDateMoves);
        Assert.Equal(8, tracker.ReserveMoves);

        // Next round starts with fresh In-Date moves, Reserve preserved
        tracker.ResetForNextRound(5);
        Assert.Equal(5, tracker.InDateMoves);
        Assert.Equal(8, tracker.ReserveMoves);
    }

    [Fact]
    public void SoloRemoval_RemovesChosenGirlAndAdvancesRound()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 33);

        RogueRunManager.SelectLocationOffer(run, 0);
        var offer = run.SelectedOffer;

        var outcome = RogueRunManager.CompleteDate(run, profile, catalog, DateTypes.Single, offer.LeftGirlId, offer.RightGirlId, true, run.ReserveMoves);
        Assert.True(outcome.CanChooseSoloRemoval);
        Assert.Equal(Phases.PostSoloRemoval, run.PhaseId);

        var ok = RogueRunManager.ApplySoloRemovalAndAdvance(run, catalog, offer.LeftGirlId, out var err);
        Assert.True(ok, err);
        Assert.True(run.GetGirl(offer.LeftGirlId).Removed);
        Assert.Equal(Phases.LocationSelect, run.PhaseId);
        Assert.Equal(2, run.RoundNumber);
    }

    [Fact]
    public void StartNewRun_GivesFiveStartingCurrencyPerTypeAndTwentyFourShopSlots()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 42);

        foreach (var tokenId in RogueBalanceConfig.AllTokenAffectionIds)
        {
            Assert.Equal(5, run.GetCurrency(tokenId));
        }

        Assert.Equal(24, run.Shop.Stock.Count);
    }

    [Fact]
    public void Smoothie_GivesDoubleXpOnFavoriteAndRejectsLeastFavorite()
    {
        var catalog = new RogueGirlCatalog();
        catalog.AddGirl(new RogueGirlMetadata
        {
            GirlId = new RelativeId(-1, 1),
            Name = "TestGirl",
            FavoriteTokenId = PuzzleAffectionId.Talent,
            LeastFavoriteTokenId = PuzzleAffectionId.Romance
        });

        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 7);
        run.AddCurrency(PuzzleAffectionId.Talent, 20);
        run.AddCurrency(PuzzleAffectionId.Flirtation, 20);
        run.AddCurrency(PuzzleAffectionId.Romance, 20);

        run.Shop.Stock.Add(new RogueShopOffer
        {
            OfferId = "sm_fav",
            HandlerId = ShopOfferTypes.Smoothie,
            ItemId = Items.SmoothieTalent,
            CurrencyId = PuzzleAffectionId.Talent,
            BasePrice = 5
        });
        run.Shop.Stock.Add(new RogueShopOffer
        {
            OfferId = "sm_neutral",
            HandlerId = ShopOfferTypes.Smoothie,
            ItemId = Items.SmoothieFlirtation,
            CurrencyId = PuzzleAffectionId.Flirtation,
            BasePrice = 5
        });
        run.Shop.Stock.Add(new RogueShopOffer
        {
            OfferId = "sm_least",
            HandlerId = ShopOfferTypes.Smoothie,
            ItemId = Items.SmoothieRomance,
            CurrencyId = PuzzleAffectionId.Romance,
            BasePrice = 5
        });

        var girlId = new RelativeId(-1, 1);
        Assert.True(RogueRunManager.PurchaseShopOffer(run, catalog, "sm_fav", girlId, null, out _));
        Assert.Equal(2, run.GetTokenStatLevel(PuzzleAffectionId.Talent));

        Assert.True(RogueRunManager.PurchaseShopOffer(run, catalog, "sm_neutral", girlId, null, out _));
        Assert.Equal(1, run.GetTokenStatLevel(PuzzleAffectionId.Flirtation));

        Assert.False(RogueRunManager.PurchaseShopOffer(run, catalog, "sm_least", girlId, null, out _));
        Assert.Equal(0, run.GetTokenStatLevel(PuzzleAffectionId.Romance));
    }

    [Fact]
    public void CatalogFilter_ExcludesUnpairedOrNonBaseGamePairGirlsWhenRequested()
    {
        var catalog = new RogueGirlCatalog();
        var tokens = RogueBalanceConfig.AllTokenAffectionIds;
        var g1 = new RelativeId(-1, 1);
        var g2 = new RelativeId(-1, 2);
        var modWithPair = new RelativeId(10, 1);
        var modUnpaired = new RelativeId(10, 2);

        catalog.AddGirl(new RogueGirlMetadata { GirlId = g1, Name = "Base1", FavoriteTokenId = tokens[0], LeastFavoriteTokenId = tokens[1], HasBaseGamePair = true });
        catalog.AddGirl(new RogueGirlMetadata { GirlId = g2, Name = "Base2", FavoriteTokenId = tokens[1], LeastFavoriteTokenId = tokens[0], HasBaseGamePair = true });
        catalog.AddGirl(new RogueGirlMetadata { GirlId = modWithPair, Name = "ModPaired", FavoriteTokenId = tokens[2], LeastFavoriteTokenId = tokens[3], HasBaseGamePair = false });
        catalog.AddGirl(new RogueGirlMetadata { GirlId = modUnpaired, Name = "ModUnpaired", FavoriteTokenId = tokens[3], LeastFavoriteTokenId = tokens[2], HasBaseGamePair = false });

        catalog.AddCompatiblePair(g1, g2);
        catalog.AddCompatiblePair(g1, modWithPair);

        var keepAll = catalog.CreateFiltered(excludeUnpairedGirls: false, excludeWithoutBaseGamePairs: false);
        Assert.Equal(4, keepAll.Girls.Count);

        var noUnpaired = catalog.CreateFiltered(excludeUnpairedGirls: true, excludeWithoutBaseGamePairs: false);
        Assert.Equal(3, noUnpaired.Girls.Count);
        Assert.Null(noUnpaired.GetGirl(modUnpaired));
        Assert.NotNull(noUnpaired.GetGirl(modWithPair));

        var baseOnly = catalog.CreateFiltered(excludeUnpairedGirls: false, excludeWithoutBaseGamePairs: true);
        Assert.Equal(2, baseOnly.Girls.Count);
        Assert.Null(baseOnly.GetGirl(modWithPair));
        Assert.Null(baseOnly.GetGirl(modUnpaired));
        Assert.True(baseOnly.AreCompatible(g1, g2));
    }
}
