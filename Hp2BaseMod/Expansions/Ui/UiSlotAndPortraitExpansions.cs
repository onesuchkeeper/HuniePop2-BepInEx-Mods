using HarmonyLib;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod;

/// <summary>
/// Expansion and handler dispatch for <see cref="UiAppPairSlot"/>, including
/// <see cref="IGirlPairUiProvider"/> customization and <see cref="PairSlotUiHandler"/> sessions.
/// </summary>
[Expansion(typeof(UiAppPairSlot))]
public partial class ExpandedUiAppPairSlot
{
    private IGirlPairUiProvider _activeUiProvider;

    internal PlayerFileGirlPair PlayerFileGirlPairInternal => _playerFileGirlPair;
    internal UiTooltipSimple TooltipInternal => _tooltip;
    internal bool GirlsFlippedInternal => _girlsFlipped;

    [HarmonyPatch(typeof(UiAppPairSlot))]
    private static class Patch
    {
        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void Start_Postfix(UiAppPairSlot __instance)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.girlHeadOne);
                SpriteUtility.ConfigureModdedImage(__instance.girlHeadTwo);
                SpriteUtility.ConfigureModdedImage(__instance.relationshipIcon);
            }

            ModInterface.Ui.PairSlot.ClaimSession(__instance, h => h.Claim(__instance))?.Start(__instance);
        }

        [HarmonyPatch(nameof(UiAppPairSlot.Populate))]
        [HarmonyPrefix]
        private static void Populate_Prefix(UiAppPairSlot __instance)
        {
            var expansion = Get(__instance);
            if (expansion._activeUiProvider != null)
            {
                expansion._activeUiProvider.ResetPairSlot(__instance);
                expansion._activeUiProvider = null;
            }
        }

        [HarmonyPatch(nameof(UiAppPairSlot.Refresh))]
        [HarmonyPrefix]
        private static bool Refresh_Prefix(UiAppPairSlot __instance)
        {
            var expansion = Get(__instance);
            if (expansion._activeUiProvider != null)
            {
                expansion._activeUiProvider.ResetPairSlot(__instance);
                expansion._activeUiProvider = null;
            }

            var pairFile = expansion._playerFileGirlPair;
            var pairDef = pairFile?.girlPairDefinition;
            var provider = pairDef?.GetExpansion()?.UiProvider;

            if (provider != null)
            {
                expansion._activeUiProvider = provider;
                if (provider.RefreshPairSlot(__instance, pairFile))
                {
                    return false;
                }
            }

            return true;
        }

        [HarmonyPatch(nameof(UiAppPairSlot.Refresh))]
        [HarmonyPostfix]
        private static void Refresh_Postfix(UiAppPairSlot __instance)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.girlHeadOne);
                SpriteUtility.ConfigureModdedImage(__instance.girlHeadTwo);
                SpriteUtility.ConfigureModdedImage(__instance.relationshipIcon);
            }

            ModInterface.Ui.PairSlot.GetSession(__instance)?.Refresh(__instance);
        }

        [HarmonyPatch(nameof(UiAppPairSlot.ShowTooltip))]
        [HarmonyPrefix]
        private static bool ShowTooltip_Prefix(UiAppPairSlot __instance)
        {
            var expansion = Get(__instance);
            var pairFile = expansion._playerFileGirlPair;
            if (pairFile == null) return true;

            var pairDef = pairFile.girlPairDefinition;
            var provider = pairDef?.GetExpansion()?.UiProvider;
            if (provider != null && provider.ShowPairSlotTooltip(__instance, pairFile))
            {
                return false;
            }

            if (pairDef != null && (pairDef.girlDefinitionOne == null || pairDef.girlDefinitionTwo == null || pairDef.GetExpansion().GetGirls().Count != 2))
            {
                var names = pairDef.GetExpansion().GetNames(expansion._girlsFlipped);
                var text = string.IsNullOrEmpty(names)
                    ? pairFile.relationshipType.ToString()
                    : $"{names}:\n{pairFile.relationshipType}";

                expansion._tooltip?.Populate(text, 0, 1f, 1920f);
                expansion._tooltip?.Show(Vector2.up * 60f, false);
                return false;
            }

            return true;
        }

        [HarmonyPatch(nameof(UiAppPairSlot.ShowTooltip))]
        [HarmonyPostfix]
        private static void ShowTooltip_Postfix(UiAppPairSlot __instance)
            => ModInterface.Ui.PairSlot.GetSession(__instance)?.ShowTooltip(__instance);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiAppPairSlot __instance)
        {
            ModInterface.Ui.PairSlot.ReleaseSession(__instance)?.Destroy(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiAppSaveFile"/>.
/// </summary>
[Expansion(typeof(UiAppSaveFile))]
public partial class ExpandedUiAppSaveFile
{
    internal PlayerFile PlayerFileInternal => _playerFile;

    [HarmonyPatch(typeof(UiAppSaveFile))]
    private static class Patch
    {
        [HarmonyPatch(nameof(UiAppSaveFile.Refresh))]
        [HarmonyPostfix]
        private static void Refresh_Postfix(UiAppSaveFile __instance)
        {
            var expansion = Get(__instance);
            var pairDef = expansion._playerFile?.girlPairDefinition;
            var provider = pairDef?.GetExpansion()?.UiProvider;
            provider?.RefreshSaveFileSlot(__instance, expansion._playerFile);

            ModInterface.Ui.SaveFileSlot.ClaimSession(__instance, h => h.Claim(__instance))?.Refresh(__instance);
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiAppSaveFile __instance)
        {
            ModInterface.Ui.SaveFileSlot.ReleaseSession(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion for <see cref="UiAppHeadSlot"/> exposing the populated <see cref="GirlDefinition"/>.
/// </summary>
[Expansion(typeof(UiAppHeadSlot))]
public partial class ExpandedUiAppHeadSlot
{
    internal GirlDefinition GirlDefinitionInternal => _girlDefinition;
    internal UiTooltipSimple TooltipInternal => _tooltip;

    [HarmonyPatch(typeof(UiAppHeadSlot))]
    private static class Patch
    {
        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiAppHeadSlot __instance)
            => Destroy(__instance);
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiStatusPortrait"/>.
/// </summary>
[Expansion(typeof(UiStatusPortrait))]
public partial class ExpandedUiStatusPortrait
{
    internal GirlDefinition GirlDefinitionInternal => _girlDefinition;

    [HarmonyPatch(typeof(UiStatusPortrait))]
    private static class Patch
    {
        [HarmonyPatch(nameof(UiStatusPortrait.Populate))]
        [HarmonyPrefix]
        private static bool Populate_Prefix(
            UiStatusPortrait __instance,
            ref GirlDefinition girlDef,
            ref bool showTraitIcons)
        {
            var targetGirl = girlDef;
            var showTraits = showTraitIcons;
            var handler = ModInterface.Ui.StatusPortrait.ClaimSession(__instance, h => h.Claim(__instance, targetGirl, showTraits));
            var args = new StatusPortraitPopulateArgs(__instance, girlDef, showTraitIcons);
            handler?.PrePopulate(args);
            girlDef = args.GirlDef;
            showTraitIcons = args.ShowTraitIcons;
            return !args.Cancel;
        }

        [HarmonyPatch(nameof(UiStatusPortrait.Populate))]
        [HarmonyPostfix]
        private static void Populate_Postfix(UiStatusPortrait __instance)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.portraitImage);
            }

            ModInterface.Ui.StatusPortrait.GetSession(__instance)?.Populate(__instance);
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiStatusPortrait __instance)
        {
            ModInterface.Ui.StatusPortrait.ReleaseSession(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiPhotoSlot"/>.
/// </summary>
[Expansion(typeof(UiPhotoSlot))]
public partial class ExpandedUiPhotoSlot
{
    internal PhotoDefinition PhotoDefinitionInternal
    {
        get => _photoDefinition;
        set => _photoDefinition = value;
    }

    [HarmonyPatch(typeof(UiPhotoSlot))]
    private static class Patch
    {
        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void Awake_Postfix(UiPhotoSlot __instance)
            => ModInterface.Ui.PhotoSlot.ClaimSession(__instance, h => h.Claim(__instance))?.Awake(__instance);

        [HarmonyPatch(nameof(UiPhotoSlot.Refresh))]
        [HarmonyPostfix]
        private static void Refresh_Postfix(UiPhotoSlot __instance, int thumbnailIndex)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.thumbnailImage);
            }

            ModInterface.Ui.PhotoSlot.GetOrClaimSession(__instance, h => h.Claim(__instance))?.Refresh(__instance, thumbnailIndex);
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiPhotoSlot __instance)
        {
            ModInterface.Ui.PhotoSlot.ReleaseSession(__instance);
            Destroy(__instance);
        }
    }
}

/// <summary>
/// Expansion and event patches for <see cref="UiDollPart"/>.
/// </summary>
[Expansion(typeof(UiDollPart))]
public partial class ExpandedUiDollPart
{
    internal GirlPartSubDefinition CurrentGirlPartInternal => _currentGirlPart;

    [HarmonyPatch(typeof(UiDollPart))]
    private static class Patch
    {
        [HarmonyPatch(nameof(UiDollPart.LoadPart))]
        [HarmonyPostfix]
        private static void LoadPart_Postfix(
            UiDollPart __instance,
            GirlPartSubDefinition girlPart,
            float durationOverride)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.image);
                SpriteUtility.ConfigureModdedImage(__instance.backImage);
                SpriteUtility.ConfigureModdedImage(__instance.frontImage);
                SpriteUtility.ConfigureModdedImage(__instance.innerImage);
            }

            ModInterface.Ui.DollPart
                .ClaimSession(__instance, h => h.Claim(__instance, girlPart, durationOverride))
                ?.LoadPart(__instance, girlPart, durationOverride);
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiDollPart __instance)
        {
            ModInterface.Ui.DollPart.ReleaseSession(__instance);
            Destroy(__instance);
        }
    }
}
