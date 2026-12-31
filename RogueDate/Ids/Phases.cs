using Hp2BaseMod;

namespace RogueDate.Ids;

/// <summary>
/// Identifiers for built-in Rogue Date round phases.
/// </summary>
public static class Phases
{
    public static RelativeId LocationSelect => new(Plugin.ModId, 0);
    public static RelativeId Rap => new(Plugin.ModId, 1);
    public static RelativeId Actions => new(Plugin.ModId, 2);
    public static RelativeId Shop => new(Plugin.ModId, 3);
    public static RelativeId DateChoice => new(Plugin.ModId, 4);
    public static RelativeId InPuzzle => new(Plugin.ModId, 5);
    public static RelativeId PostSoloRemoval => new(Plugin.ModId, 6);
    public static RelativeId RelicChoice => new(Plugin.ModId, 7);
    public static RelativeId BossGauntlet => new(Plugin.ModId, 8);
    public static RelativeId RunSummary => new(Plugin.ModId, 9);
}
