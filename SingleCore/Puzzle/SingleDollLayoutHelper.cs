using Hp2BaseMod;
using UnityEngine;

namespace SingleCore;

/// <summary>
/// Shared solo-date doll positioning, drop-zone shifting, and date gift container helpers.
/// </summary>
public static class SingleDollLayoutHelper
{
    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="girlDef"/> is the canonical <c>SingleCore</c> empty placeholder girl.
    /// </summary>
    public static bool IsEmptySlotGirl(GirlDefinition girlDef)
        => girlDef != null && girlDef.ModId() == SingleCoreIds.Girls.EmptySlot;

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="girlDef"/> is non-null and not the canonical empty placeholder girl.
    /// </summary>
    public static bool IsRealGirl(GirlDefinition girlDef)
        => girlDef != null && girlDef.ModId() != SingleCoreIds.Girls.EmptySlot;

    /// <summary>
    /// Computes the horizontal delta from <see cref="DollPositionType.OUTER"/> to <see cref="DollPositionType.INNER"/>.
    /// </summary>
    public static Vector2 GetInnerOuterShift(UiDoll doll)
    {
        if (doll == null) return Vector2.zero;
        return doll.GetPositionByType(DollPositionType.INNER) - doll.GetPositionByType(DollPositionType.OUTER);
    }

    /// <summary>
    /// Hides the inactive side's doll and gift slots, and shifts the active doll's gift drop zone to its inner position.
    /// </summary>
    public static void ApplySingleSideVisuals(bool targetIsRight, ref bool dropZoneShifted, ref bool dropZoneTargetIsRight)
    {
        var canvas = Game.Session?.gameCanvas;
        var chosenDoll = targetIsRight ? canvas?.dollRight : canvas?.dollLeft;
        var emptyDoll = targetIsRight ? canvas?.dollLeft : canvas?.dollRight;

        if (emptyDoll?.slideLayer != null)
        {
            emptyDoll.slideLayer.anchoredPosition = emptyDoll.GetPositionByType(DollPositionType.HIDDEN);
        }

        if (!dropZoneShifted && chosenDoll?.dropZone != null)
        {
            var shift = GetInnerOuterShift(chosenDoll);
            chosenDoll.dropZone.transform.localPosition += new Vector3(shift.x, shift.y, 0f);
            dropZoneShifted = true;
            dropZoneTargetIsRight = targetIsRight;
        }

        var gifts = Game.Session?.Puzzle?.puzzleGrid?.dateGiftsContainer;
        if (gifts != null)
        {
            var emptyGiftsGroup = targetIsRight ? gifts.canvasGroupLeft : gifts.canvasGroupRight;
            var chosenGiftsGroup = targetIsRight ? gifts.canvasGroupRight : gifts.canvasGroupLeft;
            if (emptyGiftsGroup != null)
            {
                emptyGiftsGroup.alpha = 0f;
                emptyGiftsGroup.blocksRaycasts = false;
            }

            if (chosenGiftsGroup != null)
            {
                chosenGiftsGroup.alpha = 1f;
                chosenGiftsGroup.blocksRaycasts = true;
            }
        }
    }

    /// <summary>
    /// Restores the shifted doll drop zone and both sides' date gift container visibility.
    /// </summary>
    public static void RestoreSingleSideVisuals(ref bool dropZoneShifted, bool dropZoneTargetIsRight)
    {
        if (dropZoneShifted)
        {
            dropZoneShifted = false;
            var chosenDoll = dropZoneTargetIsRight
                ? Game.Session?.gameCanvas?.dollRight
                : Game.Session?.gameCanvas?.dollLeft;

            if (chosenDoll?.dropZone != null)
            {
                var shift = GetInnerOuterShift(chosenDoll);
                chosenDoll.dropZone.transform.localPosition -= new Vector3(shift.x, shift.y, 0f);
            }
        }

        var gifts = Game.Session?.Puzzle?.puzzleGrid?.dateGiftsContainer;
        if (gifts?.canvasGroupLeft != null)
        {
            gifts.canvasGroupLeft.alpha = 1f;
            gifts.canvasGroupLeft.blocksRaycasts = true;
        }

        if (gifts?.canvasGroupRight != null)
        {
            gifts.canvasGroupRight.alpha = 1f;
            gifts.canvasGroupRight.blocksRaycasts = true;
        }
    }
}
