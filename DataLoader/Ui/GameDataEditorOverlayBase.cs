using DataLoader.GameData.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Shared full-screen 2-column editor template for <see cref="Definition"/> types:
/// - Compact top toolbar (New / Clone / Delete / Save JSON / Close)
/// - Left browser with search + per-mod source filter
/// - Right inspector with compact ID / InsertStyle / LoadPriority header + scrollable domain fields
/// </summary>
public abstract class GameDataEditorOverlayBase<TDef> : MonoBehaviour
    where TDef : Definition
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

    private sealed class BrowserRowRef
    {
        public TDef Item;
        public Image Bg;
        public Text Label;
    }

    private UiTitleCanvas _titleCanvas;
    protected readonly List<TDef> Items = new();
    private readonly List<BrowserRowRef> _browserRows = new();
    private readonly List<SourceFilterOption> _sourceFilterOptions = new();
    private readonly HashSet<TDef> _dirtyItems = new();
    private readonly Dictionary<TDef, InsertStyle> _insertStyles = new();
    private readonly Dictionary<TDef, int> _loadPriorities = new();

    protected TDef SelectedItem { get; private set; }
    private string _searchQuery = string.Empty;
    private int _selectedFilterIndex;
    private int _nextCustomIdCounter = 1;

    private Text _headerLabel;
    private Text _statusLabel;
    private RectTransform _browserContent;
    private RectTransform _inspectorContent;
    private Dropdown _sourceFilterDropdown;

    protected abstract string EditorTitle { get; }
    protected abstract GameDataType DataType { get; }
    protected abstract object GetDataContainer();
    protected abstract IEnumerable<TDef> GetAllDefinitions();
    protected abstract string FormatDisplayName(TDef def);
    protected abstract TDef CloneDefinition(TDef source, int runtimeId);
    protected abstract TDef CreateBlankDefinition(int runtimeId);
    protected abstract void BuildInspectorContent(RectTransform parent, TDef item);
    protected abstract string SaveItemToDisk(TDef item, InsertStyle insertStyle, int priority);

    protected static void OpenOverlay<TOverlay>(UiTitleCanvas titleCanvas, string canvasName, ref TOverlay activeInstance)
        where TOverlay : GameDataEditorOverlayBase<TDef>
    {
        if (activeInstance != null) return;

        var go = new GameObject(canvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = go.AddComponent<TOverlay>();
        activeInstance = overlay;
        overlay.Initialize(titleCanvas);
    }

    protected virtual void OnClosing() { }

    protected void Initialize(UiTitleCanvas titleCanvas)
    {
        _titleCanvas = titleCanvas;
        if (_titleCanvas != null)
        {
            _titleCanvas.canvasLocked = true;
        }

        ReloadItemList();
        BuildLayout();
        BuildSourceFilterOptions();
        RefreshBrowser();

        if (Items.Count > 0)
        {
            SelectItem(Items[0]);
        }
    }

    private void ReloadItemList()
    {
        Items.Clear();
        var loaded = GetAllDefinitions();
        if (loaded == null) return;
        foreach (var d in loaded)
        {
            if (d != null) Items.Add(d);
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

        // Compact Top Toolbar (shrinks upwards)
        var bar = UiFactory.CreatePanel("TopToolbar", backdrop.transform, UiFactory.BgPanel);
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minHeight = 34f;
        barLe.preferredHeight = 34f;
        barLe.flexibleHeight = 0f;
        var barHlg = bar.AddComponent<HorizontalLayoutGroup>();
        barHlg.padding = new RectOffset(8, 8, 4, 4);
        barHlg.spacing = 6;
        barHlg.childControlWidth = true;
        barHlg.childControlHeight = true;
        barHlg.childForceExpandWidth = false;

        UiFactory.CreateText("Title", bar.transform, $"DataLoader — {EditorTitle}", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 240f;

        _headerLabel = UiFactory.CreateText("ItemLabel", bar.transform, "None Selected", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        _headerLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("NewBtn", bar.transform, "+ New", CreateNewItem, UiFactory.BgButton, 12, 70f, 26f);
        UiFactory.CreateButton("CloneBtn", bar.transform, "Clone", CloneSelectedItem, UiFactory.BgButton, 12, 70f, 26f);
        UiFactory.CreateButton("DeleteBtn", bar.transform, "Delete", DeleteSelectedItem, UiFactory.BgButtonDanger, 12, 70f, 26f);
        UiFactory.CreateButton("SaveBtn", bar.transform, "Save JSON", SaveSelected, UiFactory.BgButtonAccent, 12, 92f, 26f);
        UiFactory.CreateButton("CloseBtn", bar.transform, "Close", CloseOverlay, UiFactory.BgButtonDanger, 12, 68f, 26f);

        // Main Split Body
        var body = new GameObject("Body", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        body.transform.SetParent(backdrop.transform, false);
        var bodyLe = body.AddComponent<LayoutElement>();
        bodyLe.flexibleHeight = 1f;
        bodyLe.minHeight = 0f;
        var bodyHlg = body.GetComponent<HorizontalLayoutGroup>();
        bodyHlg.spacing = 8;
        bodyHlg.childControlWidth = true;
        bodyHlg.childControlHeight = true;
        bodyHlg.childForceExpandWidth = false;
        bodyHlg.childForceExpandHeight = true;

        // Left Column: Browser
        var leftPanel = UiFactory.CreatePanel("BrowserPanel", body.transform, UiFactory.BgPanel);
        var leftLe = leftPanel.AddComponent<LayoutElement>();
        leftLe.minWidth = 340f;
        leftLe.preferredWidth = 360f;
        leftLe.flexibleWidth = 0f;
        var leftVlg = leftPanel.AddComponent<VerticalLayoutGroup>();
        leftVlg.padding = new RectOffset(6, 6, 6, 6);
        leftVlg.spacing = 5;
        leftVlg.childControlWidth = true;
        leftVlg.childControlHeight = true;
        leftVlg.childForceExpandWidth = true;
        leftVlg.childForceExpandHeight = false;

        var filterBar = new GameObject("FilterHeader", typeof(RectTransform), typeof(VerticalLayoutGroup));
        filterBar.transform.SetParent(leftPanel.transform, false);
        var fbLe = filterBar.AddComponent<LayoutElement>();
        fbLe.minHeight = 56f;
        fbLe.preferredHeight = 56f;
        fbLe.flexibleHeight = 0f;
        var fbVlg = filterBar.GetComponent<VerticalLayoutGroup>();
        fbVlg.spacing = 4;
        fbVlg.childControlWidth = true;
        fbVlg.childControlHeight = true;
        fbVlg.childForceExpandWidth = true;
        fbVlg.childForceExpandHeight = false;

        var searchInput = UiFactory.CreateInputField("Search", filterBar.transform, string.Empty, q =>
        {
            _searchQuery = q;
            RefreshBrowser();
        }, false, 26f, "Search name or ID...");
        searchInput.gameObject.GetComponent<LayoutElement>().flexibleHeight = 0f;

        _sourceFilterDropdown = UiFactory.CreateDropdown("SourceFilter", filterBar.transform, new[] { "All Sources" }, 0, idx =>
        {
            _selectedFilterIndex = idx;
            RefreshBrowser();
        }, 26f);
        _sourceFilterDropdown.gameObject.GetComponent<LayoutElement>().flexibleHeight = 0f;

        var (bScroll, bContent) = UiFactory.CreateScrollView("BrowserScroll", leftPanel.transform);
        var bsLe = bScroll.gameObject.AddComponent<LayoutElement>();
        bsLe.flexibleHeight = 1f;
        bsLe.minHeight = 0f;
        _browserContent = bContent;

        // Right Column: Inspector
        var rightPanel = UiFactory.CreatePanel("InspectorPanel", body.transform, UiFactory.BgPanel);
        var rightLe = rightPanel.AddComponent<LayoutElement>();
        rightLe.flexibleWidth = 1f;
        rightLe.minWidth = 480f;
        var rightVlg = rightPanel.AddComponent<VerticalLayoutGroup>();
        rightVlg.padding = new RectOffset(8, 8, 6, 6);
        rightVlg.spacing = 6;
        rightVlg.childControlWidth = true;
        rightVlg.childControlHeight = true;
        rightVlg.childForceExpandWidth = true;
        rightVlg.childForceExpandHeight = false;

        var (iScroll, iContent) = UiFactory.CreateScrollView("InspectorScroll", rightPanel.transform);
        var isLe = iScroll.gameObject.AddComponent<LayoutElement>();
        isLe.flexibleHeight = 1f;
        isLe.minHeight = 0f;
        _inspectorContent = iContent;

        // Compact Status Bar
        _statusLabel = UiFactory.CreateText("StatusBar", backdrop.transform, "Ready", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        var stLe = _statusLabel.gameObject.AddComponent<LayoutElement>();
        stLe.minHeight = 20f;
        stLe.preferredHeight = 20f;
        stLe.flexibleHeight = 0f;
    }

    private void BuildSourceFilterOptions()
    {
        _sourceFilterOptions.Clear();
        _sourceFilterOptions.Add(new SourceFilterOption { Mode = BrowserFilterMode.All, Label = "All Sources" });
        _sourceFilterOptions.Add(new SourceFilterOption { Mode = BrowserFilterMode.Modified, Label = "Modified in Session" });

        var sourceIds = new HashSet<int>();
        foreach (var item in Items)
        {
            sourceIds.Add(GameDataJsonUtility.GetId(item).SourceId);
        }

        if (sourceIds.Contains(-1))
        {
            _sourceFilterOptions.Add(new SourceFilterOption { Mode = BrowserFilterMode.BySource, SourceId = -1, Label = "Base Game (HP2)" });
        }

        foreach (var sid in sourceIds.Where(s => s != -1).OrderBy(SafeGetSourceGuid))
        {
            _sourceFilterOptions.Add(new SourceFilterOption { Mode = BrowserFilterMode.BySource, SourceId = sid, Label = SafeGetSourceGuid(sid) });
        }

        if (_sourceFilterDropdown != null)
        {
            _sourceFilterDropdown.ClearOptions();
            _sourceFilterDropdown.AddOptions(_sourceFilterOptions.Select(o => o.Label).ToList());
            _sourceFilterDropdown.SetValueWithoutNotify(Mathf.Clamp(_selectedFilterIndex, 0, Math.Max(0, _sourceFilterOptions.Count - 1)));
        }
    }

    protected void RefreshBrowser()
    {
        if (_browserContent == null) return;
        ClearChildren(_browserContent);
        _browserRows.Clear();

        var activeFilter = _selectedFilterIndex >= 0 && _selectedFilterIndex < _sourceFilterOptions.Count
            ? _sourceFilterOptions[_selectedFilterIndex]
            : null;

        foreach (var item in Items)
        {
            if (item == null) continue;
            var id = GameDataJsonUtility.GetId(item);
            var displayName = FormatDisplayName(item);
            var sourceGuid = SafeGetSourceGuid(id.SourceId);

            if (activeFilter != null)
            {
                if (activeFilter.Mode == BrowserFilterMode.Modified && !_dirtyItems.Contains(item)) continue;
                if (activeFilter.Mode == BrowserFilterMode.BySource && id.SourceId != activeFilter.SourceId) continue;
            }

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                var q = _searchQuery.Trim();
                if ((displayName?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && sourceGuid.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
            }

            var captured = item;
            var isSel = ReferenceEquals(item, SelectedItem);
            var dirty = _dirtyItems.Contains(item) ? " *" : string.Empty;
            var labelText = $"[{id}] {displayName}{dirty}";

            var btn = UiFactory.CreateButton($"Row_{id}", _browserContent, labelText, () => SelectItem(captured),
                isSel ? UiFactory.BgRowSelected : UiFactory.BgRow, 12, null, 26f);
            var txt = btn.GetComponentInChildren<Text>();
            txt.alignment = TextAnchor.MiddleLeft;
            btn.gameObject.GetComponent<LayoutElement>().flexibleHeight = 0f;

            _browserRows.Add(new BrowserRowRef
            {
                Item = item,
                Bg = btn.GetComponent<Image>(),
                Label = txt
            });
        }
    }

    protected void SelectItem(TDef item)
    {
        SelectedItem = item;
        UpdateBrowserRowHighlights();
        UpdateHeaderLabel();
        RefreshInspector();
    }

    protected void RefreshInspector()
    {
        if (_inspectorContent == null) return;
        ClearChildren(_inspectorContent);

        if (SelectedItem == null)
        {
            UiFactory.CreateText("Empty", _inspectorContent, "No item selected.", 13, TextAnchor.MiddleLeft, UiFactory.TextMuted);
            return;
        }

        // Compact Metadata Header Row (shrinks upwards)
        var metaBar = UiFactory.CreatePanel("MetaBar", _inspectorContent, UiFactory.BgDark);
        var mLe = metaBar.AddComponent<LayoutElement>();
        mLe.minHeight = 28f;
        mLe.preferredHeight = 28f;
        mLe.flexibleHeight = 0f;
        var mHlg = metaBar.AddComponent<HorizontalLayoutGroup>();
        mHlg.padding = new RectOffset(8, 8, 2, 2);
        mHlg.spacing = 8;
        mHlg.childControlWidth = true;
        mHlg.childControlHeight = true;
        mHlg.childForceExpandWidth = false;

        var id = GameDataJsonUtility.GetId(SelectedItem);
        UiFactory.CreateText("IdLbl", metaBar.transform, $"ID: [{id}] (Runtime #{SelectedItem.id})", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateText("InsLbl", metaBar.transform, "InsertStyle:", 11, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 72f;
        var curStyle = _insertStyles.TryGetValue(SelectedItem, out var st) ? st : InsertStyle.replace;
        var styleValues = (InsertStyle[])Enum.GetValues(typeof(InsertStyle));
        var styleDd = UiFactory.CreateDropdown("InsDd", metaBar.transform, Enum.GetNames(typeof(InsertStyle)), Math.Max(0, Array.IndexOf(styleValues, curStyle)), idx =>
        {
            _insertStyles[SelectedItem] = styleValues[idx];
            MarkDirty();
        }, 24f);
        styleDd.gameObject.AddComponent<LayoutElement>().preferredWidth = 100f;

        UiFactory.CreateText("PriLbl", metaBar.transform, "Priority:", 11, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 52f;
        var curPri = _loadPriorities.TryGetValue(SelectedItem, out var p) ? p : 0;
        var priIn = UiFactory.CreateInputField("PriIn", metaBar.transform, curPri.ToString(), s =>
        {
            if (int.TryParse(s, out var parsed))
            {
                _loadPriorities[SelectedItem] = parsed;
                MarkDirty();
            }
        }, false, 24f);
        priIn.gameObject.AddComponent<LayoutElement>().preferredWidth = 54f;

        BuildInspectorContent(_inspectorContent, SelectedItem);
    }

    private void CreateNewItem()
    {
        RegisterCreatedDefinition(id => CreateBlankDefinition(id), "Created");
    }

    private void CloneSelectedItem()
    {
        if (SelectedItem == null) return;
        var src = SelectedItem;
        RegisterCreatedDefinition(id => CloneDefinition(src, id), "Cloned");
    }

    private void RegisterCreatedDefinition(Func<int, TDef> factory, string verb)
    {
        var sourceId = ModMetadataManager.GetActiveSourceId();
        RelativeId newId;
        do
        {
            newId = new RelativeId(sourceId, _nextCustomIdCounter++);
        } while (ModInterface.Data.IsRegistered(DataType, newId));

        ModInterface.Data.TryRegisterDataId(DataType, newId);
        var runtimeId = ModInterface.Data.GetRuntimeDataId(DataType, newId);

        var created = factory(runtimeId);
        created.id = runtimeId;
        created.active = true;

        var container = GetDataContainer();
        if (TryGetDefinitionsDictionary(container, out var dict))
        {
            dict[runtimeId] = created;
        }

        Items.Add(created);
        _dirtyItems.Add(created);
        BuildSourceFilterOptions();
        RefreshBrowser();
        SelectItem(created);
        SetStatus($"{verb} [{newId}] '{FormatDisplayName(created)}'.");
    }

    private void DeleteSelectedItem()
    {
        if (SelectedItem == null) return;
        var removed = SelectedItem;
        var removedId = GameDataJsonUtility.GetId(removed);
        var removedName = FormatDisplayName(removed);

        Items.Remove(removed);
        _dirtyItems.Remove(removed);

        var container = GetDataContainer();
        if (TryGetDefinitionsDictionary(container, out var dict))
        {
            dict.Remove(removed.id);
        }

        BuildSourceFilterOptions();
        RefreshBrowser();
        SelectItem(Items.Count > 0 ? Items[0] : null);
        SetStatus($"Removed [{removedId}] '{removedName}' from session.");
    }

    private void SaveSelected()
    {
        if (SelectedItem == null) return;
        var style = _insertStyles.TryGetValue(SelectedItem, out var st) ? st : InsertStyle.replace;
        var priority = _loadPriorities.TryGetValue(SelectedItem, out var pr) ? pr : 0;
        try
        {
            var path = SaveItemToDisk(SelectedItem, style, priority);
            _dirtyItems.Remove(SelectedItem);
            RefreshBrowser();
            UpdateHeaderLabel();
            SetStatus($"Saved JSON to: {path}");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
            ModInterface.Log.Error($"DataLoader: Save failed in {EditorTitle}: {ex}");
        }
    }

    protected void MarkDirty()
    {
        if (SelectedItem != null)
        {
            _dirtyItems.Add(SelectedItem);
            UpdateBrowserRowHighlights();
            UpdateHeaderLabel();
        }
    }

    protected void SetStatus(string msg)
    {
        if (_statusLabel != null) _statusLabel.text = msg;
    }

    private void UpdateBrowserRowHighlights()
    {
        foreach (var row in _browserRows)
        {
            if (row?.Item == null) continue;
            var id = GameDataJsonUtility.GetId(row.Item);
            var dirty = _dirtyItems.Contains(row.Item) ? " *" : string.Empty;
            if (row.Label != null) row.Label.text = $"[{id}] {FormatDisplayName(row.Item)}{dirty}";
            if (row.Bg != null) row.Bg.color = ReferenceEquals(row.Item, SelectedItem) ? UiFactory.BgRowSelected : UiFactory.BgRow;
        }
    }

    private void UpdateHeaderLabel()
    {
        if (_headerLabel == null) return;
        if (SelectedItem == null)
        {
            _headerLabel.text = "None Selected";
            return;
        }

        var id = GameDataJsonUtility.GetId(SelectedItem);
        var dirty = _dirtyItems.Contains(SelectedItem) ? " *" : string.Empty;
        _headerLabel.text = $"[{id}] {FormatDisplayName(SelectedItem)}{dirty}";
    }

    private void CloseOverlay()
    {
        OnClosing();
        if (_titleCanvas != null)
        {
            _titleCanvas.canvasLocked = false;
        }
        Destroy(gameObject);
    }

    private static bool TryGetDefinitionsDictionary(object container, out Dictionary<int, TDef> dict)
    {
        dict = null;
        if (container == null) return false;
        var field = container.GetType().GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field?.GetValue(container) is Dictionary<int, TDef> d)
        {
            dict = d;
            return true;
        }
        return false;
    }

    private static string SafeGetSourceGuid(int sourceId)
    {
        if (sourceId == -1) return "Base Game (HP2)";
        try
        {
            var guid = ModInterface.GetSourceGUID(sourceId);
            return !string.IsNullOrWhiteSpace(guid) ? guid : $"Source {sourceId}";
        }
        catch
        {
            return $"Source {sourceId}";
        }
    }

    protected static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            Destroy(t.GetChild(i).gameObject);
        }
    }
}
