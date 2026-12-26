using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace SingleDate;

/// <summary>
/// The sensitivity smoothie, a store item the player gives to a girl in the sim to earn sensitivity EXP, plus the
/// two display only items (EXP and level) used for the sensitivity tooltips. Ids are local to this mod.
/// </summary>
[DataMod(typeof(ItemDefinition))]
internal sealed class ItemSensitivitySmoothie : ItemDataMod
{
    /// <summary>The smoothie the player buys and gives.</summary>
    public static RelativeId SmoothieId => _smoothieId;
    private static readonly RelativeId _smoothieId = new RelativeId(Plugin.ModId, 0);

    /// <summary>Display only item, the tooltip for sensitivity EXP.</summary>
    public static RelativeId Exp => _expId;
    private static readonly RelativeId _expId = new RelativeId(Plugin.ModId, 1);

    /// <summary>Display only item, the plate for the current sensitivity level.</summary>
    public static RelativeId Level => _levelId;
    private static readonly RelativeId _levelId = new RelativeId(Plugin.ModId, 2);

    private static SpriteInfoSprite CreateSpriteInfo()
        => new SpriteInfoSprite(Plugin.AssetBundle.LoadAsset<Sprite>("item_smoothie_sensitivity"));

    /// <summary>Initializes the sensitivity smoothie item data mod.</summary>
    public ItemSensitivitySmoothie() : base(SmoothieId, InsertStyle.replace)
    {
        ItemSpriteInfo = CreateSpriteInfo();
        ItemName = "Sensitivity Smoothie";
        ItemDescription = "+1 [[broken]@Sensitivity] EXP.";
        // Tooltip color 6 is shared by all the sensitivity items so they match.
        TooltipColorIndex = 6;
        StoreCost = 5;
        CategoryPrefix = "Smoothie";
        CategoryDescription = "Sensitivity";
        IsPerishable = true;
        // Uses the base game's energy definition 6.
        EnergyDefinitionID = new RelativeId(-1, 6);
        // No store section preference.
        StoreSectionPreference = false;
        ItemGiftHandlerId = ItemGiftHandlers.SensitivitySmoothie;
        ItemStoreHandlerId = ItemTypeId.Smoothie;
    }

    /// <summary>Display only item, the tooltip for sensitivity EXP.</summary>
    [DataMod(typeof(ItemDefinition))]
    internal sealed class ExpItemDataMod : ItemDataMod
    {
        public ExpItemDataMod() : base(Exp, InsertStyle.replace)
        {
            ItemSpriteInfo = CreateSpriteInfo();
            ItemName = "Sensitivity EXP";
            ItemDescription = "Earn [[broken]@Sensitivity] EXP by giving [[broken]@Sensitivity] smoothies to girls.";
            TooltipColorIndex = 6;
            CategoryDescription = "+(NUM0) EXP until Level (NUM1)";
        }
    }

    /// <summary>Display only item, the plate for the current sensitivity level.</summary>
    [DataMod(typeof(ItemDefinition))]
    internal sealed class LevelItemDataMod : ItemDataMod
    {
        public LevelItemDataMod() : base(Level, InsertStyle.replace)
        {
            ItemName = "Sensitivity Level (LEVEL)";
            ItemDescription = "[[broken]@Broken Heart] token matches will yield [[broken]-(13-(NUM0))%] Affection.";
            TooltipColorIndex = 6;
            CategoryPrefix = "Affection Level";
            CategoryDescription = "Sensitivity";
        }
    }

    /// <summary>
    /// Handles giving the smoothie. Giving one adds one sensitivity EXP and costs the girl a stamina, and is only
    /// allowed in the sim while the girl has stamina and sensitivity isn't maxed.
    /// </summary>
    internal class GiftHandler : IItemGiftHandler
    {
        /// <summary>True in the sim, when the girl has stamina and sensitivity isn't maxed.</summary>
        public bool CanGive(ExpandedItemDefinition item, 
            ExpandedGirlDefinition girl, 
            PuzzleStatusGirl statusGirl, 
            PlayerFileGirl fileGirl, 
            bool altGirl)
        {
            var state = ModInterface.GameState.CurrentState;
            
            if (state is IPuzzleState
                || Game.Session.Location.currentGirlPair == null
                || State.SaveFile.SensitivityExp >= State.MaxSensitivityExp
                || statusGirl.stamina <= 0)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Adds one EXP, announces the new level when one is reached, adds a relationship point to the player file and the
        /// girl, and takes one of the girl's stamina (unless the item has no stamina cost). Returns the text shown for the gift.
        /// </summary>
        public string OnGiveSucceed(ExpandedItemDefinition item, 
            UiDoll doll, 
            ExpandedGirlDefinition girl, 
            PuzzleStatusGirl statusGirl, 
            PlayerFileGirl playerFileGirl, 
            bool isAltGirl)
        {
            var text = "+1 Sensitivity EXP";

            var affectionLevel = State.GetSensitivityLevel();

            State.SaveFile.SensitivityExp++;

            var updatedAffectionLevel = State.GetSensitivityLevel();
            if (updatedAffectionLevel != affectionLevel)
            {
                doll.notificationBox.Show($"Sensitivity Level {updatedAffectionLevel + 1} achieved!", 0f, false);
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

        /// <summary>Plays the girl's "too full" line when sensitivity is maxed, otherwise her reject line.</summary>
        public void OnGiveFailed(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, UiDoll doll)
        {
            if (State.SaveFile.SensitivityExp >= State.MaxSensitivityExp)
            {
                doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.SmoothieFull), DialogLineFormat.PASSIVE, -1);
                return;
            }

            doll.ReadDialogTrigger(ModInterface.GameData.GetDialogTrigger(DialogTriggerId.SmoothieReject), DialogLineFormat.PASSIVE, -1);
        }

        public bool TryGetDirectGiftGiveError(out string errorStr)
        {
            errorStr = null;
            return false;
        }

        public int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition)
        {
            return !item.noStaminaCost
                && Game.Session.Gift.CheckGiveCondition(girlDefinition, item)
                    ? 1
                    : 0;
        }
    }
}
