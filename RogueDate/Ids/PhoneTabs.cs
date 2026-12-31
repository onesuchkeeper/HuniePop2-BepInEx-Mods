using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for built-in Rogue Date cellphone dock tabs.
/// </summary>
public static class PhoneTabs
{
    public static RelativeId Shop => new(Plugin.ModId, 0);
    public static RelativeId Girls => new(Plugin.ModId, 1);
    public static RelativeId Inspector => new(Plugin.ModId, 2);
    public static RelativeId Stats => new(Plugin.ModId, 3);
}
