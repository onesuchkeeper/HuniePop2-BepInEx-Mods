using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Shared compact inspector widgets and selector dropdowns reused across all DataLoader editors.
/// </summary>
internal static class EditorUiHelpers
{
    public static Text CreateSectionHeader(Transform parent, string title)
    {
        var txt = UiFactory.CreateText($"Hdr_{title}", parent, title, 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        var le = txt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 24f;
        le.preferredHeight = 24f;
        le.flexibleHeight = 0f;
        return txt;
    }

    public static Text CreateSubHeader(Transform parent, string title)
    {
        var txt = UiFactory.CreateText($"SubHdr_{title}", parent, title, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold);
        var le = txt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 20f;
        le.preferredHeight = 20f;
        le.flexibleHeight = 0f;
        return txt;
    }

    public static InputField BuildStringField(Transform parent, string label, string value, Action<string> onChanged, bool multiline = false, float labelWidth = 155f)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var h = multiline ? 58f : 26f;
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = h;
        le.preferredHeight = h;
        le.flexibleHeight = 0f;
        var input = UiFactory.CreateInputField($"In_{label}", row.transform, value ?? string.Empty, onChanged, multiline, h);
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return input;
    }

    public static void BuildIntField(Transform parent, string label, int value, Action<int> onChanged, float labelWidth = 155f)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;
        var input = UiFactory.CreateInputField($"Int_{label}", row.transform, value.ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                onChanged(parsed);
            }
        }, false, 26f);
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildFloatField(Transform parent, string label, float value, Action<float> onChanged, float labelWidth = 155f)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;
        var input = UiFactory.CreateInputField($"Flt_{label}", row.transform, value.ToString("0.###", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                onChanged(parsed);
            }
        }, false, 26f);
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildToggleField(Transform parent, string label, bool value, Action<bool> onChanged)
    {
        var t = UiFactory.CreateToggle($"Tog_{label}", parent, label, value, onChanged);
        var le = t.GetComponent<LayoutElement>();
        if (le != null)
        {
            le.minHeight = 24f;
            le.preferredHeight = 24f;
            le.flexibleHeight = 0f;
        }
    }

    public static void BuildEnumDropdown<TEnum>(Transform parent, string label, TEnum currentValue, Action<TEnum> onChanged, float labelWidth = 155f)
        where TEnum : struct, Enum
    {
        var values = (TEnum[])Enum.GetValues(typeof(TEnum));
        var names = Enum.GetNames(typeof(TEnum));
        var sel = Math.Max(0, Array.IndexOf(values, currentValue));

        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;
        var dd = UiFactory.CreateDropdown($"Dd_{label}", row.transform, names, sel, idx =>
        {
            if (idx >= 0 && idx < values.Length) onChanged(values[idx]);
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildDefinitionDropdown<TDef>(
        Transform parent,
        string label,
        TDef current,
        IEnumerable<TDef> items,
        Func<TDef, string> nameSelector,
        Action<TDef> onChanged,
        bool allowNone = true,
        float labelWidth = 155f)
        where TDef : Definition
    {
        var choices = new List<TDef>();
        var labels = new List<string>();
        int sel = 0;

        if (allowNone)
        {
            choices.Add(null);
            labels.Add("(None)");
        }

        if (items != null)
        {
            foreach (var item in items)
            {
                if (item == null) continue;
                var id = GameDataJsonUtility.GetId(item);
                var name = nameSelector?.Invoke(item);
                if (string.IsNullOrWhiteSpace(name)) name = item.name;
                if (ReferenceEquals(item, current)) sel = choices.Count;
                choices.Add(item);
                labels.Add($"[{id}] {name}");
            }
        }

        if (labels.Count == 0) labels.Add("(Empty)");

        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;
        var dd = UiFactory.CreateDropdown($"DefDd_{label}", row.transform, labels, sel, idx =>
        {
            if (idx >= 0 && idx < choices.Count) onChanged(choices[idx]);
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildRelativeIdDropdown(
        Transform parent,
        string label,
        RelativeId? currentId,
        IEnumerable<(RelativeId id, string label)> entries,
        Action<RelativeId?> onChanged,
        bool allowNone = true,
        float labelWidth = 155f)
    {
        var ids = new List<RelativeId?>();
        var labels = new List<string>();
        int sel = 0;

        if (allowNone)
        {
            ids.Add(null);
            labels.Add("(None)");
        }

        if (entries != null)
        {
            foreach (var e in entries)
            {
                if (currentId.HasValue && e.id == currentId.Value) sel = ids.Count;
                ids.Add(e.id);
                labels.Add(e.label);
            }
        }

        if (labels.Count == 0) labels.Add("(Empty)");

        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;
        var dd = UiFactory.CreateDropdown($"RelDd_{label}", row.transform, labels, sel, idx =>
        {
            if (idx >= 0 && idx < ids.Count) onChanged(ids[idx]);
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildColorField(Transform parent, string label, Color initial, Action<Color> onChanged, float labelWidth = 155f)
    {
        var cur = initial;
        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;

        var swatch = UiFactory.CreatePanel("Swatch", row.transform, cur);
        var swLe = swatch.AddComponent<LayoutElement>();
        swLe.minWidth = 26f;
        swLe.preferredWidth = 26f;
        swLe.minHeight = 22f;
        swLe.preferredHeight = 22f;
        var swImg = swatch.GetComponent<Image>();

        void MakeComp(string ch, float initVal, Func<float, Color> updateFn)
        {
            UiFactory.CreateText($"L_{ch}", row.transform, ch, 11, TextAnchor.MiddleCenter, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 14f;
            var inp = UiFactory.CreateInputField($"In_{ch}", row.transform, initVal.ToString("0.###", CultureInfo.InvariantCulture), s =>
            {
                if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                {
                    cur = updateFn(Mathf.Clamp01(parsed));
                    swImg.color = cur;
                    onChanged(cur);
                }
            }, false, 24f);
            inp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        MakeComp("R", cur.r, v => { cur.r = v; return cur; });
        MakeComp("G", cur.g, v => { cur.g = v; return cur; });
        MakeComp("B", cur.b, v => { cur.b = v; return cur; });
        MakeComp("A", cur.a, v => { cur.a = v; return cur; });
    }

    public static void BuildSpritePickerRow(Transform parent, Transform modalHost, string label, Sprite current, Action<Sprite> onChanged, float labelWidth = 155f)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 32f;
        le.preferredHeight = 32f;
        le.flexibleHeight = 0f;

        var thumbGo = UiFactory.CreatePanel("Thumb", row.transform, new Color(0.08f, 0.09f, 0.11f, 1f));
        var tLe = thumbGo.AddComponent<LayoutElement>();
        tLe.minWidth = 28f;
        tLe.preferredWidth = 28f;
        tLe.minHeight = 28f;
        tLe.preferredHeight = 28f;
        var img = thumbGo.GetComponent<Image>();
        if (current != null)
        {
            img.sprite = current;
            img.color = Color.white;
            img.preserveAspect = true;
        }

        var nameLbl = UiFactory.CreateText("Name", row.transform, current != null ? current.name : "(None)", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
        nameLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("Pick", row.transform, "Pick...", () =>
        {
            AssetPickerModal.OpenSpritePicker(modalHost, current, sp =>
            {
                onChanged(sp);
            });
        }, UiFactory.BgButtonAccent, 11, 64f, 24f);

        UiFactory.CreateButton("Clear", row.transform, "Clear", () =>
        {
            onChanged(null);
        }, UiFactory.BgButton, 11, 52f, 24f);
    }

    public static void BuildAudioKlipRow(Transform parent, Transform modalHost, string label, AudioKlip klip, Action<AudioKlip> onChanged, Action refreshUi, float labelWidth = 155f)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;

        var clip = klip?.clip;
        var clipLbl = UiFactory.CreateText("ClipName", row.transform, clip != null ? clip.name : "(None)", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
        clipLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateText("VolLbl", row.transform, "Vol:", 11, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 28f;
        var volInput = UiFactory.CreateInputField("VolIn", row.transform, (klip?.volume ?? 1f).ToString("0.##", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
            {
                klip ??= new AudioKlip();
                klip.volume = v;
                onChanged(klip);
            }
        }, false, 24f);
        volInput.gameObject.AddComponent<LayoutElement>().preferredWidth = 48f;

        UiFactory.CreateButton("Pick", row.transform, "Pick...", () =>
        {
            AssetPickerModal.OpenAudioPicker(modalHost, clip, picked =>
            {
                klip ??= new AudioKlip { volume = 1f };
                klip.clip = picked;
                onChanged(klip);
                refreshUi?.Invoke();
            });
        }, UiFactory.BgButtonAccent, 11, 60f, 24f);

        UiFactory.CreateButton("Clear", row.transform, "Clear", () =>
        {
            onChanged(null);
            refreshUi?.Invoke();
        }, UiFactory.BgButton, 11, 48f, 24f);
    }

    public static void BuildMaterialDropdown(Transform parent, string label, Material current, Action<Material> onChanged, float labelWidth = 155f)
    {
        var mats = Resources.FindObjectsOfTypeAll<Material>()
            .Where(m => m != null && !string.IsNullOrEmpty(m.name))
            .GroupBy(m => m.name)
            .Select(g => g.First())
            .OrderBy(m => m.name)
            .ToList();

        var choices = new List<Material> { null };
        var labels = new List<string> { "(None)" };
        int sel = 0;

        foreach (var m in mats)
        {
            if (ReferenceEquals(m, current)) sel = choices.Count;
            choices.Add(m);
            labels.Add(m.name);
        }

        if (current != null && sel == 0)
        {
            sel = choices.Count;
            choices.Add(current);
            labels.Add(current.name);
        }

        var row = UiFactory.CreateLabeledRow(parent, label, labelWidth);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;
        var dd = UiFactory.CreateDropdown($"MatDd_{label}", row.transform, labels, sel, idx =>
        {
            if (idx >= 0 && idx < choices.Count) onChanged(choices[idx]);
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    public static void BuildTokenConditionSetSection(Transform parent, string title, TokenConditionSet set, Action markDirty, Action refreshUi)
    {
        CreateSubHeader(parent, title);
        set.conditions ??= new List<TokenCondition>();

        var allTokens = Game.Data?.Tokens?.GetAll();
        for (int i = 0; i < set.conditions.Count; i++)
        {
            var idx = i;
            var cond = set.conditions[idx] ??= new TokenCondition();

            var card = UiFactory.CreatePanel($"TokCond_{idx}", parent, UiFactory.BgRow);
            var cVlg = card.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(6, 6, 4, 4);
            cVlg.spacing = 3;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hdr.transform.SetParent(card.transform, false);
            var hLe = hdr.AddComponent<LayoutElement>();
            hLe.minHeight = 22f;
            hLe.preferredHeight = 22f;
            hLe.flexibleHeight = 0f;
            var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 4;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;

            UiFactory.CreateText("Title", hdr.transform, $"Condition #{idx}: {cond.type}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Del", hdr.transform, "-", () =>
            {
                set.conditions.RemoveAt(idx);
                markDirty();
                refreshUi();
            }, UiFactory.BgButtonDanger, 11, 24f, 20f);

            BuildEnumDropdown(card.transform, "Condition Type:", cond.type, v => { cond.type = v; markDirty(); refreshUi(); }, 135f);
            BuildEnumDropdown(card.transform, "Token Match Mode:", cond.tokenType, v => { cond.tokenType = v; markDirty(); }, 135f);
            BuildDefinitionDropdown(card.transform, "Token:", cond.tokenDefinition, allTokens, t => t.tokenName, t => { cond.tokenDefinition = t; markDirty(); }, true, 135f);
            BuildEnumDropdown(card.transform, "Comparison:", cond.comparison, v => { cond.comparison = v; markDirty(); }, 135f);
            BuildStringField(card.transform, "Threshold / Value:", cond.val, s => { cond.val = s; markDirty(); }, false, 135f);
            BuildToggleField(card.transform, "Check Opposite Girl", cond.oppositeGirl, v => { cond.oppositeGirl = v; markDirty(); });
            BuildToggleField(card.transform, "Invert Condition", cond.inverse, v => { cond.inverse = v; markDirty(); });
        }

        UiFactory.CreateButton($"AddTokCond_{title}", parent, "+ Add Token Condition", () =>
        {
            set.conditions.Add(new TokenCondition());
            markDirty();
            refreshUi();
        }, UiFactory.BgButtonAccent, 11, 160f, 24f);
    }

    public static void BuildLogicBundleListSection(Transform parent, string title, List<LogicBundle> bundles, Action markDirty, Action refreshUi, Transform modalHost)
    {
        CreateSectionHeader(parent, $"{title} ({bundles.Count})");

        var allGirls = Game.Data?.Girls?.GetAll();
        var allPairs = Game.Data?.GirlPairs?.GetAll();
        var allLocs = Game.Data?.Locations?.GetAll();
        var allItems = Game.Data?.Items?.GetAll();
        var allCutscenes = Game.Data?.Cutscenes?.GetAll();

        for (int bi = 0; bi < bundles.Count; bi++)
        {
            var bundleIdx = bi;
            var bundle = bundles[bundleIdx] ??= new LogicBundle();
            bundle.conditions ??= new List<LogicCondition>();
            bundle.actions ??= new List<LogicAction>();

            var card = UiFactory.CreatePanel($"Bundle_{bundleIdx}", parent, UiFactory.BgPanel);
            var bVlg = card.AddComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(6, 6, 4, 4);
            bVlg.spacing = 4;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hdr.transform.SetParent(card.transform, false);
            var hLe = hdr.AddComponent<LayoutElement>();
            hLe.minHeight = 22f;
            hLe.preferredHeight = 22f;
            hLe.flexibleHeight = 0f;
            var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 4;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;

            UiFactory.CreateText("Title", hdr.transform, $"Bundle #{bundleIdx} ({bundle.conditions.Count} cond, {bundle.actions.Count} act)", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("DelBundle", hdr.transform, "-", () =>
            {
                bundles.RemoveAt(bundleIdx);
                markDirty();
                refreshUi();
            }, UiFactory.BgButtonDanger, 11, 24f, 20f);

            // Conditions
            for (int ci = 0; ci < bundle.conditions.Count; ci++)
            {
                var cIdx = ci;
                var cond = bundle.conditions[cIdx] ??= new LogicCondition();
                var cBox = UiFactory.CreatePanel($"Cond_{cIdx}", card.transform, UiFactory.BgRow);
                var cVlg = cBox.AddComponent<VerticalLayoutGroup>();
                cVlg.padding = new RectOffset(6, 6, 3, 3);
                cVlg.spacing = 2;
                cVlg.childControlWidth = true;
                cVlg.childControlHeight = true;
                cVlg.childForceExpandWidth = true;
                cVlg.childForceExpandHeight = false;

                var cHdr = new GameObject("CHdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                cHdr.transform.SetParent(cBox.transform, false);
                cHdr.AddComponent<LayoutElement>().preferredHeight = 20f;
                var chHlg = cHdr.GetComponent<HorizontalLayoutGroup>();
                chHlg.spacing = 4;
                chHlg.childControlWidth = true;
                chHlg.childControlHeight = true;
                chHlg.childForceExpandWidth = false;
                UiFactory.CreateText("CLbl", cHdr.transform, $"Condition #{cIdx}: {cond.type}", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UiFactory.CreateButton("DelC", cHdr.transform, "-", () => { bundle.conditions.RemoveAt(cIdx); markDirty(); refreshUi(); }, UiFactory.BgButtonDanger, 10, 22f, 18f);

                BuildEnumDropdown(cBox.transform, "Condition Type:", cond.type, v => { cond.type = v; markDirty(); refreshUi(); }, 130f);
                BuildToggleField(cBox.transform, "Invert", cond.inverse, v => { cond.inverse = v; markDirty(); });
                BuildStringField(cBox.transform, "Flag / Key Name:", cond.stringValue, s => { cond.stringValue = s; markDirty(); }, false, 130f);
                BuildIntField(card.transform == null ? cBox.transform : cBox.transform, "Count / Value:", cond.intValue, v => { cond.intValue = v; markDirty(); }, 130f);
                BuildToggleField(cBox.transform, "Flag / Condition State", cond.boolValue, v => { cond.boolValue = v; markDirty(); });
                BuildEnumDropdown(cBox.transform, "Comparison:", cond.comparisonType, v => { cond.comparisonType = v; markDirty(); }, 130f);
                BuildDefinitionDropdown(cBox.transform, "Girl:", cond.girlDefinition, allGirls, g => g.girlName, g => { cond.girlDefinition = g; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(cBox.transform, "Girl Pair:", cond.girlPairDefinition, allPairs, FormatPairLabel, p => { cond.girlPairDefinition = p; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(cBox.transform, "Location:", cond.locationDefinition, allLocs, l => l.locationName, l => { cond.locationDefinition = l; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(cBox.transform, "Item:", cond.itemDefinition, allItems, it => it.itemName, it => { cond.itemDefinition = it; markDirty(); }, true, 130f);
            }

            // Actions
            for (int ai = 0; ai < bundle.actions.Count; ai++)
            {
                var aIdx = ai;
                var act = bundle.actions[aIdx] ??= new LogicAction();
                var aBox = UiFactory.CreatePanel($"Act_{aIdx}", card.transform, UiFactory.BgRow);
                var aVlg = aBox.AddComponent<VerticalLayoutGroup>();
                aVlg.padding = new RectOffset(6, 6, 3, 3);
                aVlg.spacing = 2;
                aVlg.childControlWidth = true;
                aVlg.childControlHeight = true;
                aVlg.childForceExpandWidth = true;
                aVlg.childForceExpandHeight = false;

                var aHdr = new GameObject("AHdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                aHdr.transform.SetParent(aBox.transform, false);
                aHdr.AddComponent<LayoutElement>().preferredHeight = 20f;
                var ahHlg = aHdr.GetComponent<HorizontalLayoutGroup>();
                ahHlg.spacing = 4;
                ahHlg.childControlWidth = true;
                ahHlg.childControlHeight = true;
                ahHlg.childForceExpandWidth = false;
                UiFactory.CreateText("ALbl", aHdr.transform, $"Action #{aIdx}: {act.type}", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UiFactory.CreateButton("DelA", aHdr.transform, "-", () => { bundle.actions.RemoveAt(aIdx); markDirty(); refreshUi(); }, UiFactory.BgButtonDanger, 10, 22f, 18f);

                BuildEnumDropdown(aBox.transform, "Action Type:", act.type, v => { act.type = v; markDirty(); refreshUi(); }, 130f);
                BuildStringField(aBox.transform, "Flag / Key Name:", act.stringValue, s => { act.stringValue = s; markDirty(); }, false, 130f);
                BuildIntField(aBox.transform, "Amount / Int:", act.intValue, v => { act.intValue = v; markDirty(); }, 130f);
                BuildFloatField(aBox.transform, "Float / Fade:", act.floatValue, v => { act.floatValue = v; markDirty(); }, 130f);
                BuildToggleField(aBox.transform, "Flag State / Enable", act.boolValue, v => { act.boolValue = v; markDirty(); });
                BuildDefinitionDropdown(aBox.transform, "Cutscene:", act.cutsceneDefinition, allCutscenes, c => c.name, c => { act.cutsceneDefinition = c; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(aBox.transform, "Location:", act.locationDefinition, allLocs, l => l.locationName, l => { act.locationDefinition = l; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(aBox.transform, "Girl:", act.girlDefinition, allGirls, g => g.girlName, g => { act.girlDefinition = g; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(aBox.transform, "Girl Pair:", act.girlPairDefinition, allPairs, FormatPairLabel, p => { act.girlPairDefinition = p; markDirty(); }, true, 130f);
                BuildDefinitionDropdown(aBox.transform, "Item:", act.itemDefinition, allItems, it => it.itemName, it => { act.itemDefinition = it; markDirty(); }, true, 130f);
                BuildAudioKlipRow(aBox.transform, modalHost, "BG Music:", act.backgroundMusic, k => { act.backgroundMusic = k; markDirty(); }, refreshUi, 130f);
            }

            var btnRow = new GameObject("BundleBtns", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(card.transform, false);
            var brLe = btnRow.AddComponent<LayoutElement>();
            brLe.minHeight = 22f;
            brLe.preferredHeight = 22f;
            brLe.flexibleHeight = 0f;
            var brHlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            brHlg.spacing = 6;
            brHlg.childControlWidth = true;
            brHlg.childControlHeight = true;
            brHlg.childForceExpandWidth = false;
            UiFactory.CreateButton("AddC", btnRow.transform, "+ Condition", () => { bundle.conditions.Add(new LogicCondition()); markDirty(); refreshUi(); }, UiFactory.BgButton, 11, 100f, 22f);
            UiFactory.CreateButton("AddA", btnRow.transform, "+ Action", () => { bundle.actions.Add(new LogicAction()); markDirty(); refreshUi(); }, UiFactory.BgButton, 11, 90f, 22f);
        }

        UiFactory.CreateButton($"AddBundle_{title}", parent, "+ Add Logic Bundle", () =>
        {
            bundles.Add(new LogicBundle());
            markDirty();
            refreshUi();
        }, UiFactory.BgButtonAccent, 11, 145f, 24f);
    }

    public static string FormatPairLabel(GirlPairDefinition pair)
    {
        if (pair == null) return "(None)";
        var g1 = pair.girlDefinitionOne != null ? pair.girlDefinitionOne.girlName : "?";
        var g2 = pair.girlDefinitionTwo != null ? pair.girlDefinitionTwo.girlName : "?";
        return $"{g1} x {g2}";
    }

    public static IEnumerable<(RelativeId id, string label)> BuildRegistryChoices<T>(IReadOnlyDictionary<RelativeId, T> dict, Func<T, string> labelFn = null)
    {
        if (dict == null) yield break;
        foreach (var kv in dict.OrderBy(k => k.Key.SourceId).ThenBy(k => k.Key.LocalId))
        {
            if (kv.Value == null) continue;
            var label = labelFn?.Invoke(kv.Value);
            if (string.IsNullOrWhiteSpace(label)) label = kv.Value.GetType().Name;
            yield return (kv.Key, $"[{kv.Key}] {label}");
        }
    }
}
