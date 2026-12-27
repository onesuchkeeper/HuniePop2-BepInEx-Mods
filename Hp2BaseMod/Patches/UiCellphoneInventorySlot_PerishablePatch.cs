// Hp2BaseMod 2026, By OneSuchKeeper

using HarmonyLib;

namespace Hp2BaseMod;

/// <summary>
/// Expansion for <see cref="UiCellphoneInventorySlot"/> exposing inventory slot rebinding and perishable tooltips.
/// </summary>
[Expansion(typeof(UiCellphoneInventorySlot))]
public partial class ExpandedUiCellphoneInventorySlot
{
    /// <summary>
    /// Updates the underlying <see cref="PlayerFileInventorySlot"/> bound to this UI slot.
    /// </summary>
    public void SetPlayerFileInventorySlot(PlayerFileInventorySlot slot)
    {
        _playerFileInventorySlot = slot;
    }
}

/// <summary>
/// Required for the depreciation of ItemType, adds perishes labels
/// to tooltips base on the <see cref="ExpandedItemDefinition.IsPerishable"> flag
/// </summary>
[HarmonyPatch(typeof(UiCellphoneInventorySlot))]
internal static class UiCellphoneInventorySlot_PerishablePatch
{
    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy(UiCellphoneInventorySlot __instance)
    {
        ExpandedUiCellphoneInventorySlot.Destroy(__instance);
    }

    [HarmonyPatch("OnTooltipPreShow")]
    [HarmonyPrefix]
    private static bool OnTooltipPreShow_Prefix(UiCellphoneInventorySlot __instance)
    {
        var invSlot = __instance.playerFileInventorySlot;
        if (invSlot?.itemDefinition == null) return true;

        var itemExp = invSlot.itemDefinition.GetExpansion();

        // Use IsPerishable flag instead of checking itemType
        if (!itemExp.IsPerishable) return true;

        var perishTime = (ClockDaytimeType)((invSlot.daytimeStamp + (int)ClockDaytimeType.NIGHT) % 4);

        __instance.itemSlot.tooltip.costLabel.text = "Perishes: " + StringUtils.Titleize(perishTime.ToString());
        if (invSlot.daytimeStamp + 3 - Game.Persistence.playerFile.daytimeElapsed <= 1)
        {
            __instance.itemSlot.tooltip.costLabel.color = __instance.itemSlot.tooltip.errorColor;
        }
        else
        {
            __instance.itemSlot.tooltip.costLabel.color = __instance.itemSlot.tooltip.colorInfos[6].costColor;
        }

        return false;
    }
}