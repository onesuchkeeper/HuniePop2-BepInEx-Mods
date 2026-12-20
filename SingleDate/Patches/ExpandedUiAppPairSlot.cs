using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace SingleDate;

/// <summary>
/// Extends a slot in the cellphone's pairs app. Single pairs get a different background (and mouse over background),
/// the girl's head shifted over to fill the single slot, and a tooltip with her relationship and single date level.
/// </summary>
[UiHandler(typeof(UiAppPairSlot))]
public partial class UiAppPairSlotUiHandler : PairSlotUiHandler
{
    public override int Priority => 10;

    public override void Start(UiAppPairSlot slot)
    {
        SpriteUtility.ConfigureModdedImage(slot.girlHeadOne, preserveAspect: true);
        SpriteUtility.ConfigureModdedImage(slot.girlHeadTwo, preserveAspect: true);
        Start_Postfix();
    }

    // The mouse over transition for single pairs (a copy of the default but with the single sprite), the default one, and the transition that is switched between them.
    private ButtonStateTransitionDef _singleOverDef;
    private ButtonStateTransitionDef _defaultOverDef;
    private ButtonStateTransition _overSpriteTransition;
    // What the slot looked like for double pairs, so it can be put back when the slot is reused for one.
    private bool _defaultProfileLinked;
    private Sprite _defaultBackgroundSprite;
    private Image _background;
    // An object put between the second head and its parent, so the head can be moved as a whole.
    private Transform _headWrapper;
    // Set once the postfix has captured the defaults, Refresh does nothing before then.
    private bool _started;

    /// <summary>Captures the slot's default look and creates the wrapper for the head.</summary>
    internal void Start_Postfix()
    {
        _overSpriteTransition = _core.button.GetOverTransitions()
            ?.FirstOrDefault(x => x.GetTransitionDef().sprite != null);

        _defaultOverDef = _overSpriteTransition?.GetTransitionDef();

        if (_defaultOverDef != null)
        {
            _started = true;

            _singleOverDef = new ButtonStateTransitionDef()
            {
                duration = _defaultOverDef.duration,
                imageTarget = _defaultOverDef.imageTarget,
                rectTransformTarget = _defaultOverDef.rectTransformTarget,
                type = _defaultOverDef.type,
                val = _defaultOverDef.val,

                sprite = UiPrefabs.SingleUiAppPairSlotBgOver
            };
        }

        _defaultProfileLinked = _core.profileLinked;
        _background = _core.transform.Find("Background").GetComponent<Image>();
        _defaultBackgroundSprite = _background.sprite;

        var headWrapperGO = new GameObject();
        _headWrapper = headWrapperGO.transform;

        _headWrapper.transform.SetParent(_core.girlHeadTwo.transform.parent, false);
        _headWrapper.localPosition = Vector3.zero;
        _headWrapper.localRotation = Quaternion.identity;
        _headWrapper.localScale = Vector3.one;

        _core.girlHeadTwo.transform.SetParent(_headWrapper, false);

        _started = true;

        var currentPair = _core.GetPlayerFileGirlPair();
        if (State.IsSingle(currentPair?.girlPairDefinition))
        {
            ApplySingleLook(currentPair);
        }
    }

    /// <summary>Restores the default two-girl look when the slot is reused for another pairing.</summary>
    internal void ResetDoubleLook()
    {
        if (!_started) return;

        if (_overSpriteTransition != null && _overSpriteTransition.GetTransitionDef() != _defaultOverDef)
        {
            _overSpriteTransition.SetTransitionDef(_defaultOverDef);
            _overSpriteTransition.SetOrigSprite(_defaultBackgroundSprite);
        }

        _background.sprite = _defaultBackgroundSprite;
        _headWrapper.localPosition = Vector3.zero;
        _core.profileLinked = _defaultProfileLinked;
    }

    /// <summary>Applies the single-pair look when populating this slot with a single pair.</summary>
    internal void ApplySingleLook(PlayerFileGirlPair playerFileGirlPair)
    {
        if (!_started || !State.IsSingle(playerFileGirlPair?.girlPairDefinition)) return;

        if (_overSpriteTransition != null && _overSpriteTransition.GetTransitionDef() != _singleOverDef)
        {
            _overSpriteTransition.SetTransitionDef(_singleOverDef);
            _overSpriteTransition.SetOrigSprite(UiPrefabs.SingleUiAppPairSlotBg);
        }

        _background.sprite = UiPrefabs.SingleUiAppPairSlotBg;
        _headWrapper.localPosition = new Vector3(-32f, 0f, 0f);
        _core.profileLinked = false;
    }

    /// <summary>Shows the single-pair tooltip.</summary>
    internal void ApplySingleTooltip(PlayerFileGirlPair playerFileGirlPair)
    {
        if (!State.IsSingle(playerFileGirlPair?.girlPairDefinition))
        {
            return;
        }

        var text = $"{playerFileGirlPair.girlPairDefinition.girlDefinitionTwo.girlName}:\n{playerFileGirlPair.relationshipType}";

        if (playerFileGirlPair.relationshipType == GirlPairRelationshipType.ATTRACTED
            || playerFileGirlPair.relationshipType == GirlPairRelationshipType.COMPATIBLE)
        {
            var girlSave = State.SaveFile.GetGirl(playerFileGirlPair.girlPairDefinition.girlDefinitionTwo.id);
            if (girlSave != null)
            {
                text += $" {girlSave.RelationshipLevel}/{Plugin.MaxSingleGirlRelationshipLevel.Value}";
            }
        }

        var tooltip = _core.GetTooltip();
        tooltip?.Populate(text, 0, 1f, 1920f);
        tooltip?.Show(Vector2.up * 60f, false);
    }
}
