using System.Collections.Generic;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Items;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace DataLoader.Editors.Ui;

public class ItemEditorOverlay : GameDataEditorOverlayBase<ItemDefinition>
{
    private static ItemEditorOverlay _activeInstance;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_ItemEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Item Editor";
    protected override GameDataType DataType => GameDataType.Item;
    protected override object GetDataContainer() => Game.Data?.Items;
    protected override IEnumerable<ItemDefinition> GetAllDefinitions() => Game.Data?.Items?.GetAll();
    protected override string FormatDisplayName(ItemDefinition def)
    {
        if (def == null) return "(null)";
        var baseName = string.IsNullOrWhiteSpace(def.itemName) ? (def.name ?? "(Unnamed Item)") : def.itemName;
        var exp = def.GetExpansion();
        var isBaggage = string.Equals(exp?.CategoryPrefix, "Baggage", System.StringComparison.OrdinalIgnoreCase)
            || (def.ailmentDefinition != null && exp?.StoreHandler == null && exp?.GiftHandler == null);
        return isBaggage ? $"[Baggage] {baseName}" : baseName;
    }

    protected override ItemDefinition CloneDefinition(ItemDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<ItemDefinition>();
        copy.itemName = string.IsNullOrWhiteSpace(source.itemName) ? $"Item {runtimeId}" : $"{source.itemName} (Copy)";
        copy.name = copy.itemName;
        copy.itemDescription = source.itemDescription;
        copy.categoryDescription = source.categoryDescription;
        copy.costDescription = source.costDescription;
        copy.itemSprite = source.itemSprite;
        copy.tooltipColorIndex = source.tooltipColorIndex;
        copy.notifierHeaderIndex = source.notifierHeaderIndex;
        copy.storeSectionPreference = source.storeSectionPreference;
        copy.storeCost = source.storeCost;
        copy.useCost = source.useCost;
        copy.foodType = source.foodType;
        copy.noStaminaCost = source.noStaminaCost;
        copy.dateGiftType = source.dateGiftType;
        copy.dateGiftAilment = source.dateGiftAilment;
        copy.giveConditionType = source.giveConditionType;
        copy.difficultyExclusive = source.difficultyExclusive;
        copy.difficulty = source.difficulty;
        copy.girlDefinition = source.girlDefinition;
        copy.energyDefinition = source.energyDefinition;
        copy.abilityDefinition = source.abilityDefinition;
        copy.cutsceneDefinition = source.cutsceneDefinition;
        copy.ailmentDefinition = source.ailmentDefinition;

        var srcExp = source.GetExpansion();
        var dstExp = copy.GetExpansion();
        if (srcExp != null && dstExp != null)
        {
            dstExp.CategoryPrefix = srcExp.CategoryPrefix;
            dstExp.IsPerishable = srcExp.IsPerishable;
            dstExp.GiftHandler = srcExp.GiftHandler;
            dstExp.StoreHandler = srcExp.StoreHandler;
            dstExp.Affection = srcExp.Affection;
        }
        return copy;
    }

    protected override ItemDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<ItemDefinition>();
        def.itemName = $"New Item {runtimeId}";
        def.name = def.itemName;
        def.storeCost = 50;
        var exp = def.GetExpansion();
        if (exp != null && ModInterface.GameData != null)
        {
            exp.CategoryPrefix = "Misc";
            exp.GiftHandler = ModInterface.GameData.GetItemGiftHandler(ItemGiftHandlerId.Misc);
        }
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, ItemDefinition item)
    {
        var exp = item.GetExpansion();
        var isBaggage = string.Equals(exp?.CategoryPrefix, "Baggage", System.StringComparison.OrdinalIgnoreCase)
            || (item.ailmentDefinition != null && exp?.StoreHandler == null && exp?.GiftHandler == null);
        var isFunctionalBaggage = isBaggage && item.ailmentDefinition?.GetExpansion()?.ScriptedAilmentFactory != null;

        EditorUiHelpers.CreateSectionHeader(parent, "Identity & Display");
        EditorUiHelpers.BuildStringField(parent, "Item Name:", item.itemName, v => { item.itemName = v; item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Description:", item.itemDescription, v => { item.itemDescription = v; MarkDirty(); }, multiline: true);
        EditorUiHelpers.BuildStringField(parent, "Category Prefix:", exp?.CategoryPrefix, v => { if (exp != null) exp.CategoryPrefix = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Category Subtitle:", item.categoryDescription, v => { item.categoryDescription = v; MarkDirty(); });
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Item Sprite:", item.itemSprite, s => { item.itemSprite = s; MarkDirty(); RefreshInspector(); }, 155f, Plugin.OverridesItemsDir);
        EditorUiHelpers.BuildIntField(parent, "Tooltip Color Index:", item.tooltipColorIndex, v => { item.tooltipColorIndex = v; MarkDirty(); });

        if (isBaggage)
        {
            EditorUiHelpers.CreateSectionHeader(parent, isFunctionalBaggage ? "Baggage Item (Functional Ailment)" : "Baggage Item");
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Girl Owner:", item.girlDefinition, Game.Data?.Girls?.GetAll(), g => g.girlName, g => { item.girlDefinition = g; MarkDirty(); });
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Ailment:", item.ailmentDefinition, Game.Data?.Ailments?.GetAll(), a => a.name, a => { item.ailmentDefinition = a; MarkDirty(); });
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Reveal Cutscene:", item.cutsceneDefinition, Game.Data?.Cutscenes?.GetAll(), c => c.name, c => { item.cutsceneDefinition = c; MarkDirty(); });
            if (isFunctionalBaggage)
            {
                EditorUiHelpers.CreateSubHeader(parent, "Functional Baggage: Ailment runs via IScriptedAilment; Store/Food/Gift fields are hidden.");
            }
            return;
        }

        EditorUiHelpers.BuildStringField(parent, "Cost Description:", item.costDescription, v => { item.costDescription = v; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Handlers & Affection (Expansion)");
        EditorUiHelpers.BuildToggleField(parent, "Perishable (Decays Overnight)", exp?.IsPerishable ?? false, v => { if (exp != null) exp.IsPerishable = v; MarkDirty(); });

        var curGiftId = GameDataJsonUtility.FindRegisteredId(ModInterface.GameData?.ItemGiftHandlers, exp?.GiftHandler);
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Gift Handler:", curGiftId,
            EditorUiHelpers.BuildRegistryChoices(ModInterface.GameData?.ItemGiftHandlers, h => h.GetType().Name),
            id =>
            {
                if (exp != null) exp.GiftHandler = id.HasValue ? ModInterface.GameData.GetItemGiftHandler(id.Value) : null;
                MarkDirty();
            });

        var curStoreId = GameDataJsonUtility.FindRegisteredId(ModInterface.GameData?.ItemStoreHandlers, exp?.StoreHandler);
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Store Handler:", curStoreId,
            EditorUiHelpers.BuildRegistryChoices(ModInterface.GameData?.ItemStoreHandlers, h => h.GetType().Name),
            id =>
            {
                if (exp != null) exp.StoreHandler = id.HasValue ? ModInterface.GameData.GetItemStoreHandler(id.Value) : null;
                MarkDirty();
            });

        var curAffId = GameDataJsonUtility.FindRegisteredId(ModInterface.GameData?.Affections, exp?.Affection);
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Affection Type:", curAffId,
            EditorUiHelpers.BuildRegistryChoices(ModInterface.GameData?.Affections, a => a.Name ?? a.GetType().Name),
            id =>
            {
                if (exp != null) exp.Affection = id.HasValue ? ModInterface.GameData.GetAffection(id.Value) : null;
                MarkDirty();
            });

        EditorUiHelpers.CreateSectionHeader(parent, "Store & Economy");
        EditorUiHelpers.BuildIntField(parent, "Store Cost:", item.storeCost, v => { item.storeCost = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Use Stamina Cost:", item.useCost, v => { item.useCost = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "No Stamina Cost", item.noStaminaCost, v => { item.noStaminaCost = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Store Section Preference", item.storeSectionPreference, v => { item.storeSectionPreference = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Notifier Header Index:", item.notifierHeaderIndex, v => { item.notifierHeaderIndex = v; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Rules & References");
        EditorUiHelpers.BuildEnumDropdown(parent, "Food Sub-Type:", item.foodType, v => { item.foodType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Date Gift Sub-Type:", item.dateGiftType, v => { item.dateGiftType = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Date Gift Is Ailment", item.dateGiftAilment, v => { item.dateGiftAilment = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Give Condition:", item.giveConditionType, v => { item.giveConditionType = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Difficulty Exclusive", item.difficultyExclusive, v => { item.difficultyExclusive = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Required Difficulty:", item.difficulty, v => { item.difficulty = v; MarkDirty(); });

        EditorUiHelpers.BuildDefinitionDropdown(parent, "Girl Owner:", item.girlDefinition, Game.Data?.Girls?.GetAll(), g => g.girlName, g => { item.girlDefinition = g; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Energy Type:", item.energyDefinition, Game.Data?.Energy?.GetAll(), e => e.name, e => { item.energyDefinition = e; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Ability:", item.abilityDefinition, Game.Data?.Abilities?.GetAll(), a => a.name, a => { item.abilityDefinition = a; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Ailment:", item.ailmentDefinition, Game.Data?.Ailments?.GetAll(), a => a.name, a => { item.ailmentDefinition = a; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Cutscene:", item.cutsceneDefinition, Game.Data?.Cutscenes?.GetAll(), c => c.name, c => { item.cutsceneDefinition = c; MarkDirty(); });
    }

    protected override string SaveItemToDisk(ItemDefinition item, InsertStyle insertStyle, int priority)
        => ItemJson.SaveToFile(item, Plugin.OverridesItemsDir, insertStyle, priority);
}
