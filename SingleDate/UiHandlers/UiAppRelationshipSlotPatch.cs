using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine;

namespace SingleDate;

/// <summary>Changes the relationship icon (and its tooltip) in the cellphone for single pairs.</summary>
internal static class UiAppRelationshipSlotHandler
{
    public static bool RefreshSingle(UiAppRelationshipSlot __instance, PlayerFileGirlPair playerFileGirlPair)
    {
        if (!State.IsSingle(playerFileGirlPair?.girlPairDefinition))
        {
            return false;
        }

        var hornySequence = __instance.GetHornySequence();
        var daytimeOffset = __instance.GetDaytimeOffset();

        // Single pairs keep their progress under the real girl, girl two.
        var girlSave = State.SaveFile.GetGirl(playerFileGirlPair.girlPairDefinition.girlDefinitionTwo.id);

        Game.Manager.Time.KillTween(hornySequence);
        __instance.itemIcon.rectTransform.localScale = Vector3.one;

        var maxSingleGirlRelationshipLevel = Plugin.MaxSingleGirlRelationshipLevel.Value;

        // Sex date ready: attracted, one level below max, and the slot's time of day (current time plus the slot's offset) is the pair's sex time.
        if (playerFileGirlPair.relationshipType == GirlPairRelationshipType.ATTRACTED
            && girlSave?.RelationshipLevel == (maxSingleGirlRelationshipLevel - 1)
            && (Game.Persistence.playerFile.daytimeElapsed + daytimeOffset) % 4 == (int)playerFileGirlPair.girlPairDefinition.sexDaytime
            && (!__instance.hornyDelayed || !(ModInterface.GameState.CurrentState is IPuzzleState) || Game.Session.Puzzle.isPuzzleActive))
        {
            __instance.itemIcon.sprite = __instance.hornyIcon;

            hornySequence = DOTween.Sequence().SetLoops(-1, LoopType.Restart);
            __instance.SetHornySequence(hornySequence);

            // Two quick pulses, then a pause (0.25s before and after) before it repeats.
            hornySequence.Insert(0f, __instance.itemIcon.rectTransform.DOScale(1.15f, 0.2f).SetEase(Ease.InOutSine));
            hornySequence.Insert(0.2f, __instance.itemIcon.rectTransform.DOScale(1f, 0.2f).SetEase(Ease.InOutSine));
            hornySequence.Insert(0.4f, __instance.itemIcon.rectTransform.DOScale(1.15f, 0.2f).SetEase(Ease.InOutSine));
            hornySequence.Insert(0.6f, __instance.itemIcon.rectTransform.DOScale(1f, 0.2f).SetEase(Ease.InOutSine));
            hornySequence.AppendInterval(0.25f);
            hornySequence.PrependInterval(0.25f);
            Game.Manager.Time.Play(hornySequence, __instance.pauseDefinition);
        }
        else
        {
            __instance.itemIcon.sprite = __instance.relationshipIcons[(int)playerFileGirlPair.relationshipType];
        }

        __instance.itemIcon.SetNativeSize();
        if (__instance.headIcon != null)
        {
            __instance.headIcon.sprite = null;
            __instance.headIcon.rectTransform.sizeDelta = Vector2.zero;
        }

        __instance.canvasGroup.alpha = 1f;
        __instance.canvasGroup.blocksRaycasts = true;
        return true;
    }

    public static bool ShowTooltip(UiAppRelationshipSlot __instance, PlayerFileGirlPair playerFileGirlPair)
    {
        if (playerFileGirlPair == null || !State.IsSingle(playerFileGirlPair.girlPairDefinition))
        {
            return false;
        }

        var girlSave = State.SaveFile.GetGirl(playerFileGirlPair.girlPairDefinition.girlDefinitionTwo.id);
        var daytimeOffset = __instance.GetDaytimeOffset();
        var maxSingleGirlRelationshipLevel = Plugin.MaxSingleGirlRelationshipLevel.Value;
        var isHorny = girlSave != null
            && playerFileGirlPair.relationshipType == GirlPairRelationshipType.ATTRACTED
            && girlSave.RelationshipLevel == maxSingleGirlRelationshipLevel - 1
            && (Game.Persistence.playerFile.daytimeElapsed + daytimeOffset) % 4 == (int)playerFileGirlPair.girlPairDefinition.sexDaytime;

        var text = $"Relationship Status:\n{playerFileGirlPair.relationshipType}";
        if (isHorny)
        {
            text += __instance.hornyText;
        }
        else if (girlSave != null
            && (playerFileGirlPair.relationshipType == GirlPairRelationshipType.ATTRACTED
                || playerFileGirlPair.relationshipType == GirlPairRelationshipType.COMPATIBLE))
        {
            text += $" {girlSave.RelationshipLevel}/{maxSingleGirlRelationshipLevel}";
        }

        var tooltip = __instance.GetTooltip();
        tooltip.Populate(text, 0, 1f, 1920f);
        tooltip.Show(Vector2.up * 75f, false);
        return true;
    }
}
