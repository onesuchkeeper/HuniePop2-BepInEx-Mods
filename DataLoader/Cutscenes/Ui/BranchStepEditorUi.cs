using System;
using System.Collections.Generic;
using System.Globalization;
using DataLoader.Cutscenes.Registry;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Cutscenes.Ui;

/// <summary>
/// Custom inspector UI for <see cref="CutsceneStepType.BRANCH"/> with nested step drill-down.
/// </summary>
public class BranchStepEditorUi : ICutsceneStepEditorUi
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

        _root = new GameObject("BranchInspector", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _root.transform.SetParent(_parent, false);
        var vlg = _root.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GenericStepEditorUi.BuildCommonHeader(_root.transform, _step, _context, Rebuild);

        _step.branches ??= new List<CutsceneBranchSubDefinition>();

        var addBtn = UiFactory.CreateButton("AddBranch", _root.transform, "+ Add Branch", () =>
        {
            _step.branches.Add(new CutsceneBranchSubDefinition());
            _context?.MarkDirty?.Invoke();
            _context?.RefreshStepList?.Invoke();
            Rebuild();
        }, UiFactory.BgButtonAccent);

        for (int i = 0; i < _step.branches.Count; i++)
        {
            var branchIdx = i;
            var branch = _step.branches[i];
            var card = UiFactory.CreatePanel($"Branch_{i}", _root.transform, UiFactory.BgRow);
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

            var title = UiFactory.CreateText("Title", top.transform, $"Branch #{branchIdx} ({branch.conditions?.Count ?? 0} conds, {branch.steps?.Count ?? 0} steps)", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            UiFactory.CreateButton("EditSteps", top.transform, "Edit Branch Steps", () =>
            {
                branch.steps ??= new List<CutsceneStepSubDefinition>();
                _context?.PushStepList?.Invoke($"Branch #{branchIdx}", branch.steps);
            }, UiFactory.BgButtonAccent, 12, 130f, 24f);

            UiFactory.CreateButton("DelBranch", top.transform, "X", () =>
            {
                _step.branches.RemoveAt(branchIdx);
                _context?.MarkDirty?.Invoke();
                _context?.RefreshStepList?.Invoke();
                Rebuild();
            }, UiFactory.BgButtonDanger, 12, 26f, 24f);

            GenericStepEditorUi.BuildCutscenePicker(card.transform, "Redirect Cutscene", branch.cutsceneDefinition, c =>
            {
                branch.cutsceneDefinition = c;
                _context?.MarkDirty?.Invoke();
            });

            branch.conditions ??= new List<LogicCondition>();
            for (int cIdx = 0; cIdx < branch.conditions.Count; cIdx++)
            {
                var condIdx = cIdx;
                var cond = branch.conditions[cIdx];
                var cRow = new GameObject($"Cond_{cIdx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                cRow.transform.SetParent(card.transform, false);
                var cHlg = cRow.GetComponent<HorizontalLayoutGroup>();
                cHlg.spacing = 4;
                cHlg.childControlWidth = true;
                cHlg.childControlHeight = true;
                cHlg.childForceExpandWidth = false;

                var cNames = Enum.GetNames(typeof(LogicConditionType));
                var cValues = (LogicConditionType[])Enum.GetValues(typeof(LogicConditionType));
                var dd = UiFactory.CreateDropdown("CondType", cRow.transform, cNames, Array.IndexOf(cValues, cond.type), idx =>
                {
                    cond.type = cValues[idx];
                    _context?.MarkDirty?.Invoke();
                    Rebuild();
                }, 24f);
                dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                UiFactory.CreateButton("DelCond", cRow.transform, "-", () =>
                {
                    branch.conditions.RemoveAt(condIdx);
                    _context?.MarkDirty?.Invoke();
                    Rebuild();
                }, UiFactory.BgButtonDanger, 12, 24f, 24f);

                BuildConditionDetails(card.transform, cond);
            }

            UiFactory.CreateButton("AddCond", card.transform, "+ Condition", () =>
            {
                branch.conditions.Add(new LogicCondition());
                _context?.MarkDirty?.Invoke();
                Rebuild();
            }, UiFactory.BgButton, 12, null, 24f);
        }
    }

    private void BuildConditionDetails(Transform parent, LogicCondition cond)
    {
        if (cond == null) return;

        var wrap = new GameObject("CondDetails", typeof(RectTransform), typeof(VerticalLayoutGroup));
        wrap.transform.SetParent(parent, false);
        var wVlg = wrap.GetComponent<VerticalLayoutGroup>();
        wVlg.padding = new RectOffset(14, 0, 2, 4);
        wVlg.spacing = 3;
        wVlg.childControlWidth = true;
        wVlg.childControlHeight = true;
        wVlg.childForceExpandWidth = true;
        wVlg.childForceExpandHeight = false;

        var row = new GameObject("QuickRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(wrap.transform, false);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateToggle("Inv", row.transform, "Inverse", cond.inverse, v =>
        {
            cond.inverse = v;
            _context?.MarkDirty?.Invoke();
        }).gameObject.AddComponent<LayoutElement>().preferredWidth = 84f;

        UiFactory.CreateToggle("BoolVal", row.transform, "Bool", cond.boolValue, v =>
        {
            cond.boolValue = v;
            _context?.MarkDirty?.Invoke();
        }).gameObject.AddComponent<LayoutElement>().preferredWidth = 68f;

        var cmpNames = Enum.GetNames(typeof(NumberComparisonType));
        var cmpVals = (NumberComparisonType[])Enum.GetValues(typeof(NumberComparisonType));
        var cmpDd = UiFactory.CreateDropdown("Cmp", row.transform, cmpNames, Array.IndexOf(cmpVals, cond.comparisonType), idx =>
        {
            cond.comparisonType = cmpVals[idx];
            _context?.MarkDirty?.Invoke();
        }, 24f);
        cmpDd.gameObject.AddComponent<LayoutElement>().preferredWidth = 110f;

        var intIn = UiFactory.CreateInputField("IntVal", row.transform, cond.intValue.ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s, out var val))
            {
                cond.intValue = val;
                _context?.MarkDirty?.Invoke();
            }
        }, false, 24f, "Int");
        intIn.gameObject.AddComponent<LayoutElement>().preferredWidth = 62f;

        var strIn = UiFactory.CreateInputField("StrVal", row.transform, cond.stringValue ?? string.Empty, s =>
        {
            cond.stringValue = s;
            _context?.MarkDirty?.Invoke();
        }, false, 24f, "String / Flag");
        strIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (cond.girlDefinition != null || cond.type == LogicConditionType.WING_COUNT || cond.type == LogicConditionType.FRUIT_COUNT || cond.type == LogicConditionType.GIRL_ORIENTATION)
        {
            GenericStepEditorUi.BuildGirlPicker(wrap.transform, "Girl", cond.girlDefinition, g =>
            {
                cond.girlDefinition = g;
                _context?.MarkDirty?.Invoke();
            });
        }
        if (cond.locationDefinition != null || cond.type == LogicConditionType.LOCATION)
        {
            GenericStepEditorUi.BuildLocationPicker(wrap.transform, "Location", cond.locationDefinition, l =>
            {
                cond.locationDefinition = l;
                _context?.MarkDirty?.Invoke();
            });
        }
        if (cond.girlPairDefinition != null || cond.type == LogicConditionType.GIRL_PAIR)
        {
            GenericStepEditorUi.BuildGirlPairPicker(wrap.transform, "Girl Pair", cond.girlPairDefinition, p =>
            {
                cond.girlPairDefinition = p;
                _context?.MarkDirty?.Invoke();
            });
        }
        if (cond.itemDefinition != null)
        {
            GenericStepEditorUi.BuildItemPicker(wrap.transform, "Item", cond.itemDefinition, it =>
            {
                cond.itemDefinition = it;
                _context?.MarkDirty?.Invoke();
            });
        }
    }
}
