using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataLoader.Cutscenes.Registry;
using Hp2BaseMod;
using Hp2BaseMod.ModGameData;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Cutscenes.Ui;

/// <summary>
/// Declarative generic inspector UI for <see cref="CutsceneStepSubDefinition"/>.
/// Renders optional Common Header, optional Doll Target section, and configured <see cref="StepFieldBinding"/>s.
/// </summary>
public class GenericStepEditorUi : ICutsceneStepEditorUi
{
    private readonly bool _includeCommonHeader;
    private readonly bool _includeDollTarget;
    private readonly IReadOnlyList<StepFieldBinding> _fields;

    private Transform _parent;
    private CutsceneEditorContext _context;
    private CutsceneStepSubDefinition _step;
    private GameObject _root;

    public GenericStepEditorUi(
        bool includeCommonHeader,
        bool includeDollTarget,
        IReadOnlyList<StepFieldBinding> fields)
    {
        _includeCommonHeader = includeCommonHeader;
        _includeDollTarget = includeDollTarget;
        _fields = fields ?? Array.Empty<StepFieldBinding>();
    }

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

    protected void Rebuild()
    {
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
            _root = null;
        }

        if (_parent == null || _step == null) return;

        _root = new GameObject("GenericInspector", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _root.transform.SetParent(_parent, false);
        var vlg = _root.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        if (_includeCommonHeader)
        {
            BuildCommonHeader(_root.transform, _step, _context, Rebuild);
        }

        if (_includeDollTarget)
        {
            BuildDollTargetSection(_root.transform, _step, _context, Rebuild);
        }

        foreach (var field in _fields)
        {
            if (field.VisibleWhen != null && !field.VisibleWhen(_step))
            {
                continue;
            }

            BuildField(_root.transform, field);
        }

        if (_step.stepType == CutsceneStepType.LOAD_GIRL && _step.boolValue && _step.girlDefinition != null)
        {
            BuildLoadGirlExpansionPickers(_root.transform, _step, _context);
        }
    }

    private static void BuildLoadGirlExpansionPickers(Transform parent, CutsceneStepSubDefinition step, CutsceneEditorContext context)
    {
        var girl = step.girlDefinition;
        var girlExp = girl.GetExpansion();
        GirlBodySubDefinition body = null;
        if (girlExp?.Bodies != null && girlExp.Bodies.Count > 0)
        {
            body = girlExp.Bodies.Values.FirstOrDefault(b => b?.Parts != null && b.Parts.Count > 0)
                   ?? girlExp.Bodies.Values.FirstOrDefault();
        }

        var expressions = body?.Expressions != null && body.Expressions.Count > 0 ? body.Expressions : girl.expressions;
        var hairstyles = body?.Hairstyles != null && body.Hairstyles.Count > 0 ? body.Hairstyles : girl.hairstyles;
        var outfits = body?.Outfits != null && body.Outfits.Count > 0 ? body.Outfits : girl.outfits;

        UiFactory.CreateText("GirlExpHdr", parent, "Girl Expansion Lookups", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildLookupDropdownRow(parent, "Expression:", step.expressionIndex,
            expressions?.Select((e, i) =>
            {
                var idTag = girlExp != null && girlExp.ExpressionLookup.TryGetId(i, out var eid) ? $"[{eid}] " : string.Empty;
                return e != null ? $"{i}: {idTag}{e.expressionType}" : $"{i}: (null)";
            }).ToList(),
            idx =>
            {
                step.expressionIndex = idx;
                context?.MarkDirty?.Invoke();
                context?.RefreshStepList?.Invoke();
            });

        BuildLookupDropdownRow(parent, "Hairstyle:", step.hairstyleIndex,
            hairstyles?.Select((h, i) =>
            {
                var idTag = girlExp != null && girlExp.HairstyleLookup.TryGetId(i, out var hid) ? $"[{hid}] " : string.Empty;
                return h != null ? $"{i}: {idTag}{h.hairstyleName}" : $"{i}: (null)";
            }).ToList(),
            idx =>
            {
                step.hairstyleIndex = idx;
                context?.MarkDirty?.Invoke();
                context?.RefreshStepList?.Invoke();
            });

        BuildLookupDropdownRow(parent, "Outfit:", step.outfitIndex,
            outfits?.Select((o, i) =>
            {
                var idTag = girlExp != null && girlExp.OutfitLookup.TryGetId(i, out var oid) ? $"[{oid}] " : string.Empty;
                return o != null ? $"{i}: {idTag}{o.outfitName}" : $"{i}: (null)";
            }).ToList(),
            idx =>
            {
                step.outfitIndex = idx;
                context?.MarkDirty?.Invoke();
                context?.RefreshStepList?.Invoke();
            });
    }

    private static void BuildLookupDropdownRow(Transform parent, string label, int currentIdx, IReadOnlyList<string> labels, Action<int> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(parent, label);
        var opts = new List<string> { "-1: (Default / Current)" };
        if (labels != null) opts.AddRange(labels);
        var sel = currentIdx >= 0 && currentIdx + 1 < opts.Count ? currentIdx + 1 : 0;
        var dd = UiFactory.CreateDropdown($"ExpDd_{label}", row.transform, opts, sel, pos => onChanged(pos - 1));
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildCommonHeader(Transform parent, CutsceneStepSubDefinition step, CutsceneEditorContext context, Action rebuild)
    {
        UiFactory.CreateText("HeaderTitle", parent, $"Step Type: {step.stepType}", 15, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        UiFactory.CreateToggle("SkipStep", parent, "Skip Step", step.skipStep, v =>
        {
            step.skipStep = v;
            context?.MarkDirty?.Invoke();
            context?.RefreshStepList?.Invoke();
        });

        var proceedRow = UiFactory.CreateLabeledRow(parent, "Proceed Type");
        var proceedNames = Enum.GetNames(typeof(CutsceneStepProceedType));
        var proceedValues = (CutsceneStepProceedType[])Enum.GetValues(typeof(CutsceneStepProceedType));
        var pIdx = Array.IndexOf(proceedValues, step.proceedType);
        var dd = UiFactory.CreateDropdown("ProceedDd", proceedRow.transform, proceedNames, pIdx, idx =>
        {
            step.proceedType = proceedValues[idx];
            context?.MarkDirty?.Invoke();
            rebuild?.Invoke();
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        if (step.proceedType == CutsceneStepProceedType.WAIT)
        {
            var pfRow = UiFactory.CreateLabeledRow(parent, "Wait Duration (s)");
            var pf = UiFactory.CreateInputField("WaitDuration", pfRow.transform, step.proceedFloat.ToString("0.##", CultureInfo.InvariantCulture), s =>
            {
                if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
                {
                    step.proceedFloat = val;
                    context?.MarkDirty?.Invoke();
                }
            });
            pf.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }
    }

    public static void BuildDollTargetSection(Transform parent, CutsceneStepSubDefinition step, CutsceneEditorContext context, Action rebuild)
    {
        UiFactory.CreateText("DollTargetHeader", parent, "Doll Target", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var row = UiFactory.CreateLabeledRow(parent, "Target Type");
        var names = Enum.GetNames(typeof(CutsceneStepDollTargetType));
        var values = (CutsceneStepDollTargetType[])Enum.GetValues(typeof(CutsceneStepDollTargetType));
        var dd = UiFactory.CreateDropdown("DollTargetDd", row.transform, names, Array.IndexOf(values, step.dollTargetType), idx =>
        {
            step.dollTargetType = values[idx];
            context?.MarkDirty?.Invoke();
            context?.RefreshStepList?.Invoke();
            rebuild?.Invoke();
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        if (step.dollTargetType == CutsceneStepDollTargetType.GIRL_DEFINITION)
        {
            BuildGirlPicker(parent, "Target Girl", step.targetGirlDefinition, g =>
            {
                step.targetGirlDefinition = g;
                context?.MarkDirty?.Invoke();
                context?.RefreshStepList?.Invoke();
            });
        }
        else if (step.dollTargetType == CutsceneStepDollTargetType.ORIENTATION_TYPE)
        {
            var oRow = UiFactory.CreateLabeledRow(parent, "Orientation");
            var oNames = Enum.GetNames(typeof(DollOrientationType));
            var oValues = (DollOrientationType[])Enum.GetValues(typeof(DollOrientationType));
            var oDd = UiFactory.CreateDropdown("OrientationDd", oRow.transform, oNames, Array.IndexOf(oValues, step.targetDollOrientation), idx =>
            {
                step.targetDollOrientation = oValues[idx];
                context?.MarkDirty?.Invoke();
                context?.RefreshStepList?.Invoke();
            });
            oDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }
        else if (step.dollTargetType == CutsceneStepDollTargetType.FOCUSED)
        {
            UiFactory.CreateToggle("TargetAlt", parent, "Target Alt", step.targetAlt, v =>
            {
                step.targetAlt = v;
                context?.MarkDirty?.Invoke();
                context?.RefreshStepList?.Invoke();
            });
        }
    }

    public static void BuildGirlPicker(Transform parent, string label, GirlDefinition current, Action<GirlDefinition> onChanged)
    {
        var girls = Game.Data?.Girls?.GetAll() ?? new List<GirlDefinition>();
        var options = new List<string> { "(None)" };
        var selected = 0;
        for (int i = 0; i < girls.Count; i++)
        {
            var g = girls[i];
            var relId = g != null ? (g.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(g)) : RelativeId.Default;
            options.Add($"[{relId}] {g?.girlName}");
            if (g == current) selected = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(parent, label);
        var dd = UiFactory.CreateDropdown("GirlDd", row.transform, options, selected, idx =>
        {
            onChanged?.Invoke(idx <= 0 ? null : girls[idx - 1]);
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    public static void BuildCutscenePicker(Transform parent, string label, CutsceneDefinition current, Action<CutsceneDefinition> onChanged)
    {
        var cutscenes = Game.Data?.Cutscenes?.GetAll() ?? new List<CutsceneDefinition>();
        var options = new List<string> { "(None)" };
        var selected = 0;
        for (int i = 0; i < cutscenes.Count; i++)
        {
            var c = cutscenes[i];
            var relId = c != null ? (c.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(c)) : RelativeId.Default;
            options.Add($"[{relId}] {c?.name}");
            if (c == current) selected = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(parent, label);
        var dd = UiFactory.CreateDropdown("CutsceneDd", row.transform, options, selected, idx =>
        {
            onChanged?.Invoke(idx <= 0 ? null : cutscenes[idx - 1]);
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    public static void BuildDialogTriggerPicker(Transform parent, string label, DialogTriggerDefinition current, Action<DialogTriggerDefinition> onChanged)
    {
        var triggers = Game.Data?.DialogTriggers?.GetAll() ?? new List<DialogTriggerDefinition>();
        var options = new List<string> { "(None)" };
        var selected = 0;
        for (int i = 0; i < triggers.Count; i++)
        {
            var t = triggers[i];
            var relId = t != null ? (t.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(t)) : RelativeId.Default;
            options.Add($"[{relId}] {t?.name}");
            if (t == current) selected = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(parent, label);
        var dd = UiFactory.CreateDropdown("TriggerDd", row.transform, options, selected, idx =>
        {
            onChanged?.Invoke(idx <= 0 ? null : triggers[idx - 1]);
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    public static void BuildLocationPicker(Transform parent, string label, LocationDefinition current, Action<LocationDefinition> onChanged)
    {
        var locations = Game.Data?.Locations?.GetAll() ?? new List<LocationDefinition>();
        var options = new List<string> { "(None)" };
        var selected = 0;
        for (int i = 0; i < locations.Count; i++)
        {
            var l = locations[i];
            var relId = l != null ? (l.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(l)) : RelativeId.Default;
            options.Add($"[{relId}] {l?.locationName}");
            if (l == current) selected = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(parent, label);
        var dd = UiFactory.CreateDropdown("LocationDd", row.transform, options, selected, idx =>
        {
            onChanged?.Invoke(idx <= 0 ? null : locations[idx - 1]);
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    public static void BuildGirlPairPicker(Transform parent, string label, GirlPairDefinition current, Action<GirlPairDefinition> onChanged)
    {
        var pairs = Game.Data?.GirlPairs?.GetAll() ?? new List<GirlPairDefinition>();
        var options = new List<string> { "(None)" };
        var selected = 0;
        for (int i = 0; i < pairs.Count; i++)
        {
            var p = pairs[i];
            var relId = p != null ? (p.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(p)) : RelativeId.Default;
            var g1 = p?.girlDefinitionOne?.girlName ?? "?";
            var g2 = p?.girlDefinitionTwo?.girlName ?? "?";
            options.Add($"[{relId}] {g1} + {g2}");
            if (p == current) selected = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(parent, label);
        var dd = UiFactory.CreateDropdown("GirlPairDd", row.transform, options, selected, idx =>
        {
            onChanged?.Invoke(idx <= 0 ? null : pairs[idx - 1]);
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    public static void BuildItemPicker(Transform parent, string label, ItemDefinition current, Action<ItemDefinition> onChanged)
    {
        var items = Game.Data?.Items?.GetAll() ?? new List<ItemDefinition>();
        var options = new List<string> { "(None)" };
        var selected = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var relId = item != null ? (item.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(item)) : RelativeId.Default;
            options.Add($"[{relId}] {item?.itemName}");
            if (item == current) selected = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(parent, label);
        var dd = UiFactory.CreateDropdown("ItemDd", row.transform, options, selected, idx =>
        {
            onChanged?.Invoke(idx <= 0 ? null : items[idx - 1]);
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    private void BuildField(Transform parent, StepFieldBinding field)
    {
        var val = field.Getter?.Invoke(_step);
        switch (field.Kind)
        {
            case StepFieldKind.Bool:
                UiFactory.CreateToggle(field.Label, parent, field.Label, val is bool b && b, v =>
                {
                    field.Setter?.Invoke(_step, v);
                    _context?.MarkDirty?.Invoke();
                    _context?.RefreshStepList?.Invoke();
                    Rebuild();
                });
                break;

            case StepFieldKind.Int:
                {
                    var row = UiFactory.CreateLabeledRow(parent, field.Label);
                    var input = UiFactory.CreateInputField(field.Label, row.transform, (val ?? 0).ToString(), s =>
                    {
                        if (int.TryParse(s, out var parsed))
                        {
                            field.Setter?.Invoke(_step, parsed);
                            _context?.MarkDirty?.Invoke();
                            _context?.RefreshStepList?.Invoke();
                        }
                    });
                    input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    break;
                }

            case StepFieldKind.Float:
                {
                    var row = UiFactory.CreateLabeledRow(parent, field.Label);
                    var f = val is float fv ? fv : 0f;
                    var input = UiFactory.CreateInputField(field.Label, row.transform, f.ToString("0.###", CultureInfo.InvariantCulture), s =>
                    {
                        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                        {
                            field.Setter?.Invoke(_step, parsed);
                            _context?.MarkDirty?.Invoke();
                            _context?.RefreshStepList?.Invoke();
                        }
                    });
                    input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    break;
                }

            case StepFieldKind.String:
            case StepFieldKind.PrefabName:
                {
                    var row = UiFactory.CreateLabeledRow(parent, field.Label);
                    var input = UiFactory.CreateInputField(field.Label, row.transform, val as string ?? string.Empty, s =>
                    {
                        field.Setter?.Invoke(_step, s);
                        _context?.MarkDirty?.Invoke();
                        _context?.RefreshStepList?.Invoke();
                    });
                    if (field.Setter == null) input.readOnly = true;
                    input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    break;
                }

            case StepFieldKind.Enum:
                {
                    var row = UiFactory.CreateLabeledRow(parent, field.Label);
                    var names = Enum.GetNames(field.EnumType);
                    var values = Enum.GetValues(field.EnumType);
                    var currentIdx = 0;
                    for (int i = 0; i < values.Length; i++)
                    {
                        if (Equals(values.GetValue(i), val))
                        {
                            currentIdx = i;
                            break;
                        }
                    }

                    var dd = UiFactory.CreateDropdown(field.Label, row.transform, names, currentIdx, idx =>
                    {
                        field.Setter?.Invoke(_step, values.GetValue(idx));
                        _context?.MarkDirty?.Invoke();
                        _context?.RefreshStepList?.Invoke();
                        Rebuild();
                    });
                    dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    break;
                }

            case StepFieldKind.Vector2:
                {
                    var v2 = val is Vector2 vec ? vec : Vector2.zero;
                    var row = UiFactory.CreateLabeledRow(parent, field.Label);
                    var xIn = UiFactory.CreateInputField("X", row.transform, v2.x.ToString("0.##", CultureInfo.InvariantCulture), s =>
                    {
                        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var nx))
                        {
                            var cur = field.Getter(_step) is Vector2 c ? c : Vector2.zero;
                            field.Setter?.Invoke(_step, new Vector2(nx, cur.y));
                            _context?.MarkDirty?.Invoke();
                        }
                    });
                    xIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                    var yIn = UiFactory.CreateInputField("Y", row.transform, v2.y.ToString("0.##", CultureInfo.InvariantCulture), s =>
                    {
                        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var ny))
                        {
                            var cur = field.Getter(_step) is Vector2 c ? c : Vector2.zero;
                            field.Setter?.Invoke(_step, new Vector2(cur.x, ny));
                            _context?.MarkDirty?.Invoke();
                        }
                    });
                    yIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    break;
                }

            case StepFieldKind.GirlDefinition:
                BuildGirlPicker(parent, field.Label, val as GirlDefinition, g =>
                {
                    field.Setter?.Invoke(_step, g);
                    _context?.MarkDirty?.Invoke();
                    _context?.RefreshStepList?.Invoke();
                    if (_step.stepType == CutsceneStepType.LOAD_GIRL) Rebuild();
                });
                break;

            case StepFieldKind.CutsceneDefinition:
                BuildCutscenePicker(parent, field.Label, val as CutsceneDefinition, c =>
                {
                    field.Setter?.Invoke(_step, c);
                    _context?.MarkDirty?.Invoke();
                    _context?.RefreshStepList?.Invoke();
                });
                break;

            case StepFieldKind.DialogTriggerDefinition:
                BuildDialogTriggerPicker(parent, field.Label, val as DialogTriggerDefinition, t =>
                {
                    field.Setter?.Invoke(_step, t);
                    _context?.MarkDirty?.Invoke();
                    _context?.RefreshStepList?.Invoke();
                });
                break;

            case StepFieldKind.AudioKlip:
                {
                    var klip = val as AudioKlip;
                    var row = UiFactory.CreateLabeledRow(parent, field.Label);
                    var clipName = klip?.clip != null ? klip.clip.name : "(none)";
                    UiFactory.CreateText("ClipName", row.transform, $"Clip: {clipName}  Vol: {(klip?.volume ?? 1f):0.##}", 13);
                    break;
                }

            case StepFieldKind.LogicAction:
                {
                    var action = val as LogicAction;
                    if (action == null)
                    {
                        UiFactory.CreateButton("CreateAction", parent, "+ Create LogicAction", () =>
                        {
                            field.Setter?.Invoke(_step, new LogicAction());
                            _context?.MarkDirty?.Invoke();
                            Rebuild();
                        });
                    }
                    else
                    {
                        var row = UiFactory.CreateLabeledRow(parent, "Action Type");
                        var aNames = Enum.GetNames(typeof(LogicActionType));
                        var aValues = (LogicActionType[])Enum.GetValues(typeof(LogicActionType));
                        var dd = UiFactory.CreateDropdown("ActionTypeDd", row.transform, aNames, Array.IndexOf(aValues, action.type), idx =>
                        {
                            action.type = aValues[idx];
                            _context?.MarkDirty?.Invoke();
                            _context?.RefreshStepList?.Invoke();
                            Rebuild();
                        });
                        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                        BuildLogicActionFields(parent, action);
                    }
                    break;
                }
        }
    }

    private void BuildLogicActionFields(Transform parent, LogicAction action)
    {
        switch (action.type)
        {
            case LogicActionType.TRAVEL_TO:
                BuildLocationPicker(parent, "Location", action.locationDefinition, l =>
                {
                    action.locationDefinition = l;
                    _context?.MarkDirty?.Invoke();
                });
                AddIntField(parent, "Daytime Advance", action.intValue, v => action.intValue = v);
                AddBoolField(parent, "Arrival / Force Travel", action.boolValue, v => action.boolValue = v);
                break;
            case LogicActionType.ADD_FRUIT:
                AddEnumField(parent, "Affection Type", typeof(PuzzleAffectionType), action.affectionType, v => action.affectionType = (PuzzleAffectionType)v);
                AddIntField(parent, "Fruit Amount", action.intValue, v => action.intValue = v);
                break;
            case LogicActionType.ADD_PUZZLE_RESOURCE:
                AddEnumField(parent, "Resource Type", typeof(PuzzleResourceType), action.resourceType, v => action.resourceType = (PuzzleResourceType)v);
                AddIntField(parent, "Resource Amount", action.intValue, v => action.intValue = v);
                AddBoolField(parent, "Affect Alt Girl", action.boolValue, v => action.boolValue = v);
                break;
            case LogicActionType.SET_STORY_PROGRESS:
                AddIntField(parent, "Story Progress", action.intValue, v => action.intValue = v);
                break;
            case LogicActionType.SET_FLAG:
                AddStringField(parent, "Flag Name", action.stringValue, v => action.stringValue = v);
                AddIntField(parent, "Flag Value", action.intValue, v => action.intValue = v);
                break;
            case LogicActionType.START_CUTSCENE:
                BuildCutscenePicker(parent, "Cutscene", action.cutsceneDefinition, c =>
                {
                    action.cutsceneDefinition = c;
                    _context?.MarkDirty?.Invoke();
                });
                break;
            case LogicActionType.SET_GIRL_FOCUS:
                AddBoolField(parent, "Focus Alt Girl", action.boolValue, v => action.boolValue = v);
                break;
            case LogicActionType.RESET_DOLLS:
                AddBoolField(parent, "Hide Dolls Immediately", action.boolValue, v => action.boolValue = v);
                break;
            case LogicActionType.DIALOG_OPTION_FLAG:
                AddStringField(parent, "Flag Name", action.stringValue, v => action.stringValue = v);
                break;
            case LogicActionType.CHANGE_PUZZLE_STATE:
                AddEnumField(parent, "Puzzle State", typeof(PuzzleGameState), action.puzzleState, v => action.puzzleState = (PuzzleGameState)v);
                break;
            case LogicActionType.POP_DATE_GIFT:
                AddBoolField(parent, "Gift to Alt Girl", action.boolValue, v => action.boolValue = v);
                break;
            case LogicActionType.SET_GIRL_MET:
                BuildGirlPicker(parent, "Girl", action.girlDefinition, g =>
                {
                    action.girlDefinition = g;
                    _context?.MarkDirty?.Invoke();
                });
                AddBoolField(parent, "Player Met", action.boolValue, v => action.boolValue = v);
                break;
            case LogicActionType.BACKGROUND_MUSIC:
                {
                    AddFloatField(parent, "Volume Fade Duration (s)", action.floatValue, v => action.floatValue = v);
                    var bgmRow = UiFactory.CreateLabeledRow(parent, "BGM Clip");
                    UiFactory.CreateText("BgmClip", bgmRow.transform,
                        action.backgroundMusic?.clip != null ? action.backgroundMusic.clip.name : "(none)", 12);
                    break;
                }
            case LogicActionType.UI_TAG_EVENT:
                AddStringField(parent, "UI Tag Name", action.stringValue, v => action.stringValue = v);
                break;
        }

        // Additional definition references that mods may attach to actions
        if (action.type != LogicActionType.TRAVEL_TO && action.locationDefinition != null)
        {
            BuildLocationPicker(parent, "Location", action.locationDefinition, l => { action.locationDefinition = l; _context?.MarkDirty?.Invoke(); });
        }
        if (action.girlPairDefinition != null)
        {
            BuildGirlPairPicker(parent, "Girl Pair", action.girlPairDefinition, p => { action.girlPairDefinition = p; _context?.MarkDirty?.Invoke(); });
        }
        if (action.itemDefinition != null)
        {
            BuildItemPicker(parent, "Item", action.itemDefinition, it => { action.itemDefinition = it; _context?.MarkDirty?.Invoke(); });
        }
    }

    private void AddStringField(Transform parent, string label, string val, Action<string> setter)
    {
        var row = UiFactory.CreateLabeledRow(parent, label);
        var input = UiFactory.CreateInputField(label, row.transform, val ?? string.Empty, s =>
        {
            setter(s);
            _context?.MarkDirty?.Invoke();
        });
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    private void AddIntField(Transform parent, string label, int val, Action<int> setter)
    {
        var row = UiFactory.CreateLabeledRow(parent, label);
        var input = UiFactory.CreateInputField(label, row.transform, val.ToString(), s =>
        {
            if (int.TryParse(s, out var v))
            {
                setter(v);
                _context?.MarkDirty?.Invoke();
            }
        });
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    private void AddFloatField(Transform parent, string label, float val, Action<float> setter)
    {
        var row = UiFactory.CreateLabeledRow(parent, label);
        var input = UiFactory.CreateInputField(label, row.transform, val.ToString("0.###", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
            {
                setter(v);
                _context?.MarkDirty?.Invoke();
            }
        });
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }

    private void AddBoolField(Transform parent, string label, bool val, Action<bool> setter)
    {
        UiFactory.CreateToggle(label, parent, label, val, v =>
        {
            setter(v);
            _context?.MarkDirty?.Invoke();
        });
    }

    private void AddEnumField(Transform parent, string label, Type enumType, object val, Action<object> setter)
    {
        var row = UiFactory.CreateLabeledRow(parent, label);
        var names = Enum.GetNames(enumType);
        var values = Enum.GetValues(enumType);
        var currentIdx = 0;
        for (int i = 0; i < values.Length; i++)
        {
            if (Equals(values.GetValue(i), val))
            {
                currentIdx = i;
                break;
            }
        }
        var dd = UiFactory.CreateDropdown(label, row.transform, names, currentIdx, idx =>
        {
            setter(values.GetValue(idx));
            _context?.MarkDirty?.Invoke();
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
    }
}

/// <summary>
/// Inspector UI for runtime code-driven <see cref="Hp2BaseMod.ModGameData.Interface.IFunctionalCutsceneStep"/> instances.
/// Hides traditional data-driven header fields (StepType, SkipStep, ProceedType, DollTarget) that
/// <see cref="ExpandedCutsceneManager"/> bypasses when executing functional steps.
/// </summary>
public sealed class FunctionalStepEditorUi : ICutsceneStepEditorUi
{
    private Transform _parent;
    private CutsceneStepSubDefinition _step;
    private GameObject _root;

    public void BuildUi(Transform parent, CutsceneEditorContext context)
    {
        _parent = parent;
    }

    public void Bind(CutsceneStepSubDefinition step)
    {
        _step = step;
        Unbind();
        if (_parent == null || step == null) return;

        _root = new GameObject("FunctionalStepInspector", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _root.transform.SetParent(_parent, false);
        var vlg = _root.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = UiFactory.CreateText("FuncTitle", _root.transform,
            $"Functional Step (Code-Driven): {step.GetType().Name}",
            15, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        var tLe = title.gameObject.AddComponent<LayoutElement>();
        tLe.minHeight = 26f;
        tLe.preferredHeight = 26f;
        tLe.flexibleHeight = 0f;

        var typeLbl = UiFactory.CreateText("FuncType", _root.transform,
            $"Implementation Type: {step.GetType().FullName}",
            12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        var tlLe = typeLbl.gameObject.AddComponent<LayoutElement>();
        tlLe.minHeight = 20f;
        tlLe.preferredHeight = 20f;
        tlLe.flexibleHeight = 0f;

        UiFactory.CreateText("FuncInfo", _root.transform,
            "This step implements IFunctionalCutsceneStep in C# plugin code. Its behavior and completion callback are controlled directly by code; traditional StepType, SkipStep, ProceedType, and DollTarget fields do not apply and are hidden.",
            12, TextAnchor.UpperLeft, UiFactory.TextMuted);
    }

    public void Unbind()
    {
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
            _root = null;
        }
    }
}
