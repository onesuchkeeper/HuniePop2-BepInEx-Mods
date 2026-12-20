using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Extension;

/// <summary>
/// Strongly typed accessor extension methods for vanilla and expanded game types,
/// replacing ad-hoc <c>AccessTools</c> reflection in downstream mods.
/// </summary>
public static class CoreAccessorExtensions
{
    /// <summary>Gets the active <see cref="PuzzleStatus"/> from a <see cref="PuzzleManager"/>.</summary>
    public static PuzzleStatus GetPuzzleStatus(this PuzzleManager manager)
        => manager?.GetExpansion().PuzzleStatusInternal;

    /// <summary>Gets the queued new-round cutscene from a <see cref="PuzzleManager"/>.</summary>
    public static CutsceneDefinition GetNewRoundCutscene(this PuzzleManager manager)
        => manager?.GetExpansion().NewRoundCutsceneInternal;

    /// <summary>Sets the queued new-round cutscene on a <see cref="PuzzleManager"/>.</summary>
    public static void SetNewRoundCutscene(this PuzzleManager manager, CutsceneDefinition cutscene)
    {
        if (manager != null)
        {
            manager.GetExpansion().NewRoundCutsceneInternal = cutscene;
        }
    }

    /// <summary>Gets the underlying <see cref="SaveData"/> from <see cref="GamePersistence"/>.</summary>
    public static SaveData GetSaveData(this GamePersistence persistence)
        => persistence?.GetExpansion().SaveDataInternal;

    /// <summary>Gets the loaded save file index from <see cref="GamePersistence"/>.</summary>
    public static int GetLoadedFileIndex(this GamePersistence persistence)
        => persistence != null ? persistence.GetExpansion().LoadedFileIndexInternal : -1;

    /// <summary>Gets the currently loaded <see cref="SaveFile"/> from <see cref="GamePersistence"/>.</summary>
    public static SaveFile GetLoadedSaveFile(this GamePersistence persistence)
    {
        if (persistence == null) return null;
        var saveData = persistence.GetSaveData();
        var index = persistence.GetLoadedFileIndex();
        return saveData?.files != null && index >= 0 && index < saveData.files.Count
            ? saveData.files[index]
            : null;
    }

    /// <summary>Gets the learned baggage item index list for a <see cref="PlayerFileGirl"/>.</summary>
    public static List<int> GetLearnedBaggage(this PlayerFileGirl fileGirl)
        => fileGirl?.GetExpansion().LearnedBaggageInternal;

    /// <summary>Gets the currently active <see cref="UiWindow"/> from a <see cref="WindowManager"/>.</summary>
    public static UiWindow GetCurrentWindow(this WindowManager manager)
        => manager?.GetExpansion().CurrentWindowInternal;

    /// <summary>Gets the cover art widget from a <see cref="UiTitleCanvas"/>.</summary>
    public static UiCoverArt GetCoverArt(this UiTitleCanvas canvas)
        => canvas?.coverArt;

    /// <summary>Gets the main theme audio link from a <see cref="UiTitleCanvas"/>.</summary>
    public static AudioLink GetMainThemeLink(this UiTitleCanvas canvas)
        => canvas?.GetExpansion().MainThemeLinkInternal;

    /// <summary>Gets the populated <see cref="PhotoDefinition"/> of a <see cref="UiPhotoSlot"/>.</summary>
    public static PhotoDefinition GetPhotoDefinition(this UiPhotoSlot slot)
        => slot?.GetExpansion().PhotoDefinitionInternal;

    /// <summary>Sets the <see cref="PhotoDefinition"/> of a <see cref="UiPhotoSlot"/>.</summary>
    public static void SetPhotoDefinition(this UiPhotoSlot slot, PhotoDefinition photoDef)
    {
        if (slot != null)
        {
            slot.GetExpansion().PhotoDefinitionInternal = photoDef;
        }
    }

    /// <summary>Gets the displayed <see cref="PhotoDefinition"/> in a <see cref="UiWindowPhotos"/>.</summary>
    public static PhotoDefinition GetBigPhotoDefinition(this UiWindowPhotos window)
        => window?.GetExpansion().BigPhotoDefinitionInternal;

    /// <summary>Sets the displayed <see cref="PhotoDefinition"/> in a <see cref="UiWindowPhotos"/>.</summary>
    public static void SetBigPhotoDefinition(this UiWindowPhotos window, PhotoDefinition photoDef)
    {
        if (window != null)
        {
            window.GetExpansion().BigPhotoDefinitionInternal = photoDef;
        }
    }

    /// <summary>Gets the current photo view mode from a <see cref="UiWindowPhotos"/>.</summary>
    public static int GetPhotoViewMode(this UiWindowPhotos window)
        => window != null ? window.GetExpansion().PhotoViewModeInternal : 0;

    /// <summary>Gets whether <see cref="UiWindowPhotos"/> is showing a single photo reveal.</summary>
    public static bool IsSinglePhoto(this UiWindowPhotos window)
        => window != null && window.GetExpansion().SinglePhotoInternal;

    /// <summary>Gets the earned photos list from a <see cref="UiWindowPhotos"/>.</summary>
    public static List<PhotoDefinition> GetEarnedPhotos(this UiWindowPhotos window)
        => window?.GetExpansion().EarnedPhotosInternal;

    /// <summary>Sets the earned photos list on a <see cref="UiWindowPhotos"/>.</summary>
    public static void SetEarnedPhotos(this UiWindowPhotos window, List<PhotoDefinition> photos)
    {
        if (window != null)
        {
            window.GetExpansion().EarnedPhotosInternal = photos;
        }
    }

    /// <summary>Gets the pending next-photos queue from a <see cref="UiWindowPhotos"/>.</summary>
    public static List<PhotoDefinition> GetNextPhotos(this UiWindowPhotos window)
        => window?.GetExpansion().NextPhotosInternal;

    /// <summary>Invokes <c>RefreshBigPhoto()</c> on a <see cref="UiWindowPhotos"/>.</summary>
    public static void RefreshBigPhoto(this UiWindowPhotos window)
        => window?.GetExpansion().InvokeRefreshBigPhotoInternal();

    /// <summary>Gets the <see cref="PlayerFile"/> associated with a <see cref="UiAppSaveFile"/> slot.</summary>
    public static PlayerFile GetPlayerFile(this UiAppSaveFile slot)
        => slot?.GetExpansion().PlayerFileInternal;

    /// <summary>Gets the <see cref="GirlDefinition"/> populated in a <see cref="UiAppHeadSlot"/>.</summary>
    public static GirlDefinition GetGirlDefinition(this UiAppHeadSlot slot)
        => slot?.GetExpansion().GirlDefinitionInternal;

    /// <summary>Gets the <see cref="PlayerFileFinderSlot"/> from a <see cref="UiAppFinderSlot"/>.</summary>
    public static PlayerFileFinderSlot GetPlayerFileFinderSlot(this UiAppFinderSlot slot)
        => slot?.GetExpansion().PlayerFileFinderSlotInternal;

    /// <summary>Gets the <see cref="PlayerFileGirlPair"/> from a <see cref="UiAppPairSlot"/>.</summary>
    public static PlayerFileGirlPair GetPlayerFileGirlPair(this UiAppPairSlot slot)
        => slot?.GetExpansion().PlayerFileGirlPairInternal;

    /// <summary>Gets the tooltip from a <see cref="UiAppPairSlot"/>.</summary>
    public static UiTooltipSimple GetTooltip(this UiAppPairSlot slot)
        => slot?.GetExpansion().TooltipInternal;

    /// <summary>Gets the <see cref="PlayerFileGirlPair"/> from a <see cref="UiAppRelationshipSlot"/>.</summary>
    public static PlayerFileGirlPair GetPlayerFileGirlPair(this UiAppRelationshipSlot slot)
        => slot?.GetExpansion().PlayerFileGirlPairInternal;

    /// <summary>Gets the daytime offset from a <see cref="UiAppRelationshipSlot"/>.</summary>
    public static int GetDaytimeOffset(this UiAppRelationshipSlot slot)
        => slot != null ? slot.GetExpansion().DaytimeOffsetInternal : 0;

    /// <summary>Gets the main girl definition from a <see cref="UiAppRelationshipSlot"/>.</summary>
    public static GirlDefinition GetMainGirlDefinition(this UiAppRelationshipSlot slot)
        => slot?.GetExpansion().MainGirlDefinitionInternal;

    /// <summary>Gets the horny animation sequence from a <see cref="UiAppRelationshipSlot"/>.</summary>
    public static Sequence GetHornySequence(this UiAppRelationshipSlot slot)
        => slot?.GetExpansion().HornySequenceInternal;

    /// <summary>Sets the horny animation sequence on a <see cref="UiAppRelationshipSlot"/>.</summary>
    public static void SetHornySequence(this UiAppRelationshipSlot slot, Sequence sequence)
    {
        if (slot != null)
        {
            slot.GetExpansion().HornySequenceInternal = sequence;
        }
    }

    /// <summary>Gets the tooltip from a <see cref="UiAppRelationshipSlot"/>.</summary>
    public static UiTooltipSimple GetTooltip(this UiAppRelationshipSlot slot)
        => slot?.GetExpansion().TooltipInternal;

    /// <summary>Gets the highlighted <see cref="UiActionBubble"/> from a <see cref="UiWindowActionBubbles"/>.</summary>
    public static UiActionBubble GetHighlightedBubble(this UiWindowActionBubbles window)
        => window?.GetExpansion().HighlightedBubbleInternal;

    /// <summary>Sets the highlighted <see cref="UiActionBubble"/> on a <see cref="UiWindowActionBubbles"/>.</summary>
    public static void SetHighlightedBubble(this UiWindowActionBubbles window, UiActionBubble bubble)
    {
        if (window != null)
        {
            window.GetExpansion().HighlightedBubbleInternal = bubble;
        }
    }

    /// <summary>Gets the tooltip from a <see cref="UiWindowActionBubbles"/>.</summary>
    public static UiTooltipSimple GetTooltip(this UiWindowActionBubbles window)
        => window?.GetExpansion().TooltipInternal;

    /// <summary>Gets the current <see cref="GirlPartSubDefinition"/> loaded in a <see cref="UiDollPart"/>.</summary>
    public static GirlPartSubDefinition GetCurrentGirlPart(this UiDollPart part)
        => part?.GetExpansion().CurrentGirlPartInternal;

    /// <summary>Gets the <see cref="CardinalDirection"/> from a <see cref="UiTooltipItem"/>.</summary>
    public static CardinalDirection GetDirection(this UiTooltipItem tooltip)
        => tooltip != null ? tooltip.GetExpansion().DirectionInternal : default;

    /// <summary>Invokes <c>Resize()</c> on a <see cref="UiTooltipItem"/>.</summary>
    public static void InvokeResize(this UiTooltipItem tooltip)
        => tooltip?.GetExpansion().InvokeResizeInternal();

    /// <summary>Gets the <see cref="QuestionDefinition"/> on a <see cref="UiAppFavAnswer"/>.</summary>
    public static QuestionDefinition GetFavQuestionDefinition(this UiAppFavAnswer answer)
        => answer?.GetExpansion().FavQuestionDefinitionInternal;

    /// <summary>Sets the <see cref="QuestionDefinition"/> on a <see cref="UiAppFavAnswer"/>.</summary>
    public static void SetFavQuestionDefinition(this UiAppFavAnswer answer, QuestionDefinition question)
    {
        if (answer != null)
        {
            answer.GetExpansion().FavQuestionDefinitionInternal = question;
        }
    }

    /// <summary>Gets the item tooltip from a <see cref="UiAppLevelPlate"/>.</summary>
    public static UiTooltipItem GetTooltip(this UiAppLevelPlate plate)
        => plate?.GetExpansion().TooltipInternal;

    /// <summary>Gets the <see cref="PlayerFileGirl"/> from a <see cref="UiAppStyleSelectList"/>.</summary>
    public static PlayerFileGirl GetPlayerFileGirl(this UiAppStyleSelectList list)
        => list?.GetExpansion().PlayerFileGirlInternal;

    /// <summary>Gets the selected list item from a <see cref="UiAppStyleSelectList"/>.</summary>
    public static UiAppSelectListItem GetSelectedListItem(this UiAppStyleSelectList list)
        => list?.GetExpansion().SelectedListItemInternal;

    /// <summary>Sets the selected list item on a <see cref="UiAppStyleSelectList"/>.</summary>
    public static void SetSelectedListItem(this UiAppStyleSelectList list, UiAppSelectListItem item)
    {
        if (list != null)
        {
            list.GetExpansion().SelectedListItemInternal = item;
        }
    }

    /// <summary>Gets the purchase candidate list item from a <see cref="UiAppStyleSelectList"/>.</summary>
    public static UiAppSelectListItem GetPurchaseListItem(this UiAppStyleSelectList list)
        => list?.GetExpansion().PurchaseListItemInternal;

    /// <summary>Sets the purchase candidate list item on a <see cref="UiAppStyleSelectList"/>.</summary>
    public static void SetPurchaseListItem(this UiAppStyleSelectList list, UiAppSelectListItem item)
    {
        if (list != null)
        {
            list.GetExpansion().PurchaseListItemInternal = item;
        }
    }

    /// <summary>Gets the original background size from a <see cref="UiAppStyleSelectList"/>.</summary>
    public static Vector2 GetOrigBgSize(this UiAppStyleSelectList list)
        => list != null ? list.GetExpansion().OrigBgSizeInternal : Vector2.zero;

    /// <summary>Gets the selected file icon slot from a <see cref="UiCellphoneAppNew"/>.</summary>
    public static UiAppFileIconSlot GetSelectedFileIconSlot(this UiCellphoneAppNew app)
        => app?.GetExpansion().SelectedFileIconSlotInternal;

    /// <summary>Sets the selected file icon slot on a <see cref="UiCellphoneAppNew"/>.</summary>
    public static void SetSelectedFileIconSlot(this UiCellphoneAppNew app, UiAppFileIconSlot slot)
    {
        if (app != null)
        {
            app.GetExpansion().SelectedFileIconSlotInternal = slot;
        }
    }

    /// <summary>Gets the wardrobe <see cref="UiDoll"/> from a <see cref="UiCellphoneAppWardrobe"/>.</summary>
    public static UiDoll GetWardrobeDoll(this UiCellphoneAppWardrobe app)
        => app?.GetExpansion().WardrobeDollInternal;

    /// <summary>Gets the selected file icon slot from a <see cref="UiCellphoneAppWardrobe"/>.</summary>
    public static UiAppFileIconSlot GetSelectedFileIconSlot(this UiCellphoneAppWardrobe app)
        => app?.GetExpansion().SelectedFileIconSlotInternal;

    /// <summary>Sets the selected file icon slot on a <see cref="UiCellphoneAppWardrobe"/>.</summary>
    public static void SetSelectedFileIconSlot(this UiCellphoneAppWardrobe app, UiAppFileIconSlot slot)
    {
        if (app != null)
        {
            app.GetExpansion().SelectedFileIconSlotInternal = slot;
        }
    }

    /// <summary>Gets the populated <see cref="GirlDefinition"/> from a <see cref="UiStatusPortrait"/>.</summary>
    public static GirlDefinition GetGirlDefinition(this UiStatusPortrait portrait)
        => portrait?.GetExpansion().GirlDefinitionInternal;

    /// <summary>Gets the hover state transitions from a <see cref="ButtonBehavior"/>.</summary>
    public static List<ButtonStateTransition> GetOverTransitions(this ButtonBehavior button)
        => button?.GetExpansion().OverTransitionsInternal;

    /// <summary>Gets the primary <see cref="Image"/> from a <see cref="ButtonBehavior"/>.</summary>
    public static Image GetImage(this ButtonBehavior button)
        => button?.GetExpansion().ImageInternal;

    /// <summary>Sets the primary <see cref="Image"/> on a <see cref="ButtonBehavior"/>.</summary>
    public static void SetImage(this ButtonBehavior button, Image image)
    {
        if (button != null)
        {
            button.GetExpansion().ImageInternal = image;
        }
    }

    /// <summary>Gets the transition definition from a <see cref="ButtonStateTransition"/>.</summary>
    public static ButtonStateTransitionDef GetTransitionDef(this ButtonStateTransition transition)
        => transition?.GetExpansion().TransitionDefInternal;

    /// <summary>Sets the transition definition on a <see cref="ButtonStateTransition"/>.</summary>
    public static void SetTransitionDef(this ButtonStateTransition transition, ButtonStateTransitionDef def)
    {
        if (transition != null)
        {
            transition.GetExpansion().TransitionDefInternal = def;
        }
    }

    /// <summary>Sets the original sprite on a <see cref="ButtonStateTransition"/>.</summary>
    public static void SetOrigSprite(this ButtonStateTransition transition, Sprite sprite)
    {
        if (transition != null)
        {
            transition.GetExpansion().OrigSpriteInternal = sprite;
        }
    }

    /// <summary>Gets the target <see cref="Image"/> from a <see cref="ButtonStateTransition"/>.</summary>
    public static Image GetImageTarget(this ButtonStateTransition transition)
        => transition?.GetExpansion().ImageTargetInternal;
}
