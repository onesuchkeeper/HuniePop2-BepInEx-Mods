namespace Hp2BaseMod;

public interface IItemGiftHandler
{
    bool CanGive(ExpandedItemDefinition item, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl fileGirl, 
        bool altGirl);
    string OnGiveSucceed(ExpandedItemDefinition item, 
        UiDoll doll, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl playerFileGirl, 
        bool isAltGirl);
    void OnGiveFailed(ExpandedItemDefinition item, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        UiDoll doll);

    bool TryGetDirectGiftGiveError(out string errorStr);
    int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition);
}