using UnityEngine;

namespace Hp2BaseMod;

public class SmoothieItemHandler : IItemGiftHandler
{
    private readonly RelativeId _affectionId;
    public SmoothieItemHandler(RelativeId affectionId)
    {
        _affectionId = affectionId;
    }

    public bool TryGetDirectGiftGiveError(out string errorStr)
    {
        errorStr = null;
        return false;
    }

    public bool CanGive(ExpandedItemDefinition item, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl fileGirl, 
        bool altGirl)
    {
        if (item.Affection == girl.LeastFavAffection
            || Game.Persistence.playerFile.GetAffectionLevelExp(_affectionId, false) >= 24
            || statusGirl.stamina <= 0)
        {
            return false;
        }

        return true;
    }

    public string OnGiveSucceed(ExpandedItemDefinition item, 
        UiDoll doll, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl playerFileGirl, 
        bool isAltGirl)
    {
        var initialLevel = Game.Persistence.playerFile.GetAffectionLevel(_affectionId, false);
        var expAmount = Mathf.Min(
            (_affectionId == girl.FavAffection.Id) 
                ? 2
                : 1,
            24 - Game.Persistence.playerFile.GetAffectionLevelExp(_affectionId, false));
        Game.Persistence.playerFile.AddAffectionLevelExp(_affectionId, expAmount);
        var updatedLevel = Game.Persistence.playerFile.GetAffectionLevel(_affectionId, false);
        var text = string.Concat(
        [
            "+",
            expAmount.ToString(),
            " ",
            StringUtils.Titleize(item.Affection.Name),
            " EXP"
        ]);

        if (updatedLevel != initialLevel)
        {
            doll.notificationBox.Show(StringUtils.Titleize(item.Affection.Name) + " Level " + updatedLevel.ToString() + " achieved!", 0f, false);
        }
        doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.SmoothieAccept), DialogLineFormat.PASSIVE, -1);

        Game.Persistence.playerFile.relationshipPoints++;
        playerFileGirl.relationshipPoints++;
        if (!item.Core.noStaminaCost)
        {
            Game.Session.Puzzle.puzzleStatus.GetExpansion().AddResourceValue(PuzzleResourceId.Stamina, -1, isAltGirl);
        }

        return text;
    }

    public void OnGiveFailed(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, UiDoll doll)
    {
        if (item.Affection != girl.LeastFavAffection 
            && Game.Persistence.playerFile.GetAffectionLevelExp(_affectionId, false) >= 24)
        {
            doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.SmoothieFull), DialogLineFormat.PASSIVE, -1);
            return;
        }

        doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.SmoothieReject), DialogLineFormat.PASSIVE, -1);
    }

    public int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition)
    {
        return !item.noStaminaCost
            && Game.Session.Gift.CheckGiveCondition(girlDefinition, item)
                ? 1
                : 0;
    }
}
