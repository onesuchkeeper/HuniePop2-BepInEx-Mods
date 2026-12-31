using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;

namespace RogueDate.Systems;

/// <summary>
/// Generates Rogue Date shop stock (3-date restock cycle), random currency tags, and random removal candidates.
/// </summary>
public static class RogueShopGenerator
{
    public static void RestockShop(
        RogueRunState run,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        Random rng)
    {
        run.Shop.Stock.Clear();
        run.Shop.DatesUntilRestock = RogueBalanceConfig.DATES_PER_SHOP_RESTOCK;

        var currencies = RogueBalanceConfig.AllTokenAffectionIds;
        var unlockedPassives = GetAvailablePassivePool(profile);

        // Build a balanced pool of 5 additional currency assignments per type (slots 0-3 take 1 each = 6 per currency = 2x3 per shop section)
        var balancedCurrencies = new List<RelativeId>(RogueBalanceConfig.SHOP_STOCK_SIZE - 4);
        for (var i = 4; i < RogueBalanceConfig.SHOP_STOCK_SIZE; i++)
        {
            balancedCurrencies.Add(currencies[(i - 4) % currencies.Count]);
        }
        for (var i = balancedCurrencies.Count - 1; i > 0; i--)
        {
            var swapIdx = rng.Next(i + 1);
            (balancedCurrencies[i], balancedCurrencies[swapIdx]) = (balancedCurrencies[swapIdx], balancedCurrencies[i]);
        }

        for (var i = 0; i < RogueBalanceConfig.SHOP_STOCK_SIZE; i++)
        {
            var offerId = $"r{run.RoundNumber}_d{run.CompletedDates}_s{i}";
            RogueShopOffer offer;

            if (i < 4)
            {
                // One smoothie of each affection type
                offer = CreateSmoothieOffer(offerId, currencies[i % currencies.Count]);
            }
            else if (i < 8)
            {
                // Food buffs
                offer = CreateFoodOffer(offerId, currencies, rng);
            }
            else if (i < 10)
            {
                // Reserve moves boost
                offer = new RogueShopOffer
                {
                    OfferId = offerId,
                    HandlerId = ShopOfferTypes.ReserveMoves,
                    ItemId = Items.ReserveMovesPack,
                    CurrencyId = balancedCurrencies[i - 4],
                    BasePrice = RogueBalanceConfig.RESERVE_MOVES_SHOP_PRICE,
                    MovesAmount = RogueBalanceConfig.RESERVE_MOVES_SHOP_AMOUNT,
                    DisplayName = $"+{RogueBalanceConfig.RESERVE_MOVES_SHOP_AMOUNT} Moves",
                    Description = $"Adds +{RogueBalanceConfig.RESERVE_MOVES_SHOP_AMOUNT} moves to your shared Reserve pool."
                };
            }
            else if (i < 14 && unlockedPassives.Count > 0)
            {
                // Passive gifts
                var passive = unlockedPassives[rng.Next(unlockedPassives.Count)];
                offer = CreatePassiveOffer(offerId, passive, balancedCurrencies[i - 4]);
            }
            else if (catalog.DateGifts.Count > 0)
            {
                // Remaining slots: date gifts
                var gift = catalog.DateGifts[rng.Next(catalog.DateGifts.Count)];
                offer = new RogueShopOffer
                {
                    OfferId = offerId,
                    HandlerId = ShopOfferTypes.DateGift,
                    ItemId = gift.ItemId,
                    CurrencyId = balancedCurrencies[i - 4],
                    BasePrice = RogueBalanceConfig.DATE_GIFT_PRICE,
                    DisplayName = gift.Name,
                    Description = gift.Description
                };
            }
            else if (unlockedPassives.Count > 0)
            {
                var passive = unlockedPassives[rng.Next(unlockedPassives.Count)];
                offer = CreatePassiveOffer(offerId, passive, balancedCurrencies[i - 4]);
            }
            else
            {
                offer = CreateFoodOffer(offerId, currencies, rng);
            }

            if (i >= 4)
            {
                offer.CurrencyId = balancedCurrencies[i - 4];
            }

            run.Shop.Stock.Add(offer);
        }

        RefreshRemovalCandidate(run, catalog, rng);
    }

    public static void RefreshRemovalCandidate(
        RogueRunState run,
        RogueGirlCatalog catalog,
        Random rng)
    {
        run.Shop.RemovalPurchased = false;
        run.Shop.RemovalCandidateGirlId = null;

        var removable = new List<RelativeId>();
        foreach (var girl in run.GetActiveGirls())
        {
            if (RogueWinnabilityGuard.CanRemoveGirl(run, catalog, girl.GirlId, out _))
            {
                removable.Add(girl.GirlId);
            }
        }

        if (removable.Count == 0) return;

        var chosenGirlId = removable[rng.Next(removable.Count)];
        var currencies = RogueBalanceConfig.AllTokenAffectionIds;
        run.Shop.RemovalCandidateGirlId = chosenGirlId;
        run.Shop.RemovalCurrencyId = currencies[rng.Next(currencies.Count)];
        run.Shop.RemovalBasePrice = RogueBalanceConfig.SHOP_REMOVAL_PRICE;
    }

    private static List<IRoguePassiveGift> GetAvailablePassivePool(RogueProfileData profile)
    {
        var pool = new List<IRoguePassiveGift>();
        var allPassives = RogueModInterface.PassiveGifts.All;
        for (var i = 0; i < allPassives.Count; i++)
        {
            if (allPassives[i].IsUnlocked(profile))
            {
                pool.Add(allPassives[i]);
            }
        }
        return pool;
    }

    private static RogueShopOffer CreateSmoothieOffer(string offerId, RelativeId tokenAffectionId)
    {
        var itemId = tokenAffectionId == PuzzleAffectionId.Talent ? Items.SmoothieTalent
            : tokenAffectionId == PuzzleAffectionId.Flirtation ? Items.SmoothieFlirtation
            : tokenAffectionId == PuzzleAffectionId.Romance ? Items.SmoothieRomance
            : Items.SmoothieSexuality;

        var traitName = GetTokenDisplayName(tokenAffectionId);
        return new RogueShopOffer
        {
            OfferId = offerId,
            HandlerId = ShopOfferTypes.Smoothie,
            ItemId = itemId,
            CurrencyId = tokenAffectionId,
            BasePrice = RogueBalanceConfig.SMOOTHIE_PRICE,
            DisplayName = $"{traitName} Smoothie",
            Description = $"Permanently upgrades {traitName} scoring for this run."
        };
    }

    private static RogueShopOffer CreateFoodOffer(string offerId, IReadOnlyList<RelativeId> currencies, Random rng)
    {
        var consumables = RogueModInterface.Consumables.All;
        var consumable = consumables[rng.Next(consumables.Count)];
        var currency = currencies[rng.Next(currencies.Count)];

        return new RogueShopOffer
        {
            OfferId = offerId,
            HandlerId = ShopOfferTypes.Food,
            ItemId = consumable.Id,
            CurrencyId = currency,
            BasePrice = consumable.Price,
            DisplayName = consumable.DisplayName,
            Description = consumable.Description
        };
    }

    private static RogueShopOffer CreatePassiveOffer(string offerId, IRoguePassiveGift passive, RelativeId currency)
    {
        return new RogueShopOffer
        {
            OfferId = offerId,
            HandlerId = ShopOfferTypes.PassiveGift,
            ItemId = passive.Id,
            CurrencyId = currency,
            BasePrice = passive.Price,
            DisplayName = passive.Name,
            Description = passive.Description
        };
    }

    public static string GetTokenDisplayName(RelativeId tokenAffectionId)
    {
        if (tokenAffectionId == PuzzleAffectionId.Talent) return "Talent";
        if (tokenAffectionId == PuzzleAffectionId.Flirtation) return "Flirtation";
        if (tokenAffectionId == PuzzleAffectionId.Romance) return "Romance";
        if (tokenAffectionId == PuzzleAffectionId.Sexuality) return "Sexuality";
        return "Token";
    }

    public static string GetTokenShortTag(RelativeId tokenAffectionId)
    {
        if (tokenAffectionId == PuzzleAffectionId.Talent) return "Tal";
        if (tokenAffectionId == PuzzleAffectionId.Flirtation) return "Flr";
        if (tokenAffectionId == PuzzleAffectionId.Romance) return "Rom";
        if (tokenAffectionId == PuzzleAffectionId.Sexuality) return "Sex";
        return "Cur";
    }
}
