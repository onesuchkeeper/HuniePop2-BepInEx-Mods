using System;
using System.Collections.Generic;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.CustomDate;

/// <summary>
/// Visual icon-backed picker modals for characters (with face icons), girl pairs, date-gift inventory items, and ailments.
/// </summary>
internal static class CustomDatePickerModal
{
    public static Sprite GetGirlFaceSprite(GirlDefinition girl)
    {
        if (girl == null) return null;
        return girl.GetHead(false) ?? girl.GetHead(true) ?? girl.GetPortrait(false);
    }

    public static GameObject CreateGirlBadge(
        Transform parent,
        string name,
        GirlDefinition girl,
        float iconSize = 30f,
        int fontSize = 12,
        float? preferredWidth = null,
        string suffix = null)
    {
        var pill = UiFactory.CreatePanel(name, parent, new Color(0.11f, 0.12f, 0.16f, 0.92f));
        var pillLe = pill.AddComponent<LayoutElement>();
        pillLe.minHeight = iconSize + 4f;
        pillLe.preferredHeight = iconSize + 4f;
        pillLe.flexibleHeight = 0f;
        if (preferredWidth.HasValue)
        {
            pillLe.preferredWidth = preferredWidth.Value;
        }

        var hlg = pill.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(3, 8, 2, 2);
        hlg.spacing = 6f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        CreateFaceIcon(pill.transform, "Face", girl, iconSize);

        var girlName = girl != null
            ? (!string.IsNullOrWhiteSpace(girl.girlName) ? girl.girlName : girl.name)
            : "(None)";
        var text = string.IsNullOrEmpty(suffix) ? girlName : $"{girlName} {suffix}";
        var lbl = UiFactory.CreateText("Name", pill.transform, text, fontSize, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
        lbl.gameObject.AddComponent<LayoutElement>().minHeight = iconSize;

        return pill;
    }

    public static GameObject CreateFaceIcon(Transform parent, string name, GirlDefinition girl, float size = 40f)
    {
        var frame = UiFactory.CreatePanel(name, parent, new Color(0.08f, 0.09f, 0.12f, 1f));
        var le = frame.AddComponent<LayoutElement>();
        le.minWidth = size;
        le.preferredWidth = size;
        le.minHeight = size;
        le.preferredHeight = size;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;

        var sprite = GetGirlFaceSprite(girl);
        if (sprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(frame.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(2f, 2f);
            iconRt.offsetMax = new Vector2(-2f, -2f);

            var img = iconGo.GetComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = false;
            SpriteUtility.ConfigureModdedImage(img, preserveAspect: true);
        }
        else
        {
            var fallback = UiFactory.CreateText("Initial", frame.transform,
                girl != null && !string.IsNullOrEmpty(girl.girlName) ? girl.girlName.Substring(0, 1).ToUpperInvariant() : "?",
                Mathf.RoundToInt(size * 0.45f), TextAnchor.MiddleCenter, UiFactory.TextMuted, FontStyle.Bold);
            fallback.raycastTarget = false;
            var rt = fallback.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        return frame;
    }

    public static GameObject CreateItemIcon(Transform parent, string name, ItemDefinition item, float size = 30f)
    {
        var frame = UiFactory.CreatePanel(name, parent, new Color(0.08f, 0.09f, 0.12f, 1f));
        var le = frame.AddComponent<LayoutElement>();
        le.minWidth = size;
        le.preferredWidth = size;
        le.minHeight = size;
        le.preferredHeight = size;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;

        if (item?.itemSprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(frame.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(2f, 2f);
            iconRt.offsetMax = new Vector2(-2f, -2f);

            var img = iconGo.GetComponent<Image>();
            img.sprite = item.itemSprite;
            img.color = Color.white;
            img.raycastTarget = false;
            SpriteUtility.ConfigureModdedImage(img, preserveAspect: true);
        }

        return frame;
    }

    public static void OpenCharacterPicker(Transform modalHost, GirlDefinition current, Action<GirlDefinition> onPicked)
    {
        var girls = Game.Data?.Girls?.GetAll()
            ?.Where(g => g != null)
            .OrderBy(g => g.specialCharacter ? 1 : 0)
            .ThenBy(g => GameDataJsonUtility.GetId(g).SourceId)
            .ThenBy(g => GameDataJsonUtility.GetId(g).LocalId)
            .ToList() ?? new List<GirlDefinition>();

        OpenModalShell(modalHost, "Pick Character", allowClear: false, onClear: null, out var modal, out var body, out var searchInput);

        var (scroll, content) = UiFactory.CreateScrollView("CharScroll", body);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

        var query = string.Empty;
        void Rebuild()
        {
            ClearChildren(content);
            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

            foreach (var girl in girls)
            {
                var gName = !string.IsNullOrWhiteSpace(girl.girlName) ? girl.girlName : girl.name;
                var id = GameDataJsonUtility.GetId(girl);
                if (q != null
                    && gName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var captured = girl;
                var isSelected = ReferenceEquals(girl, current);
                var row = UiFactory.CreatePanel($"Char_{id}", content, isSelected ? UiFactory.BgRowSelected : UiFactory.BgRow);
                row.AddComponent<LayoutElement>().preferredHeight = 46f;
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(6, 6, 3, 3);
                hlg.spacing = 8;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                CreateFaceIcon(row.transform, "Face", girl, 40f);

                var tag = girl.specialCharacter ? " [Special]" : string.Empty;
                var info = $"[{id}] {gName}{tag}  —  Fav: {girl.favoriteAffectionType}, Least: {girl.leastFavoriteAffectionType}";
                var lbl = UiFactory.CreateText("Name", row.transform, info, 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("Select", row.transform, "Select", () =>
                {
                    UnityEngine.Object.Destroy(modal);
                    onPicked?.Invoke(captured);
                }, UiFactory.BgButtonAccent, 12, 74f, 30f);
            }
        }

        searchInput.onValueChanged.AddListener(v =>
        {
            query = v;
            Rebuild();
        });
        Rebuild();
    }

    public static void OpenPairPicker(Transform modalHost, GirlPairDefinition current, Action<GirlPairDefinition> onPicked)
    {
        var pairs = Game.Data?.GirlPairs?.GetAll()
            ?.Where(p => p != null)
            .OrderBy(p => p.specialPair ? 1 : 0)
            .ThenBy(p => GameDataJsonUtility.GetId(p).SourceId)
            .ThenBy(p => GameDataJsonUtility.GetId(p).LocalId)
            .ToList() ?? new List<GirlPairDefinition>();

        OpenModalShell(modalHost, "Pick Girl Pair", allowClear: false, onClear: null, out var modal, out var body, out var searchInput);

        var (scroll, content) = UiFactory.CreateScrollView("PairScroll", body);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

        var query = string.Empty;
        void Rebuild()
        {
            ClearChildren(content);
            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

            foreach (var pair in pairs)
            {
                var label = EditorUiHelpers.FormatPairLabel(pair);
                var id = GameDataJsonUtility.GetId(pair);
                if (q != null
                    && label.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                PuzzleSetup.ResolveGirlsFromPair(pair, false, out var g1, out var g2);
                var filePair = Game.Persistence?.playerFile?.GetPlayerFileGirlPair(pair);
                var rel = filePair != null ? filePair.relationshipType.ToString() : "N/A";
                var specialTag = pair.specialPair ? " [Special]" : string.Empty;

                var captured = pair;
                var isSelected = ReferenceEquals(pair, current);
                var row = UiFactory.CreatePanel($"Pair_{id}", content, isSelected ? UiFactory.BgRowSelected : UiFactory.BgRow);
                row.AddComponent<LayoutElement>().preferredHeight = 46f;
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(6, 6, 3, 3);
                hlg.spacing = 6;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                CreateFaceIcon(row.transform, "FaceL", g1, 34f);
                UiFactory.CreateText("NameL", row.transform, g1?.girlName ?? "?", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                    .gameObject.AddComponent<LayoutElement>().preferredWidth = 92f;

                UiFactory.CreateText("Amp", row.transform, "&", 12, TextAnchor.MiddleCenter, UiFactory.TextMuted)
                    .gameObject.AddComponent<LayoutElement>().preferredWidth = 14f;

                CreateFaceIcon(row.transform, "FaceR", g2, 34f);
                UiFactory.CreateText("NameR", row.transform, g2?.girlName ?? "?", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                    .gameObject.AddComponent<LayoutElement>().preferredWidth = 92f;

                var lbl = UiFactory.CreateText("Label", row.transform, $"[{id}]{specialTag} ({rel})", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("Select", row.transform, "Select", () =>
                {
                    UnityEngine.Object.Destroy(modal);
                    onPicked?.Invoke(captured);
                }, UiFactory.BgButtonAccent, 12, 74f, 30f);
            }
        }

        searchInput.onValueChanged.AddListener(v =>
        {
            query = v;
            Rebuild();
        });
        Rebuild();
    }

    public static void OpenItemPicker(Transform modalHost, ItemDefinition current, Action<ItemDefinition> onPicked)
    {
        var items = Game.Data?.Items?.GetAll()
            ?.Where(it => it != null)
            .OrderBy(it => it.itemType == ItemType.DATE_GIFT ? 0 : 1)
            .ThenBy(it => GameDataJsonUtility.GetId(it).SourceId)
            .ThenBy(it => GameDataJsonUtility.GetId(it).LocalId)
            .ToList() ?? new List<ItemDefinition>();

        OpenModalShell(modalHost, "Pick Date Gift / Inventory Item", allowClear: true,
            onClear: () => onPicked?.Invoke(null),
            out var modal, out var body, out var searchInput);

        var includeAll = false;
        UiFactory.CreateToggle("TogAllItems", body, "Show non-Date-Gift items too", false, v =>
        {
            includeAll = v;
        });

        var (scroll, content) = UiFactory.CreateScrollView("ItemScroll", body);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

        var query = string.Empty;
        void Rebuild()
        {
            ClearChildren(content);
            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

            foreach (var item in items)
            {
                if (!includeAll && item.itemType != ItemType.DATE_GIFT) continue;

                var iName = !string.IsNullOrWhiteSpace(item.itemName) ? item.itemName : item.name;
                var id = GameDataJsonUtility.GetId(item);
                if (q != null
                    && iName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var captured = item;
                var isSelected = ReferenceEquals(item, current);
                var row = UiFactory.CreatePanel($"Item_{id}", content, isSelected ? UiFactory.BgRowSelected : UiFactory.BgRow);
                row.AddComponent<LayoutElement>().preferredHeight = 42f;
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(6, 6, 3, 3);
                hlg.spacing = 8;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                CreateItemIcon(row.transform, "Icon", item, 34f);

                var costTxt = item.itemType == ItemType.DATE_GIFT ? $"  |  Cost: {item.useCost}" : $"  |  {item.itemType}";
                var lbl = UiFactory.CreateText("Name", row.transform, $"[{id}] {iName}{costTxt}", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("Select", row.transform, "Select", () =>
                {
                    UnityEngine.Object.Destroy(modal);
                    onPicked?.Invoke(captured);
                }, UiFactory.BgButtonAccent, 12, 74f, 28f);
            }
        }

        var toggle = body.GetComponentInChildren<Toggle>();
        if (toggle != null)
        {
            toggle.onValueChanged.AddListener(v =>
            {
                includeAll = v;
                Rebuild();
            });
        }

        searchInput.onValueChanged.AddListener(v =>
        {
            query = v;
            Rebuild();
        });
        Rebuild();
    }

    public static void OpenAilmentPicker(Transform modalHost, Action<AilmentDefinition> onPicked)
    {
        var ailments = Game.Data?.Ailments?.GetAll()
            ?.Where(a => a != null)
            .OrderBy(a => GameDataJsonUtility.GetId(a).SourceId)
            .ThenBy(a => GameDataJsonUtility.GetId(a).LocalId)
            .ToList() ?? new List<AilmentDefinition>();

        OpenModalShell(modalHost, "Add Baggage / Ailment", allowClear: false, onClear: null, out var modal, out var body, out var searchInput);

        var (scroll, content) = UiFactory.CreateScrollView("AilmentScroll", body);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

        var query = string.Empty;
        void Rebuild()
        {
            ClearChildren(content);
            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

            foreach (var ail in ailments)
            {
                var item = ail.itemDefinition;
                var title = !string.IsNullOrWhiteSpace(item?.itemName) ? item.itemName : ail.name;
                var id = GameDataJsonUtility.GetId(ail);
                if (q != null
                    && title.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var captured = ail;
                var row = UiFactory.CreatePanel($"Ail_{id}", content, UiFactory.BgRow);
                row.AddComponent<LayoutElement>().preferredHeight = 42f;
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(6, 6, 3, 3);
                hlg.spacing = 8;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                CreateItemIcon(row.transform, "Icon", item, 34f);

                var desc = !string.IsNullOrWhiteSpace(item?.itemDescription) ? $"  —  {item.itemDescription}" : string.Empty;
                var lbl = UiFactory.CreateText("Name", row.transform, $"[{id}] {title}{desc}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("Add", row.transform, "Add", () =>
                {
                    UnityEngine.Object.Destroy(modal);
                    onPicked?.Invoke(captured);
                }, UiFactory.BgButtonAccent, 12, 64f, 28f);
            }
        }

        searchInput.onValueChanged.AddListener(v =>
        {
            query = v;
            Rebuild();
        });
        Rebuild();
    }

    public static void OpenCutscenePicker(
        Transform modalHost,
        string slotLabel,
        CutsceneDefinition current,
        bool isDisabled,
        Action<CutsceneDefinition, bool> onPicked)
    {
        var cutscenes = Game.Data?.Cutscenes?.GetAll()
            ?.Where(c => c != null)
            .OrderBy(c => GameDataJsonUtility.GetId(c).SourceId)
            .ThenBy(c => c.name, StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<CutsceneDefinition>();

        OpenModalShell(modalHost, $"Pick Cutscene — {slotLabel}", allowClear: true,
            onClear: () => onPicked?.Invoke(null, false),
            out var modal, out var body, out var searchInput,
            clearLabel: "Use Default");

        var extraBar = EditorUiHelpers.CreateListRow(body, "CutsceneQuickActions", 24f, 6f);
        UiFactory.CreateButton("DisableBtn", extraBar.transform, "Disable Cutscene (None)", () =>
        {
            UnityEngine.Object.Destroy(modal);
            onPicked?.Invoke(null, true);
        }, UiFactory.BgButtonDanger, 11, 165f, 22f);

        var statusTxt = isDisabled
            ? "Current: Disabled (None)"
            : (current != null ? $"Current: [{GameDataJsonUtility.GetId(current)}] {current.name}" : "Current: Default");
        UiFactory.CreateText("CurState", extraBar.transform, statusTxt, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var (scroll, content) = UiFactory.CreateScrollView("CutsceneScroll", body);
        scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

        var query = string.Empty;
        void Rebuild()
        {
            ClearChildren(content);
            var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

            foreach (var cs in cutscenes)
            {
                var cName = !string.IsNullOrWhiteSpace(cs.name) ? cs.name : "(Unnamed)";
                var id = GameDataJsonUtility.GetId(cs);
                if (q != null
                    && cName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && id.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var captured = cs;
                var isSelected = !isDisabled && ReferenceEquals(cs, current);
                var row = UiFactory.CreatePanel($"Cs_{id}", content, isSelected ? UiFactory.BgRowSelected : UiFactory.BgRow);
                row.AddComponent<LayoutElement>().preferredHeight = 30f;
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(8, 6, 2, 2);
                hlg.spacing = 6;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                var stepCount = cs.steps?.Count ?? 0;
                var lbl = UiFactory.CreateText("Name", row.transform, $"[{id}] {cName}  ({stepCount} steps)", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("Select", row.transform, "Select", () =>
                {
                    UnityEngine.Object.Destroy(modal);
                    onPicked?.Invoke(captured, false);
                }, UiFactory.BgButtonAccent, 11, 68f, 22f);
            }
        }

        searchInput.onValueChanged.AddListener(v =>
        {
            query = v;
            Rebuild();
        });
        Rebuild();
    }

    private static void OpenModalShell(
        Transform modalHost,
        string title,
        bool allowClear,
        Action onClear,
        out GameObject modal,
        out Transform body,
        out InputField searchInput,
        string clearLabel = "Clear")
    {
        modal = UiFactory.CreatePanel("CustomDatePickerBackdrop", modalHost, new Color(0.03f, 0.04f, 0.06f, 0.80f));
        var bdRt = modal.GetComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;

        var card = UiFactory.CreatePanel("PickerCard", modal.transform, new Color(0.10f, 0.11f, 0.15f, 0.99f));
        var rt = card.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.18f, 0.10f);
        rt.anchorMax = new Vector2(0.82f, 0.90f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 6, 6);
        vlg.spacing = 4;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var hdr = UiFactory.CreatePanel("Hdr", card.transform, UiFactory.BgPanel);
        var hdrLe = hdr.AddComponent<LayoutElement>();
        hdrLe.minHeight = 26f;
        hdrLe.preferredHeight = 26f;
        hdrLe.flexibleHeight = 0f;
        var hHlg = hdr.AddComponent<HorizontalLayoutGroup>();
        hHlg.padding = new RectOffset(8, 6, 2, 2);
        hHlg.spacing = 6;
        hHlg.childControlWidth = true;
        hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false;

        UiFactory.CreateText("Title", hdr.transform, title, 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (allowClear)
        {
            var capturedModal = modal;
            UiFactory.CreateButton("ClearBtn", hdr.transform, clearLabel, () =>
            {
                UnityEngine.Object.Destroy(capturedModal);
                onClear?.Invoke();
            }, UiFactory.BgButton, 11, 88f, 20f);
        }

        var modalToClose = modal;
        UiFactory.CreateButton("CloseBtn", hdr.transform, "Close", () =>
        {
            UnityEngine.Object.Destroy(modalToClose);
        }, UiFactory.BgButtonDanger, 11, 64f, 20f);

        searchInput = UiFactory.CreateInputField("Search", card.transform, string.Empty, null, false, 24f, "Search by name or ID...");
        body = card.transform;
    }

    private static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
