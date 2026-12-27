// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Gives one or more copies of an item to the player's inventory.
/// </summary>
public class GiveItemCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "give_item";

    /// <inheritdoc/>
    public string Help => "Usage: /give_item <item> [count]. Adds an item to the player's inventory.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <item> [count]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindItem(inputs[0], out var item, out result))
        {
            return false;
        }

        var count = 1;
        if (inputs.Length == 2 && (!int.TryParse(inputs[1], out count) || count <= 0))
        {
            result = $"Invalid count '{inputs[1]}'. Expected a positive integer.";
            return false;
        }

        var added = 0;
        for (var i = 0; i < count; i++)
        {
            if (playerFile.IsInventoryFull())
            {
                break;
            }

            playerFile.AddInventoryItem(item);
            added++;
        }

        if (added == 0)
        {
            result = $"Inventory is full (0/{count} '{item.itemName}' added).";
            return false;
        }

        CommandLookup.RefreshGameUi();
        result = added == count
            ? $"Added {added}x '{item.itemName}' to inventory."
            : $"Added {added}/{count}x '{item.itemName}' (inventory became full).";
        return true;
    }
}

/// <summary>
/// Removes one or more copies of an item from the player's inventory.
/// </summary>
public class RemoveItemCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "remove_item";

    /// <inheritdoc/>
    public string Help => "Usage: /remove_item <item> [count|*]. Removes matching items from the player's inventory.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <item> [count|*]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindItem(inputs[0], out var item, out result))
        {
            return false;
        }

        var count = 1;
        if (inputs.Length == 2)
        {
            if (inputs[1] == "*")
            {
                count = int.MaxValue;
            }
            else if (!int.TryParse(inputs[1], out count) || count <= 0)
            {
                result = $"Invalid count '{inputs[1]}'. Expected a positive integer or '*'.";
                return false;
            }
        }

        var removed = 0;
        for (var i = 0; i < playerFile.inventorySlots.Count && removed < count; i++)
        {
            var slot = playerFile.inventorySlots[i];
            if (slot != null && slot.itemDefinition == item)
            {
                slot.Clear();
                removed++;
            }
        }

        if (removed == 0)
        {
            result = $"No '{item.itemName}' found in inventory.";
            return false;
        }

        CommandLookup.RefreshGameUi();
        result = $"Removed {removed}x '{item.itemName}' from inventory.";
        return true;
    }
}

/// <summary>
/// Clears all items from the player's inventory.
/// </summary>
public class ClearInventoryCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "clear_inventory";

    /// <inheritdoc/>
    public string Help => "Usage: /clear_inventory. Clears all inventory slots.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var cleared = 0;
        for (var i = 0; i < playerFile.inventorySlots.Count; i++)
        {
            var slot = playerFile.inventorySlots[i];
            if (slot != null && slot.itemDefinition != null)
            {
                slot.Clear();
                cleared++;
            }
        }

        CommandLookup.RefreshGameUi();
        result = $"Cleared {cleared} inventory item(s).";
        return true;
    }
}

/// <summary>
/// Adds or removes fruit count for a specific affection type or all types (<c>*</c>).
/// </summary>
public class GiveFruitCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "give_fruit";

    /// <inheritdoc/>
    public string Help => "Usage: /give_fruit <talent|flirtation|romance|sexuality|*> <amount>. Adds fruit counts to the player's file.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <talent|flirtation|romance|sexuality|*> <amount>";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!int.TryParse(inputs[1], out var amount))
        {
            result = $"Invalid amount '{inputs[1]}'.";
            return false;
        }

        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            foreach (PuzzleAffectionType type in Enum.GetValues(typeof(PuzzleAffectionType)))
            {
                playerFile.AddFruitCount(type, amount);
            }

            CommandLookup.RefreshGameUi();
            result = $"Adjusted all fruit counts by {amount}.";
            return true;
        }

        if (!CommandLookup.TryParseAffectionType(inputs[0], out var affectionType))
        {
            result = $"Unknown affection type '{inputs[0]}'. Use talent, flirtation, romance, sexuality, or *.";
            return false;
        }

        playerFile.AddFruitCount(affectionType, amount);
        CommandLookup.RefreshGameUi();
        result = $"{affectionType} fruit count is now {playerFile.GetFruitCount(affectionType)}.";
        return true;
    }
}

/// <summary>
/// Grants unique gift(s) to a girl or all girls (<c>*</c>).
/// </summary>
public class GiveUniqueCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "give_unique";

    /// <inheritdoc/>
    public string Help => "Usage: /give_unique <girl|*> [item|*] [--force]. Grants unique gift(s) to the girl's received uniques.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1)
        {
            result = "Expected at least 1 argument: <girl|*> [item|*] [--force]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var force = inputs.Any(x => string.Equals(x, "--force", StringComparison.OrdinalIgnoreCase));
        var args = inputs.Where(x => !string.Equals(x, "--force", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (args.Length < 1 || args.Length > 2)
        {
            result = "Expected 1 or 2 arguments (excluding --force): <girl|*> [item|*]";
            return false;
        }

        var girls = new List<GirlDefinition>();
        if (args[0] == "*" || string.Equals(args[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            girls.AddRange(CommandLookup.GetAllGirls(false));
        }
        else
        {
            if (!CommandLookup.TryFindGirl(args[0], out var girl, out result))
            {
                return false;
            }

            girls.Add(girl);
        }

        ItemDefinition specificItem = null;
        var allItems = args.Length < 2 || args[1] == "*";
        if (!allItems && !CommandLookup.TryFindItem(args[1], out specificItem, out result))
        {
            return false;
        }

        var granted = 0;
        foreach (var girl in girls)
        {
            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            if (fileGirl == null) continue;

            if (force)
            {
                fileGirl.playerMet = true;
                for (var b = 0; b < girl.baggageItemDefs.Count; b++)
                {
                    fileGirl.LearnBaggage(girl.baggageItemDefs[b]);
                }
            }

            for (var i = 0; i < girl.uniqueItemDefs.Count; i++)
            {
                var unique = girl.uniqueItemDefs[i];
                if (unique == null || (!allItems && unique != specificItem))
                {
                    continue;
                }

                if (fileGirl.ReceiveUnique(unique))
                {
                    granted++;
                }
            }
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();

        if (granted == 0)
        {
            result = force
                ? "No new unique gifts were granted (already received or invalid target)."
                : "No unique gifts granted (girl may need more learned baggage first, or pass --force).";
            return false;
        }

        result = $"Granted {granted} unique gift(s).";
        return true;
    }
}

/// <summary>
/// Grants shoe gift(s) to a girl or all girls (<c>*</c>).
/// </summary>
public class GiveShoesCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "give_shoes";

    /// <inheritdoc/>
    public string Help => "Usage: /give_shoes <girl|*> [item|*] [--force]. Grants shoe gift(s) to the girl's received shoes.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1)
        {
            result = "Expected at least 1 argument: <girl|*> [item|*] [--force]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var force = inputs.Any(x => string.Equals(x, "--force", StringComparison.OrdinalIgnoreCase));
        var args = inputs.Where(x => !string.Equals(x, "--force", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (args.Length < 1 || args.Length > 2)
        {
            result = "Expected 1 or 2 arguments (excluding --force): <girl|*> [item|*]";
            return false;
        }

        var girls = new List<GirlDefinition>();
        if (args[0] == "*" || string.Equals(args[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            girls.AddRange(CommandLookup.GetAllGirls(false));
        }
        else
        {
            if (!CommandLookup.TryFindGirl(args[0], out var girl, out result))
            {
                return false;
            }

            girls.Add(girl);
        }

        ItemDefinition specificItem = null;
        var allItems = args.Length < 2 || args[1] == "*";
        if (!allItems && !CommandLookup.TryFindItem(args[1], out specificItem, out result))
        {
            return false;
        }

        var granted = 0;
        foreach (var girl in girls)
        {
            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            if (fileGirl == null) continue;

            if (force)
            {
                fileGirl.playerMet = true;
                for (var b = 0; b < girl.baggageItemDefs.Count; b++)
                {
                    fileGirl.LearnBaggage(girl.baggageItemDefs[b]);
                }
            }

            for (var i = 0; i < girl.shoesItemDefs.Count; i++)
            {
                var shoes = girl.shoesItemDefs[i];
                if (shoes == null || (!allItems && shoes != specificItem))
                {
                    continue;
                }

                if (fileGirl.ReceiveShoes(shoes))
                {
                    granted++;
                }
            }
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();

        if (granted == 0)
        {
            result = force
                ? "No new shoes were granted (already received or invalid target)."
                : "No shoes granted (girl may need more learned baggage first, or pass --force).";
            return false;
        }

        result = $"Granted {granted} shoe gift(s).";
        return true;
    }
}

/// <summary>
/// Places a date gift item into a girl's date gift slot.
/// </summary>
public class GiveDateGiftCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "give_date_gift";

    /// <inheritdoc/>
    public string Help => "Usage: /give_date_gift <girl> <item> [slot0..3]. Assigns a date gift to a girl's date gift slot.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2 || inputs.Length > 3)
        {
            result = "Expected 2 or 3 arguments: <girl> <item> [slot0..3]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindGirl(inputs[0], out var girl, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindItem(inputs[1], out var item, out result))
        {
            return false;
        }

        var fileGirl = playerFile.GetPlayerFileGirl(girl);
        var slotIndex = -1;

        if (inputs.Length == 3)
        {
            if (!int.TryParse(inputs[2], out slotIndex) || slotIndex < 0 || slotIndex >= PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT)
            {
                result = $"Slot must be between 0 and {PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT - 1}.";
                return false;
            }
        }
        else
        {
            for (var i = 0; i < PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT; i++)
            {
                if (fileGirl.GetPlayerFileDateGiftSlot(i).itemDefinition == null)
                {
                    slotIndex = i;
                    break;
                }
            }

            if (slotIndex < 0)
            {
                slotIndex = 0;
            }
        }

        var slot = fileGirl.GetPlayerFileDateGiftSlot(slotIndex);
        slot.itemDefinition = item;
        slot.daytimeStamp = playerFile.daytimeElapsed;
        CommandLookup.RefreshGameUi();

        result = $"Placed '{item.itemName}' in {girl.girlName}'s date gift slot {slotIndex}.";
        return true;
    }
}

/// <summary>
/// Repopulates the store inventory.
/// </summary>
public class RestockStoreCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "restock_store";

    /// <inheritdoc/>
    public string Help => "Usage: /restock_store. Restocks all store product slots.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        playerFile.PopulateStoreProducts();
        CommandLookup.RefreshGameUi();
        result = "Store products restocked.";
        return true;
    }
}
