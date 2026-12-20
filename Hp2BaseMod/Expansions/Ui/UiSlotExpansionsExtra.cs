using System.Collections.Generic;
using HarmonyLib;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod;

/// <summary>
/// Expansion for <see cref="UiWindowPhotos"/> exposing internal fields/methods and lifecycle events.
/// </summary>
[Expansion(typeof(UiWindowPhotos))]
public partial class ExpandedUiWindowPhotos
{
    internal PhotoDefinition BigPhotoDefinitionInternal
    {
        get => _bigPhotoDefinition;
        set => _bigPhotoDefinition = value;
    }

    internal int PhotoViewModeInternal => _photoViewMode;
    internal bool SinglePhotoInternal => _singlePhoto;

    internal List<PhotoDefinition> EarnedPhotosInternal
    {
        get => _earnedPhotos;
        set => _earnedPhotos = value;
    }

    internal List<PhotoDefinition> NextPhotosInternal => _nextPhotos;

    internal void InvokeRefreshBigPhotoInternal() => RefreshBigPhoto();

    private static PhotosWindowUiHandler EnsureHandler(UiWindowPhotos window)
        => ModInterface.Ui.PhotosWindow.GetOrClaimSession(window, h => h.Claim(window));

    [HarmonyPatch(typeof(UiWindowPhotos))]
    private static class EventPatch
    {
        [HarmonyPatch(nameof(UiWindowPhotos.Init))]
        [HarmonyPostfix]
        private static void Init_Postfix(UiWindowPhotos __instance)
            => EnsureHandler(__instance)?.Init(__instance);

        [HarmonyPatch("Refresh")]
        [HarmonyPrefix]
        private static bool Refresh_Prefix(UiWindowPhotos __instance)
        {
            var args = new CancelableUiArgs<UiWindowPhotos>(__instance);
            EnsureHandler(__instance)?.PreRefresh(args);
            return !args.Cancel;
        }

        [HarmonyPatch("Refresh")]
        [HarmonyPostfix]
        private static void Refresh_Postfix(UiWindowPhotos __instance, bool initial)
            => EnsureHandler(__instance)?.Refresh(__instance, initial);

        [HarmonyPatch(nameof(UiWindowPhotos.Show), [typeof(DG.Tweening.Sequence)])]
        [HarmonyPostfix]
        private static void Show_Postfix(UiWindowPhotos __instance, DG.Tweening.Sequence sequence)
            => EnsureHandler(__instance)?.Show(__instance, sequence);

        [HarmonyPatch(nameof(UiWindowPhotos.Hide), [typeof(DG.Tweening.Sequence)])]
        [HarmonyPostfix]
        private static void Hide_Postfix(UiWindowPhotos __instance, DG.Tweening.Sequence sequence)
            => EnsureHandler(__instance)?.Hide(__instance, sequence);

        [HarmonyPatch(nameof(UiWindowPhotos.OnHidden))]
        [HarmonyPostfix]
        private static void OnHidden_Postfix(UiWindowPhotos __instance)
        {
            ModInterface.Ui.PhotosWindow.ReleaseSession(__instance)?.OnHidden(__instance);
            Destroy(__instance);
        }

        [HarmonyPatch("RefreshBigPhoto")]
        [HarmonyPostfix]
        private static void RefreshBigPhoto_Postfix(UiWindowPhotos __instance)
        {
            if (ModInterface.State.UseSpriteMeshForModdedImages)
            {
                SpriteUtility.ConfigureModdedImage(__instance.bigPhoto);
                SpriteUtility.ConfigureModdedImage(__instance.bigPhotoImage);
            }

            EnsureHandler(__instance)?.RefreshBigPhoto(__instance);
        }

        [HarmonyPatch("OnCloseButtonPressed")]
        [HarmonyPostfix]
        private static void OnCloseButtonPressed_Postfix(UiWindowPhotos __instance)
            => EnsureHandler(__instance)?.ClosePressed(__instance);

        [HarmonyPatch("GetDefaultPhotoViewMode")]
        [HarmonyPostfix]
        private static void GetDefaultPhotoViewMode_Postfix(UiWindowPhotos __instance, ref int __result)
        {
            var args = new PhotosDefaultViewModeArgs(__instance, __result);
            EnsureHandler(__instance)?.GetDefaultViewMode(args);
            __result = args.ViewMode;
        }
    }
}

/// <summary>
/// Expansion for <see cref="UiAppFinderSlot"/> exposing internal slot data and provider tracking.
/// </summary>
[Expansion(typeof(UiAppFinderSlot))]
public partial class ExpandedUiAppFinderSlot
{
    internal IGirlPairUiProvider ActiveUiProvider { get; set; }
    internal PlayerFileFinderSlot PlayerFileFinderSlotInternal => _playerFileFinderSlot;

    [HarmonyPatch(typeof(UiAppFinderSlot), "OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiAppFinderSlot __instance)
    {
        ModInterface.Ui.FinderSlot.ReleaseSession(__instance);
        Destroy(__instance);
    }
}

/// <summary>
/// Expansion for <see cref="UiAppRelationshipSlot"/> exposing internal state and provider tracking.
/// </summary>
[Expansion(typeof(UiAppRelationshipSlot))]
public partial class ExpandedUiAppRelationshipSlot
{
    internal IGirlPairUiProvider ActiveUiProvider { get; set; }
    internal PlayerFileGirlPair PlayerFileGirlPairInternal => _playerFileGirlPair;
    internal int DaytimeOffsetInternal => _daytimeOffset;
    internal GirlDefinition MainGirlDefinitionInternal => _mainGirlDefinition;
    internal UiTooltipSimple TooltipInternal => _tooltip;

    internal DG.Tweening.Sequence HornySequenceInternal
    {
        get => _hornySequence;
        set => _hornySequence = value;
    }

    [HarmonyPatch(typeof(UiAppRelationshipSlot), "OnDestroy")]
    [HarmonyPostfix]
    private static void OnDestroy_Postfix(UiAppRelationshipSlot __instance)
    {
        ModInterface.Ui.RelationshipSlot.ReleaseSession(__instance);
        Destroy(__instance);
    }
}

/// <summary>
/// Expansion for <see cref="UiWindowActionBubbles"/> exposing highlighted bubble and tooltip.
/// </summary>
[Expansion(typeof(UiWindowActionBubbles))]
public partial class ExpandedUiWindowActionBubbles
{
    internal UiTooltipSimple TooltipInternal => _tooltip;

    internal UiActionBubble HighlightedBubbleInternal
    {
        get => _highlightedBubble;
        set => _highlightedBubble = value;
    }
}
