using Hp2BaseMod;

namespace RogueDate.Ids;

public static class Cutscenes
{
    public static RelativeId CelesteIntro => new(Plugin.ModId, 0);
    public static RelativeId RogueBossIntro => new(Plugin.ModId, 1);
    public static RelativeId RogueBossSuccess => new(Plugin.ModId, 2);
    public static RelativeId RogueBossNewRound => new(Plugin.ModId, 3);
    public static RelativeId RogueBossBonusNewRound => new(Plugin.ModId, 4);
    public static RelativeId RogueBossBonusSuccess => new(Plugin.ModId, 5);
    public static RelativeId RogueBossFailure => new(Plugin.ModId, 6);
    public static RelativeId RogueSilentSkip => new(Plugin.ModId, 7);
}
