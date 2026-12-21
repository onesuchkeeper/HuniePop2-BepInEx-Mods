using System.Collections.Generic;
using DataLoader.Cutscenes.Registry;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Cutscenes.Ui;

/// <summary>
/// Custom inspector UI for <see cref="CutsceneStepType.DIALOG_OPTIONS"/> with nested step drill-down.
/// </summary>
public class DialogOptionsStepEditorUi : ICutsceneStepEditorUi
{
    private Transform _parent;
    private CutsceneEditorContext _context;
    private CutsceneStepSubDefinition _step;
    private GameObject _root;

    public void BuildUi(Transform parent, CutsceneEditorContext context)
    {
        _parent = parent;
        _context = context;
    }

    public void Bind(CutsceneStepSubDefinition step)
    {
        _step = step;
        Rebuild();
    }

    public void Unbind()
    {
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
            _root = null;
        }
        _step = null;
    }

    private void Rebuild()
    {
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
            _root = null;
        }

        if (_parent == null || _step == null) return;

        _root = new GameObject("DialogOptionsInspector", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _root.transform.SetParent(_parent, false);
        var vlg = _root.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GenericStepEditorUi.BuildCommonHeader(_root.transform, _step, _context, Rebuild);

        UiFactory.CreateToggle("ShuffleOptions", _root.transform, "Shuffle Options", _step.boolValue, v =>
        {
            _step.boolValue = v;
            _context?.MarkDirty?.Invoke();
        });

        _step.dialogOptions ??= new List<CutsceneDialogOptionSubDefinition>();

        UiFactory.CreateButton("AddOption", _root.transform, "+ Add Dialog Option", () =>
        {
            _step.dialogOptions.Add(new CutsceneDialogOptionSubDefinition { dialogOptionText = "New Option" });
            _context?.MarkDirty?.Invoke();
            _context?.RefreshStepList?.Invoke();
            Rebuild();
        }, UiFactory.BgButtonAccent);

        for (int i = 0; i < _step.dialogOptions.Count; i++)
        {
            var optIdx = i;
            var opt = _step.dialogOptions[i];
            var card = UiFactory.CreatePanel($"Option_{i}", _root.transform, UiFactory.BgRow);
            var cVlg = card.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(8, 8, 6, 6);
            cVlg.spacing = 4;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            var top = new GameObject("Top", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            top.transform.SetParent(card.transform, false);
            var tHlg = top.GetComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 6;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = false;

            var title = UiFactory.CreateText("Title", top.transform, $"Option #{optIdx} ({opt.steps?.Count ?? 0} steps)", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            UiFactory.CreateButton("EditSteps", top.transform, "Edit Option Steps", () =>
            {
                opt.steps ??= new List<CutsceneStepSubDefinition>();
                _context?.PushStepList?.Invoke($"Option #{optIdx}", opt.steps);
            }, UiFactory.BgButtonAccent, 12, 130f, 24f);

            UiFactory.CreateButton("DelOpt", top.transform, "X", () =>
            {
                _step.dialogOptions.RemoveAt(optIdx);
                _context?.MarkDirty?.Invoke();
                _context?.RefreshStepList?.Invoke();
                Rebuild();
            }, UiFactory.BgButtonDanger, 12, 26f, 24f);

            var textRow = UiFactory.CreateLabeledRow(card.transform, "Option Text");
            var textIn = UiFactory.CreateInputField("OptText", textRow.transform, opt.dialogOptionText ?? string.Empty, s =>
            {
                opt.dialogOptionText = s;
                _context?.MarkDirty?.Invoke();
            });
            textIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            UiFactory.CreateToggle("YuriOpt", card.transform, "Has Yuri Variant", opt.yuri, v =>
            {
                opt.yuri = v;
                _context?.MarkDirty?.Invoke();
                Rebuild();
            });

            if (opt.yuri)
            {
                var yRow = UiFactory.CreateLabeledRow(card.transform, "Yuri Text");
                var yIn = UiFactory.CreateInputField("YuriOptText", yRow.transform, opt.yuriDialogOptionText ?? string.Empty, s =>
                {
                    opt.yuriDialogOptionText = s;
                    _context?.MarkDirty?.Invoke();
                });
                yIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
        }
    }
}
