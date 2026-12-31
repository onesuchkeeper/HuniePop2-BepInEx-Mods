using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for built-in Rogue Date shop offer handlers.
/// </summary>
public static class ShopOfferTypes
{
    public static RelativeId Smoothie => new(Plugin.ModId, 0);
    public static RelativeId Food => new(Plugin.ModId, 1);
    public static RelativeId DateGift => new(Plugin.ModId, 2);
    public static RelativeId PassiveGift => new(Plugin.ModId, 3);
    public static RelativeId ReserveMoves => new(Plugin.ModId, 4);
}
