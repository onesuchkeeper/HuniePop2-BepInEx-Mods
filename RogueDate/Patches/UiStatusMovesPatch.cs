using HarmonyLib;
using Hp2BaseMod;
using RogueDate.States;

namespace RogueDate.Patches;

/// <summary>
/// Overrides <see cref="UiCellphoneAppStatus.movesRoller"/> during Rogue Date puzzles so the
/// MOVES roller displays only In-Date moves (while <see cref="PuzzleStateRogueBase"/> keeps
/// <c>puzzleStatus.movesRemaining</c> equal to total moves for game-over tracking and drives
/// the separate RESERVE roller).
/// </summary>
[HarmonyPatch(typeof(UiCellphoneAppStatus))]
internal static class UiStatusMovesPatch
{
    [HarmonyPatch(nameof(UiCellphoneAppStatus.Refresh))]
    [HarmonyPostfix]
    private static void Refresh_Postfix(UiCellphoneAppStatus __instance)
    {
        if (ModInterface.GameState.CurrentState is not PuzzleStateRogueBase puzzleState) return;
        puzzleState.SyncAppStatusMoveRollers(__instance, instant: true);
    }

    [HarmonyPatch("RollAllMeters")]
    [HarmonyPostfix]
    private static void RollAllMeters_Postfix(UiCellphoneAppStatus __instance, bool instant)
    {
        if (ModInterface.GameState.CurrentState is not PuzzleStateRogueBase puzzleState) return;
        puzzleState.SyncAppStatusMoveRollers(__instance, instant);
    }
}
