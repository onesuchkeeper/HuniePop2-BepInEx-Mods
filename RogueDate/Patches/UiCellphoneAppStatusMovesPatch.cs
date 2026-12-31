using HarmonyLib;
using RogueDate.States;

namespace RogueDate.Patches;

/// <summary>
/// Keeps the vanilla status bar <see cref="UiCellphoneAppStatus.movesRoller"/> synchronized
/// strictly to In-Date Moves (instead of rolling to combined <c>PuzzleStatus.movesRemaining</c>
/// whenever <see cref="UiCellphoneAppStatus"/> refreshes or updates meters after a match).
/// </summary>
[HarmonyPatch(typeof(UiCellphoneAppStatus))]
internal static class UiCellphoneAppStatusMovesPatch
{
    [HarmonyPatch(nameof(UiCellphoneAppStatus.Refresh))]
    [HarmonyPostfix]
    private static void Refresh_Postfix(UiCellphoneAppStatus __instance)
    {
        PuzzleStateRogueBase.ActiveInstance?.SyncAppStatusMoveRollers(__instance, instant: true);
    }

    [HarmonyPatch("RollAllMeters")]
    [HarmonyPostfix]
    private static void RollAllMeters_Postfix(UiCellphoneAppStatus __instance, bool instant)
    {
        PuzzleStateRogueBase.ActiveInstance?.SyncAppStatusMoveRollers(__instance, instant);
    }
}
