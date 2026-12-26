using DataLoader.GameData.Metadata;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Metadata;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Reusable modal picker for <see cref="AudioClip"/> and <see cref="Sprite"/> assets from
/// configured Metadata folders, AssetBundles, and loaded in-game resources.
/// </summary>
public static class AssetPickerModal
{
    private const int ItemsPerPage = 80;

    private enum SourceFilterKind
    {
        All,
        AllFolders,
        SpecificFolder,
        AllPathRoots,
        SpecificPathRoot,
        AllBundles,
        SpecificBundle,
        BaseGame
    }

    private sealed class SourceFilterOption
    {
        public string Label;
        public SourceFilterKind Kind;
        public string TargetPath;
        public string TargetToken;
    }

    public static void OpenAudioPicker(Transform canvasParent, AudioClip current, Action<AudioClip> onPicked)
    {
        ModMetadataManager.RescanCatalog();

        var modal = UiFactory.CreatePanel("AudioPickerModal", canvasParent, new Color(0.08f, 0.09f, 0.12f, 0.98f));
        var rt = modal.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.16f, 0.12f);
        rt.anchorMax = new Vector2(0.84f, 0.88f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var vlg = modal.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 6, 6);
        vlg.spacing = 5;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var previewAudio = modal.AddComponent<AudioSource>();
        previewAudio.playOnAwake = false;

        BuildCompactHeader(modal.transform, "Pick Audio Clip",
            () => { UnityEngine.Object.Destroy(modal); onPicked?.Invoke(null); },
            () => UnityEngine.Object.Destroy(modal));

        var filterOptions = BuildSourceFilterOptions();
        var (search, filterDd) = BuildSearchAndFilterRow(modal.transform, "Filter audio clip name...", filterOptions);

        var (scroll, content) = UiFactory.CreateScrollView("AudioList", modal.transform);
        var scLe = scroll.gameObject.AddComponent<LayoutElement>();
        scLe.minHeight = 0f;
        scLe.flexibleHeight = 1f;

        var (prevBtn, pageLabel, nextBtn) = BuildPagerRow(modal.transform);

        var internalClips = CollectAllGameAudioClips()
            .Where(c => c != null && !string.IsNullOrWhiteSpace(c.name) && !ModAssetCatalog.TryGetAudioOrigin(c, out _))
            .GroupBy(c => c.name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            // Show non-numeric base-game clip names before digit-prefixed extracted clips (e.g. 0_1234)
            .OrderBy(c => char.IsDigit(c.name[0]) ? 1 : 0)
            .ThenBy(c => c.name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var query = string.Empty;
        var selectedFilterIdx = 0;
        var page = 0;

        void Rebuild()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
            var filter = filterOptions[Mathf.Clamp(selectedFilterIdx, 0, filterOptions.Count - 1)];

            var matched = new List<(string label, bool isCur, Action onPlay, Action onSelect)>();

            if (filter.Kind != SourceFilterKind.BaseGame)
            {
                foreach (var entry in ModAssetCatalog.AudioEntries)
                {
                    if (!MatchesSourceFilter(entry.FullFilePath, entry.BundlePath, entry.TokenName, filter)) continue;
                    if (q != null && entry.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var captured = entry;
                    matched.Add((entry.DisplayName, entry.CachedClip == current && current != null,
                        () =>
                        {
                            var clip = captured.GetOrLoad();
                            if (clip != null)
                            {
                                previewAudio.Stop();
                                previewAudio.PlayOneShot(clip);
                            }
                        },
                        () =>
                        {
                            var clip = captured.GetOrLoad();
                            UnityEngine.Object.Destroy(modal);
                            onPicked?.Invoke(clip);
                        }));
                }
            }

            if (filter.Kind == SourceFilterKind.All || filter.Kind == SourceFilterKind.BaseGame)
            {
                foreach (var clip in internalClips)
                {
                    if (q != null && clip.name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var captured = clip;
                    matched.Add(($"[Game] {clip.name}", clip == current,
                        () =>
                        {
                            previewAudio.Stop();
                            previewAudio.PlayOneShot(captured);
                        },
                        () =>
                        {
                            UnityEngine.Object.Destroy(modal);
                            onPicked?.Invoke(captured);
                        }));
                }
            }

            var totalPages = Mathf.Max(1, Mathf.CeilToInt(matched.Count / (float)ItemsPerPage));
            page = Mathf.Clamp(page, 0, totalPages - 1);
            pageLabel.text = $"Page {page + 1} / {totalPages}  ({matched.Count} clips)";
            prevBtn.interactable = page > 0;
            nextBtn.interactable = page < totalPages - 1;

            var start = page * ItemsPerPage;
            var end = Mathf.Min(matched.Count, start + ItemsPerPage);
            for (int i = start; i < end; i++)
            {
                var item = matched[i];
                AddAudioRow(content, item.label, item.isCur, item.onPlay, item.onSelect);
            }
            scroll.verticalNormalizedPosition = 1f;
        }

        prevBtn.onClick.AddListener(() => { if (page > 0) { page--; Rebuild(); } });
        nextBtn.onClick.AddListener(() => { page++; Rebuild(); });
        search.onValueChanged.AddListener(s => { query = s; page = 0; Rebuild(); });
        filterDd.onValueChanged.AddListener(idx => { selectedFilterIdx = idx; page = 0; Rebuild(); });
        Rebuild();
    }

    public static void OpenSpritePicker(Transform canvasParent, Sprite current, Action<Sprite> onPicked)
    {
        ModMetadataManager.RescanCatalog();

        var modal = UiFactory.CreatePanel("SpritePickerModal", canvasParent, new Color(0.08f, 0.09f, 0.12f, 0.98f));
        var rt = modal.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.16f, 0.12f);
        rt.anchorMax = new Vector2(0.84f, 0.88f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var vlg = modal.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 6, 6);
        vlg.spacing = 5;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        BuildCompactHeader(modal.transform, "Pick Sprite / Image",
            () => { UnityEngine.Object.Destroy(modal); onPicked?.Invoke(null); },
            () => UnityEngine.Object.Destroy(modal));

        var filterOptions = BuildSourceFilterOptions();
        var (search, filterDd) = BuildSearchAndFilterRow(modal.transform, "Filter image/sprite name...", filterOptions);

        var (scroll, content) = UiFactory.CreateScrollView("SpriteList", modal.transform);
        var scLe = scroll.gameObject.AddComponent<LayoutElement>();
        scLe.minHeight = 0f;
        scLe.flexibleHeight = 1f;

        var (prevBtn, pageLabel, nextBtn) = BuildPagerRow(modal.transform);

        var internalSprites = Resources.FindObjectsOfTypeAll<Sprite>()
            .Where(s => s != null && !string.IsNullOrWhiteSpace(s.name) && !ModAssetCatalog.TryGetSpriteOrigin(s, out _))
            .GroupBy(s => s.name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(s => char.IsDigit(s.name[0]) ? 1 : 0)
            .ThenBy(s => s.name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var query = string.Empty;
        var selectedFilterIdx = 0;
        var page = 0;

        void Rebuild()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
            var filter = filterOptions[Mathf.Clamp(selectedFilterIdx, 0, filterOptions.Count - 1)];

            var matched = new List<(string label, bool isCur, Action onSelect)>();

            if (filter.Kind != SourceFilterKind.BaseGame)
            {
                foreach (var entry in ModAssetCatalog.SpriteEntries)
                {
                    if (!MatchesSourceFilter(entry.FullFilePath, entry.BundlePath, entry.TokenName, filter)) continue;
                    if (q != null && entry.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var captured = entry;
                    matched.Add((entry.DisplayName, entry.CachedSprite == current && current != null, () =>
                    {
                        var sp = captured.GetOrLoad();
                        UnityEngine.Object.Destroy(modal);
                        onPicked?.Invoke(sp);
                    }));
                }
            }

            if (filter.Kind == SourceFilterKind.All || filter.Kind == SourceFilterKind.BaseGame)
            {
                foreach (var sp in internalSprites)
                {
                    if (q != null && sp.name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var captured = sp;
                    matched.Add(($"[Game] {sp.name}", sp == current, () =>
                    {
                        UnityEngine.Object.Destroy(modal);
                        onPicked?.Invoke(captured);
                    }));
                }
            }

            var totalPages = Mathf.Max(1, Mathf.CeilToInt(matched.Count / (float)ItemsPerPage));
            page = Mathf.Clamp(page, 0, totalPages - 1);
            pageLabel.text = $"Page {page + 1} / {totalPages}  ({matched.Count} sprites)";
            prevBtn.interactable = page > 0;
            nextBtn.interactable = page < totalPages - 1;

            var start = page * ItemsPerPage;
            var end = Mathf.Min(matched.Count, start + ItemsPerPage);
            for (int i = start; i < end; i++)
            {
                var item = matched[i];
                AddSpriteRow(content, item.label, item.isCur, item.onSelect);
            }
            scroll.verticalNormalizedPosition = 1f;
        }

        prevBtn.onClick.AddListener(() => { if (page > 0) { page--; Rebuild(); } });
        nextBtn.onClick.AddListener(() => { page++; Rebuild(); });
        search.onValueChanged.AddListener(s => { query = s; page = 0; Rebuild(); });
        filterDd.onValueChanged.AddListener(idx => { selectedFilterIdx = idx; page = 0; Rebuild(); });
        Rebuild();
    }

    private static IEnumerable<AudioClip> CollectAllGameAudioClips()
    {
        foreach (var clip in Resources.FindObjectsOfTypeAll<AudioClip>())
        {
            if (clip != null) yield return clip;
        }

        // Also walk Game.Data references so clips referenced by data assets are guaranteed to appear even if unloaded by Resources scan
        var dtList = Game.Data?.DialogTriggers?.GetAll();
        if (dtList != null)
        {
            foreach (var dt in dtList)
            {
                if (dt?.dialogLineSets == null) continue;
                foreach (var ls in dt.dialogLineSets)
                {
                    if (ls?.dialogLines == null) continue;
                    foreach (var line in ls.dialogLines)
                    {
                        if (line?.audioClip != null) yield return line.audioClip;
                        if (line?.yuriAudioClip != null) yield return line.yuriAudioClip;
                    }
                }
            }
        }

        var cutscenes = Game.Data?.Cutscenes?.GetAll();
        if (cutscenes != null)
        {
            foreach (var cs in cutscenes)
            {
                foreach (var clip in CollectClipsFromSteps(cs?.steps))
                {
                    yield return clip;
                }
            }
        }

        var abilities = Game.Data?.Abilities?.GetAll();
        if (abilities != null)
        {
            foreach (var ab in abilities)
            {
                if (ab?.steps == null) continue;
                foreach (var st in ab.steps)
                {
                    if (st?.audioKlip?.clip != null) yield return st.audioKlip.clip;
                }
            }
        }
    }

    private static IEnumerable<AudioClip> CollectClipsFromSteps(List<CutsceneStepSubDefinition> steps)
    {
        if (steps == null) yield break;
        foreach (var st in steps)
        {
            if (st == null) continue;
            if (st.audioKlip?.clip != null) yield return st.audioKlip.clip;
            if (st.dialogLine?.audioClip != null) yield return st.dialogLine.audioClip;
            if (st.dialogLine?.yuriAudioClip != null) yield return st.dialogLine.yuriAudioClip;
            if (st.logicAction?.backgroundMusic?.clip != null) yield return st.logicAction.backgroundMusic.clip;
            if (st.branches != null)
            {
                foreach (var b in st.branches)
                {
                    foreach (var c in CollectClipsFromSteps(b?.steps)) yield return c;
                }
            }
            if (st.dialogOptions != null)
            {
                foreach (var o in st.dialogOptions)
                {
                    foreach (var c in CollectClipsFromSteps(o?.steps)) yield return c;
                }
            }
        }
    }

    private static void AddAudioRow(Transform content, string label, bool isCur, Action onPlay, Action onSelect)
    {
        var row = UiFactory.CreatePanel("Row", content, isCur ? UiFactory.BgRowSelected : UiFactory.BgRow);
        var rLe = row.AddComponent<LayoutElement>();
        rLe.minHeight = 24f;
        rLe.preferredHeight = 24f;
        rLe.flexibleHeight = 0f;
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(6, 6, 2, 2);
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("Lbl", row.transform, label, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Play", row.transform, "Play", onPlay, UiFactory.BgButton, 11, 44f, 20f);
        UiFactory.CreateButton("Select", row.transform, "Select", onSelect, UiFactory.BgButtonAccent, 11, 56f, 20f);
    }

    private static void AddSpriteRow(Transform content, string label, bool isCur, Action onSelect)
    {
        var row = UiFactory.CreatePanel("Row", content, isCur ? UiFactory.BgRowSelected : UiFactory.BgRow);
        var rLe = row.AddComponent<LayoutElement>();
        rLe.minHeight = 24f;
        rLe.preferredHeight = 24f;
        rLe.flexibleHeight = 0f;
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(6, 6, 2, 2);
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("Lbl", row.transform, label, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Select", row.transform, "Select", onSelect, UiFactory.BgButtonAccent, 11, 56f, 20f);
    }

    private static (Button prev, Text label, Button next) BuildPagerRow(Transform parent)
    {
        var row = new GameObject("PagerRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        var rLe = row.AddComponent<LayoutElement>();
        rLe.minHeight = 24f;
        rLe.preferredHeight = 24f;
        rLe.flexibleHeight = 0f;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        var prev = UiFactory.CreateButton("PrevPage", row.transform, "< Prev", null, UiFactory.BgButton, 11, 68f, 22f);
        var lbl = UiFactory.CreateText("PageInfo", row.transform, string.Empty, 12, TextAnchor.MiddleCenter, UiFactory.TextMuted);
        lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var next = UiFactory.CreateButton("NextPage", row.transform, "Next >", null, UiFactory.BgButton, 11, 68f, 22f);
        return (prev, lbl, next);
    }

    private static GameObject BuildCompactHeader(Transform parent, string title, Action onClear, Action onClose)
    {
        var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdr.transform.SetParent(parent, false);
        var hdrLe = hdr.AddComponent<LayoutElement>();
        hdrLe.minHeight = 26f;
        hdrLe.preferredHeight = 26f;
        hdrLe.flexibleHeight = 0f;

        var hh = hdr.GetComponent<HorizontalLayoutGroup>();
        hh.spacing = 6;
        hh.childControlWidth = true;
        hh.childControlHeight = true;
        hh.childForceExpandWidth = false;

        UiFactory.CreateText("Title", hdr.transform, title, 14, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Clear", hdr.transform, "None (Clear)", onClear, UiFactory.BgButton, 11, 92f, 24f);
        UiFactory.CreateButton("Close", hdr.transform, "Cancel", onClose, UiFactory.BgButtonDanger, 11, 62f, 24f);
        return hdr;
    }

    private static (InputField search, Dropdown filterDd) BuildSearchAndFilterRow(
        Transform parent,
        string placeholder,
        List<SourceFilterOption> filterOptions)
    {
        var row = new GameObject("FilterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.minHeight = 24f;
        rowLe.preferredHeight = 24f;
        rowLe.flexibleHeight = 0f;

        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        var search = UiFactory.CreateInputField("Search", row.transform, string.Empty, null, false, 24f, placeholder);
        var sLe = search.GetComponent<LayoutElement>();
        sLe.minHeight = 24f;
        sLe.preferredHeight = 24f;
        sLe.flexibleHeight = 0f;
        sLe.flexibleWidth = 1f;

        var dd = UiFactory.CreateDropdown("SourceFilterDd", row.transform,
            filterOptions.Select(o => o.Label).ToList(), 0, null, 24f);
        var ddLe = dd.gameObject.AddComponent<LayoutElement>();
        ddLe.minWidth = 220f;
        ddLe.preferredWidth = 240f;
        ddLe.minHeight = 24f;
        ddLe.preferredHeight = 24f;
        ddLe.flexibleHeight = 0f;

        return (search, dd);
    }

    private static List<SourceFilterOption> BuildSourceFilterOptions()
    {
        var opts = new List<SourceFilterOption>
        {
            new() { Label = "All Sources", Kind = SourceFilterKind.All },
            new() { Label = "All Asset Folders", Kind = SourceFilterKind.AllFolders }
        };

        foreach (var folder in ModMetadataManager.ResolvedAssetFolders)
        {
            if (string.IsNullOrWhiteSpace(folder)) continue;
            var name = Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            opts.Add(new SourceFilterOption
            {
                Label = $"Folder: {(string.IsNullOrEmpty(name) ? folder : name)}",
                Kind = SourceFilterKind.SpecificFolder,
                TargetPath = Path.GetFullPath(folder)
            });
        }

        opts.Add(new SourceFilterOption { Label = "All Path Roots", Kind = SourceFilterKind.AllPathRoots });

        foreach (var kv in ModMetadataManager.ResolvedPathRoots.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(kv.Key)) continue;
            opts.Add(new SourceFilterOption
            {
                Label = $"Root: ${{{kv.Key}}}",
                Kind = SourceFilterKind.SpecificPathRoot,
                TargetToken = kv.Key
            });
        }

        opts.Add(new SourceFilterOption { Label = "All Asset Bundles", Kind = SourceFilterKind.AllBundles });

        foreach (var bundle in ModMetadataManager.ResolvedAssetBundles)
        {
            if (string.IsNullOrWhiteSpace(bundle)) continue;
            opts.Add(new SourceFilterOption
            {
                Label = $"Bundle: {Path.GetFileName(bundle)}",
                Kind = SourceFilterKind.SpecificBundle,
                TargetPath = Path.GetFullPath(bundle)
            });
        }

        opts.Add(new SourceFilterOption { Label = "Base Game", Kind = SourceFilterKind.BaseGame });
        return opts;
    }

    private static bool MatchesSourceFilter(string fullFilePath, string bundlePath, string tokenName, SourceFilterOption filter)
    {
        switch (filter.Kind)
        {
            case SourceFilterKind.All:
                return true;
            case SourceFilterKind.AllFolders:
                return string.IsNullOrEmpty(bundlePath) && string.IsNullOrEmpty(tokenName) && !string.IsNullOrEmpty(fullFilePath);
            case SourceFilterKind.SpecificFolder:
                return string.IsNullOrEmpty(bundlePath)
                       && string.IsNullOrEmpty(tokenName)
                       && !string.IsNullOrEmpty(fullFilePath)
                       && Path.GetFullPath(fullFilePath).StartsWith(filter.TargetPath, StringComparison.OrdinalIgnoreCase);
            case SourceFilterKind.AllPathRoots:
                return !string.IsNullOrEmpty(tokenName);
            case SourceFilterKind.SpecificPathRoot:
                return string.Equals(tokenName, filter.TargetToken, StringComparison.OrdinalIgnoreCase);
            case SourceFilterKind.AllBundles:
                return !string.IsNullOrEmpty(bundlePath);
            case SourceFilterKind.SpecificBundle:
                return !string.IsNullOrEmpty(bundlePath)
                       && string.Equals(Path.GetFullPath(bundlePath), filter.TargetPath, StringComparison.OrdinalIgnoreCase);
            default:
                return false;
        }
    }
}
