using System;
using System.Collections.Generic;
using System.Linq;
using DataLoader.Cutscenes.Registry;
using Hp2BaseMod.JsonData.Cutscenes;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DataLoader.Cutscenes.Ui;

/// <summary>
/// Full-screen Cutscene Editor overlay opened from the Title Screen:
/// - Left column: Collapsible Cutscene Browser with per-mod source filter
/// - Right top: Horizontal Step Strip with drag-to-reorder step cards (name/summary on top, buttons underneath)
/// - Right bottom: Expanded Step Inspector
/// </summary>
public class CutsceneEditorOverlay : MonoBehaviour
{
    private enum BrowserFilterMode
    {
        All,
        Modified,
        BySource
    }

    private sealed class SourceFilterOption
    {
        public BrowserFilterMode Mode;
        public int SourceId;
        public string Label;
    }

    private sealed class BreadcrumbEntry
    {
        public string Label;
        public List<CutsceneStepSubDefinition> Steps;
        public int SavedSelectedIndex = -1;
    }

    private static CutsceneEditorOverlay _activeInstance;

    private UiTitleCanvas _titleCanvas;
    private CutsceneStepRegistry _registry;

    private readonly HashSet<CutsceneDefinition> _modifiedInSession = new();
    private readonly List<BreadcrumbEntry> _breadcrumbs = new();
    private readonly List<StepCardRef> _stepCards = new();

    private sealed class StepCardRef
    {
        public int Index;
        public CutsceneStepSubDefinition Step;
        public RectTransform Rect;
        public Image Bg;
        public Text HeaderLabel;
        public StepCardDragHandler DragHandler;
    }

    private CutsceneDefinition _selectedCutscene;
    private CutsceneJson _workingCopy;
    private List<CutsceneStepSubDefinition> _workingRootSteps = new();
    private int _selectedStepIndex = -1;
    private bool _isDirty;

    private bool _browserCollapsed;
    private bool _dollPreviewCollapsed;
    private string _searchQuery = string.Empty;
    private List<SourceFilterOption> _sourceFilterOptions = new();
    private int _selectedFilterIndex;

    private Text _headerCutsceneLabel;
    private Text _statusLabel;
    private Dropdown _cleanUpDropdown;
    private InputField _cutsceneNameInput;
    private Text _expansionIdLabel;
    private Dropdown _insertStyleDropdown;
    private InputField _loadPriorityInput;
    private Button _playCutsceneBtn;
    private Text _playCutsceneBtnLabel;
    private Image _playCutsceneBtnBg;
    private GameObject _leftColumn;
    private GameObject _browserPanel;
    private DollPreviewView _dollPreview;
    private CutscenePlaybackRunner _playbackRunner;
    private RectTransform _browserContent;
    private RectTransform _breadcrumbBar;
    private RectTransform _stepListContent;
    private RectTransform _inspectorContent;
    private GameObject _addStepModal;

    private ICutsceneStepEditorUi _activeInspectorUi;
    private CutsceneEditorContext _context;

    public static void Open(UiTitleCanvas titleCanvas, CutsceneStepRegistry registry)
    {
        if (_activeInstance != null) return;

        var go = new GameObject("DataLoader_CutsceneEditorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = go.AddComponent<CutsceneEditorOverlay>();
        _activeInstance = overlay;
        overlay.Initialize(titleCanvas, registry);
    }

    private void Initialize(UiTitleCanvas titleCanvas, CutsceneStepRegistry registry)
    {
        _titleCanvas = titleCanvas;
        _registry = registry ?? Plugin.StepRegistry;
        _playbackRunner = gameObject.AddComponent<CutscenePlaybackRunner>();

        if (_titleCanvas != null)
        {
            _titleCanvas.canvasLocked = true;
        }

        _context = new CutsceneEditorContext
        {
            MarkDirty = MarkDirty,
            RefreshStepList = RefreshStepList,
            PushStepList = PushStepList,
            FormatGirlName = g => g != null ? g.girlName : "(none)",
            FormatCutsceneName = c => c != null ? c.name : "(none)"
        };

        BuildLayout();
        _context.DollPreview = _dollPreview;
        RefreshBrowser();

        try
        {
            var first = Game.Data?.Cutscenes?.GetAll()?.FirstOrDefault();
            if (first != null)
            {
                SelectCutscene(first);
            }
        }
        catch (Exception ex)
        {
            ModInterface.Log.Error($"DataLoader: Error selecting initial cutscene: {ex}");
            SetStatus($"Error loading initial cutscene: {ex.Message}");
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
        BuildCutsceneMetaBar(backdrop.transform);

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

        // Right workspace: Horizontal Step Strip on top, full-width Step Inspector below
        var rightArea = new GameObject("RightWorkspace", typeof(RectTransform), typeof(VerticalLayoutGroup));
        rightArea.transform.SetParent(body.transform, false);
        var rightLe = rightArea.AddComponent<LayoutElement>();
        rightLe.flexibleWidth = 1f;
        rightLe.minWidth = 600f;
        var rightVlg = rightArea.GetComponent<VerticalLayoutGroup>();
        rightVlg.spacing = 6;
        rightVlg.childControlWidth = true;
        rightVlg.childControlHeight = true;
        rightVlg.childForceExpandWidth = true;
        rightVlg.childForceExpandHeight = false;

        BuildHorizontalStepStrip(rightArea.transform);
        BuildInspectorPanel(rightArea.transform);

        _statusLabel = UiFactory.CreateText("StatusBar", backdrop.transform, "Ready", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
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
            UpdateLeftColumnVisibility();
        }, UiFactory.BgButton, 12, 72f, 28f);

        UiFactory.CreateButton("ToggleDoll", bar.transform, "Doll", () =>
        {
            _dollPreviewCollapsed = !_dollPreviewCollapsed;
            UpdateLeftColumnVisibility();
        }, UiFactory.BgButton, 12, 54f, 28f);

        _headerCutsceneLabel = UiFactory.CreateText("CutsceneLabel", bar.transform, "No Cutscene Selected", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        _headerCutsceneLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        var cuLabel = UiFactory.CreateText("CleanUpLbl", bar.transform, "CleanUp:", 12, TextAnchor.MiddleRight, UiFactory.TextMuted);
        cuLabel.gameObject.AddComponent<LayoutElement>().preferredWidth = 60f;

        var cuNames = Enum.GetNames(typeof(CutsceneCleanUpType));
        var cuValues = (CutsceneCleanUpType[])Enum.GetValues(typeof(CutsceneCleanUpType));
        _cleanUpDropdown = UiFactory.CreateDropdown("CleanUpDd", bar.transform, cuNames, 0, idx =>
        {
            if (_workingCopy != null)
            {
                _workingCopy.CleanUpType = cuValues[idx];
                MarkDirty();
            }
        }, 28f);
        _cleanUpDropdown.gameObject.AddComponent<LayoutElement>().preferredWidth = 120f;

        _playCutsceneBtn = UiFactory.CreateButton("PlayCutsceneBtn", bar.transform, "Play Cutscene", ToggleCutscenePlayback, UiFactory.BgButtonAccent, 12, 108f, 28f);
        _playCutsceneBtnLabel = _playCutsceneBtn.GetComponentInChildren<Text>();
        _playCutsceneBtnBg = _playCutsceneBtn.GetComponent<Image>();

        UiFactory.CreateButton("ApplyBtn", bar.transform, "Apply (Session)", ApplyToMemory, UiFactory.BgButtonAccent, 12, 118f, 28f);
        UiFactory.CreateButton("ExportBtn", bar.transform, "Export JSON", ExportJson, UiFactory.BgButtonAccent, 12, 98f, 28f);
        UiFactory.CreateButton("RevertBtn", bar.transform, "Revert", () =>
        {
            if (_selectedCutscene != null) SelectCutscene(_selectedCutscene);
        }, UiFactory.BgButton, 12, 68f, 28f);
        UiFactory.CreateButton("CloseBtn", bar.transform, "Close [X]", Close, UiFactory.BgButtonDanger, 12, 78f, 28f);
    }

    private void BuildCutsceneMetaBar(Transform parent)
    {
        var meta = UiFactory.CreatePanel("CutsceneMetaBar", parent, UiFactory.BgPanel);
        var mLe = meta.AddComponent<LayoutElement>();
        mLe.minHeight = 28f;
        mLe.preferredHeight = 28f;
        mLe.flexibleHeight = 0f;

        var hlg = meta.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 2, 2);
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("NameLbl", meta.transform, "Name:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 42f;
        _cutsceneNameInput = UiFactory.CreateInputField("NameInput", meta.transform, string.Empty, s =>
        {
            if (_workingCopy != null)
            {
                _workingCopy.Name = s;
                MarkDirty();
            }
        }, false, 24f, "Cutscene name");
        _cutsceneNameInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateText("ExpLbl", meta.transform, "Expansion ID:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 88f;
        _expansionIdLabel = UiFactory.CreateText("ExpVal", meta.transform, "-", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
        _expansionIdLabel.gameObject.AddComponent<LayoutElement>().preferredWidth = 220f;

        UiFactory.CreateText("StyleLbl", meta.transform, "InsertStyle:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 74f;
        var styleNames = Enum.GetNames(typeof(InsertStyle));
        var styleVals = (InsertStyle[])Enum.GetValues(typeof(InsertStyle));
        _insertStyleDropdown = UiFactory.CreateDropdown("InsertStyleDd", meta.transform, styleNames, 0, idx =>
        {
            if (_workingCopy != null)
            {
                _workingCopy.InsertStyle = styleVals[idx];
                MarkDirty();
            }
        }, 24f);
        _insertStyleDropdown.gameObject.AddComponent<LayoutElement>().preferredWidth = 98f;

        UiFactory.CreateText("PrioLbl", meta.transform, "Priority:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 52f;
        _loadPriorityInput = UiFactory.CreateInputField("PrioInput", meta.transform, "0", s =>
        {
            if (_workingCopy != null && int.TryParse(s, out var prio))
            {
                _workingCopy.LoadPriority = prio;
                MarkDirty();
            }
        }, false, 24f, "0");
        _loadPriorityInput.gameObject.AddComponent<LayoutElement>().preferredWidth = 56f;
    }

    private void UpdateLeftColumnVisibility()
    {
        if (_browserPanel != null) _browserPanel.SetActive(!_browserCollapsed);
        if (_dollPreview?.Root != null) _dollPreview.Root.SetActive(!_dollPreviewCollapsed);
        if (_leftColumn != null) _leftColumn.SetActive(!_browserCollapsed || !_dollPreviewCollapsed);
    }

    private void BuildLeftColumn(Transform parent)
    {
        _leftColumn = new GameObject("LeftColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _leftColumn.transform.SetParent(parent, false);
        var colLe = _leftColumn.AddComponent<LayoutElement>();
        colLe.preferredWidth = 315f;
        colLe.minWidth = 255f;
        colLe.flexibleWidth = 0f;

        var colVlg = _leftColumn.GetComponent<VerticalLayoutGroup>();
        colVlg.spacing = 6;
        colVlg.childControlWidth = true;
        colVlg.childControlHeight = true;
        colVlg.childForceExpandWidth = true;
        colVlg.childForceExpandHeight = false;

        BuildBrowserPanel(_leftColumn.transform);

        _dollPreview = new DollPreviewView();
        _dollPreview.BuildUi(_leftColumn.transform);
    }

    private void BuildBrowserPanel(Transform parent)
    {
        _browserPanel = UiFactory.CreatePanel("BrowserPanel", parent, UiFactory.BgPanel);
        var le = _browserPanel.AddComponent<LayoutElement>();
        le.minHeight = 0f;
        le.preferredHeight = 0f;
        le.flexibleHeight = 1f;

        var vlg = _browserPanel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        UiFactory.CreateText("BrowserTitle", _browserPanel.transform, "Cutscenes", 15, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        UiFactory.CreateInputField("SearchInput", _browserPanel.transform, string.Empty, s =>
        {
            _searchQuery = s ?? string.Empty;
            RefreshBrowser();
        }, false, 28f, "Search name, ID, or mod...");

        BuildSourceFilterOptions();
        UiFactory.CreateDropdown("FilterDd", _browserPanel.transform,
            _sourceFilterOptions.Select(o => o.Label).ToList(), 0, idx =>
            {
                _selectedFilterIndex = idx;
                RefreshBrowser();
            }, 28f);

        var (scroll, content) = UiFactory.CreateScrollView("BrowserScroll", _browserPanel.transform);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        _browserContent = content;
    }

    private void BuildHorizontalStepStrip(Transform parent)
    {
        var panel = UiFactory.CreatePanel("HorizontalStepStrip", parent, UiFactory.BgPanel);
        var le = panel.AddComponent<LayoutElement>();
        le.minHeight = 148f;
        le.preferredHeight = 148f;
        le.flexibleHeight = 0f;

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 6, 6);
        vlg.spacing = 5;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Top row of strip: Breadcrumbs + Drag hint
        var topRow = new GameObject("StepStripHeader", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        topRow.transform.SetParent(panel.transform, false);
        var topRowLe = topRow.AddComponent<LayoutElement>();
        topRowLe.minHeight = 26f;
        topRowLe.preferredHeight = 26f;
        topRowLe.flexibleHeight = 0f;
        var topHlg = topRow.GetComponent<HorizontalLayoutGroup>();
        topHlg.spacing = 6;
        topHlg.childControlWidth = true;
        topHlg.childControlHeight = true;
        topHlg.childForceExpandWidth = false;

        var breadcrumbPanel = new GameObject("BreadcrumbBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        breadcrumbPanel.transform.SetParent(topRow.transform, false);
        breadcrumbPanel.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var bHlg = breadcrumbPanel.GetComponent<HorizontalLayoutGroup>();
        bHlg.spacing = 4;
        bHlg.childControlWidth = true;
        bHlg.childControlHeight = true;
        bHlg.childForceExpandWidth = false;
        _breadcrumbBar = breadcrumbPanel.GetComponent<RectTransform>();

        UiFactory.CreateText("DragHint", topRow.transform, "(Drag step cards horizontally to reorder)", 11, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 240f;

        // Row holding Horizontal ScrollView + "+ Add Step" button on the right
        var stripRow = new GameObject("StepStripRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        stripRow.transform.SetParent(panel.transform, false);
        var stripRowLe = stripRow.AddComponent<LayoutElement>();
        stripRowLe.flexibleHeight = 1f;
        stripRowLe.minHeight = 0f;
        var stripRowHlg = stripRow.GetComponent<HorizontalLayoutGroup>();
        stripRowHlg.spacing = 6;
        stripRowHlg.childControlWidth = true;
        stripRowHlg.childControlHeight = true;
        stripRowHlg.childForceExpandWidth = false;
        stripRowHlg.childForceExpandHeight = true;

        // Horizontal ScrollView for step cards with visible scrollbar
        var scrollGo = UiFactory.CreatePanel("StepScroll", stripRow.transform, UiFactory.BgInput);
        scrollGo.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var scroll = scrollGo.AddComponent<ScrollRect>();
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.scrollSensitivity = 48f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        var viewport = UiFactory.CreatePanel("Viewport", scrollGo.transform, new Color(0, 0, 0, 0));
        viewport.AddComponent<RectMask2D>();
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(0f, 12f);
        vpRt.offsetMax = Vector2.zero;

        var hScrollbar = UiFactory.CreateScrollbar("HScrollbar", scrollGo.transform, Scrollbar.Direction.LeftToRight, 10f, isVertical: false);

        var content = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        _stepListContent = content.GetComponent<RectTransform>();
        _stepListContent.anchorMin = new Vector2(0f, 0f);
        _stepListContent.anchorMax = new Vector2(0f, 1f);
        _stepListContent.pivot = new Vector2(0f, 0.5f);
        _stepListContent.offsetMin = Vector2.zero;
        _stepListContent.offsetMax = Vector2.zero;
        _stepListContent.anchoredPosition = Vector2.zero;

        var cHlg = content.GetComponent<HorizontalLayoutGroup>();
        cHlg.padding = new RectOffset(6, 6, 4, 4);
        cHlg.spacing = 6f;
        cHlg.childControlWidth = true;
        cHlg.childControlHeight = true;
        cHlg.childForceExpandWidth = false;
        cHlg.childForceExpandHeight = true;

        var csf = content.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = vpRt;
        scroll.content = _stepListContent;
        scroll.horizontalScrollbar = hScrollbar;
        scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        var addBtn = UiFactory.CreateButton("AddStepBtn", stripRow.transform, "+ Add\nStep", ShowAddStepPicker, UiFactory.BgButtonAccent, 13, 92f, 90f);
        var addLe = addBtn.GetComponent<LayoutElement>();
        addLe.flexibleHeight = 1f;
    }

    private void BuildInspectorPanel(Transform parent)
    {
        var panel = UiFactory.CreatePanel("InspectorPanel", parent, UiFactory.BgPanel);
        var le = panel.AddComponent<LayoutElement>();
        le.flexibleHeight = 1f;
        le.minHeight = 0f;

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        UiFactory.CreateText("InspectorTitle", panel.transform, "Step Inspector", 15, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var (scroll, content) = UiFactory.CreateScrollView("InspectorScroll", panel.transform);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        _inspectorContent = content;
    }

    private void BuildSourceFilterOptions()
    {
        _sourceFilterOptions = new List<SourceFilterOption>
        {
            new() { Mode = BrowserFilterMode.All, Label = "All Sources" },
            new() { Mode = BrowserFilterMode.Modified, Label = "Modified in Session" }
        };

        var all = Game.Data?.Cutscenes?.GetAll();
        if (all == null) return;

        var sourceIds = new HashSet<int>();
        foreach (var cs in all)
        {
            if (cs == null) continue;
            sourceIds.Add(ModInterface.Data.GetDataId(cs).SourceId);
        }

        if (sourceIds.Contains(-1))
        {
            _sourceFilterOptions.Add(new SourceFilterOption
            {
                Mode = BrowserFilterMode.BySource,
                SourceId = -1,
                Label = "Base Game (HP2)"
            });
        }

        foreach (var sid in sourceIds.Where(s => s != -1).OrderBy(SafeGetSourceGuid))
        {
            _sourceFilterOptions.Add(new SourceFilterOption
            {
                Mode = BrowserFilterMode.BySource,
                SourceId = sid,
                Label = SafeGetSourceGuid(sid)
            });
        }
    }

    private void RefreshBrowser()
    {
        if (_browserContent == null) return;
        ClearChildren(_browserContent);

        var all = Game.Data?.Cutscenes?.GetAll();
        if (all == null) return;

        var activeFilter = (_selectedFilterIndex >= 0 && _selectedFilterIndex < _sourceFilterOptions.Count)
            ? _sourceFilterOptions[_selectedFilterIndex]
            : null;

        foreach (var cs in all)
        {
            if (cs == null) continue;
            var id = ModInterface.Data.GetDataId(cs);
            var sourceGuid = SafeGetSourceGuid(id.SourceId);

            if (activeFilter != null)
            {
                if (activeFilter.Mode == BrowserFilterMode.Modified && !_modifiedInSession.Contains(cs)) continue;
                if (activeFilter.Mode == BrowserFilterMode.BySource && id.SourceId != activeFilter.SourceId) continue;
            }

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                var q = _searchQuery.Trim();
                var matches = (cs.name?.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                              || id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                              || sourceGuid.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!matches) continue;
            }

            var isSel = cs == _selectedCutscene;
            var label = $"[{id}] {cs.name} ({cs.steps?.Count ?? 0})";
            var captured = cs;
            var btn = UiFactory.CreateButton($"Cs_{id}", _browserContent, label, () => SelectCutscene(captured),
                isSel ? UiFactory.BgButtonAccent : UiFactory.BgRow, 12, null, 28f);
            btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
        }
    }

    private void SelectCutscene(CutsceneDefinition cs)
    {
        StopCutscenePlayback(silent: true);
        _selectedCutscene = cs;
        _workingCopy = CutsceneJson.FromDefinition(cs);
        _workingRootSteps = CutsceneStepCloner.CloneList(cs?.steps);

        _breadcrumbs.Clear();
        _breadcrumbs.Add(new BreadcrumbEntry { Label = "Root", Steps = _workingRootSteps });
        _selectedStepIndex = _workingRootSteps.Count > 0 ? 0 : -1;
        _isDirty = false;

        if (_cleanUpDropdown != null && _workingCopy.CleanUpType.HasValue)
        {
            _cleanUpDropdown.SetValueWithoutNotify((int)_workingCopy.CleanUpType.Value);
        }

        if (_cutsceneNameInput != null)
        {
            _cutsceneNameInput.SetTextWithoutNotify(_workingCopy?.Name ?? string.Empty);
        }

        if (_expansionIdLabel != null)
        {
            if (cs != null)
            {
                var expId = cs.GetExpansion()?.Id ?? ModInterface.Data.GetDataId(cs);
                var srcGuid = SafeGetSourceGuid(expId.SourceId);
                _expansionIdLabel.text = $"{expId} ({srcGuid})";
            }
            else
            {
                _expansionIdLabel.text = "-";
            }
        }

        if (_insertStyleDropdown != null && _workingCopy != null)
        {
            var styleVals = (InsertStyle[])Enum.GetValues(typeof(InsertStyle));
            var sIdx = Array.IndexOf(styleVals, _workingCopy.InsertStyle);
            if (sIdx >= 0) _insertStyleDropdown.SetValueWithoutNotify(sIdx);
        }

        if (_loadPriorityInput != null && _workingCopy != null)
        {
            _loadPriorityInput.SetTextWithoutNotify(_workingCopy.LoadPriority.ToString());
        }

        UpdateHeaderLabel();
        RefreshBrowser();
        RefreshStepList();
        RefreshInspector();
    }

    private List<CutsceneStepSubDefinition> ActiveSteps
        => _breadcrumbs.Count > 0 ? _breadcrumbs[_breadcrumbs.Count - 1].Steps : _workingRootSteps;

    private void PushStepList(string label, List<CutsceneStepSubDefinition> steps)
    {
        if (_breadcrumbs.Count > 0)
        {
            _breadcrumbs[_breadcrumbs.Count - 1].SavedSelectedIndex = _selectedStepIndex;
        }
        _breadcrumbs.Add(new BreadcrumbEntry { Label = label, Steps = steps });
        _selectedStepIndex = steps.Count > 0 ? 0 : -1;
        RefreshStepList();
        RefreshInspector();
    }

    private void PopStepList()
    {
        if (_breadcrumbs.Count <= 1) return;
        _breadcrumbs.RemoveAt(_breadcrumbs.Count - 1);
        var restored = _breadcrumbs[_breadcrumbs.Count - 1].SavedSelectedIndex;
        _selectedStepIndex = (restored >= 0 && restored < ActiveSteps.Count)
            ? restored
            : (ActiveSteps.Count > 0 ? 0 : -1);
        RefreshStepList();
        RefreshInspector();
    }

    private void RefreshStepList()
    {
        if (_breadcrumbBar != null)
        {
            ClearChildren(_breadcrumbBar);
            if (_breadcrumbs.Count > 1)
            {
                UiFactory.CreateButton("BackBtn", _breadcrumbBar, "<- Back", PopStepList, UiFactory.BgButtonAccent, 12, 76f, 24f);
            }

            for (int i = 0; i < _breadcrumbs.Count; i++)
            {
                var idx = i;
                var entry = _breadcrumbs[i];
                UiFactory.CreateButton($"Bc_{i}", _breadcrumbBar, i == 0 ? entry.Label : $"> {entry.Label}", () =>
                {
                    while (_breadcrumbs.Count > idx + 1)
                    {
                        _breadcrumbs.RemoveAt(_breadcrumbs.Count - 1);
                    }
                    var restored = _breadcrumbs[_breadcrumbs.Count - 1].SavedSelectedIndex;
                    _selectedStepIndex = (restored >= 0 && restored < ActiveSteps.Count)
                        ? restored
                        : (ActiveSteps.Count > 0 ? 0 : -1);
                    RefreshStepList();
                    RefreshInspector();
                }, i == _breadcrumbs.Count - 1 ? UiFactory.BgButtonAccent : UiFactory.BgButton, 12, null, 24f);
            }
        }

        if (_stepListContent == null) return;
        ClearChildren(_stepListContent);
        _stepCards.Clear();

        var steps = ActiveSteps;
        if (steps == null) return;

        for (int i = 0; i < steps.Count; i++)
        {
            var idx = i;
            var step = steps[i];
            var desc = _registry.Resolve(step);
            var isSel = idx == _selectedStepIndex;

            var cardGo = UiFactory.CreatePanel($"StepCard_{i}", _stepListContent, isSel ? UiFactory.BgRowSelected : UiFactory.BgRow);
            var cardLe = cardGo.AddComponent<LayoutElement>();
            cardLe.preferredWidth = 172f;
            cardLe.minWidth = 172f;

            var cardVlg = cardGo.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(6, 6, 4, 4);
            cardVlg.spacing = 4;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            // Top: Step Name + Summary (clickable + draggable horizontally)
            var titleStr = FormatStepCardTitle(idx, step, desc);
            var titleTxt = UiFactory.CreateText("Name", cardGo.transform, titleStr, 11, TextAnchor.UpperLeft,
                step.skipStep ? UiFactory.TextMuted : UiFactory.TextPrimary, FontStyle.Bold);
            titleTxt.verticalOverflow = VerticalWrapMode.Truncate;
            titleTxt.raycastTarget = false;
            var titleLe = titleTxt.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleHeight = 1f;
            titleLe.minHeight = 28f;

            // Underneath: Buttons row (Skip, Dup, Del — no reorder buttons)
            var btnRow = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(cardGo.transform, false);
            var btnRowLe = btnRow.AddComponent<LayoutElement>();
            btnRowLe.preferredHeight = 26f;
            btnRowLe.minHeight = 26f;
            btnRowLe.flexibleHeight = 0f;
            var btnHlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            btnHlg.spacing = 4;
            btnHlg.childControlWidth = true;
            btnHlg.childControlHeight = true;
            btnHlg.childForceExpandWidth = false;

            var cardRef = new StepCardRef
            {
                Index = idx,
                Step = step,
                Rect = cardGo.GetComponent<RectTransform>(),
                Bg = cardGo.GetComponent<Image>(),
                HeaderLabel = titleTxt
            };

            var skipBtn = UiFactory.CreateButton("Skip", btnRow.transform, step.skipStep ? "Skipped" : "Skip", () =>
            {
                step.skipStep = !step.skipStep;
                MarkDirty();
                RefreshStepList();
                if (_selectedStepIndex == cardRef.Index) RefreshInspector();
            }, step.skipStep ? new Color(0.55f, 0.42f, 0.20f, 1f) : UiFactory.BgButton, 11, null, 26f);
            skipBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("Dup", btnRow.transform, "Dup", () => DuplicateStep(cardRef.Index), UiFactory.BgButton, 11, 44f, 26f);
            UiFactory.CreateButton("Del", btnRow.transform, "Del", () => DeleteStep(cardRef.Index), UiFactory.BgButtonDanger, 11, 42f, 26f);

            var drag = cardGo.AddComponent<StepCardDragHandler>();
            drag.CardRef = cardRef;
            drag.Container = _stepListContent;
            drag.OnClicked = () =>
            {
                _selectedStepIndex = cardRef.Index;
                RefreshStepList();
                RefreshInspector();
            };
            drag.OnDragStarted = () =>
            {
                cardRef.Bg.color = new Color(0.36f, 0.52f, 0.76f, 1f);
            };
            drag.OnDraggedToTargetIndex = targetIdx => MoveStepLive(cardRef, targetIdx);
            drag.OnDragFinished = () =>
            {
                MarkDirty();
                RefreshStepList();
                RefreshInspector();
            };

            cardRef.DragHandler = drag;
            _stepCards.Add(cardRef);
        }
    }

    private string FormatStepCardTitle(int idx, CutsceneStepSubDefinition step, CutsceneStepDescriptor desc)
    {
        var summary = desc.GetSummary(step);
        if (summary.Length > 34) summary = summary.Substring(0, 34) + "...";
        var prefix = step.skipStep ? "[SKIP] " : string.Empty;
        return $"{prefix}#{idx} {desc.DisplayName}\n{summary}";
    }

    private void MoveStepLive(StepCardRef dragged, int targetIdx)
    {
        var steps = ActiveSteps;
        if (steps == null || dragged == null) return;
        var fromIdx = dragged.Index;
        if (targetIdx < 0 || targetIdx >= steps.Count || targetIdx == fromIdx) return;

        var step = steps[fromIdx];
        steps.RemoveAt(fromIdx);
        steps.Insert(targetIdx, step);

        _stepCards.RemoveAt(fromIdx);
        _stepCards.Insert(targetIdx, dragged);

        dragged.Rect.SetSiblingIndex(targetIdx);
        _selectedStepIndex = targetIdx;

        for (int i = 0; i < _stepCards.Count; i++)
        {
            _stepCards[i].Index = i;
            var d = _registry.Resolve(_stepCards[i].Step);
            _stepCards[i].HeaderLabel.text = FormatStepCardTitle(i, _stepCards[i].Step, d);
        }
    }

    private void DuplicateStep(int idx)
    {
        var steps = ActiveSteps;
        if (steps == null || idx < 0 || idx >= steps.Count) return;
        var clone = CutsceneStepCloner.Clone(steps[idx]);
        steps.Insert(idx + 1, clone);
        _selectedStepIndex = idx + 1;
        MarkDirty();
        RefreshStepList();
        RefreshInspector();
    }

    private void DeleteStep(int idx)
    {
        var steps = ActiveSteps;
        if (steps == null || idx < 0 || idx >= steps.Count) return;
        steps.RemoveAt(idx);
        _selectedStepIndex = Mathf.Clamp(_selectedStepIndex, -1, steps.Count - 1);
        MarkDirty();
        RefreshStepList();
        RefreshInspector();
    }

    private void RefreshInspector()
    {
        StopCutscenePlayback(silent: true);
        _activeInspectorUi?.Unbind();
        _activeInspectorUi = null;
        if (_inspectorContent == null) return;
        ClearChildren(_inspectorContent);

        var steps = ActiveSteps;
        if (steps == null || _selectedStepIndex < 0 || _selectedStepIndex >= steps.Count)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "Select a step to inspect.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        var step = steps[_selectedStepIndex];
        SyncDollPreviewToStep(steps, _selectedStepIndex);
        var desc = _registry.Resolve(step);
        _activeInspectorUi = desc.CreateEditorUi();
        _activeInspectorUi.BuildUi(_inspectorContent, _context);
        _activeInspectorUi.Bind(step);
    }

    private void SyncDollPreviewToStep(List<CutsceneStepSubDefinition> steps, int stepIndex)
    {
        if (_dollPreview == null || steps == null || stepIndex < 0 || stepIndex >= steps.Count) return;

        var step = steps[stepIndex];
        GirlDefinition targetGirl = null;
        int? hairIdx = null;
        int? outfitIdx = null;

        if (step.dollTargetType == CutsceneStepDollTargetType.GIRL_DEFINITION && step.targetGirlDefinition != null)
        {
            targetGirl = step.targetGirlDefinition;
        }
        else if (step.stepType == CutsceneStepType.LOAD_GIRL && step.girlDefinition != null)
        {
            targetGirl = step.girlDefinition;
            if (step.boolValue)
            {
                hairIdx = step.hairstyleIndex;
                outfitIdx = step.outfitIndex;
            }
        }

        if (targetGirl == null)
        {
            // Look backwards for a LOAD_GIRL step matching the orientation or most recent loaded girl
            for (int i = stepIndex; i >= 0; i--)
            {
                var prev = steps[i];
                if (prev.stepType == CutsceneStepType.LOAD_GIRL && prev.girlDefinition != null)
                {
                    if (step.dollTargetType == CutsceneStepDollTargetType.ORIENTATION_TYPE
                        && prev.dollTargetType == CutsceneStepDollTargetType.ORIENTATION_TYPE
                        && prev.targetDollOrientation != step.targetDollOrientation)
                    {
                        continue;
                    }

                    targetGirl = prev.girlDefinition;
                    if (prev.boolValue)
                    {
                        hairIdx = prev.hairstyleIndex;
                        outfitIdx = prev.outfitIndex;
                    }
                    break;
                }
            }
        }

        if (targetGirl != null)
        {
            _dollPreview.SetGirl(targetGirl, hairIdx, outfitIdx, false);
        }

        if (step.stepType == CutsceneStepType.CHANGE_EXPRESSION)
        {
            _dollPreview.SetExpression(step.expressionType, !step.setMood && step.boolValue);
            _dollPreview.ClearSpeech();
        }
        else if (step.stepType != CutsceneStepType.DIALOG_LINE)
        {
            _dollPreview.ClearSpeech();
        }
    }

    private void ShowAddStepPicker()
    {
        if (_addStepModal != null)
        {
            Destroy(_addStepModal);
            _addStepModal = null;
            return;
        }

        _addStepModal = UiFactory.CreatePanel("AddStepModal", transform, new Color(0.08f, 0.09f, 0.11f, 0.96f));
        var rt = _addStepModal.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.25f, 0.15f);
        rt.anchorMax = new Vector2(0.75f, 0.85f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var vlg = _addStepModal.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(12, 12, 12, 12);
        vlg.spacing = 8;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var top = new GameObject("Top", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        top.transform.SetParent(_addStepModal.transform, false);
        var topLe = top.AddComponent<LayoutElement>();
        topLe.minHeight = 32f;
        topLe.preferredHeight = 32f;
        topLe.flexibleHeight = 0f;
        var tHlg = top.GetComponent<HorizontalLayoutGroup>();
        tHlg.childControlWidth = true;
        tHlg.childControlHeight = true;
        tHlg.childForceExpandWidth = false;

        var title = UiFactory.CreateText("Title", top.transform, "Add Cutscene Step", 16, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        UiFactory.CreateButton("ClosePicker", top.transform, "Cancel", () =>
        {
            Destroy(_addStepModal);
            _addStepModal = null;
        }, UiFactory.BgButtonDanger, 12, 80f, 28f);

        var (scroll, content) = UiFactory.CreateScrollView("PickerScroll", _addStepModal.transform);
        var scrollLe = scroll.gameObject.AddComponent<LayoutElement>();
        scrollLe.minHeight = 0f;
        scrollLe.preferredHeight = 0f;
        scrollLe.flexibleHeight = 1f;

        foreach (var group in _registry.GetCreatableDescriptors().GroupBy(d => d.Category))
        {
            UiFactory.CreateText($"Cat_{group.Key}", content, group.Key, 13, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold);
            foreach (var desc in group)
            {
                var captured = desc;
                UiFactory.CreateButton($"Pick_{desc.Id}", content, desc.DisplayName, () =>
                {
                    var newStep = captured.CreateDefaultStep();
                    var steps = ActiveSteps;
                    var insertAt = _selectedStepIndex >= 0 && _selectedStepIndex < steps.Count
                        ? _selectedStepIndex + 1
                        : steps.Count;
                    steps.Insert(insertAt, newStep);
                    _selectedStepIndex = insertAt;
                    Destroy(_addStepModal);
                    _addStepModal = null;
                    MarkDirty();
                    RefreshStepList();
                    RefreshInspector();
                }, UiFactory.BgRow, 13, null, 28f);
            }
        }
    }

    private void ApplyToMemory()
    {
        if (_selectedCutscene == null) return;
        if (_workingCopy != null && !string.IsNullOrWhiteSpace(_workingCopy.Name))
        {
            _selectedCutscene.name = _workingCopy.Name;
        }
        _selectedCutscene.cleanUpType = _workingCopy?.CleanUpType ?? _selectedCutscene.cleanUpType;
        _selectedCutscene.steps = _workingRootSteps.ToList();
        _modifiedInSession.Add(_selectedCutscene);
        _isDirty = false;
        UpdateHeaderLabel();
        RefreshBrowser();
        SetStatus($"Applied changes to '{_selectedCutscene.name}' in memory.");
    }

    private void ExportJson()
    {
        if (_selectedCutscene == null) return;
        ApplyToMemory();
        var exportModel = CutsceneJson.FromDefinition(_selectedCutscene);
        if (_workingCopy != null)
        {
            exportModel.InsertStyle = _workingCopy.InsertStyle;
            exportModel.LoadPriority = _workingCopy.LoadPriority;
        }
        var path = CutsceneFileManager.SaveToFile(exportModel, Plugin.OverridesCutscenesDir);
        SetStatus($"Exported JSON to: {path}");
    }

    private void MarkDirty()
    {
        _isDirty = true;
        UpdateHeaderLabel();
    }

    private void UpdateHeaderLabel()
    {
        if (_headerCutsceneLabel == null) return;
        if (_selectedCutscene == null)
        {
            _headerCutsceneLabel.text = "No Cutscene Selected";
            return;
        }

        var id = ModInterface.Data.GetDataId(_selectedCutscene);
        _headerCutsceneLabel.text = $"[{id}] {_selectedCutscene.name}{(_isDirty ? " *" : "")}";
    }

    private void SetStatus(string msg)
    {
        if (_statusLabel != null) _statusLabel.text = msg;
    }

    private void Close()
    {
        StopCutscenePlayback(silent: true);
        _activeInspectorUi?.Unbind();
        if (_titleCanvas != null)
        {
            _titleCanvas.canvasLocked = false;
        }
        _activeInstance = null;
        Destroy(gameObject);
    }

    private void ToggleCutscenePlayback()
    {
        if (_playbackRunner != null && _playbackRunner.IsPlaying)
        {
            StopCutscenePlayback(silent: false);
        }
        else
        {
            StartCutscenePlayback();
        }
    }

    private void StartCutscenePlayback()
    {
        if (_workingRootSteps == null || _workingRootSteps.Count == 0)
        {
            SetStatus("No steps in cutscene to play.");
            return;
        }

        (_activeInspectorUi as DialogLineStepEditorUi)?.StopPlayback();

        if (_dollPreviewCollapsed)
        {
            _dollPreviewCollapsed = false;
            UpdateLeftColumnVisibility();
        }

        var queue = BuildDialogPlaybackQueue(_workingRootSteps);
        if (queue.Count == 0)
        {
            SetStatus("No playable dialog lines found in this cutscene.");
            return;
        }

        if (_playCutsceneBtnLabel != null) _playCutsceneBtnLabel.text = "Stop";
        if (_playCutsceneBtnBg != null) _playCutsceneBtnBg.color = UiFactory.BgButtonDanger;

        _playbackRunner.StartQueue(
            queue,
            onItemStarted: (idx, total, item) =>
            {
                if (item.IsDialogOptions)
                {
                    HighlightPlayingStepCard(item.Step);
                    SetStatus($"Waiting for choice ({item.Options?.Count ?? 0} options)...");
                    var choices = new List<(string label, Action onPick)>();
                    if (item.Options != null)
                    {
                        for (int oi = 0; oi < item.Options.Count; oi++)
                        {
                            var chosenOpt = item.Options[oi];
                            choices.Add((chosenOpt.Label, () =>
                            {
                                var branchQueue = BuildDialogPlaybackQueue(
                                    chosenOpt.Steps,
                                    CloneSlots(chosenOpt.SlotsSnapshot),
                                    chosenOpt.LastOrientation);
                                _playbackRunner.InsertAndContinue(branchQueue);
                            }));
                        }
                    }
                    _dollPreview?.ShowDialogOptions(choices);
                    return;
                }

                if (item.Speaker != null)
                {
                    _dollPreview?.SetGirl(item.Speaker, item.HairstyleIndex, item.OutfitIndex, false);
                }

                HighlightPlayingStepCard(item.Step);
                var speakerName = item.Speaker != null
                    ? item.Speaker.girlName
                    : (_dollPreview?.CurrentGirl != null ? _dollPreview.CurrentGirl.girlName : "Speaker");
                var previewText = DialogLineHelper.PurifyDialogText(item.RawText);
                if (previewText.Length > 55) previewText = previewText.Substring(0, 55) + "...";
                SetStatus($"Playing ({idx + 1}/{total}) [{speakerName}]: {previewText}");
            },
            onTick: (item, p) =>
            {
                if (_dollPreview == null) return;
                var activeExpr = DialogLineHelper.EvaluateExpressionAtPercent(item.Line, p);
                if (activeExpr != null)
                {
                    _dollPreview.SetExpression(activeExpr.expressionType, activeExpr.eyesClosed);
                }
                else
                {
                    _dollPreview.SetExpression(item.FallbackExpression, item.FallbackEyesClosed);
                }

                var revealed = DialogLineHelper.GetRevealedPurifiedTextAtPercent(item.RawText, p);
                _dollPreview.SetSpeechText(revealed);
                var ch = DialogLineHelper.GetMouthCharAtPercent(item.RawText, p);
                _dollPreview.SetMouthForChar(ch);
            },
            onCompleted: () =>
            {
                RestorePlaybackUi();
                SetStatus("Finished playing cutscene.");
            });
    }

    private void StopCutscenePlayback(bool silent)
    {
        if (_playbackRunner == null || !_playbackRunner.IsPlaying) return;
        _playbackRunner.StopPlayback();
        RestorePlaybackUi();
        if (!silent)
        {
            SetStatus("Cutscene playback stopped.");
        }
    }

    private void RestorePlaybackUi()
    {
        if (_playCutsceneBtnLabel != null) _playCutsceneBtnLabel.text = "Play Cutscene";
        if (_playCutsceneBtnBg != null) _playCutsceneBtnBg.color = UiFactory.BgButtonAccent;
        _dollPreview?.ClearSpeech();
        HighlightPlayingStepCard(null);
    }

    private void HighlightPlayingStepCard(CutsceneStepSubDefinition playingStep)
    {
        for (int i = 0; i < _stepCards.Count; i++)
        {
            var card = _stepCards[i];
            if (card?.Bg == null) continue;
            if (playingStep != null && ReferenceEquals(card.Step, playingStep))
            {
                card.Bg.color = new Color(0.28f, 0.56f, 0.36f, 1f);
            }
            else
            {
                card.Bg.color = card.Index == _selectedStepIndex ? UiFactory.BgRowSelected : UiFactory.BgRow;
            }
        }
    }

    private static Dictionary<DollOrientationType, DollSlotState> CloneSlots(Dictionary<DollOrientationType, DollSlotState> src)
    {
        var copy = new Dictionary<DollOrientationType, DollSlotState>();
        if (src == null) return copy;
        foreach (var kv in src)
        {
            if (kv.Value == null) continue;
            copy[kv.Key] = new DollSlotState
            {
                Girl = kv.Value.Girl,
                Orientation = kv.Value.Orientation,
                HairstyleIndex = kv.Value.HairstyleIndex,
                OutfitIndex = kv.Value.OutfitIndex,
                ExpressionType = kv.Value.ExpressionType,
                EyesClosed = kv.Value.EyesClosed,
                HasExpression = kv.Value.HasExpression
            };
        }
        return copy;
    }

    private static List<QueuedDialogLine> BuildDialogPlaybackQueue(
        List<CutsceneStepSubDefinition> rootSteps,
        Dictionary<DollOrientationType, DollSlotState> initialSlots = null,
        DollOrientationType initialLastOrientation = DollOrientationType.RIGHT)
    {
        var queue = new List<QueuedDialogLine>();
        var slots = initialSlots ?? new Dictionary<DollOrientationType, DollSlotState>();
        var lastOrientation = initialLastOrientation;

        void Walk(List<CutsceneStepSubDefinition> steps)
        {
            if (steps == null) return;
            foreach (var step in steps)
            {
                if (step == null || step.skipStep) continue;

                switch (step.stepType)
                {
                    case CutsceneStepType.BRANCH:
                        if (step.branches != null && step.branches.Count > 0)
                        {
                            var bIdx = Mathf.Clamp(step.editorSelectedBranchIndex, 0, step.branches.Count - 1);
                            var branch = step.branches[bIdx];
                            if ((branch?.steps == null || branch.steps.Count == 0))
                            {
                                branch = step.branches.FirstOrDefault(b => b?.steps != null && b.steps.Count > 0) ?? branch;
                            }
                            Walk(branch?.steps);
                        }
                        break;

                    case CutsceneStepType.RESET_DOLLS:
                        slots.Clear();
                        break;

                    case CutsceneStepType.LOAD_GIRL:
                    {
                        var orient = step.targetDollOrientation;
                        if (step.girlDefinition != null)
                        {
                            slots[orient] = new DollSlotState
                            {
                                Girl = step.girlDefinition,
                                Orientation = orient,
                                HairstyleIndex = step.boolValue ? step.hairstyleIndex : (int?)null,
                                OutfitIndex = step.boolValue ? step.outfitIndex : (int?)null
                            };
                            lastOrientation = orient;
                        }
                        else
                        {
                            slots.Remove(orient);
                        }
                        break;
                    }

                    case CutsceneStepType.CHANGE_EXPRESSION:
                    {
                        var slot = ResolveSlotForStep(step, slots, lastOrientation);
                        if (slot != null)
                        {
                            slot.ExpressionType = step.expressionType;
                            slot.EyesClosed = !step.setMood && step.boolValue;
                            slot.HasExpression = true;
                        }
                        break;
                    }

                    case CutsceneStepType.DIALOG_OPTIONS:
                    {
                        if (step.dialogOptions == null || step.dialogOptions.Count == 0) break;
                        var opts = new List<QueuedDialogOptionChoice>();
                        for (int oi = 0; oi < step.dialogOptions.Count; oi++)
                        {
                            var opt = step.dialogOptions[oi];
                            if (opt == null) continue;
                            var optText = string.IsNullOrWhiteSpace(opt.dialogOptionText)
                                ? (opt.yuri && !string.IsNullOrWhiteSpace(opt.yuriDialogOptionText) ? opt.yuriDialogOptionText : $"Option {oi + 1}")
                                : opt.dialogOptionText;
                            opts.Add(new QueuedDialogOptionChoice
                            {
                                Label = optText,
                                Steps = opt.steps,
                                SlotsSnapshot = CloneSlots(slots),
                                LastOrientation = lastOrientation
                            });
                        }
                        if (opts.Count > 0)
                        {
                            queue.Add(new QueuedDialogLine
                            {
                                Step = step,
                                IsDialogOptions = true,
                                Options = opts
                            });
                        }
                        break;
                    }

                    case CutsceneStepType.DIALOG_LINE:
                    {
                        if (step.dialogLine == null) break;
                        var line = step.dialogLine;
                        var useYuriFallback = string.IsNullOrEmpty(line.dialogText) && line.yuri && !string.IsNullOrEmpty(line.yuriDialogText);
                        var rawText = useYuriFallback ? line.yuriDialogText : (line.dialogText ?? string.Empty);
                        var clip = useYuriFallback ? line.yuriAudioClip : line.audioClip;

                        var slot = ResolveSlotForStep(step, slots, lastOrientation);
                        var speaker = slot?.Girl;
                        var mirrored = (slot?.Orientation ?? step.targetDollOrientation) == DollOrientationType.LEFT;

                        queue.Add(new QueuedDialogLine
                        {
                            Step = step,
                            Speaker = speaker,
                            HairstyleIndex = slot?.HairstyleIndex,
                            OutfitIndex = slot?.OutfitIndex,
                            Mirrored = mirrored,
                            FallbackExpression = slot != null && slot.HasExpression ? slot.ExpressionType : GirlExpressionType.NEUTRAL,
                            FallbackEyesClosed = slot?.EyesClosed ?? false,
                            Line = line,
                            RawText = rawText,
                            AudioClip = clip,
                            Duration = DialogLineHelper.CalculateDuration(rawText, clip)
                        });
                        break;
                    }
                }
            }
        }

        Walk(rootSteps);
        return queue;
    }

    private static DollSlotState ResolveSlotForStep(
        CutsceneStepSubDefinition step,
        Dictionary<DollOrientationType, DollSlotState> slots,
        DollOrientationType lastOrientation)
    {
        if (step.dollTargetType == CutsceneStepDollTargetType.GIRL_DEFINITION && step.targetGirlDefinition != null)
        {
            foreach (var s in slots.Values)
            {
                if (s.Girl == step.targetGirlDefinition)
                {
                    if (step.targetAlt && s.Orientation != DollOrientationType.MIDDLE)
                    {
                        var opposite = s.Orientation == DollOrientationType.LEFT ? DollOrientationType.RIGHT : DollOrientationType.LEFT;
                        if (slots.TryGetValue(opposite, out var altSlot)) return altSlot;
                    }
                    return s;
                }
            }

            return new DollSlotState
            {
                Girl = step.targetGirlDefinition,
                Orientation = step.targetDollOrientation
            };
        }

        if (step.dollTargetType == CutsceneStepDollTargetType.ORIENTATION_TYPE)
        {
            if (slots.TryGetValue(step.targetDollOrientation, out var orientedSlot))
            {
                return orientedSlot;
            }
        }

        if (slots.TryGetValue(lastOrientation, out var lastSlot))
        {
            return lastSlot;
        }

        return slots.Values.FirstOrDefault();
    }

    private sealed class DollSlotState
    {
        public GirlDefinition Girl;
        public DollOrientationType Orientation;
        public int? HairstyleIndex;
        public int? OutfitIndex;
        public GirlExpressionType ExpressionType = GirlExpressionType.NEUTRAL;
        public bool EyesClosed;
        public bool HasExpression;
    }

    private sealed class QueuedDialogOptionChoice
    {
        public string Label;
        public List<CutsceneStepSubDefinition> Steps;
        public Dictionary<DollOrientationType, DollSlotState> SlotsSnapshot;
        public DollOrientationType LastOrientation;
    }

    private sealed class QueuedDialogLine
    {
        public CutsceneStepSubDefinition Step;
        public bool IsDialogOptions;
        public List<QueuedDialogOptionChoice> Options;
        public GirlDefinition Speaker;
        public int? HairstyleIndex;
        public int? OutfitIndex;
        public bool Mirrored;
        public GirlExpressionType FallbackExpression;
        public bool FallbackEyesClosed;
        public DialogLine Line;
        public string RawText;
        public AudioClip AudioClip;
        public float Duration;
    }

    private sealed class CutscenePlaybackRunner : MonoBehaviour
    {
        public bool IsPlaying { get; private set; }

        private List<QueuedDialogLine> _queue;
        private int _index;
        private float _elapsed;
        private bool _waitingForOption;
        private Action<int, int, QueuedDialogLine> _onItemStarted;
        private Action<QueuedDialogLine, float> _onTick;
        private Action _onCompleted;
        private AudioSource _audioSource;

        public void StartQueue(
            List<QueuedDialogLine> queue,
            Action<int, int, QueuedDialogLine> onItemStarted,
            Action<QueuedDialogLine, float> onTick,
            Action onCompleted)
        {
            _queue = queue;
            _index = 0;
            _waitingForOption = false;
            _onItemStarted = onItemStarted;
            _onTick = onTick;
            _onCompleted = onCompleted;
            IsPlaying = _queue != null && _queue.Count > 0;

            if (IsPlaying)
            {
                BeginCurrentItem();
            }
        }

        public void InsertAndContinue(List<QueuedDialogLine> inserted)
        {
            if (!IsPlaying || _queue == null) return;
            if (inserted != null && inserted.Count > 0)
            {
                _queue.InsertRange(_index + 1, inserted);
            }
            _waitingForOption = false;
            _index++;
            BeginCurrentItem();
        }

        public void StopPlayback()
        {
            IsPlaying = false;
            _waitingForOption = false;
            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.Stop();
            }
        }

        private void BeginCurrentItem()
        {
            if (_queue == null || _index < 0 || _index >= _queue.Count)
            {
                StopPlayback();
                _onCompleted?.Invoke();
                return;
            }

            _elapsed = 0f;
            var item = _queue[_index];

            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.Stop();
            }

            if (item.IsDialogOptions)
            {
                _waitingForOption = true;
                _onItemStarted?.Invoke(_index, _queue.Count, item);
                return;
            }

            _waitingForOption = false;
            _onItemStarted?.Invoke(_index, _queue.Count, item);
            _onTick?.Invoke(item, 0f);

            if (item.AudioClip != null)
            {
                if (_audioSource == null)
                {
                    _audioSource = gameObject.AddComponent<AudioSource>();
                }
                _audioSource.clip = item.AudioClip;
                _audioSource.time = 0f;
                _audioSource.Play();
            }
        }

        private void Update()
        {
            if (!IsPlaying || _waitingForOption || _queue == null || _index < 0 || _index >= _queue.Count) return;

            var item = _queue[_index];
            _elapsed += Time.unscaledDeltaTime;
            var dur = Mathf.Max(0.1f, item.Duration);
            var p = Mathf.Clamp01(_elapsed / dur);
            _onTick?.Invoke(item, p);

            if (p >= 1f)
            {
                _index++;
                if (_index >= _queue.Count)
                {
                    StopPlayback();
                    _onCompleted?.Invoke();
                }
                else
                {
                    BeginCurrentItem();
                }
            }
        }
    }

    private static string SafeGetSourceGuid(int sourceId)
    {
        try { return ModInterface.GetSourceGUID(sourceId); }
        catch { return sourceId.ToString(); }
    }

    private static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            Destroy(t.GetChild(i).gameObject);
        }
    }

    private sealed class StepCardDragHandler : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public StepCardRef CardRef;
        public RectTransform Container;
        public Action OnClicked;
        public Action OnDragStarted;
        public Action<int> OnDraggedToTargetIndex;
        public Action OnDragFinished;

        private bool _dragging;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_dragging && !eventData.dragging)
            {
                OnClicked?.Invoke();
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragging = true;
            OnDragStarted?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || Container == null || CardRef == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Container, eventData.position, eventData.pressEventCamera, out var local))
            {
                return;
            }

            int bestIdx = CardRef.Index;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Container.childCount; i++)
            {
                if (Container.GetChild(i) is not RectTransform childRt) continue;
                var centerX = childRt.anchoredPosition.x;
                var dist = Mathf.Abs(local.x - centerX);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestIdx = i;
                }
            }

            if (bestIdx != CardRef.Index)
            {
                OnDraggedToTargetIndex?.Invoke(bestIdx);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragging)
            {
                _dragging = false;
                OnDragFinished?.Invoke();
            }
        }
    }
}
