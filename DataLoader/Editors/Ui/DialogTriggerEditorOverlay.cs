using System.Collections.Generic;
using DataLoader.Cutscenes.Registry;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.DialogTriggers;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class DialogTriggerEditorOverlay : GameDataEditorOverlayBase<DialogTriggerDefinition>
{
    private static DialogTriggerEditorOverlay _activeInstance;

    private GirlDefinition _selectedGirl;
    private DialogLineStepEditorUi _lineEditor;
    private DialogLine _activeEditedLine;
    private int _activeEditedLineIndex = -1;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_DialogTriggerEditorCanvas", ref _activeInstance);

    protected override void OnClosing()
    {
        CloseLineEditor();
        _activeInstance = null;
    }

    protected override string EditorTitle => "Dialog Trigger Editor";
    protected override GameDataType DataType => GameDataType.DialogTrigger;
    protected override object GetDataContainer() => Game.Data?.DialogTriggers;
    protected override IEnumerable<DialogTriggerDefinition> GetAllDefinitions() => Game.Data?.DialogTriggers?.GetAll();
    protected override string FormatDisplayName(DialogTriggerDefinition def) => string.IsNullOrWhiteSpace(def?.name) ? "(Unnamed Trigger)" : def.name;

    protected override DialogTriggerDefinition CloneDefinition(DialogTriggerDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<DialogTriggerDefinition>();
        copy.name = string.IsNullOrWhiteSpace(source.name) ? $"DialogTrigger_{runtimeId}" : $"{source.name}_Copy";
        copy.forceType = source.forceType;
        copy.responseTriggerDefinition = source.responseTriggerDefinition;
        copy.priority = source.priority;
        copy.dialogLineSets = new List<DialogTriggerLineSet>();
        return copy;
    }

    protected override DialogTriggerDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<DialogTriggerDefinition>();
        def.name = $"DialogTrigger_{runtimeId}";
        def.dialogLineSets = new List<DialogTriggerLineSet>();
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, DialogTriggerDefinition item)
    {
        _lineEditor?.Unbind();

        if (_activeEditedLine != null)
        {
            var hdr = UiFactory.CreatePanel("LineHdr", parent, UiFactory.BgDark);
            var hLe = hdr.AddComponent<LayoutElement>();
            hLe.minHeight = 28f;
            hLe.preferredHeight = 28f;
            hLe.flexibleHeight = 0f;
            var hlg = hdr.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 3, 3);
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateButton("Back", hdr.transform, "← Back", () =>
            {
                CloseLineEditor();
                RefreshInspector();
            }, UiFactory.BgButton, 12, 76f, 22f);
            UiFactory.CreateText("Title", hdr.transform, $"[{_selectedGirl?.girlName ?? "Girl"}] Line #{_activeEditedLineIndex}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _lineEditor ??= new DialogLineStepEditorUi { StandaloneMode = true };
            _lineEditor.StandaloneMode = true;
            _lineEditor.BuildUi(parent, new CutsceneEditorContext { MarkDirty = MarkDirty });
            _lineEditor.Bind(new CutsceneStepSubDefinition
            {
                stepType = CutsceneStepType.DIALOG_LINE,
                dialogLine = _activeEditedLine
            });
            return;
        }

        EditorUiHelpers.CreateSectionHeader(parent, "Trigger Properties");
        EditorUiHelpers.BuildStringField(parent, "Trigger Name:", item.name, v => { item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Force Behavior:", item.forceType, v => { item.forceType = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Response Trigger:", item.responseTriggerDefinition, GetAllDefinitions(), d => d.name, d =>
        {
            item.responseTriggerDefinition = d;
            MarkDirty();
        });
        EditorUiHelpers.BuildIntField(parent, "Priority:", item.priority, v => { item.priority = v; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Per-Girl Dialog Lines");
        var girls = Game.Data?.Girls?.GetAll();
        if (girls == null || girls.Count == 0)
        {
            UiFactory.CreateText("NoGirls", parent, "No girls loaded.", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        if (_selectedGirl == null || !girls.Contains(_selectedGirl))
        {
            _selectedGirl = girls[0];
        }

        EditorUiHelpers.BuildDefinitionDropdown(parent, "Character:", _selectedGirl, girls, g => g.girlName, g =>
        {
            _selectedGirl = g;
            RefreshInspector();
        }, allowNone: false);

        if (_selectedGirl == null) return;
        var girlId = GameDataJsonUtility.GetId(_selectedGirl);
        var exp = item.GetExpansion();
        var lineSet = exp.GetLineSetOrNew(item, girlId);
        lineSet.dialogLines ??= new List<DialogLine>();

        for (int i = 0; i < lineSet.dialogLines.Count; i++)
        {
            var idx = i;
            var line = lineSet.dialogLines[idx] ??= new DialogLine();
            var preview = !string.IsNullOrWhiteSpace(line.dialogText)
                ? (line.dialogText.Length > 52 ? line.dialogText.Substring(0, 52) + "..." : line.dialogText)
                : "(empty text)";
            var aud = line.audioClip != null ? $" [{line.audioClip.name}]" : " [no audio]";

            var row = UiFactory.CreatePanel($"Line_{idx}", parent, UiFactory.BgRow);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 26f;
            rLe.preferredHeight = 26f;
            rLe.flexibleHeight = 0f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Lbl", row.transform, $"#{idx}: {preview}{aud}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Edit", row.transform, "Edit Line...", () =>
            {
                _activeEditedLine = line;
                _activeEditedLineIndex = idx;
                RefreshInspector();
            }, UiFactory.BgButtonAccent, 11, 86f, 22f);
            UiFactory.CreateButton("Del", row.transform, "-", () =>
            {
                lineSet.dialogLines.RemoveAt(idx);
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 22f);
        }

        UiFactory.CreateButton("AddLine", parent, "+ Add Dialog Line", () =>
        {
            var nl = new DialogLine();
            lineSet.dialogLines.Add(nl);
            MarkDirty();
            _activeEditedLine = nl;
            _activeEditedLineIndex = lineSet.dialogLines.Count - 1;
            RefreshInspector();
        }, UiFactory.BgButtonAccent, 11, 145f, 24f);
    }

    private void CloseLineEditor()
    {
        _lineEditor?.Unbind();
        _lineEditor = null;
        _activeEditedLine = null;
        _activeEditedLineIndex = -1;
    }

    protected override string SaveItemToDisk(DialogTriggerDefinition item, InsertStyle insertStyle, int priority)
        => DialogTriggerJson.SaveToFile(item, Plugin.OverridesDialogTriggersDir, includeLines: true, insertStyle, priority);
}
