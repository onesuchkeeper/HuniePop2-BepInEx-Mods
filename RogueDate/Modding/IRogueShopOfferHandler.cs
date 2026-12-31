using System;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Systems;
using UnityEngine;

namespace RogueDate.Modding;

/// <summary>
/// Context passed to <see cref="IRogueShopOfferHandler.TryPurchase"/>.
/// </summary>
public sealed class RogueShopPurchaseContext
{
    public RogueRunState Run { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueShopOffer Offer { get; }
    public int EffectivePrice { get; }
    public RelativeId TargetGirlId { get; }
    public int? ReplaceSlotIndex { get; }

    public RogueShopPurchaseContext(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RogueShopOffer offer,
        int effectivePrice,
        RelativeId targetGirlId,
        int? replaceSlotIndex)
    {
        Run = run;
        Catalog = catalog;
        Offer = offer;
        EffectivePrice = effectivePrice;
        TargetGirlId = targetGirlId;
        ReplaceSlotIndex = replaceSlotIndex;
    }
}

/// <summary>
/// Context passed to <see cref="IRogueShopOfferHandler.ValidateDropFeedback"/>.
/// </summary>
public sealed class RogueShopDropFeedbackContext
{
    public RogueRunState Run { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueShopOffer Offer { get; }
    public RelativeId TargetGirlId { get; }
    public RogueGirlState TargetGirlState { get; }
    public RogueGirlMetadata TargetGirlMeta { get; }
    public string TargetGirlName { get; }
    public int? SlotIndex { get; }

    public RogueShopDropFeedbackContext(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RogueShopOffer offer,
        RelativeId targetGirlId,
        RogueGirlState targetGirlState,
        RogueGirlMetadata targetGirlMeta,
        string targetGirlName,
        int? slotIndex)
    {
        Run = run;
        Catalog = catalog;
        Offer = offer;
        TargetGirlId = targetGirlId;
        TargetGirlState = targetGirlState;
        TargetGirlMeta = targetGirlMeta;
        TargetGirlName = targetGirlName;
        SlotIndex = slotIndex;
    }
}

/// <summary>
/// Context passed to <see cref="IRogueShopOfferHandler.PlayPurchaseFeedback"/> and
/// <see cref="IRogueShopOfferHandler.PlayRejectFeedback"/>.
/// </summary>
public sealed class RogueShopFeedbackContext
{
    public RogueRunState Run { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueShopOffer Offer { get; }
    public bool IsRightGirl { get; }
    public RelativeId TargetGirlId { get; }
    public UiDoll TargetDoll { get; }
    public Action<UiDoll, EnergyDefinition, string> SpawnEnergyParticle { get; }

    public RogueShopFeedbackContext(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RogueShopOffer offer,
        bool isRightGirl,
        RelativeId targetGirlId,
        UiDoll targetDoll,
        Action<UiDoll, EnergyDefinition, string> spawnEnergyParticle)
    {
        Run = run;
        Catalog = catalog;
        Offer = offer;
        IsRightGirl = isRightGirl;
        TargetGirlId = targetGirlId;
        TargetDoll = targetDoll;
        SpawnEnergyParticle = spawnEnergyParticle;
    }
}

/// <summary>
/// Encapsulates purchase rules, drag-drop validation, feedback, and item/sprite resolution
/// for a category of shop offer in Rogue Date.
/// </summary>
public interface IRogueShopOfferHandler : IRogueIdentifiable
{
    /// <summary>Whether dragging this offer onto a girl's edge strip requires an unlocked gift slot.</summary>
    bool RequiresUnlockedGiftSlot { get; }

    bool TryPurchase(RogueShopPurchaseContext context, out string error);
    (bool Valid, string Tooltip) ValidateDropFeedback(RogueShopDropFeedbackContext context);
    void PlayPurchaseFeedback(RogueShopFeedbackContext context);
    void PlayRejectFeedback(RogueShopFeedbackContext context);
    ItemDefinition ResolveItemDef(RogueShopOffer offer);
    Sprite ResolveSprite(RogueShopOffer offer, ItemDefinition itemDef);
}
