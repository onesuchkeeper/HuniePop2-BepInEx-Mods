using System;
using System.Collections.Generic;
using Hp2BaseMod;

namespace RogueDate.Data;

/// <summary>
/// Single purchasable entry in the Rogue Date shop.
/// </summary>
[Serializable]
public sealed class RogueShopOffer
{
    public string OfferId { get; set; }
    public RelativeId HandlerId { get; set; }
    public RelativeId ItemId { get; set; }
    public RelativeId CurrencyId { get; set; }
    public int BasePrice { get; set; }
    public int MovesAmount { get; set; }
    public bool Sold { get; set; }
    public string DisplayName { get; set; }
    public string Description { get; set; }

    public int GetEffectivePrice(int discountPercent)
        => RogueBalanceConfig.ApplyDiscount(BasePrice, discountPercent);
}

/// <summary>
/// Persistent shop state within a Rogue Date run.
/// </summary>
[Serializable]
public sealed class RogueShopState
{
    public int DatesUntilRestock { get; set; } = RogueBalanceConfig.DATES_PER_SHOP_RESTOCK;
    public int DiscountPercent { get; set; }
    public List<RogueShopOffer> Stock { get; set; } = new();

    public RelativeId? RemovalCandidateGirlId { get; set; }
    public RelativeId RemovalCurrencyId { get; set; }
    public int RemovalBasePrice { get; set; } = RogueBalanceConfig.SHOP_REMOVAL_PRICE;
    public bool RemovalPurchased { get; set; }

    public void Clean()
    {
        Stock ??= new List<RogueShopOffer>();
        if (DatesUntilRestock < 0 || DatesUntilRestock > RogueBalanceConfig.DATES_PER_SHOP_RESTOCK)
        {
            DatesUntilRestock = RogueBalanceConfig.DATES_PER_SHOP_RESTOCK;
        }
    }
}
