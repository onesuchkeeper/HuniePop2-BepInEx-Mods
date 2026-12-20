namespace Hp2BaseMod;

public class ShoesItemHandler : IItemGiftHandler
{
    public bool TryGetDirectGiftGiveError(out string errorStr)
    {
        errorStr = null;
        return false;
    }

    public bool CanGive(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, PlayerFileGirl fileGirl, bool altGirl)
    {
        if (!girl.Core.shoesItemDefs.Contains(item.Core) 
            || fileGirl.receivedShoes.Contains(girl.Core.shoesItemDefs.IndexOf(item.Core)) 
            || fileGirl.receivedShoes.Count > fileGirl.learnedBaggage.Count)
        {
            return false;
        }

        if (statusGirl.stamina <= 0)
        {
            return false;
        }

        return true;
    }

    public void OnGiveFailed(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, UiDoll doll)
    {
        if (!item.Core.noStaminaCost && statusGirl.stamina <= 0)
        {
            doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.StaminaInsufficient), DialogLineFormat.PASSIVE, -1);
            return;
        }

        doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.ShoesReject), DialogLineFormat.PASSIVE, -1);
    }

    public string OnGiveSucceed(ExpandedItemDefinition item, 
        UiDoll doll, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl playerFileGirl, 
        bool isAltGirl)
    {
        var preGiveLevel = Game.Persistence.playerFile.GetStyleLevel(false);
        playerFileGirl.ReceiveShoes(item.Core);
        var postGiveLevel = Game.Persistence.playerFile.GetStyleLevel(false);
        var text = "+1 Style EXP";
        if (postGiveLevel != preGiveLevel)
        {
            doll.notificationBox.Show("Style Level " + postGiveLevel.ToString() + " achieved!", 0f, false);
        }
        doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.ShoesAccept), DialogLineFormat.PASSIVE, -1);

        Game.Persistence.playerFile.relationshipPoints++;
        playerFileGirl.relationshipPoints++;
        if (!item.Core.noStaminaCost)
        {
            Game.Session.Puzzle.puzzleStatus.GetExpansion().AddResourceValue(PuzzleResourceId.Stamina, -1, isAltGirl);
        }

        return text;
    }

    public int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition)
    {
        return !item.noStaminaCost
            && Game.Session.Gift.CheckGiveCondition(girlDefinition, item)
                ? 1
                : 0;
    }
}
