using System.Collections.Generic;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Abilities;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class AbilityEditorOverlay : GameDataEditorOverlayBase<AbilityDefinition>
{
    private static AbilityEditorOverlay _activeInstance;
    private int _selectedStepIndex = 0;
    private bool _showTraditionalFieldsForFunctional = false;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_AbilityEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Ability Editor";
    protected override GameDataType DataType => GameDataType.Ability;
    protected override object GetDataContainer() => Game.Data?.Abilities;
    protected override IEnumerable<AbilityDefinition> GetAllDefinitions() => Game.Data?.Abilities?.GetAll();
    protected override string FormatDisplayName(AbilityDefinition def)
    {
        if (def == null) return "(null)";
        var baseName = string.IsNullOrWhiteSpace(def.name) ? "(Unnamed Ability)" : def.name;
        return def.GetExpansion()?.ScriptedAbilityFactory != null ? $"[Functional] {baseName}" : baseName;
    }

    protected override AbilityDefinition CloneDefinition(AbilityDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<AbilityDefinition>();
        copy.name = string.IsNullOrWhiteSpace(source.name) ? $"Ability_{runtimeId}" : $"{source.name}_Copy";
        copy.selectableTarget = source.selectableTarget;
        copy.targetMinimumCount = source.targetMinimumCount;
        copy.targetConditionSet = new TokenConditionSet
        {
            conditions = new List<TokenCondition>(source.targetConditionSet?.conditions ?? new List<TokenCondition>())
        };
        copy.steps = source.steps != null ? new List<AbilityStepSubDefinition>(source.steps) : new List<AbilityStepSubDefinition>();
        return copy;
    }

    protected override AbilityDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<AbilityDefinition>();
        def.name = $"Ability_{runtimeId}";
        def.targetConditionSet = new TokenConditionSet { conditions = new List<TokenCondition>() };
        def.steps = new List<AbilityStepSubDefinition>();
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, AbilityDefinition item)
    {
        item.targetConditionSet ??= new TokenConditionSet { conditions = new List<TokenCondition>() };
        item.steps ??= new List<AbilityStepSubDefinition>();
        var exp = item.GetExpansion();

        EditorUiHelpers.CreateSectionHeader(parent, "Ability Settings");
        EditorUiHelpers.BuildStringField(parent, "Ability Name:", item.name, v => { item.name = v; MarkDirty(); });

        var isFunctional = exp?.ScriptedAbilityFactory != null;
        if (isFunctional)
        {
            EditorUiHelpers.CreateSubHeader(parent, "Functional / Scripted Ability (IScriptedAbilityFactory attached via C# plugin)");
            UiFactory.CreateText("FuncNote", parent,
                "Implemented via ScriptedAbilityFactory in plugin code. Traditional data-driven steps and target condition fields are hidden unless toggled for hybrid wrappers.",
                11, TextAnchor.UpperLeft, UiFactory.TextMuted);
            EditorUiHelpers.BuildToggleField(parent, "Show Traditional Data Fields (Hybrid)", _showTraditionalFieldsForFunctional, v =>
            {
                _showTraditionalFieldsForFunctional = v;
                RefreshInspector();
            });
            if (!_showTraditionalFieldsForFunctional) return;
        }

        EditorUiHelpers.BuildToggleField(parent, "Selectable Board Target", item.selectableTarget, v => { item.selectableTarget = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Target Minimum Count:", item.targetMinimumCount, v => { item.targetMinimumCount = v; MarkDirty(); });

        EditorUiHelpers.BuildTokenConditionSetSection(parent, "Target Token Conditions", item.targetConditionSet, MarkDirty, RefreshInspector);

        EditorUiHelpers.CreateSectionHeader(parent, $"Ability Steps ({item.steps.Count})");
        if (_selectedStepIndex >= item.steps.Count) _selectedStepIndex = item.steps.Count - 1;
        if (_selectedStepIndex < 0 && item.steps.Count > 0) _selectedStepIndex = 0;

        for (int i = 0; i < item.steps.Count; i++)
        {
            var idx = i;
            var st = item.steps[idx] ??= new AbilityStepSubDefinition();
            var row = new GameObject($"StepRow_{idx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 24f;
            rLe.preferredHeight = 24f;
            rLe.flexibleHeight = 0f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var selBtn = UiFactory.CreateButton("Sel", row.transform, $"#{idx}: {st.stepType} {(string.IsNullOrWhiteSpace(st.handle) ? "" : $"[{st.handle}]")}", () =>
            {
                _selectedStepIndex = idx;
                RefreshInspector();
            }, idx == _selectedStepIndex ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, null, 24f);
            selBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            selBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;

            UiFactory.CreateButton("Del", row.transform, "-", () =>
            {
                item.steps.RemoveAt(idx);
                if (_selectedStepIndex >= item.steps.Count) _selectedStepIndex = item.steps.Count - 1;
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        UiFactory.CreateButton("AddStep", parent, "+ Add Step", () =>
        {
            item.steps.Add(new AbilityStepSubDefinition { combineValues = new List<string>(), tokenDefinitions = new List<TokenDefinition>() });
            _selectedStepIndex = item.steps.Count - 1;
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButtonAccent, 11, 120f, 24f);

        if (_selectedStepIndex >= 0 && _selectedStepIndex < item.steps.Count && item.steps[_selectedStepIndex] != null)
        {
            BuildStepEditor(parent, item.steps[_selectedStepIndex], _selectedStepIndex);
        }
    }

    private void BuildStepEditor(Transform parent, AbilityStepSubDefinition st, int idx)
    {
        EditorUiHelpers.CreateSectionHeader(parent, $"Selected Step #{idx}: {st.stepType}");
        EditorUiHelpers.BuildEnumDropdown(parent, "Step Type:", st.stepType, v => { st.stepType = v; MarkDirty(); RefreshInspector(); });
        EditorUiHelpers.BuildStringField(parent, "Step Handle:", st.handle, s => { st.handle = s; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Value Reference Handle:", st.valueRef, s => { st.valueRef = s; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Puzzle Set Ref:", st.puzzleSetRef, s => { st.puzzleSetRef = s; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Min Requirement:", st.minRequirement, s => { st.minRequirement = s; MarkDirty(); });

        EditorUiHelpers.CreateSubHeader(parent, "Resource, Value & Calculation");
        EditorUiHelpers.BuildEnumDropdown(parent, "Value Type:", st.valueType, v => { st.valueType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Resource Type:", st.resourceType, v => { st.resourceType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Affection Type:", st.affectionType, v => { st.affectionType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Girl Value Type:", st.girlValueType, v => { st.girlValueType = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Min Expression:", st.min, s => { st.min = s; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Max Expression:", st.max, s => { st.max = s; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Limit:", st.limit, s => { st.limit = s; MarkDirty(); });
        EditorUiHelpers.BuildFloatField(parent, "Percent Of Value:", st.percentOfValue, v => { st.percentOfValue = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Combine Operation:", st.combineOperation, v => { st.combineOperation = v; MarkDirty(); });

        st.combineValues ??= new List<string>();
        EditorUiHelpers.BuildStringField(parent, "Combine Values (,):", string.Join(", ", st.combineValues), s =>
        {
            st.combineValues.Clear();
            foreach (var part in s.Split(','))
            {
                var trimmed = part.Trim();
                if (!string.IsNullOrEmpty(trimmed)) st.combineValues.Add(trimmed);
            }
            MarkDirty();
        });

        EditorUiHelpers.BuildToggleField(parent, "Negative", st.negative, v => { st.negative = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Opposite Girl", st.oppositeGirl, v => { st.oppositeGirl = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Use Resource Max Value", st.resourceMaxValue, v => { st.resourceMaxValue = v; MarkDirty(); });

        EditorUiHelpers.CreateSubHeader(parent, "Conditions & Token Selection");
        EditorUiHelpers.BuildEnumDropdown(parent, "Condition Type:", st.conditionType, v => { st.conditionType = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Or Check", st.orCheck, v => { st.orCheck = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Merged", st.merged, v => { st.merged = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Flat Merge", st.flatMerge, v => { st.flatMerge = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Weighted", st.weighted, v => { st.weighted = v; MarkDirty(); });

        st.tokenConditionSet ??= new TokenConditionSet { conditions = new List<TokenCondition>() };
        EditorUiHelpers.BuildTokenConditionSetSection(parent, "Step Token Conditions", st.tokenConditionSet, MarkDirty, RefreshInspector);

        st.tokenDefinitions ??= new List<TokenDefinition>();
        EditorUiHelpers.CreateSubHeader(parent, $"Target Tokens ({st.tokenDefinitions.Count})");
        var allTokens = Game.Data?.Tokens?.GetAll();
        for (int ti = 0; ti < st.tokenDefinitions.Count; ti++)
        {
            var tIdx = ti;
            var tRow = new GameObject($"Tok_{tIdx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tRow.transform.SetParent(parent, false);
            var trLe = tRow.AddComponent<LayoutElement>();
            trLe.minHeight = 26f;
            trLe.preferredHeight = 26f;
            trLe.flexibleHeight = 0f;
            var th = tRow.GetComponent<HorizontalLayoutGroup>();
            th.spacing = 4;
            th.childControlWidth = true;
            th.childControlHeight = true;
            th.childForceExpandWidth = false;

            EditorUiHelpers.BuildDefinitionDropdown(tRow.transform, $"Token #{tIdx}:", st.tokenDefinitions[tIdx], allTokens, t => t.tokenName, t =>
            {
                st.tokenDefinitions[tIdx] = t;
                MarkDirty();
            }, true, 90f);
            UiFactory.CreateButton("RemT", tRow.transform, "-", () => { st.tokenDefinitions.RemoveAt(tIdx); MarkDirty(); RefreshInspector(); }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }
        UiFactory.CreateButton("AddStepTok", parent, "+ Add Target Token", () =>
        {
            st.tokenDefinitions.Add(null);
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButton, 11, 145f, 24f);

        EditorUiHelpers.CreateSubHeader(parent, "Visuals, Audio & Ailments");
        EditorUiHelpers.BuildEnumDropdown(parent, "Visual Effect:", st.visualEffectType, v => { st.visualEffectType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "VFX Energy Source:", st.energyType, v => { st.energyType = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Custom Energy Def:", st.energyDefinition, Game.Data?.Energy?.GetAll(), e => e.name, e => { st.energyDefinition = e; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Splash Text:", st.splashText, s => { st.splashText = s; MarkDirty(); });
        EditorUiHelpers.BuildAudioKlipRow(parent, transform, "Audio SFX:", st.audioKlip, k => { st.audioKlip = k; MarkDirty(); }, RefreshInspector, 155f, Plugin.OverridesAbilitiesDir);

        EditorUiHelpers.BuildDefinitionDropdown(parent, "Ailment Definition:", st.ailmentDefinition, Game.Data?.Ailments?.GetAll(), a => a.name, a => { st.ailmentDefinition = a; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Ailment Alter Type:", st.ailmentAlterType, v => { st.ailmentAlterType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Ailment Target Type:", st.ailmentTargetType, v => { st.ailmentTargetType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Ailment Item Category:", st.ailmentItemType, v => { st.ailmentItemType = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Ailment Index:", st.ailmentIndex, v => { st.ailmentIndex = v; MarkDirty(); });
    }

    protected override string SaveItemToDisk(AbilityDefinition item, InsertStyle insertStyle, int priority)
        => AbilityJson.SaveToFile(item, Plugin.OverridesAbilitiesDir, insertStyle, priority);
}
