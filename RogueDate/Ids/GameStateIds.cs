using Hp2BaseMod;

namespace RogueDate.Ids;

public static class GameStateIds
{
    public static RelativeId Holodeck => _holodeck;
    private static readonly RelativeId _holodeck = new(Plugin.ModId, 0);
}
