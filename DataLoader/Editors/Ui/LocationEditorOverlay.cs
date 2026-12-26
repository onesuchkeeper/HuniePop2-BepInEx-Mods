using System;
using System.Collections.Generic;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Locations;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class LocationEditorOverlay : GameDataEditorOverlayBase<LocationDefinition>
{
    private static LocationEditorOverlay _activeInstance;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_LocationEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Location Editor";
    protected override GameDataType DataType => GameDataType.Location;
    protected override object GetDataContainer() => Game.Data?.Locations;
    protected override IEnumerable<LocationDefinition> GetAllDefinitions() => Game.Data?.Locations?.GetAll();

    protected override string FormatDisplayName(LocationDefinition def)
        => string.IsNullOrWhiteSpace(def?.locationName) ? (def?.name ?? "(Unnamed Location)") : def.locationName;

    protected override LocationDefinition CloneDefinition(LocationDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<LocationDefinition>();
        copy.locationName = string.IsNullOrWhiteSpace(source.locationName) ? $"Location {runtimeId}" : $"{source.locationName} (Copy)";
        copy.name = copy.locationName;
        copy.nonStopOptionText = source.nonStopOptionText;
        copy.bgYOffset = source.bgYOffset;
        copy.finderLocationIcon = source.finderLocationIcon;
        copy.bgMusic = source.bgMusic != null ? new AudioKlip { clip = source.bgMusic.clip, volume = source.bgMusic.volume } : null;
        copy.backgrounds = source.backgrounds != null ? new List<Sprite>(source.backgrounds) : new List<Sprite>();
        copy.specialLabels = source.specialLabels?.Select(l => new LocationSpecialLabelSubDefinition
        {
            labelText = l.labelText,
            flagName = l.flagName,
            inverse = l.inverse
        }).ToList() ?? new List<LocationSpecialLabelSubDefinition>();
        copy.arriveBundleList = new List<LogicBundle>();
        copy.departBundleList = new List<LogicBundle>();

        var srcExp = source.GetExpansion();
        var dstExp = copy.GetExpansion();
        if (srcExp != null && dstExp != null)
        {
            dstExp.AllowSim = srcExp.AllowSim;
            dstExp.AllowNormal = srcExp.AllowNormal;
            dstExp.AllowNonStop = srcExp.AllowNonStop;
            dstExp.StaticBackground = srcExp.StaticBackground;
            dstExp.PostBoss = srcExp.PostBoss;
            dstExp.DefaultStyle = srcExp.DefaultStyle;
            dstExp.DateTimes = srcExp.DateTimes != null ? new List<ClockDaytimeType>(srcExp.DateTimes) : new List<ClockDaytimeType>();
        }
        return copy;
    }

    protected override LocationDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<LocationDefinition>();
        def.locationName = $"New Location {runtimeId}";
        def.name = def.locationName;
        def.backgrounds = new List<Sprite>();
        def.specialLabels = new List<LocationSpecialLabelSubDefinition>();
        def.arriveBundleList = new List<LogicBundle>();
        def.departBundleList = new List<LogicBundle>();
        var exp = def.GetExpansion();
        exp.AllowNormal = true;
        exp.StaticBackground = true;
        exp.DateTimes = new List<ClockDaytimeType> { ClockDaytimeType.MORNING, ClockDaytimeType.AFTERNOON, ClockDaytimeType.EVENING, ClockDaytimeType.NIGHT };
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, LocationDefinition item)
    {
        var exp = item.GetExpansion();
        exp.DateTimes ??= new List<ClockDaytimeType>();
        item.backgrounds ??= new List<Sprite>();
        item.specialLabels ??= new List<LocationSpecialLabelSubDefinition>();
        item.arriveBundleList ??= new List<LogicBundle>();
        item.departBundleList ??= new List<LogicBundle>();

        EditorUiHelpers.CreateSectionHeader(parent, "Location Properties");
        EditorUiHelpers.BuildStringField(parent, "Location Name:", item.locationName, v => { item.locationName = v; item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Non-Stop Option Text:", item.nonStopOptionText, v => { item.nonStopOptionText = v; MarkDirty(); });
        EditorUiHelpers.BuildFloatField(parent, "Background Y Offset:", item.bgYOffset, v => { item.bgYOffset = v; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Expansion Settings");
        EditorUiHelpers.BuildToggleField(parent, "Allow Hub / Sim", exp.AllowSim, v => { exp.AllowSim = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Allow Normal Dates", exp.AllowNormal, v => { exp.AllowNormal = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Allow Non-Stop Dates", exp.AllowNonStop, v => { exp.AllowNonStop = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Static Background (2 sprites: Normal, Blurred)", exp.StaticBackground, v => { exp.StaticBackground = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Post-Boss Only", exp.PostBoss, v => { exp.PostBoss = v; MarkDirty(); });

        var styleChoices = new List<(RelativeId id, string label)>
        {
            (StyleId.Relaxing, $"[{StyleId.Relaxing}] Relaxing"),
            (StyleId.Activity, $"[{StyleId.Activity}] Activity"),
            (StyleId.Romantic, $"[{StyleId.Romantic}] Romantic"),
            (StyleId.Party, $"[{StyleId.Party}] Party"),
            (StyleId.Water, $"[{StyleId.Water}] Water"),
            (StyleId.Sexy, $"[{StyleId.Sexy}] Sexy"),
            (StyleId.Bonus1, $"[{StyleId.Bonus1}] Bonus 1"),
            (StyleId.Bonus2, $"[{StyleId.Bonus2}] Bonus 2"),
            (StyleId.Bonus3, $"[{StyleId.Bonus3}] Bonus 3"),
            (StyleId.Bonus4, $"[{StyleId.Bonus4}] Bonus 4")
        };
        if (exp.DefaultStyle.HasValue && !styleChoices.Any(s => s.id == exp.DefaultStyle.Value))
        {
            styleChoices.Add((exp.DefaultStyle.Value, $"[{exp.DefaultStyle.Value}] Mod Style"));
        }
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Default Girl Style:", exp.DefaultStyle, styleChoices, id =>
        {
            exp.DefaultStyle = id;
            MarkDirty();
        });

        EditorUiHelpers.CreateSubHeader(parent, "Allowed Date Times:");
        var dtRow = new GameObject("DateTimesRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        dtRow.transform.SetParent(parent, false);
        var dtLe = dtRow.AddComponent<LayoutElement>();
        dtLe.minHeight = 26f;
        dtLe.preferredHeight = 26f;
        dtLe.flexibleHeight = 0f;
        var dtHlg = dtRow.GetComponent<HorizontalLayoutGroup>();
        dtHlg.spacing = 12;
        dtHlg.childControlWidth = true;
        dtHlg.childControlHeight = true;
        dtHlg.childForceExpandWidth = true;

        foreach (ClockDaytimeType daytime in Enum.GetValues(typeof(ClockDaytimeType)))
        {
            var captured = daytime;
            var tog = UiFactory.CreateToggle($"DT_{captured}", dtRow.transform, captured.ToString(), exp.DateTimes.Contains(captured), isOn =>
            {
                if (isOn && !exp.DateTimes.Contains(captured)) exp.DateTimes.Add(captured);
                else if (!isOn) exp.DateTimes.Remove(captured);
                MarkDirty();
            });
            var togLe = tog.gameObject.GetComponent<LayoutElement>();
            togLe.minWidth = 110f;
            togLe.flexibleWidth = 1f;
        }

        EditorUiHelpers.CreateSectionHeader(parent, "Audio & Visual Assets");
        EditorUiHelpers.BuildAudioKlipRow(parent, transform, "Background Music:", item.bgMusic, k => { item.bgMusic = k; MarkDirty(); }, RefreshInspector, 155f, Plugin.OverridesLocationsDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Finder Icon:", item.finderLocationIcon, s => { item.finderLocationIcon = s; MarkDirty(); RefreshInspector(); }, 155f, Plugin.OverridesLocationsDir);

        EditorUiHelpers.CreateSubHeader(parent, $"Background Sprites ({item.backgrounds.Count})");
        for (int i = 0; i < item.backgrounds.Count; i++)
        {
            var idx = i;
            var slotLabel = exp.StaticBackground
                ? (idx == 0 ? "Normal BG:" : idx == 1 ? "Blurred BG:" : $"Extra #{idx}:")
                : (idx < 4 ? $"{((ClockDaytimeType)idx)} BG:" : $"Extra #{idx}:");
            EditorUiHelpers.BuildSpritePickerRow(parent, transform, slotLabel, item.backgrounds[idx], s =>
            {
                item.backgrounds[idx] = s;
                MarkDirty();
                RefreshInspector();
            }, 155f, Plugin.OverridesLocationsDir);
        }

        var bgBtns = new GameObject("BgBtns", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        bgBtns.transform.SetParent(parent, false);
        var bgLe = bgBtns.AddComponent<LayoutElement>();
        bgLe.minHeight = 24f;
        bgLe.preferredHeight = 24f;
        bgLe.flexibleHeight = 0f;
        var bgHlg = bgBtns.GetComponent<HorizontalLayoutGroup>();
        bgHlg.spacing = 6;
        bgHlg.childControlWidth = true;
        bgHlg.childControlHeight = true;
        bgHlg.childForceExpandWidth = false;
        UiFactory.CreateButton("AddBg", bgBtns.transform, "+ Add Background Slot", () =>
        {
            item.backgrounds.Add(null);
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButton, 11, 165f, 24f);
        if (item.backgrounds.Count > 0)
        {
            UiFactory.CreateButton("RemBg", bgBtns.transform, "- Remove Last", () =>
            {
                item.backgrounds.RemoveAt(item.backgrounds.Count - 1);
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 110f, 24f);
        }

        EditorUiHelpers.CreateSectionHeader(parent, $"Special Labels ({item.specialLabels.Count})");
        for (int i = 0; i < item.specialLabels.Count; i++)
        {
            var idx = i;
            var lbl = item.specialLabels[idx] ??= new LocationSpecialLabelSubDefinition();
            var card = UiFactory.CreatePanel($"SpLbl_{idx}", parent, UiFactory.BgRow);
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
            var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 4;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            UiFactory.CreateText("T", hdr.transform, $"Label #{idx}: {lbl.labelText}", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Del", hdr.transform, "-", () => { item.specialLabels.RemoveAt(idx); MarkDirty(); RefreshInspector(); }, UiFactory.BgButtonDanger, 10, 22f, 18f);

            EditorUiHelpers.BuildStringField(card.transform, "Label Text:", lbl.labelText, s => { lbl.labelText = s; MarkDirty(); }, false, 130f);
            EditorUiHelpers.BuildStringField(card.transform, "Flag Name:", lbl.flagName, s => { lbl.flagName = s; MarkDirty(); }, false, 130f);
            EditorUiHelpers.BuildToggleField(card.transform, "Invert Flag Check", lbl.inverse, v => { lbl.inverse = v; MarkDirty(); });
        }

        UiFactory.CreateButton("AddSpLbl", parent, "+ Add Special Label", () =>
        {
            item.specialLabels.Add(new LocationSpecialLabelSubDefinition { labelText = "New Label" });
            MarkDirty();
            RefreshInspector();
        }, UiFactory.BgButton, 11, 150f, 24f);

        EditorUiHelpers.BuildLogicBundleListSection(parent, "On Arrive Logic Bundles", item.arriveBundleList, MarkDirty, RefreshInspector, transform);
        EditorUiHelpers.BuildLogicBundleListSection(parent, "On Depart Logic Bundles", item.departBundleList, MarkDirty, RefreshInspector, transform);
    }

    protected override string SaveItemToDisk(LocationDefinition item, InsertStyle insertStyle, int priority)
        => LocationJson.SaveToFile(item, Plugin.OverridesLocationsDir, insertStyle, priority);
}
