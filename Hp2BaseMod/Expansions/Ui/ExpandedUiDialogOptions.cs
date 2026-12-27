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

        [HarmonyPatch(nameof(UiWindowDialogOptions.OnHidden))]
        [HarmonyPostfix]
        private static void OnHidden(UiWindowDialogOptions __instance)
            => Destroy(__instance);
    }

    private int _defaultOptionCount;
    private bool _scrollInitialized;

    private void OnInitPrefix()
    {
        if (_defaultOptionCount <= 0 && _core.dialogOptions != null)
        {
            _defaultOptionCount = _core.dialogOptions.Count;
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

        // Start shifted down so Elastic ScrollRect smoothly springs upward on open, matching style lists.
        contentRect.anchoredPosition = new Vector2(0f, -viewportHeight * 0.5f);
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
