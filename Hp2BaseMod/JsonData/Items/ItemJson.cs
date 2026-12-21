using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Items;

public class ItemJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public string ItemName { get; set; }
    public string ItemDescription { get; set; }
    public string CategoryPrefix { get; set; }
    public string CategoryDescription { get; set; }
    public string CostDescription { get; set; }
    public bool? IsPerishable { get; set; }

    public RelativeId? ItemGiftHandlerId { get; set; }
    public RelativeId? ItemStoreHandlerId { get; set; }
    public RelativeId? AffectionId { get; set; }

    public SpriteJson ItemSprite { get; set; }

    public int? TooltipColorIndex { get; set; }
    public int? NotifierHeaderIndex { get; set; }
    public bool? StoreSectionPreference { get; set; }
    public int? StoreCost { get; set; }
    public int? UseCost { get; set; }

    public ItemFoodType? FoodType { get; set; }
    public bool? NoStaminaCost { get; set; }
    public ItemDateGiftType? DateGiftType { get; set; }
    public bool? DateGiftAilment { get; set; }
    public ItemGiveConditionType? GiveConditionType { get; set; }
    public bool? DifficultyExclusive { get; set; }
    public SettingDifficulty? Difficulty { get; set; }

    public RelativeId? GirlDefinitionId { get; set; }
    public RelativeId? EnergyDefinitionId { get; set; }
    public RelativeId? AbilityDefinitionId { get; set; }
    public RelativeId? CutsceneDefinitionId { get; set; }
    public RelativeId? AilmentDefinitionId { get; set; }

    public ItemJson() { }

#pragma warning disable HP001
    public static ItemJson FromDefinition(ItemDefinition def, ModData modData = null, GameDefinitionProvider gameData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        gameData ??= GameDataJsonUtility.SafeGameData();
        var exp = def.GetExpansion();

        var giftHandlerId = GameDataJsonUtility.FindRegisteredId(gameData?.ItemGiftHandlers, exp?.GiftHandler);
        var storeHandlerId = GameDataJsonUtility.FindRegisteredId(gameData?.ItemStoreHandlers, exp?.StoreHandler);
        var affectionId = GameDataJsonUtility.FindRegisteredId(gameData?.Affections, exp?.Affection);

        if (!giftHandlerId.HasValue)
        {
            giftHandlerId = def.itemType switch
            {
                ItemType.DATE_GIFT => Hp2BaseMod.ItemGiftHandlerId.DateGift,
                ItemType.FOOD => def.noStaminaCost ? Hp2BaseMod.ItemGiftHandlerId.StaminaFood : Hp2BaseMod.ItemGiftHandlerId.Food,
                ItemType.UNIQUE_GIFT => Hp2BaseMod.ItemGiftHandlerId.Uniques,
                ItemType.SHOES => Hp2BaseMod.ItemGiftHandlerId.Shoes,
                ItemType.MISC => Hp2BaseMod.ItemGiftHandlerId.Misc,
                _ => null
            };
        }

        if (!storeHandlerId.HasValue)
        {
            storeHandlerId = def.itemType switch
            {
                ItemType.DATE_GIFT => Hp2BaseMod.ItemTypeId.DateGift,
                ItemType.FOOD => Hp2BaseMod.ItemTypeId.Food,
                ItemType.SMOOTHIE => Hp2BaseMod.ItemTypeId.Smoothie,
                ItemType.UNIQUE_GIFT => Hp2BaseMod.ItemTypeId.Unique,
                ItemType.SHOES => Hp2BaseMod.ItemTypeId.Shoe,
                _ => null
            };
        }

        if (!affectionId.HasValue)
        {
            affectionId = def.affectionType switch
            {
                PuzzleAffectionType.TALENT => PuzzleAffectionId.Talent,
                PuzzleAffectionType.ROMANCE => PuzzleAffectionId.Romance,
                PuzzleAffectionType.SEXUALITY => PuzzleAffectionId.Sexuality,
                PuzzleAffectionType.FLIRTATION => PuzzleAffectionId.Flirtation,
                _ => null
            };
        }

        return new ItemJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            ItemName = def.itemName,
            ItemDescription = def.itemDescription,
            CategoryPrefix = exp?.CategoryPrefix,
            CategoryDescription = def.categoryDescription,
            CostDescription = def.costDescription,
            IsPerishable = exp?.IsPerishable,
            ItemGiftHandlerId = giftHandlerId,
            ItemStoreHandlerId = storeHandlerId,
            AffectionId = affectionId,
            ItemSprite = SpriteJson.FromUnity(def.itemSprite),
            TooltipColorIndex = def.tooltipColorIndex,
            NotifierHeaderIndex = def.notifierHeaderIndex,
            StoreSectionPreference = def.storeSectionPreference,
            StoreCost = def.storeCost,
            UseCost = def.useCost,
            FoodType = def.foodType,
            NoStaminaCost = def.noStaminaCost,
            DateGiftType = def.dateGiftType,
            DateGiftAilment = def.dateGiftAilment,
            GiveConditionType = def.giveConditionType,
            DifficultyExclusive = def.difficultyExclusive,
            Difficulty = def.difficulty,
            GirlDefinitionId = GameDataJsonUtility.GetIdOrNull(def.girlDefinition, modData),
            EnergyDefinitionId = GameDataJsonUtility.GetIdOrNull(def.energyDefinition, modData),
            AbilityDefinitionId = GameDataJsonUtility.GetIdOrNull(def.abilityDefinition, modData),
            CutsceneDefinitionId = GameDataJsonUtility.GetIdOrNull(def.cutsceneDefinition, modData),
            AilmentDefinitionId = GameDataJsonUtility.GetIdOrNull(def.ailmentDefinition, modData)
        };
    }
#pragma warning restore HP001

    public IGameDataMod<ItemDefinition> ToDataMod() => new ItemMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<ItemJson>(dir, "Item", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Item {m.Id} ({m.ItemName}) from '{f}'.");
        });
    }

    public static string SaveToFile(ItemDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        ItemJson model;
        try
        {
            model = FromDefinition(def);
        }
        finally
        {
            Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = null;
        }
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"item_{model.Id.SourceId}_{model.Id.LocalId}_{model.ItemName}");
    }

    private sealed class ItemMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<ItemDefinition>
    {
        private readonly ItemJson _src;

        public ItemMod(ItemJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(ItemDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            var exp = def.GetExpansion();

            ValidatedSet.SetValue(ref exp.CategoryPrefix, _src.CategoryPrefix, InsertStyle);
            ValidatedSet.SetValue(ref exp.IsPerishable, _src.IsPerishable);
            if (_src.ItemGiftHandlerId.HasValue) exp.GiftHandler = gameData.GetItemGiftHandler(_src.ItemGiftHandlerId);
            else if (InsertStyle == InsertStyle.replace) exp.GiftHandler = null;
            if (_src.ItemStoreHandlerId.HasValue) exp.StoreHandler = gameData.GetItemStoreHandler(_src.ItemStoreHandlerId);
            else if (InsertStyle == InsertStyle.replace) exp.StoreHandler = null;
            if (_src.AffectionId.HasValue) exp.Affection = gameData.GetAffection(_src.AffectionId);
            else if (InsertStyle == InsertStyle.replace) exp.Affection = null;

            ValidatedSet.SetValue(ref def.itemName, _src.ItemName, InsertStyle);
            ValidatedSet.SetValue(ref def.itemDescription, _src.ItemDescription, InsertStyle);
            ValidatedSet.SetValue(ref def.categoryDescription, _src.CategoryDescription, InsertStyle);
            ValidatedSet.SetValue(ref def.costDescription, _src.CostDescription, InsertStyle);
            ValidatedSet.SetValue(ref def.tooltipColorIndex, _src.TooltipColorIndex);
            ValidatedSet.SetValue(ref def.notifierHeaderIndex, _src.NotifierHeaderIndex);
            ValidatedSet.SetValue(ref def.storeSectionPreference, _src.StoreSectionPreference);
            ValidatedSet.SetValue(ref def.storeCost, _src.StoreCost);
            ValidatedSet.SetValue(ref def.useCost, _src.UseCost);
            ValidatedSet.SetValue(ref def.foodType, _src.FoodType);
            ValidatedSet.SetValue(ref def.noStaminaCost, _src.NoStaminaCost);
            ValidatedSet.SetValue(ref def.dateGiftType, _src.DateGiftType);
            ValidatedSet.SetValue(ref def.dateGiftAilment, _src.DateGiftAilment);
            ValidatedSet.SetValue(ref def.giveConditionType, _src.GiveConditionType);
            ValidatedSet.SetValue(ref def.difficultyExclusive, _src.DifficultyExclusive);
            ValidatedSet.SetValue(ref def.difficulty, _src.Difficulty);

            ValidatedSet.SetValue(ref def.girlDefinition, gameData.GetGirl(_src.GirlDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.energyDefinition, gameData.GetEnergy(_src.EnergyDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.abilityDefinition, gameData.GetAbility(_src.AbilityDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.cutsceneDefinition, gameData.GetCutscene(_src.CutsceneDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.ailmentDefinition, gameData.GetAilment(_src.AilmentDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.itemSprite, _src.ItemSprite?.ToInfo(), InsertStyle, gameData, assetProvider);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            _src.ItemSprite?.ToInfo()?.RequestInternals(assetProvider);
        }
    }
}
