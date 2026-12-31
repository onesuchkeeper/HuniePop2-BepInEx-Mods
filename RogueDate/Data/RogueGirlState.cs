using System;
using System.Collections.Generic;
using Hp2BaseMod;

namespace RogueDate.Data;

/// <summary>
/// Per-girl state within an active Rogue Date run. Isolated from the base game's PlayerFileGirl.
/// </summary>
[Serializable]
public sealed class RogueGirlState
{
    public RelativeId GirlId { get; set; }
    public int RelationshipLevel { get; set; }
    public int UnlockedSlots { get; set; } = RogueBalanceConfig.INITIAL_UNLOCKED_SLOTS;
    public bool Removed { get; set; }
    public int TimesDated { get; set; }
    public bool PendingBonkRemoval { get; set; }
    public RelativeId? GluedPartnerId { get; set; }

    public List<RelativeId> HeldItems { get; set; } = new();
    public List<RelativeId> BaggagePool { get; set; } = new();
    public List<RelativeId> UnlockedBaggage { get; set; } = new();

    public bool CanRap => !Removed
        && UnlockedSlots < RogueBalanceConfig.MAX_UNLOCKED_SLOTS
        && GetLockedBaggage().Count > 0;

    public int OpenSlotCount => Math.Max(0, UnlockedSlots - HeldItems.Count);

    public bool HasHeldItem(RelativeId itemId) => HeldItems.Contains(itemId);

    public List<RelativeId> GetLockedBaggage()
    {
        var locked = new List<RelativeId>();
        for (var i = 0; i < BaggagePool.Count; i++)
        {
            var id = BaggagePool[i];
            if (!UnlockedBaggage.Contains(id))
            {
                locked.Add(id);
            }
        }
        return locked;
    }

    public bool TryAddItem(RelativeId itemId)
    {
        if (HeldItems.Count >= UnlockedSlots) return false;
        HeldItems.Add(itemId);
        return true;
    }

    public bool ReplaceItem(int slotIndex, RelativeId newItemId, out RelativeId replacedItemId)
    {
        replacedItemId = RelativeId.Default;
        if (slotIndex < 0 || slotIndex >= HeldItems.Count) return false;
        replacedItemId = HeldItems[slotIndex];
        HeldItems[slotIndex] = newItemId;
        return true;
    }

    public void Clean()
    {
        HeldItems ??= new List<RelativeId>();
        BaggagePool ??= new List<RelativeId>();
        UnlockedBaggage ??= new List<RelativeId>();

        if (UnlockedSlots < RogueBalanceConfig.INITIAL_UNLOCKED_SLOTS)
        {
            UnlockedSlots = RogueBalanceConfig.INITIAL_UNLOCKED_SLOTS;
        }
        else if (UnlockedSlots > RogueBalanceConfig.MAX_UNLOCKED_SLOTS)
        {
            UnlockedSlots = RogueBalanceConfig.MAX_UNLOCKED_SLOTS;
        }
    }
}
