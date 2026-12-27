using System.Reflection;
using HarmonyLib;

namespace Hp2BaseMod;

/// <summary>
/// Expanded wrapper for <see cref="UiTitleCanvas"/> exposing private state and title lifecycle events.
/// </summary>
[Expansion(typeof(UiTitleCanvas))]
public partial class ExpandedUiTitleCanvas
{
    private static readonly MethodInfo M_TITLE_START = AccessTools.Method(typeof(UiTitleCanvas), "Start");

    internal AudioLink MainThemeLinkInternal
    {
        get => _linkMainTheme;
        set => _linkMainTheme = value;
    }

    internal static void ResumeTitleCanvasStart(UiTitleCanvas titleCanvas)
    {
        if (titleCanvas == null)
        {
            return;
        }

        if (titleCanvas.coverArt != null)
        {
            titleCanvas.coverArt.gameObject.SetActive(true);
        }

        if (titleCanvas.openCellphoneButton != null)
        {
            titleCanvas.openCellphoneButton.gameObject.SetActive(true);
        }

        if (titleCanvas.cellphone != null)
        {
            titleCanvas.cellphone.gameObject.SetActive(true);
        }

        M_TITLE_START.Invoke(titleCanvas, null);
    }

    [HarmonyPatch(typeof(UiCanvas), "Awake")]
    private static class UiCanvasAwakePatch
    {
        [HarmonyPostfix]
        private static void Awake_Postfix(UiCanvas __instance)
        {
            if (__instance is UiTitleCanvas titleCanvas
                && titleCanvas.titleCanvas
                && !ModInterface.IsDataLoaded)
            {
                if (titleCanvas.overlayCanvasGroup != null)
                {
                    titleCanvas.overlayCanvasGroup.alpha = 1f;
                    titleCanvas.overlayCanvasGroup.blocksRaycasts = true;
                }

                titleCanvas.canvasLocked = true;

                if (titleCanvas.coverArt != null)
                {
                    titleCanvas.coverArt.gameObject.SetActive(false);
                }

                if (titleCanvas.openCellphoneButton != null)
                {
                    titleCanvas.openCellphoneButton.gameObject.SetActive(false);
                }

                if (titleCanvas.cellphone != null)
                {
                    titleCanvas.cellphone.gameObject.SetActive(false);
                }
            }
        }
    }

    [HarmonyPatch(typeof(UiTitleCanvas))]
    private static class Patch
    {
        [HarmonyPatch("Start")]
        [HarmonyPrefix]
        private static bool Start_Prefix(UiTitleCanvas __instance)
        {
            if (__instance.titleCanvas && !ModInterface.IsDataLoaded)
            {
                if (ModInterface.GameState.CurrentState is not GameStateLoading loadingState)
                {
                    ModInterface.GameState.ChangeState(new GameStateLoading.Payload());
                    loadingState = ModInterface.GameState.CurrentState as GameStateLoading;
                }

                loadingState?.BeginLoading(__instance);
                return false;
            }

            ModInterface.Events.NotifyPreTitleCanvasStart(__instance);
            return true;
        }

        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void Start_Postfix(UiTitleCanvas __instance)
        {
            if (__instance.titleCanvas && !ModInterface.IsDataLoaded)
            {
                return;
            }

            ModInterface.Events.NotifyTitleCanvasReady(__instance);
        }

        [HarmonyPatch("OnInitialAnimationComplete")]
        [HarmonyPrefix]
        private static void OnInitialAnimationComplete_Prefix(UiTitleCanvas __instance)
            => ModInterface.Events.NotifyTitleInitialAnimationComplete(__instance);

        [HarmonyPatch("OnInitialAnimationComplete")]
        [HarmonyPostfix]
        private static void OnInitialAnimationComplete_Postfix()
            => ModInterface.NotifyTitleInitialAnimationComplete();

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiTitleCanvas __instance)
        {
            ModInterface.Events.NotifyTitleCanvasDestroyed(__instance);
            Destroy(__instance);
        }
    }
}
