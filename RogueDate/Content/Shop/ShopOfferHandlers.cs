using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;
using UnityEngine;

namespace RogueDate.Content.Shop;

internal static class ShopItemLookupHelper
{
    public static ItemDefinition TryGetItemSafe(RelativeId id)
    {
        if (id == RelativeId.Default || id.LocalId < 0) return null;
        if (ModInterface.Data == null || !ModInterface.Data.TryGetRuntimeDataId(GameDataType.Item, id, out _))
        {
            return null;
        }
        return ModInterface.GameData?.GetItem(id);
    }

    public static ItemDefinition FindBaseSmoothieItem(PuzzleAffectionType affectionType)
    {
        var smoothies = Game.Data?.Items?.GetAllOfTypes(ItemType.SMOOTHIE);
        if (smoothies == null) return null;
        for (var i = 0; i < smoothies.Count; i++)
        {
            if (smoothies[i] != null && smoothies[i].affectionType == affectionType)
            {
                return smoothies[i];
            }
        }
        return null;
    }
}

/// <summary>
/// Shop handler for run-wide stat-level Smoothies.
/// </summary>
public sealed class SmoothieShopOfferHandler : IRogueShopOfferHandler
{
    private static readonly Dictionary<RelativeId, RelativeId> SMOOTHIE_TO_STAT = new()
    {
        { Ids.Items.SmoothieTalent, PuzzleAffectionId.Talent },
        { Ids.Items.SmoothieFlirtation, PuzzleAffectionId.Flirtation },
        { Ids.Items.SmoothieRomance, PuzzleAffectionId.Romance },
        { Ids.Items.SmoothieSexuality, PuzzleAffectionId.Sexuality }
    };

    public RelativeId Id => ShopOfferTypes.Smoothie;
    public bool RequiresUnlockedGiftSlot => false;

    public static RelativeId GetSmoothieStatId(RogueShopOffer offer)
    {
        if (offer != null && SMOOTHIE_TO_STAT.TryGetValue(offer.ItemId, out var statId))
        {
            return statId;
        }
        return offer != null && offer.CurrencyId != RelativeId.Default
            ? offer.CurrencyId
            : PuzzleAffectionId.Talent;
    }

    public bool TryPurchase(RogueShopPurchaseContext context, out string error)
    {
        var run = context.Run;
        var offer = context.Offer;
        var statId = GetSmoothieStatId(offer);
        var baseGain = 1;

        if (context.TargetGirlId != RelativeId.Default && context.Catalog != null)
        {
            var targetMeta = context.Catalog.GetGirl(context.TargetGirlId);
            if (targetMeta != null)
            {
                if (targetMeta.LeastFavoriteTokenId == statId)
                {
                    error = $"{targetMeta.Name} dislikes this smoothie flavor!";
                    return false;
                }
                if (targetMeta.FavoriteTokenId == statId)
                {
                    baseGain += 1;
                }
            }
        }

        var totalGain = RogueRunManager.GetTokenStatGain(
            run,
            StatGainSources.Smoothie,
            statId,
            context.TargetGirlId,
            baseGain);

        run.TrySpendCurrency(offer.CurrencyId, context.EffectivePrice);
        run.AddTokenStatLevel(statId, totalGain);
        offer.Sold = true;
        error = string.Empty;
        return true;
    }

    public (bool Valid, string Tooltip) ValidateDropFeedback(RogueShopDropFeedbackContext context)
    {
        var statId = GetSmoothieStatId(context.Offer);
        var meta = context.TargetGirlMeta;
        if (meta != null && meta.LeastFavoriteTokenId == statId)
        {
            return (false, $"{context.TargetGirlName} hates {RogueShopGenerator.GetTokenDisplayName(statId)} smoothies!");
        }

        var isFav = meta != null && meta.FavoriteTokenId == statId;
        var totalGain = RogueRunManager.GetTokenStatGain(
            context.Run,
            StatGainSources.Smoothie,
            statId,
            context.TargetGirlId,
            isFav ? 2 : 1);

        var bonusTag = isFav
            ? $"<c=#66FFAAFF>+{totalGain} Lv (Favorite!)</c>"
            : $"+{totalGain} Lv";
        return (true, $"Give {context.TargetGirlName} {context.Offer.DisplayName}?\n{bonusTag}");
    }

    public void PlayPurchaseFeedback(RogueShopFeedbackContext context)
    {
        if (context.TargetDoll == null) return;
        var statId = GetSmoothieStatId(context.Offer);
        var meta = context.Catalog?.GetGirl(context.TargetGirlId);
        var baseGain = (meta != null && meta.FavoriteTokenId == statId) ? 2 : 1;
        var xp = RogueRunManager.GetTokenStatGain(
            context.Run,
            StatGainSources.Smoothie,
            statId,
            context.TargetGirlId,
            baseGain);

        var affType = RogueTokenResourceHelper.RelativeIdToAffectionType(statId);
        var tokenDef = Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.AFFECTION, affType);
        context.SpawnEnergyParticle?.Invoke(
            context.TargetDoll,
            tokenDef?.energyDefinition,
            $"+{xp} {RogueShopGenerator.GetTokenDisplayName(statId)}");

        if (Game.Session?.Gift?.dtSmoothieAccept != null && context.TargetDoll.girlDefinition != null)
        {
            context.TargetDoll.ReadDialogTrigger(Game.Session.Gift.dtSmoothieAccept, DialogLineFormat.PASSIVE, -1);
        }
    }

    public void PlayRejectFeedback(RogueShopFeedbackContext context)
    {
        if (Game.Session?.Gift?.dtSmoothieReject != null && context.TargetDoll?.girlDefinition != null)
        {
            context.TargetDoll.ReadDialogTrigger(Game.Session.Gift.dtSmoothieReject, DialogLineFormat.PASSIVE, -1);
        }
    }

    public ItemDefinition ResolveItemDef(RogueShopOffer offer)
    {
        var registered = ShopItemLookupHelper.TryGetItemSafe(offer.ItemId);
        if (registered != null) return registered;

        var affType = RogueTokenResourceHelper.RelativeIdToAffectionType(offer.CurrencyId);
        return ShopItemLookupHelper.FindBaseSmoothieItem(affType);
    }

    public Sprite ResolveSprite(RogueShopOffer offer, ItemDefinition itemDef)
    {
        if (itemDef?.itemSprite != null) return itemDef.itemSprite;

        var affType = RogueTokenResourceHelper.RelativeIdToAffectionType(offer.CurrencyId);
        var smoothie = ShopItemLookupHelper.FindBaseSmoothieItem(affType);
        if (smoothie?.itemSprite != null) return smoothie.itemSprite;

        return Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.AFFECTION, affType)?.tokenSprite;
    }
}

/// <summary>
/// Shop handler for immediate/next-date Food consumables.
/// </summary>
public sealed class FoodShopOfferHandler : IRogueShopOfferHandler
{
    public RelativeId Id => ShopOfferTypes.Food;
    public bool RequiresUnlockedGiftSlot => false;

    public bool TryPurchase(RogueShopPurchaseContext context, out string error)
    {
        var consumable = RogueModInterface.Consumables.Get(context.Offer.ItemId);
        if (consumable == null)
        {
            error = "Unknown consumable item.";
            return false;
        }

        context.Run.TrySpendCurrency(context.Offer.CurrencyId, context.EffectivePrice);
        consumable.Apply(context.Run);
        context.Offer.Sold = true;
        error = string.Empty;
        return true;
    }

    public (bool Valid, string Tooltip) ValidateDropFeedback(RogueShopDropFeedbackContext context)
        => (true, $"Give {context.TargetGirlName} {context.Offer.DisplayName}?");

    public void PlayPurchaseFeedback(RogueShopFeedbackContext context)
    {
    }

    public void PlayRejectFeedback(RogueShopFeedbackContext context)
    {
    }

    public ItemDefinition ResolveItemDef(RogueShopOffer offer)
        => ShopItemLookupHelper.TryGetItemSafe(offer.ItemId);

    public Sprite ResolveSprite(RogueShopOffer offer, ItemDefinition itemDef)
    {
        if (itemDef?.itemSprite != null) return itemDef.itemSprite;
        var affType = RogueTokenResourceHelper.RelativeIdToAffectionType(offer.CurrencyId);
        return Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.AFFECTION, affType)?.tokenSprite;
    }
}

/// <summary>
/// Shop handler for Reserve Move packs.
/// </summary>
public sealed class ReserveMovesShopOfferHandler : IRogueShopOfferHandler
{
    public RelativeId Id => ShopOfferTypes.ReserveMoves;
    public bool RequiresUnlockedGiftSlot => false;

    public bool TryPurchase(RogueShopPurchaseContext context, out string error)
    {
        context.Run.TrySpendCurrency(context.Offer.CurrencyId, context.EffectivePrice);
        context.Run.ReserveMoves += context.Offer.MovesAmount;
        context.Offer.Sold = true;
        error = string.Empty;
        return true;
    }

    public (bool Valid, string Tooltip) ValidateDropFeedback(RogueShopDropFeedbackContext context)
        => (true, $"Give {context.TargetGirlName} {context.Offer.DisplayName}?");

    public void PlayPurchaseFeedback(RogueShopFeedbackContext context)
    {
        if (context.TargetDoll == null) return;
        var movesToken = Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.MOVES);
        context.SpawnEnergyParticle?.Invoke(
            context.TargetDoll,
            movesToken?.energyDefinition,
            $"+{context.Offer.MovesAmount} Reserve Moves");
    }

    public void PlayRejectFeedback(RogueShopFeedbackContext context)
    {
    }

    public ItemDefinition ResolveItemDef(RogueShopOffer offer)
        => ShopItemLookupHelper.TryGetItemSafe(offer.ItemId);

    public Sprite ResolveSprite(RogueShopOffer offer, ItemDefinition itemDef)
        => itemDef?.itemSprite != null ? itemDef.itemSprite : RogueUiSprites.GetHeaderMoves();
}

/// <summary>
/// Base handler for slottable Date Gifts and Passive Gifts.
/// </summary>
public abstract class SlottedGiftShopOfferHandler : IRogueShopOfferHandler
{
    public abstract RelativeId Id { get; }
    public bool RequiresUnlockedGiftSlot => true;

    public virtual bool TryPurchase(RogueShopPurchaseContext context, out string error)
    {
        var targetGirl = context.Run.GetGirl(context.TargetGirlId);
        if (targetGirl == null || targetGirl.Removed)
        {
            error = "Target girl is not available.";
            return false;
        }

        if (!TryValidateEquip(context, out error))
        {
            return false;
        }

        if (!RogueRunManager.TryPlaceItemOnGirl(
            targetGirl,
            context.Offer.ItemId,
            context.ReplaceSlotIndex,
            out var replacedItemId,
            out error))
        {
            return false;
        }

        if (replacedItemId != RelativeId.Default)
        {
            var replacedPassive = RogueModInterface.PassiveGifts.Get(replacedItemId);
            replacedPassive?.OnReplaced(context.Run, targetGirl);
        }

        OnPlaced(context.Run, targetGirl, context.Offer);

        context.Run.TrySpendCurrency(context.Offer.CurrencyId, context.EffectivePrice);
        context.Offer.Sold = true;
        error = string.Empty;
        return true;
    }

    protected virtual bool TryValidateEquip(RogueShopPurchaseContext context, out string error)
    {
        error = string.Empty;
        return true;
    }

    protected virtual void OnPlaced(RogueRunState run, RogueGirlState targetGirl, RogueShopOffer offer)
    {
    }

    public (bool Valid, string Tooltip) ValidateDropFeedback(RogueShopDropFeedbackContext context)
    {
        var girlState = context.TargetGirlState;
        if (girlState == null)
        {
            return (false, string.Empty);
        }
        if (context.SlotIndex.HasValue && context.SlotIndex.Value >= girlState.UnlockedSlots)
        {
            return (false, $"{context.TargetGirlName}'s slot is locked.");
        }
        if (!context.SlotIndex.HasValue && girlState.HeldItems.Count >= girlState.UnlockedSlots)
        {
            return (false, $"{context.TargetGirlName}'s gift slots are full (drag directly onto a slot to replace).");
        }
        return (true, $"Give {context.TargetGirlName} {context.Offer.DisplayName}?");
    }

    public void PlayPurchaseFeedback(RogueShopFeedbackContext context)
    {
    }

    public void PlayRejectFeedback(RogueShopFeedbackContext context)
    {
    }

    public ItemDefinition ResolveItemDef(RogueShopOffer offer)
        => ShopItemLookupHelper.TryGetItemSafe(offer.ItemId);

    public Sprite ResolveSprite(RogueShopOffer offer, ItemDefinition itemDef)
    {
        if (itemDef?.itemSprite != null) return itemDef.itemSprite;
        var affType = RogueTokenResourceHelper.RelativeIdToAffectionType(offer.CurrencyId);
        return Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.AFFECTION, affType)?.tokenSprite;
    }
}

/// <summary>
/// Shop handler for Date Gifts equipped into a girl's gift slots.
/// </summary>
public sealed class DateGiftShopOfferHandler : SlottedGiftShopOfferHandler
{
    public override RelativeId Id => ShopOfferTypes.DateGift;
}

/// <summary>
/// Shop handler for Rogue Date Passive Gifts equipped into a girl's gift slots.
/// </summary>
public sealed class PassiveGiftShopOfferHandler : SlottedGiftShopOfferHandler
{
    public override RelativeId Id => ShopOfferTypes.PassiveGift;

    protected override bool TryValidateEquip(RogueShopPurchaseContext context, out string error)
    {
        var locOffer = context.Run.SelectedOffer;
        RelativeId? partnerId = null;
        if (locOffer != null)
        {
            if (locOffer.LeftGirlId == context.TargetGirlId) partnerId = locOffer.RightGirlId;
            else if (locOffer.RightGirlId == context.TargetGirlId) partnerId = locOffer.LeftGirlId;
        }

        return RogueWinnabilityGuard.CanEquipPassive(
            context.Run,
            context.Catalog,
            context.TargetGirlId,
            context.Offer.ItemId,
            partnerId,
            out error);
    }

    protected override void OnPlaced(RogueRunState run, RogueGirlState targetGirl, RogueShopOffer offer)
    {
        var passive = RogueModInterface.PassiveGifts.Get(offer.ItemId);
        passive?.OnPurchased(run, targetGirl, run.SelectedOffer);
    }
}
