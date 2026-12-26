using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using DataLoader.Ui.RenderSteps;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Modal editor for advanced <see cref="AudioClipJson"/> and <see cref="SpriteJson"/> options:
/// <c>${token}</c> resolver paths, fallback assets, PNG caching, texture filter/read-only flags,
/// and <see cref="TextureRenderStepJson"/> pipelines.
/// </summary>
public static class AssetOptionsModal
{
    public static bool HasAdvancedAudioOptions(AudioKlip klip, AudioClip clip)
    {
        if (ModAssetCatalog.TryGetAudioKlipSpec(klip, out var spec) || ModAssetCatalog.TryGetAudioJsonSpec(clip, out spec))
        {
            return HasAdvancedAudioSpec(spec);
        }
        return false;
    }

    public static bool HasAdvancedSpriteOptions(Sprite sprite)
    {
        if (ModAssetCatalog.TryGetSpriteJsonSpec(sprite, out var spec))
        {
            return HasAdvancedSpriteSpec(spec);
        }
        return false;
    }

    private static bool HasAdvancedAudioSpec(AudioClipJson spec)
    {
        if (spec == null) return false;
        return spec.Fallback != null
               || PathTokenResolver.TryParseToken(spec.Path, out _, out _)
               || PathTokenResolver.TryParseToken(spec.BundlePath, out _, out _);
    }

    private static bool HasAdvancedSpriteSpec(SpriteJson spec)
    {
        if (spec == null) return false;
        return spec.Fallback != null
               || !string.IsNullOrWhiteSpace(spec.CachePath)
               || (spec.RenderSteps != null && spec.RenderSteps.Count > 0)
               || spec.FilterMode.HasValue
               || spec.ReadOnly.HasValue
               || PathTokenResolver.TryParseToken(spec.Path, out _, out _)
               || PathTokenResolver.TryParseToken(spec.BundlePath, out _, out _);
    }

    public static void OpenAudioOptions(
        Transform canvasParent,
        AudioClip currentClip,
        AudioKlip ownerKlip,
        string jsonDirectory,
        Action<AudioClip, AudioClipJson> onApplied)
    {
        var baseDir = string.IsNullOrWhiteSpace(jsonDirectory) ? Plugin.OverridesRootDir : jsonDirectory;
        AudioClipJson spec = null;
        if (ModAssetCatalog.TryGetAudioKlipSpec(ownerKlip, out var klipSpec))
        {
            spec = klipSpec;
        }
        else if (!ReferenceEquals(currentClip, null))
        {
            var prevDir = ModPathUtility.CurrentJsonDirectory;
            ModPathUtility.CurrentJsonDirectory = baseDir;
            try
            {
                spec = AudioClipJson.FromUnity(currentClip);
            }
            finally
            {
                ModPathUtility.CurrentJsonDirectory = prevDir;
            }
        }
        spec ??= new AudioClipJson();

        var (modal, content, footer) = CreateModalShell(canvasParent, "Audio Clip Resolver & Fallback Options");
        Text statusLbl = null;

        void Rebuild()
        {
            ClearChildren(content);

            EditorUiHelpers.CreateSectionHeader(content, "Primary Audio Source");
            BuildAudioSourceSection(content, modal.transform, spec, baseDir, Rebuild);

            EditorUiHelpers.CreateSectionHeader(content, "Fallback Audio Source");
            if (spec.Fallback == null)
            {
                UiFactory.CreateButton("AddFallback", content, "+ Add Fallback Audio", () =>
                {
                    spec.Fallback = new AudioClipJson { IsExternal = false };
                    Rebuild();
                }, UiFactory.BgButtonAccent, 11, 160f, 24f);
            }
            else
            {
                UiFactory.CreateButton("RemFallback", content, "- Remove Fallback Audio", () =>
                {
                    spec.Fallback = null;
                    Rebuild();
                }, UiFactory.BgButtonDanger, 11, 175f, 24f);

                BuildAudioSourceSection(content, modal.transform, spec.Fallback, baseDir, Rebuild);
            }
        }

        statusLbl = UiFactory.CreateText("Status", footer.transform, "Supports ${token}/path, relative paths, AssetBundles, and Fallbacks.", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        statusLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("ApplyBtn", footer.transform, "Apply", () =>
        {
            AudioClip resolved = null;
            try
            {
                spec.ToInfo(null, baseDir).SetData(ref resolved, null, ModInterface.Assets, InsertStyle.replace);
            }
            catch (Exception ex)
            {
                if (statusLbl != null) statusLbl.text = $"Resolve failed: {ex.Message}";
                ModInterface.Log.Warning($"DataLoader: Failed applying AudioClipJson options: {ex}");
                return;
            }

            if (ownerKlip != null)
            {
                ModAssetCatalog.RegisterAudioKlipSpec(ownerKlip, spec);
            }

            UnityEngine.Object.Destroy(modal);
            onApplied?.Invoke(resolved, spec);
        }, UiFactory.BgButtonAccent, 12, 84f, 26f);

        UiFactory.CreateButton("CancelBtn", footer.transform, "Cancel", () => UnityEngine.Object.Destroy(modal), UiFactory.BgButtonDanger, 12, 76f, 26f);

        Rebuild();
    }

    public static void OpenSpriteOptions(
        Transform canvasParent,
        Sprite currentSprite,
        string jsonDirectory,
        Action<Sprite, SpriteJson> onApplied)
    {
        var baseDir = string.IsNullOrWhiteSpace(jsonDirectory) ? Plugin.OverridesRootDir : jsonDirectory;
        SpriteJson spec = null;
        if (!ReferenceEquals(currentSprite, null))
        {
            var prevDir = ModPathUtility.CurrentJsonDirectory;
            ModPathUtility.CurrentJsonDirectory = baseDir;
            try
            {
                spec = SpriteJson.FromUnity(currentSprite);
            }
            finally
            {
                ModPathUtility.CurrentJsonDirectory = prevDir;
            }
        }
        spec ??= new SpriteJson();
        spec.RenderSteps ??= new List<TextureRenderStepJson>();

        var (modal, content, footer) = CreateModalShell(canvasParent, "Sprite Resolver, Cache, Render Steps & Fallback");
        Text statusLbl = null;
        var registry = Plugin.RenderStepUiRegistry ?? TextureRenderStepUiRegistry.Default;
        var availableSteps = registry.GetAvailableStepTypes();
        string addStepType = availableSteps.Count > 0 ? availableSteps[0].TypeId : TextureRenderStepTypes.Scale;

        void Rebuild()
        {
            ClearChildren(content);

            EditorUiHelpers.CreateSectionHeader(content, "Primary Sprite Source");
            BuildSpriteSourceSection(content, modal.transform, spec, baseDir, Rebuild);

            EditorUiHelpers.CreateSectionHeader(content, "Cache & Texture Settings");
            EditorUiHelpers.BuildStringField(content, "Cache PNG Path:", spec.CachePath ?? string.Empty, v =>
            {
                spec.CachePath = string.IsNullOrWhiteSpace(v) ? null : v.Trim();
            }, false, 140f);
            BuildResolutionReadout(content, "Resolved Cache:", spec.CachePath, true, baseDir);

            if (!string.IsNullOrWhiteSpace(spec.CachePath))
            {
                var resolvedCache = ModPathUtility.ResolvePath(baseDir, spec.CachePath);
                if (!string.IsNullOrWhiteSpace(resolvedCache) && File.Exists(resolvedCache))
                {
                    UiFactory.CreateButton("DeleteCacheBtn", content, "Invalidate (Delete) Cached PNG", () =>
                    {
                        try
                        {
                            File.Delete(resolvedCache);
                            if (statusLbl != null) statusLbl.text = $"Deleted cache file: {resolvedCache}";
                        }
                        catch (Exception ex)
                        {
                            if (statusLbl != null) statusLbl.text = $"Delete failed: {ex.Message}";
                        }
                        Rebuild();
                    }, UiFactory.BgButtonDanger, 11, 210f, 24f);
                }
            }

            BuildNullableFilterModeDropdown(content, "Filter Mode:", spec.FilterMode, v => spec.FilterMode = v);
            BuildNullableBoolDropdown(content, "Read Only:", spec.ReadOnly, v => spec.ReadOnly = v);

            EditorUiHelpers.CreateSectionHeader(content, $"Texture Render Steps ({spec.RenderSteps.Count})");
            for (int i = 0; i < spec.RenderSteps.Count; i++)
            {
                var idx = i;
                var step = spec.RenderSteps[idx] ??= new TextureRenderStepJson();
                BuildRenderStepCard(content, registry, step, idx, spec.RenderSteps.Count,
                    () =>
                    {
                        if (idx > 0)
                        {
                            (spec.RenderSteps[idx - 1], spec.RenderSteps[idx]) = (spec.RenderSteps[idx], spec.RenderSteps[idx - 1]);
                            Rebuild();
                        }
                    },
                    () =>
                    {
                        if (idx < spec.RenderSteps.Count - 1)
                        {
                            (spec.RenderSteps[idx + 1], spec.RenderSteps[idx]) = (spec.RenderSteps[idx], spec.RenderSteps[idx + 1]);
                            Rebuild();
                        }
                    },
                    () =>
                    {
                        spec.RenderSteps.RemoveAt(idx);
                        Rebuild();
                    },
                    Rebuild,
                    modal.transform,
                    baseDir);
            }

            var addStepRow = new GameObject("AddStepRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            addStepRow.transform.SetParent(content, false);
            addStepRow.AddComponent<LayoutElement>().preferredHeight = 26f;
            var ash = addStepRow.GetComponent<HorizontalLayoutGroup>();
            ash.spacing = 6;
            ash.childControlWidth = true;
            ash.childControlHeight = true;
            ash.childForceExpandWidth = false;

            var stepChoices = registry.GetAvailableStepTypes();
            var stepLabels = stepChoices.Select(c => c.DisplayName).ToList();
            var curAddIdx = Math.Max(0, stepChoices.ToList().FindIndex(c => string.Equals(c.TypeId, addStepType, StringComparison.OrdinalIgnoreCase)));
            var stepDd = UiFactory.CreateDropdown("NewStepType", addStepRow.transform, stepLabels,
                curAddIdx, idx =>
                {
                    if (idx >= 0 && idx < stepChoices.Count) addStepType = stepChoices[idx].TypeId;
                }, 24f);
            stepDd.gameObject.AddComponent<LayoutElement>().preferredWidth = 220f;

            UiFactory.CreateButton("AddStepBtn", addStepRow.transform, "+ Add Render Step", () =>
            {
                spec.RenderSteps.Add(registry.CreateDefaultStep(addStepType));
                Rebuild();
            }, UiFactory.BgButtonAccent, 11, 145f, 24f);

            EditorUiHelpers.CreateSectionHeader(content, "Fallback Sprite Source");
            if (spec.Fallback == null)
            {
                UiFactory.CreateButton("AddFallback", content, "+ Add Fallback Sprite", () =>
                {
                    spec.Fallback = new SpriteJson { IsExternal = false };
                    Rebuild();
                }, UiFactory.BgButtonAccent, 11, 160f, 24f);
            }
            else
            {
                UiFactory.CreateButton("RemFallback", content, "- Remove Fallback Sprite", () =>
                {
                    spec.Fallback = null;
                    Rebuild();
                }, UiFactory.BgButtonDanger, 11, 175f, 24f);

                BuildSpriteSourceSection(content, modal.transform, spec.Fallback, baseDir, Rebuild);
            }
        }

        statusLbl = UiFactory.CreateText("Status", footer.transform, "Supports ${token}/path, caching, render steps, and fallbacks.", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        statusLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("ApplyBtn", footer.transform, "Apply", () =>
        {
            if (spec.RenderSteps != null && spec.RenderSteps.Count == 0)
            {
                spec.RenderSteps = null;
            }

            Sprite resolved = null;
            try
            {
                spec.ToInfo(null, baseDir).SetData(ref resolved, null, ModInterface.Assets, InsertStyle.replace);
            }
            catch (Exception ex)
            {
                if (statusLbl != null) statusLbl.text = $"Apply failed: {ex.Message}";
                ModInterface.Log.Warning($"DataLoader: Failed applying SpriteJson options: {ex}");
                return;
            }

            if (!ReferenceEquals(resolved, null))
            {
                if (HasAdvancedSpriteSpec(spec))
                {
                    ModAssetCatalog.RegisterSpriteJsonSpec(resolved, spec);
                }
            }

            UnityEngine.Object.Destroy(modal);
            onApplied?.Invoke(resolved, spec);
        }, UiFactory.BgButtonAccent, 12, 84f, 26f);

        UiFactory.CreateButton("CancelBtn", footer.transform, "Cancel", () => UnityEngine.Object.Destroy(modal), UiFactory.BgButtonDanger, 12, 76f, 26f);

        Rebuild();
    }

    private static void BuildAudioSourceSection(
        Transform parent,
        Transform modalHost,
        AudioClipJson model,
        string baseDir,
        Action refresh)
    {
        var pathRow = new GameObject("AudioPathRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        pathRow.transform.SetParent(parent, false);
        pathRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        var hlg = pathRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("Lbl", pathRow.transform, "Path / Asset:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;
        var pathIn = UiFactory.CreateInputField("PathIn", pathRow.transform, model.Path ?? string.Empty, v => model.Path = v, false, 26f, "Clip name, relative path, or ${token}/file.wav");
        pathIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Pick", pathRow.transform, "Pick...", () =>
        {
            AssetPickerModal.OpenAudioPicker(modalHost, null, picked =>
            {
                if (picked == null) return;
                var prevDir = ModPathUtility.CurrentJsonDirectory;
                ModPathUtility.CurrentJsonDirectory = baseDir;
                try
                {
                    var pickedJson = AudioClipJson.FromUnity(picked);
                    if (pickedJson != null)
                    {
                        model.Path = pickedJson.Path;
                        model.BundlePath = pickedJson.BundlePath;
                        model.IsExternal = pickedJson.IsExternal;
                    }
                }
                finally
                {
                    ModPathUtility.CurrentJsonDirectory = prevDir;
                }
                refresh();
            });
        }, UiFactory.BgButtonAccent, 11, 60f, 24f);

        EditorUiHelpers.BuildStringField(parent, "Bundle Path:", model.BundlePath ?? string.Empty, v => model.BundlePath = string.IsNullOrWhiteSpace(v) ? null : v.Trim(), false, 140f);
        EditorUiHelpers.BuildToggleField(parent, "Is External File / Bundle", model.IsExternal, v => model.IsExternal = v);
        BuildResolutionReadout(parent, "Resolved Target:", string.IsNullOrWhiteSpace(model.BundlePath) ? model.Path : model.BundlePath, model.IsExternal || !string.IsNullOrWhiteSpace(model.BundlePath), baseDir);
    }

    private static void BuildSpriteSourceSection(
        Transform parent,
        Transform modalHost,
        SpriteJson model,
        string baseDir,
        Action refresh)
    {
        var pathRow = new GameObject("SpritePathRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        pathRow.transform.SetParent(parent, false);
        pathRow.AddComponent<LayoutElement>().preferredHeight = 26f;
        var hlg = pathRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        UiFactory.CreateText("Lbl", pathRow.transform, "Path / Asset:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;
        var pathIn = UiFactory.CreateInputField("PathIn", pathRow.transform, model.Path ?? string.Empty, v => model.Path = v, false, 26f, "Sprite name, relative path, or ${token}/file.png");
        pathIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Pick", pathRow.transform, "Pick...", () =>
        {
            AssetPickerModal.OpenSpritePicker(modalHost, null, picked =>
            {
                if (picked == null) return;
                var prevDir = ModPathUtility.CurrentJsonDirectory;
                ModPathUtility.CurrentJsonDirectory = baseDir;
                try
                {
                    var pickedJson = SpriteJson.FromUnity(picked);
                    if (pickedJson != null)
                    {
                        model.Path = pickedJson.Path;
                        model.BundlePath = pickedJson.BundlePath;
                        model.IsExternal = pickedJson.IsExternal;
                    }
                }
                finally
                {
                    ModPathUtility.CurrentJsonDirectory = prevDir;
                }
                refresh();
            });
        }, UiFactory.BgButtonAccent, 11, 60f, 24f);

        EditorUiHelpers.BuildStringField(parent, "Bundle Path:", model.BundlePath ?? string.Empty, v => model.BundlePath = string.IsNullOrWhiteSpace(v) ? null : v.Trim(), false, 140f);
        EditorUiHelpers.BuildToggleField(parent, "Is External File / Bundle", model.IsExternal, v => model.IsExternal = v);
        BuildResolutionReadout(parent, "Resolved Target:", string.IsNullOrWhiteSpace(model.BundlePath) ? model.Path : model.BundlePath, model.IsExternal || !string.IsNullOrWhiteSpace(model.BundlePath), baseDir);
    }

    private static void BuildResolutionReadout(Transform parent, string label, string rawPath, bool isExternal, string baseDir)
    {
        string text;
        Color color = UiFactory.TextMuted;

        if (string.IsNullOrWhiteSpace(rawPath))
        {
            text = "(Unset)";
        }
        else if (!isExternal)
        {
            text = $"[Internal Asset] {rawPath}";
        }
        else
        {
            var resolved = ModPathUtility.ResolvePath(baseDir, rawPath);
            if (string.IsNullOrWhiteSpace(resolved))
            {
                text = "(Unresolved token — root missing or not configured)";
                color = new Color(1f, 0.55f, 0.35f, 1f);
            }
            else
            {
                var exists = File.Exists(resolved);
                text = exists ? $"{resolved}  [EXISTS]" : $"{resolved}  [MISSING]";
                color = exists ? new Color(0.55f, 0.9f, 0.6f, 1f) : new Color(1f, 0.45f, 0.45f, 1f);
            }
        }

        var row = UiFactory.CreateLabeledRow(parent, label, 140f);
        row.AddComponent<LayoutElement>().preferredHeight = 20f;
        UiFactory.CreateText("Readout", row.transform, text, 11, TextAnchor.MiddleLeft, color)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static void BuildRenderStepCard(
        Transform parent,
        TextureRenderStepUiRegistry registry,
        TextureRenderStepJson step,
        int index,
        int total,
        Action moveUp,
        Action moveDown,
        Action remove,
        Action refresh,
        Transform modalHost,
        string baseDir)
    {
        var card = UiFactory.CreatePanel($"Step_{index}", parent, UiFactory.BgRow);
        var vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(6, 6, 4, 4);
        vlg.spacing = 3;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdr.transform.SetParent(card.transform, false);
        hdr.AddComponent<LayoutElement>().preferredHeight = 22f;
        var hlg = hdr.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        var stepTitle = registry.GetDisplayName(step.Type);
        UiFactory.CreateText("Title", hdr.transform, $"Step #{index}: {stepTitle}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (index > 0) UiFactory.CreateButton("Up", hdr.transform, "Up", moveUp, UiFactory.BgButton, 10, 34f, 20f);
        if (index < total - 1) UiFactory.CreateButton("Dn", hdr.transform, "Dn", moveDown, UiFactory.BgButton, 10, 34f, 20f);
        UiFactory.CreateButton("Del", hdr.transform, "-", remove, UiFactory.BgButtonDanger, 10, 24f, 20f);

        var ui = registry.ResolveUi(step.Type);
        var ctx = new TextureRenderStepEditorContext
        {
            Refresh = refresh,
            ModalHost = modalHost,
            JsonDirectory = baseDir
        };
        ui.BuildUi(card.transform, step, ctx);
    }

    private static void BuildNullableFilterModeDropdown(Transform parent, string label, FilterMode? current, Action<FilterMode?> onChanged)
    {
        var opts = new List<string> { "(Default)", "Point", "Bilinear", "Trilinear" };
        var sel = current switch
        {
            FilterMode.Point => 1,
            FilterMode.Bilinear => 2,
            FilterMode.Trilinear => 3,
            _ => 0
        };

        var row = UiFactory.CreateLabeledRow(parent, label, 140f);
        row.AddComponent<LayoutElement>().preferredHeight = 26f;
        var dd = UiFactory.CreateDropdown($"Dd_{label}", row.transform, opts, sel, idx =>
        {
            onChanged(idx switch
            {
                1 => FilterMode.Point,
                2 => FilterMode.Bilinear,
                3 => FilterMode.Trilinear,
                _ => null
            });
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static void BuildNullableBoolDropdown(Transform parent, string label, bool? current, Action<bool?> onChanged)
    {
        var opts = new List<string> { "(Default)", "True", "False" };
        var sel = current.HasValue ? (current.Value ? 1 : 2) : 0;

        var row = UiFactory.CreateLabeledRow(parent, label, 140f);
        row.AddComponent<LayoutElement>().preferredHeight = 26f;
        var dd = UiFactory.CreateDropdown($"Dd_{label}", row.transform, opts, sel, idx =>
        {
            onChanged(idx switch
            {
                1 => true,
                2 => false,
                _ => null
            });
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static (GameObject modal, RectTransform content, GameObject footer) CreateModalShell(Transform canvasParent, string title)
    {
        var modal = UiFactory.CreatePanel("AssetOptionsModal", canvasParent, new Color(0.08f, 0.09f, 0.12f, 0.98f));
        var rt = modal.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.14f, 0.08f);
        rt.anchorMax = new Vector2(0.86f, 0.92f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var vlg = modal.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(10, 10, 8, 8);
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdr.transform.SetParent(modal.transform, false);
        var hdrLe = hdr.AddComponent<LayoutElement>();
        hdrLe.minHeight = 24f;
        hdrLe.preferredHeight = 24f;
        hdrLe.flexibleHeight = 0f;
        var hh = hdr.GetComponent<HorizontalLayoutGroup>();
        hh.spacing = 6;
        hh.childControlWidth = true;
        hh.childControlHeight = true;
        hh.childForceExpandWidth = false;

        UiFactory.CreateText("Title", hdr.transform, title, 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("Close", hdr.transform, "Close [X]", () => UnityEngine.Object.Destroy(modal), UiFactory.BgButtonDanger, 11, 70f, 22f);

        var (scroll, content) = UiFactory.CreateScrollView("OptsScroll", modal.transform);
        var scLe = scroll.gameObject.AddComponent<LayoutElement>();
        scLe.minHeight = 0f;
        scLe.flexibleHeight = 1f;

        var footer = UiFactory.CreatePanel("Footer", modal.transform, UiFactory.BgPanel);
        var ftLe = footer.AddComponent<LayoutElement>();
        ftLe.minHeight = 28f;
        ftLe.preferredHeight = 28f;
        ftLe.flexibleHeight = 0f;
        var fh = footer.AddComponent<HorizontalLayoutGroup>();
        fh.padding = new RectOffset(8, 8, 2, 2);
        fh.spacing = 6;
        fh.childControlWidth = true;
        fh.childControlHeight = true;
        fh.childForceExpandWidth = false;

        return (modal, content, footer);
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
