using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;

namespace RogueDate.Systems;

/// <summary>
/// Matchups planned for the Nymphojinn Boss Gauntlet covering all active girls in the pool.
/// When the active pool has an odd count, <see cref="SoloOpeningGirl"/> opens Round 1 as a single date
/// before moving into double dates for <see cref="Pairs"/>.
/// </summary>
public sealed class RogueGauntletMatchups
{
    public RogueGauntletMatchups(RelativeId? soloOpeningGirl, List<(RelativeId Left, RelativeId Right)> pairs)
    {
        SoloOpeningGirl = soloOpeningGirl;
        Pairs = pairs ?? new List<(RelativeId Left, RelativeId Right)>();
    }

    public RelativeId? SoloOpeningGirl { get; }
    public List<(RelativeId Left, RelativeId Right)> Pairs { get; }
    public int TotalGirlRounds => (SoloOpeningGirl.HasValue ? 1 : 0) + Pairs.Count;
}

/// <summary>
/// Selects matchups covering ALL active girls in the pool for the Nymphojinn Gauntlet
/// (minimum 6 active girls): when odd, one unglued girl opens with a single date and the remaining
/// girls pair up into double dates, respecting Glue (pair lock) and Locket (compatible only).
/// </summary>
public static class RogueBossPairSelector
{
    public static bool TrySelectGauntletMatchups(
        RogueRunState run,
        RogueGirlCatalog catalog,
        Random rng,
        out RogueGauntletMatchups matchups,
        out string error)
    {
        matchups = null;
        if (run == null || catalog == null)
        {
            error = "Run state or girl catalog is unavailable.";
            return false;
        }

        if (run.ActiveGirlCount < RogueBalanceConfig.MIN_GIRL_POOL_SIZE)
        {
            error = $"At least {RogueBalanceConfig.MIN_GIRL_POOL_SIZE} active girls are required for the Gauntlet.";
            return false;
        }

        rng ??= new Random();
        var active = run.GetActiveGirls().ToList();

        if (active.Count % 2 == 0)
        {
            if (TryPairSubset(active, catalog, rng, out var pairs))
            {
                matchups = new RogueGauntletMatchups(null, pairs);
                error = string.Empty;
                return true;
            }

            error = "Could not pair all girls under current Glue and Locket restrictions.";
            return false;
        }

        var soloCandidates = active.Where(g => !g.GluedPartnerId.HasValue).ToList();
        ShuffleList(soloCandidates, rng);

        for (var i = 0; i < soloCandidates.Count; i++)
        {
            var solo = soloCandidates[i];
            var remaining = active.Where(g => g.GirlId != solo.GirlId).ToList();
            if (TryPairSubset(remaining, catalog, rng, out var pairs))
            {
                matchups = new RogueGauntletMatchups(solo.GirlId, pairs);
                error = string.Empty;
                return true;
            }
        }

        error = "Could not form a solo opening + valid pairs under current Glue and Locket restrictions.";
        return false;
    }

    private static bool TryPairSubset(
        List<RogueGirlState> girls,
        RogueGirlCatalog catalog,
        Random rng,
        out List<(RelativeId Left, RelativeId Right)> resultPairs)
    {
        resultPairs = new List<(RelativeId Left, RelativeId Right)>();
        var n = girls.Count;
        if (n % 2 != 0) return false;
        if (n == 0) return true;

        var adj = new List<int>[n];
        for (var i = 0; i < n; i++) adj[i] = new List<int>();

        for (var i = 0; i < n; i++)
        {
            for (var j = i + 1; j < n; j++)
            {
                if (RogueWinnabilityGuard.CanPair(girls[i], girls[j], catalog))
                {
                    adj[i].Add(j);
                    adj[j].Add(i);
                }
            }

            if (adj[i].Count == 0)
            {
                return false;
            }
        }

        for (var i = 0; i < n; i++)
        {
            ShuffleList(adj[i], rng);
        }

        var used = new bool[n];
        var chosen = new List<(int A, int B)>(n / 2);
        if (!SolveAllPairs(n, adj, used, chosen))
        {
            return false;
        }

        ShuffleList(chosen, rng);
        for (var i = 0; i < chosen.Count; i++)
        {
            resultPairs.Add((girls[chosen[i].A].GirlId, girls[chosen[i].B].GirlId));
        }

        return true;
    }

    private static void ShuffleList<T>(IList<T> list, Random rng)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var swap = rng.Next(i + 1);
            (list[i], list[swap]) = (list[swap], list[i]);
        }
    }

    private static bool SolveAllPairs(int n, List<int>[] adj, bool[] used, List<(int A, int B)> chosen)
    {
        if (chosen.Count * 2 == n) return true;

        var bestIdx = -1;
        var bestCount = int.MaxValue;
        for (var i = 0; i < n; i++)
        {
            if (used[i]) continue;
            var count = 0;
            var list = adj[i];
            for (var k = 0; k < list.Count; k++)
            {
                if (!used[list[k]]) count++;
            }

            if (count == 0) return false;
            if (count < bestCount)
            {
                bestCount = count;
                bestIdx = i;
                if (bestCount == 1) break;
            }
        }

        used[bestIdx] = true;
        var candidates = adj[bestIdx];
        for (var k = 0; k < candidates.Count; k++)
        {
            var partner = candidates[k];
            if (used[partner]) continue;

            used[partner] = true;
            chosen.Add((bestIdx, partner));
            if (SolveAllPairs(n, adj, used, chosen))
            {
                return true;
            }
            chosen.RemoveAt(chosen.Count - 1);
            used[partner] = false;
        }

        used[bestIdx] = false;
        return false;
    }
}
