using System.Collections.Generic;
using Hp2BaseMod.JsonData.Energy;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace DataLoader.Editors.Ui;

public class EnergyEditorOverlay : GameDataEditorOverlayBase<EnergyDefinition>
{
    private static EnergyEditorOverlay _activeInstance;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_EnergyEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Energy Editor";
    protected override GameDataType DataType => GameDataType.Energy;
    protected override object GetDataContainer() => Game.Data?.Energy;
    protected override IEnumerable<EnergyDefinition> GetAllDefinitions() => Game.Data?.Energy?.GetAll();
    protected override string FormatDisplayName(EnergyDefinition def) => string.IsNullOrWhiteSpace(def?.name) ? "(Unnamed Energy)" : def.name;

    protected override EnergyDefinition CloneDefinition(EnergyDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<EnergyDefinition>();
        copy.name = string.IsNullOrWhiteSpace(source.name) ? $"Energy_{runtimeId}" : $"{source.name}_Copy";
        copy.textMaterial = source.textMaterial;
        copy.textColor = source.textColor;
        copy.outlineColor = source.outlineColor;
        copy.shadowColor = source.shadowColor;
        copy.surgeColor = source.surgeColor;
        copy.surgeExpression = source.surgeExpression;
        copy.surgeEyesClosed = source.surgeEyesClosed;
        copy.negSurgeExpression = source.negSurgeExpression;
        copy.negSurgeEyesClosed = source.negSurgeEyesClosed;
        copy.bossSurgeExpression = source.bossSurgeExpression;
        copy.bossSurgeEyesClosed = source.bossSurgeEyesClosed;
        copy.surgeSprites = source.surgeSprites != null ? new List<Sprite>(source.surgeSprites) : new List<Sprite>();
        copy.burstSprites = source.burstSprites != null ? new List<Sprite>(source.burstSprites) : new List<Sprite>();
        copy.trailSprites = source.trailSprites != null ? new List<Sprite>(source.trailSprites) : new List<Sprite>();
        copy.splashSprites = source.splashSprites != null ? new List<Sprite>(source.splashSprites) : new List<Sprite>();
        return copy;
    }

    protected override EnergyDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<EnergyDefinition>();
        def.name = $"Energy_{runtimeId}";
        def.textColor = Color.white;
        def.outlineColor = Color.black;
        def.shadowColor = Color.black;
        def.surgeColor = Color.white;
        def.surgeSprites = new List<Sprite>();
        def.burstSprites = new List<Sprite>();
        def.trailSprites = new List<Sprite>();
        def.splashSprites = new List<Sprite>();
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, EnergyDefinition item)
    {
        EditorUiHelpers.CreateSectionHeader(parent, "Identity & Colors");
        EditorUiHelpers.BuildStringField(parent, "Definition Name:", item.name, v => { item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildMaterialDropdown(parent, "Text Material:", item.textMaterial, m => { item.textMaterial = m; MarkDirty(); });
        EditorUiHelpers.BuildColorField(parent, "Text Color:", item.textColor, c => { item.textColor = c; MarkDirty(); });
        EditorUiHelpers.BuildColorField(parent, "Outline Color:", item.outlineColor, c => { item.outlineColor = c; MarkDirty(); });
        EditorUiHelpers.BuildColorField(parent, "Shadow Color:", item.shadowColor, c => { item.shadowColor = c; MarkDirty(); });
        EditorUiHelpers.BuildColorField(parent, "Surge Color:", item.surgeColor, c => { item.surgeColor = c; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Surge Expressions");
        EditorUiHelpers.BuildEnumDropdown(parent, "Surge Expression:", item.surgeExpression, v => { item.surgeExpression = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Surge Eyes Closed", item.surgeEyesClosed, v => { item.surgeEyesClosed = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Negative Surge Expr:", item.negSurgeExpression, v => { item.negSurgeExpression = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Negative Surge Eyes Closed", item.negSurgeEyesClosed, v => { item.negSurgeEyesClosed = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Boss Surge Expression:", item.bossSurgeExpression, v => { item.bossSurgeExpression = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Boss Surge Eyes Closed", item.bossSurgeEyesClosed, v => { item.bossSurgeEyesClosed = v; MarkDirty(); });

        EditorUiHelpers.BuildSpriteListSection(parent, transform, "Surge Sprites", item.surgeSprites ??= new List<Sprite>(), MarkDirty, RefreshInspector, Plugin.OverridesEnergyDir);
        EditorUiHelpers.BuildSpriteListSection(parent, transform, "Burst Sprites", item.burstSprites ??= new List<Sprite>(), MarkDirty, RefreshInspector, Plugin.OverridesEnergyDir);
        EditorUiHelpers.BuildSpriteListSection(parent, transform, "Trail Sprites", item.trailSprites ??= new List<Sprite>(), MarkDirty, RefreshInspector, Plugin.OverridesEnergyDir);
        EditorUiHelpers.BuildSpriteListSection(parent, transform, "Splash Sprites", item.splashSprites ??= new List<Sprite>(), MarkDirty, RefreshInspector, Plugin.OverridesEnergyDir);
    }

    protected override string SaveItemToDisk(EnergyDefinition item, InsertStyle insertStyle, int priority)
        => EnergyJson.SaveToFile(item, Plugin.OverridesEnergyDir, insertStyle, priority);
}
