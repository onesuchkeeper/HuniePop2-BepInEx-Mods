using Hp2BaseMod;
using RogueDate.Modding;

namespace RogueDate.Ids;

public static class Items
{
    // Passive date gifts (Design Doc Section 5)
    public static RelativeId ShoppingBag => new(Plugin.ModId, 1);
    public static RelativeId Locket => new(Plugin.ModId, 2);
    public static RelativeId Glue => new(Plugin.ModId, 3);
    public static RelativeId Coffee => new(Plugin.ModId, 4);
    public static RelativeId BonkHammer => new(Plugin.ModId, 5);

    // Run smoothies (upgrade run-wide token stats)
    public static RelativeId SmoothieTalent => new(Plugin.ModId, 10);
    public static RelativeId SmoothieFlirtation => new(Plugin.ModId, 11);
    public static RelativeId SmoothieRomance => new(Plugin.ModId, 12);
    public static RelativeId SmoothieSexuality => new(Plugin.ModId, 13);

    // Run foods (immediate / next-date buffs)
    public static RelativeId FoodReserveBoost => new(Plugin.ModId, 20);
    public static RelativeId FoodInDateBoost => new(Plugin.ModId, 21);
    public static RelativeId FoodEasyGoal => new(Plugin.ModId, 22);
    public static RelativeId FoodStartingSpark => new(Plugin.ModId, 23);
    public static RelativeId ReserveMovesPack => new(Plugin.ModId, 24);

    // Rogue Date baggage items (linked to High Maintenance & Stage Fright ailments)
    public static RelativeId BaggageHighMaintenance => new(Plugin.ModId, 30);
    public static RelativeId BaggageStageFright => new(Plugin.ModId, 31);

    public static bool IsPassiveGift(RelativeId id)
        => RogueModInterface.PassiveGifts.Contains(id);
}
