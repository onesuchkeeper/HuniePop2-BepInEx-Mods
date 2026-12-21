using System.Collections.Generic;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Energy;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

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

        BuildSpriteList(parent, "Surge Sprites", item.surgeSprites ??= new List<Sprite>());
        BuildSpriteList(parent, "Burst Sprites", item.burstSprites ??= new List<Sprite>());
        BuildSpriteList(parent, "Trail Sprites", item.trailSprites ??= new List<Sprite>());
        BuildSpriteList(parent, "Splash Sprites", item.splashSprites ??= new List<Sprite>());
    }

    private void BuildSpriteList(Transform parent, string title, List<Sprite> list)
    {
        EditorUiHelpers.CreateSectionHeader(parent, $"{title} ({list.Count})");
        for (int i = 0; i < list.Count; i++)
        {
            var idx = i;
            var cur = list[idx];
            var row = UiFactory.CreatePanel($"SpRow_{idx}", parent, UiFactory.BgRow);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 32f;
            rLe.preferredHeight = 32f;
            rLe.flexibleHeight = 0f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var thumbGo = UiFactory.CreatePanel("Thumb", row.transform, new Color(0.08f, 0.09f, 0.11f, 1f));
            var tLe = thumbGo.AddComponent<LayoutElement>();
            tLe.minWidth = 26f;
            tLe.preferredWidth = 26f;
            if (cur != null)
            {
                var img = thumbGo.GetComponent<Image>();
                img.sprite = cur;
                img.color = Color.white;
                img.preserveAspect = true;
            }

            UiFactory.CreateText("Name", row.transform, $"#{idx}: {(cur != null ? cur.name : "(None)")}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Pick", row.transform, "Pick...", () =>
            {
                AssetPickerModal.OpenSpritePicker(transform, cur, sp =>
                {
                    list[idx] = sp;
                    MarkDirty();
                    RefreshInspector();
                });
            }, UiFactory.BgButtonAccent, 11, 60f, 24f);
            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                list.RemoveAt(idx);
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        UiFactory.CreateButton($"Add_{title}", parent, $"+ Add {title}", () =>
        {
            list.Add(null);
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButton, 11, 150f, 24f);
    }

    protected override string SaveItemToDisk(EnergyDefinition item, InsertStyle insertStyle, int priority)
        => EnergyJson.SaveToFile(item, Plugin.OverridesEnergyDir, insertStyle, priority);
}
