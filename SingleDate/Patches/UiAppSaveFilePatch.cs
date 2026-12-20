using Hp2BaseMod;

namespace SingleDate;

internal static class UiAppSaveFileHandler
{
    /// <summary>The label is the names of both girls in the pair, for single pairs it's replaced with just the real girl's name.</summary>
    public static bool Refresh(UiAppSaveFile __instance, PlayerFile playerFile)
    {
        if (playerFile == null
            || !playerFile.started
            || !State.IsSingle(playerFile.girlPairDefinition))
        {
            return false;
        }

        __instance.bitPair.Populate(playerFile.girlPairDefinition.girlDefinitionTwo.girlName);
        return true;
    }
}
