using System.Collections.Generic;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Codes;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class CodeEditorOverlay : GameDataEditorOverlayBase<CodeDefinition>
{
    private static CodeEditorOverlay _activeInstance;
    private string _plainCodeInput = string.Empty;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_CodeEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Secret Code Editor";
    protected override GameDataType DataType => GameDataType.Code;
    protected override object GetDataContainer() => Game.Data?.Codes;
    protected override IEnumerable<CodeDefinition> GetAllDefinitions() => Game.Data?.Codes?.GetAll();

    protected override string FormatDisplayName(CodeDefinition def)
    {
        if (def == null) return "(null)";
        return !string.IsNullOrWhiteSpace(def.onMessage) ? $"{def.codeType}: {def.onMessage}" : $"{def.codeType} ({def.name})";
    }

    protected override CodeDefinition CloneDefinition(CodeDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<CodeDefinition>();
        copy.codeType = source.codeType;
        copy.codeHash = source.codeHash;
        copy.onMessage = source.onMessage;
        copy.offMessage = source.offMessage;
        copy.disabled = source.disabled;
        copy.name = $"Code_{runtimeId}";
        return copy;
    }

    protected override CodeDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<CodeDefinition>();
        def.name = $"Code_{runtimeId}";
        def.onMessage = "Code Activated";
        def.offMessage = "Code Deactivated";
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, CodeDefinition item)
    {
        EditorUiHelpers.CreateSectionHeader(parent, "Code Settings");
        EditorUiHelpers.BuildEnumDropdown(parent, "Code Type:", item.codeType, v => { item.codeType = v; MarkDirty(); });
        var hashInput = EditorUiHelpers.BuildStringField(parent, "Code Hash (MD5):", item.codeHash, v => { item.codeHash = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "On Message:", item.onMessage, v => { item.onMessage = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Off Message:", item.offMessage, v => { item.offMessage = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Disabled", item.disabled, v => { item.disabled = v; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Hash Generator Utility");
        var utilRow = UiFactory.CreateLabeledRow(parent, "Plaintext Code:", 155f);
        var uLe = utilRow.AddComponent<LayoutElement>();
        uLe.minHeight = 26f;
        uLe.preferredHeight = 26f;
        uLe.flexibleHeight = 0f;

        var previewLabel = UiFactory.CreateText("HashPreview", parent,
            string.IsNullOrEmpty(_plainCodeInput) ? "Preview MD5: (enter plaintext above)" : $"Preview MD5: {MD5Utility.Encrypt(_plainCodeInput.Trim())}",
            11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        var pLe = previewLabel.gameObject.AddComponent<LayoutElement>();
        pLe.minHeight = 20f;
        pLe.preferredHeight = 20f;
        pLe.flexibleHeight = 0f;

        InputField plainInput = null;
        plainInput = UiFactory.CreateInputField("PlainCodeIn", utilRow.transform, _plainCodeInput, s =>
        {
            var upper = (s ?? string.Empty).ToUpperInvariant();
            if (plainInput != null && plainInput.text != upper)
            {
                plainInput.SetTextWithoutNotify(upper);
            }
            _plainCodeInput = upper;
            var trimmed = upper.Trim();
            previewLabel.text = string.IsNullOrEmpty(trimmed)
                ? "Preview MD5: (enter plaintext above)"
                : $"Preview MD5: {MD5Utility.Encrypt(trimmed)}";
        }, false, 26f, "ENTER SECRET CODE (UPPERCASE)...");
        plainInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("ApplyHash", utilRow.transform, "Hash -> Code Hash", () =>
        {
            var normalized = (_plainCodeInput ?? string.Empty).ToUpperInvariant().Trim();
            var computed = MD5Utility.Encrypt(normalized);
            item.codeHash = computed;
            hashInput.text = computed;
            MarkDirty();
            SetStatus($"Generated MD5 hash for '{normalized}': {computed}");
        }, UiFactory.BgButtonAccent, 11, 136f, 26f);
    }

    protected override string SaveItemToDisk(CodeDefinition item, InsertStyle insertStyle, int priority)
        => CodeJson.SaveToFile(item, Plugin.OverridesCodesDir, insertStyle, priority);
}
