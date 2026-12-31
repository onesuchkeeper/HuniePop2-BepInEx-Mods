using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for built-in Rogue Date stacking challenges.
/// </summary>
public static class Challenges
{
    public static RelativeId FourWings => new(Plugin.ModId, 0);
    public static RelativeId LeanReserves => new(Plugin.ModId, 1);
    public static RelativeId SteepEscalation => new(Plugin.ModId, 2);
    public static RelativeId ShortRest => new(Plugin.ModId, 3);
}
