using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: +2 extra Fruit per girl after every date, and -15% Shop prices.
/// </summary>
public sealed class GoldenLedgerRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.GoldenLedger;
    public override string Name => "Golden Ledger";
    public override string Category => "Economy";
    public override string ShortBadge => "EC";
    public override string Description => "Earn +2 extra Fruit per girl after every date, and -15% Shop prices.";
    public override uint BadgeColorRgba => 0xFFD455FF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.CalculateShopDiscount += args => args.DiscountPercent += RogueBalanceConfig.GOLDEN_LEDGER_DISCOUNT_PERCENT;
        events.CalculatePostDateFruits += args => args.FruitCount += RogueBalanceConfig.GOLDEN_LEDGER_BONUS_FRUITS;
    }
}
