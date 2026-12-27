// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Renders a modal loading overlay over the title screen with a progress bar
/// and a live scrolling view of <see cref="ModInterface.Log"/> output.
/// </summary>
internal sealed class LoadingOverlay : MonoBehaviour
{
    private const int MAX_DISPLAY_LINES = 120;
    private const int MAX_DISPLAY_CHARS = 10000;
    private const int SORTING_ORDER = 9990;

    private readonly Queue<string> _lines = new Queue<string>();
    private readonly Queue<string> _incomingLines = new Queue<string>();
    private readonly object _incomingLock = new object();
    private readonly StringBuilder _textBuilder = new StringBuilder();

    private RectTransform _progressFillRt;
    private Text _statusText;
    private Text _percentText;
    private Text _logText;
    private ScrollRect _scrollRect;
    private bool _isOpen;
    private bool _subscribed;

    internal static LoadingOverlay Create()
    {
        var go = new GameObject("Hp2BaseMod_LoadingOverlay");
        DontDestroyOnLoad(go);
        var overlay = go.AddComponent<LoadingOverlay>();
        overlay.Initialize();
        return overlay;
    }

    private void Initialize()
    {
        CreateUi();
        SubscribeAndSeedLogs();
        _isOpen = true;
    }

    internal void SetProgress(float progress, string status)
    {
        var clamped = Mathf.Clamp01(progress);
        if (_progressFillRt != null)
        {
            _progressFillRt.anchorMax = new Vector2(clamped, 1f);
        }

        if (_percentText != null)
        {
            _percentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
        }

        if (_statusText != null && !string.IsNullOrEmpty(status))
        {
            _statusText.text = status;
        }
    }

    private void Update()
    {
        if (!_isOpen)
        {
            return;
        }

        var appendedAny = false;
        lock (_incomingLock)
        {
            while (_incomingLines.Count > 0)
            {
                EnqueueDisplayLine(_incomingLines.Dequeue());
                appendedAny = true;
            }
        }

        if (appendedAny)
        {
            FlushLogs();
        }
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void SubscribeAndSeedLogs()
    {
        if (_subscribed || ModInterface.Log == null)
        {
            return;
        }

        ModInterface.Log.LogWritten += OnLogWritten;
        _subscribed = true;

        var recent = ModInterface.Log.GetRecentLines();
        for (var i = 0; i < recent.Length; i++)
        {
            if (recent[i] != null)
            {
                EnqueueDisplayLine(recent[i]);
            }
        }

        if (recent.Length > 0)
        {
            FlushLogs();
        }
    }

    private void Unsubscribe()
    {
        if (!_subscribed || ModInterface.Log == null)
        {
            return;
        }

        ModInterface.Log.LogWritten -= OnLogWritten;
        _subscribed = false;
    }

    private void OnLogWritten(string line)
    {
        if (line == null)
        {
            return;
        }

        lock (_incomingLock)
        {
            _incomingLines.Enqueue(line);
        }
    }

    private void EnqueueDisplayLine(string line)
    {
        while (_lines.Count >= MAX_DISPLAY_LINES)
        {
            _lines.Dequeue();
        }

        _lines.Enqueue(line);
    }

    private void FlushLogs()
    {
        if (_logText == null)
        {
            return;
        }

        _textBuilder.Clear();
        foreach (var line in _lines)
        {
            if (_textBuilder.Length > 0)
            {
                _textBuilder.Append('\n');
            }

            _textBuilder.Append(line);
        }

        if (_textBuilder.Length > MAX_DISPLAY_CHARS)
        {
            var trimStart = _textBuilder.Length - MAX_DISPLAY_CHARS;
            _textBuilder.Remove(0, trimStart);
        }

        _logText.text = _textBuilder.ToString();
        Canvas.ForceUpdateCanvases();
        if (_scrollRect != null && _scrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scrollRect.content);
            Canvas.ForceUpdateCanvases();
            _scrollRect.verticalNormalizedPosition = 0f;
        }
    }

    private void CreateUi()
    {
        var font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var logFont = BaseModAssets.MonospaceFont ?? font;
        var accentColor = new Color(0.9f, 0.35f, 0.65f, 1f);

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SORTING_ORDER;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // Fullscreen semi-transparent black rect blocking all input behind it
        var blockerGo = new GameObject("Blocker");
        blockerGo.transform.SetParent(transform, false);
        var blockerImg = blockerGo.AddComponent<Image>();
        blockerImg.color = new Color(0f, 0f, 0f, 0.78f);
        blockerImg.raycastTarget = true;
        var blockerRt = blockerGo.GetComponent<RectTransform>();
        blockerRt.anchorMin = Vector2.zero;
        blockerRt.anchorMax = Vector2.one;
        blockerRt.offsetMin = Vector2.zero;
        blockerRt.offsetMax = Vector2.zero;

        // Full-screen panel with border padding
        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(transform, false);
        var panelImg = panelGo.AddComponent<Image>();
        panelImg.color = new Color(0.13f, 0.11f, 0.15f, 0.96f);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = new Vector2(36f, 36f);
        panelRt.offsetMax = new Vector2(-36f, -36f);

        var panelOutline = panelGo.AddComponent<Outline>();
        panelOutline.effectColor = accentColor;
        panelOutline.effectDistance = new Vector2(3f, -3f);

        // Header bar
        var headerGo = new GameObject("Header");
        headerGo.transform.SetParent(panelGo.transform, false);
        var headerImg = headerGo.AddComponent<Image>();
        headerImg.color = accentColor;
        var headerRt = headerGo.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 64f);

        var titleGo = new GameObject("TitleText");
        titleGo.transform.SetParent(headerGo.transform, false);
        var titleText = titleGo.AddComponent<Text>();
        titleText.text = "LOADING";
        titleText.font = font;
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyle.Bold;
        titleText.color = Color.white;
        titleText.alignment = TextAnchor.MiddleLeft;
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = Vector2.zero;
        titleRt.anchorMax = Vector2.one;
        titleRt.offsetMin = new Vector2(24f, 0f);
        titleRt.offsetMax = new Vector2(-120f, 0f);

        var percentGo = new GameObject("PercentText");
        percentGo.transform.SetParent(headerGo.transform, false);
        _percentText = percentGo.AddComponent<Text>();
        _percentText.text = "0%";
        _percentText.font = font;
        _percentText.fontSize = 24;
        _percentText.fontStyle = FontStyle.Bold;
        _percentText.color = Color.white;
        _percentText.alignment = TextAnchor.MiddleRight;
        var percentRt = percentGo.GetComponent<RectTransform>();
        percentRt.anchorMin = new Vector2(1f, 0f);
        percentRt.anchorMax = new Vector2(1f, 1f);
        percentRt.pivot = new Vector2(1f, 0.5f);
        percentRt.sizeDelta = new Vector2(110f, 0f);
        percentRt.anchoredPosition = new Vector2(-24f, 0f);

        // Status text
        var statusGo = new GameObject("StatusText");
        statusGo.transform.SetParent(panelGo.transform, false);
        _statusText = statusGo.AddComponent<Text>();
        _statusText.text = "Loading...";
        _statusText.font = font;
        _statusText.fontSize = 18;
        _statusText.color = new Color(0.92f, 0.92f, 0.96f, 1f);
        _statusText.alignment = TextAnchor.MiddleLeft;
        var statusRt = statusGo.GetComponent<RectTransform>();
        statusRt.anchorMin = new Vector2(0f, 1f);
        statusRt.anchorMax = new Vector2(1f, 1f);
        statusRt.pivot = new Vector2(0.5f, 1f);
        statusRt.offsetMin = new Vector2(24f, 0f);
        statusRt.offsetMax = new Vector2(-24f, 0f);
        statusRt.anchoredPosition = new Vector2(0f, -78f);
        statusRt.sizeDelta = new Vector2(-48f, 28f);

        // Progress bar background
        var barBgGo = new GameObject("ProgressBarBg");
        barBgGo.transform.SetParent(panelGo.transform, false);
        var barBgImg = barBgGo.AddComponent<Image>();
        barBgImg.color = new Color(0.06f, 0.06f, 0.08f, 1f);
        var barBgOutline = barBgGo.AddComponent<Outline>();
        barBgOutline.effectColor = new Color(0.35f, 0.35f, 0.42f, 1f);
        barBgOutline.effectDistance = new Vector2(1f, -1f);
        var barBgRt = barBgGo.GetComponent<RectTransform>();
        barBgRt.anchorMin = new Vector2(0f, 1f);
        barBgRt.anchorMax = new Vector2(1f, 1f);
        barBgRt.pivot = new Vector2(0.5f, 1f);
        barBgRt.anchoredPosition = new Vector2(0f, -112f);
        barBgRt.sizeDelta = new Vector2(-48f, 26f);

        // Progress bar fill
        var barFillGo = new GameObject("ProgressBarFill");
        barFillGo.transform.SetParent(barBgGo.transform, false);
        var barFillImg = barFillGo.AddComponent<Image>();
        barFillImg.color = accentColor;
        _progressFillRt = barFillGo.GetComponent<RectTransform>();
        _progressFillRt.anchorMin = Vector2.zero;
        _progressFillRt.anchorMax = new Vector2(0f, 1f);
        _progressFillRt.offsetMin = Vector2.zero;
        _progressFillRt.offsetMax = Vector2.zero;

        // Log container background
        var logBgGo = new GameObject("LogBackground");
        logBgGo.transform.SetParent(panelGo.transform, false);
        var logBgImg = logBgGo.AddComponent<Image>();
        logBgImg.color = new Color(0.06f, 0.06f, 0.08f, 1f);
        var logBgOutline = logBgGo.AddComponent<Outline>();
        logBgOutline.effectColor = new Color(0.3f, 0.3f, 0.36f, 1f);
        logBgOutline.effectDistance = new Vector2(1f, -1f);
        var logBgRt = logBgGo.GetComponent<RectTransform>();
        logBgRt.anchorMin = Vector2.zero;
        logBgRt.anchorMax = Vector2.one;
        logBgRt.offsetMin = new Vector2(24f, 24f);
        logBgRt.offsetMax = new Vector2(-24f, -154f);

        // Scrollable log text
        var scrollGo = new GameObject("LogScroll");
        scrollGo.transform.SetParent(logBgGo.transform, false);
        var scrollImg = scrollGo.AddComponent<Image>();
        scrollImg.color = Color.clear;
        _scrollRect = scrollGo.AddComponent<ScrollRect>();
        _scrollRect.horizontal = false;
        _scrollRect.vertical = true;
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(12f, 10f);
        scrollRt.offsetMax = new Vector2(-12f, -10f);

        var viewportGo = new GameObject("Viewport");
        viewportGo.transform.SetParent(scrollGo.transform, false);
        viewportGo.AddComponent<RectMask2D>();
        var vpRt = viewportGo.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = Vector2.zero;
        _scrollRect.viewport = vpRt;

        var contentGo = new GameObject("Content");
        contentGo.transform.SetParent(viewportGo.transform, false);
        var contentRt = contentGo.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 0f);

        _logText = contentGo.AddComponent<Text>();
        _logText.font = logFont;
        _logText.fontSize = 15;
        _logText.color = new Color(0.88f, 0.88f, 0.92f, 1f);
        _logText.alignment = TextAnchor.UpperLeft;
        _logText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _logText.verticalOverflow = VerticalWrapMode.Overflow;

        var fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _scrollRect.content = contentRt;
    }
}
