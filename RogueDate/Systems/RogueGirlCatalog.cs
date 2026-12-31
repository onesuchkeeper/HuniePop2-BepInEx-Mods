using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using SingleCore;

namespace RogueDate.Systems;

/// <summary>
/// Lightweight metadata for a girl participating in Rogue Date, decoupled from Unity runtime objects for testability.
/// </summary>
public sealed class RogueGirlMetadata
{
    public RelativeId GirlId { get; set; }
    public string Name { get; set; }
    public RelativeId FavoriteTokenId { get; set; }
    public RelativeId LeastFavoriteTokenId { get; set; }
    public bool HasBaseGamePair { get; set; }
    public List<RelativeId> BaggagePool { get; set; } = new();
    public List<RelativeId> CompatiblePartners { get; set; } = new();
}

/// <summary>
/// Lightweight metadata for a date gift available in the Rogue Date shop.
/// </summary>
public sealed class RogueDateGiftInfo
{
    public RelativeId ItemId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
}

/// <summary>
/// Catalog of girls, compatible pairs, locations, and date gifts available in the current session.
/// </summary>
public sealed class RogueGirlCatalog
{
    private readonly Dictionary<RelativeId, RogueGirlMetadata> _girlsById = new();
    private readonly HashSet<string> _compatiblePairs = new();
    private readonly Dictionary<string, RelativeId> _pairSexLocations = new();

    public List<RogueGirlMetadata> Girls { get; } = new();
    public List<RelativeId> LocationIds { get; } = new();
    public List<RogueDateGiftInfo> DateGifts { get; } = new();
    public int CompatiblePairCount => _compatiblePairs.Count;

    public void AddGirl(RogueGirlMetadata girl)
    {
        if (girl == null) return;
        _girlsById[girl.GirlId] = girl;
        Girls.Add(girl);
    }

    public void AddCompatiblePair(RelativeId a, RelativeId b, RelativeId? sexLocationId = null, bool isBaseGamePair = false)
    {
        if (a == b) return;
        var key = GetOrderedPairKey(a, b);
        _compatiblePairs.Add(key);
        if (sexLocationId.HasValue && sexLocationId.Value != RelativeId.Default)
        {
            _pairSexLocations[key] = sexLocationId.Value;
        }

        if (_girlsById.TryGetValue(a, out var metaA))
        {
            if (!metaA.CompatiblePartners.Contains(b)) metaA.CompatiblePartners.Add(b);
            if (isBaseGamePair) metaA.HasBaseGamePair = true;
        }

        if (_girlsById.TryGetValue(b, out var metaB))
        {
            if (!metaB.CompatiblePartners.Contains(a)) metaB.CompatiblePartners.Add(a);
            if (isBaseGamePair) metaB.HasBaseGamePair = true;
        }
    }

    public RogueGirlCatalog CreateFiltered(
        bool excludeUnpairedGirls,
        bool excludeWithoutBaseGamePairs,
        ICollection<RelativeId> includedGirlIds = null)
    {
        if (!excludeUnpairedGirls && !excludeWithoutBaseGamePairs && includedGirlIds == null) return this;

        var filtered = new RogueGirlCatalog();
        var allowed = new HashSet<RelativeId>();

        foreach (var g in Girls)
        {
            if (includedGirlIds != null && !includedGirlIds.Contains(g.GirlId)) continue;
            if (excludeWithoutBaseGamePairs && !g.HasBaseGamePair) continue;
            if (excludeUnpairedGirls && g.CompatiblePartners.Count == 0) continue;

            allowed.Add(g.GirlId);
            filtered.AddGirl(new RogueGirlMetadata
            {
                GirlId = g.GirlId,
                Name = g.Name,
                FavoriteTokenId = g.FavoriteTokenId,
                LeastFavoriteTokenId = g.LeastFavoriteTokenId,
                HasBaseGamePair = g.HasBaseGamePair,
                BaggagePool = new List<RelativeId>(g.BaggagePool)
            });
        }

        foreach (var key in _compatiblePairs)
        {
            var sep = key.IndexOf('|');
            if (sep <= 0) continue;
            var idA = Girls.FirstOrDefault(x => x.GirlId.ToString() == key.Substring(0, sep))?.GirlId ?? RelativeId.Default;
            var idB = Girls.FirstOrDefault(x => x.GirlId.ToString() == key.Substring(sep + 1))?.GirlId ?? RelativeId.Default;
            if (idA == RelativeId.Default || idB == RelativeId.Default) continue;
            if (!allowed.Contains(idA) || !allowed.Contains(idB)) continue;

            var sexLoc = _pairSexLocations.TryGetValue(key, out var loc) ? loc : (RelativeId?)null;
            filtered.AddCompatiblePair(idA, idB, sexLoc, isBaseGamePair: false);
        }

        filtered.LocationIds.AddRange(LocationIds);
        filtered.DateGifts.AddRange(DateGifts);
        return filtered;
    }

    public RelativeId? GetPairSexLocation(RelativeId a, RelativeId b)
    {
        if (a == b) return null;
        return _pairSexLocations.TryGetValue(GetOrderedPairKey(a, b), out var locId) ? locId : null;
    }

    public RogueGirlMetadata GetGirl(RelativeId girlId)
        => _girlsById.TryGetValue(girlId, out var meta) ? meta : null;

    public bool AreCompatible(RelativeId a, RelativeId b)
        => a != b && _compatiblePairs.Contains(GetOrderedPairKey(a, b));

    public static RelativeId ToTokenAffectionId(PuzzleAffectionType affectionType)
        => Modding.RogueTokenResourceHelper.AffectionTypeToRelativeId(affectionType);

    private static string GetOrderedPairKey(RelativeId a, RelativeId b)
    {
        var sa = a.ToString();
        var sb = b.ToString();
        return string.CompareOrdinal(sa, sb) <= 0 ? $"{sa}|{sb}" : $"{sb}|{sa}";
    }

    /// <summary>
    /// Builds the live catalog from Hp2BaseMod GameData.
    /// </summary>
    public static RogueGirlCatalog FromGameData()
    {
        var catalog = new RogueGirlCatalog();
        if (Game.Data == null) return catalog;

        var allPairs = Game.Data.GirlPairs.GetAll();
        var allGirls = Game.Data.Girls.GetAll();

        foreach (var girl in allGirls)
        {
            if (girl == null) continue;
            var girlId = girl.ModId();

            if (girlId == GirlId.Moxie || girlId == GirlId.Jewn) continue;
            if (SingleDollLayoutHelper.IsEmptySlotGirl(girl)) continue;
            if (string.Equals(girl.girlName, "Nobody", StringComparison.OrdinalIgnoreCase)) continue;

            // Include non-special girls and known dateable specials (Kyu, HPU Celeste/Momo/Venus) or any girl in a non-special pair.
            var inRegularPair = allPairs.Any(p => p != null && !p.specialPair && (p.girlDefinitionOne == girl || p.girlDefinitionTwo == girl));
            var isKnownSpecial = girlId == GirlId.Kyu || girlId == ExternalIds.Celeste || girlId == ExternalIds.Momo || girlId == ExternalIds.Venus;
            if (girl.specialCharacter && !inRegularPair && !isKnownSpecial) continue;

            var baggagePool = new List<RelativeId>();
            if (girl.baggageItemDefs != null)
            {
                foreach (var bag in girl.baggageItemDefs)
                {
                    if (bag != null)
                    {
                        baggagePool.Add(bag.ModId());
                    }
                }
            }

            while (baggagePool.Count < RogueBalanceConfig.BAGGAGE_POOL_SIZE)
            {
                var fallback = baggagePool.Count % 2 == 0
                    ? Items.BaggageHighMaintenance
                    : Items.BaggageStageFright;
                if (!baggagePool.Contains(fallback))
                {
                    baggagePool.Add(fallback);
                }
                else
                {
                    break;
                }
            }

            catalog.AddGirl(new RogueGirlMetadata
            {
                GirlId = girlId,
                Name = girl.girlName ?? $"Girl {girlId}",
                FavoriteTokenId = ToTokenAffectionId(girl.favoriteAffectionType),
                LeastFavoriteTokenId = ToTokenAffectionId(girl.leastFavoriteAffectionType),
                BaggagePool = baggagePool.Take(RogueBalanceConfig.BAGGAGE_POOL_SIZE).ToList()
            });
        }

        foreach (var pair in allPairs)
        {
            if (pair == null || pair.specialPair) continue;
            if (pair.girlDefinitionOne == null || pair.girlDefinitionTwo == null) continue;

            var idA = pair.girlDefinitionOne.ModId();
            var idB = pair.girlDefinitionTwo.ModId();
            if (catalog.GetGirl(idA) != null && catalog.GetGirl(idB) != null)
            {
                var sexLocId = pair.sexLocationDefinition != null && pair.sexLocationDefinition.locationType == LocationType.DATE
                    ? pair.sexLocationDefinition.ModId()
                    : (RelativeId?)null;
                var isBaseGamePair = pair.ModId().SourceId == -1;
                catalog.AddCompatiblePair(idA, idB, sexLocId, isBaseGamePair);
            }
        }

        foreach (var loc in Game.Data.Locations.GetAll())
        {
            if (loc != null
                && loc.locationType == LocationType.DATE
                && loc.ModId() != LocationId.OuterSpace)
            {
                catalog.LocationIds.Add(loc.ModId());
            }
        }

        if (catalog.LocationIds.Count == 0)
        {
            catalog.LocationIds.AddRange(LocationId.NormalDateLocIds);
        }

        foreach (var item in Game.Data.Items.GetAll())
        {
            if (item == null || item.itemType != ItemType.DATE_GIFT) continue;
            var itemId = item.ModId();
            if (Items.IsPassiveGift(itemId)) continue;

            catalog.DateGifts.Add(new RogueDateGiftInfo
            {
                ItemId = itemId,
                Name = item.itemName ?? $"Gift {itemId}",
                Description = item.itemDescription ?? string.Empty
            });
        }

        return catalog;
    }
}
