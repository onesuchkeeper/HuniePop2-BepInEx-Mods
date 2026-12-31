using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using RogueDate.Ids;

namespace RogueDate.Content.Items;

/// <summary>
/// Registers Rogue Date's passive gifts, consumables, smoothies, and custom baggage items as
/// ItemDefinitions isolated from base-game store and gifting pools.
/// </summary>
internal static class RogueItemRegistry
{
    private static readonly RelativeId[] ALL_ROGUE_ITEM_IDS =
    {
        Ids.Items.ShoppingBag,
        Ids.Items.Locket,
        Ids.Items.Glue,
        Ids.Items.Coffee,
        Ids.Items.BonkHammer,
        Ids.Items.SmoothieTalent,
        Ids.Items.SmoothieFlirtation,
        Ids.Items.SmoothieRomance,
        Ids.Items.SmoothieSexuality,
        Ids.Items.FoodReserveBoost,
        Ids.Items.FoodInDateBoost,
        Ids.Items.FoodEasyGoal,
        Ids.Items.FoodStartingSpark,
        Ids.Items.ReserveMovesPack,
        Ids.Items.BaggageHighMaintenance,
        Ids.Items.BaggageStageFright
    };

    public static void RegisterAll()
    {
        // Passive date gifts (Section 5) using verified HP2 sprite names
        RegisterMisc(Ids.Items.ShoppingBag, "Shopping Bag", "Dating her refreshes and discounts the shop.", "Passive Gift", 5, "item_unique_fancy_handbag", "Rogue Date");
        RegisterMisc(Ids.Items.Locket, "Locket", "Holder only appears alongside compatible girls.", "Passive Gift", 5, "item_unique_clutch_purse", "Rogue Date");
        RegisterMisc(Ids.Items.Glue, "Soul Glue", "Holder and her current partner only appear together.", "Passive Gift", 5, "item_unique_chibi_figurine", "Rogue Date");
        RegisterMisc(Ids.Items.Coffee, "Hot Coffee", "Holder always starts double dates at 6/6 stamina.", "Passive Gift", 5, "item_unique_japanese_candy", "Rogue Date");
        RegisterMisc(Ids.Items.BonkHammer, "Bonk Hammer", "Removes holder from the pool after this round.", "Passive Gift", 5, "item_unique_drum_sticks", "Rogue Date");

        // Shop consumables & smoothies so every shop offer renders an authentic HP2 UiTooltipItem
        RegisterMisc(Ids.Items.SmoothieTalent, "Talent Smoothie", "Permanently upgrades Talent token scoring for this run (2x XP on favorite).", "Smoothie", 2, "item_smoothie_talent", "Give to a girl");
        RegisterMisc(Ids.Items.SmoothieFlirtation, "Flirtation Smoothie", "Permanently upgrades Flirtation token scoring for this run (2x XP on favorite).", "Smoothie", 2, "item_smoothie_flirtation", "Give to a girl");
        RegisterMisc(Ids.Items.SmoothieRomance, "Romance Smoothie", "Permanently upgrades Romance token scoring for this run (2x XP on favorite).", "Smoothie", 2, "item_smoothie_romance", "Give to a girl");
        RegisterMisc(Ids.Items.SmoothieSexuality, "Sexuality Smoothie", "Permanently upgrades Sexuality token scoring for this run (2x XP on favorite).", "Smoothie", 2, "item_smoothie_sexuality", "Give to a girl");

        RegisterMisc(Ids.Items.FoodReserveBoost, "Cosmic Ration", "+6 Reserve Moves immediately.", "Consumable", 1, "item_food_bento_box", "Instant Boost");
        RegisterMisc(Ids.Items.FoodInDateBoost, "Energy Gel", "+4 In-Date Moves on your next date.", "Consumable", 1, "item_food_cotton_candy", "Next Date");
        RegisterMisc(Ids.Items.FoodEasyGoal, "Holo-Mint", "-20% Affection Goal on your next date.", "Consumable", 1, "item_food_candy_necklace", "Next Date");
        RegisterMisc(Ids.Items.FoodStartingSpark, "Spark Fizz", "Start your next date with +20 Passion and +10 Sentiment.", "Consumable", 1, "item_food_cupcake", "Next Date");
        RegisterMisc(Ids.Items.ReserveMovesPack, "+3 Moves", "Adds +3 moves to your shared Reserve pool.", "Reserve Moves", 3, "token_joy", "Instant Boost");

        // Baggage definitions linked to scripted ailments (Section 5.1)
        RegisterBaggageItem(
            Ids.Items.BaggageHighMaintenance,
            "High Maintenance",
            "Harder to date after each completed date with her; bonus Affection multiplier against the Nymphojinn.",
            Ids.Ailments.HighMaintenance);

        RegisterBaggageItem(
            Ids.Items.BaggageStageFright,
            "Stage Fright",
            "Extra Sentiment and Passion on normal dates; reduced resources in the Nymphojinn Gauntlet.",
            Ids.Ailments.StageFright);
    }

    /// <summary>
    /// Ensures registered Rogue Date items use ItemType.MISC (rather than default 0 = FRUIT)
    /// and never enter vanilla store or gifting pools.
    /// </summary>
    public static void EnforceBaseGameIsolation()
    {
        if (ModInterface.GameData == null) return;

        foreach (var id in ALL_ROGUE_ITEM_IDS)
        {
            var item = ModInterface.GameData.GetItem(id);
            if (item == null) continue;

#pragma warning disable HP001 // Deprecated member usage
            item.itemType = ItemType.MISC;
#pragma warning restore HP001
            item.storeSectionPreference = false;
            item.storeCost = 0;
        }
    }

    private static void RegisterMisc(
        RelativeId id,
        string name,
        string description,
        string categoryPrefix,
        int tooltipColorIndex,
        string internalSpriteName,
        string costDesc)
    {
        ModInterface.DataMod.AddDataMod(new ItemDataMod(id, InsertStyle.replace)
        {
            ItemName = name,
            ItemDescription = description,
            CategoryPrefix = categoryPrefix,
            CategoryDescription = "Rogue Date",
            CostDescription = costDesc,
            IsPerishable = false,
            TooltipColorIndex = tooltipColorIndex,
            ItemStoreHandlerId = ItemTypeId.Misc,
            ItemSpriteInfo = new SpriteInfoInternal(internalSpriteName)
        });
    }

    private static void RegisterBaggageItem(RelativeId id, string name, string description, RelativeId ailmentId)
    {
        ModInterface.DataMod.AddDataMod(new ItemDataMod(id, InsertStyle.replace)
        {
            ItemName = name,
            ItemDescription = description,
            CategoryPrefix = "Baggage",
            CategoryDescription = "Rogue Date",
            IsPerishable = false,
            TooltipColorIndex = 6,
            ItemStoreHandlerId = ItemTypeId.Misc,
            AilmentDefinitionID = ailmentId,
            ItemSpriteInfo = new SpriteInfoInternal("EmptySprite")
        });
    }
}
