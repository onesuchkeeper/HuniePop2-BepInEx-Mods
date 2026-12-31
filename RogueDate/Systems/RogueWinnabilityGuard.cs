using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;

namespace RogueDate.Systems;

/// <summary>
/// Enforces safeguards so removals or passive items (Locket, Glue, etc.) never leave fewer than 6 girls,
/// make required wings unreachable, or block pairing every active girl in the Nymphojinn Gauntlet.
/// </summary>
public static class RogueWinnabilityGuard
{
    public static bool CanPair(
        RogueGirlState a,
        RogueGirlState b,
        RogueGirlCatalog catalog,
        bool treatALocket = false,
        bool treatBLocket = false,
        RelativeId? overrideGlueA = null,
        RelativeId? overrideGlueB = null)
    {
        if (a == null || b == null || a.Removed || b.Removed || a.GirlId == b.GirlId)
        {
            return false;
        }

        var glueA = overrideGlueA ?? a.GluedPartnerId;
        var glueB = overrideGlueB ?? b.GluedPartnerId;

        if (glueA.HasValue && glueA.Value != b.GirlId) return false;
        if (glueB.HasValue && glueB.Value != a.GirlId) return false;

        if (!CheckHeldPassivesPair(a, b, catalog)) return false;
        if (!CheckHeldPassivesPair(b, a, catalog)) return false;

        if (treatALocket)
        {
            var locket = RogueModInterface.PassiveGifts.Get(Items.Locket);
            if (locket != null && !locket.CanPair(a, b, catalog)) return false;
        }

        if (treatBLocket)
        {
            var locket = RogueModInterface.PassiveGifts.Get(Items.Locket);
            if (locket != null && !locket.CanPair(b, a, catalog)) return false;
        }

        return true;
    }

    private static bool CheckHeldPassivesPair(RogueGirlState holder, RogueGirlState other, RogueGirlCatalog catalog)
    {
        for (var i = 0; i < holder.HeldItems.Count; i++)
        {
            var passive = RogueModInterface.PassiveGifts.Get(holder.HeldItems[i]);
            if (passive != null && !passive.CanPair(holder, other, catalog))
            {
                return false;
            }
        }
        return true;
    }

    public static bool CanRemoveGirl(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        out string reason)
    {
        var target = run.GetGirl(girlId);
        if (target == null || target.Removed)
        {
            reason = "Girl is already removed.";
            return false;
        }

        var removedSet = new HashSet<RelativeId> { girlId };
        if (target.GluedPartnerId.HasValue)
        {
            removedSet.Add(target.GluedPartnerId.Value);
        }

        var remaining = run.Girls.Where(g => !g.Removed && !removedSet.Contains(g.GirlId)).ToList();
        return ValidatePoolState(run, catalog, remaining, out reason);
    }

    public static bool CanEquipPassive(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        RelativeId passiveItemId,
        RelativeId? currentPartnerId,
        out string reason)
    {
        var target = run.GetGirl(girlId);
        if (target == null || target.Removed)
        {
            reason = "Girl is not in the pool.";
            return false;
        }

        var passive = RogueModInterface.PassiveGifts.Get(passiveItemId);
        if (passive == null)
        {
            reason = string.Empty;
            return true;
        }

        return passive.CanEquip(run, catalog, girlId, currentPartnerId, out reason);
    }

    internal static bool CanEquipLocket(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        out string reason)
    {
        var target = run.GetGirl(girlId);
        var activeGirls = run.GetActiveGirls().ToList();

        var hasValidPartner = activeGirls.Any(other =>
            other.GirlId != girlId
            && CanPair(target, other, catalog, treatALocket: true));

        if (!hasValidPartner)
        {
            reason = "She has no valid compatible partner remaining in the pool.";
            return false;
        }

        if (!CheckWingReachability(run, catalog, activeGirls, locketOverrideGirl: girlId))
        {
            reason = "Equipping Locket would prevent earning enough wings.";
            return false;
        }

        if (!CanFormOrReachFullPoolMatching(activeGirls, catalog, locketOverrideGirl: girlId))
        {
            reason = "Equipping Locket would prevent pairing all girls for the Nymphojinn Gauntlet.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    internal static bool CanEquipGlue(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        RelativeId? currentPartnerId,
        out string reason)
    {
        if (!currentPartnerId.HasValue)
        {
            reason = "Glue requires a partner at the current location.";
            return false;
        }

        var target = run.GetGirl(girlId);
        var partner = run.GetGirl(currentPartnerId.Value);
        if (partner == null || partner.Removed || partner.GirlId == girlId)
        {
            reason = "Partner is not available in the pool.";
            return false;
        }

        if ((target.GluedPartnerId.HasValue && target.GluedPartnerId.Value != partner.GirlId)
            || (partner.GluedPartnerId.HasValue && partner.GluedPartnerId.Value != target.GirlId))
        {
            reason = "One of these girls is already glued to someone else.";
            return false;
        }

        if (!CanPair(target, partner, catalog, overrideGlueA: partner.GirlId, overrideGlueB: target.GirlId))
        {
            reason = "These girls cannot be paired together (Locket requires compatibility).";
            return false;
        }

        var activeGirls = run.GetActiveGirls().ToList();
        if (!CheckWingReachability(run, catalog, activeGirls, gluePair: (target.GirlId, partner.GirlId)))
        {
            reason = "Gluing this pair would prevent earning enough wings.";
            return false;
        }

        if (!CanFormOrReachFullPoolMatching(activeGirls, catalog, gluePair: (target.GirlId, partner.GirlId)))
        {
            reason = "Gluing this pair would prevent pairing all girls for the Nymphojinn Gauntlet.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    public static bool ValidatePoolState(
        RogueRunState run,
        RogueGirlCatalog catalog,
        IReadOnlyList<RogueGirlState> remainingGirls,
        out string reason)
    {
        if (remainingGirls.Count < RogueBalanceConfig.MIN_GIRL_POOL_SIZE)
        {
            reason = $"Cannot thin below {RogueBalanceConfig.MIN_GIRL_POOL_SIZE} girls.";
            return false;
        }

        if (!CheckWingReachability(run, catalog, remainingGirls))
        {
            reason = "Would leave too few compatible pairs to earn the required wings.";
            return false;
        }

        if (!CanFormOrReachFullPoolMatching(remainingGirls, catalog))
        {
            reason = "Remaining girls could not all form valid pairs for the Nymphojinn Gauntlet.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private static bool CheckWingReachability(
        RogueRunState run,
        RogueGirlCatalog catalog,
        IReadOnlyList<RogueGirlState> pool,
        RelativeId? locketOverrideGirl = null,
        (RelativeId A, RelativeId B)? gluePair = null)
    {
        var earned = run.WingedPairs.Count;
        var required = run.RequiredWings;
        if (earned >= required) return true;

        var possibleAdditional = 0;
        for (var i = 0; i < pool.Count; i++)
        {
            for (var j = i + 1; j < pool.Count; j++)
            {
                var a = pool[i];
                var b = pool[j];
                if (run.HasWingsForPair(a.GirlId, b.GirlId)) continue;
                if (!catalog.AreCompatible(a.GirlId, b.GirlId)) continue;

                var overrideA = GetGlueOverride(a.GirlId, gluePair);
                var overrideB = GetGlueOverride(b.GirlId, gluePair);

                if (CanPair(
                    a,
                    b,
                    catalog,
                    treatALocket: locketOverrideGirl == a.GirlId,
                    treatBLocket: locketOverrideGirl == b.GirlId,
                    overrideGlueA: overrideA,
                    overrideGlueB: overrideB))
                {
                    possibleAdditional++;
                    if (earned + possibleAdditional >= required) return true;
                }
            }
        }

        return false;
    }

    public static bool CanFormOrReachFullPoolMatching(
        IReadOnlyList<RogueGirlState> pool,
        RogueGirlCatalog catalog,
        RelativeId? locketOverrideGirl = null,
        (RelativeId A, RelativeId B)? gluePair = null)
    {
        if (pool.Count < RogueBalanceConfig.MIN_GIRL_POOL_SIZE) return false;
        if (pool.Count % 2 == 0)
        {
            return HasValidFullPoolMatching(pool, catalog, locketOverrideGirl, gluePair);
        }

        // An odd pool (> 6) is valid during a run as long as removing at least one unglued girl
        // yields an even pool (>= 6) that can form a full-pool Gauntlet matching.
        for (var skip = 0; skip < pool.Count; skip++)
        {
            var skipped = pool[skip];
            var skippedGlue = GetGlueOverride(skipped.GirlId, gluePair) ?? skipped.GluedPartnerId;
            if (skippedGlue.HasValue) continue;

            var reduced = new List<RogueGirlState>(pool.Count - 1);
            for (var i = 0; i < pool.Count; i++)
            {
                if (i != skip) reduced.Add(pool[i]);
            }

            if (HasValidFullPoolMatching(reduced, catalog, locketOverrideGirl, gluePair))
            {
                return true;
            }
        }

        return false;
    }

    public static bool HasValidFullPoolMatching(
        IReadOnlyList<RogueGirlState> pool,
        RogueGirlCatalog catalog,
        RelativeId? locketOverrideGirl = null,
        (RelativeId A, RelativeId B)? gluePair = null)
    {
        if (pool.Count < RogueBalanceConfig.MIN_GIRL_POOL_SIZE || pool.Count % 2 != 0)
        {
            return false;
        }

        var n = pool.Count;
        var adj = new List<int>[n];
        for (var i = 0; i < n; i++) adj[i] = new List<int>();

        for (var i = 0; i < n; i++)
        {
            for (var j = i + 1; j < n; j++)
            {
                if (CanPairWithOverrides(pool[i], pool[j], catalog, locketOverrideGirl, gluePair))
                {
                    adj[i].Add(j);
                    adj[j].Add(i);
                }
            }

            if (adj[i].Count == 0) return false;
        }

        var used = new bool[n];
        return SearchPerfectMatching(n, adj, used, 0);
    }

    private static bool SearchPerfectMatching(int n, List<int>[] adj, bool[] used, int pairedCount)
    {
        if (pairedCount == n) return true;

        // MRV: pick the unused girl with the fewest remaining valid partners.
        var bestIdx = -1;
        var bestChoices = int.MaxValue;
        for (var i = 0; i < n; i++)
        {
            if (used[i]) continue;
            var choices = 0;
            var neighbors = adj[i];
            for (var k = 0; k < neighbors.Count; k++)
            {
                if (!used[neighbors[k]]) choices++;
            }

            if (choices == 0) return false;
            if (choices < bestChoices)
            {
                bestChoices = choices;
                bestIdx = i;
                if (bestChoices == 1) break;
            }
        }

        used[bestIdx] = true;
        var candidates = adj[bestIdx];
        for (var k = 0; k < candidates.Count; k++)
        {
            var partner = candidates[k];
            if (used[partner]) continue;

            used[partner] = true;
            if (SearchPerfectMatching(n, adj, used, pairedCount + 2))
            {
                return true;
            }
            used[partner] = false;
        }

        used[bestIdx] = false;
        return false;
    }

    private static bool CanPairWithOverrides(
        RogueGirlState a,
        RogueGirlState b,
        RogueGirlCatalog catalog,
        RelativeId? locketOverrideGirl,
        (RelativeId A, RelativeId B)? gluePair)
        => CanPair(
            a,
            b,
            catalog,
            treatALocket: locketOverrideGirl == a.GirlId,
            treatBLocket: locketOverrideGirl == b.GirlId,
            overrideGlueA: GetGlueOverride(a.GirlId, gluePair),
            overrideGlueB: GetGlueOverride(b.GirlId, gluePair));

    private static RelativeId? GetGlueOverride(RelativeId girlId, (RelativeId A, RelativeId B)? gluePair)
    {
        if (!gluePair.HasValue) return null;
        if (gluePair.Value.A == girlId) return gluePair.Value.B;
        if (gluePair.Value.B == girlId) return gluePair.Value.A;
        return null;
    }
}
