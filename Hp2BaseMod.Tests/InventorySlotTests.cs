using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hp2BaseMod.Save;
using UnityEngine;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class InventorySlotTests
{
    private static ItemDefinition MakeItem(int id, string name, ItemType itemType, bool? isPerishable = null)
    {
        var def = TestFixtures.CreateUninitialized<ItemDefinition>();
        def.id = id;
        def.itemName = name;
        def.itemType = itemType;
        if (isPerishable.HasValue && ModInterface.Data != null && ModInterface.Data.TryGetDataId(GameDataType.Item, id, out _))
        {
            def.GetExpansion().IsPerishable = isPerishable.Value;
        }
        return def;
    }

    [Fact]
    public void TrimInventorySlots_FillsEmptyGapsBeforeRemovingOverflow()
    {
        var items = new Dictionary<int, ItemDefinition>
        {
            [1] = MakeItem(1, "Apple", ItemType.FRUIT),
            [2] = MakeItem(2, "Orange", ItemType.FRUIT),
            [3] = MakeItem(3, "Banana", ItemType.FRUIT),
        };

        var saveFile = new SaveFile
        {
            inventorySlots = new List<SaveFileInventorySlot>
            {
                new SaveFileInventorySlot(0) { itemId = 1, daytimeStamp = 5 },
                new SaveFileInventorySlot(1) { itemId = -1 },
                new SaveFileInventorySlot(2) { itemId = 2, daytimeStamp = 6 },
                new SaveFileInventorySlot(3) { itemId = 3, daytimeStamp = 7 },
            }
        };

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        SavePipeline.TrimInventorySlots(saveFile, 3, id => items.TryGetValue(id, out var d) ? d : null, log);

        Assert.Equal(3, saveFile.inventorySlots.Count);
        Assert.Equal(new[] { 1, 3, 2 }, saveFile.inventorySlots.Select(x => x.itemId).ToArray());
        Assert.Equal(7, saveFile.inventorySlots[1].daytimeStamp);
        Assert.Equal(string.Empty, writer.ToString());
    }

    [Fact]
    public void TrimInventorySlots_PrioritizesSpecialAndRemovesPerishablesBySwapping()
    {
        var items = new Dictionary<int, ItemDefinition>
        {
            [1] = MakeItem(1, "Smoothie", ItemType.SMOOTHIE, true),
            [2] = MakeItem(2, "Apple", ItemType.FRUIT, false),
            [3] = MakeItem(3, "Burger", ItemType.FOOD, true),
            [4] = MakeItem(4, "Wing", ItemType.MISC, false),
            [5] = MakeItem(5, "Heels", ItemType.SHOES, false),
        };

        var saveFile = new SaveFile
        {
            inventorySlots = new List<SaveFileInventorySlot>
            {
                new SaveFileInventorySlot(0) { itemId = 1 }, // perishable
                new SaveFileInventorySlot(1) { itemId = 2 }, // normal
                new SaveFileInventorySlot(2) { itemId = 3 }, // perishable
                new SaveFileInventorySlot(3) { itemId = 4 }, // special (overflow)
                new SaveFileInventorySlot(4) { itemId = 5 }, // normal (overflow)
            }
        };

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        SavePipeline.TrimInventorySlots(saveFile, 3, id => items.TryGetValue(id, out var d) ? d : null, log, fileIndex: 0);

        Assert.Equal(3, saveFile.inventorySlots.Count);
        var keptIds = saveFile.inventorySlots.Select(x => x.itemId).ToHashSet();
        Assert.Contains(4, keptIds); // Special kept
        Assert.Contains(2, keptIds); // Normal kept
        Assert.Contains(5, keptIds); // Normal kept
        Assert.DoesNotContain(1, keptIds); // Perishable removed
        Assert.DoesNotContain(3, keptIds); // Perishable removed

        var output = writer.ToString();
        Assert.Contains("SAVE_CHANGE:", output);
        Assert.Contains("Smoothie", output);
        Assert.Contains("Burger", output);
    }

    [Fact]
    public void TrimInventorySlots_PrioritizesSpecialOverNormalWhenFullOfNormals()
    {
        var items = new Dictionary<int, ItemDefinition>
        {
            [1] = MakeItem(1, "Apple", ItemType.FRUIT, false),
            [2] = MakeItem(2, "Heels", ItemType.SHOES, false),
            [3] = MakeItem(3, "Wing", ItemType.MISC, false),
        };

        var saveFile = new SaveFile
        {
            inventorySlots = new List<SaveFileInventorySlot>
            {
                new SaveFileInventorySlot(0) { itemId = 1 },
                new SaveFileInventorySlot(1) { itemId = 2 },
                new SaveFileInventorySlot(2) { itemId = 3 }, // Special in overflow
            }
        };

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        SavePipeline.TrimInventorySlots(saveFile, 2, id => items.TryGetValue(id, out var d) ? d : null, log, fileIndex: 1);

        Assert.Equal(2, saveFile.inventorySlots.Count);
        var keptIds = saveFile.inventorySlots.Select(x => x.itemId).ToHashSet();
        Assert.Contains(3, keptIds);
        Assert.Contains(1, keptIds);
        Assert.DoesNotContain(2, keptIds);

        var output = writer.ToString();
        Assert.Contains("File 2:", output);
        Assert.Contains("Heels", output);
    }

    [Fact]
    public void ModSaveFile_StripAndSetData_PreservesArbitraryInventorySlotCounts()
    {
        ModInterface.ResetForTesting();
        for (var i = 0; i < 60; i++)
        {
            ModInterface.Data.TryRegisterDataId(GameDataType.Item, new RelativeId(1, i));
        }

        var saveFile = new SaveFile();
        for (var i = 0; i < 50; i++)
        {
            var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Item, new RelativeId(1, i));
            saveFile.inventorySlots.Add(new SaveFileInventorySlot(i) { itemId = runtimeId });
        }

        var modFile = new ModSaveFile();
        modFile.Strip(saveFile, isCurrentFile: false);

        // Vanilla saveFile capped at 35, ModSaveFile retains all 50
        Assert.Equal(35, saveFile.inventorySlots.Count);
        Assert.Equal(50, modFile.InventorySlots.Count);

        // Re-injecting restores all 50 slots
        modFile.SetData(saveFile, ModInterface.Save);
        Assert.Equal(50, saveFile.inventorySlots.Count);
        var expected49 = ModInterface.Data.GetRuntimeDataId(GameDataType.Item, new RelativeId(1, 49));
        Assert.Equal(expected49, saveFile.inventorySlots[49].itemId);
        Assert.Equal(49, saveFile.inventorySlots[49].slotIndex);
    }

    [Fact]
    public void TrimInventorySlots_IgnoresItemIdZeroAsEmptyAndLogsRelativeId()
    {
        ModInterface.ResetForTesting();
        var relFood = new RelativeId(2, 10);
        var relFruit = new RelativeId(2, 11);
        ModInterface.Data.TryRegisterDataId(GameDataType.Item, relFood);
        ModInterface.Data.TryRegisterDataId(GameDataType.Item, relFruit);

        var foodRuntimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Item, relFood);
        var fruitRuntimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Item, relFruit);

        var items = new Dictionary<int, ItemDefinition>
        {
            [foodRuntimeId] = MakeItem(foodRuntimeId, "Smoothie", ItemType.SMOOTHIE, true),
            [fruitRuntimeId] = MakeItem(fruitRuntimeId, "Apple", ItemType.FRUIT, false),
        };

        var saveFile = new SaveFile
        {
            inventorySlots = new List<SaveFileInventorySlot>
            {
                new SaveFileInventorySlot(0) { itemId = 0 }, // empty slot (0)
                new SaveFileInventorySlot(1) { itemId = foodRuntimeId }, // perishable
                new SaveFileInventorySlot(2) { itemId = 0 }, // empty overflow (0) - should not be logged
                new SaveFileInventorySlot(3) { itemId = fruitRuntimeId }, // normal overflow -> fills gap at slot 0
            }
        };

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        SavePipeline.TrimInventorySlots(saveFile, 2, id => items.TryGetValue(id, out var d) ? d : null, log, fileIndex: 0);

        Assert.Equal(2, saveFile.inventorySlots.Count);
        Assert.Equal(fruitRuntimeId, saveFile.inventorySlots[0].itemId);
        Assert.Equal(foodRuntimeId, saveFile.inventorySlots[1].itemId);
        Assert.Equal(string.Empty, writer.ToString());

        // Now overflow with a second normal item so perishable foodRuntimeId is removed and logged with RelativeId
        saveFile.inventorySlots.Add(new SaveFileInventorySlot(2) { itemId = fruitRuntimeId });
        SavePipeline.TrimInventorySlots(saveFile, 2, id => items.TryGetValue(id, out var d) ? d : null, log, fileIndex: 0);

        var output = writer.ToString();
        Assert.Contains("Smoothie", output);
        Assert.Contains(relFood.ToString(), output);
    }
}
