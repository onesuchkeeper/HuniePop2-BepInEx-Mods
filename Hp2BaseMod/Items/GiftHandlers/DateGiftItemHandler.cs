namespace Hp2BaseMod;

public class DateGiftItemHandler : IItemGiftHandler
{
    public bool TryGetDirectGiftGiveError(out string errorStr)
    {
        errorStr = "Date gifts can't be given directly from the HunieBee.";
        return true;
    }

    public bool CanGive(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, PlayerFileGirl fileGirl, bool altGirl)
    {
        if (ModInterface.GameState.CurrentState.Id != GameStateId.Puzzle
            && item.Core.difficulty != Game.Persistence.playerFile.settingDifficulty
            || Game.Session.Ailment.Trigger(item.Core).blockGift)
        {
            return false;
        }

        if (item.Core.dateGiftAilment && item.Core.ailmentDefinition != null 
            && !statusGirl.HasAilment(item.Core.ailmentDefinition))
        {
            return true;
        }

        //TODO, split ability preforming from able-to-preform validation
        if (!item.Core.dateGiftAilment && item.Core.abilityDefinition != null 
            && Game.Session.Ability.PerformAbility(item.Core.abilityDefinition, altGirl, null))
        {
            return true;
        }

        return false;
    }

    public void OnGiveFailed(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, UiDoll doll)
    {
        doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.DateGiftReject), DialogLineFormat.UNCHECKED, -1);
    }

    public string OnGiveSucceed(ExpandedItemDefinition item, 
        UiDoll doll, 
        ExpandedGirlDefinition girl, 
        PuzzleStatusGirl statusGirl, 
        PlayerFileGirl playerFileGirl, 
        bool isAltGirl)
    {
        Game.Session.Puzzle.puzzleStatus.AddResourceValue(PuzzleResourceType.SENTIMENT, -item.Core.GetUseCost(), isAltGirl);
        if (item.Core.dateGiftType == ItemDateGiftType.HYGIENE && !doll.soulGirlDefinition.specialCharacter)
        {
            doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.DateGiftWeird), DialogLineFormat.UNCHECKED, -1);
        }
        else if (item.Core.dateGiftType == ItemDateGiftType.SEX_TOYS && !doll.soulGirlDefinition.specialCharacter)
        {
            doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.DateGiftSexy), DialogLineFormat.UNCHECKED, -1);
        }
        else
        {
            doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.DateGiftAccept), DialogLineFormat.UNCHECKED, -1);
        }
        Game.Session.Ailment.Trigger(AilmentTriggerType.POST_GIFT, null);
        Game.Session.Cutscenes.standbyProceed = true;
        return null;
    }

    public int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition)
    {
        return !item.noStaminaCost
            && Game.Session.Gift.CheckGiveCondition(girlDefinition, item)
                ? 1
                : 0;
    }
}
