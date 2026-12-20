using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine;

namespace SingleDate;

/// <summary>
/// Extends the cellphone's finder slot (a pair's entry in the finder app) to show a single pair: the girl's head is
/// centered-left and the relationship icon moves right, and the Nobody head is detached. Everything is restored
/// when the slot is next populated with a double pair.
/// </summary>
[UiHandler(typeof(UiAppFinderSlot))]
internal partial class UiAppFinderSlotUiHandler : FinderSlotUiHandler
{
    public override int Priority => 10;

    public override bool Claim(UiAppFinderSlot slot, bool settled)
        => slot.locationDefinition.ModId() != LocationId.HotelRoom;

    public override void Populated(UiAppFinderSlot slot, bool settled)
    {
        var pairDef = slot.locationDefinition == Game.Session.Location.currentLocation
            ? Game.Session.Location.currentGirlPair
            : slot.GetPlayerFileFinderSlot()?.girlPairDefinition;

        if (pairDef == null)
        {
            OnSlotPopulated(slot);
        }
    }

    // Horizontal offset of the girl's head from the slot's center on a single pair (the relationship icon is the same distance the other way), in UI pixels.
    private static readonly float SINGLE_SPACING = 48f;
    // Horizontal offset of each head from the center on a double pair (the base game's layout), in UI pixels.
    private static readonly float DOUBLE_SPACING = 96f;

    // The head slot that shows the real girl, and the one that is empty (Nobody) and is detached while single.
    private UiAppHeadSlot _girlSlot;
    private UiAppHeadSlot _nobodySlot;
    // If the slot is currently laid out for a single pair, so layout is changed only when it switches.
    private bool _populatedAsSingle;

    /// <summary>Applies the single-girl layout to a finder slot populated with a single pair.</summary>
    internal void ApplySingleLayout(GirlPairDefinition pairDef)
    {
        if (!State.IsSingle(pairDef)) return;

        // First time as single, rearrange the slot.
        if (!_populatedAsSingle)
        {
            var leftDef = _core.headSlotLeft.GetGirlDefinition();
            var leftIsNobody = leftDef != null
                && ModInterface.Data.GetDataId(GameDataType.Girl, leftDef.id) == Girls.Nobody;

            _girlSlot = leftIsNobody
                ? _core.headSlotRight
                : _core.headSlotLeft;

            _nobodySlot = leftIsNobody
                ? _core.headSlotLeft
                : _core.headSlotRight;

            _girlSlot.rectTransform.anchoredPosition = new Vector2(-SINGLE_SPACING, _core.headSlotLeft.rectTransform.anchoredPosition.y);

            _nobodySlot.gameObject.SetActive(false);

            var relationshipTransform = _core.relationshipSlot.GetComponent<RectTransform>();
            relationshipTransform.anchoredPosition = new Vector2(SINGLE_SPACING, relationshipTransform.anchoredPosition.y);

            _populatedAsSingle = true;
        }

        _girlSlot.Populate(pairDef.girlDefinitionTwo);
    }

    /// <summary>Restores the default two-girl layout when the slot is reused for another pairing.</summary>
    internal void ResetSingleLayout()
    {
        if (!_populatedAsSingle) return;

        _nobodySlot.gameObject.SetActive(true);

        _core.headSlotLeft.rectTransform.anchoredPosition = new Vector2(-DOUBLE_SPACING, _girlSlot.rectTransform.anchoredPosition.y);
        _core.headSlotRight.rectTransform.anchoredPosition = new Vector2(DOUBLE_SPACING, _girlSlot.rectTransform.anchoredPosition.y);

        var relationshipTransform = _core.relationshipSlot.GetComponent<RectTransform>();
        relationshipTransform.anchoredPosition = new Vector2(0, relationshipTransform.anchoredPosition.y);

        _populatedAsSingle = false;
    }

    /// <summary>Blanks empty non-hub finder slots after population.</summary>
    internal static void OnSlotPopulated(UiAppFinderSlot slot)
    {
        slot.headSlotLeft.Populate(null);
        slot.headSlotRight.Populate(null);
        slot.relationshipSlot.Populate(null);
    }
}