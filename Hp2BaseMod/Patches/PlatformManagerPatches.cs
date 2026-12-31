using System.Reflection;
using HarmonyLib;

namespace Hp2BaseMod;

/// <summary>
/// Defers platform achievement synchronization until startup data-mod loading and save
/// injection/cleaning finish, preventing <see cref="PlatformManager.Update"/> from running
/// against uncleaned or partially loaded save files during <see cref="GameStateLoading"/>.
/// </summary>
[HarmonyPatch(typeof(PlatformManager))]
internal static class PlatformManagerPatches
{
    private static readonly FieldInfo F_PLATFORM_SYNCED =
        AccessTools.Field(typeof(PlatformManager), "_platformSynced");

    [HarmonyPatch("SyncAchievements")]
    [HarmonyPrefix]
    private static bool SyncAchievements_Prefix(PlatformManager __instance)
    {
        if (ShouldDeferSyncAchievements(ModInterface.IsDataLoaded, ModInterface.GameState.CurrentState))
        {
            F_PLATFORM_SYNCED?.SetValue(__instance, false);
            return false;
        }

        return true;
    }

    internal static bool ShouldDeferSyncAchievements(bool isDataLoaded, IGameState currentState)
        => !isDataLoaded || currentState is GameStateLoading;
}
