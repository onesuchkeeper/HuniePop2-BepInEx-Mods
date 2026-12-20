using HarmonyLib;

namespace Hp2BaseMod;

/// <summary>
/// Expanded wrapper for <see cref="UiTitleCanvas"/> exposing private state and title lifecycle events.
/// </summary>
[Expansion(typeof(UiTitleCanvas))]
public partial class ExpandedUiTitleCanvas
{
    internal AudioLink MainThemeLinkInternal
    {
        get => _linkMainTheme;
        set => _linkMainTheme = value;
    }

    [HarmonyPatch(typeof(UiTitleCanvas))]
    private static class Patch
    {
        [HarmonyPatch("Start")]
        [HarmonyPrefix]
        private static void Start_Prefix(UiTitleCanvas __instance)
            => ModInterface.Events.NotifyPreTitleCanvasStart(__instance);

        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void Start_Postfix(UiTitleCanvas __instance)
            => ModInterface.Events.NotifyTitleCanvasReady(__instance);

        [HarmonyPatch("OnInitialAnimationComplete")]
        [HarmonyPrefix]
        private static void OnInitialAnimationComplete_Prefix(UiTitleCanvas __instance)
            => ModInterface.Events.NotifyTitleInitialAnimationComplete(__instance);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiTitleCanvas __instance)
        {
            ModInterface.Events.NotifyTitleCanvasDestroyed(__instance);
            Destroy(__instance);
        }
    }
}
