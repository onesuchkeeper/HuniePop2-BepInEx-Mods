using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for built-in Rogue Date encounter types.
/// </summary>
public static class DateTypes
{
    public static RelativeId Single => new(Plugin.ModId, 0);
    public static RelativeId Double => new(Plugin.ModId, 1);
    public static RelativeId BossGauntlet => new(Plugin.ModId, 2);
}
