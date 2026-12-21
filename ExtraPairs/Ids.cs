using Hp2BaseMod;

namespace ExtraPairs;

/// <summary>
/// Stable RelativeIds owned by ExtraPairs.
/// </summary>
public static class Ids
{
    public static class Pairs
    {
        public static RelativeId TiffanyAudrey => new RelativeId(Plugin.ModId, 0);
    }

    public static class Photos
    {
        public static RelativeId TiffanyAudrey => new RelativeId(Plugin.ModId, 0);
    }

    public static class Cutscenes
    {
        public static RelativeId TiffanyAudreyIntro => new RelativeId(Plugin.ModId, 0);
        public static RelativeId TiffanyAudreyAttract => new RelativeId(Plugin.ModId, 1);
        public static RelativeId TiffanyAudreyPreSex => new RelativeId(Plugin.ModId, 2);
        public static RelativeId TiffanyAudreyPostSex => new RelativeId(Plugin.ModId, 3);
    }

    public static class DialogTriggers
    {
        public static RelativeId AddictLockedMatch => new RelativeId(Plugin.ModId, 100);
        public static RelativeId PerfectionistTriggered => new RelativeId(Plugin.ModId, 101);
    }
}
