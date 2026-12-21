using DataLoader.GameData.Metadata;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using DataLoader.Cutscenes.Registry;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Girls;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.ModGameData;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Characters.Ui;

/// <summary>
/// Full-screen Character &amp; Body Editor overlay:
/// - Left column: Girl &amp; Body browser (switch, clone, add, or remove bodies)
/// - Center column: Live <see cref="DollPreviewView"/> with hairstyle/outfit/expression/mirror/FX preview,
///   Normal Scale (1:1) vs Fit-to-Window toggle, and click-drag part positioning
/// - Right column: Full tabs for Character (GirlDefinition + ExpandedGirlDefinition), Body (GirlBodySubDefinition),
///   Parts, Outfits, Hairstyles, Expressions, and Specials
/// </summary>
public class CharacterEditorOverlay : MonoBehaviour
{
    private enum EditorTab
    {
        Character,
        Body,
        Questions,
        Parts,
        Outfits,
        Hairstyles,
        Expressions,
        Specials
    }

    private sealed class BodyEntry
    {
        public RelativeId BodyId;
        public GirlBodySubDefinition Body;
        public string DisplayName;
    }

    private sealed class ListRowRef
    {
        public int Index;
        public Image Bg;
        public Text Label;
    }

    private sealed class SpecialEffectChoice
    {
        public RelativeId? Id;
        public UiDollSpecialEffect Prefab;
        public string Label;
    }

    private sealed class AffectionChoice
    {
        public RelativeId Id;
        public IAffection Affection;
        public string Label;
    }

    private sealed class TalkHandlerChoice
    {
        public Type HandlerType;
        public string Label;
    }

    private sealed class BodySnapshot
    {
        public string BodyName;
        public float Scale;
        public UiDollSpecialEffect SpecialEffectPrefab;
        public Vector2 BreathPos;
        public Vector2 UpsetPos;
        public Vector2 BackPos;
        public Vector2 HeadPos;
        public int PartBody;
        public int PartNipples;
        public int PartBlushLight;
        public int PartBlushHeavy;
        public int PartBlink;
        public int PartMouthNeutral;
        public List<int> Phonemes = new();
        public List<int> PhonemesTeeth = new();
        public int DefaultExpr;
        public int FailureExpr;
        public int DefaultHair;
        public int DefaultOutfit;
        public Dictionary<RelativeId, (RelativeId? outfitId, RelativeId? hairId)> LocationStyles = new();

        public Dictionary<int, (string name, GirlPartType type, int x, int y, int mirrorIdx, int altIdx)> Parts = new();
        public Dictionary<int, (string name, int partIdx, int pairHair, bool tight, bool hideNipples, bool nsfw, bool code, bool purchased, bool hideSpec)> Outfits = new();
        public Dictionary<int, (string name, int frontIdx, int backIdx, int pairOutfit, bool tight, bool hideSpecials, bool nsfw, bool code, bool purchased, bool hideSpec)> Hairstyles = new();
        public Dictionary<int, (GirlExpressionType type, int eyes, int glow, int brows, int mClosed, int mOpen, bool eClosed, bool mOpenFlag)> Expressions = new();
        public Dictionary<int, (string name, int partIdx, GirlPartType sortType, DollPartSpecialAnimType animType, List<RelativeId> reqHairs, List<RelativeId> reqOutfits)> Specials = new();
    }

    private static CharacterEditorOverlay _activeInstance;

    private UiTitleCanvas _titleCanvas;

    private readonly List<GirlDefinition> _girls = new();
    private readonly List<BodyEntry> _bodies = new();
    private readonly List<ListRowRef> _listRows = new();
    private readonly List<GirlPartType?> _typeFilterValues = new();

    private readonly List<SpecialEffectChoice> _registeredSpecialEffects = new();
    private readonly List<AffectionChoice> _registeredAffections = new();
    private readonly List<TalkHandlerChoice> _registeredTalkHandlers = new();

    private readonly Dictionary<GirlBodySubDefinition, BodySnapshot> _baselines = new();
    private readonly HashSet<GirlDefinition> _dirtyCharacters = new();
    private readonly HashSet<GirlBodySubDefinition> _dirtyBodyProps = new();
    private readonly Dictionary<GirlBodySubDefinition, HashSet<int>> _dirtyParts = new();
    private readonly Dictionary<GirlBodySubDefinition, HashSet<int>> _dirtyOutfits = new();
    private readonly Dictionary<GirlBodySubDefinition, HashSet<int>> _dirtyHairstyles = new();
    private readonly Dictionary<GirlBodySubDefinition, HashSet<int>> _dirtyExpressions = new();
    private readonly Dictionary<GirlBodySubDefinition, HashSet<int>> _dirtySpecials = new();

    private GirlDefinition _selectedGirl;
    private RelativeId _selectedGirlId;
    private GirlBodySubDefinition _selectedBody;
    private RelativeId _selectedBodyId;

    private EditorTab _activeTab = EditorTab.Parts;
    private int _selectedPartIndex = -1;
    private int _selectedOutfitIndex = -1;
    private int _selectedHairstyleIndex = -1;
    private int _selectedExpressionIndex = -1;
    private int _selectedSpecialIndex = -1;
    private RelativeId? _selectedFavQuestionId;
    private int _selectedHerQuestionIndex = 0;
    private DialogLineStepEditorUi _questionLineEditor;
    private DialogLine _activeEditedDialogLine;
    private string _activeEditedDialogLineTitle;

    private bool _browserCollapsed;
    private string _girlSearch = string.Empty;
    private string _itemSearch = string.Empty;
    private int _selectedTypeFilterIdx;
    private bool _autoPreviewSelectedPart = true;
    private int _previewSpecialEffectMode; // 0 = Default on Girl/Body, 1 = None, >=2 index into _registeredSpecialEffects (offset - 2)
    private int _nextCustomIdCounter = 1;

    private Text _headerLabel;
    private Text _statusLabel;
    private GameObject _leftColumn;
    private RectTransform _girlListContent;
    private RectTransform _bodyListContent;
    private RectTransform _tabBarContainer;
    private GameObject _filterBarGo;
    private GameObject _typeFilterDropdownGo;
    private Button _addListItemBtn;
    private GameObject _itemScrollGo;
    private InputField _itemSearchInput;
    private RectTransform _itemListContent;
    private RectTransform _previewControlsContainer;
    private GameObject _listPanelGo;
    private LayoutElement _listPanelLe;
    private GameObject _inspectorPanelGo;
    private LayoutElement _inspectorPanelLe;
    private RectTransform _inspectorContent;
    private DollPreviewView _dollPreview;

    private InputField _offsetXInput;
    private InputField _offsetYInput;
    private float _dragAccumX;
    private float _dragAccumY;

    public static void Open(UiTitleCanvas titleCanvas)
    {
        if (_activeInstance != null) return;

        var go = new GameObject("DataLoader_CharacterEditorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = go.AddComponent<CharacterEditorOverlay>();
        _activeInstance = overlay;
        overlay.Initialize(titleCanvas);
    }

    private void Initialize(UiTitleCanvas titleCanvas)
    {
        _titleCanvas = titleCanvas;
        if (_titleCanvas != null)
        {
            _titleCanvas.canvasLocked = true;
        }

        _girls.Clear();
        var loaded = Game.Data?.Girls?.GetAll();
        if (loaded != null)
        {
            foreach (var g in loaded)
            {
                if (g != null) _girls.Add(g);
            }
        }

        CollectRegistrations();
        BuildLayout();
        RefreshGirlBrowser();

        if (_girls.Count > 0)
        {
            SelectGirl(_girls[0]);
        }
    }

    private void CollectRegistrations()
    {
        _registeredSpecialEffects.Clear();
        var fxSeen = new HashSet<UiDollSpecialEffect>();
        if (ModInterface.GameData?.DollSpecialEffects != null)
        {
            foreach (var kv in ModInterface.GameData.DollSpecialEffects)
            {
                if (kv.Value == null) continue;
                fxSeen.Add(kv.Value);
                _registeredSpecialEffects.Add(new SpecialEffectChoice
                {
                    Id = kv.Key,
                    Prefab = kv.Value,
                    Label = $"[{kv.Key}] {kv.Value.name} ({kv.Value.GetType().Name})"
                });
            }
        }

        // Also include any specialEffectPrefabs attached directly on girls/bodies not in dictionary
        foreach (var g in _girls)
        {
            void TryAddFx(UiDollSpecialEffect fx, string hint)
            {
                if (fx == null || !fxSeen.Add(fx)) return;
                _registeredSpecialEffects.Add(new SpecialEffectChoice
                {
                    Id = null,
                    Prefab = fx,
                    Label = $"{fx.name} ({fx.GetType().Name} from {hint})"
                });
            }

            TryAddFx(g.specialEffectPrefab, g.girlName);
            var bodies = g.GetExpansion()?.Bodies;
            if (bodies != null)
            {
                foreach (var b in bodies.Values)
                {
                    if (b != null) TryAddFx(b.SpecialEffectPrefab, $"{g.girlName}/{b.BodyName}");
                }
            }
        }

        _registeredAffections.Clear();
        if (ModInterface.GameData?.Affections != null)
        {
            foreach (var kv in ModInterface.GameData.Affections.OrderBy(k => k.Key.SourceId).ThenBy(k => k.Key.LocalId))
            {
                if (kv.Value == null) continue;
                _registeredAffections.Add(new AffectionChoice
                {
                    Id = kv.Key,
                    Affection = kv.Value,
                    Label = $"[{kv.Key}] {kv.Value.Name ?? kv.Value.GetType().Name}"
                });
            }
        }

        _registeredTalkHandlers.Clear();
        var talkTypes = new HashSet<Type>();
        foreach (var g in _girls)
        {
            var th = g?.GetExpansion()?.TalkHandler;
            if (th != null) talkTypes.Add(th.GetType());
        }
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = asm.GetTypes(); }
            catch { continue; }
            foreach (var t in types)
            {
                if (t == null || t.IsAbstract || t.IsInterface) continue;
                if (typeof(IGirlTalkHandler).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
                {
                    talkTypes.Add(t);
                }
            }
        }
        foreach (var t in talkTypes.OrderBy(t => t.Name))
        {
            _registeredTalkHandlers.Add(new TalkHandlerChoice
            {
                HandlerType = t,
                Label = $"{t.Name} ({t.Namespace})"
            });
        }
    }

    private void BuildLayout()
    {
        var backdrop = UiFactory.CreatePanel("Backdrop", transform, UiFactory.BgDark);
        var bdRt = backdrop.GetComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;

        var rootVlg = backdrop.AddComponent<VerticalLayoutGroup>();
        rootVlg.padding = new RectOffset(8, 8, 6, 6);
        rootVlg.spacing = 6;
        rootVlg.childControlWidth = true;
        rootVlg.childControlHeight = true;
        rootVlg.childForceExpandWidth = true;
        rootVlg.childForceExpandHeight = false;

        BuildTopToolbar(backdrop.transform);

        var body = new GameObject("Body", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        body.transform.SetParent(backdrop.transform, false);
        var bodyLe = body.AddComponent<LayoutElement>();
        bodyLe.minHeight = 0f;
        bodyLe.preferredHeight = 0f;
        bodyLe.flexibleHeight = 1f;
        var bodyHlg = body.GetComponent<HorizontalLayoutGroup>();
        bodyHlg.spacing = 8;
        bodyHlg.childControlWidth = true;
        bodyHlg.childControlHeight = true;
        bodyHlg.childForceExpandWidth = false;
        bodyHlg.childForceExpandHeight = true;

        BuildLeftColumn(body.transform);
        BuildCenterPreviewColumn(body.transform);
        BuildRightColumn(body.transform);

        _statusLabel = UiFactory.CreateText("StatusBar", backdrop.transform, "Select a character, body, and tab to edit.", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        var statusLe = _statusLabel.gameObject.AddComponent<LayoutElement>();
        statusLe.minHeight = 20f;
        statusLe.preferredHeight = 20f;
        statusLe.flexibleHeight = 0f;
    }

    private void BuildTopToolbar(Transform parent)
    {
        var bar = UiFactory.CreatePanel("TopToolbar", parent, UiFactory.BgPanel);
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minHeight = 36f;
        barLe.preferredHeight = 36f;
        barLe.flexibleHeight = 0f;
        var hlg = bar.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 3, 3);
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateButton("ToggleBrowser", bar.transform, "Browser", () =>
        {
            _browserCollapsed = !_browserCollapsed;
            if (_leftColumn != null) _leftColumn.SetActive(!_browserCollapsed);
        }, UiFactory.BgButton, 12, 72f, 28f);

        _headerLabel = UiFactory.CreateText("CharacterLabel", bar.transform, "No Character Selected", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        _headerLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("RecenterBtn", bar.transform, "Recenter", () => _dollPreview?.RecenterView(), UiFactory.BgButton, 12, 76f, 28f);
        UiFactory.CreateButton("ExportBtn", bar.transform, "Export JSON", ExportBodyJson, UiFactory.BgButtonAccent, 12, 98f, 28f);
        UiFactory.CreateButton("RevertBtn", bar.transform, "Revert Body", RevertCurrentBody, UiFactory.BgButton, 12, 92f, 28f);
        UiFactory.CreateButton("CloseBtn", bar.transform, "Close [X]", Close, UiFactory.BgButtonDanger, 12, 78f, 28f);
    }

    private void BuildLeftColumn(Transform parent)
    {
        _leftColumn = new GameObject("LeftColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _leftColumn.transform.SetParent(parent, false);
        var colLe = _leftColumn.AddComponent<LayoutElement>();
        colLe.preferredWidth = 240f;
        colLe.minWidth = 200f;
        colLe.flexibleWidth = 0f;

        var colVlg = _leftColumn.GetComponent<VerticalLayoutGroup>();
        colVlg.spacing = 6;
        colVlg.childControlWidth = true;
        colVlg.childControlHeight = true;
        colVlg.childForceExpandWidth = true;
        colVlg.childForceExpandHeight = false;

        var girlsPanel = UiFactory.CreatePanel("GirlsPanel", _leftColumn.transform, UiFactory.BgPanel);
        var gpLe = girlsPanel.AddComponent<LayoutElement>();
        gpLe.flexibleHeight = 1f;
        gpLe.minHeight = 0f;
        var gpVlg = girlsPanel.AddComponent<VerticalLayoutGroup>();
        gpVlg.padding = new RectOffset(8, 8, 6, 6);
        gpVlg.spacing = 5;
        gpVlg.childControlWidth = true;
        gpVlg.childControlHeight = true;
        gpVlg.childForceExpandWidth = true;
        gpVlg.childForceExpandHeight = false;

        var girlHdr = new GameObject("GirlHdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        girlHdr.transform.SetParent(girlsPanel.transform, false);
        var ghLe = girlHdr.AddComponent<LayoutElement>();
        ghLe.minHeight = 20f;
        ghLe.preferredHeight = 20f;
        ghLe.flexibleHeight = 0f;
        var ghHlg = girlHdr.GetComponent<HorizontalLayoutGroup>();
        ghHlg.spacing = 4;
        ghHlg.childControlWidth = true;
        ghHlg.childControlHeight = true;
        ghHlg.childForceExpandWidth = false;

        UiFactory.CreateText("GirlsTitle", girlHdr.transform, "Characters", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("CloneGirlBtn", girlHdr.transform, "+ Clone", CloneSelectedGirl, UiFactory.BgButtonAccent, 11, 50f, 20f);
        UiFactory.CreateButton("DelGirlBtn", girlHdr.transform, "Del", DeleteSelectedGirl, UiFactory.BgButtonDanger, 11, 30f, 20f);
        UiFactory.CreateInputField("GirlSearch", girlsPanel.transform, string.Empty, s =>
        {
            _girlSearch = s ?? string.Empty;
            RefreshGirlBrowser();
        }, false, 24f, "Search character...");

        var (gScroll, gContent) = UiFactory.CreateScrollView("GirlScroll", girlsPanel.transform);
        gScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _girlListContent = gContent;

        var bodiesPanel = UiFactory.CreatePanel("BodiesPanel", _leftColumn.transform, UiFactory.BgPanel);
        var bpLe = bodiesPanel.AddComponent<LayoutElement>();
        bpLe.preferredHeight = 160f;
        bpLe.minHeight = 115f;
        bpLe.flexibleHeight = 0f;
        var bpVlg = bodiesPanel.AddComponent<VerticalLayoutGroup>();
        bpVlg.padding = new RectOffset(6, 6, 4, 4);
        bpVlg.spacing = 3;
        bpVlg.childControlWidth = true;
        bpVlg.childControlHeight = true;
        bpVlg.childForceExpandWidth = true;
        bpVlg.childForceExpandHeight = false;

        var bodyHdr = new GameObject("BodyHdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        bodyHdr.transform.SetParent(bodiesPanel.transform, false);
        var bhLe = bodyHdr.AddComponent<LayoutElement>();
        bhLe.minHeight = 20f;
        bhLe.preferredHeight = 20f;
        bhLe.flexibleHeight = 0f;
        var bhHlg = bodyHdr.GetComponent<HorizontalLayoutGroup>();
        bhHlg.spacing = 4;
        bhHlg.childControlWidth = true;
        bhHlg.childControlHeight = true;
        bhHlg.childForceExpandWidth = false;

        UiFactory.CreateText("BodiesTitle", bodyHdr.transform, "Bodies", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("CloneBodyBtn", bodyHdr.transform, "+ Clone", CloneSelectedBody, UiFactory.BgButtonAccent, 11, 50f, 20f);
        UiFactory.CreateButton("DelBodyBtn", bodyHdr.transform, "Del", DeleteSelectedBody, UiFactory.BgButtonDanger, 11, 30f, 20f);

        var (bScroll, bContent) = UiFactory.CreateScrollView("BodyScroll", bodiesPanel.transform);
        bScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _bodyListContent = bContent;
    }

    private void BuildCenterPreviewColumn(Transform parent)
    {
        var centerCol = new GameObject("CenterPreviewColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
        centerCol.transform.SetParent(parent, false);
        var colLe = centerCol.AddComponent<LayoutElement>();
        colLe.preferredWidth = 440f;
        colLe.minWidth = 360f;
        colLe.flexibleWidth = 0f;

        var vlg = centerCol.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        _dollPreview = new DollPreviewView();
        _dollPreview.BuildUi(centerCol.transform, showSelectors: false);
        _dollPreview.ConfigurePartDrag(
            onDragBegin: () =>
            {
                _dragAccumX = 0f;
                _dragAccumY = 0f;
            },
            onDragStageDelta: delta =>
            {
                if (_activeTab != EditorTab.Parts || _selectedPartIndex < 0) return;
                _dragAccumX += delta.x;
                _dragAccumY += delta.y;
                var stepX = (int)Math.Truncate(_dragAccumX);
                var stepY = (int)Math.Truncate(_dragAccumY);
                if (stepX != 0 || stepY != 0)
                {
                    _dragAccumX -= stepX;
                    _dragAccumY -= stepY;
                    NudgeSelectedPart(stepX, stepY);
                }
            });

        var controlsPanel = UiFactory.CreatePanel("PreviewControls", centerCol.transform, UiFactory.BgPanel);
        controlsPanel.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var cpVlg = controlsPanel.AddComponent<VerticalLayoutGroup>();
        cpVlg.padding = new RectOffset(8, 8, 6, 6);
        cpVlg.spacing = 4;
        cpVlg.childControlWidth = true;
        cpVlg.childControlHeight = true;
        cpVlg.childForceExpandWidth = true;
        cpVlg.childForceExpandHeight = false;

        _previewControlsContainer = controlsPanel.GetComponent<RectTransform>();
    }

    private void BuildRightColumn(Transform parent)
    {
        var rightCol = new GameObject("RightEditorColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
        rightCol.transform.SetParent(parent, false);
        var rightLe = rightCol.AddComponent<LayoutElement>();
        rightLe.flexibleWidth = 1f;
        rightLe.minWidth = 500f;

        var rightVlg = rightCol.GetComponent<VerticalLayoutGroup>();
        rightVlg.spacing = 6;
        rightVlg.childControlWidth = true;
        rightVlg.childControlHeight = true;
        rightVlg.childForceExpandWidth = true;
        rightVlg.childForceExpandHeight = false;

        _listPanelGo = UiFactory.CreatePanel("BodyItemsPanel", rightCol.transform, UiFactory.BgPanel);
        _listPanelLe = _listPanelGo.AddComponent<LayoutElement>();
        _listPanelLe.flexibleHeight = 1f;
        _listPanelLe.minHeight = 0f;

        var lpVlg = _listPanelGo.AddComponent<VerticalLayoutGroup>();
        lpVlg.padding = new RectOffset(6, 6, 5, 5);
        lpVlg.spacing = 4;
        lpVlg.childControlWidth = true;
        lpVlg.childControlHeight = true;
        lpVlg.childForceExpandWidth = true;
        lpVlg.childForceExpandHeight = false;

        // Mode tabs
        var tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        tabBar.transform.SetParent(_listPanelGo.transform, false);
        var tbLe = tabBar.AddComponent<LayoutElement>();
        tbLe.minHeight = 26f;
        tbLe.preferredHeight = 26f;
        tbLe.flexibleHeight = 0f;
        var tbHlg = tabBar.GetComponent<HorizontalLayoutGroup>();
        tbHlg.spacing = 4;
        tbHlg.childControlWidth = true;
        tbHlg.childControlHeight = true;
        tbHlg.childForceExpandWidth = true;
        _tabBarContainer = tabBar.GetComponent<RectTransform>();
        RefreshTabButtons();

        // Compact search + type filter + Add button
        _filterBarGo = new GameObject("FilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        _filterBarGo.transform.SetParent(_listPanelGo.transform, false);
        var frLe = _filterBarGo.AddComponent<LayoutElement>();
        frLe.minHeight = 24f;
        frLe.preferredHeight = 24f;
        frLe.flexibleHeight = 0f;
        var frHlg = _filterBarGo.GetComponent<HorizontalLayoutGroup>();
        frHlg.spacing = 4;
        frHlg.childControlWidth = true;
        frHlg.childControlHeight = true;
        frHlg.childForceExpandWidth = false;

        _itemSearchInput = UiFactory.CreateInputField("ItemSearch", _filterBarGo.transform, string.Empty, s =>
        {
            _itemSearch = s ?? string.Empty;
            RefreshItemList();
        }, false, 24f, "Filter name or #index...");
        var sLe = _itemSearchInput.GetComponent<LayoutElement>();
        sLe.minHeight = 24f;
        sLe.preferredHeight = 24f;
        sLe.flexibleWidth = 1f;

        _typeFilterValues.Clear();
        var typeNames = new List<string> { "All Types" };
        _typeFilterValues.Add(null);
        foreach (GirlPartType pt in Enum.GetValues(typeof(GirlPartType)))
        {
            _typeFilterValues.Add(pt);
            typeNames.Add(pt.ToString());
        }

        var typeDd = UiFactory.CreateDropdown("PartTypeFilter", _filterBarGo.transform, typeNames, 0, idx =>
        {
            _selectedTypeFilterIdx = idx;
            RefreshItemList();
        }, 24f);
        var tdLe = typeDd.GetComponent<LayoutElement>();
        tdLe.preferredWidth = 148f;
        tdLe.minHeight = 24f;
        tdLe.preferredHeight = 24f;
        _typeFilterDropdownGo = typeDd.gameObject;

        _addListItemBtn = UiFactory.CreateButton("AddItemBtn", _filterBarGo.transform, "+ Add", AddNewItemForActiveTab, UiFactory.BgButtonAccent, 12, 64f, 24f);
        _addListItemBtn.gameObject.SetActive(false);

        var (pScroll, pContent) = UiFactory.CreateScrollView("ItemScroll", _listPanelGo.transform);
        var psLe = pScroll.gameObject.AddComponent<LayoutElement>();
        psLe.flexibleHeight = 1f;
        psLe.minHeight = 0f;
        _itemScrollGo = pScroll.gameObject;
        _itemListContent = pContent;

        // Bottom Property Inspector
        _inspectorPanelGo = UiFactory.CreatePanel("PropertyInspector", rightCol.transform, UiFactory.BgPanel);
        _inspectorPanelLe = _inspectorPanelGo.AddComponent<LayoutElement>();
        _inspectorPanelLe.preferredHeight = 300f;
        _inspectorPanelLe.minHeight = 220f;
        _inspectorPanelLe.flexibleHeight = 0f;

        var ipVlg = _inspectorPanelGo.AddComponent<VerticalLayoutGroup>();
        ipVlg.padding = new RectOffset(6, 6, 5, 5);
        ipVlg.spacing = 4;
        ipVlg.childControlWidth = true;
        ipVlg.childControlHeight = true;
        ipVlg.childForceExpandWidth = true;
        ipVlg.childForceExpandHeight = false;

        var (iScroll, iContent) = UiFactory.CreateScrollView("InspectorScroll", _inspectorPanelGo.transform);
        iScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _inspectorContent = iContent;
    }

    private void RefreshTabButtons()
    {
        if (_tabBarContainer == null) return;
        ClearChildren(_tabBarContainer);

        void MakeTab(EditorTab tab, string title)
        {
            var active = _activeTab == tab;
            UiFactory.CreateButton($"Tab_{tab}", _tabBarContainer, title, () => SwitchTab(tab),
                active ? UiFactory.BgButtonAccent : UiFactory.BgButton, 12, null, 24f);
        }

        MakeTab(EditorTab.Character, "Character");
        MakeTab(EditorTab.Body, "Body");
        MakeTab(EditorTab.Questions, "Favs & Qs");
        MakeTab(EditorTab.Parts, "Parts");
        MakeTab(EditorTab.Outfits, "Outfits");
        MakeTab(EditorTab.Hairstyles, "Hairstyles");
        MakeTab(EditorTab.Expressions, "Expressions");
        MakeTab(EditorTab.Specials, "Specials");
    }

    private void SwitchTab(EditorTab tab)
    {
        if (_activeTab == tab) return;
        CloseQuestionLineEditor();
        _activeTab = tab;
        _itemSearch = string.Empty;
        _itemSearchInput?.SetTextWithoutNotify(string.Empty);

        var fullInspectorMode = tab == EditorTab.Character || tab == EditorTab.Body || tab == EditorTab.Questions;
        if (_filterBarGo != null) _filterBarGo.SetActive(!fullInspectorMode);
        if (_itemScrollGo != null) _itemScrollGo.SetActive(!fullInspectorMode);
        if (_typeFilterDropdownGo != null) _typeFilterDropdownGo.SetActive(tab == EditorTab.Parts);
        if (_addListItemBtn != null)
        {
            _addListItemBtn.gameObject.SetActive(tab == EditorTab.Outfits || tab == EditorTab.Hairstyles || tab == EditorTab.Expressions || tab == EditorTab.Specials);
        }

        if (_listPanelLe != null)
        {
            _listPanelLe.flexibleHeight = fullInspectorMode ? 0f : 1f;
            _listPanelLe.preferredHeight = fullInspectorMode ? 38f : 0f;
        }
        if (_inspectorPanelLe != null)
        {
            _inspectorPanelLe.flexibleHeight = fullInspectorMode ? 1f : 0f;
            _inspectorPanelLe.preferredHeight = fullInspectorMode ? 0f : 300f;
        }

        RefreshTabButtons();
        RefreshItemList();
        RefreshSelectedInspector();
    }

    private void RefreshGirlBrowser()
    {
        if (_girlListContent == null) return;
        ClearChildren(_girlListContent);

        foreach (var girl in _girls)
        {
            var id = ModInterface.Data.GetDataId(girl);
            var name = string.IsNullOrWhiteSpace(girl.girlName) ? $"Girl {id}" : girl.girlName;
            if (!string.IsNullOrWhiteSpace(_girlSearch))
            {
                var q = _girlSearch.Trim();
                if (name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
            }

            var isSel = girl == _selectedGirl;
            var captured = girl;
            var dirty = _dirtyCharacters.Contains(girl) ? " *" : string.Empty;
            var btn = UiFactory.CreateButton($"Girl_{id}", _girlListContent, $"[{id}] {name}{dirty}", () => SelectGirl(captured),
                isSel ? UiFactory.BgButtonAccent : UiFactory.BgRow, 12, null, 25f);
            btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
        }
    }

    private void SelectGirl(GirlDefinition girl)
    {
        if (girl == null) return;
        _selectedGirl = girl;
        _selectedGirlId = ModInterface.Data.GetDataId(girl);
        _selectedFavQuestionId = null;
        _selectedHerQuestionIndex = 0;
        CloseQuestionLineEditor();

        BuildBodyEntries(girl);
        RefreshGirlBrowser();

        if (_bodies.Count > 0)
        {
            var defaultBody = _bodies.FirstOrDefault(b => b.Body?.Parts != null && b.Body.Parts.Count > 0) ?? _bodies[0];
            SelectBody(defaultBody);
        }
        else
        {
            _selectedBody = null;
            _selectedBodyId = RelativeId.Default;
            _selectedPartIndex = -1;
            _selectedOutfitIndex = -1;
            _selectedHairstyleIndex = -1;
            _selectedExpressionIndex = -1;
            _selectedSpecialIndex = -1;
            _dollPreview?.SetGirl(girl);
            ApplyPreviewSpecialEffectSelection();
            RefreshBodyBrowser();
            RefreshPreviewControls();
            RefreshItemList();
            RefreshSelectedInspector();
            UpdateHeaderLabel();
        }
    }

    private void BuildBodyEntries(GirlDefinition girl)
    {
        _bodies.Clear();
        var bodies = girl?.GetExpansion()?.Bodies;
        if (bodies == null) return;

        foreach (var kv in bodies)
        {
            if (kv.Value == null) continue;
            var rawName = string.IsNullOrWhiteSpace(kv.Value.BodyName) ? $"Body [{kv.Key}]" : kv.Value.BodyName.Trim();
            _bodies.Add(new BodyEntry
            {
                BodyId = kv.Key,
                Body = kv.Value,
                DisplayName = $"{rawName} [{kv.Key}]"
            });
        }
    }

    private void RefreshBodyBrowser()
    {
        if (_bodyListContent == null) return;
        ClearChildren(_bodyListContent);

        foreach (var entry in _bodies)
        {
            var isSel = entry.Body == _selectedBody;
            var captured = entry;
            var count = entry.Body.Parts?.Count ?? 0;
            var dirtyMark = IsBodyDirty(entry.Body) ? " *" : string.Empty;
            var btn = UiFactory.CreateButton($"Body_{entry.BodyId}", _bodyListContent, $"{entry.DisplayName} ({count}){dirtyMark}",
                () => SelectBody(captured),
                isSel ? UiFactory.BgButtonAccent : UiFactory.BgRow, 12, null, 25f);
            btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
        }
    }

    private void SelectBody(BodyEntry entry)
    {
        if (entry?.Body == null || _selectedGirl == null) return;
        _selectedBody = entry.Body;
        _selectedBodyId = entry.BodyId;

        EnsureBaselineSnapshot(_selectedBody);

        _dollPreview?.SetGirl(_selectedGirl, bodyOverride: _selectedBody);
        ApplyPreviewSpecialEffectSelection();

        _selectedPartIndex = FirstNonNullIndex(ActiveParts);
        _selectedOutfitIndex = _dollPreview != null && IsValidItem(ActiveOutfits, _dollPreview.CurrentOutfitIndex)
            ? _dollPreview.CurrentOutfitIndex
            : FirstNonNullIndex(ActiveOutfits);
        _selectedHairstyleIndex = _dollPreview != null && IsValidItem(ActiveHairstyles, _dollPreview.CurrentHairstyleIndex)
            ? _dollPreview.CurrentHairstyleIndex
            : FirstNonNullIndex(ActiveHairstyles);
        _selectedExpressionIndex = IsValidItem(ActiveExpressions, _selectedBody.DefaultExpressionIndex)
            ? _selectedBody.DefaultExpressionIndex
            : FirstNonNullIndex(ActiveExpressions);
        _selectedSpecialIndex = FirstNonNullIndex(ActiveSpecialParts);

        RefreshBodyBrowser();
        RefreshPreviewControls();
        RefreshItemList();
        RefreshSelectedInspector();
        UpdateHeaderLabel();
    }

    private static readonly FieldInfo GirlDataDefinitionsField =
        typeof(GirlData).GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic);

    private void CloneSelectedGirl()
    {
        if (_selectedGirl == null) return;
        var src = _selectedGirl;
        var sourceId = ModMetadataManager.GetActiveSourceId();

        RelativeId newGirlId;
        do
        {
            newGirlId = new RelativeId(sourceId, _nextCustomIdCounter++);
        } while (ModInterface.Data.IsRegistered(GameDataType.Girl, newGirlId));

        ModInterface.Data.TryRegisterDataId(GameDataType.Girl, newGirlId);
        var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Girl, newGirlId);

        var clone = ScriptableObject.CreateInstance<GirlDefinition>();
        clone.id = runtimeId;
        clone.active = true;
        clone.girlName = string.IsNullOrWhiteSpace(src.girlName) ? $"Girl {newGirlId.LocalId}" : $"{src.girlName} (Copy)";
        clone.name = clone.girlName;
        clone.girlNickName = src.girlNickName;
        clone.girlAge = src.girlAge;
        clone.specialCharacter = src.specialCharacter;
        clone.bossCharacter = src.bossCharacter;
        clone.favoriteAffectionType = src.favoriteAffectionType;
        clone.leastFavoriteAffectionType = src.leastFavoriteAffectionType;
        clone.voiceVolume = src.voiceVolume;
        clone.sexVoiceVolume = src.sexVoiceVolume;
        clone.specialEffectPrefab = src.specialEffectPrefab;
        clone.specialEffectOffset = src.specialEffectOffset;
        clone.badFoodTypes = src.badFoodTypes != null ? new List<ItemFoodType>(src.badFoodTypes) : new List<ItemFoodType>();
        clone.baggageItemDefs = src.baggageItemDefs != null ? new List<ItemDefinition>(src.baggageItemDefs) : new List<ItemDefinition>();
        clone.uniqueItemDefs = src.uniqueItemDefs != null ? new List<ItemDefinition>(src.uniqueItemDefs) : new List<ItemDefinition>();
        clone.shoesItemDefs = src.shoesItemDefs != null ? new List<ItemDefinition>(src.shoesItemDefs) : new List<ItemDefinition>();
        clone.hasAltStyles = src.hasAltStyles;
        clone.altStylesFlagName = src.altStylesFlagName;
        clone.altStylesCodeDefinition = src.altStylesCodeDefinition;
        clone.unlockStyleCodeDefinition = src.unlockStyleCodeDefinition;
        clone.dialogTriggerTab = src.dialogTriggerTab;
        clone.favAnswers = src.favAnswers != null ? new List<int>(src.favAnswers) : new List<int>();
        clone.herQuestions = src.herQuestions != null
            ? src.herQuestions.Select(q => q == null ? null : new GirlQuestionSubDefinition
            {
                answers = q.answers?.Select(a => a == null ? null : new GirlQuestionAnswerSubDefinition
                {
                    answerText = a.answerText,
                    answerTextAlt = a.answerTextAlt,
                    hasAlt = a.hasAlt,
                    responseIndex = a.responseIndex
                }).ToList() ?? new List<GirlQuestionAnswerSubDefinition>()
            }).ToList()
            : new List<GirlQuestionSubDefinition>();

        var srcExp = src.GetExpansion();
        var dstExp = clone.GetExpansion();
        if (srcExp != null && dstExp != null)
        {
            dstExp.FavAffection = srcExp.FavAffection;
            dstExp.LeastFavAffection = srcExp.LeastFavAffection;
            dstExp.TalkHandler = srcExp.TalkHandler;
            foreach (var kv in srcExp.FavQuestionIdToAnswerId)
            {
                dstExp.FavQuestionIdToAnswerId[kv.Key] = kv.Value;
            }
            for (int i = 0; i < (clone.herQuestions?.Count ?? 0); i++)
            {
                if (srcExp.HerQuestionIdToIndex.TryGetId(i, out var hqId)) _ = dstExp.HerQuestionIdToIndex[hqId];
            }
            foreach (var bKv in srcExp.Bodies)
            {
                if (bKv.Value == null) continue;
                var bCopy = CloneBodyDefinition(bKv.Value, sourceId);
                dstExp.Bodies[bKv.Key] = bCopy;
            }
            if (dstExp.Bodies.Count > 0)
            {
                dstExp.Bodies.First().Value.Apply(clone);
            }
        }

        if (Game.Data?.Girls != null && GirlDataDefinitionsField?.GetValue(Game.Data.Girls) is Dictionary<int, GirlDefinition> dict)
        {
            dict[runtimeId] = clone;
        }

        _girls.Add(clone);
        _dirtyCharacters.Add(clone);
        RefreshGirlBrowser();
        SelectGirl(clone);
        SetStatus($"Cloned character to [{newGirlId}] '{clone.girlName}'.");
    }

    private void DeleteSelectedGirl()
    {
        if (_selectedGirl == null) return;
        if (_girls.Count <= 1)
        {
            SetStatus("Cannot delete the only character.");
            return;
        }

        var removed = _selectedGirl;
        var removedId = _selectedGirlId;
        _girls.Remove(removed);
        _dirtyCharacters.Remove(removed);

        if (Game.Data?.Girls != null && GirlDataDefinitionsField?.GetValue(Game.Data.Girls) is Dictionary<int, GirlDefinition> dict)
        {
            dict.Remove(removed.id);
        }

        RefreshGirlBrowser();
        if (_girls.Count > 0) SelectGirl(_girls[0]);
        SetStatus($"Removed character [{removedId}] '{removed.girlName}' from session.");
    }

    private GirlBodySubDefinition CloneBodyDefinition(GirlBodySubDefinition srcBody, int sourceId)
    {
        var copy = new GirlBodySubDefinition
        {
            BodyName = srcBody.BodyName,
            Scale = srcBody.Scale,
            SpecialEffectPrefab = srcBody.SpecialEffectPrefab,
            BreathEmitterPos = srcBody.BreathEmitterPos,
            UpsetEmitterPos = srcBody.UpsetEmitterPos,
            BackPos = srcBody.BackPos,
            HeadPos = srcBody.HeadPos,
            PartIndexBody = srcBody.PartIndexBody,
            PartIndexNipples = srcBody.PartIndexNipples,
            PartIndexBlushLight = srcBody.PartIndexBlushLight,
            PartIndexBlushHeavy = srcBody.PartIndexBlushHeavy,
            PartIndexBlink = srcBody.PartIndexBlink,
            PartIndexMouthNeutral = srcBody.PartIndexMouthNeutral,
            PartIndexesPhonemes = srcBody.PartIndexesPhonemes != null ? new List<int>(srcBody.PartIndexesPhonemes) : new List<int>(),
            PartIndexesPhonemesTeeth = srcBody.PartIndexesPhonemesTeeth != null ? new List<int>(srcBody.PartIndexesPhonemesTeeth) : new List<int>(),
            DefaultExpressionIndex = srcBody.DefaultExpressionIndex,
            FailureExpressionIndex = srcBody.FailureExpressionIndex,
            DefaultHairstyleIndex = srcBody.DefaultHairstyleIndex,
            DefaultOutfitIndex = srcBody.DefaultOutfitIndex,
            Parts = srcBody.Parts?.Select(ClonePart).ToList() ?? new List<GirlPartSubDefinition>(),
            Outfits = srcBody.Outfits?.Select(CloneOutfit).ToList() ?? new List<GirlOutfitSubDefinition>(),
            Hairstyles = srcBody.Hairstyles?.Select(CloneHairstyle).ToList() ?? new List<GirlHairstyleSubDefinition>(),
            Expressions = srcBody.Expressions?.Select(CloneExpression).ToList() ?? new List<GirlExpressionSubDefinition>(),
            SpecialParts = srcBody.SpecialParts?.Select(CloneSpecialPart).ToList() ?? new List<GirlSpecialPartSubDefinition>(),
            LocationIdToOutfitId = srcBody.LocationIdToOutfitId != null
                ? srcBody.LocationIdToOutfitId.ToDictionary(k => k.Key, v => new GirlStyleInfo { OutfitId = v.Value?.OutfitId, HairstyleId = v.Value?.HairstyleId })
                : new Dictionary<RelativeId, GirlStyleInfo>()
        };

        for (int i = 0; i < copy.Parts.Count; i++)
        {
            if (srcBody.PartLookup.TryGetId(i, out var pid)) _ = copy.PartLookup[pid];
            else _ = copy.PartLookup[new RelativeId(sourceId, _nextCustomIdCounter++)];
        }
        for (int i = 0; i < copy.SpecialParts.Count; i++)
        {
            if (srcBody.SpecialPartLookup.TryGetId(i, out var sid)) _ = copy.SpecialPartLookup[sid];
            else _ = copy.SpecialPartLookup[new RelativeId(sourceId, _nextCustomIdCounter++)];
        }
        return copy;
    }

    private void CloneSelectedBody()
    {
        if (_selectedGirl == null || _selectedBody == null) return;
        var bodies = _selectedGirl.GetExpansion()?.Bodies;
        if (bodies == null) return;

        var sourceId = ModMetadataManager.GetActiveSourceId();
        RelativeId newId;
        do
        {
            newId = new RelativeId(sourceId, _nextCustomIdCounter++);
        } while (bodies.ContainsKey(newId));

        var clone = new GirlBodySubDefinition
        {
            BodyName = string.IsNullOrWhiteSpace(_selectedBody.BodyName) ? $"Custom {newId.LocalId}" : $"{_selectedBody.BodyName} (Copy)",
            Scale = _selectedBody.Scale,
            SpecialEffectPrefab = _selectedBody.SpecialEffectPrefab,
            BreathEmitterPos = _selectedBody.BreathEmitterPos,
            UpsetEmitterPos = _selectedBody.UpsetEmitterPos,
            BackPos = _selectedBody.BackPos,
            HeadPos = _selectedBody.HeadPos,
            PartIndexBody = _selectedBody.PartIndexBody,
            PartIndexNipples = _selectedBody.PartIndexNipples,
            PartIndexBlushLight = _selectedBody.PartIndexBlushLight,
            PartIndexBlushHeavy = _selectedBody.PartIndexBlushHeavy,
            PartIndexBlink = _selectedBody.PartIndexBlink,
            PartIndexMouthNeutral = _selectedBody.PartIndexMouthNeutral,
            PartIndexesPhonemes = _selectedBody.PartIndexesPhonemes != null ? new List<int>(_selectedBody.PartIndexesPhonemes) : new List<int>(),
            PartIndexesPhonemesTeeth = _selectedBody.PartIndexesPhonemesTeeth != null ? new List<int>(_selectedBody.PartIndexesPhonemesTeeth) : new List<int>(),
            DefaultExpressionIndex = _selectedBody.DefaultExpressionIndex,
            FailureExpressionIndex = _selectedBody.FailureExpressionIndex,
            DefaultHairstyleIndex = _selectedBody.DefaultHairstyleIndex,
            DefaultOutfitIndex = _selectedBody.DefaultOutfitIndex,
            Parts = _selectedBody.Parts?.Select(ClonePart).ToList() ?? new List<GirlPartSubDefinition>(),
            Outfits = _selectedBody.Outfits?.Select(CloneOutfit).ToList() ?? new List<GirlOutfitSubDefinition>(),
            Hairstyles = _selectedBody.Hairstyles?.Select(CloneHairstyle).ToList() ?? new List<GirlHairstyleSubDefinition>(),
            Expressions = _selectedBody.Expressions?.Select(CloneExpression).ToList() ?? new List<GirlExpressionSubDefinition>(),
            SpecialParts = _selectedBody.SpecialParts?.Select(CloneSpecialPart).ToList() ?? new List<GirlSpecialPartSubDefinition>(),
            LocationIdToOutfitId = _selectedBody.LocationIdToOutfitId != null
                ? _selectedBody.LocationIdToOutfitId.ToDictionary(k => k.Key, v => new GirlStyleInfo { OutfitId = v.Value?.OutfitId, HairstyleId = v.Value?.HairstyleId })
                : new Dictionary<RelativeId, GirlStyleInfo>()
        };

        for (int i = 0; i < clone.Parts.Count; i++)
        {
            if (_selectedBody.PartLookup.TryGetId(i, out var pid)) _ = clone.PartLookup[pid];
            else _ = clone.PartLookup[new RelativeId(sourceId, _nextCustomIdCounter++)];
        }
        for (int i = 0; i < clone.SpecialParts.Count; i++)
        {
            if (_selectedBody.SpecialPartLookup.TryGetId(i, out var sid)) _ = clone.SpecialPartLookup[sid];
            else _ = clone.SpecialPartLookup[new RelativeId(sourceId, _nextCustomIdCounter++)];
        }

        bodies[newId] = clone;
        MarkBodyPropsDirty(clone);
        BuildBodyEntries(_selectedGirl);
        var added = _bodies.FirstOrDefault(b => b.Body == clone);
        if (added != null) SelectBody(added);
        SetStatus($"Cloned body to [{newId}] '{clone.BodyName}'.");
    }

    private void DeleteSelectedBody()
    {
        if (_selectedGirl == null || _selectedBody == null) return;
        var bodies = _selectedGirl.GetExpansion()?.Bodies;
        if (bodies == null || bodies.Count <= 1)
        {
            SetStatus("Cannot delete the only body on a character.");
            return;
        }

        bodies.Remove(_selectedBodyId);
        BuildBodyEntries(_selectedGirl);
        if (_bodies.Count > 0) SelectBody(_bodies[0]);
        SetStatus($"Removed body [{_selectedBodyId}] from session.");
    }

    private static GirlPartSubDefinition ClonePart(GirlPartSubDefinition p) => p == null ? null : new GirlPartSubDefinition
    {
        partType = p.partType, partName = p.partName, sprite = p.sprite,
        x = p.x, y = p.y, mirroredPartIndex = p.mirroredPartIndex, altPartIndex = p.altPartIndex
    };

    private static GirlOutfitSubDefinition CloneOutfit(GirlOutfitSubDefinition o)
    {
        if (o == null) return null;
        var copy = new GirlOutfitSubDefinition
        {
            outfitName = o.outfitName, partIndexOutfit = o.partIndexOutfit,
            pairHairstyleIndex = o.pairHairstyleIndex, tightlyPaired = o.tightlyPaired, hideNipples = o.hideNipples
        };
        var srcExp = o.GetExpansion();
        var dstExp = copy.GetExpansion();
        dstExp.IsNSFW = srcExp.IsNSFW;
        dstExp.IsCodeUnlocked = srcExp.IsCodeUnlocked;
        dstExp.IsPurchased = srcExp.IsPurchased;
        dstExp.HideSpecial = srcExp.HideSpecial;
        return copy;
    }

    private static GirlHairstyleSubDefinition CloneHairstyle(GirlHairstyleSubDefinition h)
    {
        if (h == null) return null;
        var copy = new GirlHairstyleSubDefinition
        {
            hairstyleName = h.hairstyleName, partIndexFronthair = h.partIndexFronthair, partIndexBackhair = h.partIndexBackhair,
            pairOutfitIndex = h.pairOutfitIndex, tightlyPaired = h.tightlyPaired, hideSpecials = h.hideSpecials
        };
        var srcExp = h.GetExpansion();
        var dstExp = copy.GetExpansion();
        dstExp.IsNSFW = srcExp.IsNSFW;
        dstExp.IsCodeUnlocked = srcExp.IsCodeUnlocked;
        dstExp.IsPurchased = srcExp.IsPurchased;
        dstExp.HideSpecial = srcExp.HideSpecial;
        return copy;
    }

    private static GirlExpressionSubDefinition CloneExpression(GirlExpressionSubDefinition e) => e == null ? null : new GirlExpressionSubDefinition
    {
        expressionType = e.expressionType, partIndexEyes = e.partIndexEyes, partIndexEyesGlow = e.partIndexEyesGlow,
        partIndexEyebrows = e.partIndexEyebrows, partIndexMouthClosed = e.partIndexMouthClosed, partIndexMouthOpen = e.partIndexMouthOpen,
        eyesClosed = e.eyesClosed, mouthOpen = e.mouthOpen
    };

    private static GirlSpecialPartSubDefinition CloneSpecialPart(GirlSpecialPartSubDefinition sp)
    {
        if (sp == null) return null;
        var copy = new GirlSpecialPartSubDefinition
        {
            specialPartName = sp.specialPartName, partIndexSpecial = sp.partIndexSpecial,
            sortingPartType = sp.sortingPartType, animType = sp.animType
        };
        var srcExp = sp.GetExpansion();
        var dstExp = copy.GetExpansion();
        dstExp.RequiredHairstyles = srcExp.RequiredHairstyles != null ? new List<RelativeId>(srcExp.RequiredHairstyles) : new List<RelativeId>();
        dstExp.RequiredOutfits = srcExp.RequiredOutfits != null ? new List<RelativeId>(srcExp.RequiredOutfits) : new List<RelativeId>();
        return copy;
    }

    private static int FirstNonNullIndex<T>(IReadOnlyList<T> list) where T : class
    {
        if (list == null) return -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) return i;
        }
        return -1;
    }

    private static bool IsValidItem<T>(IReadOnlyList<T> list, int idx) where T : class
        => list != null && idx >= 0 && idx < list.Count && list[idx] != null;

    private void EnsureBaselineSnapshot(GirlBodySubDefinition body)
    {
        if (body == null || _baselines.ContainsKey(body)) return;

        var snap = new BodySnapshot
        {
            BodyName = body.BodyName,
            Scale = body.Scale,
            SpecialEffectPrefab = body.SpecialEffectPrefab,
            BreathPos = body.BreathEmitterPos,
            UpsetPos = body.UpsetEmitterPos,
            BackPos = body.BackPos,
            HeadPos = body.HeadPos,
            PartBody = body.PartIndexBody,
            PartNipples = body.PartIndexNipples,
            PartBlushLight = body.PartIndexBlushLight,
            PartBlushHeavy = body.PartIndexBlushHeavy,
            PartBlink = body.PartIndexBlink,
            PartMouthNeutral = body.PartIndexMouthNeutral,
            Phonemes = body.PartIndexesPhonemes != null ? new List<int>(body.PartIndexesPhonemes) : new List<int>(),
            PhonemesTeeth = body.PartIndexesPhonemesTeeth != null ? new List<int>(body.PartIndexesPhonemesTeeth) : new List<int>(),
            DefaultExpr = body.DefaultExpressionIndex,
            FailureExpr = body.FailureExpressionIndex,
            DefaultHair = body.DefaultHairstyleIndex,
            DefaultOutfit = body.DefaultOutfitIndex,
            LocationStyles = body.LocationIdToOutfitId != null
                ? body.LocationIdToOutfitId.ToDictionary(k => k.Key, v => (v.Value?.OutfitId, v.Value?.HairstyleId))
                : new Dictionary<RelativeId, (RelativeId?, RelativeId?)>()
        };

        var parts = body.Parts ?? _selectedGirl?.parts;
        if (parts != null)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (p != null) snap.Parts[i] = (p.partName, p.partType, p.x, p.y, p.mirroredPartIndex, p.altPartIndex);
            }
        }

        var outfits = body.Outfits ?? _selectedGirl?.outfits;
        if (outfits != null)
        {
            for (int i = 0; i < outfits.Count; i++)
            {
                var o = outfits[i];
                if (o == null) continue;
                var exp = o.GetExpansion();
                snap.Outfits[i] = (o.outfitName, o.partIndexOutfit, o.pairHairstyleIndex, o.tightlyPaired, o.hideNipples,
                    exp.IsNSFW, exp.IsCodeUnlocked, exp.IsPurchased, exp.HideSpecial);
            }
        }

        var hairs = body.Hairstyles ?? _selectedGirl?.hairstyles;
        if (hairs != null)
        {
            for (int i = 0; i < hairs.Count; i++)
            {
                var h = hairs[i];
                if (h == null) continue;
                var exp = h.GetExpansion();
                snap.Hairstyles[i] = (h.hairstyleName, h.partIndexFronthair, h.partIndexBackhair, h.pairOutfitIndex, h.tightlyPaired, h.hideSpecials,
                    exp.IsNSFW, exp.IsCodeUnlocked, exp.IsPurchased, exp.HideSpecial);
            }
        }

        var exprs = body.Expressions ?? _selectedGirl?.expressions;
        if (exprs != null)
        {
            for (int i = 0; i < exprs.Count; i++)
            {
                var e = exprs[i];
                if (e != null)
                {
                    snap.Expressions[i] = (e.expressionType, e.partIndexEyes, e.partIndexEyesGlow, e.partIndexEyebrows, e.partIndexMouthClosed, e.partIndexMouthOpen, e.eyesClosed, e.mouthOpen);
                }
            }
        }

        var specials = body.SpecialParts ?? _selectedGirl?.specialParts;
        if (specials != null)
        {
            for (int i = 0; i < specials.Count; i++)
            {
                var sp = specials[i];
                if (sp == null) continue;
                var spExp = sp.GetExpansion();
                snap.Specials[i] = (sp.specialPartName, sp.partIndexSpecial, sp.sortingPartType, sp.animType,
                    spExp.RequiredHairstyles != null ? new List<RelativeId>(spExp.RequiredHairstyles) : new List<RelativeId>(),
                    spExp.RequiredOutfits != null ? new List<RelativeId>(spExp.RequiredOutfits) : new List<RelativeId>());
            }
        }

        _baselines[body] = snap;
    }

    private void ApplyPreviewSpecialEffectSelection()
    {
        if (_dollPreview == null) return;
        if (_previewSpecialEffectMode == 0)
        {
            _dollPreview.SetSpecialEffectOverride(null, false);
        }
        else if (_previewSpecialEffectMode == 1)
        {
            _dollPreview.SetSpecialEffectOverride(null, true);
        }
        else
        {
            var fxIdx = _previewSpecialEffectMode - 2;
            var fx = fxIdx >= 0 && fxIdx < _registeredSpecialEffects.Count ? _registeredSpecialEffects[fxIdx].Prefab : null;
            _dollPreview.SetSpecialEffectOverride(fx, true);
        }
    }

    private void RefreshPreviewControls()
    {
        if (_previewControlsContainer == null) return;
        ClearChildren(_previewControlsContainer);

        if (_dollPreview == null || _selectedGirl == null) return;

        var hairs = _dollPreview.Hairstyles;
        if (hairs != null && hairs.Count > 0)
        {
            var hIdx = Mathf.Clamp(_dollPreview.CurrentHairstyleIndex, 0, hairs.Count - 1);
            var hObj = hairs[hIdx];
            var hName = hObj == null ? "(null)" : (string.IsNullOrWhiteSpace(hObj.hairstyleName) ? $"Hair {hIdx}" : hObj.hairstyleName);
            BuildCycleRow(_previewControlsContainer, "Hair", $"{hIdx}: {hName}",
                () =>
                {
                    var next = (hIdx - 1 + hairs.Count) % hairs.Count;
                    _dollPreview.SetHairstyle(next);
                    if (_activeTab == EditorTab.Hairstyles && hairs[next] != null)
                    {
                        _selectedHairstyleIndex = next;
                        UpdateListSelection();
                        RefreshSelectedInspector();
                    }
                    RefreshPreviewControls();
                },
                () =>
                {
                    var next = (hIdx + 1) % hairs.Count;
                    _dollPreview.SetHairstyle(next);
                    if (_activeTab == EditorTab.Hairstyles && hairs[next] != null)
                    {
                        _selectedHairstyleIndex = next;
                        UpdateListSelection();
                        RefreshSelectedInspector();
                    }
                    RefreshPreviewControls();
                });
        }

        var outfits = _dollPreview.Outfits;
        if (outfits != null && outfits.Count > 0)
        {
            var oIdx = Mathf.Clamp(_dollPreview.CurrentOutfitIndex, 0, outfits.Count - 1);
            var oObj = outfits[oIdx];
            var oName = oObj == null ? "(null)" : (string.IsNullOrWhiteSpace(oObj.outfitName) ? $"Outfit {oIdx}" : oObj.outfitName);
            BuildCycleRow(_previewControlsContainer, "Outfit", $"{oIdx}: {oName}",
                () =>
                {
                    var next = (oIdx - 1 + outfits.Count) % outfits.Count;
                    _dollPreview.SetOutfit(next);
                    if (_activeTab == EditorTab.Outfits && outfits[next] != null)
                    {
                        _selectedOutfitIndex = next;
                        UpdateListSelection();
                        RefreshSelectedInspector();
                    }
                    RefreshPreviewControls();
                },
                () =>
                {
                    var next = (oIdx + 1) % outfits.Count;
                    _dollPreview.SetOutfit(next);
                    if (_activeTab == EditorTab.Outfits && outfits[next] != null)
                    {
                        _selectedOutfitIndex = next;
                        UpdateListSelection();
                        RefreshSelectedInspector();
                    }
                    RefreshPreviewControls();
                });
        }

        var exprs = _dollPreview.Expressions;
        if (exprs != null && exprs.Count > 0)
        {
            var row = UiFactory.CreateLabeledRow(_previewControlsContainer, "Expr:", 52f);
            row.AddComponent<LayoutElement>().preferredHeight = 24f;
            var names = exprs.Select((e, i) => e != null
                ? $"{i}: {e.expressionType}{(e.eyesClosed ? " (Closed)" : "")}"
                : $"{i}: (null)").ToList();
            var initIdx = Mathf.Clamp(_selectedExpressionIndex, 0, names.Count - 1);
            var dd = UiFactory.CreateDropdown("ExprDd", row.transform, names, initIdx, idx =>
            {
                _dollPreview.SetExpression(idx, false, applyExpressionMouth: true);
                if (_activeTab == EditorTab.Expressions && idx < exprs.Count && exprs[idx] != null)
                {
                    _selectedExpressionIndex = idx;
                    UpdateListSelection();
                    RefreshSelectedInspector();
                }
            }, 24f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        // Special Effect preview selector (all registered Hp2BaseMod special effects on any character)
        var fxRow = UiFactory.CreateLabeledRow(_previewControlsContainer, "FX:", 52f);
        fxRow.AddComponent<LayoutElement>().preferredHeight = 24f;
        var fxNames = new List<string> { "(Body/Girl Default)", "(None)" };
        foreach (var fx in _registeredSpecialEffects) fxNames.Add(fx.Label);
        var fxDd = UiFactory.CreateDropdown("FxPreviewDd", fxRow.transform, fxNames,
            Mathf.Clamp(_previewSpecialEffectMode, 0, fxNames.Count - 1), idx =>
            {
                _previewSpecialEffectMode = idx;
                ApplyPreviewSpecialEffectSelection();
            }, 24f);
        fxDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var toggleRow1 = new GameObject("ToggleRow1", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        toggleRow1.transform.SetParent(_previewControlsContainer, false);
        toggleRow1.AddComponent<LayoutElement>().preferredHeight = 24f;
        var tHlg1 = toggleRow1.GetComponent<HorizontalLayoutGroup>();
        tHlg1.spacing = 8;
        tHlg1.childControlWidth = true;
        tHlg1.childControlHeight = true;
        tHlg1.childForceExpandWidth = true;

        UiFactory.CreateToggle("Mirrored", toggleRow1.transform, "Mirrored", _dollPreview.Mirrored, v =>
        {
            _dollPreview.SetMirrored(v);
        }).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateToggle("EyesGlowing", toggleRow1.transform, "Eyes Glowing", _dollPreview.EyesGlowing, v =>
        {
            _dollPreview.SetEyesGlowing(v);
        }).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var toggleRow2 = new GameObject("ToggleRow2", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        toggleRow2.transform.SetParent(_previewControlsContainer, false);
        toggleRow2.AddComponent<LayoutElement>().preferredHeight = 24f;
        var tHlg2 = toggleRow2.GetComponent<HorizontalLayoutGroup>();
        tHlg2.spacing = 8;
        tHlg2.childControlWidth = true;
        tHlg2.childControlHeight = true;
        tHlg2.childForceExpandWidth = true;

        UiFactory.CreateToggle("GameScale", toggleRow2.transform, "Normal Scale (1:1)", _dollPreview.UseGameScale, v =>
        {
            _dollPreview.SetUseGameScale(v);
        }).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateToggle("AutoPreview", toggleRow2.transform, "Preview Part", _autoPreviewSelectedPart, v =>
        {
            _autoPreviewSelectedPart = v;
            if (v && _activeTab == EditorTab.Parts && _selectedPartIndex >= 0) _dollPreview.PreviewPart(_selectedPartIndex);
            else _dollPreview.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
        }).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static void BuildCycleRow(Transform parent, string label, string valueLabel, Action onPrev, Action onNext)
    {
        var row = UiFactory.CreateLabeledRow(parent, label + ":", 52f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        UiFactory.CreateButton("Prev", row.transform, "<", onPrev, UiFactory.BgButton, 12, 26f, 24f);
        var txt = UiFactory.CreateText("Val", row.transform, valueLabel, 12, TextAnchor.MiddleCenter, UiFactory.TextPrimary);
        txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Next", row.transform, ">", onNext, UiFactory.BgButton, 12, 26f, 24f);
    }

    private IReadOnlyList<GirlPartSubDefinition> ActiveParts =>
        _selectedBody?.Parts != null && _selectedBody.Parts.Count > 0 ? _selectedBody.Parts : _selectedGirl?.parts;

    private IReadOnlyList<GirlOutfitSubDefinition> ActiveOutfits =>
        _selectedBody?.Outfits != null && _selectedBody.Outfits.Count > 0 ? _selectedBody.Outfits : _selectedGirl?.outfits;

    private IReadOnlyList<GirlHairstyleSubDefinition> ActiveHairstyles =>
        _selectedBody?.Hairstyles != null && _selectedBody.Hairstyles.Count > 0 ? _selectedBody.Hairstyles : _selectedGirl?.hairstyles;

    private IReadOnlyList<GirlExpressionSubDefinition> ActiveExpressions =>
        _selectedBody?.Expressions != null && _selectedBody.Expressions.Count > 0 ? _selectedBody.Expressions : _selectedGirl?.expressions;

    private IReadOnlyList<GirlSpecialPartSubDefinition> ActiveSpecialParts =>
        _selectedBody?.SpecialParts != null && _selectedBody.SpecialParts.Count > 0 ? _selectedBody.SpecialParts : _selectedGirl?.specialParts;

    private void AddNewItemForActiveTab()
    {
        if (_selectedBody == null || _selectedGirl == null) return;
        var girlExp = _selectedGirl.GetExpansion();
        var srcId = ModMetadataManager.GetActiveSourceId();

        switch (_activeTab)
        {
            case EditorTab.Outfits:
            {
                _selectedBody.Outfits ??= new List<GirlOutfitSubDefinition>();
                var idx = _selectedBody.Outfits.Count;
                var o = new GirlOutfitSubDefinition { outfitName = $"Outfit {idx}" };
                _selectedBody.Outfits.Add(o);
                EnsureLookupMapping(girlExp?.OutfitLookup, new RelativeId(srcId, _nextCustomIdCounter++), idx, srcId);
                MarkOutfitDirty(_selectedBody, idx, o);
                RefreshItemList();
                SelectOutfit(idx);
                break;
            }
            case EditorTab.Hairstyles:
            {
                _selectedBody.Hairstyles ??= new List<GirlHairstyleSubDefinition>();
                var idx = _selectedBody.Hairstyles.Count;
                var h = new GirlHairstyleSubDefinition { hairstyleName = $"Hair {idx}" };
                _selectedBody.Hairstyles.Add(h);
                EnsureLookupMapping(girlExp?.HairstyleLookup, new RelativeId(srcId, _nextCustomIdCounter++), idx, srcId);
                MarkHairstyleDirty(_selectedBody, idx, h);
                RefreshItemList();
                SelectHairstyle(idx);
                break;
            }
            case EditorTab.Expressions:
            {
                _selectedBody.Expressions ??= new List<GirlExpressionSubDefinition>();
                var idx = _selectedBody.Expressions.Count;
                var e = new GirlExpressionSubDefinition();
                _selectedBody.Expressions.Add(e);
                EnsureLookupMapping(girlExp?.ExpressionLookup, new RelativeId(srcId, _nextCustomIdCounter++), idx, srcId);
                MarkExpressionDirty(_selectedBody, idx, e);
                RefreshItemList();
                SelectExpression(idx);
                break;
            }
            case EditorTab.Specials:
            {
                _selectedBody.SpecialParts ??= new List<GirlSpecialPartSubDefinition>();
                var idx = _selectedBody.SpecialParts.Count;
                var sp = new GirlSpecialPartSubDefinition { specialPartName = $"Special {idx}" };
                _selectedBody.SpecialParts.Add(sp);
                EnsureLookupMapping(_selectedBody.SpecialPartLookup, new RelativeId(srcId, _nextCustomIdCounter++), idx, srcId);
                MarkSpecialDirty(_selectedBody, idx, sp);
                RefreshItemList();
                SelectSpecial(idx);
                break;
            }
        }
    }

    private void RefreshItemList()
    {
        if (_itemListContent == null) return;
        ClearChildren(_itemListContent);
        _listRows.Clear();

        var q = string.IsNullOrWhiteSpace(_itemSearch) ? null : _itemSearch.Trim();

        switch (_activeTab)
        {
            case EditorTab.Parts:
            {
                var parts = ActiveParts;
                if (parts == null) return;
                var typeFilter = (_selectedTypeFilterIdx >= 0 && _selectedTypeFilterIdx < _typeFilterValues.Count)
                    ? _typeFilterValues[_selectedTypeFilterIdx]
                    : null;

                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    if (part == null) continue;
                    if (typeFilter.HasValue && part.partType != typeFilter.Value) continue;
                    if (q != null && !MatchesFilter(i, part.partName, part.partType.ToString(), q)) continue;
                    AddListRow(i, FormatPartRowLabel(i, part), i == _selectedPartIndex, SelectPart);
                }
                break;
            }
            case EditorTab.Outfits:
            {
                var outfits = ActiveOutfits;
                if (outfits == null) return;
                for (int i = 0; i < outfits.Count; i++)
                {
                    var o = outfits[i];
                    if (o == null) continue;
                    if (q != null && !MatchesFilter(i, o.outfitName, null, q)) continue;
                    AddListRow(i, FormatOutfitRowLabel(i, o), i == _selectedOutfitIndex, SelectOutfit);
                }
                break;
            }
            case EditorTab.Hairstyles:
            {
                var hairs = ActiveHairstyles;
                if (hairs == null) return;
                for (int i = 0; i < hairs.Count; i++)
                {
                    var h = hairs[i];
                    if (h == null) continue;
                    if (q != null && !MatchesFilter(i, h.hairstyleName, null, q)) continue;
                    AddListRow(i, FormatHairstyleRowLabel(i, h), i == _selectedHairstyleIndex, SelectHairstyle);
                }
                break;
            }
            case EditorTab.Expressions:
            {
                var exprs = ActiveExpressions;
                if (exprs == null) return;
                for (int i = 0; i < exprs.Count; i++)
                {
                    var e = exprs[i];
                    if (e == null) continue;
                    if (q != null && !MatchesFilter(i, e.expressionType.ToString(), null, q)) continue;
                    AddListRow(i, FormatExpressionRowLabel(i, e), i == _selectedExpressionIndex, SelectExpression);
                }
                break;
            }
            case EditorTab.Specials:
            {
                var specials = ActiveSpecialParts;
                if (specials == null) return;
                for (int i = 0; i < specials.Count; i++)
                {
                    var sp = specials[i];
                    if (sp == null) continue;
                    if (q != null && !MatchesFilter(i, sp.specialPartName, sp.sortingPartType.ToString(), q)) continue;
                    AddListRow(i, FormatSpecialRowLabel(i, sp), i == _selectedSpecialIndex, SelectSpecial);
                }
                break;
            }
        }
    }

    private void AddListRow(int index, string text, bool selected, Action<int> onClick)
    {
        var captured = index;
        var btn = UiFactory.CreateButton($"Item_{_activeTab}_{index}", _itemListContent, text, () => onClick(captured),
            selected ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, null, 24f);
        var lbl = btn.GetComponentInChildren<Text>();
        lbl.alignment = TextAnchor.MiddleLeft;
        _listRows.Add(new ListRowRef { Index = index, Bg = btn.GetComponent<Image>(), Label = lbl });
    }

    private static bool MatchesFilter(int idx, string primary, string secondary, string query)
    {
        if (idx.ToString(CultureInfo.InvariantCulture).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(primary) && primary.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(secondary) && secondary.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    private void UpdateListSelection()
    {
        var activeIdx = _activeTab switch
        {
            EditorTab.Parts => _selectedPartIndex,
            EditorTab.Outfits => _selectedOutfitIndex,
            EditorTab.Hairstyles => _selectedHairstyleIndex,
            EditorTab.Expressions => _selectedExpressionIndex,
            EditorTab.Specials => _selectedSpecialIndex,
            _ => -1
        };

        for (int i = 0; i < _listRows.Count; i++)
        {
            var r = _listRows[i];
            if (r?.Bg != null) r.Bg.color = r.Index == activeIdx ? UiFactory.BgRowSelected : UiFactory.BgRow;
        }
    }

    private void UpdateListRowLabel(int idx, string newLabel)
    {
        for (int i = 0; i < _listRows.Count; i++)
        {
            if (_listRows[i].Index == idx && _listRows[i].Label != null)
            {
                _listRows[i].Label.text = newLabel;
                break;
            }
        }
    }

    private void SelectPart(int idx)
    {
        _selectedPartIndex = idx;
        UpdateListSelection();
        if (_autoPreviewSelectedPart && idx >= 0) _dollPreview?.PreviewPart(idx);
        RefreshSelectedInspector();
    }

    private void SelectOutfit(int idx)
    {
        _selectedOutfitIndex = idx;
        UpdateListSelection();
        _dollPreview?.SetOutfit(idx);
        RefreshPreviewControls();
        RefreshSelectedInspector();
    }

    private void SelectHairstyle(int idx)
    {
        _selectedHairstyleIndex = idx;
        UpdateListSelection();
        _dollPreview?.SetHairstyle(idx);
        RefreshPreviewControls();
        RefreshSelectedInspector();
    }

    private void SelectExpression(int idx)
    {
        _selectedExpressionIndex = idx;
        UpdateListSelection();
        _dollPreview?.SetExpression(idx, false, applyExpressionMouth: true);
        RefreshPreviewControls();
        RefreshSelectedInspector();
    }

    private void SelectSpecial(int idx)
    {
        _selectedSpecialIndex = idx;
        UpdateListSelection();
        if (IsValidItem(ActiveSpecialParts, idx))
        {
            var spPartIdx = ActiveSpecialParts[idx].partIndexSpecial;
            if (spPartIdx >= 0) _dollPreview?.PreviewPart(spPartIdx);
        }
        RefreshSelectedInspector();
    }

    private void RefreshSelectedInspector()
    {
        _questionLineEditor?.Unbind();
        _offsetXInput = null;
        _offsetYInput = null;
        if (_inspectorContent == null) return;
        ClearChildren(_inspectorContent);

        switch (_activeTab)
        {
            case EditorTab.Character:
                BuildCharacterInspector();
                break;
            case EditorTab.Body:
                BuildBodyInspector();
                break;
            case EditorTab.Questions:
                BuildQuestionsInspector();
                break;
            case EditorTab.Parts:
                BuildPartInspector();
                break;
            case EditorTab.Outfits:
                BuildOutfitInspector();
                break;
            case EditorTab.Hairstyles:
                BuildHairstyleInspector();
                break;
            case EditorTab.Expressions:
                BuildExpressionInspector();
                break;
            case EditorTab.Specials:
                BuildSpecialPartInspector();
                break;
        }
    }

    private void BuildCharacterInspector()
    {
        if (_selectedGirl == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "No character selected.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var g = _selectedGirl;
        var gExp = g.GetExpansion();

        // Read-only ID
        var idRow = UiFactory.CreateLabeledRow(_inspectorContent, "ID (Read-Only):", 132f);
        UiFactory.CreateText("IdVal", idRow.transform, $"{_selectedGirlId} (Runtime #{g.id})", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildStringField("Girl Name:", g.girlName, v => { g.girlName = v; MarkCharacterDirty(); RefreshGirlBrowser(); });
        BuildStringField("Nickname:", g.girlNickName, v => { g.girlNickName = v; MarkCharacterDirty(); });
        BuildIntField("Age:", g.girlAge, v => { g.girlAge = v; MarkCharacterDirty(); });

        BuildTogglePairRow(
            ("Special Character", g.specialCharacter, v => { g.specialCharacter = v; MarkCharacterDirty(); }),
            ("Boss Character", g.bossCharacter, v => { g.bossCharacter = v; MarkCharacterDirty(); }));

        BuildFloatField("Voice Volume:", g.voiceVolume, v => { g.voiceVolume = v; MarkCharacterDirty(); });
        BuildFloatField("Sex Voice Volume:", g.sexVoiceVolume, v => { g.sexVoiceVolume = v; MarkCharacterDirty(); });

        // Hp2BaseMod Expansion Registrations
        UiFactory.CreateText("ExpRegHdr", _inspectorContent, "Hp2BaseMod Expansion Registrations", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        // Talk Handler
        if (_registeredTalkHandlers.Count > 0 && gExp != null)
        {
            var thRow = UiFactory.CreateLabeledRow(_inspectorContent, "Talk Handler:", 132f);
            thRow.AddComponent<LayoutElement>().preferredHeight = 24f;
            var curType = gExp.TalkHandler?.GetType();
            var curIdx = _registeredTalkHandlers.FindIndex(c => c.HandlerType == curType);
            if (curIdx < 0) curIdx = 0;
            var dd = UiFactory.CreateDropdown("TalkHandlerDd", thRow.transform,
                _registeredTalkHandlers.Select(c => c.Label).ToList(), curIdx, idx =>
                {
                    var chosen = _registeredTalkHandlers[idx];
                    if (chosen.HandlerType != null && Activator.CreateInstance(chosen.HandlerType) is IGirlTalkHandler inst)
                    {
                        gExp.TalkHandler = inst;
                        MarkCharacterDirty();
                    }
                }, 24f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        // Fav & Least Fav Affection
        if (_registeredAffections.Count > 0 && gExp != null)
        {
            BuildAffectionDropdownRow("Fav Affection:", gExp.FavAffection, aff =>
            {
                gExp.FavAffection = aff;
                if (Enum.TryParse<PuzzleAffectionType>(aff?.Name, true, out var e)) g.favoriteAffectionType = e;
                MarkCharacterDirty();
            });

            BuildAffectionDropdownRow("Least Fav Affection:", gExp.LeastFavAffection, aff =>
            {
                gExp.LeastFavAffection = aff;
                if (Enum.TryParse<PuzzleAffectionType>(aff?.Name, true, out var e)) g.leastFavoriteAffectionType = e;
                MarkCharacterDirty();
            });
        }

        // Default Special Effect on GirlDefinition
        BuildSpecialEffectDropdownRow("Default Special FX:", g.specialEffectPrefab, fx =>
        {
            g.specialEffectPrefab = fx;
            MarkCharacterDirty();
            _dollPreview?.RefreshSpecialEffect();
        });

        // Style & Food Settings
        UiFactory.CreateText("PrefHdr", _inspectorContent, "Food & Style Unlock", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        g.badFoodTypes ??= new List<ItemFoodType>();
        var firstBadFood = g.badFoodTypes.Count > 0 ? g.badFoodTypes[0] : default;
        BuildEnumField("Disliked Food:", typeof(ItemFoodType), firstBadFood, v =>
        {
            if (g.badFoodTypes.Count == 0) g.badFoodTypes.Add((ItemFoodType)v);
            else g.badFoodTypes[0] = (ItemFoodType)v;
            MarkCharacterDirty();
        });

        UiFactory.CreateToggle("HasAltStyles", _inspectorContent, "Has Alt Styles", g.hasAltStyles, v =>
        {
            g.hasAltStyles = v;
            MarkCharacterDirty();
            _dollPreview?.SetGirl(g, bodyOverride: _selectedBody);
        });
        BuildStringField("Alt Styles Flag:", g.altStylesFlagName, v => { g.altStylesFlagName = v; MarkCharacterDirty(); });

        BuildCodePickerRow("Alt Styles Code:", g.altStylesCodeDefinition, c => { g.altStylesCodeDefinition = c; MarkCharacterDirty(); });
        BuildCodePickerRow("Unlock Style Code:", g.unlockStyleCodeDefinition, c => { g.unlockStyleCodeDefinition = c; MarkCharacterDirty(); });

        // Definition lists (Baggage Items, Unique Items, Shoes Items)
        UiFactory.CreateText("ColHdr", _inspectorContent, "Girl Collections", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        BuildItemListSection("Baggage Items", g.baggageItemDefs ??= new List<ItemDefinition>());
        BuildItemListSection("Unique Items", g.uniqueItemDefs ??= new List<ItemDefinition>());
        BuildItemListSection("Shoes Items", g.shoesItemDefs ??= new List<ItemDefinition>());
    }

    private void OpenQuestionLineEditor(string title, DialogLine line)
    {
        if (line == null) return;
        _activeEditedDialogLine = line;
        _activeEditedDialogLineTitle = title;
        RefreshSelectedInspector();
    }

    private void CloseQuestionLineEditor()
    {
        _questionLineEditor?.Unbind();
        _questionLineEditor = null;
        _activeEditedDialogLine = null;
        _activeEditedDialogLineTitle = null;
        _dollPreview?.SetSpeechText(string.Empty);
        _dollPreview?.ResetMouth();
    }

    private static string FormatLinePreview(DialogLine line)
    {
        if (line == null) return "(no line)";
        var txt = line.dialogText;
        var preview = !string.IsNullOrWhiteSpace(txt)
            ? (txt.Length > 48 ? txt.Substring(0, 48) + "..." : txt)
            : "(empty text)";
        var aud = line.audioClip != null ? $" [{line.audioClip.name}]" : " [no audio]";
        return $"{preview}{aud}";
    }

    private void BuildLineEditRow(string label, DialogLine line, string editorTitle)
    {
        var row = UiFactory.CreatePanel($"LineRow_{label}", _inspectorContent, UiFactory.BgRow);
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

        UiFactory.CreateText("Lbl", row.transform, label, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 115f;
        UiFactory.CreateText("Preview", row.transform, FormatLinePreview(line), 11, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("EditLineBtn", row.transform, "Edit Line...", () =>
        {
            OpenQuestionLineEditor(editorTitle, line);
        }, UiFactory.BgButtonAccent, 11, 86f, 22f);
    }

    private void BuildQuestionsInspector()
    {
        if (_selectedGirl == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "No character selected.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        if (_activeEditedDialogLine != null)
        {
            var hdr = UiFactory.CreatePanel("LineEditorHeader", _inspectorContent, UiFactory.BgDark);
            var hLe = hdr.AddComponent<LayoutElement>();
            hLe.minHeight = 28f;
            hLe.preferredHeight = 28f;
            hLe.flexibleHeight = 0f;
            var hHlg = hdr.AddComponent<HorizontalLayoutGroup>();
            hHlg.padding = new RectOffset(6, 6, 3, 3);
            hHlg.spacing = 8;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;

            UiFactory.CreateButton("BackToQs", hdr.transform, "← Back", () =>
            {
                CloseQuestionLineEditor();
                RefreshSelectedInspector();
            }, UiFactory.BgButton, 12, 76f, 22f);
            UiFactory.CreateText("LineTitle", hdr.transform, _activeEditedDialogLineTitle ?? "Edit Dialog Line", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _questionLineEditor ??= new DialogLineStepEditorUi { StandaloneMode = true };
            _questionLineEditor.StandaloneMode = true;
            var ctx = new CutsceneEditorContext
            {
                DollPreview = _dollPreview,
                MarkDirty = MarkCharacterDirty
            };
            _questionLineEditor.BuildUi(_inspectorContent, ctx);
            _questionLineEditor.Bind(new CutsceneStepSubDefinition
            {
                stepType = CutsceneStepType.DIALOG_LINE,
                dialogLine = _activeEditedDialogLine
            });
            return;
        }

        var g = _selectedGirl;
        var gExp = g.GetExpansion();
        if (gExp == null) return;

        // 1. Favorite Question Answers (ExpandedGirlDefinition.FavQuestionIdToAnswerId)
        UiFactory.CreateText("FavHdr", _inspectorContent,
            $"Favorite Question Answers ({gExp.FavQuestionIdToAnswerId.Count})",
            14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var allQuestions = Game.Data?.Questions?.GetAll() ?? new List<QuestionDefinition>();
        var allQuestionsById = new Dictionary<RelativeId, QuestionDefinition>();
        foreach (var q in allQuestions)
        {
            if (q != null) allQuestionsById[ModInterface.Data.GetDataId(q)] = q;
        }

        var favRespSet = GetOrCreateGirlDtLineSet(DialogTriggerId.FavQuestionResponse, _selectedGirlId);
        var favEntries = gExp.FavQuestionIdToAnswerId
            .OrderBy(k => k.Key.SourceId)
            .ThenBy(k => k.Key.LocalId)
            .ToList();

        if (favEntries.Count == 0)
        {
            _selectedFavQuestionId = null;
        }
        else if (!_selectedFavQuestionId.HasValue || !gExp.FavQuestionIdToAnswerId.ContainsKey(_selectedFavQuestionId.Value))
        {
            _selectedFavQuestionId = favEntries[0].Key;
        }

        foreach (var kv in favEntries)
        {
            var qId = kv.Key;
            var curAnsId = kv.Value;
            allQuestionsById.TryGetValue(qId, out var qDef);
            var qName = qDef != null && !string.IsNullOrWhiteSpace(qDef.questionName) ? qDef.questionName : $"Question {qId}";
            var isFavSel = _selectedFavQuestionId.HasValue && _selectedFavQuestionId.Value == qId;

            var row = new GameObject($"FavQ_{qId}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_inspectorContent, false);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 24f;
            rLe.preferredHeight = 24f;
            rLe.flexibleHeight = 0f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var selFavBtn = UiFactory.CreateButton("SelFav", row.transform, $"[{qId}] {qName}", () =>
            {
                _selectedFavQuestionId = qId;
                RefreshSelectedInspector();
            }, isFavSel ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, 185f, 24f);
            selFavBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;

            if (qDef != null && qDef.questionAnswers != null && qDef.questionAnswers.Count > 0)
            {
                var qExp = qDef.GetExpansion();
                var ansIds = new List<RelativeId>();
                var ansLabels = new List<string>();
                int selIdx = 0;

                for (int ai = 0; ai < qDef.questionAnswers.Count; ai++)
                {
                    var aId = qExp.AnswerLookup.TryGetId(ai, out var resolved) ? resolved : new RelativeId(-1, ai);
                    ansIds.Add(aId);
                    var ansName = string.IsNullOrWhiteSpace(qDef.questionAnswers[ai]) ? $"(Answer #{ai})" : qDef.questionAnswers[ai];
                    ansLabels.Add($"{ansName} [{aId}]");
                    if (aId == curAnsId) selIdx = ai;
                }

                var dd = UiFactory.CreateDropdown("AnsDd", row.transform, ansLabels, selIdx, pos =>
                {
                    var chosenId = ansIds[pos];
                    gExp.FavQuestionIdToAnswerId[qId] = chosenId;
                    SyncLegacyFavAnswer(g, qId, pos);
                    MarkCharacterDirty();
                }, 24f);
                dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
            else
            {
                UiFactory.CreateText("NoAns", row.transform, $"Answer [{curAnsId}] (Question missing)", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }

            UiFactory.CreateButton("RemFav", row.transform, "-", () =>
            {
                gExp.FavQuestionIdToAnswerId.Remove(qId);
                if (_selectedFavQuestionId.HasValue && _selectedFavQuestionId.Value == qId)
                {
                    _selectedFavQuestionId = null;
                }
                MarkCharacterDirty();
                RefreshSelectedInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        // + Add Favorite Question
        var unusedFavQs = allQuestions
            .Where(q => q != null && !gExp.FavQuestionIdToAnswerId.ContainsKey(ModInterface.Data.GetDataId(q)))
            .ToList();
        if (unusedFavQs.Count > 0)
        {
            var addRow = new GameObject("AddFavQRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            addRow.transform.SetParent(_inspectorContent, false);
            var aLe = addRow.AddComponent<LayoutElement>();
            aLe.minHeight = 24f;
            aLe.preferredHeight = 24f;
            aLe.flexibleHeight = 0f;
            var aHlg = addRow.GetComponent<HorizontalLayoutGroup>();
            aHlg.spacing = 4;
            aHlg.childControlWidth = true;
            aHlg.childControlHeight = true;
            aHlg.childForceExpandWidth = false;

            int picked = 0;
            var dd = UiFactory.CreateDropdown("AddFavQDd", addRow.transform,
                unusedFavQs.Select(q => $"[{ModInterface.Data.GetDataId(q)}] {q.questionName}").ToList(), 0, p => picked = p, 24f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("AddFavQBtn", addRow.transform, "+ Add Fav", () =>
            {
                if (picked >= 0 && picked < unusedFavQs.Count)
                {
                    var qDef = unusedFavQs[picked];
                    var qId = ModInterface.Data.GetDataId(qDef);
                    var firstAnsId = qDef.GetExpansion().AnswerLookup.TryGetId(0, out var aId) ? aId : new RelativeId(-1, 0);
                    gExp.FavQuestionIdToAnswerId[qId] = firstAnsId;
                    SyncLegacyFavAnswer(g, qId, 0);
                    _selectedFavQuestionId = qId;
                    MarkCharacterDirty();
                    RefreshSelectedInspector();
                }
            }, UiFactory.BgButtonAccent, 11, 86f, 24f);
        }

        // Selected Favorite Question response line
        if (_selectedFavQuestionId.HasValue && gExp.FavQuestionIdToAnswerId.ContainsKey(_selectedFavQuestionId.Value) && favRespSet != null)
        {
            var selFavId = _selectedFavQuestionId.Value;
            allQuestionsById.TryGetValue(selFavId, out var selFavDef);
            var selFavName = selFavDef != null && !string.IsNullOrWhiteSpace(selFavDef.questionName) ? selFavDef.questionName : $"Question {selFavId}";
            var respIdx = ExpandedQuestionDefinition.DialogTriggerIndexes[selFavId];
            favRespSet.dialogLines ??= new List<DialogLine>();
            while (favRespSet.dialogLines.Count <= respIdx) favRespSet.dialogLines.Add(new DialogLine());
            var respLine = favRespSet.dialogLines[respIdx] ??= new DialogLine();

            UiFactory.CreateText("SelFavHdr", _inspectorContent,
                $"Selected Favorite Question [{selFavId}] {selFavName}",
                13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
            BuildLineEditRow("Response Line:", respLine, $"Fav Question [{selFavId}] {selFavName} — Response Line");
        }

        // 2. Her Questions List Editor (Selected by ID)
        g.herQuestions ??= new List<GirlQuestionSubDefinition>();
        UiFactory.CreateText("HerQHdr", _inspectorContent,
            $"Her Questions ({g.herQuestions.Count})",
            14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        DialogTriggerLineSet herQuestionSet = null;
        try
        {
            var dt = ModInterface.GameData?.GetDialogTrigger(DialogTriggerId.HerQuestion);
            if (dt != null && dt.GetExpansion().TryGetLineSet(dt, _selectedGirlId, out var set))
            {
                herQuestionSet = set;
            }
        }
        catch { }

        var srcId = ModMetadataManager.GetActiveSourceId();
        for (int i = 0; i < g.herQuestions.Count; i++)
        {
            EnsureLookupMapping(gExp.HerQuestionIdToIndex, new RelativeId(srcId, _nextCustomIdCounter++), i, srcId);
        }

        if (_selectedHerQuestionIndex >= g.herQuestions.Count) _selectedHerQuestionIndex = g.herQuestions.Count - 1;
        if (_selectedHerQuestionIndex < 0 && g.herQuestions.Count > 0) _selectedHerQuestionIndex = 0;

        for (int i = 0; i < g.herQuestions.Count; i++)
        {
            var qIdx = i;
            var hq = g.herQuestions[qIdx];
            var hqId = gExp.HerQuestionIdToIndex.TryGetId(qIdx, out var resolvedHqId) ? resolvedHqId : new RelativeId(-1, qIdx);
            var prompt = herQuestionSet?.dialogLines != null && qIdx < herQuestionSet.dialogLines.Count
                ? herQuestionSet.dialogLines[qIdx]?.dialogText
                : null;
            var previewText = !string.IsNullOrWhiteSpace(prompt)
                ? (prompt.Length > 42 ? prompt.Substring(0, 42) + "..." : prompt)
                : $"{hq?.answers?.Count ?? 0} answer(s)";

            var row = new GameObject($"HerQRow_{qIdx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_inspectorContent, false);
            var rLe = row.AddComponent<LayoutElement>();
            rLe.minHeight = 24f;
            rLe.preferredHeight = 24f;
            rLe.flexibleHeight = 0f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var selBtn = UiFactory.CreateButton("Sel", row.transform,
                $"[{hqId}] #{qIdx}: {previewText}", () =>
                {
                    _selectedHerQuestionIndex = qIdx;
                    RefreshSelectedInspector();
                },
                qIdx == _selectedHerQuestionIndex ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, null, 24f);
            selBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            selBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;

            UiFactory.CreateButton("Del", row.transform, "-", () =>
            {
                g.herQuestions.RemoveAt(qIdx);
                if (herQuestionSet?.dialogLines != null && qIdx < herQuestionSet.dialogLines.Count)
                {
                    herQuestionSet.dialogLines.RemoveAt(qIdx);
                }
                if (_selectedHerQuestionIndex >= g.herQuestions.Count) _selectedHerQuestionIndex = g.herQuestions.Count - 1;
                MarkCharacterDirty();
                RefreshSelectedInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        UiFactory.CreateButton("AddHerQ", _inspectorContent, "+ Add Her Question", () =>
        {
            var newIdx = g.herQuestions.Count;
            var newId = new RelativeId(srcId, _nextCustomIdCounter++);
            EnsureLookupMapping(gExp.HerQuestionIdToIndex, newId, newIdx, srcId);
            g.herQuestions.Add(new GirlQuestionSubDefinition
            {
                answers = new List<GirlQuestionAnswerSubDefinition>
                {
                    new() { answerText = "Correct Answer", responseIndex = -1 }
                }
            });
            if (herQuestionSet != null)
            {
                herQuestionSet.dialogLines ??= new List<DialogLine>();
                while (herQuestionSet.dialogLines.Count <= newIdx) herQuestionSet.dialogLines.Add(new DialogLine());
            }
            _selectedHerQuestionIndex = newIdx;
            MarkCharacterDirty();
            RefreshSelectedInspector();
        }, UiFactory.BgButtonAccent, 12, 150f, 24f);

        // Selected Her Question Details
        if (_selectedHerQuestionIndex >= 0 && _selectedHerQuestionIndex < g.herQuestions.Count && g.herQuestions[_selectedHerQuestionIndex] != null)
        {
            var selQ = g.herQuestions[_selectedHerQuestionIndex];
            selQ.answers ??= new List<GirlQuestionAnswerSubDefinition>();
            var selHqId = gExp.HerQuestionIdToIndex.TryGetId(_selectedHerQuestionIndex, out var rId)
                ? rId
                : new RelativeId(-1, _selectedHerQuestionIndex);

            UiFactory.CreateText("SelQHdr", _inspectorContent,
                $"Selected Her Question [{selHqId}] (#{_selectedHerQuestionIndex})",
                13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

            if (herQuestionSet != null)
            {
                herQuestionSet.dialogLines ??= new List<DialogLine>();
                while (herQuestionSet.dialogLines.Count <= _selectedHerQuestionIndex)
                {
                    herQuestionSet.dialogLines.Add(new DialogLine());
                }
                var line = herQuestionSet.dialogLines[_selectedHerQuestionIndex] ??= new DialogLine();
                BuildLineEditRow("Prompt Line:", line, $"Her Question [{selHqId}] (#{_selectedHerQuestionIndex}) — Prompt Line");
            }

            var goodRespSet = GetOrCreateGirlDtLineSet(DialogTriggerId.HerQuestionGoodResponse, _selectedGirlId);
            var badRespSet = GetOrCreateGirlDtLineSet(DialogTriggerId.HerQuestionBadResponse, _selectedGirlId);

            var ansMap = gExp.GetQuestionAnswerIndexMap(selHqId);
            for (int ai = 0; ai < selQ.answers.Count; ai++)
            {
                var ansIdx = ai;
                var ans = selQ.answers[ansIdx] ??= new GirlQuestionAnswerSubDefinition();
                var isCorrect = ansIdx == 0;
                var ansHeader = isCorrect
                    ? "Answer #0 (Correct):"
                    : $"Answer #{ansIdx} [{(ansMap.TryGetId(ansIdx, out var aId) ? aId : new RelativeId(-1, ansIdx))}]:";

                var hdrRow = new GameObject($"AnsHdr_{ansIdx}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                hdrRow.transform.SetParent(_inspectorContent, false);
                var ahLe = hdrRow.AddComponent<LayoutElement>();
                ahLe.minHeight = 22f;
                ahLe.preferredHeight = 22f;
                ahLe.flexibleHeight = 0f;
                var ahHlg = hdrRow.GetComponent<HorizontalLayoutGroup>();
                ahHlg.spacing = 4;
                ahHlg.childControlWidth = true;
                ahHlg.childControlHeight = true;
                ahHlg.childForceExpandWidth = false;

                UiFactory.CreateText("Lbl", hdrRow.transform, ansHeader, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                if (!isCorrect)
                {
                    UiFactory.CreateButton("RemAns", hdrRow.transform, "-", () =>
                    {
                        selQ.answers.RemoveAt(ansIdx);
                        MarkCharacterDirty();
                        RefreshSelectedInspector();
                    }, UiFactory.BgButtonDanger, 11, 24f, 20f);
                }

                BuildStringField("Text:", ans.answerText, s => { ans.answerText = s; MarkCharacterDirty(); });
                UiFactory.CreateToggle($"HasAlt_{ansIdx}", _inspectorContent, "Has Female Alt Text", ans.hasAlt, v =>
                {
                    ans.hasAlt = v;
                    MarkCharacterDirty();
                });
                BuildStringField("Alt Text:", ans.answerTextAlt, s => { ans.answerTextAlt = s; MarkCharacterDirty(); });

                if (isCorrect && goodRespSet != null)
                {
                    var gIdx = gExp.HerQuestionGoodResponseIdToDtIndex[selHqId];
                    goodRespSet.dialogLines ??= new List<DialogLine>();
                    while (goodRespSet.dialogLines.Count <= gIdx) goodRespSet.dialogLines.Add(new DialogLine());
                    var goodLine = goodRespSet.dialogLines[gIdx] ??= new DialogLine();
                    BuildLineEditRow("Good Response:", goodLine, $"Her Question [{selHqId}] (#{_selectedHerQuestionIndex}) — Good Response");
                }
                else if (!isCorrect)
                {
                    BuildIntField("Bad Resp Index:", ans.responseIndex, v =>
                    {
                        ans.responseIndex = v;
                        MarkCharacterDirty();
                        RefreshSelectedInspector();
                    });

                    if (badRespSet != null)
                    {
                        badRespSet.dialogLines ??= new List<DialogLine>();
                        if (ans.responseIndex >= 0)
                        {
                            while (badRespSet.dialogLines.Count <= ans.responseIndex) badRespSet.dialogLines.Add(new DialogLine());
                            var badLine = badRespSet.dialogLines[ans.responseIndex] ??= new DialogLine();
                            BuildLineEditRow($"Bad Resp #{ans.responseIndex}:", badLine, $"Her Question [{selHqId}] Answer #{ansIdx} — Bad Response #{ans.responseIndex}");
                        }
                        else
                        {
                            UiFactory.CreateButton($"NewBadResp_{ansIdx}", _inspectorContent, "+ Create Bad Response Line", () =>
                            {
                                ans.responseIndex = badRespSet.dialogLines.Count;
                                var newLine = new DialogLine();
                                badRespSet.dialogLines.Add(newLine);
                                MarkCharacterDirty();
                                OpenQuestionLineEditor($"Her Question [{selHqId}] Answer #{ansIdx} — Bad Response #{ans.responseIndex}", newLine);
                            }, UiFactory.BgButton, 11, 180f, 22f);
                        }
                    }
                }
            }

            UiFactory.CreateButton("AddBadAns", _inspectorContent, "+ Add Incorrect Answer", () =>
            {
                var nextAi = selQ.answers.Count;
                _ = gExp.GetQuestionAnswerIndexMap(selHqId)[new RelativeId(srcId, _nextCustomIdCounter++)];
                selQ.answers.Add(new GirlQuestionAnswerSubDefinition
                {
                    answerText = $"Option {nextAi}",
                    responseIndex = -1
                });
                MarkCharacterDirty();
                RefreshSelectedInspector();
            }, UiFactory.BgButtonAccent, 11, 165f, 24f);
        }

        // 3. Date Greetings by Location (ExpandedGirlDefinition.DateGreetingLocIdToDtIndex)
        var dgSet = GetOrCreateGirlDtLineSet(DialogTriggerId.DateGreeting, _selectedGirlId);
        if (dgSet != null)
        {
            dgSet.dialogLines ??= new List<DialogLine>();
            var dgMap = gExp.DateGreetingLocIdToDtIndex;
            var allLocs = Game.Data?.Locations?.GetAll() ?? new List<LocationDefinition>();
            var locById = new Dictionary<RelativeId, LocationDefinition>();
            foreach (var l in allLocs)
            {
                if (l != null) locById[ModInterface.Data.GetDataId(l)] = l;
            }

            var mappedLocs = dgMap.Ids.OrderBy(k => k.SourceId).ThenBy(k => k.LocalId).ToList();
            UiFactory.CreateText("DgHdr", _inspectorContent,
                $"Date Greetings by Location ({mappedLocs.Count})",
                14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

            foreach (var locId in mappedLocs)
            {
                var idx = dgMap[locId];
                while (dgSet.dialogLines.Count <= idx) dgSet.dialogLines.Add(new DialogLine());
                var line = dgSet.dialogLines[idx] ??= new DialogLine();
                var locName = locById.TryGetValue(locId, out var lDef) && !string.IsNullOrWhiteSpace(lDef.locationName)
                    ? lDef.locationName
                    : $"Location {locId}";
                BuildLineEditRow($"[{locId}] {locName}:", line, $"Date Greeting — {locName} [{locId}]");
            }

            var unmappedLocs = allLocs.Where(l => l != null && !dgMap.TryGetIndex(ModInterface.Data.GetDataId(l), out _)).ToList();
            if (unmappedLocs.Count > 0)
            {
                var addDgRow = new GameObject("AddDgRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                addDgRow.transform.SetParent(_inspectorContent, false);
                var adLe = addDgRow.AddComponent<LayoutElement>();
                adLe.minHeight = 24f;
                adLe.preferredHeight = 24f;
                adLe.flexibleHeight = 0f;
                var adHlg = addDgRow.GetComponent<HorizontalLayoutGroup>();
                adHlg.spacing = 4;
                adHlg.childControlWidth = true;
                adHlg.childControlHeight = true;
                adHlg.childForceExpandWidth = false;

                int pickedLoc = 0;
                var dd = UiFactory.CreateDropdown("AddDgDd", addDgRow.transform,
                    unmappedLocs.Select(l => $"[{ModInterface.Data.GetDataId(l)}] {l.locationName}").ToList(), 0, p => pickedLoc = p, 24f);
                dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("AddDgBtn", addDgRow.transform, "+ Add Greeting", () =>
                {
                    if (pickedLoc >= 0 && pickedLoc < unmappedLocs.Count)
                    {
                        var lDef = unmappedLocs[pickedLoc];
                        var locId = ModInterface.Data.GetDataId(lDef);
                        var newIdx = dgMap[locId];
                        while (dgSet.dialogLines.Count <= newIdx) dgSet.dialogLines.Add(new DialogLine());
                        MarkCharacterDirty();
                        OpenQuestionLineEditor($"Date Greeting — {lDef.locationName} [{locId}]", dgSet.dialogLines[newIdx]);
                    }
                }, UiFactory.BgButtonAccent, 11, 112f, 24f);
            }
        }
    }

    private static DialogTriggerLineSet GetOrCreateGirlDtLineSet(RelativeId dtId, RelativeId girlId)
    {
        try
        {
            var dt = ModInterface.GameData?.GetDialogTrigger(dtId);
            return dt?.GetExpansion()?.GetLineSetOrNew(dt, girlId);
        }
        catch
        {
            return null;
        }
    }

    private static void SyncLegacyFavAnswer(GirlDefinition g, RelativeId questionId, int answerIndex)
    {
        if (g == null || questionId.SourceId != -1 || questionId.LocalId < 1) return;
        g.favAnswers ??= new List<int>();
        var slot = questionId.LocalId - 1;
        while (g.favAnswers.Count <= slot) g.favAnswers.Add(0);
        g.favAnswers[slot] = answerIndex;
    }

    private void EnsureLookupMapping(IdIndexMap map, RelativeId id, int targetIndex, int sourceId)
    {
        if (map == null || targetIndex < 0) return;
        while (!map.TryGetId(targetIndex, out _))
        {
            var nextId = map.Indexes.Count() == targetIndex ? id : new RelativeId(sourceId, _nextCustomIdCounter++);
            var assigned = map[nextId];
            if (assigned >= targetIndex) break;
        }
        if (!map.TryGetId(targetIndex, out _))
        {
            _ = map[id];
        }
    }

    private void BuildBodyInspector()
    {
        if (_selectedGirl == null || _selectedBody == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "No body selected.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var idRow = UiFactory.CreateLabeledRow(_inspectorContent, "Body ID (Read-Only):", 132f);
        UiFactory.CreateText("IdVal", idRow.transform, $"{_selectedBodyId}", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildStringField("Body Name:", _selectedBody.BodyName, s =>
        {
            _selectedBody.BodyName = s;
            MarkBodyPropsDirty(_selectedBody);
            BuildBodyEntries(_selectedGirl);
            RefreshBodyBrowser();
            UpdateHeaderLabel();
        });

        BuildFloatField("Scale:", _selectedBody.Scale, f =>
        {
            _selectedBody.Scale = f;
            MarkBodyPropsDirty(_selectedBody);
            _dollPreview?.RefreshBodyScale();
            UpdateHeaderLabel();
        });

        // Special Effect on Body + Quick Set as Girl Default
        BuildSpecialEffectDropdownRow("Body Special FX:", _selectedBody.SpecialEffectPrefab, fx =>
        {
            _selectedBody.SpecialEffectPrefab = fx;
            MarkBodyPropsDirty(_selectedBody);
            if (_previewSpecialEffectMode == 0) _dollPreview?.RefreshSpecialEffect();
            UpdateHeaderLabel();
        },
        extraButtonLabel: "Set Girl Default",
        onExtraButton: () =>
        {
            _selectedGirl.specialEffectPrefab = _selectedBody.SpecialEffectPrefab;
            MarkCharacterDirty();
            _dollPreview?.RefreshSpecialEffect();
            SetStatus($"Set default special effect on '{_selectedGirl.girlName}' to {(_selectedBody.SpecialEffectPrefab != null ? _selectedBody.SpecialEffectPrefab.name : "(None)")}.");
        });

        BuildVector2Row("Back Pos (Wings):", () => _selectedBody.BackPos, v =>
        {
            _selectedBody.BackPos = v;
            MarkBodyPropsDirty(_selectedBody);
            _dollPreview?.UpdateSpecialEffectOffset();
            UpdateHeaderLabel();
        });
        BuildVector2Row("Head Pos (Halo):", () => _selectedBody.HeadPos, v =>
        {
            _selectedBody.HeadPos = v;
            MarkBodyPropsDirty(_selectedBody);
            _dollPreview?.UpdateSpecialEffectOffset();
            UpdateHeaderLabel();
        });
        BuildVector2Row("Breath Emitter Pos:", () => _selectedBody.BreathEmitterPos, v =>
        {
            _selectedBody.BreathEmitterPos = v;
            MarkBodyPropsDirty(_selectedBody);
            UpdateHeaderLabel();
        });
        BuildVector2Row("Upset Emitter Pos:", () => _selectedBody.UpsetEmitterPos, v =>
        {
            _selectedBody.UpsetEmitterPos = v;
            MarkBodyPropsDirty(_selectedBody);
            UpdateHeaderLabel();
        });

        UiFactory.CreateText("DefaultsHdr", _inspectorContent, "Defaults", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        BuildIndexedDropdownRow("Default Expr:", _selectedBody.DefaultExpressionIndex,
            ActiveExpressions?.Select(e => e != null ? e.expressionType.ToString() : "(null)").ToList(),
            v => { _selectedBody.DefaultExpressionIndex = v; MarkBodyPropsDirty(_selectedBody); UpdateHeaderLabel(); });
        BuildIndexedDropdownRow("Failure Expr:", _selectedBody.FailureExpressionIndex,
            ActiveExpressions?.Select(e => e != null ? e.expressionType.ToString() : "(null)").ToList(),
            v => { _selectedBody.FailureExpressionIndex = v; MarkBodyPropsDirty(_selectedBody); UpdateHeaderLabel(); });
        BuildIndexedDropdownRow("Default Hair:", _selectedBody.DefaultHairstyleIndex,
            ActiveHairstyles?.Select(h => h?.hairstyleName ?? "(null)").ToList(),
            v => { _selectedBody.DefaultHairstyleIndex = v; MarkBodyPropsDirty(_selectedBody); UpdateHeaderLabel(); });
        BuildIndexedDropdownRow("Default Outfit:", _selectedBody.DefaultOutfitIndex,
            ActiveOutfits?.Select(o => o?.outfitName ?? "(null)").ToList(),
            v => { _selectedBody.DefaultOutfitIndex = v; MarkBodyPropsDirty(_selectedBody); UpdateHeaderLabel(); });

        UiFactory.CreateText("CorePartsHdr", _inspectorContent, "Core Body Parts", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        BuildPartPickerRow("Body Part:", _selectedBody.PartIndexBody, GirlPartType.BODY, v => { _selectedBody.PartIndexBody = v; MarkBodyPropsDirty(_selectedBody); RefreshDollBodyLayers(); });
        BuildPartPickerRow("Nipples Part:", _selectedBody.PartIndexNipples, GirlPartType.NIPPLES, v => { _selectedBody.PartIndexNipples = v; MarkBodyPropsDirty(_selectedBody); RefreshDollBodyLayers(); });
        BuildPartPickerRow("Blush Light:", _selectedBody.PartIndexBlushLight, GirlPartType.BLUSHLIGHT, v => { _selectedBody.PartIndexBlushLight = v; MarkBodyPropsDirty(_selectedBody); });
        BuildPartPickerRow("Blush Heavy:", _selectedBody.PartIndexBlushHeavy, GirlPartType.BLUSHHEAVY, v => { _selectedBody.PartIndexBlushHeavy = v; MarkBodyPropsDirty(_selectedBody); });
        BuildPartPickerRow("Blink Part:", _selectedBody.PartIndexBlink, GirlPartType.BLINK, v => { _selectedBody.PartIndexBlink = v; MarkBodyPropsDirty(_selectedBody); RefreshDollBodyLayers(); });
        BuildPartPickerRow("Mouth Neutral:", _selectedBody.PartIndexMouthNeutral, GirlPartType.MOUTH, v => { _selectedBody.PartIndexMouthNeutral = v; MarkBodyPropsDirty(_selectedBody); RefreshDollBodyLayers(); });

        string[] groupLabels = { "(a,e,i,l)", "(b,m,p)", "(o,q,u,w)", "(f,v)", "(other)" };
        if (_selectedBody.PartIndexesPhonemes != null)
        {
            UiFactory.CreateText("PhHdr", _inspectorContent, "Phoneme Mouth Parts", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
            for (int i = 0; i < _selectedBody.PartIndexesPhonemes.Count && i < groupLabels.Length; i++)
            {
                var pGroupIdx = i;
                BuildPartPickerRow($"Phoneme {groupLabels[i]}:", _selectedBody.PartIndexesPhonemes[pGroupIdx], GirlPartType.PHONEMES, v =>
                {
                    _selectedBody.PartIndexesPhonemes[pGroupIdx] = v;
                    MarkBodyPropsDirty(_selectedBody);
                    UpdateHeaderLabel();
                });
            }
        }

        if (_selectedBody.PartIndexesPhonemesTeeth != null)
        {
            UiFactory.CreateText("PhTHdr", _inspectorContent, "Phoneme Teeth Parts", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
            for (int i = 0; i < _selectedBody.PartIndexesPhonemesTeeth.Count && i < groupLabels.Length; i++)
            {
                var pGroupIdx = i;
                BuildPartPickerRow($"Teeth {groupLabels[i]}:", _selectedBody.PartIndexesPhonemesTeeth[pGroupIdx], GirlPartType.PHONEMESTEETH, v =>
                {
                    _selectedBody.PartIndexesPhonemesTeeth[pGroupIdx] = v;
                    MarkBodyPropsDirty(_selectedBody);
                    UpdateHeaderLabel();
                });
            }
        }

        // LocationIdToOutfitId mappings
        BuildLocationStyleMappingsSection();
    }

    private void BuildLocationStyleMappingsSection()
    {
        _selectedBody.LocationIdToOutfitId ??= new Dictionary<RelativeId, GirlStyleInfo>();
        var girlExp = _selectedGirl?.GetExpansion();
        if (girlExp == null) return;

        UiFactory.CreateText("LocStyleHdr", _inspectorContent, $"Location Style Overrides ({_selectedBody.LocationIdToOutfitId.Count})", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var locs = Game.Data?.Locations?.GetAll() ?? new List<LocationDefinition>();
        foreach (var kv in _selectedBody.LocationIdToOutfitId.ToList())
        {
            var locId = kv.Key;
            var style = kv.Value ?? new GirlStyleInfo();
            var locDef = ModInterface.GameData?.GetLocation(locId);
            var locTitle = locDef != null ? $"[{locId}] {locDef.locationName}" : $"[{locId}]";

            var row = new GameObject($"Loc_{locId}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_inspectorContent, false);
            row.AddComponent<LayoutElement>().preferredHeight = 24f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Lbl", row.transform, locTitle, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;

            // Outfit ID selector
            var outfitOptions = new List<RelativeId?> { null };
            var outfitNames = new List<string> { "Outfit: (Default)" };
            if (ActiveOutfits != null)
            {
                for (int i = 0; i < ActiveOutfits.Count; i++)
                {
                    var o = ActiveOutfits[i];
                    if (o == null || !girlExp.OutfitLookup.TryGetId(i, out var oId)) continue;
                    outfitOptions.Add(oId);
                    outfitNames.Add($"Outfit: [{oId}] {o.outfitName}");
                }
            }
            var oSel = Mathf.Max(0, outfitOptions.IndexOf(style.OutfitId));
            var oDd = UiFactory.CreateDropdown("ODd", row.transform, outfitNames, oSel, pos =>
            {
                style.OutfitId = outfitOptions[pos];
                _selectedBody.LocationIdToOutfitId[locId] = style;
                MarkBodyPropsDirty(_selectedBody);
                UpdateHeaderLabel();
            }, 24f);
            oDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Hairstyle ID selector
            var hairOptions = new List<RelativeId?> { null };
            var hairNames = new List<string> { "Hair: (Default)" };
            if (ActiveHairstyles != null)
            {
                for (int i = 0; i < ActiveHairstyles.Count; i++)
                {
                    var h = ActiveHairstyles[i];
                    if (h == null || !girlExp.HairstyleLookup.TryGetId(i, out var hId)) continue;
                    hairOptions.Add(hId);
                    hairNames.Add($"Hair: [{hId}] {h.hairstyleName}");
                }
            }
            var hSel = Mathf.Max(0, hairOptions.IndexOf(style.HairstyleId));
            var hDd = UiFactory.CreateDropdown("HDd", row.transform, hairNames, hSel, pos =>
            {
                style.HairstyleId = hairOptions[pos];
                _selectedBody.LocationIdToOutfitId[locId] = style;
                MarkBodyPropsDirty(_selectedBody);
                UpdateHeaderLabel();
            }, 24f);
            hDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("Del", row.transform, "-", () =>
            {
                _selectedBody.LocationIdToOutfitId.Remove(locId);
                MarkBodyPropsDirty(_selectedBody);
                RefreshSelectedInspector();
                UpdateHeaderLabel();
            }, UiFactory.BgButtonDanger, 11, 24f, 24f);
        }

        // Add location mapping row
        var unmapped = locs.Where(l => l != null && !_selectedBody.LocationIdToOutfitId.ContainsKey(ModInterface.Data.GetDataId(l))).ToList();
        if (unmapped.Count > 0)
        {
            var addRow = new GameObject("AddLocStyleRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            addRow.transform.SetParent(_inspectorContent, false);
            addRow.AddComponent<LayoutElement>().preferredHeight = 24f;
            var aHlg = addRow.GetComponent<HorizontalLayoutGroup>();
            aHlg.spacing = 4;
            aHlg.childControlWidth = true;
            aHlg.childControlHeight = true;
            aHlg.childForceExpandWidth = false;

            int picked = 0;
            var addDd = UiFactory.CreateDropdown("LocAddDd", addRow.transform,
                unmapped.Select(l => $"[{ModInterface.Data.GetDataId(l)}] {l.locationName}").ToList(), 0, idx => picked = idx, 24f);
            addDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("AddLocBtn", addRow.transform, "+ Add Location Style", () =>
            {
                if (picked >= 0 && picked < unmapped.Count)
                {
                    var lId = ModInterface.Data.GetDataId(unmapped[picked]);
                    _selectedBody.LocationIdToOutfitId[lId] = new GirlStyleInfo();
                    MarkBodyPropsDirty(_selectedBody);
                    RefreshSelectedInspector();
                    UpdateHeaderLabel();
                }
            }, UiFactory.BgButtonAccent, 11, 130f, 24f);
        }
    }

    private void BuildPartInspector()
    {
        var part = IsValidItem(ActiveParts, _selectedPartIndex) ? ActiveParts[_selectedPartIndex] : null;
        if (part == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "Select a part to edit.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var sizeStr = part.sprite != null ? $"{(int)part.sprite.rect.width}x{(int)part.sprite.rect.height}" : "no sprite";
        var idStr = _selectedBody != null && _selectedBody.PartLookup.TryGetId(_selectedPartIndex, out var pId) ? $" [{pId}]" : string.Empty;
        UiFactory.CreateText("Title", _inspectorContent, $"Part #{_selectedPartIndex}{idStr} ({sizeStr})", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildStringField("Name:", part.partName, s =>
        {
            part.partName = s;
            MarkPartDirty(_selectedBody, _selectedPartIndex, part);
            UpdateListRowLabel(_selectedPartIndex, FormatPartRowLabel(_selectedPartIndex, part));
            UpdateHeaderLabel();
        });

        BuildEnumField("Type:", typeof(GirlPartType), part.partType, v =>
        {
            part.partType = (GirlPartType)v;
            MarkPartDirty(_selectedBody, _selectedPartIndex, part);
            UpdateListRowLabel(_selectedPartIndex, FormatPartRowLabel(_selectedPartIndex, part));
            UpdateHeaderLabel();
            if (_autoPreviewSelectedPart) _dollPreview?.PreviewPart(_selectedPartIndex);
        });

        var spRow = UiFactory.CreateLabeledRow(_inspectorContent, "Sprite:", 118f);
        spRow.AddComponent<LayoutElement>().preferredHeight = 24f;
        UiFactory.CreateText("SpName", spRow.transform, part.sprite != null ? part.sprite.name : "(None)", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("PickSprite", spRow.transform, "Pick Image...", () =>
        {
            AssetPickerModal.OpenSpritePicker(transform, part.sprite, sp =>
            {
                part.sprite = sp;
                if (!_dirtyParts.TryGetValue(_selectedBody, out var set)) _dirtyParts[_selectedBody] = set = new HashSet<int>();
                set.Add(_selectedPartIndex);
                if (_autoPreviewSelectedPart) _dollPreview?.PreviewPart(_selectedPartIndex);
                else RefreshDollBodyLayers();
                RefreshSelectedInspector();
                UpdateHeaderLabel();
            });
        }, UiFactory.BgButtonAccent, 11, 88f, 24f);
        UiFactory.CreateButton("ClearSprite", spRow.transform, "Clear", () =>
        {
            part.sprite = null;
            if (!_dirtyParts.TryGetValue(_selectedBody, out var set)) _dirtyParts[_selectedBody] = set = new HashSet<int>();
            set.Add(_selectedPartIndex);
            RefreshDollBodyLayers();
            RefreshSelectedInspector();
            UpdateHeaderLabel();
        }, UiFactory.BgButton, 11, 48f, 24f);

        _offsetXInput = BuildOffsetAxisRow(_inspectorContent, "X Offset:", () => part.x, v => SetSelectedPartOffset(v, part.y), d => NudgeSelectedPart(d, 0));
        _offsetYInput = BuildOffsetAxisRow(_inspectorContent, "Y Offset:", () => part.y, v => SetSelectedPartOffset(part.x, v), d => NudgeSelectedPart(0, d));

        BuildPartPickerRow("Mirrored Part:", part.mirroredPartIndex, part.partType, v =>
        {
            part.mirroredPartIndex = v;
            MarkPartDirty(_selectedBody, _selectedPartIndex, part);
            _dollPreview?.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
        });
        BuildPartPickerRow("Alt Part:", part.altPartIndex, part.partType, v =>
        {
            part.altPartIndex = v;
            MarkPartDirty(_selectedBody, _selectedPartIndex, part);
            _dollPreview?.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
        });

        var actionRow = new GameObject("NudgeActions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        actionRow.transform.SetParent(_inspectorContent, false);
        actionRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        var hlg = actionRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("MoveLbl", actionRow.transform, "1px:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;
        UiFactory.CreateButton("Left", actionRow.transform, "Left", () => NudgeSelectedPart(-1, 0), UiFactory.BgButton, 12, 54f, 24f);
        UiFactory.CreateButton("Right", actionRow.transform, "Right", () => NudgeSelectedPart(1, 0), UiFactory.BgButton, 12, 54f, 24f);
        UiFactory.CreateButton("Up", actionRow.transform, "Up", () => NudgeSelectedPart(0, 1), UiFactory.BgButton, 12, 46f, 24f);
        UiFactory.CreateButton("Down", actionRow.transform, "Down", () => NudgeSelectedPart(0, -1), UiFactory.BgButton, 12, 54f, 24f);

        var sp = new GameObject("Spacer", typeof(RectTransform));
        sp.transform.SetParent(actionRow.transform, false);
        sp.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("ResetPart", actionRow.transform, "Reset Part", ResetSelectedPartToBaseline, UiFactory.BgButtonDanger, 12, 84f, 24f);
    }

    private void BuildOutfitInspector()
    {
        var outfit = IsValidItem(ActiveOutfits, _selectedOutfitIndex) ? ActiveOutfits[_selectedOutfitIndex] : null;
        if (outfit == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "Select an outfit to edit.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var exp = outfit.GetExpansion();
        var oIdStr = _selectedGirl?.GetExpansion()?.OutfitLookup.TryGetId(_selectedOutfitIndex, out var oId) == true ? $" [{oId}]" : string.Empty;
        UiFactory.CreateText("Title", _inspectorContent, $"Outfit #{_selectedOutfitIndex}{oIdStr}", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildStringField("Name:", outfit.outfitName, s =>
        {
            outfit.outfitName = s;
            MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit);
            UpdateListRowLabel(_selectedOutfitIndex, FormatOutfitRowLabel(_selectedOutfitIndex, outfit));
            RefreshPreviewControls();
            UpdateHeaderLabel();
        });

        BuildPartPickerRow("Outfit Part:", outfit.partIndexOutfit, GirlPartType.OUTFIT, val =>
        {
            outfit.partIndexOutfit = val;
            MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit);
            UpdateListRowLabel(_selectedOutfitIndex, FormatOutfitRowLabel(_selectedOutfitIndex, outfit));
            _dollPreview?.SetOutfit(_selectedOutfitIndex);
            UpdateHeaderLabel();
        });

        BuildIndexedDropdownRow("Pair Hair:", outfit.pairHairstyleIndex,
            ActiveHairstyles?.Select(h => h?.hairstyleName ?? "(null)").ToList(),
            val =>
            {
                outfit.pairHairstyleIndex = val;
                MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit);
                UpdateHeaderLabel();
            });

        BuildTogglePairRow(
            ("Tightly Paired", outfit.tightlyPaired, v => { outfit.tightlyPaired = v; MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit); UpdateHeaderLabel(); }),
            ("Hide Nipples", outfit.hideNipples, v => { outfit.hideNipples = v; MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit); _dollPreview?.SetOutfit(_selectedOutfitIndex); UpdateHeaderLabel(); }));

        UiFactory.CreateText("ExpHdr", _inspectorContent, "Style Expansion (ExpandedStyleDefinition)", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold);
        BuildTogglePairRow(
            ("Is NSFW", exp.IsNSFW, v => { exp.IsNSFW = v; MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit); UpdateHeaderLabel(); }),
            ("Is Code Unlocked", exp.IsCodeUnlocked, v => { exp.IsCodeUnlocked = v; MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit); UpdateHeaderLabel(); }));

        BuildToggleActionRow(
            ("Is Purchased", exp.IsPurchased, v => { exp.IsPurchased = v; MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit); UpdateHeaderLabel(); }),
            ("Hide Special FX", exp.HideSpecial, v => { exp.HideSpecial = v; MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, outfit); _dollPreview?.RefreshSpecialEffect(); UpdateHeaderLabel(); }),
            "Reset Outfit",
            ResetSelectedOutfitToBaseline);
    }

    private void BuildHairstyleInspector()
    {
        var hair = IsValidItem(ActiveHairstyles, _selectedHairstyleIndex) ? ActiveHairstyles[_selectedHairstyleIndex] : null;
        if (hair == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "Select a hairstyle to edit.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var exp = hair.GetExpansion();
        var hIdStr = _selectedGirl?.GetExpansion()?.HairstyleLookup.TryGetId(_selectedHairstyleIndex, out var hId) == true ? $" [{hId}]" : string.Empty;
        UiFactory.CreateText("Title", _inspectorContent, $"Hairstyle #{_selectedHairstyleIndex}{hIdStr}", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildStringField("Name:", hair.hairstyleName, s =>
        {
            hair.hairstyleName = s;
            MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair);
            UpdateListRowLabel(_selectedHairstyleIndex, FormatHairstyleRowLabel(_selectedHairstyleIndex, hair));
            RefreshPreviewControls();
            UpdateHeaderLabel();
        });

        BuildPartPickerRow("Front Hair Part:", hair.partIndexFronthair, GirlPartType.FRONTHAIR, val =>
        {
            hair.partIndexFronthair = val;
            MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair);
            UpdateListRowLabel(_selectedHairstyleIndex, FormatHairstyleRowLabel(_selectedHairstyleIndex, hair));
            _dollPreview?.SetHairstyle(_selectedHairstyleIndex);
            UpdateHeaderLabel();
        });

        BuildPartPickerRow("Back Hair Part:", hair.partIndexBackhair, GirlPartType.BACKHAIR, val =>
        {
            hair.partIndexBackhair = val;
            MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair);
            UpdateListRowLabel(_selectedHairstyleIndex, FormatHairstyleRowLabel(_selectedHairstyleIndex, hair));
            _dollPreview?.SetHairstyle(_selectedHairstyleIndex);
            UpdateHeaderLabel();
        });

        BuildIndexedDropdownRow("Pair Outfit:", hair.pairOutfitIndex,
            ActiveOutfits?.Select(o => o?.outfitName ?? "(null)").ToList(),
            val =>
            {
                hair.pairOutfitIndex = val;
                MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair);
                UpdateHeaderLabel();
            });

        BuildTogglePairRow(
            ("Tightly Paired", hair.tightlyPaired, v => { hair.tightlyPaired = v; MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair); UpdateHeaderLabel(); }),
            ("Hide Specials", hair.hideSpecials, v => { hair.hideSpecials = v; MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair); _dollPreview?.SetHairstyle(_selectedHairstyleIndex); UpdateHeaderLabel(); }));

        UiFactory.CreateText("ExpHdr", _inspectorContent, "Style Expansion (ExpandedStyleDefinition)", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold);
        BuildTogglePairRow(
            ("Is NSFW", exp.IsNSFW, v => { exp.IsNSFW = v; MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair); UpdateHeaderLabel(); }),
            ("Is Code Unlocked", exp.IsCodeUnlocked, v => { exp.IsCodeUnlocked = v; MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair); UpdateHeaderLabel(); }));

        BuildToggleActionRow(
            ("Is Purchased", exp.IsPurchased, v => { exp.IsPurchased = v; MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair); UpdateHeaderLabel(); }),
            ("Hide Special FX", exp.HideSpecial, v => { exp.HideSpecial = v; MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, hair); _dollPreview?.RefreshSpecialEffect(); UpdateHeaderLabel(); }),
            "Reset Hair",
            ResetSelectedHairstyleToBaseline);
    }

    private void BuildExpressionInspector()
    {
        var expr = IsValidItem(ActiveExpressions, _selectedExpressionIndex) ? ActiveExpressions[_selectedExpressionIndex] : null;
        if (expr == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "Select an expression to edit.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var eIdStr = _selectedGirl?.GetExpansion()?.ExpressionLookup.TryGetId(_selectedExpressionIndex, out var eId) == true ? $" [{eId}]" : string.Empty;
        UiFactory.CreateText("Title", _inspectorContent, $"Expression #{_selectedExpressionIndex}{eIdStr}", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildEnumField("Type:", typeof(GirlExpressionType), expr.expressionType, v =>
        {
            expr.expressionType = (GirlExpressionType)v;
            MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr);
            UpdateListRowLabel(_selectedExpressionIndex, FormatExpressionRowLabel(_selectedExpressionIndex, expr));
            RefreshPreviewControls();
            UpdateHeaderLabel();
        });

        BuildPartPickerRow("Eyes Part:", expr.partIndexEyes, GirlPartType.EYES, v => { expr.partIndexEyes = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); });
        BuildPartPickerRow("Eyes Glow:", expr.partIndexEyesGlow, GirlPartType.EYESGLOW, v => { expr.partIndexEyesGlow = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); });
        BuildPartPickerRow("Eyebrows Part:", expr.partIndexEyebrows, GirlPartType.EYEBROWS, v => { expr.partIndexEyebrows = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); });
        BuildPartPickerRow("Mouth Closed:", expr.partIndexMouthClosed, GirlPartType.MOUTH, v => { expr.partIndexMouthClosed = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); });
        BuildPartPickerRow("Mouth Open:", expr.partIndexMouthOpen, GirlPartType.MOUTHOPEN, v => { expr.partIndexMouthOpen = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); });

        BuildToggleActionRow(
            ("Eyes Closed", expr.eyesClosed, v => { expr.eyesClosed = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); UpdateListRowLabel(_selectedExpressionIndex, FormatExpressionRowLabel(_selectedExpressionIndex, expr)); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); }),
            ("Mouth Open", expr.mouthOpen, v => { expr.mouthOpen = v; MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, expr); _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true); UpdateHeaderLabel(); }),
            "Reset Expr",
            ResetSelectedExpressionToBaseline);
    }

    private void BuildSpecialPartInspector()
    {
        var sp = IsValidItem(ActiveSpecialParts, _selectedSpecialIndex) ? ActiveSpecialParts[_selectedSpecialIndex] : null;
        if (sp == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "No special part selected (or none on this body).", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var spExp = sp.GetExpansion();
        spExp.RequiredHairstyles ??= new List<RelativeId>();
        spExp.RequiredOutfits ??= new List<RelativeId>();

        var spIdStr = _selectedBody != null && _selectedBody.SpecialPartLookup.TryGetId(_selectedSpecialIndex, out var spId) ? $" [{spId}]" : string.Empty;
        UiFactory.CreateText("Title", _inspectorContent, $"Special Part #{_selectedSpecialIndex}{spIdStr}", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        BuildStringField("Name:", sp.specialPartName, s =>
        {
            sp.specialPartName = s;
            MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp);
            UpdateListRowLabel(_selectedSpecialIndex, FormatSpecialRowLabel(_selectedSpecialIndex, sp));
            UpdateHeaderLabel();
        });

        BuildPartPickerRow("Part:", sp.partIndexSpecial, GirlPartType.SPECIAL1, v =>
        {
            sp.partIndexSpecial = v;
            MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp);
            UpdateListRowLabel(_selectedSpecialIndex, FormatSpecialRowLabel(_selectedSpecialIndex, sp));
            _dollPreview?.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
            UpdateHeaderLabel();
        });

        BuildEnumField("Sort Layer:", typeof(GirlPartType), sp.sortingPartType, v =>
        {
            sp.sortingPartType = (GirlPartType)v;
            MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp);
            _dollPreview?.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
            UpdateHeaderLabel();
        });

        BuildEnumField("Anim Type:", typeof(DollPartSpecialAnimType), sp.animType, v =>
        {
            sp.animType = (DollPartSpecialAnimType)v;
            MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp);
            UpdateHeaderLabel();
        });

        var girlExp = _selectedGirl?.GetExpansion();
        if (girlExp != null)
        {
            var availHairstyles = new List<(RelativeId id, string label)>();
            if (ActiveHairstyles != null)
            {
                for (int i = 0; i < ActiveHairstyles.Count; i++)
                {
                    var h = ActiveHairstyles[i];
                    if (h == null || !girlExp.HairstyleLookup.TryGetId(i, out var hId)) continue;
                    var hName = string.IsNullOrWhiteSpace(h.hairstyleName) ? $"Hair {i}" : h.hairstyleName;
                    availHairstyles.Add((hId, $"[{hId}] {hName}"));
                }
            }
            BuildRequiredStyleListSection("Required Hairstyles", spExp.RequiredHairstyles, availHairstyles,
                () => { MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp); UpdateHeaderLabel(); });

            var availOutfits = new List<(RelativeId id, string label)>();
            if (ActiveOutfits != null)
            {
                for (int i = 0; i < ActiveOutfits.Count; i++)
                {
                    var o = ActiveOutfits[i];
                    if (o == null || !girlExp.OutfitLookup.TryGetId(i, out var oId)) continue;
                    var oName = string.IsNullOrWhiteSpace(o.outfitName) ? $"Outfit {i}" : o.outfitName;
                    availOutfits.Add((oId, $"[{oId}] {oName}"));
                }
            }
            BuildRequiredStyleListSection("Required Outfits", spExp.RequiredOutfits, availOutfits,
                () => { MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp); UpdateHeaderLabel(); });
        }

        UiFactory.CreateButton("ResetSpecial", _inspectorContent, "Reset Special Part", ResetSelectedSpecialToBaseline, UiFactory.BgButtonDanger, 12, 140f, 24f);
    }

    private void BuildRequiredStyleListSection(
        string title,
        List<RelativeId> selectedIds,
        List<(RelativeId id, string label)> allOptions,
        Action onChanged)
    {
        UiFactory.CreateText($"Hdr_{title}", _inspectorContent, $"{title} ({selectedIds.Count})", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold);
        var labelMap = allOptions.ToDictionary(x => x.id, x => x.label);

        for (int i = 0; i < selectedIds.Count; i++)
        {
            var idx = i;
            var id = selectedIds[i];
            var row = new GameObject($"ReqStyle_{title}_{i}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_inspectorContent, false);
            row.AddComponent<LayoutElement>().preferredHeight = 22f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var lbl = labelMap.TryGetValue(id, out var found) ? found : $"[{id}]";
            UiFactory.CreateText("Name", row.transform, lbl, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                selectedIds.RemoveAt(idx);
                onChanged?.Invoke();
                RefreshSelectedInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 22f);
        }

        var unadded = allOptions.Where(x => !selectedIds.Contains(x.id)).ToList();
        if (unadded.Count > 0)
        {
            var addRow = new GameObject($"AddReq_{title}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            addRow.transform.SetParent(_inspectorContent, false);
            addRow.AddComponent<LayoutElement>().preferredHeight = 24f;
            var aHlg = addRow.GetComponent<HorizontalLayoutGroup>();
            aHlg.spacing = 4;
            aHlg.childControlWidth = true;
            aHlg.childControlHeight = true;
            aHlg.childForceExpandWidth = false;

            int picked = 0;
            var dd = UiFactory.CreateDropdown("PickStyle", addRow.transform,
                unadded.Select(u => u.label).ToList(), 0, p => picked = p, 24f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Add", addRow.transform, "+ Add", () =>
            {
                if (picked >= 0 && picked < unadded.Count)
                {
                    selectedIds.Add(unadded[picked].id);
                    onChanged?.Invoke();
                    RefreshSelectedInspector();
                }
            }, UiFactory.BgButtonAccent, 11, 62f, 24f);
        }
    }

    private void BuildAffectionDropdownRow(string label, IAffection current, Action<IAffection> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var idx = _registeredAffections.FindIndex(a => a.Affection == current || (current != null && a.Id == current.Id));
        if (idx < 0) idx = 0;
        var dd = UiFactory.CreateDropdown($"Aff_{label}", row.transform,
            _registeredAffections.Select(a => a.Label).ToList(), idx, sel =>
            {
                onChanged(_registeredAffections[sel].Affection);
            }, 24f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildSpecialEffectDropdownRow(
        string label,
        UiDollSpecialEffect current,
        Action<UiDollSpecialEffect> onChanged,
        string extraButtonLabel = null,
        Action onExtraButton = null)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;

        var names = new List<string> { "(None)" };
        int sel = 0;
        for (int i = 0; i < _registeredSpecialEffects.Count; i++)
        {
            names.Add(_registeredSpecialEffects[i].Label);
            if (_registeredSpecialEffects[i].Prefab == current) sel = i + 1;
        }

        var dd = UiFactory.CreateDropdown($"Fx_{label}", row.transform, names, sel, pos =>
        {
            onChanged(pos <= 0 ? null : _registeredSpecialEffects[pos - 1].Prefab);
        }, 24f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (!string.IsNullOrEmpty(extraButtonLabel) && onExtraButton != null)
        {
            UiFactory.CreateButton("ExtraFxBtn", row.transform, extraButtonLabel, onExtraButton, UiFactory.BgButtonAccent, 11, 108f, 24f);
        }
    }

    private void BuildCodePickerRow(string label, CodeDefinition current, Action<CodeDefinition> onChanged)
    {
        var codes = Game.Data?.Codes?.GetAll() ?? new List<CodeDefinition>();
        var opts = new List<string> { "(None)" };
        int sel = 0;
        for (int i = 0; i < codes.Count; i++)
        {
            var c = codes[i];
            var desc = !string.IsNullOrWhiteSpace(c.codeHash) ? c.codeHash : (!string.IsNullOrWhiteSpace(c.onMessage) ? c.onMessage : c.codeType.ToString());
            opts.Add($"[{ModInterface.Data.GetDataId(c)}] {c.codeType} - {desc}");
            if (c == current) sel = i + 1;
        }

        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var dd = UiFactory.CreateDropdown($"Code_{label}", row.transform, opts, sel, pos =>
        {
            onChanged(pos <= 0 ? null : codes[pos - 1]);
        }, 24f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildItemListSection(string title, List<ItemDefinition> list)
    {
        UiFactory.CreateText($"Hdr_{title}", _inspectorContent, $"{title} ({list.Count})", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold);
        for (int i = 0; i < list.Count; i++)
        {
            var idx = i;
            var item = list[i];
            var row = new GameObject($"ItemEntry_{i}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_inspectorContent, false);
            row.AddComponent<LayoutElement>().preferredHeight = 22f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var label = item != null ? $"[{ModInterface.Data.GetDataId(item)}] {item.itemName}" : "(null)";
            UiFactory.CreateText("Name", row.transform, label, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                list.RemoveAt(idx);
                MarkCharacterDirty();
                RefreshSelectedInspector();
            }, UiFactory.BgButtonDanger, 11, 24f, 22f);
        }

        var allItems = Game.Data?.Items?.GetAll() ?? new List<ItemDefinition>();
        if (allItems.Count > 0)
        {
            var addRow = new GameObject($"Add_{title}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            addRow.transform.SetParent(_inspectorContent, false);
            addRow.AddComponent<LayoutElement>().preferredHeight = 24f;
            var hlg = addRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            int picked = 0;
            var dd = UiFactory.CreateDropdown("PickItem", addRow.transform,
                allItems.Select(it => $"[{ModInterface.Data.GetDataId(it)}] {it.itemName}").ToList(), 0, p => picked = p, 24f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Add", addRow.transform, $"+ {title}", () =>
            {
                if (picked >= 0 && picked < allItems.Count)
                {
                    list.Add(allItems[picked]);
                    MarkCharacterDirty();
                    RefreshSelectedInspector();
                }
            }, UiFactory.BgButtonAccent, 11, 110f, 24f);
        }
    }

    private void BuildStringField(string label, string initial, Action<string> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        UiFactory.CreateInputField(label, row.transform, initial ?? string.Empty, onChanged, false, 24f, label)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildIntField(string label, int initial, Action<int> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        UiFactory.CreateInputField(label, row.transform, initial.ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var val)) onChanged(val);
        }, false, 24f, "0").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildFloatField(string label, float initial, Action<float> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        UiFactory.CreateInputField(label, row.transform, initial.ToString("0.###", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)) onChanged(val);
        }, false, 24f, "0.0").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildEnumField(string label, Type enumType, object current, Action<object> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var names = Enum.GetNames(enumType);
        var values = Enum.GetValues(enumType);
        var idx = Math.Max(0, Array.IndexOf(values, current));
        var dd = UiFactory.CreateDropdown($"Enum_{label}", row.transform, names, idx, sel => onChanged(values.GetValue(sel)), 24f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void RefreshDollBodyLayers()
    {
        _dollPreview?.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
        UpdateHeaderLabel();
    }

    private void BuildVector2Row(string label, Func<Vector2> getter, Action<Vector2> setter)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 132f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var vec = getter();

        UiFactory.CreateText("XLbl", row.transform, "X:", 12, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 18f;
        var xIn = UiFactory.CreateInputField("X", row.transform, vec.x.ToString("0.##", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var nx))
            {
                var cur = getter();
                setter(new Vector2(nx, cur.y));
            }
        }, false, 24f, "0");
        xIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateText("YLbl", row.transform, "Y:", 12, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 18f;
        var yIn = UiFactory.CreateInputField("Y", row.transform, vec.y.ToString("0.##", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var ny))
            {
                var cur = getter();
                setter(new Vector2(cur.x, ny));
            }
        }, false, 24f, "0");
        yIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildPartPickerRow(string label, int initialIndex, GirlPartType preferredType, Action<int> onChanged)
    {
        var parts = ActiveParts;
        int current = initialIndex;

        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 118f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;

        InputField idxInput = null;
        Dropdown dd = null;

        var optionIndices = new List<int> { -1 };
        var optionLabels = new List<string> { "-1: (None)" };
        if (parts != null)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (p == null) continue;
                if (p.partType == preferredType || i == initialIndex)
                {
                    var pName = string.IsNullOrWhiteSpace(p.partName) ? "(unnamed)" : p.partName;
                    optionIndices.Add(i);
                    optionLabels.Add($"{i}: [{p.partType}] {pName}");
                }
            }
        }

        void Apply(int nextIdx, bool fromDropdown)
        {
            int maxIdx = (parts?.Count ?? 0) - 1;
            nextIdx = Mathf.Clamp(nextIdx, -1, Mathf.Max(-1, maxIdx));
            current = nextIdx;
            idxInput?.SetTextWithoutNotify(current.ToString(CultureInfo.InvariantCulture));
            if (!fromDropdown && dd != null)
            {
                var optPos = optionIndices.IndexOf(current);
                if (optPos >= 0) dd.SetValueWithoutNotify(optPos);
            }
            onChanged(current);
        }

        UiFactory.CreateButton("Prev", row.transform, "-", () => Apply(current - 1, false), UiFactory.BgButton, 12, 24f, 24f);
        idxInput = UiFactory.CreateInputField("Idx", row.transform, current.ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                Apply(parsed, false);
            }
        }, false, 24f, "-1");
        idxInput.gameObject.AddComponent<LayoutElement>().preferredWidth = 52f;
        UiFactory.CreateButton("Next", row.transform, "+", () => Apply(current + 1, false), UiFactory.BgButton, 12, 24f, 24f);

        var selectedPos = Mathf.Max(0, optionIndices.IndexOf(current));
        dd = UiFactory.CreateDropdown("PartDd", row.transform, optionLabels, selectedPos, pos =>
        {
            if (pos >= 0 && pos < optionIndices.Count)
            {
                Apply(optionIndices[pos], true);
            }
        }, 24f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildIndexedDropdownRow(string label, int initialIndex, IReadOnlyList<string> itemNames, Action<int> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(_inspectorContent, label, 118f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;

        var optionIndices = new List<int> { -1 };
        var optionLabels = new List<string> { "-1: (None)" };
        if (itemNames != null)
        {
            for (int i = 0; i < itemNames.Count; i++)
            {
                optionIndices.Add(i);
                optionLabels.Add($"{i}: {itemNames[i]}");
            }
        }

        var selPos = Mathf.Max(0, optionIndices.IndexOf(initialIndex));
        var dd = UiFactory.CreateDropdown($"IdxDd_{label}", row.transform, optionLabels, selPos, pos =>
        {
            if (pos >= 0 && pos < optionIndices.Count)
            {
                onChanged(optionIndices[pos]);
            }
        }, 24f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildTogglePairRow(
        (string label, bool val, Action<bool> onChanged) toggle1,
        (string label, bool val, Action<bool> onChanged) toggle2)
    {
        var row = new GameObject("TogglePairRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(_inspectorContent, false);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        var t1 = UiFactory.CreateToggle("T1", row.transform, toggle1.label, toggle1.val, toggle1.onChanged);
        t1.gameObject.AddComponent<LayoutElement>().preferredWidth = 160f;

        if (toggle2.label != "N/A")
        {
            var t2 = UiFactory.CreateToggle("T2", row.transform, toggle2.label, toggle2.val, toggle2.onChanged);
            t2.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }
    }

    private void BuildToggleActionRow(
        (string label, bool val, Action<bool> onChanged) toggle1,
        (string label, bool val, Action<bool> onChanged) toggle2,
        string resetLabel,
        Action onReset)
    {
        var row = new GameObject("ToggleActionRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(_inspectorContent, false);
        row.AddComponent<LayoutElement>().preferredHeight = 26f;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        var t1 = UiFactory.CreateToggle("T1", row.transform, toggle1.label, toggle1.val, toggle1.onChanged);
        t1.gameObject.AddComponent<LayoutElement>().preferredWidth = 160f;

        var t2 = UiFactory.CreateToggle("T2", row.transform, toggle2.label, toggle2.val, toggle2.onChanged);
        t2.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("Reset", row.transform, resetLabel, onReset, UiFactory.BgButtonDanger, 12, 88f, 24f);
    }

    private static InputField BuildOffsetAxisRow(
        Transform parent,
        string label,
        Func<int> getValue,
        Action<int> setValue,
        Action<int> nudge)
    {
        var row = new GameObject($"Row_{label}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        var rLe = row.AddComponent<LayoutElement>();
        rLe.minHeight = 26f;
        rLe.preferredHeight = 26f;

        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("Lbl", row.transform, label, 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 76f;

        UiFactory.CreateButton("M10", row.transform, "-10", () => nudge(-10), UiFactory.BgButton, 12, 38f, 24f);
        UiFactory.CreateButton("M5", row.transform, "-5", () => nudge(-5), UiFactory.BgButton, 12, 34f, 24f);
        UiFactory.CreateButton("M1", row.transform, "-1", () => nudge(-1), UiFactory.BgButton, 12, 32f, 24f);

        var input = UiFactory.CreateInputField("Val", row.transform, getValue().ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                setValue(parsed);
            }
        }, false, 24f, "0");
        input.gameObject.AddComponent<LayoutElement>().preferredWidth = 80f;

        UiFactory.CreateButton("P1", row.transform, "+1", () => nudge(1), UiFactory.BgButton, 12, 32f, 24f);
        UiFactory.CreateButton("P5", row.transform, "+5", () => nudge(5), UiFactory.BgButton, 12, 34f, 24f);
        UiFactory.CreateButton("P10", row.transform, "+10", () => nudge(10), UiFactory.BgButton, 12, 38f, 24f);

        return input;
    }

    private void NudgeSelectedPart(int dx, int dy)
    {
        if (!IsValidItem(ActiveParts, _selectedPartIndex)) return;
        var p = ActiveParts[_selectedPartIndex];
        SetSelectedPartOffset(p.x + dx, p.y + dy);
    }

    private void SetSelectedPartOffset(int newX, int newY)
    {
        if (!IsValidItem(ActiveParts, _selectedPartIndex) || _selectedBody == null) return;
        var part = ActiveParts[_selectedPartIndex];
        if (part.x == newX && part.y == newY) return;

        part.x = newX;
        part.y = newY;
        MarkPartDirty(_selectedBody, _selectedPartIndex, part);
        _dollPreview?.RefreshPartPositions();
        UpdateListRowLabel(_selectedPartIndex, FormatPartRowLabel(_selectedPartIndex, part));
        _offsetXInput?.SetTextWithoutNotify(part.x.ToString(CultureInfo.InvariantCulture));
        _offsetYInput?.SetTextWithoutNotify(part.y.ToString(CultureInfo.InvariantCulture));
        UpdateHeaderLabel();
    }

    private void ResetSelectedPartToBaseline()
    {
        if (_selectedBody == null || !_baselines.TryGetValue(_selectedBody, out var snap)) return;
        if (!snap.Parts.TryGetValue(_selectedPartIndex, out var orig)) return;
        if (!IsValidItem(ActiveParts, _selectedPartIndex)) return;

        var p = ActiveParts[_selectedPartIndex];
        p.partName = orig.name;
        p.partType = orig.type;
        p.x = orig.x;
        p.y = orig.y;
        p.mirroredPartIndex = orig.mirrorIdx;
        p.altPartIndex = orig.altIdx;
        MarkPartDirty(_selectedBody, _selectedPartIndex, p);
        _dollPreview?.RefreshPartPositions();
        UpdateListRowLabel(_selectedPartIndex, FormatPartRowLabel(_selectedPartIndex, p));
        RefreshSelectedInspector();
        UpdateHeaderLabel();
        SetStatus($"Reset part #{_selectedPartIndex}.");
    }

    private void ResetSelectedOutfitToBaseline()
    {
        if (_selectedBody == null || !_baselines.TryGetValue(_selectedBody, out var snap)) return;
        if (!snap.Outfits.TryGetValue(_selectedOutfitIndex, out var orig)) return;
        if (!IsValidItem(ActiveOutfits, _selectedOutfitIndex)) return;

        var o = ActiveOutfits[_selectedOutfitIndex];
        o.outfitName = orig.name;
        o.partIndexOutfit = orig.partIdx;
        o.pairHairstyleIndex = orig.pairHair;
        o.tightlyPaired = orig.tight;
        o.hideNipples = orig.hideNipples;
        var exp = o.GetExpansion();
        exp.IsNSFW = orig.nsfw;
        exp.IsCodeUnlocked = orig.code;
        exp.IsPurchased = orig.purchased;
        exp.HideSpecial = orig.hideSpec;

        MarkOutfitDirty(_selectedBody, _selectedOutfitIndex, o);
        UpdateListRowLabel(_selectedOutfitIndex, FormatOutfitRowLabel(_selectedOutfitIndex, o));
        _dollPreview?.SetOutfit(_selectedOutfitIndex);
        RefreshPreviewControls();
        RefreshSelectedInspector();
        UpdateHeaderLabel();
        SetStatus($"Reset outfit #{_selectedOutfitIndex}.");
    }

    private void ResetSelectedHairstyleToBaseline()
    {
        if (_selectedBody == null || !_baselines.TryGetValue(_selectedBody, out var snap)) return;
        if (!snap.Hairstyles.TryGetValue(_selectedHairstyleIndex, out var orig)) return;
        if (!IsValidItem(ActiveHairstyles, _selectedHairstyleIndex)) return;

        var h = ActiveHairstyles[_selectedHairstyleIndex];
        h.hairstyleName = orig.name;
        h.partIndexFronthair = orig.frontIdx;
        h.partIndexBackhair = orig.backIdx;
        h.pairOutfitIndex = orig.pairOutfit;
        h.tightlyPaired = orig.tight;
        h.hideSpecials = orig.hideSpecials;
        var exp = h.GetExpansion();
        exp.IsNSFW = orig.nsfw;
        exp.IsCodeUnlocked = orig.code;
        exp.IsPurchased = orig.purchased;
        exp.HideSpecial = orig.hideSpec;

        MarkHairstyleDirty(_selectedBody, _selectedHairstyleIndex, h);
        UpdateListRowLabel(_selectedHairstyleIndex, FormatHairstyleRowLabel(_selectedHairstyleIndex, h));
        _dollPreview?.SetHairstyle(_selectedHairstyleIndex);
        RefreshPreviewControls();
        RefreshSelectedInspector();
        UpdateHeaderLabel();
        SetStatus($"Reset hairstyle #{_selectedHairstyleIndex}.");
    }

    private void ResetSelectedExpressionToBaseline()
    {
        if (_selectedBody == null || !_baselines.TryGetValue(_selectedBody, out var snap)) return;
        if (!snap.Expressions.TryGetValue(_selectedExpressionIndex, out var orig)) return;
        if (!IsValidItem(ActiveExpressions, _selectedExpressionIndex)) return;

        var e = ActiveExpressions[_selectedExpressionIndex];
        e.expressionType = orig.type;
        e.partIndexEyes = orig.eyes;
        e.partIndexEyesGlow = orig.glow;
        e.partIndexEyebrows = orig.brows;
        e.partIndexMouthClosed = orig.mClosed;
        e.partIndexMouthOpen = orig.mOpen;
        e.eyesClosed = orig.eClosed;
        e.mouthOpen = orig.mOpenFlag;

        MarkExpressionDirty(_selectedBody, _selectedExpressionIndex, e);
        UpdateListRowLabel(_selectedExpressionIndex, FormatExpressionRowLabel(_selectedExpressionIndex, e));
        _dollPreview?.SetExpression(_selectedExpressionIndex, false, applyExpressionMouth: true);
        RefreshPreviewControls();
        RefreshSelectedInspector();
        UpdateHeaderLabel();
        SetStatus($"Reset expression #{_selectedExpressionIndex}.");
    }

    private void ResetSelectedSpecialToBaseline()
    {
        if (_selectedBody == null || !_baselines.TryGetValue(_selectedBody, out var snap)) return;
        if (!snap.Specials.TryGetValue(_selectedSpecialIndex, out var orig)) return;
        if (!IsValidItem(ActiveSpecialParts, _selectedSpecialIndex)) return;

        var sp = ActiveSpecialParts[_selectedSpecialIndex];
        sp.specialPartName = orig.name;
        sp.partIndexSpecial = orig.partIdx;
        sp.sortingPartType = orig.sortType;
        sp.animType = orig.animType;
        var spExp = sp.GetExpansion();
        spExp.RequiredHairstyles = new List<RelativeId>(orig.reqHairs);
        spExp.RequiredOutfits = new List<RelativeId>(orig.reqOutfits);

        MarkSpecialDirty(_selectedBody, _selectedSpecialIndex, sp);
        UpdateListRowLabel(_selectedSpecialIndex, FormatSpecialRowLabel(_selectedSpecialIndex, sp));
        _dollPreview?.SetGirl(_selectedGirl, _dollPreview.CurrentHairstyleIndex, _dollPreview.CurrentOutfitIndex, _dollPreview.Mirrored, _selectedBody);
        RefreshSelectedInspector();
        UpdateHeaderLabel();
        SetStatus($"Reset special part #{_selectedSpecialIndex}.");
    }

    private void RevertCurrentBody()
    {
        if (_selectedBody == null || !_baselines.TryGetValue(_selectedBody, out var snap)) return;

        _selectedBody.BodyName = snap.BodyName;
        _selectedBody.Scale = snap.Scale;
        _selectedBody.SpecialEffectPrefab = snap.SpecialEffectPrefab;
        _selectedBody.BreathEmitterPos = snap.BreathPos;
        _selectedBody.UpsetEmitterPos = snap.UpsetPos;
        _selectedBody.BackPos = snap.BackPos;
        _selectedBody.HeadPos = snap.HeadPos;
        _selectedBody.PartIndexBody = snap.PartBody;
        _selectedBody.PartIndexNipples = snap.PartNipples;
        _selectedBody.PartIndexBlushLight = snap.PartBlushLight;
        _selectedBody.PartIndexBlushHeavy = snap.PartBlushHeavy;
        _selectedBody.PartIndexBlink = snap.PartBlink;
        _selectedBody.PartIndexMouthNeutral = snap.PartMouthNeutral;
        _selectedBody.PartIndexesPhonemes = new List<int>(snap.Phonemes);
        _selectedBody.PartIndexesPhonemesTeeth = new List<int>(snap.PhonemesTeeth);
        _selectedBody.DefaultExpressionIndex = snap.DefaultExpr;
        _selectedBody.FailureExpressionIndex = snap.FailureExpr;
        _selectedBody.DefaultHairstyleIndex = snap.DefaultHair;
        _selectedBody.DefaultOutfitIndex = snap.DefaultOutfit;
        _selectedBody.LocationIdToOutfitId = snap.LocationStyles.ToDictionary(
            k => k.Key, v => new GirlStyleInfo { OutfitId = v.Value.outfitId, HairstyleId = v.Value.hairId });

        var parts = ActiveParts;
        if (parts != null)
        {
            foreach (var kv in snap.Parts)
            {
                if (IsValidItem(parts, kv.Key))
                {
                    parts[kv.Key].partName = kv.Value.name;
                    parts[kv.Key].partType = kv.Value.type;
                    parts[kv.Key].x = kv.Value.x;
                    parts[kv.Key].y = kv.Value.y;
                    parts[kv.Key].mirroredPartIndex = kv.Value.mirrorIdx;
                    parts[kv.Key].altPartIndex = kv.Value.altIdx;
                }
            }
        }

        var outfits = ActiveOutfits;
        if (outfits != null)
        {
            foreach (var kv in snap.Outfits)
            {
                if (IsValidItem(outfits, kv.Key))
                {
                    var o = outfits[kv.Key];
                    o.outfitName = kv.Value.name;
                    o.partIndexOutfit = kv.Value.partIdx;
                    o.pairHairstyleIndex = kv.Value.pairHair;
                    o.tightlyPaired = kv.Value.tight;
                    o.hideNipples = kv.Value.hideNipples;
                    var exp = o.GetExpansion();
                    exp.IsNSFW = kv.Value.nsfw;
                    exp.IsCodeUnlocked = kv.Value.code;
                    exp.IsPurchased = kv.Value.purchased;
                    exp.HideSpecial = kv.Value.hideSpec;
                }
            }
        }

        var hairs = ActiveHairstyles;
        if (hairs != null)
        {
            foreach (var kv in snap.Hairstyles)
            {
                if (IsValidItem(hairs, kv.Key))
                {
                    var h = hairs[kv.Key];
                    h.hairstyleName = kv.Value.name;
                    h.partIndexFronthair = kv.Value.frontIdx;
                    h.partIndexBackhair = kv.Value.backIdx;
                    h.pairOutfitIndex = kv.Value.pairOutfit;
                    h.tightlyPaired = kv.Value.tight;
                    h.hideSpecials = kv.Value.hideSpecials;
                    var exp = h.GetExpansion();
                    exp.IsNSFW = kv.Value.nsfw;
                    exp.IsCodeUnlocked = kv.Value.code;
                    exp.IsPurchased = kv.Value.purchased;
                    exp.HideSpecial = kv.Value.hideSpec;
                }
            }
        }

        var exprs = ActiveExpressions;
        if (exprs != null)
        {
            foreach (var kv in snap.Expressions)
            {
                if (IsValidItem(exprs, kv.Key))
                {
                    var e = exprs[kv.Key];
                    e.expressionType = kv.Value.type;
                    e.partIndexEyes = kv.Value.eyes;
                    e.partIndexEyesGlow = kv.Value.glow;
                    e.partIndexEyebrows = kv.Value.brows;
                    e.partIndexMouthClosed = kv.Value.mClosed;
                    e.partIndexMouthOpen = kv.Value.mOpen;
                    e.eyesClosed = kv.Value.eClosed;
                    e.mouthOpen = kv.Value.mOpenFlag;
                }
            }
        }

        var specials = ActiveSpecialParts;
        if (specials != null)
        {
            foreach (var kv in snap.Specials)
            {
                if (IsValidItem(specials, kv.Key))
                {
                    var sp = specials[kv.Key];
                    sp.specialPartName = kv.Value.name;
                    sp.partIndexSpecial = kv.Value.partIdx;
                    sp.sortingPartType = kv.Value.sortType;
                    sp.animType = kv.Value.animType;
                    var spExp = sp.GetExpansion();
                    spExp.RequiredHairstyles = new List<RelativeId>(kv.Value.reqHairs);
                    spExp.RequiredOutfits = new List<RelativeId>(kv.Value.reqOutfits);
                }
            }
        }

        _dirtyBodyProps.Remove(_selectedBody);
        _dirtyParts.Remove(_selectedBody);
        _dirtyOutfits.Remove(_selectedBody);
        _dirtyHairstyles.Remove(_selectedBody);
        _dirtyExpressions.Remove(_selectedBody);
        _dirtySpecials.Remove(_selectedBody);

        _dollPreview?.SetGirl(_selectedGirl, bodyOverride: _selectedBody);
        BuildBodyEntries(_selectedGirl);
        RefreshBodyBrowser();
        RefreshPreviewControls();
        RefreshItemList();
        RefreshSelectedInspector();
        UpdateHeaderLabel();
        SetStatus("Reverted all edits on current body.");
    }

    private void ExportBodyJson()
    {
        if (_selectedGirl == null || _selectedBody == null)
        {
            SetStatus("No character body selected.");
            return;
        }

        var saveCharacter = _dirtyCharacters.Contains(_selectedGirl);
        var saveBodyProps = _dirtyBodyProps.Contains(_selectedBody);
        _dirtyParts.TryGetValue(_selectedBody, out var dParts);
        _dirtyOutfits.TryGetValue(_selectedBody, out var dOutfits);
        _dirtyHairstyles.TryGetValue(_selectedBody, out var dHairs);
        _dirtyExpressions.TryGetValue(_selectedBody, out var dExprs);
        _dirtySpecials.TryGetValue(_selectedBody, out var dSpecials);

        var total = (saveCharacter ? 1 : 0) + (saveBodyProps ? 1 : 0) + (dParts?.Count ?? 0) + (dOutfits?.Count ?? 0) + (dHairs?.Count ?? 0) + (dExprs?.Count ?? 0) + (dSpecials?.Count ?? 0);
        if (total == 0)
        {
            SetStatus("No modified entries on current character/body to export.");
            return;
        }

        var path = GirlFileManager.SaveBodyOverridesToFile(
            _selectedGirl,
            _selectedGirlId,
            _selectedBody,
            _selectedBodyId,
            saveCharacter,
            saveBodyProps,
            dParts,
            dOutfits,
            dHairs,
            dExprs,
            dSpecials,
            Plugin.OverridesGirlsDir);

        SetStatus($"Exported {total} modified entry(s) to: {path}");
    }

    private string FormatPartRowLabel(int idx, GirlPartSubDefinition p)
    {
        var name = string.IsNullOrWhiteSpace(p.partName) ? "(unnamed)" : p.partName;
        var mark = _selectedBody != null && _dirtyParts.TryGetValue(_selectedBody, out var s) && s.Contains(idx) ? " *" : "";
        return $"#{idx} [{p.partType}] {name}  ({p.x}, {p.y}){mark}";
    }

    private string FormatOutfitRowLabel(int idx, GirlOutfitSubDefinition o)
    {
        var name = string.IsNullOrWhiteSpace(o.outfitName) ? "(unnamed)" : o.outfitName;
        var mark = _selectedBody != null && _dirtyOutfits.TryGetValue(_selectedBody, out var s) && s.Contains(idx) ? " *" : "";
        return $"#{idx} {name}  (Part #{o.partIndexOutfit}){mark}";
    }

    private string FormatHairstyleRowLabel(int idx, GirlHairstyleSubDefinition h)
    {
        var name = string.IsNullOrWhiteSpace(h.hairstyleName) ? "(unnamed)" : h.hairstyleName;
        var mark = _selectedBody != null && _dirtyHairstyles.TryGetValue(_selectedBody, out var s) && s.Contains(idx) ? " *" : "";
        return $"#{idx} {name}  (F:{h.partIndexFronthair} B:{h.partIndexBackhair}){mark}";
    }

    private string FormatExpressionRowLabel(int idx, GirlExpressionSubDefinition e)
    {
        var mark = _selectedBody != null && _dirtyExpressions.TryGetValue(_selectedBody, out var s) && s.Contains(idx) ? " *" : "";
        return $"#{idx} [{e.expressionType}]{(e.eyesClosed ? " (Closed)" : "")}  (Eyes:{e.partIndexEyes} Brows:{e.partIndexEyebrows}){mark}";
    }

    private string FormatSpecialRowLabel(int idx, GirlSpecialPartSubDefinition sp)
    {
        var name = string.IsNullOrWhiteSpace(sp.specialPartName) ? "(unnamed)" : sp.specialPartName;
        var mark = _selectedBody != null && _dirtySpecials.TryGetValue(_selectedBody, out var s) && s.Contains(idx) ? " *" : "";
        return $"#{idx} [{sp.sortingPartType}] {name} (Part #{sp.partIndexSpecial}){mark}";
    }

    private void MarkCharacterDirty()
    {
        if (_selectedGirl != null)
        {
            _dirtyCharacters.Add(_selectedGirl);
            UpdateHeaderLabel();
        }
    }

    private void MarkBodyPropsDirty(GirlBodySubDefinition body)
    {
        if (body != null) _dirtyBodyProps.Add(body);
    }

    private void MarkPartDirty(GirlBodySubDefinition body, int idx, GirlPartSubDefinition p)
    {
        if (body == null) return;
        if (!_dirtyParts.TryGetValue(body, out var set)) _dirtyParts[body] = set = new HashSet<int>();
        if (_baselines.TryGetValue(body, out var snap) && snap.Parts.TryGetValue(idx, out var b)
            && b.name == p.partName && b.type == p.partType && b.x == p.x && b.y == p.y
            && b.mirrorIdx == p.mirroredPartIndex && b.altIdx == p.altPartIndex)
            set.Remove(idx);
        else
            set.Add(idx);
    }

    private void MarkOutfitDirty(GirlBodySubDefinition body, int idx, GirlOutfitSubDefinition o)
    {
        if (body == null) return;
        if (!_dirtyOutfits.TryGetValue(body, out var set)) _dirtyOutfits[body] = set = new HashSet<int>();
        var exp = o.GetExpansion();
        if (_baselines.TryGetValue(body, out var snap) && snap.Outfits.TryGetValue(idx, out var b)
            && b.name == o.outfitName && b.partIdx == o.partIndexOutfit && b.pairHair == o.pairHairstyleIndex
            && b.tight == o.tightlyPaired && b.hideNipples == o.hideNipples
            && b.nsfw == exp.IsNSFW && b.code == exp.IsCodeUnlocked && b.purchased == exp.IsPurchased && b.hideSpec == exp.HideSpecial)
            set.Remove(idx);
        else
            set.Add(idx);
    }

    private void MarkHairstyleDirty(GirlBodySubDefinition body, int idx, GirlHairstyleSubDefinition h)
    {
        if (body == null) return;
        if (!_dirtyHairstyles.TryGetValue(body, out var set)) _dirtyHairstyles[body] = set = new HashSet<int>();
        var exp = h.GetExpansion();
        if (_baselines.TryGetValue(body, out var snap) && snap.Hairstyles.TryGetValue(idx, out var b)
            && b.name == h.hairstyleName && b.frontIdx == h.partIndexFronthair && b.backIdx == h.partIndexBackhair
            && b.pairOutfit == h.pairOutfitIndex && b.tight == h.tightlyPaired && b.hideSpecials == h.hideSpecials
            && b.nsfw == exp.IsNSFW && b.code == exp.IsCodeUnlocked && b.purchased == exp.IsPurchased && b.hideSpec == exp.HideSpecial)
            set.Remove(idx);
        else
            set.Add(idx);
    }

    private void MarkExpressionDirty(GirlBodySubDefinition body, int idx, GirlExpressionSubDefinition e)
    {
        if (body == null) return;
        if (!_dirtyExpressions.TryGetValue(body, out var set)) _dirtyExpressions[body] = set = new HashSet<int>();
        if (_baselines.TryGetValue(body, out var snap) && snap.Expressions.TryGetValue(idx, out var b)
            && b.type == e.expressionType && b.eyes == e.partIndexEyes && b.glow == e.partIndexEyesGlow
            && b.brows == e.partIndexEyebrows && b.mClosed == e.partIndexMouthClosed && b.mOpen == e.partIndexMouthOpen
            && b.eClosed == e.eyesClosed && b.mOpenFlag == e.mouthOpen)
            set.Remove(idx);
        else
            set.Add(idx);
    }

    private void MarkSpecialDirty(GirlBodySubDefinition body, int idx, GirlSpecialPartSubDefinition sp)
    {
        if (body == null) return;
        if (!_dirtySpecials.TryGetValue(body, out var set)) _dirtySpecials[body] = set = new HashSet<int>();
        var spExp = sp.GetExpansion();
        var reqH = spExp.RequiredHairstyles ?? new List<RelativeId>();
        var reqO = spExp.RequiredOutfits ?? new List<RelativeId>();
        if (_baselines.TryGetValue(body, out var snap) && snap.Specials.TryGetValue(idx, out var b)
            && b.name == sp.specialPartName && b.partIdx == sp.partIndexSpecial && b.sortType == sp.sortingPartType
            && b.animType == sp.animType && b.reqHairs.SequenceEqual(reqH) && b.reqOutfits.SequenceEqual(reqO))
            set.Remove(idx);
        else
            set.Add(idx);
    }

    private bool IsBodyDirty(GirlBodySubDefinition body)
    {
        if (body == null) return false;
        return _dirtyBodyProps.Contains(body)
               || (_dirtyParts.TryGetValue(body, out var p) && p.Count > 0)
               || (_dirtyOutfits.TryGetValue(body, out var o) && o.Count > 0)
               || (_dirtyHairstyles.TryGetValue(body, out var h) && h.Count > 0)
               || (_dirtyExpressions.TryGetValue(body, out var e) && e.Count > 0)
               || (_dirtySpecials.TryGetValue(body, out var sp) && sp.Count > 0);
    }

    private void UpdateHeaderLabel()
    {
        if (_headerLabel == null) return;
        if (_selectedGirl == null)
        {
            _headerLabel.text = "No Character Selected";
            return;
        }

        var bName = _selectedBody != null
            ? (string.IsNullOrWhiteSpace(_selectedBody.BodyName) ? _selectedBodyId.ToString() : _selectedBody.BodyName)
            : "(no body)";
        var dirty = _dirtyCharacters.Contains(_selectedGirl) || IsBodyDirty(_selectedBody);
        _headerLabel.text = $"[{_selectedGirlId}] {_selectedGirl.girlName} / {bName}{(dirty ? " *" : "")}";
    }

    private void SetStatus(string msg)
    {
        if (_statusLabel != null) _statusLabel.text = msg;
    }

    private void Close()
    {
        CloseQuestionLineEditor();
        if (_titleCanvas != null)
        {
            _titleCanvas.canvasLocked = false;
        }
        _activeInstance = null;
        Destroy(gameObject);
    }

    private static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            Destroy(t.GetChild(i).gameObject);
        }
    }
}
