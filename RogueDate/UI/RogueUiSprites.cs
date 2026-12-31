using Hp2BaseMod;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Resolves exact sprite assets from HuniePop 2's loaded UI prefabs/atlas and
/// Rogue Date's AssetBundle (<c>roguedate_assetbundle</c>) so HUDs, slots,
/// action bubbles, cellphone panels, and tooltips match the base game 1:1.
/// </summary>
internal static class RogueUiSprites
{

    public static Sprite GetHeaderSlot() => FindSprite("ui_app_header_slot");
    public static Sprite GetHeaderRound() => Game.Session?.gameCanvas?.header?.GetComponentInChildren<UiCellphoneAppHeader>(true)?.roundIconSprite ?? FindSprite("ui_app_header_icon_round");
    public static Sprite GetHeaderWings() => FindFromHeader("wingRoller") ?? FindSprite("ui_app_header_icon_wings");

    // In-date Moves counter uses the Joy token sprite
    public static Sprite GetHeaderMoves() => FindSprite("token_joy")
        ?? FindSprite("inline_icon_token_joy");

    public static Sprite GetHeaderReserve() => FindSprite("ui_rogue_header_icon_reserve")
        ?? FindSprite("ui_app_header_icon_time");

    public static Sprite GetHeaderGoal() => FindSprite("ui_rogue_header_icon_goal")
        ?? FindSprite("ui_app_pair_icon_passion")
        ?? FindSprite("ui_app_header_icon_alpha");

    public static Sprite GetHeaderAffection(PuzzleAffectionType affectionType)
    {
        return affectionType switch
        {
            PuzzleAffectionType.TALENT => FindFromHeader("talentRoller") ?? FindSprite("ui_app_header_icon_talent"),
            PuzzleAffectionType.FLIRTATION => FindFromHeader("flirtationRoller") ?? FindSprite("ui_app_header_icon_flirtation"),
            PuzzleAffectionType.ROMANCE => FindFromHeader("romanceRoller") ?? FindSprite("ui_app_header_icon_romance"),
            PuzzleAffectionType.SEXUALITY => FindFromHeader("sexualityRoller") ?? FindSprite("ui_app_header_icon_sexuality"),
            _ => FindSprite("ui_app_header_icon_talent")
        };
    }

    public static Sprite GetPuzzleItemSlot()
    {
        var giftSlots = Game.Session?.Puzzle?.puzzleGrid?.dateGiftsContainer?.slotsLeft;
        if (giftSlots != null && giftSlots.Length > 0 && giftSlots[0]?.itemSlot?.slotBgCanvasGroup != null)
        {
            var img = giftSlots[0].itemSlot.slotBgCanvasGroup.GetComponentInChildren<Image>(true);
            if (img?.sprite != null)
            {
                return img.sprite;
            }
        }
        return FindSprite("ui_puzzle_item_slot");
    }

    public static Sprite GetPuzzleItemSlotOver() => FindSprite("ui_puzzle_item_slot_over");

    public static Sprite GetPhoneBorder() => FindSprite("ui_phone_border");
    public static Sprite GetPhoneBackground() => FindSprite("ui_phone_background") ?? FindSprite("ui_phone_app_bg_sliced");
    public static Sprite GetPhoneAppBgSliced() => FindSprite("ui_phone_app_bg_sliced");
    public static Sprite GetPhoneBlack() => FindSprite("ui_phone_black");
    public static Sprite GetPhoneCheckboard() => FindSprite("ui_phone_checkboard");
    public static Sprite GetPhoneScanlines() => FindSprite("ui_phone_scanlines");
    public static Sprite GetPhoneShadow() => FindSprite("ui_phone_shadow");
    public static Sprite GetPhoneFlasher() => FindSprite("ui_phone_flasher");

    public static Sprite GetHubPhoneButton(string key) => FindSprite($"ui_hub_phone_button_{key}");
    public static Sprite GetHubStatsButton() => FindSprite("ui_hub_phone_button_stats") ?? FindSprite("ui_hub_phone_button_pairs");
    public static Sprite GetHubStatsIcon() => FindSprite("ui_action_stats_icon");
    public static Sprite GetStatusMovesBox() => FindSprite("ui_app_status_moves");

    public static Sprite GetPhoneItemSlot() => FindSprite("ui_phone_item_slot");
    public static Sprite GetPhoneItemSlotOver() => FindSprite("ui_phone_item_slot_over");
    public static Sprite GetPhoneItemSlotSmall() => FindSprite("ui_phone_item_slot_small");
    public static Sprite GetPhoneOpenButton() => FindSprite("ui_phone_open_button");
    public static Sprite GetPhoneOpenButtonOver() => FindSprite("ui_phone_open_button_over");

    public static Sprite GetStoreBackground() => null;// FindSprite("ui_app_store_background");
    public static Sprite GetStoreSectionBg() => FindSprite("ui_app_store_section_bg");
    public static Sprite GetStoreTitleIcon(PuzzleAffectionType affectionType) => affectionType switch
    {
        PuzzleAffectionType.TALENT => FindSprite("ui_app_store_title_icon_talent"),
        PuzzleAffectionType.FLIRTATION => FindSprite("ui_app_store_title_icon_flirtation"),
        PuzzleAffectionType.ROMANCE => FindSprite("ui_app_store_title_icon_romance"),
        PuzzleAffectionType.SEXUALITY => FindSprite("ui_app_store_title_icon_sexuality"),
        _ => FindSprite("ui_app_store_title_icon_talent")
    };
    public static Sprite GetGirlsSlot() => FindSprite("ui_app_girls_slot");
    public static Sprite GetGirlsSlotOver() => FindSprite("ui_app_girls_slot_over");
    public static Sprite GetGirlsBar() => FindSprite("ui_app_girls_bar");
    public static Sprite GetGirlsBarOver() => FindSprite("ui_app_girls_bar_over");

    public static Sprite GetFinderHeadSlot() => FindSprite("ui_app_finder_head_slot");
    public static Sprite GetFinderHeadSlotOver() => FindSprite("ui_app_finder_head_slot_over");
    public static Sprite GetFinderRelationshipSlot() => FindSprite("ui_app_finder_relationship_slot");

    public static Sprite GetPairsBg() => FindSprite("ui_app_pairs_pair_bg");
    public static Sprite GetPairsBgOver() => FindSprite("ui_app_pairs_pair_bg_over");
    public static Sprite GetPairAppBg() => FindSprite("ui_app_pair_background2");
    public static Sprite GetPairStatPlate(PuzzleAffectionType affectionType) => affectionType switch
    {
        PuzzleAffectionType.TALENT => FindSprite("ui_app_pair_talent"),
        PuzzleAffectionType.FLIRTATION => FindSprite("ui_app_pair_flirtation"),
        PuzzleAffectionType.ROMANCE => FindSprite("ui_app_pair_romance"),
        PuzzleAffectionType.SEXUALITY => FindSprite("ui_app_pair_sexuality"),
        _ => FindSprite("ui_app_pair_talent")
    };
    public static Sprite GetPairStatIcon(PuzzleAffectionType affectionType) => affectionType switch
    {
        PuzzleAffectionType.TALENT => FindSprite("ui_app_pair_icon_talent"),
        PuzzleAffectionType.FLIRTATION => FindSprite("ui_app_pair_icon_flirtation"),
        PuzzleAffectionType.ROMANCE => FindSprite("ui_app_pair_icon_romance"),
        PuzzleAffectionType.SEXUALITY => FindSprite("ui_app_pair_icon_sexuality"),
        _ => FindSprite("ui_app_pair_icon_talent")
    };

    public static Sprite GetProfileBackground() => FindSprite("ui_app_profile_background");
    public static Sprite GetProfileLine() => FindSprite("ui_app_profile_line");
    public static Sprite GetProfileDot() => FindSprite("ui_app_profile_dot");
    public static Sprite GetProfileFavBg() => FindSprite("ui_app_profile_fav_bg");
    public static Sprite GetProfileFavMost() => FindSprite("ui_app_profile_fav_most");
    public static Sprite GetProfileFavLeast() => FindSprite("ui_app_profile_fav_least");
    public static Sprite GetProfileToken(PuzzleAffectionType affectionType)
    {
        return affectionType switch
        {
            PuzzleAffectionType.TALENT => FindSprite("ui_app_profile_token_talent"),
            PuzzleAffectionType.FLIRTATION => FindSprite("ui_app_profile_token_flirtation"),
            PuzzleAffectionType.ROMANCE => FindSprite("ui_app_profile_token_romance"),
            PuzzleAffectionType.SEXUALITY => FindSprite("ui_app_profile_token_sexuality"),
            _ => FindSprite("ui_app_profile_token_talent")
        };
    }

    public static Sprite GetCheckboxBg() => FindSprite("ui_app_wardrobe_checkbox");
    public static Sprite GetCheckboxCheck() => FindSprite("ui_app_wardrobe_check");
    public static Sprite GetCheckboxLock() => FindSprite("ui_app_wardrobe_lockbox");
    public static Sprite GetNewStartButton() => FindSprite("ui_app_new_start_button");
    public static Sprite GetNewStartButtonOver() => FindSprite("ui_app_new_start_button_over");

    public static Sprite GetSettingBg() => FindSprite("ui_app_setting_background");
    public static Sprite GetSettingArrowLeft() => FindSprite("ui_app_setting_arrow_left");
    public static Sprite GetSettingArrowLeftOver() => FindSprite("ui_app_setting_arrow_left_over");
    public static Sprite GetSettingArrowRight() => FindSprite("ui_app_setting_arrow_right");
    public static Sprite GetSettingArrowRightOver() => FindSprite("ui_app_setting_arrow_right_over");
    public static Sprite GetSettingReturn() => FindSprite("ui_app_setting_return_button");
    public static Sprite GetSettingReturnOver() => FindSprite("ui_app_setting_return_button_over");

    // Custom AssetBundle sprites (fall back cleanly to procedural/base-game equivalents until added to roguedate_assetbundle)
    public static Sprite GetRoguePanel9Slice() => FindSprite("ui_rogue_panel_9slice");
    public static Sprite GetRogueCard9Slice() => FindSprite("ui_rogue_card_9slice");
    public static Sprite GetRogueButtonNormal() => FindSprite("ui_rogue_btn_normal");
    public static Sprite GetRogueButtonOver() => FindSprite("ui_rogue_btn_over");
    public static Sprite GetRogueBossGluePanel() => FindSprite("ui_rogue_boss_glue_panel");
    public static Sprite GetRogueBossShardPanel() => FindSprite("ui_rogue_boss_shard_panel");
    public static Sprite GetRogueStripBg() => FindSprite("ui_rogue_strip_bg");

    public static Sprite GetRogueActionBubble() => FindSprite("ui_rogue_action_bubble");
    public static Sprite GetRogueActionBubbleOver() => FindSprite("ui_rogue_action_bubble_over");
    public static Sprite GetRogueActionShine() => FindSprite("ui_rogue_action_shine");
    public static Sprite GetRogueActionSoloIcon() => FindSprite("ui_rogue_action_solo_icon");
    public static Sprite GetRogueActionRestIcon() => FindSprite("ui_rogue_action_rest_icon");
    public static Sprite GetRogueActionContinueIcon() => FindSprite("ui_rogue_action_continue_icon");

    public static Sprite GetChallengeIcon(int level) => FindSprite($"ui_rogue_challenge_{level}");

    public static Sprite FindSprite(string spriteName)
        => ModInterface.Assets.TryFindLoadedAsset<Sprite>(spriteName, Plugin.AssetBundle);

    private static Sprite FindFromHeader(string rollerFieldName)
    {
        var header = Game.Session?.gameCanvas?.header;
        if (header == null) return null;

        var appHeader = header.GetComponentInChildren<UiCellphoneAppHeader>(true);
        if (appHeader == null) return null;

        MeterRollerBehavior roller = rollerFieldName switch
        {
            "wingRoller" => appHeader.wingRoller,
            "talentRoller" => appHeader.talentRoller,
            "flirtationRoller" => appHeader.flirtationRoller,
            "romanceRoller" => appHeader.romanceRoller,
            "sexualityRoller" => appHeader.sexualityRoller,
            _ => null
        };

        var icon = roller?.transform.Find("Icon")?.GetComponent<Image>();
        return icon?.sprite;
    }
}
