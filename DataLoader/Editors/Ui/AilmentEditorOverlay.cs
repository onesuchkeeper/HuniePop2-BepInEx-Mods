using System.Collections.Generic;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Ailments;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class AilmentEditorOverlay : GameDataEditorOverlayBase<AilmentDefinition>
{
    private static AilmentEditorOverlay _activeInstance;
    private int _selectedTriggerIndex = 0;
    private int _selectedStepIndex = 0;
    private bool _showTraditionalFieldsForFunctional = false;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_AilmentEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Baggage / Ailment Editor";
    protected override GameDataType DataType => GameDataType.Ailment;
    protected override object GetDataContainer() => Game.Data?.Ailments;
    protected override IEnumerable<AilmentDefinition> GetAllDefinitions() => Game.Data?.Ailments?.GetAll();

    protected override string FormatDisplayName(AilmentDefinition def)
    {
        if (def == null) return "(null)";
        var baseName = def.itemDefinition != null
            ? $"{def.itemDefinition.itemName} ({def.name})"
            : (string.IsNullOrWhiteSpace(def.name) ? "(Unnamed Ailment)" : def.name);
        return def.GetExpansion()?.ScriptedAilmentFactory != null ? $"[Functional] {baseName}" : baseName;
    }

    protected override AilmentDefinition CloneDefinition(AilmentDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<AilmentDefinition>();
        copy.name = string.IsNullOrWhiteSpace(source.name) ? $"Ailment_{runtimeId}" : $"{source.name}_Copy";
        copy.itemDefinition = source.itemDefinition;
        copy.persistentFlags = source.persistentFlags;
        copy.enableType = source.enableType;
        copy.enableAbilityDef = source.enableAbilityDef;
        copy.enableTriggerIndex = source.enableTriggerIndex;
        copy.enableTokenDef = source.enableTokenDef;
        copy.enableIntVal = source.enableIntVal;
        copy.enableFloatVal = source.enableFloatVal;
        copy.enableBoolVal = source.enableBoolVal;
        copy.enableStringVal = source.enableStringVal;
        copy.disableAbilityDef = source.disableAbilityDef;
        copy.hints = source.hints?.Select(h => new AilmentHintSubDefinition
        {
            hintType = h.hintType,
            triggerIndex = h.triggerIndex,
            preText = h.preText,
            postText = h.postText,
            flagName = h.flagName,
            flagType = h.flagType,
            boolValue = h.boolValue
        }).ToList() ?? new List<AilmentHintSubDefinition>();
        copy.triggers = source.triggers != null ? new List<AilmentTriggerSubDefinition>(source.triggers) : new List<AilmentTriggerSubDefinition>();
        return copy;
    }

    protected override AilmentDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<AilmentDefinition>();
        def.name = $"Ailment_{runtimeId}";
        def.hints = new List<AilmentHintSubDefinition>();
        def.triggers = new List<AilmentTriggerSubDefinition>();
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, AilmentDefinition item)
    {
        item.hints ??= new List<AilmentHintSubDefinition>();
        item.triggers ??= new List<AilmentTriggerSubDefinition>();
        var exp = item.GetExpansion();

        var allAbilities = Game.Data?.Abilities?.GetAll();
        var allItems = Game.Data?.Items?.GetAll();
        var allTokens = Game.Data?.Tokens?.GetAll();

        EditorUiHelpers.CreateSectionHeader(parent, "Ailment Core & Enable Rules");
        EditorUiHelpers.BuildStringField(parent, "Ailment Name:", item.name, v => { item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Baggage / Linked Item:", item.itemDefinition, allItems, i => i.itemName, i => { item.itemDefinition = i; MarkDirty(); });

        var isFunctional = exp?.ScriptedAilmentFactory != null;
        if (isFunctional)
        {
            EditorUiHelpers.CreateSubHeader(parent, "Functional / Scripted Ailment (IScriptedAilment via ScriptedAilmentFactory)");
            UiFactory.CreateText("FuncNote", parent,
                "Implemented via C# plugin code (IScriptedAilment). Traditional data-driven trigger, enable/disable rule, and hint pipelines do not drive this ailment and are hidden.",
                11, TextAnchor.UpperLeft, UiFactory.TextMuted);
            EditorUiHelpers.BuildToggleField(parent, "Show Traditional Trigger Fields", _showTraditionalFieldsForFunctional, v =>
            {
                _showTraditionalFieldsForFunctional = v;
                RefreshInspector();
            });
            if (!_showTraditionalFieldsForFunctional) return;
        }

        EditorUiHelpers.BuildToggleField(parent, "Persistent Flags", item.persistentFlags, v => { item.persistentFlags = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Enable Rule:", item.enableType, v => { item.enableType = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Enable Ability:", item.enableAbilityDef, allAbilities, a => a.name, a => { item.enableAbilityDef = a; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Disable Ability:", item.disableAbilityDef, allAbilities, a => a.name, a => { item.disableAbilityDef = a; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Enable Token:", item.enableTokenDef, allTokens, t => t.tokenName, t => { item.enableTokenDef = t; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Enable Trigger Index:", item.enableTriggerIndex, v => { item.enableTriggerIndex = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Enable Threshold Int:", item.enableIntVal, v => { item.enableIntVal = v; MarkDirty(); });
        EditorUiHelpers.BuildFloatField(parent, "Enable Threshold Float:", item.enableFloatVal, v => { item.enableFloatVal = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Enable Condition Bool", item.enableBoolVal, v => { item.enableBoolVal = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Enable Flag / Key:", item.enableStringVal, s => { item.enableStringVal = s; MarkDirty(); });

        // Hints
        EditorUiHelpers.CreateSectionHeader(parent, $"Tooltip Hints ({item.hints.Count})");
        for (int i = 0; i < item.hints.Count; i++)
        {
            var idx = i;
            var h = item.hints[idx] ??= new AilmentHintSubDefinition();
            var card = UiFactory.CreatePanel($"Hint_{idx}", parent, UiFactory.BgRow);
            var cVlg = card.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(6, 6, 4, 4);
            cVlg.spacing = 2;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hdr.transform.SetParent(card.transform, false);
            hdr.AddComponent<LayoutElement>().preferredHeight = 20f;
            var hh = hdr.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 4;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = false;
            UiFactory.CreateText("L", hdr.transform, $"Hint #{idx}: {h.hintType}", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Del", hdr.transform, "-", () => { item.hints.RemoveAt(idx); MarkDirty(); RefreshInspector(); }, UiFactory.BgButtonDanger, 10, 22f, 18f);

            EditorUiHelpers.BuildEnumDropdown(card.transform, "Hint Type:", h.hintType, v => { h.hintType = v; MarkDirty(); }, 130f);
            EditorUiHelpers.BuildIntField(card.transform, "Trigger Index:", h.triggerIndex, v => { h.triggerIndex = v; MarkDirty(); }, 130f);
            EditorUiHelpers.BuildStringField(card.transform, "Prefix Text:", h.preText, s => { h.preText = s; MarkDirty(); }, false, 130f);
            EditorUiHelpers.BuildStringField(card.transform, "Suffix Text:", h.postText, s => { h.postText = s; MarkDirty(); }, false, 130f);
            EditorUiHelpers.BuildStringField(card.transform, "Flag Name:", h.flagName, s => { h.flagName = s; MarkDirty(); }, false, 130f);
            EditorUiHelpers.BuildEnumDropdown(card.transform, "Flag Type:", h.flagType, v => { h.flagType = v; MarkDirty(); }, 130f);
            EditorUiHelpers.BuildToggleField(card.transform, "Expected Flag Value", h.boolValue, v => { h.boolValue = v; MarkDirty(); });
        }
        UiFactory.CreateButton("AddHint", parent, "+ Add Hint", () =>
        {
            item.hints.Add(new AilmentHintSubDefinition());
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButton, 11, 120f, 24f);

        // Triggers Selector
        EditorUiHelpers.CreateSectionHeader(parent, $"Triggers ({item.triggers.Count})");
        if (_selectedTriggerIndex >= item.triggers.Count) _selectedTriggerIndex = item.triggers.Count - 1;
        if (_selectedTriggerIndex < 0 && item.triggers.Count > 0) _selectedTriggerIndex = 0;

        for (int i = 0; i < item.triggers.Count; i++)
        {
            var idx = i;
            var tr = item.triggers[idx] ??= new AilmentTriggerSubDefinition();
            var row = new GameObject($"Trig_{idx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 24f;
            rLe.preferredHeight = 24f;
            rLe.flexibleHeight = 0f;
            var hh = row.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 4;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = false;

            var selBtn = UiFactory.CreateButton("Sel", row.transform, $"Trigger #{idx}: {tr.triggerType} ({tr.steps?.Count ?? 0} steps)", () =>
            {
                _selectedTriggerIndex = idx;
                _selectedStepIndex = 0;
                RefreshInspector();
            }, idx == _selectedTriggerIndex ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, null, 24f);
            selBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            selBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;

            UiFactory.CreateButton("Del", row.transform, "-", () =>
            {
                item.triggers.RemoveAt(idx);
                if (_selectedTriggerIndex >= item.triggers.Count) _selectedTriggerIndex = item.triggers.Count - 1;
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        UiFactory.CreateButton("AddTrig", parent, "+ Add Trigger", () =>
        {
            item.triggers.Add(new AilmentTriggerSubDefinition { steps = new List<AilmentStepSubDefinition>() });
            _selectedTriggerIndex = item.triggers.Count - 1;
            _selectedStepIndex = 0;
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButtonAccent, 11, 130f, 24f);

        if (_selectedTriggerIndex >= 0 && _selectedTriggerIndex < item.triggers.Count && item.triggers[_selectedTriggerIndex] != null)
        {
            BuildTriggerInspector(parent, item.triggers[_selectedTriggerIndex], _selectedTriggerIndex);
        }
    }

    private void BuildTriggerInspector(Transform parent, AilmentTriggerSubDefinition tr, int tIdx)
    {
        tr.steps ??= new List<AilmentStepSubDefinition>();
        EditorUiHelpers.CreateSectionHeader(parent, $"Selected Trigger #{tIdx}: {tr.triggerType}");
        EditorUiHelpers.BuildEnumDropdown(parent, "Trigger Type:", tr.triggerType, v => { tr.triggerType = v; MarkDirty(); RefreshInspector(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Steps Process Mode:", tr.stepsProcessType, v => { tr.stepsProcessType = v; MarkDirty(); });
        EditorUiHelpers.BuildFloatField(parent, "Percent Chance:", tr.perentChance, v => { tr.perentChance = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Threshold Value:", tr.thresholdValue, v => { tr.thresholdValue = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Execute Limit:", tr.executeLimit, v => { tr.executeLimit = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Verbalized Line Index:", tr.verbalizedIndex, v => { tr.verbalizedIndex = v; MarkDirty(); });

        EditorUiHelpers.BuildToggleField(parent, "Default Disabled", tr.defaultDisabled, v => { tr.defaultDisabled = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Threshold Persistent", tr.thresholdPersistent, v => { tr.thresholdPersistent = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Audibalized (SFX)", tr.audibalized, v => { tr.audibalized = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Verbalized (Dialog Line)", tr.verbalized, v => { tr.verbalized = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Check Focus", tr.focusMatters, v => { tr.focusMatters = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Trigger When Unfocused", tr.onUnfocused, v => { tr.onUnfocused = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Check Exhaustion", tr.exhaustionMatters, v => { tr.exhaustionMatters = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Trigger When Exhausted", tr.onExhausted, v => { tr.onExhausted = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Check Upset", tr.upsetMatters, v => { tr.upsetMatters = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Trigger When Upset", tr.onUpset, v => { tr.onUpset = v; MarkDirty(); });

        EditorUiHelpers.CreateSubHeader(parent, $"Trigger Steps ({tr.steps.Count})");
        if (_selectedStepIndex >= tr.steps.Count) _selectedStepIndex = tr.steps.Count - 1;
        if (_selectedStepIndex < 0 && tr.steps.Count > 0) _selectedStepIndex = 0;

        for (int i = 0; i < tr.steps.Count; i++)
        {
            var sIdx = i;
            var st = tr.steps[sIdx] ??= new AilmentStepSubDefinition();
            var sRow = new GameObject($"AStep_{sIdx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            sRow.transform.SetParent(parent, false);
            var srLe = sRow.AddComponent<LayoutElement>();
            srLe.minHeight = 24f;
            srLe.preferredHeight = 24f;
            srLe.flexibleHeight = 0f;
            var hh = sRow.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 4;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = false;

            var selBtn = UiFactory.CreateButton("Sel", sRow.transform, $"Step #{sIdx}: {st.stepType}", () =>
            {
                _selectedStepIndex = sIdx;
                RefreshInspector();
            }, sIdx == _selectedStepIndex ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, null, 24f);
            selBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            selBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;

            UiFactory.CreateButton("Del", sRow.transform, "-", () =>
            {
                tr.steps.RemoveAt(sIdx);
                if (_selectedStepIndex >= tr.steps.Count) _selectedStepIndex = tr.steps.Count - 1;
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        UiFactory.CreateButton("AddAStep", parent, "+ Add Trigger Step", () =>
        {
            tr.steps.Add(new AilmentStepSubDefinition
            {
                moveModifier = new MoveModifier(),
                matchModifier = new MatchModifier(),
                giftModifier = new GiftModifier(),
                girlConditions = new List<GirlCondition>(),
                moveConditions = new List<MoveCondition>(),
                matchConditions = new List<MatchCondition>(),
                giftConditions = new List<GiftCondition>()
            });
            _selectedStepIndex = tr.steps.Count - 1;
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButtonAccent, 11, 145f, 24f);

        if (_selectedStepIndex >= 0 && _selectedStepIndex < tr.steps.Count && tr.steps[_selectedStepIndex] != null)
        {
            BuildAilmentStepInspector(parent, tr.steps[_selectedStepIndex], _selectedStepIndex);
        }
    }

    private void BuildAilmentStepInspector(Transform parent, AilmentStepSubDefinition st, int sIdx)
    {
        EditorUiHelpers.CreateSubHeader(parent, $"Selected Step #{sIdx} Details");
        EditorUiHelpers.BuildEnumDropdown(parent, "Step Type:", st.stepType, v => { st.stepType = v; MarkDirty(); RefreshInspector(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Flag Type:", st.flagType, v => { st.flagType = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Comparison:", st.comparisonType, v => { st.comparisonType = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Flag / Key Name:", st.stringValue, s => { st.stringValue = s; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Delta / Trigger Index:", st.intValue, v => { st.intValue = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Boolean Flag / Enabled", st.boolValue, v => { st.boolValue = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Execute Ability:", st.abilityDefinition, Game.Data?.Abilities?.GetAll(), a => a.name, a => { st.abilityDefinition = a; MarkDirty(); });

        if (st.moveModifier != null)
        {
            EditorUiHelpers.CreateSubHeader(parent, "Move Modifier");
            EditorUiHelpers.BuildToggleField(parent, "Block Move Cost", st.moveModifier.blockMoveCost, v => { st.moveModifier.blockMoveCost = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Block Stamina Cost", st.moveModifier.blockStaminaCost, v => { st.moveModifier.blockStaminaCost = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Block Stamina Recovery", st.moveModifier.blockStaminaRecover, v => { st.moveModifier.blockStaminaRecover = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Switch Girl Focus After Move", st.moveModifier.postSwitchGirlFocus, v => { st.moveModifier.postSwitchGirlFocus = v; MarkDirty(); });
        }

        if (st.giftModifier != null)
        {
            EditorUiHelpers.CreateSubHeader(parent, "Gift Modifier");
            EditorUiHelpers.BuildToggleField(parent, "Block Gift", st.giftModifier.blockGift, v => { st.giftModifier.blockGift = v; MarkDirty(); });
        }

        var allTokens = Game.Data?.Tokens?.GetAll();
        if (st.matchModifier != null)
        {
            var mm = st.matchModifier;
            EditorUiHelpers.CreateSubHeader(parent, "Match Modifier");
            EditorUiHelpers.BuildToggleField(parent, "Absorb Match", mm.absorb, v => { mm.absorb = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Absorb Goes To Alt Girl", mm.absorbAltGirl, v => { mm.absorbAltGirl = v; MarkDirty(); });
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Filter Token:", mm.tokenDefinition, allTokens, t => t.tokenName, t => { mm.tokenDefinition = t; MarkDirty(); });
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Replace With Token:", mm.replaceDefinition, allTokens, t => t.tokenName, t => { mm.replaceDefinition = t; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Replace Priority", mm.replacePriority, v => { mm.replacePriority = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Skip Most Fav Factor", mm.skipMostFavFactor, v => { mm.skipMostFavFactor = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Skip Least Fav Factor", mm.skipLeastFavFactor, v => { mm.skipLeastFavFactor = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Apply Points Operation 1", mm.pointsOp, v => { mm.pointsOp = v; MarkDirty(); });
            EditorUiHelpers.BuildEnumDropdown(parent, "Points Operation 1:", mm.pointsOperation, v => { mm.pointsOperation = v; MarkDirty(); });
            EditorUiHelpers.BuildFloatField(parent, "Points Factor 1:", mm.pointsFactor, v => { mm.pointsFactor = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Apply Points Operation 2", mm.pointsOp2, v => { mm.pointsOp2 = v; MarkDirty(); });
            EditorUiHelpers.BuildEnumDropdown(parent, "Points Operation 2:", mm.pointsOperation2, v => { mm.pointsOperation2 = v; MarkDirty(); });
            EditorUiHelpers.BuildFloatField(parent, "Points Factor 2:", mm.pointsFactor2, v => { mm.pointsFactor2 = v; MarkDirty(); });
        }

        BuildConditionList(parent, "Girl Conditions", st.girlConditions ??= new List<GirlCondition>(), c =>
        {
            EditorUiHelpers.BuildEnumDropdown(parent, "Girl Condition Type:", c.type, v => { c.type = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Ailment:", c.ailmentDefinition, Game.Data?.Ailments?.GetAll(), a => a.name, a => { c.ailmentDefinition = a; MarkDirty(); }, true, 145f);
            EditorUiHelpers.BuildToggleField(parent, "Other Girl", c.otherGirl, v => { c.otherGirl = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Invert", c.inverse, v => { c.inverse = v; MarkDirty(); });
        });

        BuildConditionList(parent, "Move Conditions", st.moveConditions ??= new List<MoveCondition>(), c =>
        {
            EditorUiHelpers.BuildEnumDropdown(parent, "Move Condition Type:", c.type, v => { c.type = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Token Mode:", c.tokenType, v => { c.tokenType = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Token:", c.tokenDefinition, allTokens, t => t.tokenName, t => { c.tokenDefinition = t; MarkDirty(); }, true, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Resource Type:", c.resourceType, v => { c.resourceType = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Comparison:", c.comparison, v => { c.comparison = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildIntField(parent, "Threshold Value:", c.val, v => { c.val = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildToggleField(parent, "Bool Flag", c.boolValue, v => { c.boolValue = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Invert", c.inverse, v => { c.inverse = v; MarkDirty(); });
        });

        BuildConditionList(parent, "Match Conditions", st.matchConditions ??= new List<MatchCondition>(), c =>
        {
            EditorUiHelpers.BuildEnumDropdown(parent, "Match Condition Type:", c.type, v => { c.type = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Token Mode:", c.tokenType, v => { c.tokenType = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Token:", c.tokenDefinition, allTokens, t => t.tokenName, t => { c.tokenDefinition = t; MarkDirty(); }, true, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Resource Type:", c.resourceType, v => { c.resourceType = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Comparison:", c.comparison, v => { c.comparison = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildIntField(parent, "Threshold Value:", c.val, v => { c.val = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildToggleField(parent, "Bool Flag", c.boolValue, v => { c.boolValue = v; MarkDirty(); });
            EditorUiHelpers.BuildToggleField(parent, "Invert", c.inverse, v => { c.inverse = v; MarkDirty(); });
        });

        BuildConditionList(parent, "Gift Conditions", st.giftConditions ??= new List<GiftCondition>(), c =>
        {
            EditorUiHelpers.BuildEnumDropdown(parent, "Gift Condition Type:", c.type, v => { c.type = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildEnumDropdown(parent, "Date Gift Sub-Type:", c.dateGiftType, v => { c.dateGiftType = v; MarkDirty(); }, 145f);
            EditorUiHelpers.BuildDefinitionDropdown(parent, "Item:", c.itemDefinition, Game.Data?.Items?.GetAll(), i => i.itemName, i => { c.itemDefinition = i; MarkDirty(); }, true, 145f);
            EditorUiHelpers.BuildToggleField(parent, "Invert", c.inverse, v => { c.inverse = v; MarkDirty(); });
        });
    }

    private void BuildConditionList<TCond>(Transform parent, string title, List<TCond> list, System.Action<TCond> buildFields)
        where TCond : class, new()
    {
        EditorUiHelpers.CreateSubHeader(parent, $"{title} ({list.Count})");
        for (int i = 0; i < list.Count; i++)
        {
            var idx = i;
            var cond = list[idx] ??= new TCond();
            var hdr = new GameObject($"CondHdr_{idx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hdr.transform.SetParent(parent, false);
            hdr.AddComponent<LayoutElement>().preferredHeight = 20f;
            var hh = hdr.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 4;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = false;
            UiFactory.CreateText("L", hdr.transform, $"{title} #{idx}", 11, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Del", hdr.transform, "-", () => { list.RemoveAt(idx); MarkDirty(); RefreshInspector(); }, UiFactory.BgButtonDanger, 10, 22f, 18f);
            buildFields(cond);
        }
        UiFactory.CreateButton($"Add_{title}", parent, $"+ Add {title}", () =>
        {
            list.Add(new TCond());
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButton, 11, 165f, 22f);
    }

    protected override string SaveItemToDisk(AilmentDefinition item, InsertStyle insertStyle, int priority)
        => AilmentJson.SaveToFile(item, Plugin.OverridesAilmentsDir, insertStyle, priority);
}
