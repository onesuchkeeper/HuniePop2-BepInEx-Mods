using HarmonyLib;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod;

[HarmonyPatch(typeof(UiCellphoneAppCredits))]
internal static class UiCellphoneAppCreditsPatch
{
    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiCellphoneAppCredits __instance)
        => ModInterface.Ui.CreditsApp.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);

    [HarmonyPatch("Update")]
    [HarmonyPostfix]
    private static void Update_Postfix(UiCellphoneAppCredits __instance)
        => ModInterface.Ui.CreditsApp.GetSession(__instance)?.Update(__instance);

    [HarmonyPatch(nameof(UiCellphoneAppCredits.Refresh))]
    [HarmonyPostfix]
    private static void Refresh_Postfix(UiCellphoneAppCredits __instance)
        => ModInterface.Ui.CreditsApp.GetSession(__instance)?.Refresh(__instance);

    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiCellphoneAppCredits __instance)
        => ModInterface.Ui.CreditsApp.ReleaseSession(__instance)?.Destroy(__instance);
}

[HarmonyPatch(typeof(UiCellphoneAppGirls))]
internal static class UiCellphoneAppGirlsPatch
{
    [HarmonyPatch("Start")]
    [HarmonyPrefix]
    private static void Start_Prefix(UiCellphoneAppGirls __instance)
        => ModInterface.Ui.GirlsApp.ClaimSession(__instance, h => h.Claim(__instance))?.PreStart(__instance);

    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiCellphoneAppGirls __instance)
        => ModInterface.Ui.GirlsApp.GetSession(__instance)?.Start(__instance);

    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiCellphoneAppGirls __instance)
        => ModInterface.Ui.GirlsApp.ReleaseSession(__instance)?.Destroy(__instance);
}

[HarmonyPatch(typeof(UiCellphoneAppPairs))]
internal static class UiCellphoneAppPairsPatch
{
    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiCellphoneAppPairs __instance)
        => ModInterface.Ui.PairsApp.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);

    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiCellphoneAppPairs __instance)
        => ModInterface.Ui.PairsApp.ReleaseSession(__instance)?.Destroy(__instance);
}

[HarmonyPatch(typeof(UiCellphoneAppProfile))]
internal static class UiCellphoneAppProfilePatch
{
    [HarmonyPatch("Start")]
    [HarmonyPrefix]
    private static void Start_Prefix(UiCellphoneAppProfile __instance)
        => ModInterface.Ui.ProfileApp.ClaimSession(__instance, h => h.Claim(__instance))?.PreStart(__instance);

    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiCellphoneAppProfile __instance)
        => ModInterface.Ui.ProfileApp.GetSession(__instance)?.Start(__instance);

    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiCellphoneAppProfile __instance)
        => ModInterface.Ui.ProfileApp.ReleaseSession(__instance)?.Destroy(__instance);
}

[HarmonyPatch(typeof(UiAppLevelMeter))]
internal static class UiAppLevelMeterPatch
{
    [HarmonyPatch(nameof(UiAppLevelMeter.Populate))]
    [HarmonyPostfix]
    private static void Populate_Postfix(UiAppLevelMeter __instance)
        => ModInterface.Ui.LevelMeter.GetOrClaimSession(__instance, h => h.Claim(__instance))?.Populate(__instance);

    [HarmonyPatch("OnTooltipPreShow")]
    [HarmonyPostfix]
    private static void OnTooltipPreShow_Postfix(UiAppLevelMeter __instance)
        => ModInterface.Ui.LevelMeter.GetOrClaimSession(__instance, h => h.Claim(__instance))?.TooltipPreShow(__instance);

    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiAppLevelMeter __instance)
        => ModInterface.Ui.LevelMeter.ReleaseSession(__instance)?.Destroy(__instance);
}

[HarmonyPatch(typeof(UiGirlSlot))]
internal static class UiGirlSlotPatch
{
    [HarmonyPatch(nameof(UiGirlSlot.Populate))]
    [HarmonyPostfix]
    private static void Populate_Postfix(UiGirlSlot __instance)
    {
        if (ModInterface.State.UseSpriteMeshForModdedImages)
        {
            SpriteUtility.ConfigureModdedImage(__instance.portraitImage);
        }

        ModInterface.Ui.GirlSlot.ClaimSession(__instance, h => h.Claim(__instance))?.Populated(__instance);
    }

    [HarmonyPatch("OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiGirlSlot __instance)
        => ModInterface.Ui.GirlSlot.ReleaseSession(__instance);
}

[HarmonyPatch(typeof(UiPuzzleDateGiftsContainer))]
internal static class UiPuzzleDateGiftsContainerPatch
{
    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiPuzzleDateGiftsContainer __instance)
        => ModInterface.Ui.PuzzleDateGiftsContainer.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);
}

[HarmonyPatch(typeof(UiWindowItemNotifier))]
internal static class UiWindowItemNotifierPatch
{
    [HarmonyPatch(nameof(UiWindowItemNotifier.Init))]
    [HarmonyPostfix]
    private static void Init_Postfix(UiWindowItemNotifier __instance)
    {
        if (ModInterface.State.UseSpriteMeshForModdedImages)
        {
            SpriteUtility.ConfigureModdedImage(__instance.itemIcon);
        }

        ModInterface.Ui.ItemNotifier.ClaimSession(__instance, h => h.Claim(__instance))?.Init(__instance);
    }
}

[HarmonyPatch(typeof(CursorBehavior))]
internal static class CursorBehaviorPatch
{
    [HarmonyPatch("Awake")]
    [HarmonyPostfix]
    private static void Awake_Postfix(CursorBehavior __instance)
    {
        if (ModInterface.State.UseSpriteMeshForModdedImages)
        {
            SpriteUtility.ConfigureModdedImage(__instance.image);
        }

        ModInterface.Ui.Cursor.ClaimSession(__instance, h => h.Claim(__instance))?.Awake(__instance);
    }
}

[HarmonyPatch(typeof(UiBackgroundArt))]
internal static class UiBackgroundArtPatch
{
    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiBackgroundArt __instance)
    {
        if (ModInterface.State.UseSpriteMeshForModdedImages)
        {
            SpriteUtility.ConfigureModdedImage(__instance.image);
        }

        ModInterface.Ui.BackgroundArt.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);
    }

    [HarmonyPatch(nameof(UiBackgroundArt.Refresh))]
    [HarmonyPostfix]
    private static void Refresh_Postfix(UiBackgroundArt __instance)
    {
        if (ModInterface.State.UseSpriteMeshForModdedImages)
        {
            SpriteUtility.ConfigureModdedImage(__instance.image);
        }

        ModInterface.Ui.BackgroundArt.GetOrClaimSession(__instance, h => h.Claim(__instance))?.Refresh(__instance);
    }
}

[HarmonyPatch(typeof(UiBackgroundBlur))]
internal static class UiBackgroundBlurPatch
{
    [HarmonyPatch("Start")]
    [HarmonyPostfix]
    private static void Start_Postfix(UiBackgroundBlur __instance)
    {
        if (ModInterface.State.UseSpriteMeshForModdedImages)
        {
            SpriteUtility.ConfigureModdedImage(__instance.image);
        }

        ModInterface.Ui.BackgroundBlur.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);
    }
}
