// Hp2BaseMod 2026, By OneSuchKeeper

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hp2BaseMod.Extension;
using Hp2BaseMod.Elements;
using System;
using System.Reflection;
using UnityEngine;

namespace Hp2BaseMod;

[HarmonyPatch(typeof(PlayerFile))]
public static class PlayerFilePatches
{
    private const int STORE_ITEMS_PER_TYPE = 8;
    private const int STORE_ITEMS_TYPE_COUNT = 4;
    private const int STORE_ITEM_COUNT = STORE_ITEMS_PER_TYPE * STORE_ITEMS_TYPE_COUNT;

    [HarmonyPatch(nameof(PlayerFile.PopulateFinderSlots))]
    [HarmonyPrefix]
    private static bool PopulateFinderSlots_Prefix(PlayerFile __instance)
    {
        var playerFile = __instance;

        var normalGirls = Game.Data.Girls.GetAllBySpecial(false).ToDictionary(x => x, playerFile.GetPlayerFileGirl);
        List<PlayerFileGirlPair> filePairs = Game.Data.GirlPairs.GetAllBySpecial(false).Select(playerFile.GetPlayerFileGirlPair).ToList();

        //remove pairs containing a girl from the current pair
        if (playerFile.girlPairDefinition != null)
        {
            if (!playerFile.girlPairDefinition.girlDefinitionOne.specialCharacter)
            {
                filePairs.RemoveAll(x => x.girlPairDefinition.girlDefinitionOne == playerFile.girlPairDefinition.girlDefinitionOne
                    || x.girlPairDefinition.girlDefinitionTwo == playerFile.girlPairDefinition.girlDefinitionOne);
            }

            if (!playerFile.girlPairDefinition.girlDefinitionTwo.specialCharacter)
            {
                filePairs.RemoveAll(x => x.girlPairDefinition.girlDefinitionOne == playerFile.girlPairDefinition.girlDefinitionTwo
                    || x.girlPairDefinition.girlDefinitionTwo == playerFile.girlPairDefinition.girlDefinitionTwo);
            }
        }

        // remove pairs where neither normal girl has been met
        filePairs.RemoveAll(x =>
            !((normalGirls.TryGetValue(x.girlPairDefinition.girlDefinitionOne, out var pairFileOne) && pairFileOne.playerMet)
                || (normalGirls.TryGetValue(x.girlPairDefinition.girlDefinitionTwo, out var pairFileTwo) && pairFileTwo.playerMet)));

        // remove pairs with the hub girl when at the hub
        if (Game.Session.Location.currentLocation == Game.Session.Hub.hubLocationDefinition)
        {
            filePairs.RemoveAll(x => x.girlPairDefinition.girlDefinitionOne == Game.Session.Hub.hubGirlDefinition
                    || x.girlPairDefinition.girlDefinitionTwo == Game.Session.Hub.hubGirlDefinition);
        }

        filePairs.Shuffle();

        var nextTime = (ClockDaytimeType)((playerFile.daytimeElapsed + 1) % 4);

        var args = new FinderSlotPopulateEventArgs();

        args.SexPool = filePairs.Where(x =>
                x.relationshipType == GirlPairRelationshipType.ATTRACTED
                && nextTime == x.girlPairDefinition.sexDaytime)
            .ToList();

        args.IntroPool = filePairs.Where(x =>
                x.relationshipType == GirlPairRelationshipType.UNKNOWN
                && x.girlPairDefinition.introductionPair)
            .ToList();

        args.MeetingPool = filePairs.Where(x =>
                x.relationshipType == GirlPairRelationshipType.UNKNOWN
                && !x.girlPairDefinition.introductionPair
                && (!normalGirls.TryGetValue(x.girlPairDefinition.girlDefinitionOne, out var pairFileOne) || pairFileOne.playerMet)
                && (!normalGirls.TryGetValue(x.girlPairDefinition.girlDefinitionTwo, out var pairFileTwo) || pairFileTwo.playerMet))
            .ToList();

        args.CompatiblePool = filePairs.Where(x =>
                x.relationshipType == GirlPairRelationshipType.COMPATIBLE)
            .ToList();

        args.LoversPool = filePairs.Where(x =>
                x.relationshipType == GirlPairRelationshipType.LOVERS)
            .ToList();

        args.AttractedPool = filePairs.Where(x =>
                x.relationshipType == GirlPairRelationshipType.ATTRACTED)
            .ToList();

        var simLocationPool = Game.Data.Locations.GetAll().Where(x => x.GetExpansion().AllowSim).ToList();
        Dictionary<LocationDefinition, PlayerFileFinderSlot> locToFinderSlot = new Dictionary<LocationDefinition, PlayerFileFinderSlot>();

        foreach (var loc in simLocationPool)
        {
            var playerFileFinderSlot = playerFile.GetPlayerFileFinderSlot(loc);
            playerFileFinderSlot.Clear();
            locToFinderSlot.Add(loc, playerFileFinderSlot);
        }

        simLocationPool.Remove(playerFile.locationDefinition);
        args.LocationPool = simLocationPool;
        ModInterface.Events.NotifyPreFinderSlotPopulatePairs(args);
        args.LocationPool ??= simLocationPool;

        var girlPool = normalGirls.Keys.ToList();

        if (args.SexPool != null)
        {
            foreach (var pairFile in args.SexPool)
            {
                if (args.LocationPool.Count == 0) return false;

                if ((pairFile.girlPairDefinition.girlDefinitionOne.specialCharacter || girlPool.Contains(pairFile.girlPairDefinition.girlDefinitionOne))
                    && (pairFile.girlPairDefinition.girlDefinitionTwo.specialCharacter || girlPool.Contains(pairFile.girlPairDefinition.girlDefinitionTwo)))
                {
                    girlPool.Remove(pairFile.girlPairDefinition.girlDefinitionOne);
                    girlPool.Remove(pairFile.girlPairDefinition.girlDefinitionTwo);

                    bool flipped = (!pairFile.girlPairDefinition.specialPair
                        && pairFile.girlPairDefinition.introductionPair
                        && pairFile.relationshipType == GirlPairRelationshipType.UNKNOWN)
                            ? pairFile.girlPairDefinition.introSidesFlipped
                            : MathUtils.RandomBool();

                    locToFinderSlot[args.LocationPool.PopRandom()].Populate(pairFile.girlPairDefinition, flipped);
                }
            }
        }

        foreach (var pairFile in args.IntroPool.OrEmptyIfNull().ConcatNN(args.MeetingPool).Distinct())
        {
            if (args.LocationPool.Count == 0) return false;

            if ((pairFile.girlPairDefinition.girlDefinitionOne.specialCharacter || girlPool.Contains(pairFile.girlPairDefinition.girlDefinitionOne))
                && (pairFile.girlPairDefinition.girlDefinitionTwo.specialCharacter || girlPool.Contains(pairFile.girlPairDefinition.girlDefinitionTwo))
                && args.LocationPool.Remove(pairFile.girlPairDefinition.meetingLocationDefinition))
            {
                girlPool.Remove(pairFile.girlPairDefinition.girlDefinitionOne);
                girlPool.Remove(pairFile.girlPairDefinition.girlDefinitionTwo);

                bool flipped = (!pairFile.girlPairDefinition.specialPair
                    && pairFile.girlPairDefinition.introductionPair
                    && pairFile.relationshipType == GirlPairRelationshipType.UNKNOWN)
                        ? pairFile.girlPairDefinition.introSidesFlipped
                        : MathUtils.RandomBool();

                locToFinderSlot[pairFile.girlPairDefinition.meetingLocationDefinition].Populate(pairFile.girlPairDefinition, flipped);
            }
        }

        foreach (var pairFile in args.CompatiblePool.OrEmptyIfNull()
            .ConcatNN(args.LoversPool)
            .ConcatNN(args.AttractedPool))
        {
            if (args.LocationPool.Count == 0) return false;

            if ((pairFile.girlPairDefinition.girlDefinitionOne.specialCharacter || girlPool.Contains(pairFile.girlPairDefinition.girlDefinitionOne))
                && (pairFile.girlPairDefinition.girlDefinitionTwo.specialCharacter || girlPool.Contains(pairFile.girlPairDefinition.girlDefinitionTwo)))
            {
                girlPool.Remove(pairFile.girlPairDefinition.girlDefinitionOne);
                girlPool.Remove(pairFile.girlPairDefinition.girlDefinitionTwo);

                bool flipped = (!pairFile.girlPairDefinition.specialPair
                    && pairFile.girlPairDefinition.introductionPair
                    && pairFile.relationshipType == GirlPairRelationshipType.UNKNOWN)
                        ? pairFile.girlPairDefinition.introSidesFlipped
                        : MathUtils.RandomBool();

                locToFinderSlot[args.LocationPool.PopRandom()].Populate(pairFile.girlPairDefinition, flipped);
            }
        }

        return false;
    }

    [HarmonyPatch(nameof(PlayerFile.GetPlayerFileFinderSlot))]
    [HarmonyPrefix]
    private static bool GetPlayerFileFinderSlot_Prefix(PlayerFile __instance, LocationDefinition locationDef, ref PlayerFileFinderSlot __result)
    {
        if (locationDef == null || !locationDef.GetExpansion().AllowSim)
        {
            __result = null;
            return false;
        }

        foreach (var slot in __instance.finderSlots)
        {
            if (slot.locationDefinition == locationDef)
            {
                __result = slot;
                return false;
            }
        }

        __result = new PlayerFileFinderSlot(locationDef.id);
        __instance.finderSlots.Add(__result);
        return false;
    }

    [HarmonyPatch(nameof(PlayerFile.PopulateStoreProducts))]
    [HarmonyPrefix]
    public static bool PopulateStoreProducts_Prefix(PlayerFile __instance)
    {

        using (ModInterface.Log.MakeIndent("PopulateStoreProducts"))
        {
            __instance.inventorySlots ??= new();
            __instance.storeProducts ??= new();
            __instance.girls ??= new();
            __instance.girlPairs ??= new();
            __instance.flags ??= new();
            __instance.metGirlPairs ??= new();
            __instance.completedGirlPairs ??= new();
            __instance.finderSlots ??= new();

            var args = new StoreProductsPopulateArgs();

            foreach (var handlerEntry in ModInterface.GameData.ItemStoreHandlers)
            {
                var handler = handlerEntry.Value;
                if (handler == null)
                {
                    ModInterface.Log.Error($"PopulateStoreProducts: Item store handler {handlerEntry.Key} is NULL, skipping");
                    continue;
                }

                var categories = handler.CreateStoreCategories(__instance);

                if (categories == null) continue;

                foreach (var category in categories)
                {
                    if (category.Value == null)
                    {
                        ModInterface.Log.Error($"PopulateStoreProducts: Handler {handlerEntry.Key} returned NULL category for key {category.Key}");
                        continue;
                    }

                    if (category.Value.Pool == null)
                    {
                        ModInterface.Log.Error($"PopulateStoreProducts: Handler {handlerEntry.Key}, category {category.Key} has NULL pool");
                        continue;
                    }

                    ModInterface.Log.Message($"PopulateStoreProducts: Handler {handlerEntry.Key}, category {category.Key}, " 
                        + $"pool={category.Value.Pool.Count}, target={category.Value.TargetCount}");

                    if (args.ItemCategories.ContainsKey(category.Key))
                    {
                        ModInterface.Log.Error($"PopulateStoreProducts: Handler {handlerEntry.Key} returned duplicate category key {category.Key}, ignoring");
                        continue;
                    }

                    args.ItemCategories.Add(category.Key, category.Value);
                }
            }

            ModInterface.Events.NotifyPopulateStoreProducts(args);

            // Mods can modify the categories (or add their own) in the event above,
            // so nothing in args can be trusted past this point.
            SanitizeCategories(args);
            var affectionTypeIndexes = new Dictionary<RelativeId, List<int>>();
            var next = 0;

            foreach (var key in new[] { 
                PuzzleAffectionId.Talent, 
                PuzzleAffectionId.Flirtation, 
                PuzzleAffectionId.Romance, 
                PuzzleAffectionId.Sexuality })
            {
                affectionTypeIndexes[key] = Enumerable.Range(next, STORE_ITEMS_PER_TYPE).ToList();
                next += STORE_ITEMS_PER_TYPE;
            }

            var storeSlots = Enumerable.Range(0, STORE_ITEM_COUNT)
                .Select(__instance.GetPlayerFileStoreProduct)
                .ToList();
            
            foreach (var grouping in args.ItemCategories.Values
                .Where(x =>
                    x != null &&
                    x.TargetCount > 0 &&
                    x.Pool != null &&
                    x.Pool.Any())
                .GroupBy(x => x.Priority)
                .OrderBy(x => x.Key))
            {
                var weightedCategories = grouping
                    .Select(c => new Category<Category<ExpandedItemDefinition>>.Entry(
                        c,
                        c.Pool.Sum(e => e.Weight)))
                    .Where(e => e.Weight > 0)
                    .ToList();

                foreach (var entry in weightedCategories)
                {
                    entry.Value.Pool.Shuffle();
                }

                while (weightedCategories.Any())
                {
                    if (affectionTypeIndexes.All(x => x.Value.Count == 0)) return false;

                    var categoryEntry = Category<Category<ExpandedItemDefinition>>.GetWeighted(weightedCategories);
                    var category = categoryEntry.Value;

                    if (category.Pool == null || category.Pool.Count == 0)
                    {
                        weightedCategories.Remove(categoryEntry);
                        continue;
                    }

                    var selection = Category<ExpandedItemDefinition>.PopWeighted(category.Pool);

                    if (selection.Value != null)
                    {
                        // May modify the entry and/or put it back in the pool (e.g. smoothies re-add at half weight)
                        selection.Value.StoreHandler?.OnChosen(
                            selection.Value,
                            category,
                            selection);
                    }

                    // The pool's weight can change in OnChosen, so re-sync the tracked weight
                    // from the pool itself rather than subtracting the popped weight.
                    categoryEntry.Weight = category.Pool.Sum(e => e.Weight);
                    if (categoryEntry.Weight <= 0)
                    {
                        weightedCategories.Remove(categoryEntry);
                    }

                    if (selection.Value == null)
                    {
                        continue;
                    }

                    if (!TrySelectSlot(
                            selection.Value,
                            affectionTypeIndexes,
                            storeSlots,
                            out var slot))
                    {
                        continue;
                    }

                    slot.Populate(selection.Value.Core, selection.Value.Core.storeCost);

                    category.TargetCount--;

                    if (category.TargetCount <= 0 || category.Pool.Count == 0)
                    {
                        weightedCategories.Remove(categoryEntry);
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Removes anything from the categories that would cause the population loop to throw.
    /// Everything removed is logged with enough info to find the offending mod/item.
    /// </summary>
    private static void SanitizeCategories(StoreProductsPopulateArgs args)
    {
        var invalidKeys = new List<RelativeId>();

        foreach (var categoryEntry in args.ItemCategories)
        {
            var key = categoryEntry.Key;
            var category = categoryEntry.Value;

            if (category == null || category.Pool == null)
            {
                ModInterface.Log.Error($"PopulateStoreProducts: Category {key} is null or has a null pool after event, removing");
                invalidKeys.Add(key);
                continue;
            }

            category.Pool.RemoveAll(entry =>
            {
                if (entry == null)
                {
                    ModInterface.Log.Error($"PopulateStoreProducts: Category {key} contains a NULL entry, removing");
                    return true;
                }

                if (entry.Weight < 0)
                {
                    ModInterface.Log.Error($"PopulateStoreProducts: Category {key} contains an entry with negative weight {entry.Weight}, removing");
                    return true;
                }

                if (entry.Value == null || entry.Value.Core == null)
                {
                    ModInterface.Log.Error($"PopulateStoreProducts: Category {key} contains an entry with a null item, removing");
                    return true;
                }

                if (entry.Value.StoreHandler == null)
                {
                    ModInterface.Log.Error($"PopulateStoreProducts: Category {key}, item {entry.Value.Core.itemName} "
                        + $"{entry.Value.Core.ModId()} has no StoreHandler (is its ItemStoreHandlerId unset or unregistered?), removing");
                    return true;
                }

                return false;
            });
        }

        foreach (var key in invalidKeys)
        {
            args.ItemCategories.Remove(key);
        }
    }

    private static bool TrySelectSlot(
        ExpandedItemDefinition item,
        Dictionary<RelativeId, List<int>> affectionTypeIndexes,
        List<PlayerFileStoreProduct> storeSlots,
        out PlayerFileStoreProduct slot)
    {
        List<int> slotPool = null;

        var handler = item.StoreHandler;

        var pref = handler?.GetPreferredStoreSection(item);

        if (pref.HasValue)
        {
            if (!affectionTypeIndexes.TryGetValue(pref.Value, out slotPool))
            {
                ModInterface.Log.Error($"Invalid preferred store section on item {item.Core.name}");
                slot = null;
                return false;
            }
        }

        if (slotPool == null)
        {
            slotPool = affectionTypeIndexes.Values
                .Where(x => x.Count > 0)
                .ToArray()
                .GetRandom();
        }
        else if (slotPool.Count == 0)
        {
            slot = null;
            return false;
        }

        slot = storeSlots[slotPool.PopRandom()];
        return true;
    }

    private static readonly FieldInfo f_fruitChangedEvent = AccessTools.Field(typeof(PlayerFile), "FruitChangedEvent");

    private static Dictionary<RelativeId, PuzzleAffectionType> _baseGameFruitIndexes = new()
    {
        {FruitId.Talent, PuzzleAffectionType.TALENT},
        {FruitId.Flirtation, PuzzleAffectionType.FLIRTATION},
        {FruitId.Romance, PuzzleAffectionType.ROMANCE},
        {FruitId.Sexuality, PuzzleAffectionType.SEXUALITY},
    };

    public static void AddFruitCount(this PlayerFile playerFile, RelativeId fruitId, int count)
    {
        if (_baseGameFruitIndexes.TryGetValue(fruitId, out var affectionType))
        {
            playerFile.AddFruitCount(affectionType, count);
            return;
        }

        var fileIndex = playerFile.GetIndex();
        if (fileIndex < 0)
        {
            ModInterface.Log.Warning($"Failed to add fruit count for {fruitId}: player file not found in persistence");
            return;
        }

        var modPlayerFile = ModInterface.Save.GetFile(fileIndex);
        modPlayerFile.ExtraFruitCounts ??= new();

        if (!modPlayerFile.ExtraFruitCounts.TryGetValue(fruitId, out var currentCount))
        {
            currentCount = 0;
        }

        modPlayerFile.ExtraFruitCounts[fruitId] = Mathf.Clamp(currentCount + count, 0, PlayerFile.FRUIT_COUNT_MAX);
        (f_fruitChangedEvent.GetValue(playerFile) as PlayerFile.PlayerFileDelegate)?.Invoke();
    }

    public static int GetIndex(this PlayerFile playerFile)
    {
        if (playerFile == null || Game.Persistence?.playerData?.files == null) return -1;

        int i = 0;
        foreach (var file in Game.Persistence.playerData.files)
        {
            if (playerFile == file) return i;
            i++;
        }
        return -1;
    }

    public static int GetFruitCount(this PlayerFile playerFile, RelativeId fruitId)
    {
        if (_baseGameFruitIndexes.TryGetValue(fruitId, out var affectionType))
        {
            return playerFile.GetFruitCount(affectionType);
        }

        var fileIndex = playerFile.GetIndex();
        if (fileIndex < 0)
        {
            ModInterface.Log.Warning($"Failed to get fruit count for {fruitId}: player file not found in persistence");
            return 0;
        }

        var modPlayerFile = ModInterface.Save.GetFile(fileIndex);
        return modPlayerFile.ExtraFruitCounts?.GetOrDefault(fruitId) ?? 0;
    }

    public static int GetBaggageCountByAffectionType(this PlayerFile playerFile, RelativeId affectionId, bool mostFav)
    {
        var count = 0;
        for (int i = 0; i < playerFile.girls.Count; i++)
        {
            var girlDef = playerFile.girls[i].girlDefinition;
            var affection = mostFav 
                ? girlDef.GetExpansion().FavAffection
                : girlDef.GetExpansion().LeastFavAffection;

            if (affection != null && affectionId == affection.Id)
            {
                count += playerFile.girls[i].learnedBaggage.Count;
            }
        }

        return count;
    }
}
