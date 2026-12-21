using System.Collections.Generic;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.GirlPairs;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Editors.Ui;

public class GirlPairEditorOverlay : GameDataEditorOverlayBase<GirlPairDefinition>
{
    private static GirlPairEditorOverlay _activeInstance;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_GirlPairEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Girl Pair Editor";
    protected override GameDataType DataType => GameDataType.GirlPair;
    protected override object GetDataContainer() => Game.Data?.GirlPairs;
    protected override IEnumerable<GirlPairDefinition> GetAllDefinitions() => Game.Data?.GirlPairs?.GetAll();
    protected override string FormatDisplayName(GirlPairDefinition def) => EditorUiHelpers.FormatPairLabel(def);

    protected override GirlPairDefinition CloneDefinition(GirlPairDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<GirlPairDefinition>();
        copy.name = string.IsNullOrWhiteSpace(source.name) ? $"Pair_{runtimeId}" : $"{source.name}_Copy";
        copy.girlDefinitionOne = source.girlDefinitionOne;
        copy.girlDefinitionTwo = source.girlDefinitionTwo;
        copy.specialPair = source.specialPair;
        copy.photoDefinition = source.photoDefinition;
        copy.introductionPair = source.introductionPair;
        copy.introSidesFlipped = source.introSidesFlipped;
        copy.hasMeetingStyleOne = source.hasMeetingStyleOne;
        copy.hasMeetingStyleTwo = source.hasMeetingStyleTwo;
        copy.meetingLocationDefinition = source.meetingLocationDefinition;
        copy.sexLocationDefinition = source.sexLocationDefinition;
        copy.sexDaytime = source.sexDaytime;
        copy.relationshipCutsceneDefinitions = source.relationshipCutsceneDefinitions != null
            ? new List<CutsceneDefinition>(source.relationshipCutsceneDefinitions)
            : new List<CutsceneDefinition> { null, null, null, null };

        var srcExp = source.GetExpansion();
        var dstExp = copy.GetExpansion();
        if (srcExp != null && dstExp != null)
        {
            dstExp.SetGirls(srcExp.GetGirls());
            dstExp.SexLocationPool = srcExp.SexLocationPool != null ? new List<LocationDefinition>(srcExp.SexLocationPool) : new List<LocationDefinition>();
            dstExp.CutsceneNormalSuccessId = srcExp.CutsceneNormalSuccessId;
            dstExp.CutsceneNormalFailureId = srcExp.CutsceneNormalFailureId;
            dstExp.CutsceneNormalCompatibleSuccessId = srcExp.CutsceneNormalCompatibleSuccessId;
            dstExp.CutsceneNormalAttractedSuccessId = srcExp.CutsceneNormalAttractedSuccessId;
            dstExp.CutsceneNormalBonusNewRoundId = srcExp.CutsceneNormalBonusNewRoundId;
            dstExp.CutsceneNormalBonusSuccessId = srcExp.CutsceneNormalBonusSuccessId;
            if (srcExp.PairStyle != null)
            {
                dstExp.PairStyle = new PairStyleInfo();
                srcExp.PairStyle.SetData(ref dstExp.PairStyle);
            }
        }
        return copy;
    }

    protected override GirlPairDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<GirlPairDefinition>();
        def.name = $"Pair_{runtimeId}";
        def.relationshipCutsceneDefinitions = new List<CutsceneDefinition> { null, null, null, null };
        var exp = def.GetExpansion();
        exp.PairStyle = new PairStyleInfo
        {
            MeetingGirlOne = new GirlStyleInfo(),
            MeetingGirlTwo = new GirlStyleInfo(),
            SexGirlOne = new GirlStyleInfo(),
            SexGirlTwo = new GirlStyleInfo()
        };
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, GirlPairDefinition item)
    {
        var exp = item.GetExpansion();
        item.relationshipCutsceneDefinitions ??= new List<CutsceneDefinition>();
        while (item.relationshipCutsceneDefinitions.Count < 4) item.relationshipCutsceneDefinitions.Add(null);

        var allGirls = Game.Data?.Girls?.GetAll();
        var allLocations = Game.Data?.Locations?.GetAll();
        var allCutscenes = Game.Data?.Cutscenes?.GetAll();
        var allPhotos = Game.Data?.Photos?.GetAll();

        EditorUiHelpers.CreateSectionHeader(parent, "Participants");
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Girl One:", item.girlDefinitionOne, allGirls, g => g.girlName, g =>
        {
            item.girlDefinitionOne = g;
            MarkDirty();
            RefreshInspector();
        });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Girl Two:", item.girlDefinitionTwo, allGirls, g => g.girlName, g =>
        {
            item.girlDefinitionTwo = g;
            MarkDirty();
            RefreshInspector();
        });

        // Multi-girl expansion participant list
        var curGirls = exp.GetGirls().ToList();
        EditorUiHelpers.CreateSubHeader(parent, $"Expansion Participant List ({curGirls.Count} girls)");
        for (int i = 0; i < curGirls.Count; i++)
        {
            var idx = i;
            var gRow = new GameObject($"PartGirl_{idx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            gRow.transform.SetParent(parent, false);
            var grLe = gRow.AddComponent<LayoutElement>();
            grLe.minHeight = 26f;
            grLe.preferredHeight = 26f;
            grLe.flexibleHeight = 0f;
            var hh = gRow.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 4;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = false;

            EditorUiHelpers.BuildDefinitionDropdown(gRow.transform, $"Slot #{idx}:", curGirls[idx], allGirls, g => g.girlName, g =>
            {
                curGirls[idx] = g;
                ApplyExplicitGirls(item, exp, curGirls);
                MarkDirty();
                RefreshInspector();
            }, false, 90f);
            UiFactory.CreateButton("RemG", gRow.transform, "-", () =>
            {
                curGirls.RemoveAt(idx);
                ApplyExplicitGirls(item, exp, curGirls);
                MarkDirty();
                RefreshInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }
        UiFactory.CreateButton("AddPartGirl", parent, "+ Add Participant Girl", () =>
        {
            var fallback = allGirls != null && allGirls.Count > 0 ? allGirls[0] : null;
            if (fallback != null)
            {
                curGirls.Add(fallback);
                ApplyExplicitGirls(item, exp, curGirls);
                MarkDirty();
                RefreshInspector();
            }
        }, UiFactory.BgButton, 11, 165f, 24f);

        EditorUiHelpers.CreateSectionHeader(parent, "Pairing Settings & Locations");
        EditorUiHelpers.BuildToggleField(parent, "Special Pair", item.specialPair, v => { item.specialPair = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Introduction Pair", item.introductionPair, v => { item.introductionPair = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Intro Sides Flipped", item.introSidesFlipped, v => { item.introSidesFlipped = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Has Meeting Style (Girl One)", item.hasMeetingStyleOne, v => { item.hasMeetingStyleOne = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Has Meeting Style (Girl Two)", item.hasMeetingStyleTwo, v => { item.hasMeetingStyleTwo = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Unlock Photo:", item.photoDefinition, allPhotos, p => p.name, p => { item.photoDefinition = p; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Meeting Location:", item.meetingLocationDefinition, allLocations, l => l.locationName, l => { item.meetingLocationDefinition = l; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Sex Location:", item.sexLocationDefinition, allLocations, l => l.locationName, l => { item.sexLocationDefinition = l; MarkDirty(); });
        EditorUiHelpers.BuildEnumDropdown(parent, "Sex Daytime:", item.sexDaytime, v => { item.sexDaytime = v; MarkDirty(); });

        exp.SexLocationPool ??= new List<LocationDefinition>();
        EditorUiHelpers.CreateSubHeader(parent, $"Sex Location Pool ({exp.SexLocationPool.Count})");
        for (int i = 0; i < exp.SexLocationPool.Count; i++)
        {
            var idx = i;
            var lRow = new GameObject($"SexPool_{idx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            lRow.transform.SetParent(parent, false);
            var lrLe = lRow.AddComponent<LayoutElement>();
            lrLe.minHeight = 26f;
            lrLe.preferredHeight = 26f;
            lrLe.flexibleHeight = 0f;
            var hh = lRow.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 4;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = false;

            EditorUiHelpers.BuildDefinitionDropdown(lRow.transform, $"Pool #{idx}:", exp.SexLocationPool[idx], allLocations, l => l.locationName, l =>
            {
                exp.SexLocationPool[idx] = l;
                MarkDirty();
            }, false, 90f);
            UiFactory.CreateButton("RemL", lRow.transform, "-", () => { exp.SexLocationPool.RemoveAt(idx); MarkDirty(); RefreshInspector(); }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }
        UiFactory.CreateButton("AddSexPool", parent, "+ Add Pool Location", () =>
        {
            var firstLoc = allLocations != null && allLocations.Count > 0 ? allLocations[0] : null;
            if (firstLoc != null)
            {
                exp.SexLocationPool.Add(firstLoc);
                MarkDirty();
                RefreshInspector();
            }
        }, UiFactory.BgButton, 11, 155f, 24f);

        // Pair Styles (Expansion PairStyleInfo -> Girl Hairstyle & Outfit selectors)
        exp.PairStyle ??= new PairStyleInfo();
        exp.PairStyle.MeetingGirlOne ??= new GirlStyleInfo(new RelativeId(-1, (int)item.meetingStyleTypeOne));
        exp.PairStyle.MeetingGirlTwo ??= new GirlStyleInfo(new RelativeId(-1, (int)item.meetingStyleTypeTwo));
        exp.PairStyle.SexGirlOne ??= new GirlStyleInfo(new RelativeId(-1, (int)item.sexStyleTypeOne));
        exp.PairStyle.SexGirlTwo ??= new GirlStyleInfo(new RelativeId(-1, (int)item.sexStyleTypeTwo));

        EditorUiHelpers.CreateSectionHeader(parent, "Pair Styles (Hairstyle & Outfit)");
        BuildGirlStylePickers(parent, "Meeting — Girl One", item.girlDefinitionOne, exp.PairStyle.MeetingGirlOne);
        BuildGirlStylePickers(parent, "Meeting — Girl Two", item.girlDefinitionTwo, exp.PairStyle.MeetingGirlTwo);
        BuildGirlStylePickers(parent, "Sex — Girl One", item.girlDefinitionOne, exp.PairStyle.SexGirlOne);
        BuildGirlStylePickers(parent, "Sex — Girl Two", item.girlDefinitionTwo, exp.PairStyle.SexGirlTwo);

        // Relationship Cutscenes
        EditorUiHelpers.CreateSectionHeader(parent, "Relationship Cutscenes");
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Intro Cutscene:", item.relationshipCutsceneDefinitions[0], allCutscenes, c => c.name, c => { item.relationshipCutsceneDefinitions[0] = c; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Attracted Cutscene:", item.relationshipCutsceneDefinitions[1], allCutscenes, c => c.name, c => { item.relationshipCutsceneDefinitions[1] = c; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Pre-Sex Cutscene:", item.relationshipCutsceneDefinitions[2], allCutscenes, c => c.name, c => { item.relationshipCutsceneDefinitions[2] = c; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Post-Sex Cutscene:", item.relationshipCutsceneDefinitions[3], allCutscenes, c => c.name, c => { item.relationshipCutsceneDefinitions[3] = c; MarkDirty(); });

        // Expansion Date Cutscenes
        EditorUiHelpers.CreateSectionHeader(parent, "Custom Date Cutscenes (Expansion)");
        if (exp.UiProvider != null)
        {
            EditorUiHelpers.CreateSubHeader(parent, $"Custom UI Provider (Plugin): {exp.UiProvider.GetType().FullName}");
        }
        BuildCutsceneIdPicker(parent, "Success Cutscene:", exp.CutsceneNormalSuccessId, allCutscenes, id => { exp.CutsceneNormalSuccessId = id; MarkDirty(); });
        BuildCutsceneIdPicker(parent, "Failure Cutscene:", exp.CutsceneNormalFailureId, allCutscenes, id => { exp.CutsceneNormalFailureId = id; MarkDirty(); });
        BuildCutsceneIdPicker(parent, "Compatible Success:", exp.CutsceneNormalCompatibleSuccessId, allCutscenes, id => { exp.CutsceneNormalCompatibleSuccessId = id; MarkDirty(); });
        BuildCutsceneIdPicker(parent, "Attracted Success:", exp.CutsceneNormalAttractedSuccessId, allCutscenes, id => { exp.CutsceneNormalAttractedSuccessId = id; MarkDirty(); });
        BuildCutsceneIdPicker(parent, "Bonus New Round:", exp.CutsceneNormalBonusNewRoundId, allCutscenes, id => { exp.CutsceneNormalBonusNewRoundId = id; MarkDirty(); });
        BuildCutsceneIdPicker(parent, "Bonus Success:", exp.CutsceneNormalBonusSuccessId, allCutscenes, id => { exp.CutsceneNormalBonusSuccessId = id; MarkDirty(); });
    }

    private void ApplyExplicitGirls(GirlPairDefinition item, ExpandedGirlPairDefinition exp, List<GirlDefinition> girls)
    {
        exp.SetGirls(girls);
        item.girlDefinitionOne = girls.Count > 0 ? girls[0] : null;
        item.girlDefinitionTwo = girls.Count > 1 ? girls[1] : null;
    }

    private void BuildGirlStylePickers(Transform parent, string title, GirlDefinition girl, GirlStyleInfo style)
    {
        EditorUiHelpers.CreateSubHeader(parent, title);
        if (girl == null)
        {
            UiFactory.CreateText("NoGirl", parent, "Assign Girl first.", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var gExp = girl.GetExpansion();
        var body = gExp?.Bodies?.Values.FirstOrDefault(b => b != null && (b.Hairstyles?.Count > 0 || b.Outfits?.Count > 0));
        var hairs = body?.Hairstyles ?? girl.hairstyles;
        var outfits = body?.Outfits ?? girl.outfits;

        var hairChoices = new List<(RelativeId id, string label)>();
        if (hairs != null)
        {
            for (int i = 0; i < hairs.Count; i++)
            {
                var hId = gExp != null && gExp.HairstyleLookup.TryGetId(i, out var r) ? r : new RelativeId(-1, i);
                hairChoices.Add((hId, $"[{hId}] {hairs[i]?.hairstyleName ?? $"Hair #{i}"}"));
            }
        }

        var outfitChoices = new List<(RelativeId id, string label)>();
        if (outfits != null)
        {
            for (int i = 0; i < outfits.Count; i++)
            {
                var oId = gExp != null && gExp.OutfitLookup.TryGetId(i, out var r) ? r : new RelativeId(-1, i);
                outfitChoices.Add((oId, $"[{oId}] {outfits[i]?.outfitName ?? $"Outfit #{i}"}"));
            }
        }

        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Hairstyle:", style.HairstyleId, hairChoices, id => { style.HairstyleId = id; MarkDirty(); });
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Outfit:", style.OutfitId, outfitChoices, id => { style.OutfitId = id; MarkDirty(); });
    }

    private static void BuildCutsceneIdPicker(Transform parent, string label, RelativeId currentId, IEnumerable<CutsceneDefinition> cutscenes, System.Action<RelativeId> onChanged)
    {
        var curDef = currentId == RelativeId.Default ? null : ModInterface.GameData?.GetCutscene(currentId);
        EditorUiHelpers.BuildDefinitionDropdown(parent, label, curDef, cutscenes, c => c.name, cs =>
        {
            onChanged(cs == null ? RelativeId.Default : GameDataJsonUtility.GetId(cs));
        });
    }

    protected override string SaveItemToDisk(GirlPairDefinition item, InsertStyle insertStyle, int priority)
        => GirlPairJson.SaveToFile(item, Plugin.OverridesGirlPairsDir, insertStyle, priority);
}
