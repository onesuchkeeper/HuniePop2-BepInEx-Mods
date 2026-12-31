using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for built-in Rogue Date round actions.
/// </summary>
public static class Actions
{
    public static RelativeId Rest => new(Plugin.ModId, 0);
    public static RelativeId Talk => new(Plugin.ModId, 1);
}
