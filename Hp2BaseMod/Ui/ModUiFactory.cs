using System;
using System.Collections.Generic;
using Hp2BaseMod.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// General-purpose runtime uGUI and TextMeshPro construction helpers matching HuniePop 2 typography,
/// dynamic font atlas refresh handling, procedural 9-slice fallback panels, and hover-swap buttons.
/// </summary>
public static class ModUiFactory
{
    private static readonly Color DEFAULT_PANEL_COLOR = new(0.08f, 0.16f, 0.30f, 0.94f);
    private static readonly Color DEFAULT_BORDER_COLOR = new(0.55f, 0.85f, 1f, 0.90f);
    private static readonly Color DEFAULT_BTN_NORMAL_COLOR = new(0.10f, 0.26f, 0.48f, 0.96f);
    private static readonly Color DEFAULT_BTN_DISABLED_COLOR = new(0.14f, 0.18f, 0.26f, 0.75f);
    private static readonly Color DEFAULT_BTN_TEXT_COLOR = Color.white;
    private static readonly Color DEFAULT_MUTED_TEXT_COLOR = new(0.65f, 0.80f, 0.92f, 1f);

    private static readonly Dictionary<string, TMP_FontAsset> _tmpFontCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Material> _tmpMaterialCache = new(StringComparer.OrdinalIgnoreCase);

    private static Sprite _panelFillSprite;
    private static Sprite _panelBorderSprite;

    /// <summary>
    /// Resolves a legacy Unity <see cref="Font"/> matching HuniePop 2's UI dialog font, falling back to <c>teen</c> or <c>Arial.ttf</c>.
    /// </summary>
    public static Font ResolveUiFont()
    {
        var dialogFont = Game.Session?.gameCanvas?.dollRight?.dialogText?.font;
        if (dialogFont != null) return dialogFont;

        if (Game.Session?.Dialog?.dialogOptionsWindow is UiWindowDialogOptions optWin
            && optWin.dialogOptions?.Count > 0
            && optWin.dialogOptions[0]?.dialogLabel?.font != null)
        {
            return optWin.dialogOptions[0].dialogLabel.font;
        }

        var loadedFonts = Resources.FindObjectsOfTypeAll<Font>();
        if (loadedFonts != null && loadedFonts.Length > 0)
        {
            for (var i = 0; i < loadedFonts.Length; i++)
            {
                if (loadedFonts[i] != null && loadedFonts[i].name == "teen")
                {
                    return loadedFonts[i];
                }
            }

            if (loadedFonts[0] != null) return loadedFonts[0];
        }

        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    /// <summary>
    /// Resolves and caches a loaded <see cref="TMP_FontAsset"/> by name, falling back through HuniePop 2's Exo fonts.
    /// </summary>
    public static TMP_FontAsset ResolveTmpFont(string preferredName = "exo_bold")
    {
        if (!string.IsNullOrEmpty(preferredName) && _tmpFontCache.TryGetValue(preferredName, out var cached))
        {
            if (cached != null && cached.atlasTexture != null)
            {
                if (cached.characterLookupTable == null) cached.ReadFontAssetDefinition();
                return cached;
            }

            _tmpFontCache.Remove(preferredName);
        }

        var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        TMP_FontAsset fallback = null;
        if (all != null)
        {
            for (var i = 0; i < all.Length; i++)
            {
                var fa = all[i];
                if (fa == null || fa.atlasTexture == null) continue;

                fallback ??= fa;
                if (!string.IsNullOrEmpty(preferredName) && string.Equals(fa.name, preferredName, StringComparison.OrdinalIgnoreCase))
                {
                    if (fa.characterLookupTable == null) fa.ReadFontAssetDefinition();
                    _tmpFontCache[preferredName] = fa;
                    return fa;
                }
            }

            string[] fallbacks = { "exo_bold", "exo_demibold", "exo_extrabold" };
            for (var f = 0; f < fallbacks.Length; f++)
            {
                for (var i = 0; i < all.Length; i++)
                {
                    var fa = all[i];
                    if (fa != null && fa.atlasTexture != null && string.Equals(fa.name, fallbacks[f], StringComparison.OrdinalIgnoreCase))
                    {
                        if (fa.characterLookupTable == null) fa.ReadFontAssetDefinition();
                        return fa;
                    }
                }
            }
        }

        var result = fallback ?? TMP_Settings.defaultFontAsset;
        if (result != null && result.characterLookupTable == null)
        {
            result.ReadFontAssetDefinition();
        }

        return result;
    }

    /// <summary>
    /// Resolves and caches a usable TextMeshPro SDF <see cref="Material"/> matching <paramref name="fontAsset"/>'s atlas texture.
    /// </summary>
    public static Material ResolveTmpMaterial(string matName, TMP_FontAsset fontAsset = null)
    {
        if (string.IsNullOrEmpty(matName)) return null;

        if (_tmpMaterialCache.TryGetValue(matName, out var cached))
        {
            if (IsUsableTmpMaterial(cached, fontAsset))
            {
                return cached;
            }

            _tmpMaterialCache.Remove(matName);
        }

        var all = Resources.FindObjectsOfTypeAll<Material>();
        if (all != null)
        {
            for (var i = 0; i < all.Length; i++)
            {
                var mat = all[i];
                if (mat == null) continue;

                if (string.Equals(mat.name, matName, StringComparison.OrdinalIgnoreCase) && IsUsableTmpMaterial(mat, fontAsset))
                {
                    _tmpMaterialCache[matName] = mat;
                    return mat;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Ensures the procedural anti-aliased 9-slice rounded-rectangle fill and border fallback sprites are initialized.
    /// </summary>
    public static void EnsureFallbackSprites(out Sprite fillSprite, out Sprite borderSprite)
    {
        EnsureFallbackSprites();
        fillSprite = _panelFillSprite;
        borderSprite = _panelBorderSprite;
    }

    /// <summary>
    /// Ensures the procedural anti-aliased 9-slice rounded-rectangle fill and border fallback sprites are initialized.
    /// </summary>
    public static void EnsureFallbackSprites()
    {
        if (_panelFillSprite != null && _panelBorderSprite != null) return;

        const int w = 64;
        const int h = 64;
        const float radius = 14f;
        const float borderThickness = 2.5f;
        var borderVec = new Vector4(18f, 18f, 18f, 18f);

        var fillPixels = new Color32[w * h];
        var borderPixels = new Color32[w * h];

        var halfW = w * 0.5f;
        var halfH = h * 0.5f;
        var boxW = halfW - radius - 1f;
        var boxH = halfH - radius - 1f;

        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var px = Mathf.Abs(x + 0.5f - halfW) - boxW;
                var py = Mathf.Abs(y + 0.5f - halfH) - boxH;
                var dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                    + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                var fillAlpha = Mathf.Clamp01(0.5f - dist);
                fillPixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(fillAlpha * 255f));

                var innerAlpha = Mathf.Clamp01(0.5f - (dist + borderThickness));
                var borderAlpha = Mathf.Clamp01(fillAlpha - innerAlpha);
                borderPixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(borderAlpha * 255f));
            }
        }

        _panelFillSprite = CreateSlicedSprite("Hp2BaseMod_UiFill", w, h, fillPixels, borderVec);
        _panelBorderSprite = CreateSlicedSprite("Hp2BaseMod_UiBorder", w, h, borderPixels, borderVec);
    }

    /// <summary>
    /// Creates an anchored UI panel using <paramref name="customSprite"/> or the procedural 9-slice fallback.
    /// </summary>
    public static GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color? bgColor = null,
        Color? borderColor = null,
        Sprite customSprite = null)
    {
        EnsureFallbackSprites();

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = parent.gameObject.layer;

        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;

        var bg = go.GetComponent<Image>();
        if (customSprite != null)
        {
            bg.sprite = customSprite;
            bg.type = customSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = bgColor ?? Color.white;
            return go;
        }

        bg.sprite = _panelFillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor ?? DEFAULT_PANEL_COLOR;

        var borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderGo.layer = go.layer;
        var borderRect = borderGo.GetComponent<RectTransform>();
        borderRect.SetParent(rect, false);
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;

        var border = borderGo.GetComponent<Image>();
        border.sprite = _panelBorderSprite;
        border.type = Image.Type.Sliced;
        border.color = borderColor ?? DEFAULT_BORDER_COLOR;
        border.raycastTarget = false;

        return go;
    }

    /// <summary>
    /// Formats HuniePop 2 inline <c>[[...]]</c> rich-text tags for standard TextMeshPro / uGUI text rendering.
    /// </summary>
    public static string FormatRichText(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        if (!raw.Contains("[[") || Game.Manager?.Ui == null) return raw;

        return Game.Manager.Ui.ColorizeText(raw, false, false).Replace("#|#", string.Empty);
    }

    /// <summary>
    /// Creates a <see cref="TextMeshProUGUI"/> child stretched to fill <paramref name="parent"/>.
    /// </summary>
    public static TextMeshProUGUI CreateTmpText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
        string fontName = "exo_bold",
        string materialName = "exo_bold_phone")
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = parent.gameObject.layer;

        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        // Add TextMeshProUGUI after parenting and sizing so Awake/OnEnable bind to the real Canvas and RectTransform.
        var tmp = go.AddComponent<TextMeshProUGUI>();
        var fontAsset = ResolveTmpFont(fontName);
        if (fontAsset != null)
        {
            tmp.font = fontAsset;
            var mat = ResolveTmpMaterial(materialName, fontAsset) ?? fontAsset.material;
            if (mat != null)
            {
                tmp.fontSharedMaterial = mat;
            }
        }

        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.richText = true;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.text = FormatRichText(content);
        tmp.SetAllDirty();
        return tmp;
    }

    /// <summary>
    /// Creates a legacy <see cref="Text"/> child with automatic dynamic font atlas rebuild protection.
    /// </summary>
    public static Text CreateText(
        string name,
        Transform parent,
        string content,
        int fontSize,
        Color color,
        TextAnchor alignment = TextAnchor.MiddleLeft,
        FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = parent.gameObject.layer;

        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        var text = go.AddComponent<Text>();
        var uiFont = ResolveUiFont();
        text.font = uiFont;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = FormatRichText(content);
        text.raycastTarget = false;
        RequestTextGlyphs(uiFont, text.text, text.fontSize, text.fontStyle, text.supportRichText);
        if (!CanvasUpdateRegistry.IsRebuildingGraphics() && !CanvasUpdateRegistry.IsRebuildingLayout())
        {
            text.SetAllDirty();
        }

        if (uiFont != null)
        {
            var refresher = go.AddComponent<DynamicFontRefresher>();
            refresher.Bind(text, uiFont);
        }

        return text;
    }

    /// <summary>
    /// Creates a uGUI <see cref="Button"/> with optional sprite hover swapping, procedural fallback panel, and TMP label.
    /// </summary>
    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        int fontSize,
        Action onClick,
        bool interactable = true,
        Color? bgColorOverride = null,
        Color? borderColorOverride = null,
        Color? textColorOverride = null,
        bool playClickSfx = true,
        Sprite normalSprite = null,
        Sprite overSprite = null)
    {
        EnsureFallbackSprites();

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = parent.gameObject.layer;

        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;

        var image = go.GetComponent<Image>();
        if (normalSprite != null)
        {
            image.sprite = normalSprite;
            image.type = normalSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = interactable
                ? (bgColorOverride ?? Color.white)
                : new Color(0.55f, 0.58f, 0.65f, 0.65f);
        }
        else
        {
            image.sprite = _panelFillSprite;
            image.type = Image.Type.Sliced;
            image.color = interactable
                ? (bgColorOverride ?? DEFAULT_BTN_NORMAL_COLOR)
                : DEFAULT_BTN_DISABLED_COLOR;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGo.layer = go.layer;
            var borderRect = borderGo.GetComponent<RectTransform>();
            borderRect.SetParent(rect, false);
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = _panelBorderSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = interactable
                ? (borderColorOverride ?? DEFAULT_BORDER_COLOR)
                : DEFAULT_MUTED_TEXT_COLOR;
            borderImg.raycastTarget = false;
        }

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = image;
        btn.interactable = interactable;
        btn.onClick.AddListener(() =>
        {
            if (playClickSfx)
            {
                UiAudioUtility.PlayButtonPress();
            }

            onClick?.Invoke();
        });

        if (normalSprite != null && overSprite != null)
        {
            var hover = go.AddComponent<ButtonHoverSwapBehavior>();
            hover.Image = image;
            hover.Normal = normalSprite;
            hover.Over = overSprite;
            hover.Button = btn;
        }

        var text = CreateTmpText(
            "Label",
            rect,
            label,
            fontSize,
            interactable ? (textColorOverride ?? DEFAULT_BTN_TEXT_COLOR) : DEFAULT_MUTED_TEXT_COLOR,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        text.rectTransform.offsetMin = new Vector2(8f, 4f);
        text.rectTransform.offsetMax = new Vector2(-8f, -4f);

        return btn;
    }

    /// <summary>
    /// Attaches or updates a <see cref="LayoutElement"/> on <paramref name="go"/>.
    /// </summary>
    public static void SetLayoutElement(GameObject go, float minH = -1f, float prefH = -1f, float flexH = -1f, float minW = -1f, float prefW = -1f, float flexW = -1f)
    {
        if (go == null) return;

        var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        if (minH >= 0f) le.minHeight = minH;
        if (prefH >= 0f) le.preferredHeight = prefH;
        if (flexH >= 0f) le.flexibleHeight = flexH;
        if (minW >= 0f) le.minWidth = minW;
        if (prefW >= 0f) le.preferredWidth = prefW;
        if (flexW >= 0f) le.flexibleWidth = flexW;
    }

    /// <summary>
    /// Pre-requests characters (including <c>&lt;b&gt;</c> and <c>&lt;i&gt;</c> styles) in a dynamic <see cref="Font"/> atlas.
    /// </summary>
    public static void RequestTextGlyphs(Font font, string rawText, int fontSize, FontStyle style, bool richText)
    {
        if (font == null || string.IsNullOrEmpty(rawText)) return;

        font.RequestCharactersInTexture(rawText, fontSize, style);
        if (!richText) return;

        if (rawText.IndexOf("<b>", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            var boldStyle = (style == FontStyle.Italic || style == FontStyle.BoldAndItalic)
                ? FontStyle.BoldAndItalic
                : FontStyle.Bold;
            font.RequestCharactersInTexture(rawText, fontSize, boldStyle);
        }

        if (rawText.IndexOf("<i>", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            var italicStyle = (style == FontStyle.Bold || style == FontStyle.BoldAndItalic)
                ? FontStyle.BoldAndItalic
                : FontStyle.Italic;
            font.RequestCharactersInTexture(rawText, fontSize, italicStyle);
        }
    }

    private static bool IsUsableTmpMaterial(Material mat, TMP_FontAsset fontAsset)
    {
        if (mat == null || mat.shader == null || mat.mainTexture == null) return false;
        if (fontAsset != null && fontAsset.atlasTexture != null && mat.mainTexture != fontAsset.atlasTexture) return false;
        if (ShaderUtilities.IsMaskingEnabled(mat)) return false;
        if (mat.HasProperty(ShaderUtilities.ID_FaceColor) && mat.GetColor(ShaderUtilities.ID_FaceColor).a <= 0.01f) return false;
        return true;
    }

    private static Sprite CreateSlicedSprite(string name, int w, int h, Color32[] pixels, Vector4 border)
    {
        var tex = new Texture2D(w, h, TextureFormat.ARGB32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        return Sprite.Create(
            tex,
            new Rect(0f, 0f, w, h),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            border);
    }

    /// <summary>
    /// Refreshes a legacy <see cref="Text"/> component whenever Unity rebuilds its dynamic font atlas.
    /// </summary>
    private sealed class DynamicFontRefresher : MonoBehaviour
    {
        private Text _text;
        private Font _font;
        private bool _subscribed;
        private bool _pendingRebuild;

        public void Bind(Text text, Font font)
        {
            _text = text;
            _font = font;
            if (_font != null && !_subscribed)
            {
                Font.textureRebuilt += OnFontTextureRebuilt;
                _subscribed = true;
            }
        }

        private void OnFontTextureRebuilt(Font rebuiltFont)
        {
            if (rebuiltFont != _font || _text == null) return;

            // CanvasUpdateRegistry rejects SetAllDirty() while inside PerformUpdate(), so defer to LateUpdate.
            if (CanvasUpdateRegistry.IsRebuildingGraphics() || CanvasUpdateRegistry.IsRebuildingLayout())
            {
                _pendingRebuild = true;
                return;
            }

            ApplyRebuild();
        }

        private void LateUpdate()
        {
            if (!_pendingRebuild) return;
            _pendingRebuild = false;
            ApplyRebuild();
        }

        private void ApplyRebuild()
        {
            if (_text == null || _font == null) return;

            RequestTextGlyphs(_font, _text.text, _text.fontSize, _text.fontStyle, _text.supportRichText);
            _text.cachedTextGenerator.Invalidate();
            _text.FontTextureChanged();
            _text.SetAllDirty();
        }

        private void OnDestroy()
        {
            if (_subscribed)
            {
                Font.textureRebuilt -= OnFontTextureRebuilt;
                _subscribed = false;
            }
        }
    }

    /// <summary>
    /// Swaps normal and hover sprites on a uGUI <see cref="Image"/> when a <see cref="Button"/> is hovered.
    /// </summary>
    public sealed class ButtonHoverSwapBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>Target image whose sprite is swapped.</summary>
        public Image Image;

        /// <summary>Sprite shown when not hovered.</summary>
        public Sprite Normal;

        /// <summary>Sprite shown while hovered.</summary>
        public Sprite Over;

        /// <summary>Optional button whose interactable state gates hover swapping.</summary>
        public Button Button;

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Button != null && !Button.interactable) return;
            if (Image != null && Over != null) Image.sprite = Over;
        }

        /// <inheritdoc/>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (Image != null && Normal != null) Image.sprite = Normal;
        }
    }
}
