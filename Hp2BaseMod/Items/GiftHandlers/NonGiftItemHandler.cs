namespace Hp2BaseMod;

public class NonGiftItemHandler : IItemGiftHandler
{
    public virtual bool TryGetDirectGiftGiveError(out string errorStr)
    {
        errorStr = null;
        return false;
    }

    public bool CanGive(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, PlayerFileGirl fileGirl, bool altGirl) 
        => false;

    public void OnGiveFailed(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, UiDoll doll)
    {
        //noop
    }

    public string OnGiveSucceed(ExpandedItemDefinition item, 
        UiDoll doll, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl playerFileGirl, 
        bool isAltGirl)
    {
        ModInterface.Log.Error("Give succeeded on Non-Gift item");
        return null;
    }

    public int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition) => -1;
}
