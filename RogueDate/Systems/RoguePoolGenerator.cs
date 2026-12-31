using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;

namespace RogueDate.Systems;

/// <summary>
/// Generates the 3 location x 2 girl offers each round while respecting Glue, Locket, and compatible-pair guarantees.
/// </summary>
public static class RoguePoolGenerator
{
    public static List<RogueLocationOffer> GenerateRoundOffers(
        RogueRunState run,
        RogueGirlCatalog catalog,
        Random rng)
    {
        var activeGirls = run.GetActiveGirls().ToList();
        var allValidPairs = new List<(RogueGirlState A, RogueGirlState B, bool IsCompatible, bool IsUnwingedCompat)>();

        for (var i = 0; i < activeGirls.Count; i++)
        {
            for (var j = i + 1; j < activeGirls.Count; j++)
            {
                var a = activeGirls[i];
                var b = activeGirls[j];
                if (!RogueWinnabilityGuard.CanPair(a, b, catalog)) continue;

                var compat = catalog.AreCompatible(a.GirlId, b.GirlId);
                var unwingedCompat = compat && !run.HasWingsForPair(a.GirlId, b.GirlId);
                allValidPairs.Add((a, b, compat, unwingedCompat));
            }
        }

        // Shuffle candidates deterministically using step RNG
        Shuffle(allValidPairs, rng);

        var chosen = new List<(RogueGirlState A, RogueGirlState B)>();
        var usedGirls = new HashSet<RelativeId>();

        // Guarantee 1 compatible pair (prefer un-winged compatible pair) when one exists
        var compatPool = allValidPairs.Where(p => p.IsUnwingedCompat).ToList();
        if (compatPool.Count == 0)
        {
            compatPool = allValidPairs.Where(p => p.IsCompatible).ToList();
        }

        if (compatPool.Count > 0)
        {
            var guaranteed = compatPool[0];
            chosen.Add((guaranteed.A, guaranteed.B));
            usedGirls.Add(guaranteed.A.GirlId);
            usedGirls.Add(guaranteed.B.GirlId);
        }

        // Fill remaining slots up to 3 distinct pairs with disjoint girls
        for (var i = 0; i < allValidPairs.Count && chosen.Count < RogueBalanceConfig.LOCATIONS_PER_ROUND; i++)
        {
            var candidate = allValidPairs[i];
            if (usedGirls.Contains(candidate.A.GirlId) || usedGirls.Contains(candidate.B.GirlId))
            {
                continue;
            }

            chosen.Add((candidate.A, candidate.B));
            usedGirls.Add(candidate.A.GirlId);
            usedGirls.Add(candidate.B.GirlId);
        }

        // Fallback if Locket/Glue constraints prevented 3 fully disjoint pairs: allow girl reuse across locations
        // as long as pairs themselves are distinct.
        if (chosen.Count < RogueBalanceConfig.LOCATIONS_PER_ROUND)
        {
            for (var i = 0; i < allValidPairs.Count && chosen.Count < RogueBalanceConfig.LOCATIONS_PER_ROUND; i++)
            {
                var candidate = allValidPairs[i];
                var alreadyPicked = chosen.Any(c =>
                    (c.A.GirlId == candidate.A.GirlId && c.B.GirlId == candidate.B.GirlId)
                    || (c.A.GirlId == candidate.B.GirlId && c.B.GirlId == candidate.A.GirlId));
                if (alreadyPicked) continue;

                chosen.Add((candidate.A, candidate.B));
            }
        }

        // Pick the pairs first, then assign locations:
        // If a pair is compatible and both girls are at least level 1, try their HP2 sex location first
        // (no duplicate locations across slots; a second pair sharing the same sex location gets a different location).
        var locPool = new List<RelativeId>(catalog.LocationIds);
        if (locPool.Count == 0)
        {
            locPool.AddRange(LocationId.NormalDateLocIds);
        }
        Shuffle(locPool, rng);

        var assignedLocations = new RelativeId?[chosen.Count];
        var usedLocations = new HashSet<RelativeId>();

        for (var i = 0; i < chosen.Count; i++)
        {
            var pair = chosen[i];
            if (pair.A.RelationshipLevel < 1 || pair.B.RelationshipLevel < 1) continue;
            if (!catalog.AreCompatible(pair.A.GirlId, pair.B.GirlId)) continue;

            var sexLoc = catalog.GetPairSexLocation(pair.A.GirlId, pair.B.GirlId);
            if (!sexLoc.HasValue || usedLocations.Contains(sexLoc.Value)) continue;

            assignedLocations[i] = sexLoc.Value;
            usedLocations.Add(sexLoc.Value);
        }

        var availableFallback = new List<RelativeId>();
        for (var i = 0; i < locPool.Count; i++)
        {
            if (!usedLocations.Contains(locPool[i]))
            {
                availableFallback.Add(locPool[i]);
            }
        }
        if (availableFallback.Count == 0)
        {
            availableFallback.AddRange(locPool);
        }

        var fallbackIdx = 0;
        var offers = new List<RogueLocationOffer>(chosen.Count);
        for (var i = 0; i < chosen.Count; i++)
        {
            var locId = assignedLocations[i] ?? availableFallback[fallbackIdx++ % availableFallback.Count];
            var flip = rng.Next(2) == 1;
            offers.Add(new RogueLocationOffer
            {
                LocationId = locId,
                LeftGirlId = flip ? chosen[i].B.GirlId : chosen[i].A.GirlId,
                RightGirlId = flip ? chosen[i].A.GirlId : chosen[i].B.GirlId,
                SelectedDateTypeId = RelativeId.Default,
                SelectedTargetGirlId = RelativeId.Default,
                SingleTargetIsRight = true
            });
        }

        return offers;
    }

    private static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
