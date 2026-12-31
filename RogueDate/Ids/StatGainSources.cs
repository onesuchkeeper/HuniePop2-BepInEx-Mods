using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for sources of token stat level gains in Rogue Date.
/// </summary>
public static class StatGainSources
{
    public static RelativeId Talk => new(Plugin.ModId, 0);
    public static RelativeId Smoothie => new(Plugin.ModId, 1);
}
