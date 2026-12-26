using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Cutscenes.Ui;

/// <summary>
/// Lightweight uGUI builder helpers for the Cutscene Editor overlay.
/// </summary>
internal static class UiFactory
{
    public static readonly Color BgDark = new(0.11f, 0.12f, 0.15f, 0.97f);
    public static readonly Color BgPanel = new(0.16f, 0.17f, 0.21f, 0.98f);
    public static readonly Color BgRow = new(0.21f, 0.22f, 0.27f, 1f);
    public static readonly Color BgRowSelected = new(0.28f, 0.38f, 0.56f, 1f);
    public static readonly Color BgButton = new(0.27f, 0.30f, 0.38f, 1f);
    public static readonly Color BgButtonAccent = new(0.24f, 0.49f, 0.72f, 1f);
    public static readonly Color BgButtonDanger = new(0.60f, 0.22f, 0.24f, 1f);
    public static readonly Color BgInput = new(0.09f, 0.10f, 0.12f, 1f);
    public static readonly Color TextPrimary = new(0.94f, 0.95f, 0.97f, 1f);
    public static readonly Color TextMuted = new(0.68f, 0.71f, 0.78f, 1f);

    private static Font _defaultFont;
    public static Font DefaultFont
    {
        get
        {
            if (_defaultFont == null)
            {
                _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return _defaultFont;
        }
    }

    public static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return go;
    }

    public static Text CreateText(
        string name,
        Transform parent,
        string content,
        int fontSize = 14,
        TextAnchor alignment = TextAnchor.MiddleLeft,
        Color? color = null,
        FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var txt = go.GetComponent<Text>();
        txt.font = DefaultFont;
        txt.text = content ?? string.Empty;
        txt.fontSize = fontSize;
        txt.alignment = alignment;
        txt.color = color ?? TextPrimary;
        txt.fontStyle = style;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }

    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Action onClick,
        Color? bgColor = null,
        int fontSize = 13,
        float? width = null,
        float height = 28f)
    {
        var go = CreatePanel(name, parent, bgColor ?? BgButton);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = colors;

        if (onClick != null)
        {
            btn.onClick.AddListener(() => onClick());
        }

        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        if (width.HasValue)
        {
            le.preferredWidth = width.Value;
            le.minWidth = width.Value;
        }

        var txt = CreateText("Label", go.transform, label, fontSize, TextAnchor.MiddleCenter);
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        var rt = txt.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(2, 1);
        rt.offsetMax = new Vector2(-2, -1);

        return btn;
    }

    public static InputField CreateInputField(
        string name,
        Transform parent,
        string initialValue,
        Action<string> onChanged,
        bool multiline = false,
        float height = 28f,
        string placeholderText = "")
    {
        var go = CreatePanel(name, parent, BgInput);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;

        var input = go.AddComponent<InputField>();
        input.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;

        var text = CreateText("Text", go.transform, initialValue ?? string.Empty, 13,
            multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
        text.supportRichText = false;
        var textRt = text.rectTransform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(6, 4);
        textRt.offsetMax = new Vector2(-6, -4);

        var placeholder = CreateText("Placeholder", go.transform, placeholderText, 13,
            multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, TextMuted, FontStyle.Italic);
        var phRt = placeholder.rectTransform;
        phRt.anchorMin = Vector2.zero;
        phRt.anchorMax = Vector2.one;
        phRt.offsetMin = new Vector2(6, 4);
        phRt.offsetMax = new Vector2(-6, -4);

        input.textComponent = text;
        input.placeholder = placeholder;
        input.text = initialValue ?? string.Empty;

        if (onChanged != null)
        {
            input.onValueChanged.AddListener(v => onChanged(v));
        }

        return input;
    }

    public static Toggle CreateToggle(
        string name,
        Transform parent,
        string label,
        bool initialValue,
        Action<bool> onChanged)
    {
        var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.minHeight = 26f;
        rowLe.preferredHeight = 26f;
        rowLe.flexibleHeight = 0f;

        var box = CreatePanel("Box", row.transform, BgInput);
        var boxLe = box.AddComponent<LayoutElement>();
        boxLe.minWidth = 22f;
        boxLe.preferredWidth = 22f;
        boxLe.flexibleWidth = 0f;
        boxLe.minHeight = 22f;
        boxLe.preferredHeight = 22f;

        var check = CreatePanel("Checkmark", box.transform, BgButtonAccent);
        var checkRt = check.GetComponent<RectTransform>();
        checkRt.anchorMin = new Vector2(0.18f, 0.18f);
        checkRt.anchorMax = new Vector2(0.82f, 0.82f);
        checkRt.offsetMin = Vector2.zero;
        checkRt.offsetMax = Vector2.zero;

        var toggle = row.AddComponent<Toggle>();
        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = initialValue;

        if (onChanged != null)
        {
            toggle.onValueChanged.AddListener(v => onChanged(v));
        }

        if (!string.IsNullOrEmpty(label))
        {
            var txt = CreateText("Label", row.transform, label, 13);
            var txtLe = txt.gameObject.AddComponent<LayoutElement>();
            txtLe.minWidth = 0f;
            txtLe.flexibleWidth = 1f;
        }

        return toggle;
    }

    public static Dropdown CreateDropdown(
        string name,
        Transform parent,
        IReadOnlyList<string> options,
        int selectedIndex,
        Action<int> onChanged,
        float height = 28f)
    {
        var go = CreatePanel(name, parent, BgInput);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;

        var label = CreateText("Label", go.transform, string.Empty, 13);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        var labelRt = label.rectTransform;
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(8, 2);
        labelRt.offsetMax = new Vector2(-24, -2);

        var arrow = CreateText("Arrow", go.transform, "v", 12, TextAnchor.MiddleCenter, TextMuted);
        var arrowRt = arrow.rectTransform;
        arrowRt.anchorMin = new Vector2(1, 0);
        arrowRt.anchorMax = new Vector2(1, 1);
        arrowRt.sizeDelta = new Vector2(20, 0);
        arrowRt.anchoredPosition = new Vector2(-10, 0);

        var template = CreatePanel("Template", go.transform, BgPanel);
        template.SetActive(false);
        var tplRt = template.GetComponent<RectTransform>();
        tplRt.anchorMin = new Vector2(0, 0);
        tplRt.anchorMax = new Vector2(1, 0);
        tplRt.pivot = new Vector2(0.5f, 1);
        tplRt.sizeDelta = new Vector2(0, 220);

        var scrollRect = template.AddComponent<ScrollRect>();
        var viewport = CreatePanel("Viewport", template.transform, new Color(0, 0, 0, 0));
        viewport.AddComponent<RectMask2D>();
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = new Vector2(-12f, 0f);

        var ddScrollbar = CreateScrollbar("Scrollbar", template.transform, Scrollbar.Direction.BottomToTop, 10f, isVertical: true);

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        var cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0, 1);
        cRt.anchorMax = new Vector2(1, 1);
        cRt.pivot = new Vector2(0.5f, 1);
        cRt.sizeDelta = new Vector2(0, 26);

        var item = new GameObject("Item", typeof(RectTransform), typeof(Toggle));
        item.transform.SetParent(content.transform, false);
        var itemRt = item.GetComponent<RectTransform>();
        itemRt.anchorMin = new Vector2(0, 0.5f);
        itemRt.anchorMax = new Vector2(1, 0.5f);
        itemRt.sizeDelta = new Vector2(0, 24);

        var itemBg = CreatePanel("Item Background", item.transform, BgRow);
        var ibRt = itemBg.GetComponent<RectTransform>();
        ibRt.anchorMin = Vector2.zero;
        ibRt.anchorMax = Vector2.one;
        ibRt.offsetMin = Vector2.zero;
        ibRt.offsetMax = Vector2.zero;

        var itemCheck = CreatePanel("Item Checkmark", item.transform, BgButtonAccent);
        var icRt = itemCheck.GetComponent<RectTransform>();
        icRt.anchorMin = new Vector2(0, 0.2f);
        icRt.anchorMax = new Vector2(0, 0.8f);
        icRt.pivot = new Vector2(0, 0.5f);
        icRt.sizeDelta = new Vector2(4, 0);
        icRt.anchoredPosition = new Vector2(2, 0);

        var itemLabel = CreateText("Item Label", item.transform, string.Empty, 13, TextAnchor.MiddleLeft, TextPrimary);
        itemLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        itemLabel.verticalOverflow = VerticalWrapMode.Truncate;
        var ilRt = itemLabel.rectTransform;
        ilRt.anchorMin = Vector2.zero;
        ilRt.anchorMax = Vector2.one;
        ilRt.offsetMin = new Vector2(10, 2);
        ilRt.offsetMax = new Vector2(-8, -2);

        var itemToggle = item.GetComponent<Toggle>();
        itemToggle.targetGraphic = itemBg.GetComponent<Image>();
        itemToggle.graphic = itemCheck.GetComponent<Image>();

        scrollRect.content = cRt;
        scrollRect.viewport = vpRt;
        scrollRect.verticalScrollbar = ddScrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.horizontal = false;
        scrollRect.scrollSensitivity = 48f;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        var dropdown = go.AddComponent<Dropdown>();
        dropdown.targetGraphic = go.GetComponent<Image>();
        dropdown.template = tplRt;
        dropdown.captionText = label;
        dropdown.itemText = itemLabel;

        var ddOptions = new List<Dropdown.OptionData>(options.Count);
        foreach (var opt in options)
        {
            ddOptions.Add(new Dropdown.OptionData(opt));
        }
        dropdown.options = ddOptions;
        dropdown.value = Mathf.Clamp(selectedIndex, 0, Math.Max(0, ddOptions.Count - 1));
        dropdown.RefreshShownValue();

        if (onChanged != null)
        {
            dropdown.onValueChanged.AddListener(idx => onChanged(idx));
        }

        return dropdown;
    }

    public static Slider CreateSlider(
        string name,
        Transform parent,
        float min,
        float max,
        float value,
        Action<float> onChanged,
        float height = 22f)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1;

        var bg = CreatePanel("Background", go.transform, BgInput);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 0.35f);
        bgRt.anchorMax = new Vector2(1, 0.65f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.35f);
        faRt.anchorMax = new Vector2(1, 0.65f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        var fill = CreatePanel("Fill", fillArea.transform, BgButtonAccent);
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        var haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(6, 0);
        haRt.offsetMax = new Vector2(-6, 0);

        var handle = CreatePanel("Handle", handleArea.transform, TextPrimary);
        var hRt = handle.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(12, 0);

        var slider = go.AddComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = hRt;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = Mathf.Clamp(value, min, max);

        if (onChanged != null)
        {
            slider.onValueChanged.AddListener(v => onChanged(v));
        }

        return slider;
    }

    public static Scrollbar CreateScrollbar(string name, Transform parent, Scrollbar.Direction direction, float thickness, bool isVertical)
    {
        var sbGo = CreatePanel(name, parent, new Color(0.08f, 0.09f, 0.11f, 0.95f));
        var sbRt = sbGo.GetComponent<RectTransform>();
        if (isVertical)
        {
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.sizeDelta = new Vector2(thickness, 0f);
            sbRt.anchoredPosition = Vector2.zero;
        }
        else
        {
            sbRt.anchorMin = new Vector2(0f, 0f);
            sbRt.anchorMax = new Vector2(1f, 0f);
            sbRt.pivot = new Vector2(0.5f, 0f);
            sbRt.sizeDelta = new Vector2(0f, thickness);
            sbRt.anchoredPosition = Vector2.zero;
        }

        var slideArea = new GameObject("Sliding Area", typeof(RectTransform));
        slideArea.transform.SetParent(sbGo.transform, false);
        var saRt = slideArea.GetComponent<RectTransform>();
        saRt.anchorMin = Vector2.zero;
        saRt.anchorMax = Vector2.one;
        saRt.offsetMin = new Vector2(2f, 2f);
        saRt.offsetMax = new Vector2(-2f, -2f);

        var handle = CreatePanel("Handle", slideArea.transform, new Color(0.45f, 0.50f, 0.62f, 1f));
        var hRt = handle.GetComponent<RectTransform>();
        hRt.offsetMin = Vector2.zero;
        hRt.offsetMax = Vector2.zero;

        var scrollbar = sbGo.AddComponent<Scrollbar>();
        scrollbar.handleRect = hRt;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = direction;
        return scrollbar;
    }

    public static (ScrollRect scroll, RectTransform content) CreateScrollView(string name, Transform parent)
    {
        var root = CreatePanel(name, parent, new Color(0, 0, 0, 0));
        var scroll = root.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 48f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        var viewport = CreatePanel("Viewport", root.transform, new Color(0, 0, 0, 0));
        viewport.AddComponent<RectMask2D>();
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = new Vector2(-14f, 0f);

        var vScrollbar = CreateScrollbar("Scrollbar", root.transform, Scrollbar.Direction.BottomToTop, 12f, isVertical: true);

        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0, 1);
        cRt.anchorMax = new Vector2(1, 1);
        cRt.pivot = new Vector2(0.5f, 1);
        cRt.offsetMin = Vector2.zero;
        cRt.offsetMax = Vector2.zero;

        var vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 4;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = content.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = vpRt;
        scroll.content = cRt;
        scroll.verticalScrollbar = vScrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        return (scroll, cRt);
    }

    public static GameObject CreateLabeledRow(Transform parent, string label, float labelWidth = 140f)
    {
        var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var txt = CreateText("Label", row.transform, label, 13, TextAnchor.MiddleLeft, TextMuted);
        var txtLe = txt.gameObject.AddComponent<LayoutElement>();
        txtLe.preferredWidth = labelWidth;
        txtLe.minWidth = labelWidth;

        return row;
    }
}
