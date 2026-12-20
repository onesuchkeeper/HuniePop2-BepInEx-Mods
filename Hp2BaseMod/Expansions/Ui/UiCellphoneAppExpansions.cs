using HarmonyLib;
using UnityEngine;

namespace Hp2BaseMod;

/// <summary>
/// Expansion and event patches for <see cref="UiCellphoneAppWardrobe"/>.
/// </summary>
[Expansion(typeof(UiCellphoneAppWardrobe))]
public partial class ExpandedUiCellphoneAppWardrobe
{
    internal UiDoll WardrobeDollInternal => _wardrobeDoll;

    internal UiAppFileIconSlot SelectedFileIconSlotInternal
    {
        get => _selectedFileIconSlot;
        set => _selectedFileIconSlot = value;
    }

    [HarmonyPatch(typeof(UiCellphoneAppWardrobe))]
    private static class Patch
    {
        [HarmonyPatch("Start")]
        [HarmonyPrefix]
        private static void Start_Prefix(UiCellphoneAppWardrobe __instance)
            => ModInterface.Ui.WardrobeApp.ClaimSession(__instance, h => h.Claim(__instance))?.PreStart(__instance);

        [HarmonyPatch(nameof(UiCellphoneAppWardrobe.Refresh))]
        [HarmonyPostfix]
        private static void Refresh_Postfix(UiCellphoneAppWardrobe __instance)
            => ModInterface.Ui.WardrobeApp.GetSession(__instance)?.Refresh(__instance);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiCellphoneAppWardrobe __instance)
        {
            ModInterface.Ui.WardrobeApp.ReleaseSession(__instance)?.Destroy(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiCellphoneAppNew"/>.
/// </summary>
[Expansion(typeof(UiCellphoneAppNew))]
public partial class ExpandedUiCellphoneAppNew
{
    internal UiAppFileIconSlot SelectedFileIconSlotInternal
    {
        get => _selectedFileIconSlot;
        set => _selectedFileIconSlot = value;
    }

    [HarmonyPatch(typeof(UiCellphoneAppNew))]
    private static class Patch
    {
        [HarmonyPatch("Start")]
        [HarmonyPrefix]
        private static void Start_Prefix(UiCellphoneAppNew __instance)
            => ModInterface.Ui.NewApp.ClaimSession(__instance, h => h.Claim(__instance))?.PreStart(__instance);

        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void Start_Postfix(UiCellphoneAppNew __instance)
            => ModInterface.Ui.NewApp.GetSession(__instance)?.Start(__instance);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiCellphoneAppNew __instance)
        {
            ModInterface.Ui.NewApp.ReleaseSession(__instance)?.Destroy(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiAppStyleSelectList"/>.
/// </summary>
[Expansion(typeof(UiAppStyleSelectList))]
public partial class ExpandedUiAppStyleSelectList
{
    internal PlayerFileGirl PlayerFileGirlInternal => _playerFileGirl;
    internal Vector2 OrigBgSizeInternal => _origBgSize;

    internal UiAppSelectListItem SelectedListItemInternal
    {
        get => _selectedListItem;
        set => _selectedListItem = value;
    }

    internal UiAppSelectListItem PurchaseListItemInternal
    {
        get => _purchaseListItem;
        set => _purchaseListItem = value;
    }

    [HarmonyPatch(typeof(UiAppStyleSelectList))]
    private static class Patch
    {
        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void Awake_Postfix(UiAppStyleSelectList __instance)
            => ModInterface.Ui.StyleSelectList.ClaimSession(__instance, h => h.Claim(__instance))?.Awake(__instance);

        [HarmonyPatch("Refresh")]
        [HarmonyPrefix]
        private static bool Refresh_Prefix(UiAppStyleSelectList __instance)
        {
            var args = new CancelableUiArgs<UiAppStyleSelectList>(__instance);
            ModInterface.Ui.StyleSelectList.GetSession(__instance)?.PreRefresh(args);
            return !args.Cancel;
        }

        [HarmonyPatch("OnBuyButtonPressed")]
        [HarmonyPrefix]
        private static bool OnBuyButtonPressed_Prefix(UiAppStyleSelectList __instance, ButtonBehavior buttonBehavior)
        {
            var args = new CancelableButtonArgs<UiAppStyleSelectList>(__instance, buttonBehavior);
            ModInterface.Ui.StyleSelectList.GetSession(__instance)?.PreBuyButtonPressed(args);
            return !args.Cancel;
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiAppStyleSelectList __instance)
        {
            ModInterface.Ui.StyleSelectList.ReleaseSession(__instance)?.Destroy(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiAppLevelPlate"/>.
/// </summary>
[Expansion(typeof(UiAppLevelPlate))]
public partial class ExpandedUiAppLevelPlate
{
    internal UiTooltipItem TooltipInternal => _tooltip;

    [HarmonyPatch(typeof(UiAppLevelPlate))]
    private static class Patch
    {
        [HarmonyPatch("Populate", [])]
        [HarmonyPostfix]
        private static void Populate_Postfix(UiAppLevelPlate __instance)
            => ModInterface.Ui.LevelPlate.GetOrClaimSession(__instance, h => h.Claim(__instance))?.Populate(__instance);

        [HarmonyPatch("Populate", [typeof(PlayerFileGirl)])]
        [HarmonyPostfix]
        private static void PopulateGirl_Postfix(UiAppLevelPlate __instance, PlayerFileGirl playerFileGirl)
            => ModInterface.Ui.LevelPlate.GetOrClaimSession(__instance, h => h.Claim(__instance))?.PopulateGirl(__instance, playerFileGirl);

        [HarmonyPatch(nameof(UiAppLevelPlate.ShowFavArrow))]
        [HarmonyPrefix]
        private static bool ShowFavArrow_Prefix(UiAppLevelPlate __instance, ref GirlDefinition girlDef)
        {
            var args = new LevelPlateFavArrowArgs(__instance, girlDef);
            ModInterface.Ui.LevelPlate.GetOrClaimSession(__instance, h => h.Claim(__instance))?.PreShowFavArrow(args);
            girlDef = args.GirlDef;
            return !args.Cancel;
        }

        [HarmonyPatch("OnButtonEnter")]
        [HarmonyPostfix]
        private static void OnButtonEnter_Postfix(UiAppLevelPlate __instance, ButtonBehavior buttonBehavior)
            => ModInterface.Ui.LevelPlate.GetOrClaimSession(__instance, h => h.Claim(__instance))?.ButtonEnter(__instance, buttonBehavior);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiAppLevelPlate __instance)
        {
            ModInterface.Ui.LevelPlate.ReleaseSession(__instance)?.Destroy(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiAppFavAnswer"/>.
/// </summary>
[Expansion(typeof(UiAppFavAnswer))]
public partial class ExpandedUiAppFavAnswer
{
    internal QuestionDefinition FavQuestionDefinitionInternal
    {
        get => _favQuestionDefinition;
        set => _favQuestionDefinition = value;
    }

    [HarmonyPatch(typeof(UiAppFavAnswer))]
    private static class Patch
    {
        [HarmonyPatch(nameof(UiAppFavAnswer.Populate))]
        [HarmonyPrefix]
        private static bool Populate_Prefix(
            UiAppFavAnswer __instance,
            PlayerFileGirl playerFileGirl,
            PlayerFileGirl otherFileGirl)
        {
            var handler = ModInterface.Ui.FavAnswer.ClaimSession(__instance, h => h.Claim(__instance, playerFileGirl, otherFileGirl));
            var args = new FavAnswerPopulateArgs(__instance, playerFileGirl, otherFileGirl);
            handler?.PrePopulate(args);
            return !args.Cancel;
        }

        [HarmonyPatch(nameof(UiAppFavAnswer.Populate))]
        [HarmonyPostfix]
        private static void Populate_Postfix(
            UiAppFavAnswer __instance,
            PlayerFileGirl playerFileGirl,
            PlayerFileGirl otherFileGirl)
            => ModInterface.Ui.FavAnswer.GetSession(__instance)?.Populated(__instance, playerFileGirl, otherFileGirl);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiAppFavAnswer __instance)
        {
            ModInterface.Ui.FavAnswer.ReleaseSession(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiTooltipItem"/>.
/// </summary>
[Expansion(typeof(UiTooltipItem))]
public partial class ExpandedUiTooltipItem
{
    internal CardinalDirection DirectionInternal => _direction;
    internal void InvokeResizeInternal() => Resize();

    [HarmonyPatch(typeof(UiTooltipItem))]
    private static class Patch
    {
        [HarmonyPatch("OnStart")]
        [HarmonyPostfix]
        private static void OnStart_Postfix(UiTooltipItem __instance)
            => ModInterface.Ui.TooltipItem.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);

        [HarmonyPatch("Resize")]
        [HarmonyPrefix]
        private static bool Resize_Prefix(UiTooltipItem __instance)
        {
            var args = new CancelableUiArgs<UiTooltipItem>(__instance);
            ModInterface.Ui.TooltipItem.GetSession(__instance)?.PreResize(args);
            return !args.Cancel;
        }

        [HarmonyPatch(nameof(UiTooltipItem.Populate))]
        [HarmonyPostfix]
        private static void Populate_Postfix(UiTooltipItem __instance, ItemDefinition itemDef)
        {
            if (itemDef == null) return;
            var itemExp = itemDef.GetExpansion();

            if (itemExp.IsPerishable && string.IsNullOrEmpty(__instance.costLabel.text))
            {
                __instance.costLabel.text = "Perishable";
            }
        }
    }
}
