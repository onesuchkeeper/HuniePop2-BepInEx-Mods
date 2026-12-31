using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Systems;
using Xunit;

namespace RogueDate.Tests;

public class RogueWinnabilityAndPoolTests
{
    [Fact]
    public void WinnabilityGuard_BlocksRemovalBelowSixGirls()
    {
        var catalog = TestCatalogFactory.CreateStandard(6);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 123);

        var allowed = RogueWinnabilityGuard.CanRemoveGirl(run, catalog, new RelativeId(-1, 1), out var reason);

        Assert.False(allowed);
        Assert.Contains("6", reason);
    }

    [Fact]
    public void WinnabilityGuard_BlocksGlueRemovalWhenItDropsPoolBelowSix()
    {
        var catalog = TestCatalogFactory.CreateStandard(7);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 123);

        var g1 = run.GetGirl(new RelativeId(-1, 1));
        var g2 = run.GetGirl(new RelativeId(-1, 2));
        g1.HeldItems.Add(Items.Glue);
        g1.GluedPartnerId = g2.GirlId;
        g2.GluedPartnerId = g1.GirlId;

        // Removing g1 also removes g2, leaving 5 girls (< 6).
        var allowed = RogueWinnabilityGuard.CanRemoveGirl(run, catalog, g1.GirlId, out _);
        Assert.False(allowed);
    }

    [Fact]
    public void WinnabilityGuard_BlocksLocketWithoutCompatiblePartner()
    {
        var catalog = TestCatalogFactory.CreateStandard(6);
        // Remove all compatible partners for Girl 6 except Girl 5, then remove Girl 5 after adding Girl 7 & 8
        catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 123);

        // Girl 5 & Girl 6 are only compatible with each other; mark Girl 5 removed.
        run.GetGirl(new RelativeId(-1, 5)).Removed = true;

        var allowed = RogueWinnabilityGuard.CanEquipPassive(
            run,
            catalog,
            new RelativeId(-1, 6),
            Items.Locket,
            null,
            out _);

        Assert.False(allowed);
    }

    [Fact]
    public void WinnabilityGuard_BlocksGlueBetweenIncompatibleGirlsIfOneHoldsLocket()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 123);

        var g1 = run.GetGirl(new RelativeId(-1, 1));
        g1.HeldItems.Add(Items.Locket);

        // Girl 1 and Girl 8 are not compatible
        var allowed = RogueWinnabilityGuard.CanEquipPassive(
            run,
            catalog,
            g1.GirlId,
            Items.Glue,
            new RelativeId(-1, 8),
            out _);

        Assert.False(allowed);
    }

    [Fact]
    public void PoolGenerator_AlwaysIncludesCompatiblePairAndRespectsGlueAndLocket()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 77);

        var g1 = run.GetGirl(new RelativeId(-1, 1));
        var g2 = run.GetGirl(new RelativeId(-1, 2));
        g1.HeldItems.Add(Items.Glue);
        g1.GluedPartnerId = g2.GirlId;
        g2.GluedPartnerId = g1.GirlId;

        var g5 = run.GetGirl(new RelativeId(-1, 5));
        g5.HeldItems.Add(Items.Locket);

        for (var trial = 0; trial < 20; trial++)
        {
            var offers = RoguePoolGenerator.GenerateRoundOffers(run, catalog, new Random(1000 + trial));

            Assert.Equal(3, offers.Count);
            Assert.Contains(offers, o => catalog.AreCompatible(o.LeftGirlId, o.RightGirlId));

            foreach (var offer in offers)
            {
                // If g1 or g2 appears, the other must be her partner
                if (offer.LeftGirlId == g1.GirlId || offer.RightGirlId == g1.GirlId)
                {
                    Assert.True(
                        (offer.LeftGirlId == g1.GirlId && offer.RightGirlId == g2.GirlId)
                        || (offer.LeftGirlId == g2.GirlId && offer.RightGirlId == g1.GirlId));
                }

                // If g5 appears, her partner must be compatible
                if (offer.LeftGirlId == g5.GirlId || offer.RightGirlId == g5.GirlId)
                {
                    Assert.True(catalog.AreCompatible(offer.LeftGirlId, offer.RightGirlId));
                }
            }
        }
    }

    [Fact]
    public void BossPairSelector_SupportsEvenAndOddPoolsAndRespectsConstraints()
    {
        var catalog = TestCatalogFactory.CreateStandard(8);
        var profile = new RogueProfileData();
        var run = RogueRunManager.StartNewRun(profile, catalog, seed: 99);

        var g1 = run.GetGirl(new RelativeId(-1, 1));
        var g2 = run.GetGirl(new RelativeId(-1, 2));
        g1.GluedPartnerId = g2.GirlId;
        g2.GluedPartnerId = g1.GirlId;

        var g7 = run.GetGirl(new RelativeId(-1, 7));
        var g8 = run.GetGirl(new RelativeId(-1, 8));
        g8.HeldItems.Add(Items.Locket); // g8 can only pair with g7

        var ok = RogueBossPairSelector.TrySelectGauntletMatchups(
            run,
            catalog,
            new Random(55),
            out var evenMatchups,
            out var error);

        Assert.True(ok, error);
        Assert.Null(evenMatchups.SoloOpeningGirl);
        Assert.Equal(4, evenMatchups.Pairs.Count);

        var allPicked = evenMatchups.Pairs.SelectMany(p => new[] { p.Left, p.Right }).ToList();
        Assert.Equal(8, allPicked.Distinct().Count());
        Assert.Contains(g7.GirlId, allPicked);
        Assert.Contains(g8.GirlId, allPicked);
        Assert.Contains(evenMatchups.Pairs, p =>
            (p.Left == g1.GirlId && p.Right == g2.GirlId) || (p.Left == g2.GirlId && p.Right == g1.GirlId));

        // Removing 1 girl leaves 7 (odd >= 6): Gauntlet opens with 1 solo unglued girl + 3 pairs
        g7.Removed = true;
        g8.HeldItems.Clear();
        for (var i = 1; i <= 6 && run.WingedPairs.Count < run.RequiredWings; i++)
        {
            for (var j = i + 1; j <= 6 && run.WingedPairs.Count < run.RequiredWings; j++)
            {
                run.TryAwardWings(new RelativeId(-1, i), new RelativeId(-1, j));
            }
        }

        Assert.True(run.HasOddBossOpening);
        Assert.True(run.CanChallengeBoss);

        var oddOk = RogueBossPairSelector.TrySelectGauntletMatchups(
            run,
            catalog,
            new Random(55),
            out var oddMatchups,
            out var oddError);

        Assert.True(oddOk, oddError);
        Assert.NotNull(oddMatchups.SoloOpeningGirl);
        Assert.NotEqual(g1.GirlId, oddMatchups.SoloOpeningGirl.Value);
        Assert.NotEqual(g2.GirlId, oddMatchups.SoloOpeningGirl.Value);
        Assert.Equal(3, oddMatchups.Pairs.Count);

        var oddCovered = oddMatchups.Pairs
            .SelectMany(p => new[] { p.Left, p.Right })
            .Append(oddMatchups.SoloOpeningGirl.Value)
            .ToList();
        Assert.Equal(7, oddCovered.Distinct().Count());
        Assert.DoesNotContain(g7.GirlId, oddCovered);
        Assert.Contains(oddMatchups.Pairs, p =>
            (p.Left == g1.GirlId && p.Right == g2.GirlId) || (p.Left == g2.GirlId && p.Right == g1.GirlId));
    }

    [Fact]
    public void Catalog_CreateFiltered_RespectsIncludedGirlsAndPreservesBaseGamePairs()
    {
        var catalog = TestCatalogFactory.CreateStandard(10);
        var selected = new List<RelativeId>();
        for (var i = 1; i <= 6; i++)
        {
            selected.Add(new RelativeId(-1, i));
        }
        catalog.GetGirl(selected[0]).HasBaseGamePair = true;
        catalog.GetGirl(selected[1]).HasBaseGamePair = true;
        catalog.GetGirl(selected[2]).HasBaseGamePair = false;

        var filtered = catalog.CreateFiltered(excludeUnpairedGirls: false, excludeWithoutBaseGamePairs: false, includedGirlIds: selected);

        Assert.Equal(6, filtered.Girls.Count);
        foreach (var id in selected)
        {
            Assert.NotNull(filtered.GetGirl(id));
        }
        Assert.Null(filtered.GetGirl(new RelativeId(-1, 7)));
        Assert.True(filtered.AreCompatible(selected[0], selected[1]));
        Assert.True(filtered.GetGirl(selected[0]).HasBaseGamePair);
        Assert.False(filtered.GetGirl(selected[2]).HasBaseGamePair);
    }

    [Fact]
    public void GenerateRoundOffers_Level1CompatiblePairsPreferSexLocationWithoutDuplicates()
    {
        var catalog = new RogueGirlCatalog();
        var tokens = RogueBalanceConfig.AllTokenAffectionIds;
        var sharedSexLoc = LocationId.Casino;
        var secondSexLoc = LocationId.RoyalSuite;

        for (var i = 1; i <= 6; i++)
        {
            catalog.AddGirl(new RogueGirlMetadata
            {
                GirlId = new RelativeId(-1, i),
                Name = $"Girl{i}",
                FavoriteTokenId = tokens[i % tokens.Count],
                LeastFavoriteTokenId = tokens[(i + 1) % tokens.Count]
            });
        }

        // Register every pair as compatible: pairs among {1..4} share Casino,
        // pairs involving 5 or 6 prefer RoyalSuite (forcing tie-breaks).
        for (var i = 1; i <= 6; i++)
        {
            for (var j = i + 1; j <= 6; j++)
            {
                var sexLoc = (i <= 4 && j <= 4) ? sharedSexLoc : secondSexLoc;
                catalog.AddCompatiblePair(new RelativeId(-1, i), new RelativeId(-1, j), sexLoc);
            }
        }

        catalog.LocationIds.Add(LocationId.MassageSpa);
        catalog.LocationIds.Add(LocationId.Aquarium);
        catalog.LocationIds.Add(LocationId.Casino);
        catalog.LocationIds.Add(LocationId.RoyalSuite);

        var run = RogueRunManager.StartNewRun(new RogueProfileData(), catalog, seed: 12);
        foreach (var g in run.Girls)
        {
            g.RelationshipLevel = 1;
        }

        var rng = new Random(123);
        var offers = RoguePoolGenerator.GenerateRoundOffers(run, catalog, rng);

        Assert.Equal(3, offers.Count);
        var distinctLocs = offers.Select(l => l.LocationId).Distinct().ToList();
        Assert.Equal(3, distinctLocs.Count);
        Assert.Contains(sharedSexLoc, distinctLocs);
        Assert.Contains(secondSexLoc, distinctLocs);

        foreach (var offer in offers)
        {
            var expectedSexLoc = catalog.GetPairSexLocation(offer.LeftGirlId, offer.RightGirlId);
            Assert.NotNull(expectedSexLoc);
            if (offer.LocationId != expectedSexLoc.Value)
            {
                // The only time a level 1+ compatible pair shouldn't get its sex location
                // is if another offer already claimed that same sex location.
                Assert.Contains(offers, other =>
                    other != offer && other.LocationId == expectedSexLoc.Value);
            }
        }
    }
}
