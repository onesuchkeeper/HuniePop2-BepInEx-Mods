using DataLoader.GameData.Metadata;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Full-screen Meta Data Editor overlay:
/// - Configure the mod string identifier (<c>ModGuid</c>) used for new content via <see cref="ModInterface.GetSourceId"/>
/// - Add/remove asset folders and Unity AssetBundles (stored relative to <c>metadata.json</c>)
/// - Browse directories/files visually and preview scanned AudioClips and Sprites
/// </summary>
public class MetadataEditorOverlay : MonoBehaviour
{
    private static MetadataEditorOverlay _activeInstance;

    private UiTitleCanvas _titleCanvas;
    private Text _statusLabel;
    private Text _sourceIdLabel;
    private InputField _modGuidInput;
    private InputField _folderInput;
    private InputField _bundleInput;
    private InputField _rootTokenInput;
    private InputField _rootPathInput;

    private RectTransform _foldersContent;
    private RectTransform _bundlesContent;
    private RectTransform _pathRootsContent;
    private RectTransform _assetsContent;
    private GameObject _browseModal;
    private AudioSource _previewAudio;

    public static void Open(UiTitleCanvas titleCanvas)
    {
        if (_activeInstance != null) return;

        var go = new GameObject("DataLoader_MetadataEditorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = go.AddComponent<MetadataEditorOverlay>();
        _activeInstance = overlay;
        overlay.Initialize(titleCanvas);
    }

    private void Initialize(UiTitleCanvas titleCanvas)
    {
        _titleCanvas = titleCanvas;
        if (_titleCanvas != null) _titleCanvas.canvasLocked = true;

        _previewAudio = gameObject.AddComponent<AudioSource>();
        _previewAudio.playOnAwake = false;

        ModMetadataManager.RescanCatalog();
        BuildLayout();
        RefreshAll();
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
        rootVlg.padding = new RectOffset(10, 10, 8, 8);
        rootVlg.spacing = 8;
        rootVlg.childControlWidth = true;
        rootVlg.childControlHeight = true;
        rootVlg.childForceExpandWidth = true;
        rootVlg.childForceExpandHeight = false;

        // Top Toolbar (compact fixed height, shrinks upwards)
        var bar = UiFactory.CreatePanel("TopToolbar", backdrop.transform, UiFactory.BgPanel);
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minHeight = 32f;
        barLe.preferredHeight = 32f;
        barLe.flexibleHeight = 0f;
        var hlg = bar.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 3, 3);
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("Title", bar.transform, "DataLoader — Meta Data & Asset Sources Editor", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("RescanBtn", bar.transform, "Rescan Assets", () =>
        {
            ModMetadataManager.RescanCatalog();
            RefreshAssetsList();
            SetStatus($"Scanned {ModAssetCatalog.AudioEntries.Count} audio clip(s) and {ModAssetCatalog.SpriteEntries.Count} sprite(s).");
        }, UiFactory.BgButton, 12, 110f, 24f);

        UiFactory.CreateButton("SaveBtn", bar.transform, "Save Meta Data", () =>
        {
            var path = ModMetadataManager.SaveToFile(Plugin.OverridesMetadataPath);
            SetStatus($"Saved metadata (relative paths) to: {path}");
        }, UiFactory.BgButtonAccent, 12, 116f, 24f);

        UiFactory.CreateButton("CloseBtn", bar.transform, "Close [X]", Close, UiFactory.BgButtonDanger, 12, 76f, 24f);

        // Main Split Columns
        var body = new GameObject("Body", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        body.transform.SetParent(backdrop.transform, false);
        body.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var bodyHlg = body.GetComponent<HorizontalLayoutGroup>();
        bodyHlg.spacing = 8;
        bodyHlg.childControlWidth = true;
        bodyHlg.childControlHeight = true;
        bodyHlg.childForceExpandWidth = true;
        bodyHlg.childForceExpandHeight = true;

        BuildLeftConfigColumn(body.transform);
        BuildRightAssetsColumn(body.transform);

        _statusLabel = UiFactory.CreateText("StatusBar", backdrop.transform,
            $"Metadata file: {Plugin.OverridesMetadataPath}", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        var stLe = _statusLabel.gameObject.AddComponent<LayoutElement>();
        stLe.minHeight = 20f;
        stLe.preferredHeight = 20f;
    }

    private void BuildLeftConfigColumn(Transform parent)
    {
        var leftCol = new GameObject("LeftConfigCol", typeof(RectTransform), typeof(VerticalLayoutGroup));
        leftCol.transform.SetParent(parent, false);
        leftCol.AddComponent<LayoutElement>().flexibleWidth = 1.1f;
        var vlg = leftCol.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // 1. Mod Identifier Panel
        var modPanel = UiFactory.CreatePanel("ModIdPanel", leftCol.transform, UiFactory.BgPanel);
        modPanel.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var mpVlg = modPanel.AddComponent<VerticalLayoutGroup>();
        mpVlg.padding = new RectOffset(10, 10, 8, 8);
        mpVlg.spacing = 6;
        mpVlg.childControlWidth = true;
        mpVlg.childControlHeight = true;
        mpVlg.childForceExpandWidth = true;
        mpVlg.childForceExpandHeight = false;

        UiFactory.CreateText("ModHdr", modPanel.transform, "Active Mod Identifier (for all newly created content)", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var guidRow = UiFactory.CreateLabeledRow(modPanel.transform, "Mod String ID:", 118f);
        guidRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        _modGuidInput = UiFactory.CreateInputField("ModGuidInput", guidRow.transform, ModMetadataManager.ActiveModGuid, v =>
        {
            ModMetadataManager.SetActiveModGuid(v);
            UpdateSourceIdReadout();
        }, false, 26f, "e.g. com.yourname.yourmod");
        _modGuidInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("ApplyGuid", guidRow.transform, "Apply / Get ID", () =>
        {
            ModMetadataManager.SetActiveModGuid(_modGuidInput.text);
            UpdateSourceIdReadout();
            SetStatus($"Active mod '{ModMetadataManager.ActiveModGuid}' assigned Source ID {ModMetadataManager.GetActiveSourceId()}.");
        }, UiFactory.BgButtonAccent, 12, 114f, 26f);

        // Registered ModInterface source presets
        var registeredGuids = new List<string>();
        foreach (var plugin in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
        {
            if (plugin?.Metadata?.GUID != null) registeredGuids.Add(plugin.Metadata.GUID);
        }
        if (registeredGuids.Count > 0)
        {
            var presetRow = UiFactory.CreateLabeledRow(modPanel.transform, "Loaded Plugins:", 118f);
            presetRow.AddComponent<LayoutElement>().preferredHeight = 24f;
            var opts = new List<string> { "(Pick loaded plugin GUID...)" };
            opts.AddRange(registeredGuids);
            var dd = UiFactory.CreateDropdown("PluginPresetDd", presetRow.transform, opts, 0, idx =>
            {
                if (idx > 0 && idx - 1 < registeredGuids.Count)
                {
                    var chosen = registeredGuids[idx - 1];
                    _modGuidInput.SetTextWithoutNotify(chosen);
                    ModMetadataManager.SetActiveModGuid(chosen);
                    UpdateSourceIdReadout();
                }
            }, 24f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        _sourceIdLabel = UiFactory.CreateText("SourceIdReadout", modPanel.transform, string.Empty, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        UpdateSourceIdReadout();

        // 2. Asset Folders Panel
        var folderPanel = UiFactory.CreatePanel("FoldersPanel", leftCol.transform, UiFactory.BgPanel);
        folderPanel.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var fpVlg = folderPanel.AddComponent<VerticalLayoutGroup>();
        fpVlg.padding = new RectOffset(10, 10, 8, 8);
        fpVlg.spacing = 6;
        fpVlg.childControlWidth = true;
        fpVlg.childControlHeight = true;
        fpVlg.childForceExpandWidth = true;
        fpVlg.childForceExpandHeight = false;

        UiFactory.CreateText("FldHdr", folderPanel.transform, "Asset Folders (.wav, .ogg, .mp3, .png, .jpg)", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var addFolderRow = new GameObject("AddFolderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        addFolderRow.transform.SetParent(folderPanel.transform, false);
        addFolderRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        var afHlg = addFolderRow.GetComponent<HorizontalLayoutGroup>();
        afHlg.spacing = 4;
        afHlg.childControlWidth = true;
        afHlg.childControlHeight = true;
        afHlg.childForceExpandWidth = false;

        _folderInput = UiFactory.CreateInputField("FolderPathInput", addFolderRow.transform, string.Empty, null, false, 26f, "Folder path (relative to metadata.json or absolute)...");
        _folderInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("BrowseFolder", addFolderRow.transform, "Browse...", () =>
        {
            OpenPathBrowser(pickFolder: true, selectedPath =>
            {
                AddAssetFolder(selectedPath);
            });
        }, UiFactory.BgButton, 12, 74f, 26f);

        UiFactory.CreateButton("AddFolder", addFolderRow.transform, "+ Add", () =>
        {
            AddAssetFolder(_folderInput.text);
        }, UiFactory.BgButtonAccent, 12, 58f, 26f);

        var (fScroll, fContent) = UiFactory.CreateScrollView("FoldersScroll", folderPanel.transform);
        fScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _foldersContent = fContent;

        // 3. Asset Bundles Panel
        var bundlePanel = UiFactory.CreatePanel("BundlesPanel", leftCol.transform, UiFactory.BgPanel);
        bundlePanel.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var bpVlg = bundlePanel.AddComponent<VerticalLayoutGroup>();
        bpVlg.padding = new RectOffset(10, 10, 8, 8);
        bpVlg.spacing = 6;
        bpVlg.childControlWidth = true;
        bpVlg.childControlHeight = true;
        bpVlg.childForceExpandWidth = true;
        bpVlg.childForceExpandHeight = false;

        UiFactory.CreateText("BndHdr", bundlePanel.transform, "Unity Asset Bundles", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var addBundleRow = new GameObject("AddBundleRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        addBundleRow.transform.SetParent(bundlePanel.transform, false);
        addBundleRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        var abHlg = addBundleRow.GetComponent<HorizontalLayoutGroup>();
        abHlg.spacing = 4;
        abHlg.childControlWidth = true;
        abHlg.childControlHeight = true;
        abHlg.childForceExpandWidth = false;

        _bundleInput = UiFactory.CreateInputField("BundlePathInput", addBundleRow.transform, string.Empty, null, false, 26f, "AssetBundle file path...");
        _bundleInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("BrowseBundle", addBundleRow.transform, "Browse...", () =>
        {
            OpenPathBrowser(pickFolder: false, selectedPath =>
            {
                AddAssetBundle(selectedPath);
            });
        }, UiFactory.BgButton, 12, 74f, 26f);

        UiFactory.CreateButton("AddBundle", addBundleRow.transform, "+ Add", () =>
        {
            AddAssetBundle(_bundleInput.text);
        }, UiFactory.BgButtonAccent, 12, 58f, 26f);

        var (bScroll, bContent) = UiFactory.CreateScrollView("BundlesScroll", bundlePanel.transform);
        bScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _bundlesContent = bContent;

        // 4. Path Resolver Roots Panel (${token})
        var rootsPanel = UiFactory.CreatePanel("PathRootsPanel", leftCol.transform, UiFactory.BgPanel);
        rootsPanel.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var rpVlg = rootsPanel.AddComponent<VerticalLayoutGroup>();
        rpVlg.padding = new RectOffset(10, 10, 8, 8);
        rpVlg.spacing = 6;
        rpVlg.childControlWidth = true;
        rpVlg.childControlHeight = true;
        rpVlg.childForceExpandWidth = true;
        rpVlg.childForceExpandHeight = false;

        UiFactory.CreateText("RootsHdr", rootsPanel.transform, "Path Resolver Roots (${token} -> Local Folder)", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var addRootRow = new GameObject("AddRootRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        addRootRow.transform.SetParent(rootsPanel.transform, false);
        addRootRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        var arHlg = addRootRow.GetComponent<HorizontalLayoutGroup>();
        arHlg.spacing = 4;
        arHlg.childControlWidth = true;
        arHlg.childControlHeight = true;
        arHlg.childForceExpandWidth = false;

        _rootTokenInput = UiFactory.CreateInputField("RootTokenInput", addRootRow.transform, string.Empty, null, false, 26f, "token (e.g. ost)");
        var rtLe = _rootTokenInput.gameObject.AddComponent<LayoutElement>();
        rtLe.minWidth = 105f;
        rtLe.preferredWidth = 120f;

        _rootPathInput = UiFactory.CreateInputField("RootPathInput", addRootRow.transform, string.Empty, null, false, 26f, "Root directory (relative or absolute)...");
        _rootPathInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("BrowseRoot", addRootRow.transform, "Browse...", () =>
        {
            OpenPathBrowser(pickFolder: true, selectedPath =>
            {
                _rootPathInput?.SetTextWithoutNotify(selectedPath);
                if (!string.IsNullOrWhiteSpace(_rootTokenInput?.text))
                {
                    AddPathRoot(_rootTokenInput.text, selectedPath);
                }
            });
        }, UiFactory.BgButton, 12, 74f, 26f);

        UiFactory.CreateButton("AddRoot", addRootRow.transform, "+ Set", () =>
        {
            AddPathRoot(_rootTokenInput?.text, _rootPathInput?.text);
        }, UiFactory.BgButtonAccent, 12, 58f, 26f);

        var (rScroll, rContent) = UiFactory.CreateScrollView("PathRootsScroll", rootsPanel.transform);
        rScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _pathRootsContent = rContent;
    }

    private void BuildRightAssetsColumn(Transform parent)
    {
        var rightPanel = UiFactory.CreatePanel("AssetsPreviewPanel", parent, UiFactory.BgPanel);
        rightPanel.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var vlg = rightPanel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(10, 10, 8, 8);
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        UiFactory.CreateText("AssetsHdr", rightPanel.transform, "Discovered Audio & Images (Available in Cutscene / Character Editors)", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);

        var (scroll, content) = UiFactory.CreateScrollView("AssetsScroll", rightPanel.transform);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        _assetsContent = content;
    }

    private void UpdateSourceIdReadout()
    {
        if (_sourceIdLabel == null) return;
        var id = ModMetadataManager.GetActiveSourceId();
        _sourceIdLabel.text = $"ModInterface Runtime Source ID: {id}   (used for new characters, bodies, parts, cutscenes)";
    }

    private void AddAssetFolder(string rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath)) return;
        var resolved = ModPathUtility.ResolveRelativePath(Plugin.OverridesRootDir, rawPath.Trim());
        if (!Directory.Exists(resolved))
        {
            SetStatus($"Folder does not exist: {resolved}");
            return;
        }
        if (!ModMetadataManager.ResolvedAssetFolders.Contains(resolved, StringComparer.OrdinalIgnoreCase))
        {
            ModMetadataManager.ResolvedAssetFolders.Add(resolved);
        }
        _folderInput?.SetTextWithoutNotify(string.Empty);
        ModMetadataManager.RescanCatalog();
        RefreshAll();
        SetStatus($"Added folder '{ModPathUtility.MakeRelativePath(Plugin.OverridesRootDir, resolved)}'.");
    }

    private void AddAssetBundle(string rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath)) return;
        var resolved = ModPathUtility.ResolveRelativePath(Plugin.OverridesRootDir, rawPath.Trim());
        if (!File.Exists(resolved))
        {
            SetStatus($"AssetBundle file does not exist: {resolved}");
            return;
        }
        if (!ModMetadataManager.ResolvedAssetBundles.Contains(resolved, StringComparer.OrdinalIgnoreCase))
        {
            ModMetadataManager.ResolvedAssetBundles.Add(resolved);
        }
        _bundleInput?.SetTextWithoutNotify(string.Empty);
        ModMetadataManager.RescanCatalog();
        RefreshAll();
        SetStatus($"Added AssetBundle '{ModPathUtility.MakeRelativePath(Plugin.OverridesRootDir, resolved)}'.");
    }

    private void AddPathRoot(string rawToken, string rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            SetStatus("Enter a token name (e.g. ost or dac) for the path root.");
            return;
        }
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            SetStatus("Enter or browse a directory path for the path root.");
            return;
        }

        var token = rawToken.Trim().Trim('$', '{', '}');
        if (string.IsNullOrWhiteSpace(token)) return;

        var resolved = ModPathUtility.ResolveRelativePath(Plugin.OverridesRootDir, rawPath.Trim());
        ModMetadataManager.SetPathRoot(token, resolved);
        _rootTokenInput?.SetTextWithoutNotify(string.Empty);
        _rootPathInput?.SetTextWithoutNotify(string.Empty);
        ModMetadataManager.RescanCatalog();
        RefreshAll();
        var rel = ModPathUtility.MakeRelativePath(Plugin.OverridesRootDir, resolved);
        SetStatus(Directory.Exists(resolved)
            ? $"Set path root ${{{token}}} -> '{rel}'."
            : $"Set path root ${{{token}}} -> '{rel}' (directory currently missing).");
    }

    private void RefreshAll()
    {
        RefreshFoldersList();
        RefreshBundlesList();
        RefreshPathRootsList();
        RefreshAssetsList();
    }

    private void RefreshFoldersList()
    {
        if (_foldersContent == null) return;
        ClearChildren(_foldersContent);

        for (int i = 0; i < ModMetadataManager.ResolvedAssetFolders.Count; i++)
        {
            var idx = i;
            var full = ModMetadataManager.ResolvedAssetFolders[i];
            var rel = ModPathUtility.MakeRelativePath(Plugin.OverridesRootDir, full);
            var exists = Directory.Exists(full);

            var row = UiFactory.CreatePanel($"Fld_{i}", _foldersContent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 26f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Path", row.transform, exists ? rel : $"{rel} (MISSING)", 12, TextAnchor.MiddleLeft, exists ? UiFactory.TextPrimary : Color.red)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                ModMetadataManager.ResolvedAssetFolders.RemoveAt(idx);
                ModMetadataManager.RescanCatalog();
                RefreshAll();
            }, UiFactory.BgButtonDanger, 11, 24f, 22f);
        }
    }

    private void RefreshBundlesList()
    {
        if (_bundlesContent == null) return;
        ClearChildren(_bundlesContent);

        for (int i = 0; i < ModMetadataManager.ResolvedAssetBundles.Count; i++)
        {
            var idx = i;
            var full = ModMetadataManager.ResolvedAssetBundles[i];
            var rel = ModPathUtility.MakeRelativePath(Plugin.OverridesRootDir, full);
            var exists = File.Exists(full);

            var row = UiFactory.CreatePanel($"Bnd_{i}", _bundlesContent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 26f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Path", row.transform, exists ? rel : $"{rel} (MISSING)", 12, TextAnchor.MiddleLeft, exists ? UiFactory.TextPrimary : Color.red)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                ModMetadataManager.ResolvedAssetBundles.RemoveAt(idx);
                ModMetadataManager.RescanCatalog();
                RefreshAll();
            }, UiFactory.BgButtonDanger, 11, 24f, 22f);
        }
    }

    private void RefreshPathRootsList()
    {
        if (_pathRootsContent == null) return;
        ClearChildren(_pathRootsContent);

        foreach (var kv in ModMetadataManager.ResolvedPathRoots.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
        {
            var token = kv.Key;
            var full = kv.Value;
            var rel = ModPathUtility.MakeRelativePath(Plugin.OverridesRootDir, full);
            var exists = !string.IsNullOrWhiteSpace(full) && Directory.Exists(full);

            var row = UiFactory.CreatePanel($"Root_{token}", _pathRootsContent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 26f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Token", row.transform, $"${{{token}}}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 100f;
            UiFactory.CreateText("Path", row.transform, exists ? rel : $"{rel} (MISSING)", 12, TextAnchor.MiddleLeft, exists ? UiFactory.TextPrimary : Color.red)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Edit", row.transform, "Edit", () =>
            {
                _rootTokenInput?.SetTextWithoutNotify(token);
                _rootPathInput?.SetTextWithoutNotify(full ?? string.Empty);
            }, UiFactory.BgButton, 11, 44f, 22f);
            UiFactory.CreateButton("Rem", row.transform, "-", () =>
            {
                ModMetadataManager.RemovePathRoot(token);
                ModMetadataManager.RescanCatalog();
                RefreshAll();
            }, UiFactory.BgButtonDanger, 11, 24f, 22f);
        }
    }

    private void RefreshAssetsList()
    {
        if (_assetsContent == null) return;
        ClearChildren(_assetsContent);

        UiFactory.CreateText("AudioHdr", _assetsContent, $"Audio Clips ({ModAssetCatalog.AudioEntries.Count})", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        foreach (var entry in ModAssetCatalog.AudioEntries.Take(150))
        {
            var captured = entry;
            var row = UiFactory.CreatePanel("AudioRow", _assetsContent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 24f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Name", row.transform, entry.DisplayName, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("Play", row.transform, "Play", () =>
            {
                var clip = captured.GetOrLoad();
                if (clip != null && _previewAudio != null)
                {
                    _previewAudio.Stop();
                    _previewAudio.PlayOneShot(clip);
                }
            }, UiFactory.BgButtonAccent, 11, 46f, 20f);
        }

        UiFactory.CreateText("ImgHdr", _assetsContent, $"Images / Sprites ({ModAssetCatalog.SpriteEntries.Count})", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        foreach (var entry in ModAssetCatalog.SpriteEntries.Take(150))
        {
            var row = UiFactory.CreatePanel("SpriteRow", _assetsContent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 24f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            UiFactory.CreateText("Name", row.transform, entry.DisplayName, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }
    }

    private void OpenPathBrowser(bool pickFolder, Action<string> onPicked)
    {
        if (_browseModal != null) Destroy(_browseModal);

        _browseModal = UiFactory.CreatePanel("PathBrowserModal", transform, new Color(0.08f, 0.09f, 0.12f, 0.98f));
        var rt = _browseModal.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.18f, 0.12f);
        rt.anchorMax = new Vector2(0.82f, 0.88f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var vlg = _browseModal.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(10, 10, 8, 8);
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var currentDir = Directory.Exists(Plugin.OverridesRootDir) ? Plugin.OverridesRootDir : BepInEx.Paths.GameRootPath;

        var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdr.transform.SetParent(_browseModal.transform, false);
        var hdrLe = hdr.AddComponent<LayoutElement>();
        hdrLe.minHeight = 26f;
        hdrLe.preferredHeight = 26f;
        hdrLe.flexibleHeight = 0f;
        var hh = hdr.GetComponent<HorizontalLayoutGroup>();
        hh.spacing = 6;
        hh.childControlWidth = true;
        hh.childControlHeight = true;
        hh.childForceExpandWidth = false;

        UiFactory.CreateText("Title", hdr.transform, pickFolder ? "Select Asset Folder" : "Select AssetBundle File", 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (pickFolder)
        {
            UiFactory.CreateButton("SelectThis", hdr.transform, "Select Current Folder", () =>
            {
                var chosen = currentDir;
                Destroy(_browseModal);
                _browseModal = null;
                onPicked?.Invoke(chosen);
            }, UiFactory.BgButtonAccent, 11, 144f, 24f);
        }

        UiFactory.CreateButton("Cancel", hdr.transform, "Cancel", () =>
        {
            Destroy(_browseModal);
            _browseModal = null;
        }, UiFactory.BgButtonDanger, 11, 62f, 24f);

        var pathInput = UiFactory.CreateInputField("CurDirInput", _browseModal.transform, currentDir, null, false, 24f);
        pathInput.GetComponent<LayoutElement>().flexibleHeight = 0f;
        var (scroll, listContent) = UiFactory.CreateScrollView("DirScroll", _browseModal.transform);
        var scLe = scroll.gameObject.AddComponent<LayoutElement>();
        scLe.minHeight = 0f;
        scLe.flexibleHeight = 1f;

        void Navigate(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) return;
            currentDir = Path.GetFullPath(dir);
            pathInput.SetTextWithoutNotify(currentDir);
            ClearChildren(listContent);

            var parent = Directory.GetParent(currentDir);
            if (parent != null)
            {
                var upBtn = UiFactory.CreateButton("Up", listContent, "[..] (Parent Folder)", () => Navigate(parent.FullName), UiFactory.BgButton, 12, null, 24f);
                upBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            }

            try
            {
                foreach (var sub in Directory.GetDirectories(currentDir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    var subPath = sub;
                    var btn = UiFactory.CreateButton("Dir", listContent, $"[DIR] {Path.GetFileName(subPath)}", () => Navigate(subPath), UiFactory.BgRow, 12, null, 24f);
                    btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                }

                if (!pickFolder)
                {
                    foreach (var file in Directory.GetFiles(currentDir).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                    {
                        var filePath = file;
                        var btn = UiFactory.CreateButton("File", listContent, Path.GetFileName(filePath), () =>
                        {
                            Destroy(_browseModal);
                            _browseModal = null;
                            onPicked?.Invoke(filePath);
                        }, UiFactory.BgButtonAccent, 12, null, 24f);
                        btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                    }
                }
            }
            catch (Exception ex)
            {
                UiFactory.CreateText("Err", listContent, $"Access error: {ex.Message}", 12, TextAnchor.MiddleLeft, Color.red);
            }
        }

        pathInput.onEndEdit.AddListener(Navigate);
        Navigate(currentDir);
    }

    private void SetStatus(string msg)
    {
        if (_statusLabel != null) _statusLabel.text = msg;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private void Close()
    {
        if (_titleCanvas != null) _titleCanvas.canvasLocked = false;
        _activeInstance = null;
        Destroy(gameObject);
    }
}
