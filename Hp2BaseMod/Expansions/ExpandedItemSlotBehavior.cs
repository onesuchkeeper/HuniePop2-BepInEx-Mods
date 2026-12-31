using HarmonyLib;
using Hp2BaseMod.Extension;
using Hp2BaseMod.Ui;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod;

/// <summary>
/// Allows tooltips to be displayed when ui is offset outside the hub, and replaces the base game's tooltip so it never asks the
/// location for its type.
/// Use <see cref="ModInterface.State.CellphoneOnLeft"/> to control ui position
/// </summary>
[Expansion(typeof(ItemSlotBehavior))]
public partial class ExpandedItemSlotBehavior
{
    [HarmonyPatch(typeof(ItemSlotBehavior))]
    private static class Patch
    {
        [HarmonyPatch(nameof(ItemSlotBehavior.ShowTooltip))]
        [HarmonyPrefix]
        private static bool ShowTooltip(ItemSlotBehavior __instance)
            => ExpandedItemSlotBehavior.Get(__instance).ShowTooltip();

        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void Start_Postfix(ItemSlotBehavior __instance)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.itemIcon);
            }

            ModInterface.Ui.ItemSlot.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPrefix]
        private static void OnDestroy(ItemSlotBehavior __instance)
        {
            ModInterface.Ui.ItemSlot.ReleaseSession(__instance);
            ExpandedItemSlotBehavior.Destroy(__instance);
        }
    }

    /// <summary>
    /// Replaces the base game's tooltip, which asked LocationManager.AtLocationType whether it was at the hub. That throws,
    /// and the base method must never run, so every case is handled here:
    /// - When the puzzle/phone UI is on the left (<see cref="PuzzleGridPosition.Left"/>), slots with <c>eastOnHub</c> face <c>EAST</c>.
    /// - When the puzzle grid is on the right (<see cref="PuzzleGridPosition.Right"/>), left-side puzzle gift slots face <c>WEST</c>.
    /// - Otherwise slots use their configured direction.
    /// </summary>
    private bool ShowTooltip()
    {
        var itemDef = f_itemDefinition.GetValue<ItemDefinition>(_core);

        if (!_core.showTooltip || itemDef == null)
        {
            return false;
        }

        var gridPos = ModInterface.State.EffectivePuzzlePosition;
        var direction = _core.direction;

        if (_core.eastOnHub && gridPos == PuzzleGridPosition.Left)
        {
            direction = CardinalDirection.EAST;
        }
        else if (gridPos == PuzzleGridPosition.Right && IsLeftPuzzleDateGiftSlot(_core))
        {
            direction = CardinalDirection.WEST;
        }
        else
        {
            direction = UiTooltipUtility.ResolveInwardDirection(_core.transform, direction);
        }

        var tooltip = f_tooltip.GetValue<UiTooltipItem>(_core);
        tooltip.Populate(itemDef, direction);
        RaisePreShowEvent();

        tooltip.Show(_core.transform.position,
            MathUtils.DirectionToVector(direction)
                * (f_offsetOverride.GetValue<bool>(_core)
                    ? f_tooltipOffset.GetValue<int>(_core)
                    : 20f),
            false);

        return false;
    }

    private static bool IsLeftPuzzleDateGiftSlot(ItemSlotBehavior slot)
    {
        var slotsLeft = Game.Session?.Puzzle?.puzzleGrid?.dateGiftsContainer?.slotsLeft;
        if (slotsLeft == null) return false;

        for (var i = 0; i < slotsLeft.Length; i++)
        {
            if (ReferenceEquals(slotsLeft[i]?.itemSlot, slot))
            {
                return true;
            }
        }
        return false;
    }
}