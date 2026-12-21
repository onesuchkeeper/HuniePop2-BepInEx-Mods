using DataLoader.GameData.Metadata;
using System.Collections.Generic;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Questions;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class QuestionEditorOverlay : GameDataEditorOverlayBase<QuestionDefinition>
{
    private static QuestionEditorOverlay _activeInstance;
    private int _nextAnswerLocalId = 100;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_QuestionEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Fav Question Editor";
    protected override GameDataType DataType => GameDataType.Question;
    protected override object GetDataContainer() => Game.Data?.Questions;
    protected override IEnumerable<QuestionDefinition> GetAllDefinitions() => Game.Data?.Questions?.GetAll();

    protected override string FormatDisplayName(QuestionDefinition def)
        => string.IsNullOrWhiteSpace(def?.questionName) ? (def?.name ?? "(Unnamed Question)") : def.questionName;

    protected override QuestionDefinition CloneDefinition(QuestionDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<QuestionDefinition>();
        copy.questionName = string.IsNullOrWhiteSpace(source.questionName) ? $"Question {runtimeId}" : $"{source.questionName} (Copy)";
        copy.name = copy.questionName;
        copy.questionText = source.questionText;
        copy.questionAnswers = source.questionAnswers != null ? new List<string>(source.questionAnswers) : new List<string>();
        var srcExp = source.GetExpansion();
        var dstExp = copy.GetExpansion();
        if (srcExp != null && dstExp != null)
        {
            for (int i = 0; i < copy.questionAnswers.Count; i++)
            {
                var aid = srcExp.AnswerLookup.TryGetId(i, out var r) ? r : new RelativeId(-1, i);
                _ = dstExp.AnswerLookup[aid];
            }
        }
        return copy;
    }

    protected override QuestionDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<QuestionDefinition>();
        def.questionName = $"Question {runtimeId}";
        def.name = def.questionName;
        def.questionText = "What do you like?";
        def.questionAnswers = new List<string> { "Option A", "Option B" };
        var exp = def.GetExpansion();
        var srcId = ModMetadataManager.GetActiveSourceId();
        _ = exp.AnswerLookup[new RelativeId(srcId, _nextAnswerLocalId++)];
        _ = exp.AnswerLookup[new RelativeId(srcId, _nextAnswerLocalId++)];
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, QuestionDefinition item)
    {
        var exp = item.GetExpansion();
        item.questionAnswers ??= new List<string>();

        EditorUiHelpers.CreateSectionHeader(parent, "Question Properties");
        EditorUiHelpers.BuildStringField(parent, "Question Name:", item.questionName, v => { item.questionName = v; item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Prompt Text:", item.questionText, v => { item.questionText = v; MarkDirty(); }, multiline: true);

        EditorUiHelpers.CreateSectionHeader(parent, $"Answers ({item.questionAnswers.Count})");
        for (int i = 0; i < item.questionAnswers.Count; i++)
        {
            var idx = i;
            var ansId = exp != null && exp.AnswerLookup.TryGetId(idx, out var r) ? r : new RelativeId(-1, idx);

            var row = UiFactory.CreatePanel($"Ans_{idx}", parent, UiFactory.BgRow);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 28f;
            rLe.preferredHeight = 28f;
            rLe.flexibleHeight = 0f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Id", row.transform, $"[{ansId}] #{idx}:", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 86f;
            var inp = UiFactory.CreateInputField("Txt", row.transform, item.questionAnswers[idx] ?? string.Empty, s =>
            {
                item.questionAnswers[idx] = s;
                MarkDirty();
            }, false, 24f);
            inp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                item.questionAnswers.RemoveAt(idx);
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        UiFactory.CreateButton("AddAns", parent, "+ Add Answer", () =>
        {
            var srcId = ModMetadataManager.GetActiveSourceId();
            var newId = new RelativeId(srcId, _nextAnswerLocalId++);
            var slot = exp != null ? exp.AnswerLookup[newId] : item.questionAnswers.Count;
            while (item.questionAnswers.Count <= slot) item.questionAnswers.Add(string.Empty);
            item.questionAnswers[slot] = $"Answer {slot + 1}";
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButtonAccent, 11, 130f, 24f);
    }

    protected override string SaveItemToDisk(QuestionDefinition item, InsertStyle insertStyle, int priority)
        => FavQuestionJson.SaveToFile(item, Plugin.OverridesQuestionsDir, insertStyle, priority);
}
