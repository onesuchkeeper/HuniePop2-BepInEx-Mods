using DG.Tweening;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod;

/// <summary>
/// Expansion for <see cref="UiDialogOption"/> exposing its original anchored Y position.
/// </summary>
[Expansion(typeof(UiDialogOption))]
public partial class ExpandedUiDialogOption
{
    [HarmonyPatch(typeof(UiDialogOption))]
    private static class Patch
    {
        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy(UiDialogOption __instance)
            => Destroy(__instance);
    }

    internal float OrigYInternal
    {
        get => _origY;
        set => _origY = value;
    }
}

/// <summary>
/// Expands <see cref="UiWindowDialogOptions"/> to clone additional option rows dynamically when more
/// dialog options are shown than the prefab initially contains (for example, custom Hub options),
/// and wraps overflowing lists in a vertical scroll panel that starts shifted down so it scrolls up on open.
/// </summary>
[Expansion(typeof(UiWindowDialogOptions))]
public partial class ExpandedUiWindowDialogOptions
{
    private const float DefaultOptionStepY = -74f;
    private const float VanillaCenterOffsetPerExtraOption = 74f;
    private const float ViewportHorizontalPadding = 80f;
    private const float ViewportVerticalPadding = 28f;
    private const float ScrollSensitivity = 36f;
    private const float ScrollElasticity = 0.15f;
    private const float ScrollbarWidth = 12f;
    private const float ScrollbarRightInset = 18f;
    private const float ScrollFadeDuration = 0.32f;

    [HarmonyPatch(typeof(UiWindowDialogOptions))]
    private static class Patch
    {
        [HarmonyPatch(nameof(UiWindowDialogOptions.Init))]
        [HarmonyPrefix]
        private static void Init_Prefix(UiWindowDialogOptions __instance)
            => Get(__instance).OnInitPrefix();

        [HarmonyPatch(nameof(UiWindowDialogOptions.Init))]
        [HarmonyPostfix]
        private static void Init_Postfix(UiWindowDialogOptions __instance)
            => Get(__instance).OnInitPostfix();

        [HarmonyPatch(nameof(UiWindowDialogOptions.Show))]
        [HarmonyPostfix]
        private static void Show_Postfix(UiWindowDialogOptions __instance, Sequence sequence)
            => Get(__instance).OnShow(sequence);

        [HarmonyPatch(nameof(UiWindowDialogOptions.Hide))]
        [HarmonyPostfix]
        private static void Hide_Postfix(UiWindowDialogOptions __instance, Sequence sequence)
            => Get(__instance).OnHide(sequence);

        [HarmonyPatch(nameof(UiWindowDialogOptions.OnHidden))]
        [HarmonyPostfix]
        private static void OnHidden(UiWindowDialogOptions __instance)
        {
            Get(__instance).OnWindowHidden();
            Destroy(__instance);
        }
    }

    private int _defaultOptionCount;
    private bool _scrollInitialized;
    private GameObject _scrollGo;
    private GameObject _scrollbarGo;
    private CanvasGroup _scrollbarCanvasGroup;

    private void OnInitPrefix()
    {
        CleanupScrollPanel();

        if (_defaultOptionCount <= 0 && _core.dialogOptions != null)
        {
            int originalCount = 0;
            for (int i = 0; i < _core.dialogOptions.Count; i++)
            {
                var opt = _core.dialogOptions[i];
                if (opt != null && !opt.name.Contains("_Mod_"))
                {
                    originalCount++;
                }
            }
            _defaultOptionCount = originalCount > 0 ? originalCount : _core.dialogOptions.Count;
        }

        var infos = Game.Session?.Dialog?.dialogOptionInfos;
        if (infos == null || _core.dialogOptions == null || _core.dialogOptions.Count == 0)
        {
            return;
        }

        EnsureOptionCapacity(_core, infos.Count);
    }

    private void OnInitPostfix()
    {
        if (_scrollInitialized || _defaultOptionCount <= 0)
        {
            return;
        }

        var infos = Game.Session?.Dialog?.dialogOptionInfos;
        if (infos == null || infos.Count <= _defaultOptionCount || _core.optionsContainer == null)
        {
            return;
        }

        SetupScrollPanel(infos.Count);
        _scrollInitialized = true;
    }

    private void OnShow(Sequence sequence)
    {
        if (_scrollbarCanvasGroup == null) return;

        if (sequence != null)
        {
            sequence.Insert(0f, _scrollbarCanvasGroup.DOFade(1f, ScrollFadeDuration).SetEase(Ease.Linear));
        }
        else
        {
            _scrollbarCanvasGroup.alpha = 1f;
        }
    }

    private void OnHide(Sequence sequence)
    {
        if (_scrollbarCanvasGroup == null) return;

        if (sequence != null)
        {
            sequence.Insert(0f, _scrollbarCanvasGroup.DOFade(0f, ScrollFadeDuration).SetEase(Ease.Linear));
        }
        else
        {
            _scrollbarCanvasGroup.alpha = 0f;
        }
    }

    private void OnWindowHidden()
    {
        CleanupScrollPanel();
    }

    private void CleanupScrollPanel()
    {
        if (_core.optionsContainer != null && _core.rectTransform != null && _core.optionsContainer.parent != _core.rectTransform)
        {
            int targetIndex = _scrollGo != null && _scrollGo.transform.parent == _core.rectTransform
                ? _scrollGo.transform.GetSiblingIndex()
                : _core.optionsContainer.GetSiblingIndex();

            _core.optionsContainer.SetParent(_core.rectTransform, false);
            _core.optionsContainer.SetSiblingIndex(targetIndex);
            _core.optionsContainer.localScale = Vector3.one;
            _core.optionsContainer.localRotation = Quaternion.identity;
        }

        if (_scrollbarGo != null)
        {
            Object.Destroy(_scrollbarGo);
            _scrollbarGo = null;
            _scrollbarCanvasGroup = null;
        }

        if (_scrollGo != null)
        {
            Object.Destroy(_scrollGo);
            _scrollGo = null;
        }

        _scrollInitialized = false;
    }

    internal static bool ShouldShowScrollbar(float viewportHeight, float totalContentHeight)
        => totalContentHeight > viewportHeight + 0.5f;

    private void SetupScrollPanel(int optionCount)
    {
        var windowRect = _core.rectTransform;
        var optionsContainer = _core.optionsContainer;
        var options = _core.dialogOptions;

        // Position optionsContainer where the default-capacity list sits so the visible top rows
        // match vanilla placement when scrolled to the top.
        int overflowCount = optionCount - _defaultOptionCount;
        optionsContainer.anchoredPosition -= Vector2.up * (VanillaCenterOffsetPerExtraOption * overflowCount);

        MeasureOptionsBounds(windowRect, options, _defaultOptionCount,
            out float viewMinX, out float viewMaxX, out float viewMinY, out float viewMaxY);

        MeasureOptionsBounds(windowRect, options, optionCount,
            out float allMinX, out float allMaxX, out float contentMinY, out _);

        viewMinX = Mathf.Min(viewMinX, allMinX);
        viewMaxX = Mathf.Max(viewMaxX, allMaxX);

        float viewportWidth = Mathf.Max(100f, (viewMaxX - viewMinX) + ViewportHorizontalPadding * 2f);
        float viewportHeight = Mathf.Max(100f, (viewMaxY - viewMinY) + ViewportVerticalPadding * 2f);
        float viewportCenterX = (viewMinX + viewMaxX) * 0.5f;
        float viewportCenterY = (viewMinY + viewMaxY) * 0.5f;

        var scrollGo = new GameObject("DialogOptionsScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        scrollGo.layer = _core.gameObject.layer;
        _scrollGo = scrollGo;

        var viewportRect = scrollGo.GetComponent<RectTransform>();
        viewportRect.SetParent(windowRect, false);
        viewportRect.SetSiblingIndex(optionsContainer.GetSiblingIndex());
        viewportRect.anchorMin = new Vector2(0.5f, 0.5f);
        viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.localPosition = new Vector3(viewportCenterX, viewportCenterY, 0f);
        viewportRect.sizeDelta = new Vector2(viewportWidth, viewportHeight);

        var hitImage = scrollGo.GetComponent<Image>();
        hitImage.color = new Color(1f, 1f, 1f, 0f);
        hitImage.raycastTarget = true;

        var contentGo = new GameObject("DialogOptionsContent", typeof(RectTransform));
        contentGo.layer = _core.gameObject.layer;

        var contentRect = contentGo.GetComponent<RectTransform>();
        contentRect.SetParent(viewportRect, false);
        contentRect.anchorMin = new Vector2(0.5f, 1f);
        contentRect.anchorMax = new Vector2(0.5f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;

        float viewTopInWindow = viewMaxY + ViewportVerticalPadding;
        float contentBottomInWindow = contentMinY - ViewportVerticalPadding;
        float totalContentHeight = Mathf.Max(viewportHeight, viewTopInWindow - contentBottomInWindow);
        contentRect.sizeDelta = new Vector2(viewportWidth, totalContentHeight);

        optionsContainer.SetParent(contentRect, true);

        var scrollRect = scrollGo.GetComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = ScrollElasticity;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = ScrollSensitivity;
        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        scrollRect.verticalNormalizedPosition = 1f;

        if (ShouldShowScrollbar(viewportHeight, totalContentHeight))
        {
            var scrollbar = CreateScrollbar(
                windowRect,
                viewportRect.GetSiblingIndex() + 1,
                viewportCenterX + viewportWidth * 0.5f - ScrollbarRightInset,
                viewportCenterY,
                Mathf.Max(40f, viewportHeight - ViewportVerticalPadding),
                Mathf.Clamp01(viewportHeight / totalContentHeight));

            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scrollRect.verticalScrollbarSpacing = 0f;
        }

        // Start shifted down so Elastic ScrollRect smoothly springs upward on open, matching style lists.
        contentRect.anchoredPosition = new Vector2(0f, -viewportHeight * 0.5f);
    }

    private Scrollbar CreateScrollbar(
        RectTransform windowRect,
        int siblingIndex,
        float localX,
        float localY,
        float height,
        float handleSize)
    {
        var sbGo = new GameObject("DialogOptionsScrollbar", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Scrollbar));
        sbGo.layer = _core.gameObject.layer;
        _scrollbarGo = sbGo;

        var sbRt = sbGo.GetComponent<RectTransform>();
        sbRt.SetParent(windowRect, false);
        sbRt.SetSiblingIndex(siblingIndex);
        sbRt.anchorMin = new Vector2(0.5f, 0.5f);
        sbRt.anchorMax = new Vector2(0.5f, 0.5f);
        sbRt.pivot = new Vector2(0.5f, 0.5f);
        sbRt.localPosition = new Vector3(localX, localY, 0f);
        sbRt.sizeDelta = new Vector2(ScrollbarWidth, height);

        var trackImg = sbGo.GetComponent<Image>();
        trackImg.color = new Color(0.08f, 0.06f, 0.12f, 0.72f);
        trackImg.raycastTarget = true;

        _scrollbarCanvasGroup = sbGo.GetComponent<CanvasGroup>();
        _scrollbarCanvasGroup.alpha = 0f;

        var slideAreaGo = new GameObject("Sliding Area", typeof(RectTransform));
        slideAreaGo.layer = _core.gameObject.layer;
        var slideRt = slideAreaGo.GetComponent<RectTransform>();
        slideRt.SetParent(sbRt, false);
        slideRt.anchorMin = Vector2.zero;
        slideRt.anchorMax = Vector2.one;
        slideRt.offsetMin = new Vector2(2f, 2f);
        slideRt.offsetMax = new Vector2(-2f, -2f);

        var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.layer = _core.gameObject.layer;
        var handleRt = handleGo.GetComponent<RectTransform>();
        handleRt.SetParent(slideRt, false);
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = Vector2.one;
        handleRt.offsetMin = Vector2.zero;
        handleRt.offsetMax = Vector2.zero;

        var handleImg = handleGo.GetComponent<Image>();
        handleImg.color = new Color(0.95f, 0.55f, 0.78f, 0.92f);
        handleImg.raycastTarget = true;

        var scrollbar = sbGo.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handleImg;
        scrollbar.handleRect = handleRt;
        scrollbar.size = handleSize;
        scrollbar.value = 1f;
        scrollbar.transition = Selectable.Transition.ColorTint;
        scrollbar.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f),
            pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f),
            selectedColor = Color.white,
            disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };

        return scrollbar;
    }

    private static void MeasureOptionsBounds(
        RectTransform windowRect,
        System.Collections.Generic.List<UiDialogOption> options,
        int count,
        out float minX,
        out float maxX,
        out float minY,
        out float maxY)
    {
        minX = float.MaxValue;
        maxX = float.MinValue;
        minY = float.MaxValue;
        maxY = float.MinValue;

        var corners = new Vector3[4];
        int limit = Mathf.Min(count, options.Count);

        for (int i = 0; i < limit; i++)
        {
            var option = options[i];
            if (option == null) continue;

            var rt = option.rectTransform;
            if (rt != null && rt.rect.width > 1f && rt.rect.height > 1f)
            {
                AccumulateRect(windowRect, rt, corners, ref minX, ref maxX, ref minY, ref maxY);
            }
            else
            {
                var graphics = option.GetComponentsInChildren<Graphic>(true);
                for (int g = 0; g < graphics.Length; g++)
                {
                    if (graphics[g] != null && graphics[g].rectTransform != null)
                    {
                        AccumulateRect(windowRect, graphics[g].rectTransform, corners, ref minX, ref maxX, ref minY, ref maxY);
                    }
                }
            }
        }

        if (minX == float.MaxValue)
        {
            minX = -250f;
            maxX = 250f;
            minY = -200f;
            maxY = 200f;
        }
    }

    private static void AccumulateRect(
        RectTransform windowRect,
        RectTransform target,
        Vector3[] corners,
        ref float minX,
        ref float maxX,
        ref float minY,
        ref float maxY)
    {
        target.GetWorldCorners(corners);
        for (int c = 0; c < 4; c++)
        {
            Vector3 local = windowRect.InverseTransformPoint(corners[c]);
            if (local.x < minX) minX = local.x;
            if (local.x > maxX) maxX = local.x;
            if (local.y < minY) minY = local.y;
            if (local.y > maxY) maxY = local.y;
        }
    }

    internal static void EnsureOptionCapacity(UiWindowDialogOptions window, int requiredCount)
    {
        var options = window.dialogOptions;
        if (options.Count == 0 || requiredCount <= options.Count) return;

        float stepY = options.Count >= 2
            ? options[1].origY - options[0].origY
            : DefaultOptionStepY;

        if (Mathf.Approximately(stepY, 0f))
        {
            stepY = DefaultOptionStepY;
        }

        var template = options[options.Count - 1];
        var parent = template.transform.parent;

        while (options.Count < requiredCount)
        {
            var prev = options[options.Count - 1];
            float nextY = prev.origY + stepY;

            var clone = Object.Instantiate(template, parent);
            clone.name = $"{template.name}_Mod_{options.Count}";
            clone.rectTransform.anchoredPosition = new Vector2(prev.rectTransform.anchoredPosition.x, nextY);
            ExpandedUiDialogOption.Get(clone).OrigYInternal = nextY;
            clone.canvasGroup.alpha = 0f;
            clone.canvasGroup.blocksRaycasts = false;
            options.Add(clone);
        }
    }
}
