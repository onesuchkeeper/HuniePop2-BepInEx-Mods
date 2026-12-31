using HarmonyLib;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.States;
using SingleCore;
using UnityEngine;

namespace RogueDate.Patches;

/// <summary>
/// Manages hologram shaders when dolls load or unload during Rogue Date:
/// - Notifies <see cref="PuzzleStateRogueBoss"/> for Moxie & Jewn boss holograms.
/// - Applies the hologram shader to all real Rogue Date girls when <see cref="RogueSaveData.HologramAllGirls"/> is enabled.
/// </summary>
[HarmonyPatch(typeof(UiDoll))]
internal static class UiDollDialogAndBossPatch
{
    [HarmonyPatch(nameof(UiDoll.LoadGirl))]
    [HarmonyPostfix]
    private static void LoadGirl_Postfix(UiDoll __instance, GirlDefinition girlDef, GirlDefinition soulGirlDef)
    {
        if (PuzzleStateRogueBoss.ActiveBossInstance != null)
        {
            PuzzleStateRogueBoss.ActiveBossInstance.OnDollLoaded(__instance, girlDef, soulGirlDef);
            return;
        }

        ApplyAllGirlsSettingToDoll(__instance, girlDef);
    }

    [HarmonyPatch(nameof(UiDoll.UnloadGirl))]
    [HarmonyPostfix]
    private static void UnloadGirl_Postfix(UiDoll __instance)
    {
        if (__instance == null) return;
        if (PuzzleStateRogueBoss.ActiveBossInstance != null) return;

        // Leave Celeste's managed Holodeck/Round hologram controller alone while inside Holodeck states
        var state = ModInterface.GameState.CurrentState;
        if (state is GameStateHolodeck || state is GameStateRogueRound)
        {
            if (__instance == Game.Session?.gameCanvas?.dollRight && !IsInRogueDatePuzzle())
            {
                return;
            }
        }

        var existing = HologramDollController.GetActive(__instance);
        if (existing != null)
        {
            existing.Cleanup();
            Object.Destroy(existing);
        }
    }

    internal static void ApplyAllGirlsSettingToDoll(UiDoll doll, GirlDefinition girlDef)
    {
        if (doll == null || Plugin.HologramMaterial == null) return;

        if (!IsInRogueDateContext() || !RogueSaveManager.SaveData.HologramAllGirls || !IsRealGirl(girlDef))
        {
            return;
        }

        // Celeste only uses her flicker-managed host controller on The Holodeck;
        // at date locations or in a puzzle date she obeys HologramAllGirls like everyone else.
        if (girlDef.ModId() == ExternalIds.Celeste && IsHolodeckHostContext()) return;

        var existing = HologramDollController.GetActive(doll);
        if (existing == null)
        {
            existing = HologramDollController.Attach(doll, Plugin.HologramMaterial, Plugin.HologramShader);
        }
        existing?.SetPowerImmediate(1f);
    }

    internal static void RefreshLiveDollHolograms()
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        if (PuzzleStateRogueBoss.ActiveBossInstance != null)
        {
            PuzzleStateRogueBoss.ActiveBossInstance.OnDollLoaded(canvas.dollLeft, canvas.dollLeft?.girlDefinition, canvas.dollLeft?.soulGirlDefinition);
            PuzzleStateRogueBoss.ActiveBossInstance.OnDollLoaded(canvas.dollRight, canvas.dollRight?.girlDefinition, canvas.dollRight?.soulGirlDefinition);
            return;
        }

        RefreshSingleDollForSetting(canvas.dollLeft);
        RefreshSingleDollForSetting(canvas.dollRight);
        RefreshSingleDollForSetting(canvas.dollMiddle);
    }

    internal static void DetachNonBossHologramsOnExit()
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        DetachIfPresent(canvas.dollLeft);
        DetachIfPresent(canvas.dollRight);
        DetachIfPresent(canvas.dollMiddle);
    }

    private static void RefreshSingleDollForSetting(UiDoll doll)
    {
        if (doll == null) return;
        var girlDef = doll.girlDefinition;
        if (girlDef != null && girlDef.ModId() == ExternalIds.Celeste) return;

        if (RogueSaveManager.SaveData.HologramAllGirls && IsInRogueDateContext() && IsRealGirl(girlDef))
        {
            ApplyAllGirlsSettingToDoll(doll, girlDef);
        }
        else
        {
            DetachIfPresent(doll);
        }
    }

    private static void DetachIfPresent(UiDoll doll)
    {
        if (doll == null) return;
        var all = doll.GetComponents<HologramDollController>();
        for (var i = 0; i < all.Length; i++)
        {
            var existing = all[i];
            if (existing != null)
            {
                existing.Cleanup();
                Object.Destroy(existing);
            }
        }
    }

    internal static bool IsInRogueDateContext()
    {
        var state = ModInterface.GameState.CurrentState;
        return state is GameStateHolodeck || state is GameStateRogueRound || state is PuzzleStateRogueBase
            || (state is GameStatePuzzle && PuzzleStateRogueBase.ActiveInstance != null);
    }

    private static bool IsHolodeckHostContext()
    {
        var state = ModInterface.GameState.CurrentState;
        if (state is GameStateHolodeck) return true;
        if (IsInRogueDatePuzzle()) return false;
        return Game.Session?.Location?.currentLocation?.ModId() == Locations.Holodeck;
    }

    private static bool IsInRogueDatePuzzle()
    {
        var state = ModInterface.GameState.CurrentState;
        return state is PuzzleStateRogueBase || (state is GameStatePuzzle && PuzzleStateRogueBase.ActiveInstance != null);
    }

    internal static bool IsRealGirl(GirlDefinition girlDef)
        => SingleDollLayoutHelper.IsRealGirl(girlDef);
}
