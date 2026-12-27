namespace Hp2BaseMod;

/// <summary>
/// Evaluates custom prerequisites for giving an item to a girl during a date.
/// </summary>
public interface IItemGiveCondition
{
    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="item"/> can be given to <paramref name="girl"/>.
    /// </summary>
    bool CanGive(
        ExpandedItemDefinition item,
        ExpandedGirlDefinition girl,
        PuzzleStatusGirl statusGirl,
        PlayerFileGirl fileGirl,
        bool altGirl);
}

/// <summary>
/// Shared helper for evaluating item give conditions, avoiding duplicated switch logic across food handlers.
/// </summary>
public static class ItemGiveConditionUtility
{
    /// <summary>
    /// Evaluates <see cref="ExpandedItemDefinition.GiveCondition"/> if present, otherwise evaluates
    /// vanilla <see cref="ItemDefinition.giveConditionType"/> and <see cref="ItemDefinition.abilityDefinition"/>.
    /// </summary>
    public static bool CanGive(
        ExpandedItemDefinition item,
        ExpandedGirlDefinition girl,
        PuzzleStatusGirl statusGirl,
        PlayerFileGirl fileGirl,
        bool altGirl)
    {
        if (item.GiveCondition != null)
        {
            return item.GiveCondition.CanGive(item, girl, statusGirl, fileGirl, altGirl);
        }

        switch (item.Core.giveConditionType)
        {
            case ItemGiveConditionType.BAGGAGE:
                return fileGirl.learnedBaggage.Count > 0;
            case ItemGiveConditionType.UNIQUE_GIFTS:
                return fileGirl.receivedUniques.Count > 0;
            case ItemGiveConditionType.SHOES:
                return fileGirl.receivedShoes.Count > 0;
            case ItemGiveConditionType.PASSION:
                return Game.Session.Puzzle.puzzleStatus.GetExpansion().GetResourceValue(PuzzleResourceId.Passion, altGirl, false) > 0;
            case ItemGiveConditionType.SENTIMENT:
                return Game.Session.Puzzle.puzzleStatus.GetExpansion().GetResourceValue(PuzzleResourceId.Sentiment, altGirl, false) > 0;
            case ItemGiveConditionType.TALENT_LVL:
                return Game.Persistence.playerFile.GetAffectionLevel(PuzzleAffectionType.TALENT, true) > 0;
            case ItemGiveConditionType.FLIRTATION_LVL:
                return Game.Persistence.playerFile.GetAffectionLevel(PuzzleAffectionType.FLIRTATION, true) > 0;
            case ItemGiveConditionType.ROMANCE_LVL:
                return Game.Persistence.playerFile.GetAffectionLevel(PuzzleAffectionType.ROMANCE, true) > 0;
            case ItemGiveConditionType.SEXUALITY_LVL:
                return Game.Persistence.playerFile.GetAffectionLevel(PuzzleAffectionType.SEXUALITY, true) > 0;
        }

        if (item.Core.abilityDefinition == null) return true;
        return Game.Session.Ability.PerformAbility(item.Core.abilityDefinition, altGirl, null);
    }
}
