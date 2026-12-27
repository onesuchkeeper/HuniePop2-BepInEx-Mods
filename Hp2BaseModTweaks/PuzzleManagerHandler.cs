using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace Hp2BaseModTweaks;

internal static class PuzzleManagerHandler
{
    public static void OnPostPuzzleRoundOver(PostPuzzleRoundOverArgs args)
    {
        if (args.PuzzleState is PuzzleStateBoss
            && args.IsBonusRound
            && Game.Persistence.playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING)
        {
            var moxieFile = GetPlayerFileGirl(Game.Persistence.playerFile, ModInterface.GameData.GetGirl(GirlId.Moxie));
            moxieFile.playerMet = true;
            moxieFile.UnlockOutfit(0);
            moxieFile.UnlockHairstyle(0);
            var unlocked = StyleUnlockUtility.UnlockRandomStyle(moxieFile, false);

            var jewnFile = GetPlayerFileGirl(Game.Persistence.playerFile, ModInterface.GameData.GetGirl(GirlId.Jewn));
            jewnFile.playerMet = true;
            jewnFile.UnlockOutfit(0);
            jewnFile.UnlockHairstyle(0);
            StyleUnlockUtility.UnlockRandomStyle(jewnFile, unlocked);

            var kyuFile = GetPlayerFileGirl(Game.Persistence.playerFile, ModInterface.GameData.GetGirl(GirlId.Kyu));
            kyuFile.playerMet = true;
            kyuFile.UnlockOutfit(1);
            kyuFile.UnlockHairstyle(1);
            StyleUnlockUtility.UnlockRandomStyle(kyuFile, true);
        }
    }

    private static PlayerFileGirl GetPlayerFileGirl(PlayerFile playerFile, GirlDefinition girlDef)
    {
        if (girlDef == null)
        {
            return null;
        }

        for (var i = 0; i < playerFile.girls.Count; i++)
        {
            if (playerFile.girls[i].girlDefinition == girlDef)
            {
                return playerFile.girls[i];
            }
        }

        var playerFileGirl = new PlayerFileGirl(girlDef);
        playerFileGirl.hairstyleIndex = girlDef.defaultHairstyleIndex;
        playerFileGirl.outfitIndex = girlDef.defaultOutfitIndex;

        playerFile.girls.Add(playerFileGirl);

        return playerFileGirl;
    }
}
