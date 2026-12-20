// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.Extension;

namespace Hp2BaseMod.Save;

/// <summary>
/// Injects, cleans and validates one <see cref="SaveFile"/>. The stages are the same for every source of a
/// save file, a source only differs in what it does to the mod data first, see <see cref="Prepare"/>.
/// </summary>
internal abstract class SavePipeline
{
    public int FileIndex { get; }

    protected SavePipeline(int fileIndex)
    {
        FileIndex = fileIndex;
    }

    /// <summary>
    /// 1. prepare the mod data for the source
    /// 2. inject the mod data into the file
    /// 3. clean out everything that points at data that isn't in the runtime
    /// 4. resolve the game state and validate the file for it, falling back to the hub
    /// </summary>
    public void Process(ModSaveData modSaveData, SaveFile saveFile)
        => Process(
            modSaveData,
            saveFile,
            id => Game.Data.Girls.Get(id),
            () => Game.Data.Questions.GetAll(),
            id => Game.Data.Items.Get(id),
            ModInterface.State.InventorySlotCount);

    internal void Process(
        ModSaveData modSaveData,
        SaveFile saveFile,
        Func<int, GirlDefinition> getGirl,
        Func<IReadOnlyList<QuestionDefinition>> getAllQuestions,
        Func<int, ItemDefinition> getItem = null,
        int? inventorySlotCount = null)
    {
        using (ModInterface.Log.MakeIndent($"Processing save file {FileIndex} ({GetType().Name})"))
        {
            Prepare();

            var modFile = ModInterface.Save.GetFile(FileIndex);

            modFile.SetData(saveFile, modSaveData);
            Clean(saveFile, modFile, getGirl, getAllQuestions, getItem, inventorySlotCount ?? ModInterface.State.InventorySlotCount);
            modFile.ResolveGameState(saveFile);
        }
    }

    /// <summary>
    /// Runs before the mod data is injected, the place for a source to change what the file starts with
    /// </summary>
    protected virtual void Prepare() { }

    private void Clean(
        SaveFile saveFile,
        ModSaveFile modSaveFile,
        Func<int, GirlDefinition> getGirl,
        Func<IReadOnlyList<QuestionDefinition>> getAllQuestions,
        Func<int, ItemDefinition> getItem,
        int inventorySlotCount)
    {
        saveFile.flags ??= new();
        var wardrobeFlag = saveFile.flags.FirstOrDefault(x => x.flagName == Flags.WARDROBE_GIRL_ID);
        if (wardrobeFlag != null && !ModInterface.Data.TryGetDataId(GameDataType.Girl, wardrobeFlag.flagValue, out _))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Reset wardrobe girl id {wardrobeFlag.flagValue} to Ashley (girl not present in current installation)");
            wardrobeFlag.flagValue = GirlId.Ashley.LocalId;
        }

        if (!ModInterface.Data.TryGetDataId(GameDataType.Girl, saveFile.fileIconGirlId, out _))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Reset file icon girl id {saveFile.fileIconGirlId} to Kyu (girl not present in current installation)");
            saveFile.fileIconGirlId = GirlId.Kyu.LocalId;
        }

        // location and pair are validated together with the game state in ModSaveFile.ResolveGameState

        saveFile.girls = saveFile.girls?.Where(x => TryCleanGirl(x, modSaveFile, getGirl, getAllQuestions)).ToList() ?? new();
        saveFile.girlPairs = saveFile.girlPairs?.Where(TryCleanPair).ToList() ?? new();
        saveFile.finderSlots = saveFile.finderSlots?.Where(TryCleanFinderSlot).ToList() ?? new();
        saveFile.inventorySlots = saveFile.inventorySlots?.Where(TryCleanInvSlot).ToList() ?? new();
        TrimInventorySlots(saveFile, inventorySlotCount, getItem, ModInterface.Log, FileIndex);
        saveFile.storeProducts = saveFile.storeProducts?.Where(TryCleanStoreProduct).ToList() ?? new();
    }

    private bool TryCleanGirl(
        SaveFileGirl saveGirl,
        ModSaveFile modSaveFile,
        Func<int, GirlDefinition> getGirl,
        Func<IReadOnlyList<QuestionDefinition>> getAllQuestions)
    {
        if (saveGirl == null) return false;
        if (!ModInterface.Data.TryGetDataId(GameDataType.Girl, saveGirl.girlId, out var girlId))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Removed girl id {saveGirl.girlId} (not present in current installation)");
            return false;
        }

        var def = getGirl(saveGirl.girlId);
        var expansion = def.GetExpansion();
        var modSaveGirl = modSaveFile.Girls.GetOrNew(girlId);

        if (!expansion.Bodies.TryGetValue(modSaveGirl.BodyId, out var body))
        {
            if (!expansion.Bodies.TryGetFirst(out var firstBody)) throw new Exception($"Girl {girlId} lacks a body");
            body = firstBody.Value;
            modSaveGirl.BodyId = firstBody.Key;
        }

        if ((!IsIndexInCollection(saveGirl.hairstyleIndex, body.Hairstyles.Count))
            || body.Hairstyles[saveGirl.hairstyleIndex] == null)
        {
            saveGirl.hairstyleIndex = body.DefaultHairstyleIndex;
        }

        if ((!IsIndexInCollection(saveGirl.outfitIndex, body.Outfits.Count))
            || body.Outfits[saveGirl.outfitIndex] == null)
        {
            saveGirl.outfitIndex = body.DefaultOutfitIndex;
        }

        saveGirl.unlockedOutfits = saveGirl.unlockedOutfits
            .Where(x => x >= 0 && x < body.Outfits.Count)
            .Distinct()
            .ToList();

        saveGirl.unlockedHairstyles = saveGirl.unlockedHairstyles
            .Where(x => x >= 0 && x < body.Hairstyles.Count)
            .Distinct()
            .ToList();

        var activeEntry = saveGirl.activeBaggageIndex >= 0 && saveGirl.activeBaggageIndex < saveGirl.learnedBaggage.Count
            ? saveGirl.learnedBaggage[saveGirl.activeBaggageIndex]
            : -1;

        saveGirl.learnedBaggage = saveGirl.learnedBaggage
            .Where(x => IsIndexInCollection(x, def.baggageItemDefs.Count))
            .Distinct()
            .ToList();

        var activePosition = activeEntry >= 0 ? saveGirl.learnedBaggage.IndexOf(activeEntry) : -1;
        saveGirl.activeBaggageIndex = activePosition >= 0 ? activePosition : 0;

        saveGirl.receivedUniques = saveGirl.receivedUniques
            .Where(x => IsIndexInCollection(x, def.uniqueItemDefs.Count))
            .Distinct()
            .ToList();
        saveGirl.receivedShoes = saveGirl.receivedShoes
            .Where(x => IsIndexInCollection(x, def.shoesItemDefs.Count))
            .Distinct()
            .ToList();

        // Convert legacy 0-based question indices to runtime IDs if needed before filtering
        var allQuestions = getAllQuestions();
        saveGirl.learnedFavs = saveGirl.learnedFavs
            .Select(fav => (fav >= 0 && fav < allQuestions.Count && !ModInterface.Data.TryGetDataId(GameDataType.Question, fav, out _))
                ? allQuestions[fav].id
                : fav)
            .Where(fav => ModInterface.Data.TryGetDataId(GameDataType.Question, fav, out _))
            .Distinct()
            .ToList();

        saveGirl.recentHerQuestions = saveGirl.recentHerQuestions
            .Where(x => IsIndexInCollection(x, def.herQuestions.Count))
            .Distinct()
            .ToList();

        saveGirl.dateGiftSlots = saveGirl.dateGiftSlots.Where(TryCleanInvSlot).ToList();

        return true;
    }

    private bool TryCleanPair(SaveFileGirlPair pair)
    {
        if (pair == null) return false;

        pair.learnedFavs = pair.learnedFavs
            .Where(x => ModInterface.Data.TryGetDataId(GameDataType.Question, x, out _))
            .Distinct()
            .ToList();

        pair.recentFavQuestions = pair.recentFavQuestions
            .Where(x => ModInterface.Data.TryGetDataId(GameDataType.Question, x, out _))
            .Distinct()
            .ToList();

        return true;
    }

    private bool TryCleanStoreProduct(SaveFileStoreProduct product)
    {
        if (product == null) return false;

        if (product.itemId >= 0 && !ModInterface.Data.TryGetDataId(GameDataType.Item, product.itemId, out _))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Cleared missing store product item id {product.itemId} in slot {product.productIndex}");
            product.itemId = -1;
        }

        return true;
    }

    private bool TryCleanInvSlot(SaveFileInventorySlot invSlot)
    {
        if (invSlot == null) return false;

        if (invSlot.itemId > 0 && !ModInterface.Data.TryGetDataId(GameDataType.Item, invSlot.itemId, out _))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Cleared missing inventory item id {invSlot.itemId} in slot {invSlot.slotIndex}");
            invSlot.itemId = 0;
            invSlot.daytimeStamp = -1;
        }

        return true;
    }

    private bool TryCleanFinderSlot(SaveFileFinderSlot finderSlot)
    {
        if (finderSlot == null) return false;
        if (!ModInterface.Data.TryGetDataId(GameDataType.Location, finderSlot.locationId, out _))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Removed finder slot for missing location id {finderSlot.locationId}");
            return false;
        }

        if (finderSlot.girlPairId >= 0 && !ModInterface.Data.TryGetDataId(GameDataType.GirlPair, finderSlot.girlPairId, out _))
        {
            ModInterface.Log.SaveChange($"File {FileIndex + 1}: Cleared missing girl pair id {finderSlot.girlPairId} from finder slot for location {finderSlot.locationId}");
            finderSlot.girlPairId = -1;
        }

        return true;
    }

    internal static void TrimInventorySlots(
        SaveFile saveFile,
        int targetSlotCount,
        Func<int, ItemDefinition> getItem,
        ILogger log,
        int fileIndex = 0)
    {
        targetSlotCount = Math.Max(1, targetSlotCount);
        saveFile.inventorySlots ??= new List<SaveFileInventorySlot>();

        var needsTrim = saveFile.inventorySlots.Count > targetSlotCount
            || saveFile.inventorySlots.Any(x => x != null && (x.slotIndex < 0 || x.slotIndex >= targetSlotCount));
        if (!needsTrim) return;

        var keptSlots = new SaveFileInventorySlot[targetSlotCount];
        var overflow = new List<SaveFileInventorySlot>();

        foreach (var slot in saveFile.inventorySlots)
        {
            if (slot == null) continue;

            if (slot.slotIndex >= 0 && slot.slotIndex < targetSlotCount && keptSlots[slot.slotIndex] == null)
            {
                keptSlots[slot.slotIndex] = slot;
            }
            else if (slot.itemId > 0)
            {
                overflow.Add(slot);
            }
        }

        for (var i = 0; i < targetSlotCount; i++)
        {
            keptSlots[i] ??= new SaveFileInventorySlot(i) { itemId = 0, daytimeStamp = -1 };
        }

        if (overflow.Count > 0)
        {
            // 1. Fill empty gaps in 0 .. targetSlotCount - 1
            var overflowIdx = 0;
            for (var i = 0; i < targetSlotCount && overflowIdx < overflow.Count; i++)
            {
                if (keptSlots[i].itemId <= 0)
                {
                    keptSlots[i].itemId = overflow[overflowIdx].itemId;
                    keptSlots[i].daytimeStamp = overflow[overflowIdx].daytimeStamp;
                    overflowIdx++;
                }
            }

            var remainingOverflow = overflow.Skip(overflowIdx).ToList();
            if (remainingOverflow.Count > 0)
            {
                // 2. Prioritize keeping Special items (2) > Normal (1) > Perishable (0) > Empty (-1) by swapping
                int GetKeepPriority(int itemId)
                {
                    if (itemId <= 0) return -1;
                    var def = getItem?.Invoke(itemId);
                    if (def is null) return 1;
#pragma warning disable HP001
                    if (def.itemType == ItemType.MISC) return 2;
                    var isPerishable = (ModInterface.Data != null
                        && ModInterface.Data.TryGetDataId(GameDataType.Item, def.id, out _)
                        && def.GetExpansion().IsPerishable)
                        || def.itemType == ItemType.SMOOTHIE
                        || def.itemType == ItemType.FOOD;
                    if (isPerishable) return 0;
#pragma warning restore HP001
                    return 1;
                }

                var prioritizedOverflow = remainingOverflow
                    .OrderByDescending(x => GetKeepPriority(x.itemId))
                    .ToList();

                foreach (var overflowSlot in prioritizedOverflow)
                {
                    var overflowPriority = GetKeepPriority(overflowSlot.itemId);
                    var lowestIdx = -1;
                    var lowestPriority = int.MaxValue;

                    for (var i = targetSlotCount - 1; i >= 0; i--)
                    {
                        var priority = GetKeepPriority(keptSlots[i].itemId);
                        if (priority < lowestPriority)
                        {
                            lowestPriority = priority;
                            lowestIdx = i;
                            if (lowestPriority == -1) break;
                        }
                    }

                    if (lowestIdx < 0 || overflowPriority <= lowestPriority)
                    {
                        break;
                    }

                    (keptSlots[lowestIdx].itemId, overflowSlot.itemId) = (overflowSlot.itemId, keptSlots[lowestIdx].itemId);
                    (keptSlots[lowestIdx].daytimeStamp, overflowSlot.daytimeStamp) = (overflowSlot.daytimeStamp, keptSlots[lowestIdx].daytimeStamp);
                }

                foreach (var removed in remainingOverflow)
                {
                    if (removed.itemId <= 0) continue;

                    var itemDef = getItem?.Invoke(removed.itemId);
                    var idText = ModInterface.Data != null && ModInterface.Data.TryGetDataId(GameDataType.Item, removed.itemId, out var relId)
                        ? relId.ToString()
                        : removed.itemId.ToString();
                    var itemLabel = itemDef is not null && !string.IsNullOrWhiteSpace(itemDef.itemName)
                        ? $"{itemDef.itemName} ({idText})"
                        : $"item {idText}";
                    log?.SaveChange($"File {fileIndex + 1}: Removed overflow inventory item {itemLabel} from slot {removed.slotIndex} (inventory limit {targetSlotCount})");
                }
            }
        }

        saveFile.inventorySlots = keptSlots.ToList();
    }

    private bool IsIndexInCollection(int index, int count)
        => (count > 0) && (index >= 0) && (index < count);
}