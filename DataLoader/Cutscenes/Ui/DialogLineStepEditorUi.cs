using System;
using System.Collections.Generic;
using System.Globalization;
using DataLoader.Cutscenes.Registry;
using DataLoader.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DataLoader.Cutscenes.Ui;

/// <summary>
/// Custom inspector UI for <see cref="CutsceneStepType.DIALOG_LINE"/> featuring a unified
/// proportional audio timeline (`0%` -> `100%`) where:
/// - Ruler lane scrubs/plays the audio track
/// - Word lane renders each word spanning its exact `[startChar/totalLen, endChar/totalLen]` width with crisp start/end borders
/// - Pause lane directly below the words renders each inter-word gap with Start/End drag handles that fill the gap with the closest number of `▸` spacers
/// - Expression lane renders Start, draggable mid-line expression handles, and End
/// </summary>
public class DialogLineStepEditorUi : ICutsceneStepEditorUi
{
    private enum KeyframeSelectionKind
    {
        Start,
        MidLine,
        End
    }

    private Transform _parent;
    private CutsceneEditorContext _context;
    private CutsceneStepSubDefinition _step;
    private GameObject _root;
    private PlaybackDriver _playback;

    private bool _editYuriVariant;
    private KeyframeSelectionKind _selectedKind = KeyframeSelectionKind.Start;
    private int _selectedMidIndex = -1;
    private float _scrubPercent;
    private string _insertSecondsStr = "0.5";

    private InputField _textInput;
    private Text _purifiedPreviewText;
    private Text _statsText;
    private Text _rulerText;
    private Text _playbackStateText;

    private RectTransform _wordTrackRt;
    private RectTransform _pauseTrackRt;
    private RectTransform _exprTrackRt;
    private RectTransform _playheadNeedleRt;
    private GameObject _keyframeInspectorContainer;

    private readonly List<RectTransform> _wordBlockRts = new();
    private readonly List<(RectTransform gapRt, Text label, Image bg)> _pauseBlockVisuals = new();
    private List<DialogWordToken> _cachedTokens = new();
    private string _cachedTrailingSuffix = string.Empty;

    public bool StandaloneMode { get; set; }

    public void BuildUi(Transform parent, CutsceneEditorContext context)
    {
        _parent = parent;
        _context = context;
    }

    public void Bind(CutsceneStepSubDefinition step)
    {
        _step = step;
        if (_step != null)
        {
            _step.dialogLine ??= new DialogLine();
            _step.dialogLine.startExpression ??= new DialogLineExpression();
            _step.dialogLine.expressions ??= new List<DialogLineExpression>();
            _step.dialogLine.endExpression ??= new DialogLineExpression();
            DialogLineHelper.SortExpressions(_step.dialogLine);
        }
        _selectedKind = KeyframeSelectionKind.Start;
        _selectedMidIndex = -1;
        _scrubPercent = 0f;
        Rebuild();
    }

    public void Unbind()
    {
        StopPlayback();
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
            _root = null;
        }
        _step = null;
    }

    private string ActiveRawText
    {
        get => _editYuriVariant ? (_step.dialogLine.yuriDialogText ?? string.Empty) : (_step.dialogLine.dialogText ?? string.Empty);
        set
        {
            if (_editYuriVariant) _step.dialogLine.yuriDialogText = value;
            else _step.dialogLine.dialogText = value;
        }
    }

    private AudioClip ActiveAudioClip => _editYuriVariant ? _step.dialogLine.yuriAudioClip : _step.dialogLine.audioClip;

    private void Rebuild()
    {
        StopPlayback();
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
            _root = null;
        }

        if (_parent == null || _step == null) return;

        _root = new GameObject("DialogLineInspector", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _root.transform.SetParent(_parent, false);
        var vlg = _root.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        _playback = _root.AddComponent<PlaybackDriver>();

        if (!StandaloneMode)
        {
            GenericStepEditorUi.BuildCommonHeader(_root.transform, _step, _context, Rebuild);
            GenericStepEditorUi.BuildDollTargetSection(_root.transform, _step, _context, Rebuild);

            UiFactory.CreateToggle("LockDialogBox", _root.transform, "Lock Dialog Box", _step.boolValue, v =>
            {
                _step.boolValue = v;
                _context?.MarkDirty?.Invoke();
            });
        }

        var line = _step.dialogLine;

        // Gender Variant Tabs
        var variantRow = new GameObject("VariantTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        variantRow.transform.SetParent(_root.transform, false);
        var vhlg = variantRow.GetComponent<HorizontalLayoutGroup>();
        vhlg.spacing = 6;
        vhlg.childControlWidth = true;
        vhlg.childControlHeight = true;
        vhlg.childForceExpandWidth = false;

        UiFactory.CreateToggle("YuriEnabled", variantRow.transform, "Yuri Variant", line.yuri, v =>
        {
            line.yuri = v;
            if (!v) _editYuriVariant = false;
            _context?.MarkDirty?.Invoke();
            Rebuild();
        });

        UiFactory.CreateButton("TabDefault", variantRow.transform, "Default", () =>
        {
            _editYuriVariant = false;
            Rebuild();
        }, !_editYuriVariant ? UiFactory.BgButtonAccent : UiFactory.BgButton, 12, 80f, 24f);

        if (line.yuri)
        {
            UiFactory.CreateButton("TabYuri", variantRow.transform, "Yuri", () =>
            {
                _editYuriVariant = true;
                Rebuild();
            }, _editYuriVariant ? UiFactory.BgButtonAccent : UiFactory.BgButton, 12, 80f, 24f);
        }

        // Audio Clip Selector (Folders / AssetBundles / In-Game)
        var audioRow = new GameObject("AudioRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        audioRow.transform.SetParent(_root.transform, false);
        audioRow.AddComponent<LayoutElement>().preferredHeight = 24f;
        var ahlg = audioRow.GetComponent<HorizontalLayoutGroup>();
        ahlg.spacing = 4;
        ahlg.childControlWidth = true;
        ahlg.childControlHeight = true;
        ahlg.childForceExpandWidth = false;

        UiFactory.CreateText("AudioLbl", audioRow.transform, _editYuriVariant ? "Yuri Audio:" : "Voice Audio:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 82f;
        UiFactory.CreateText("AudioName", audioRow.transform, ActiveAudioClip != null ? ActiveAudioClip.name : "(None)", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("PickAudio", audioRow.transform, "Pick Audio...", () =>
        {
            var canvasRoot = _root.GetComponentInParent<Canvas>()?.transform ?? _parent;
            AssetPickerModal.OpenAudioPicker(canvasRoot, ActiveAudioClip, clip =>
            {
                if (_editYuriVariant) _step.dialogLine.yuriAudioClip = clip;
                else _step.dialogLine.audioClip = clip;
                _context?.MarkDirty?.Invoke();
                _context?.RefreshStepList?.Invoke();
                Rebuild();
            });
        }, UiFactory.BgButtonAccent, 11, 88f, 24f);
        UiFactory.CreateButton("ClearAudio", audioRow.transform, "Clear", () =>
        {
            if (_editYuriVariant) _step.dialogLine.yuriAudioClip = null;
            else _step.dialogLine.audioClip = null;
            _context?.MarkDirty?.Invoke();
            _context?.RefreshStepList?.Invoke();
            Rebuild();
        }, UiFactory.BgButton, 11, 48f, 24f);

        // Quick-Insert Pause Toolbar
        var pauseBar = new GameObject("PauseToolbar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        pauseBar.transform.SetParent(_root.transform, false);
        var phlg = pauseBar.GetComponent<HorizontalLayoutGroup>();
        phlg.spacing = 4;
        phlg.childControlWidth = true;
        phlg.childControlHeight = true;
        phlg.childForceExpandWidth = false;

        UiFactory.CreateText("PauseLbl", pauseBar.transform, "Pauses:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 52f;

        foreach (var count in new[] { 1, 3, 5, 10 })
        {
            var c = count;
            UiFactory.CreateButton($"Plus{c}", pauseBar.transform, $"+{c}▸", () => InsertPauses(c), UiFactory.BgButton, 12, 44f, 24f);
        }

        var secInput = UiFactory.CreateInputField("SecInput", pauseBar.transform, _insertSecondsStr, s => _insertSecondsStr = s, false, 24f, "0.5");
        secInput.gameObject.AddComponent<LayoutElement>().preferredWidth = 46f;

        UiFactory.CreateButton("InsertSec", pauseBar.transform, "s +▸", () =>
        {
            if (float.TryParse(_insertSecondsStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var sec))
            {
                var cnt = DialogLineHelper.ComputePauseCountForSeconds(sec, ActiveRawText, ActiveAudioClip);
                InsertPauses(cnt);
            }
        }, UiFactory.BgButtonAccent, 12, 48f, 24f);

        UiFactory.CreateButton("StripPauses", pauseBar.transform, "Clear ▸", () =>
        {
            ActiveRawText = DialogLineHelper.PurifyDialogText(ActiveRawText);
            if (_textInput != null) _textInput.SetTextWithoutNotify(ActiveRawText);
            _context?.MarkDirty?.Invoke();
            _context?.RefreshStepList?.Invoke();
            RebuildWordAndPauseTracks();
            UpdatePreviewAndStats();
            UpdatePlaybackReadout();
        }, UiFactory.BgButtonDanger, 12, 62f, 24f);

        // Multiline Text Input
        _textInput = UiFactory.CreateInputField("DialogTextInput", _root.transform, ActiveRawText, s =>
        {
            ActiveRawText = s;
            _context?.MarkDirty?.Invoke();
            _context?.RefreshStepList?.Invoke();
            RebuildWordAndPauseTracks();
            UpdatePreviewAndStats();
            UpdatePlaybackReadout();
        }, multiline: true, height: 64f, placeholderText: "Enter dialog text (resize pauses below the words to match audio)...");

        // Purified Live Preview + Stats
        var previewBox = UiFactory.CreatePanel("PreviewBox", _root.transform, UiFactory.BgInput);
        var previewVlg = previewBox.AddComponent<VerticalLayoutGroup>();
        previewVlg.padding = new RectOffset(8, 8, 5, 5);
        previewVlg.childControlWidth = true;
        previewVlg.childControlHeight = true;
        _purifiedPreviewText = UiFactory.CreateText("PreviewText", previewBox.transform, string.Empty, 13);
        _statsText = UiFactory.CreateText("StatsText", _root.transform, string.Empty, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);

        // Unified Proportional Timeline (Ruler -> Words -> Pause Handles -> Expression Handles)
        BuildUnifiedTimeline(_root.transform, line);

        // Selected Keyframe Inspector container
        _keyframeInspectorContainer = new GameObject("KeyframeInspectorContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _keyframeInspectorContainer.transform.SetParent(_root.transform, false);
        var kVlg = _keyframeInspectorContainer.GetComponent<VerticalLayoutGroup>();
        kVlg.childControlWidth = true;
        kVlg.childControlHeight = true;
        kVlg.childForceExpandWidth = true;
        kVlg.childForceExpandHeight = false;

        RebuildKeyframeInspector();
        RebuildWordAndPauseTracks();
        UpdatePreviewAndStats();
        UpdatePlaybackReadout();
    }

    private void InsertPauses(int count)
    {
        var caret = _textInput != null ? _textInput.caretPosition : ActiveRawText.Length;
        var updated = DialogLineHelper.InsertPausesAt(ActiveRawText, caret, count);
        ActiveRawText = updated;
        if (_textInput != null)
        {
            _textInput.SetTextWithoutNotify(updated);
            _textInput.caretPosition = Math.Min(updated.Length, caret + count);
        }
        _context?.MarkDirty?.Invoke();
        _context?.RefreshStepList?.Invoke();
        RebuildWordAndPauseTracks();
        UpdatePreviewAndStats();
        UpdatePlaybackReadout();
    }

    private void BuildUnifiedTimeline(Transform parent, DialogLine line)
    {
        var hdrRow = new GameObject("TimelineHeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdrRow.transform.SetParent(parent, false);
        var hhlg = hdrRow.GetComponent<HorizontalLayoutGroup>();
        hhlg.spacing = 6;
        hhlg.childControlWidth = true;
        hhlg.childControlHeight = true;
        hhlg.childForceExpandWidth = false;

        UiFactory.CreateText("TimelineHeader", hdrRow.transform, "Audio Timeline (Words / Pauses / Expressions)", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        UiFactory.CreateButton("PlayPause", hdrRow.transform, "Play / Pause", () =>
        {
            if (_playback == null) return;
            if (_playback.IsPlaying)
            {
                StopPlayback();
            }
            else
            {
                var dur = DialogLineHelper.CalculateDuration(ActiveRawText, ActiveAudioClip);
                if (_scrubPercent >= 0.99f) _scrubPercent = 0f;
                _playback.StartPlayback(dur, _scrubPercent, p =>
                {
                    _scrubPercent = p;
                    UpdatePlaybackReadout();
                }, ActiveAudioClip);
            }
        }, UiFactory.BgButtonAccent, 12, 94f, 24f);

        UiFactory.CreateButton("ResetPlayhead", hdrRow.transform, "|<", () =>
        {
            StopPlayback();
            _scrubPercent = 0f;
            UpdatePlaybackReadout();
        }, UiFactory.BgButton, 12, 30f, 24f);

        var timelinePanel = UiFactory.CreatePanel("TimelineSurface", parent, UiFactory.BgInput);
        var tpLe = timelinePanel.AddComponent<LayoutElement>();
        tpLe.preferredHeight = 162f;
        tpLe.minHeight = 162f;

        var tpVlg = timelinePanel.AddComponent<VerticalLayoutGroup>();
        tpVlg.padding = new RectOffset(10, 10, 4, 4);
        tpVlg.spacing = 4;
        tpVlg.childControlWidth = true;
        tpVlg.childControlHeight = true;
        tpVlg.childForceExpandWidth = true;
        tpVlg.childForceExpandHeight = false;

        // 1. Scrubber Ruler Lane
        var rulerLane = UiFactory.CreatePanel("RulerLane", timelinePanel.transform, new Color(0.14f, 0.16f, 0.21f, 1f));
        rulerLane.AddComponent<LayoutElement>().preferredHeight = 22f;
        var rulerRt = rulerLane.GetComponent<RectTransform>();

        var durTotal = DialogLineHelper.CalculateDuration(ActiveRawText, ActiveAudioClip);
        for (int i = 0; i <= 4; i++)
        {
            var frac = i * 0.25f;
            var tickLbl = UiFactory.CreateText($"Tick_{i}", rulerLane.transform, $"{(frac * durTotal):0.0}s", 10,
                i == 0 ? TextAnchor.MiddleLeft : (i == 4 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter),
                UiFactory.TextMuted);
            tickLbl.raycastTarget = false;
            var tRt = tickLbl.rectTransform;
            tRt.anchorMin = new Vector2(frac, 0f);
            tRt.anchorMax = new Vector2(frac, 1f);
            tRt.pivot = new Vector2(i == 0 ? 0f : (i == 4 ? 1f : 0.5f), 0.5f);
            tRt.sizeDelta = new Vector2(44f, 0f);
            tRt.anchoredPosition = Vector2.zero;
        }

        var scrubHandler = rulerLane.AddComponent<TrackPointerHandler>();
        scrubHandler.TrackRect = rulerRt;
        scrubHandler.OnPointerAction = p =>
        {
            StopPlayback();
            _scrubPercent = p;
            UpdatePlaybackReadout();
        };

        // 2. Proportional Word Span Lane (each word spans its exact start..end display fraction)
        var wordLane = UiFactory.CreatePanel("WordLane", timelinePanel.transform, new Color(0.12f, 0.13f, 0.17f, 1f));
        wordLane.AddComponent<LayoutElement>().preferredHeight = 42f;
        _wordTrackRt = wordLane.GetComponent<RectTransform>();

        // 3. Pause Handles Lane (directly below the words)
        var pauseLane = UiFactory.CreatePanel("PauseLane", timelinePanel.transform, new Color(0.10f, 0.12f, 0.16f, 1f));
        pauseLane.AddComponent<LayoutElement>().preferredHeight = 32f;
        _pauseTrackRt = pauseLane.GetComponent<RectTransform>();

        // 4. Draggable Expression Handle Lane
        var exprLane = UiFactory.CreatePanel("ExprLane", timelinePanel.transform, new Color(0.14f, 0.15f, 0.20f, 1f));
        exprLane.AddComponent<LayoutElement>().preferredHeight = 42f;
        _exprTrackRt = exprLane.GetComponent<RectTransform>();

        var exprTrackHandler = exprLane.AddComponent<TrackClickOnlyHandler>();
        exprTrackHandler.TrackRect = _exprTrackRt;
        exprTrackHandler.OnClickNormalized = normX =>
        {
            var prev = DialogLineHelper.EvaluateExpressionAtPercent(line, normX);
            var newExp = new DialogLineExpression
            {
                percentRead = normX,
                expressionType = prev?.expressionType ?? GirlExpressionType.NEUTRAL,
                eyesClosed = prev?.eyesClosed ?? false
            };
            line.expressions.Add(newExp);
            DialogLineHelper.SortExpressions(line);
            _selectedKind = KeyframeSelectionKind.MidLine;
            _selectedMidIndex = line.expressions.IndexOf(newExp);
            _scrubPercent = normX;
            _context?.MarkDirty?.Invoke();
            Rebuild();
        };

        BuildExpressionPins(exprLane.transform, line);

        // Playhead Needle overlaid across all lanes
        var needle = UiFactory.CreatePanel("PlayheadNeedle", timelinePanel.transform, new Color(1f, 0.35f, 0.45f, 0.9f));
        needle.GetComponent<Image>().raycastTarget = false;
        var nLe = needle.AddComponent<LayoutElement>();
        nLe.ignoreLayout = true;
        _playheadNeedleRt = needle.GetComponent<RectTransform>();
        _playheadNeedleRt.anchorMin = new Vector2(0f, 0f);
        _playheadNeedleRt.anchorMax = new Vector2(0f, 1f);
        _playheadNeedleRt.pivot = new Vector2(0.5f, 0.5f);
        _playheadNeedleRt.sizeDelta = new Vector2(2f, 0f);

        _rulerText = UiFactory.CreateText("RulerText", parent, string.Empty, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        _playbackStateText = UiFactory.CreateText("PlaybackState", parent, string.Empty, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary);
    }

    private void RebuildWordAndPauseTracks()
    {
        if (_wordTrackRt == null || _pauseTrackRt == null) return;

        for (int i = _wordTrackRt.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(_wordTrackRt.GetChild(i).gameObject);
        for (int i = _pauseTrackRt.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(_pauseTrackRt.GetChild(i).gameObject);

        _wordBlockRts.Clear();
        _pauseBlockVisuals.Clear();

        var raw = ActiveRawText;
        _cachedTokens = DialogLineHelper.TokenizeWords(raw, out _cachedTrailingSuffix);
        var totalLen = Mathf.Max(1, DialogLineHelper.GetTotalEffectiveLength(raw));

        for (int i = 0; i < _cachedTokens.Count; i++)
        {
            var tokenIdx = i;
            var token = _cachedTokens[i];
            var wordStartFrac = Mathf.Clamp01((float)token.StartCharIndex / totalLen);
            var wordEndFrac = Mathf.Clamp01((float)token.EndCharIndex / totalLen);

            // Word block spanning [wordStartFrac, wordEndFrac] with clear start/end boundary bars
            var wordGo = UiFactory.CreatePanel($"Word_{i}", _wordTrackRt, new Color(0.24f, 0.34f, 0.50f, 0.92f));
            var wRt = wordGo.GetComponent<RectTransform>();
            wRt.anchorMin = new Vector2(wordStartFrac, 0.08f);
            wRt.anchorMax = new Vector2(wordEndFrac, 0.92f);
            wRt.offsetMin = Vector2.zero;
            wRt.offsetMax = Vector2.zero;

            // Left start border & right stop border so word start/stop is unmistakable
            var startBar = UiFactory.CreatePanel("StartBorder", wordGo.transform, new Color(0.60f, 0.85f, 1f, 0.95f));
            startBar.GetComponent<Image>().raycastTarget = false;
            var sbRt = startBar.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 0f);
            sbRt.anchorMax = new Vector2(0f, 1f);
            sbRt.pivot = new Vector2(0f, 0.5f);
            sbRt.sizeDelta = new Vector2(1.5f, 0f);
            sbRt.anchoredPosition = Vector2.zero;

            var endBar = UiFactory.CreatePanel("EndBorder", wordGo.transform, new Color(0.35f, 0.60f, 0.85f, 0.85f));
            endBar.GetComponent<Image>().raycastTarget = false;
            var ebRt = endBar.GetComponent<RectTransform>();
            ebRt.anchorMin = new Vector2(1f, 0f);
            ebRt.anchorMax = new Vector2(1f, 1f);
            ebRt.pivot = new Vector2(1f, 0.5f);
            ebRt.sizeDelta = new Vector2(1.5f, 0f);
            ebRt.anchoredPosition = Vector2.zero;

            var wordTxt = UiFactory.CreateText("Txt", wordGo.transform, token.WordText, 12, TextAnchor.MiddleCenter, Color.white);
            wordTxt.raycastTarget = false;
            wordTxt.resizeTextForBestFit = true;
            wordTxt.resizeTextMinSize = 8;
            wordTxt.resizeTextMaxSize = 13;
            wordTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            var txtRt = wordTxt.rectTransform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(2f, 1f);
            txtRt.offsetMax = new Vector2(-2f, -1f);

            _wordBlockRts.Add(wRt);

            // Pause block directly below in PauseLane (always created for every token so drag updates stay live!)
            var gapStartFrac = Mathf.Clamp01((float)token.GapStartCharIndex / totalLen);
            var gapEndFrac = wordStartFrac;
            var showPauseBlock = i > 0 || token.LeadingPauses > 0;

            var gapGo = UiFactory.CreatePanel($"Pause_{i}", _pauseTrackRt,
                token.LeadingPauses > 0 ? new Color(0.24f, 0.44f, 0.66f, 0.82f) : new Color(0.20f, 0.22f, 0.28f, 0.75f));
            var gRt = gapGo.GetComponent<RectTransform>();
            gRt.anchorMin = new Vector2(gapStartFrac, 0.1f);
            gRt.anchorMax = new Vector2(gapEndFrac, 0.9f);
            gRt.offsetMin = Vector2.zero;
            gRt.offsetMax = Vector2.zero;
            // Ensure even 0-pause gaps are clickable/grabbable with a minimum 16px width
            if (gapStartFrac >= gapEndFrac - 0.005f)
            {
                gRt.sizeDelta = new Vector2(16f, 0f);
            }
            gapGo.SetActive(showPauseBlock);

            var gapBg = gapGo.GetComponent<Image>();
            var gapLbl = UiFactory.CreateText("Count", gapGo.transform, token.LeadingPauses > 0 ? $"{token.LeadingPauses}▸" : "·", 10, TextAnchor.MiddleCenter, Color.white);
            gapLbl.raycastTarget = false;
            var glRt = gapLbl.rectTransform;
            glRt.anchorMin = Vector2.zero;
            glRt.anchorMax = Vector2.one;
            glRt.offsetMin = new Vector2(6f, 0f);
            glRt.offsetMax = new Vector2(-6f, 0f);

            void ApplyGapFraction(float desiredGapFrac)
            {
                var pauses = DialogLineHelper.ComputePausesForGapFraction(_cachedTokens, _cachedTrailingSuffix, tokenIdx, desiredGapFrac);
                if (token.LeadingPauses != pauses)
                {
                    token.LeadingPauses = pauses;
                    var updated = DialogLineHelper.ReconstructFromTokens(_cachedTokens, _cachedTrailingSuffix);
                    ActiveRawText = updated;
                    if (_textInput != null) _textInput.SetTextWithoutNotify(updated);
                    RepositionWordAndPauseTracksInPlace();
                    UpdatePreviewAndStats();
                    UpdatePlaybackReadout();
                }
            }

            float GetCurrentGapFrac()
            {
                var len = Mathf.Max(1, DialogLineHelper.GetTotalEffectiveLength(ActiveRawText));
                return Mathf.Clamp01((float)(token.StartCharIndex - token.GapStartCharIndex) / len);
            }

            // Start (left) drag handle
            var startHandleGo = UiFactory.CreatePanel("StartHandle", gapGo.transform, new Color(0.85f, 0.65f, 0.25f, 0.95f));
            var shRt = startHandleGo.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0f, 0f);
            shRt.anchorMax = new Vector2(0f, 1f);
            shRt.pivot = new Vector2(0f, 0.5f);
            shRt.sizeDelta = new Vector2(6f, 0f);
            shRt.anchoredPosition = Vector2.zero;

            var startResizer = startHandleGo.AddComponent<PauseHandleDragHandler>();
            startResizer.TrackRect = _pauseTrackRt;
            startResizer.DirectionSign = -1f;
            startResizer.GetStartFraction = GetCurrentGapFrac;
            startResizer.OnFractionChanged = ApplyGapFraction;
            startResizer.OnDragFinished = () =>
            {
                _context?.MarkDirty?.Invoke();
                _context?.RefreshStepList?.Invoke();
                RebuildWordAndPauseTracks();
            };

            // End (right) drag handle
            var endHandleGo = UiFactory.CreatePanel("EndHandle", gapGo.transform, new Color(0.85f, 0.65f, 0.25f, 0.95f));
            var ehRt = endHandleGo.GetComponent<RectTransform>();
            ehRt.anchorMin = new Vector2(1f, 0f);
            ehRt.anchorMax = new Vector2(1f, 1f);
            ehRt.pivot = new Vector2(1f, 0.5f);
            ehRt.sizeDelta = new Vector2(6f, 0f);
            ehRt.anchoredPosition = Vector2.zero;

            var endResizer = endHandleGo.AddComponent<PauseHandleDragHandler>();
            endResizer.TrackRect = _pauseTrackRt;
            endResizer.DirectionSign = 1f;
            endResizer.GetStartFraction = GetCurrentGapFrac;
            endResizer.OnFractionChanged = ApplyGapFraction;
            endResizer.OnDragFinished = () =>
            {
                _context?.MarkDirty?.Invoke();
                _context?.RefreshStepList?.Invoke();
                RebuildWordAndPauseTracks();
            };

            _pauseBlockVisuals.Add((gRt, gapLbl, gapBg));
        }

        // Trailing 5-pause tail indicator at the right end of WordLane
        if (totalLen > DialogLineHelper.TrailingPauseCount)
        {
            var tailStart = Mathf.Clamp01((float)(totalLen - DialogLineHelper.TrailingPauseCount) / totalLen);
            var tailGo = UiFactory.CreatePanel("TailPauses", _wordTrackRt, new Color(0.18f, 0.20f, 0.26f, 0.65f));
            tailGo.GetComponent<Image>().raycastTarget = false;
            var tRt = tailGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(tailStart, 0.08f);
            tRt.anchorMax = new Vector2(1f, 0.92f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            var tailTxt = UiFactory.CreateText("Txt", tailGo.transform, "▸x5", 9, TextAnchor.MiddleCenter, UiFactory.TextMuted);
            tailTxt.raycastTarget = false;
            tailTxt.rectTransform.anchorMin = Vector2.zero;
            tailTxt.rectTransform.anchorMax = Vector2.one;
            tailTxt.rectTransform.offsetMin = Vector2.zero;
            tailTxt.rectTransform.offsetMax = Vector2.zero;
        }
    }

    private void RepositionWordAndPauseTracksInPlace()
    {
        var raw = ActiveRawText;
        var updatedTokens = DialogLineHelper.TokenizeWords(raw, out var suffix);
        _cachedTrailingSuffix = suffix;
        var totalLen = Mathf.Max(1, DialogLineHelper.GetTotalEffectiveLength(raw));

        for (int i = 0; i < Math.Min(_cachedTokens.Count, updatedTokens.Count); i++)
        {
            _cachedTokens[i].GapStartCharIndex = updatedTokens[i].GapStartCharIndex;
            _cachedTokens[i].StartCharIndex = updatedTokens[i].StartCharIndex;

            var wStart = Mathf.Clamp01((float)updatedTokens[i].StartCharIndex / totalLen);
            var wEnd = Mathf.Clamp01((float)updatedTokens[i].EndCharIndex / totalLen);
            var wRt = _wordBlockRts[i];
            wRt.anchorMin = new Vector2(wStart, 0.08f);
            wRt.anchorMax = new Vector2(wEnd, 0.92f);
            wRt.offsetMin = Vector2.zero;
            wRt.offsetMax = Vector2.zero;

            var gStart = Mathf.Clamp01((float)updatedTokens[i].GapStartCharIndex / totalLen);
            var (gRt, lbl, bg) = _pauseBlockVisuals[i];
            gRt.anchorMin = new Vector2(gStart, 0.1f);
            gRt.anchorMax = new Vector2(wStart, 0.9f);
            gRt.offsetMin = Vector2.zero;
            gRt.offsetMax = Vector2.zero;
            if (gStart >= wStart - 0.005f)
            {
                gRt.sizeDelta = new Vector2(16f, 0f);
            }

            var pauses = updatedTokens[i].LeadingPauses;
            lbl.text = pauses > 0 ? $"{pauses}▸" : "·";
            bg.color = pauses > 0
                ? new Color(0.24f, 0.44f, 0.66f, 0.82f)
                : new Color(0.20f, 0.22f, 0.28f, 0.75f);
        }
    }

    private void BuildExpressionPins(Transform exprParent, DialogLine line)
    {
        CreateFixedExprPin(exprParent, "StartPin", 0f, $"0%\n{ShortExpr(line.startExpression)}",
            _selectedKind == KeyframeSelectionKind.Start, () =>
            {
                _selectedKind = KeyframeSelectionKind.Start;
                _selectedMidIndex = -1;
                _scrubPercent = 0f;
                Rebuild();
            });

        CreateFixedExprPin(exprParent, "EndPin", 1f, $"100%\n{ShortExpr(line.endExpression)}",
            _selectedKind == KeyframeSelectionKind.End, () =>
            {
                _selectedKind = KeyframeSelectionKind.End;
                _selectedMidIndex = -1;
                _scrubPercent = 1f;
                Rebuild();
            });

        for (int i = 0; i < line.expressions.Count; i++)
        {
            var idx = i;
            var exp = line.expressions[i];
            var isSel = _selectedKind == KeyframeSelectionKind.MidLine && _selectedMidIndex == idx;

            var handleGo = UiFactory.CreatePanel($"ExprHandle_{i}", exprParent,
                isSel ? UiFactory.BgButtonAccent : new Color(0.86f, 0.62f, 0.22f, 1f));
            var hRt = handleGo.GetComponent<RectTransform>();
            var xFrac = Mathf.Clamp01(exp.percentRead);
            hRt.anchorMin = new Vector2(xFrac, 0.5f);
            hRt.anchorMax = new Vector2(xFrac, 0.5f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(58f, 34f);
            hRt.anchoredPosition = Vector2.zero;

            var lbl = UiFactory.CreateText("Lbl", handleGo.transform, $"{(xFrac * 100f):0.0}%\n{ShortExpr(exp)}", 10, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            lbl.raycastTarget = false;
            var lRt = lbl.rectTransform;
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(2f, 1f);
            lRt.offsetMax = new Vector2(-2f, -1f);

            var drag = handleGo.AddComponent<DraggableHandleHandler>();
            drag.TrackRect = _exprTrackRt;
            drag.OnSelected = () =>
            {
                _selectedKind = KeyframeSelectionKind.MidLine;
                _selectedMidIndex = idx;
                _scrubPercent = exp.percentRead;
                RebuildKeyframeInspector();
                UpdatePlaybackReadout();
            };
            drag.OnDraggedNormalized = normX =>
            {
                exp.percentRead = normX;
                hRt.anchorMin = new Vector2(normX, 0.5f);
                hRt.anchorMax = new Vector2(normX, 0.5f);
                hRt.anchoredPosition = Vector2.zero;
                lbl.text = $"{(normX * 100f):0.0}%\n{ShortExpr(exp)}";
                _scrubPercent = normX;
                RebuildKeyframeInspector();
                UpdatePlaybackReadout();
            };
            drag.OnDragEnded = () =>
            {
                DialogLineHelper.SortExpressions(line);
                _selectedKind = KeyframeSelectionKind.MidLine;
                _selectedMidIndex = line.expressions.IndexOf(exp);
                _context?.MarkDirty?.Invoke();
                Rebuild();
            };
        }
    }

    private static void CreateFixedExprPin(Transform parent, string name, float anchorX, string text, bool selected, Action onClick)
    {
        var go = UiFactory.CreatePanel(name, parent, selected ? UiFactory.BgButtonAccent : UiFactory.BgButton);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(anchorX, 0.5f);
        rt.anchorMax = new Vector2(anchorX, 0.5f);
        rt.pivot = new Vector2(anchorX < 0.5f ? 0f : 1f, 0.5f);
        rt.sizeDelta = new Vector2(54f, 34f);
        rt.anchoredPosition = Vector2.zero;

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());

        var lbl = UiFactory.CreateText("Lbl", go.transform, text, 10, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        lbl.raycastTarget = false;
        var lRt = lbl.rectTransform;
        lRt.anchorMin = Vector2.zero;
        lRt.anchorMax = Vector2.one;
        lRt.offsetMin = new Vector2(2f, 1f);
        lRt.offsetMax = new Vector2(-2f, -1f);
    }

    private void RebuildKeyframeInspector()
    {
        if (_keyframeInspectorContainer == null) return;
        for (int i = _keyframeInspectorContainer.transform.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.Destroy(_keyframeInspectorContainer.transform.GetChild(i).gameObject);
        }

        var line = _step?.dialogLine;
        if (line == null) return;

        DialogLineExpression target = null;
        string title = string.Empty;

        if (_selectedKind == KeyframeSelectionKind.Start)
        {
            target = line.startExpression;
            title = "Start Expression (0%)";
        }
        else if (_selectedKind == KeyframeSelectionKind.End)
        {
            target = line.endExpression;
            title = "End Expression (100%)";
        }
        else if (_selectedKind == KeyframeSelectionKind.MidLine
                 && _selectedMidIndex >= 0
                 && _selectedMidIndex < line.expressions.Count)
        {
            target = line.expressions[_selectedMidIndex];
            var dur = DialogLineHelper.CalculateDuration(ActiveRawText, ActiveAudioClip);
            title = $"Keyframe #{_selectedMidIndex} ({(target.percentRead * 100f):0.0}% — {(target.percentRead * dur):0.00}s)";
        }

        if (target == null) return;

        var card = UiFactory.CreatePanel("KeyframeInspector", _keyframeInspectorContainer.transform, UiFactory.BgRow);
        var cVlg = card.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(8, 8, 6, 6);
        cVlg.spacing = 4;
        cVlg.childControlWidth = true;
        cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true;
        cVlg.childForceExpandHeight = false;

        var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdr.transform.SetParent(card.transform, false);
        var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
        hHlg.childControlWidth = true;
        hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false;

        var tTxt = UiFactory.CreateText("Title", hdr.transform, title, 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
        tTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        if (_selectedKind == KeyframeSelectionKind.MidLine)
        {
            UiFactory.CreateButton("DelKf", hdr.transform, "Delete Keyframe", () =>
            {
                line.expressions.RemoveAt(_selectedMidIndex);
                _selectedKind = KeyframeSelectionKind.Start;
                _selectedMidIndex = -1;
                _context?.MarkDirty?.Invoke();
                Rebuild();
            }, UiFactory.BgButtonDanger, 11, 116f, 22f);
        }

        var exprRow = UiFactory.CreateLabeledRow(card.transform, "Expression Type");
        var eNames = Enum.GetNames(typeof(GirlExpressionType));
        var eValues = (GirlExpressionType[])Enum.GetValues(typeof(GirlExpressionType));
        var dd = UiFactory.CreateDropdown("ExprDd", exprRow.transform, eNames, Array.IndexOf(eValues, target.expressionType), idx =>
        {
            target.expressionType = eValues[idx];
            _context?.MarkDirty?.Invoke();
            Rebuild();
        });
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        UiFactory.CreateToggle("EyesClosed", card.transform, "Eyes Closed", target.eyesClosed, v =>
        {
            target.eyesClosed = v;
            _context?.MarkDirty?.Invoke();
            Rebuild();
        });
    }

    internal void StopPlayback()
    {
        if (_playback != null)
        {
            _playback.StopPlayback();
        }
    }

    private void UpdatePreviewAndStats()
    {
        if (_step?.dialogLine == null) return;
        var raw = ActiveRawText;
        var purified = DialogLineHelper.PurifyDialogText(raw);
        var dur = DialogLineHelper.CalculateDuration(raw, ActiveAudioClip);

        if (_purifiedPreviewText != null)
        {
            _purifiedPreviewText.text = string.IsNullOrEmpty(purified) ? "(empty)" : purified;
        }

        if (_statsText != null)
        {
            var clipInfo = ActiveAudioClip != null ? $"Voiced ({ActiveAudioClip.name})" : "Unvoiced";
            _statsText.text = $"Duration: {dur:0.00}s | Raw: {raw.Length} chars | Purified: {purified.Length} chars | {clipInfo}";
        }
    }

    private void UpdatePlaybackReadout()
    {
        if (_step?.dialogLine == null) return;
        var raw = ActiveRawText;
        var dur = DialogLineHelper.CalculateDuration(raw, ActiveAudioClip);
        var activeExpr = DialogLineHelper.EvaluateExpressionAtPercent(_step.dialogLine, _scrubPercent);
        var charIdx = DialogLineHelper.GetCharIndexAtPercent(raw, _scrubPercent);
        var revealed = DialogLineHelper.GetRevealedPurifiedTextAtPercent(raw, _scrubPercent);

        if (_playheadNeedleRt != null)
        {
            var p = Mathf.Clamp01(_scrubPercent);
            _playheadNeedleRt.anchorMin = new Vector2(p, 0f);
            _playheadNeedleRt.anchorMax = new Vector2(p, 1f);
            _playheadNeedleRt.anchoredPosition = Vector2.zero;
        }

        if (_rulerText != null)
        {
            var effective = raw + DialogLineHelper.TrailingPauses;
            var ch = charIdx >= 0 && charIdx < effective.Length ? effective[charIdx].ToString() : "";
            _rulerText.text = $"Playhead: {(_scrubPercent * 100f):0.0}% ({_scrubPercent * dur:0.00}s / {dur:0.00}s) | Char #{charIdx} '{ch}'";
        }

        if (_playbackStateText != null)
        {
            var exprStr = activeExpr != null ? $"{activeExpr.expressionType}{(activeExpr.eyesClosed ? " (Eyes Closed)" : "")}" : "None";
            _playbackStateText.text = $"Expr: {exprStr} | Spoken: \"{revealed}\"";
        }

        if (_context?.DollPreview != null)
        {
            if (activeExpr != null)
            {
                _context.DollPreview.SetExpression(activeExpr.expressionType, activeExpr.eyesClosed);
            }

            var isPlaying = _playback != null && _playback.IsPlaying;
            if (isPlaying || (_scrubPercent > 0f && _scrubPercent < 1f))
            {
                _context.DollPreview.SetSpeechText(revealed);
                var spokenChar = DialogLineHelper.GetMouthCharAtPercent(raw, _scrubPercent);
                _context.DollPreview.SetMouthForChar(spokenChar);
            }
            else
            {
                _context.DollPreview.SetSpeechText(DialogLineHelper.PurifyDialogText(raw));
                _context.DollPreview.ResetMouth();
            }
        }
    }

    private static string ShortExpr(DialogLineExpression e)
    {
        if (e == null) return "NONE";
        var s = e.expressionType.ToString();
        if (s.Length > 6) s = s.Substring(0, 6);
        return e.eyesClosed ? s + "*" : s;
    }

    private sealed class PauseHandleDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform TrackRect;
        public float DirectionSign = 1f;
        public Func<float> GetStartFraction;
        public Action<float> OnFractionChanged;
        public Action OnDragFinished;

        private float _startScreenX;
        private float _startFraction;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _startScreenX = eventData.position.x;
            _startFraction = GetStartFraction != null ? GetStartFraction() : 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (TrackRect == null) return;
            var trackWidth = Mathf.Max(1f, TrackRect.rect.width);
            var deltaNorm = ((eventData.position.x - _startScreenX) / trackWidth) * DirectionSign;
            OnFractionChanged?.Invoke(Mathf.Clamp01(_startFraction + deltaNorm));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            OnDragFinished?.Invoke();
        }
    }

    private sealed class TrackPointerHandler : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform TrackRect;
        public Action<float> OnPointerAction;

        public void OnPointerDown(PointerEventData eventData) => Emit(eventData);
        public void OnDrag(PointerEventData eventData) => Emit(eventData);

        private void Emit(PointerEventData eventData)
        {
            if (TrackRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(TrackRect, eventData.position, eventData.pressEventCamera, out var local))
            {
                var norm = Mathf.Clamp01((local.x - TrackRect.rect.xMin) / Mathf.Max(1f, TrackRect.rect.width));
                OnPointerAction?.Invoke(norm);
            }
        }
    }

    private sealed class TrackClickOnlyHandler : MonoBehaviour, IPointerClickHandler
    {
        public RectTransform TrackRect;
        public Action<float> OnClickNormalized;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (TrackRect == null || eventData.dragging) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(TrackRect, eventData.position, eventData.pressEventCamera, out var local))
            {
                var norm = Mathf.Clamp01((local.x - TrackRect.rect.xMin) / Mathf.Max(1f, TrackRect.rect.width));
                OnClickNormalized?.Invoke(norm);
            }
        }
    }

    private sealed class DraggableHandleHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform TrackRect;
        public Action OnSelected;
        public Action<float> OnDraggedNormalized;
        public Action OnDragEnded;
        private bool _dragging;

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragging = false;
            OnSelected?.Invoke();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragging = true;
            Emit(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging) Emit(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragging)
            {
                _dragging = false;
                OnDragEnded?.Invoke();
            }
        }

        private void Emit(PointerEventData eventData)
        {
            if (TrackRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(TrackRect, eventData.position, eventData.pressEventCamera, out var local))
            {
                var norm = Mathf.Clamp01((local.x - TrackRect.rect.xMin) / Mathf.Max(1f, TrackRect.rect.width));
                OnDraggedNormalized?.Invoke(norm);
            }
        }
    }

    private sealed class PlaybackDriver : MonoBehaviour
    {
        public bool IsPlaying { get; private set; }
        private float _duration;
        private float _elapsed;
        private Action<float> _onTick;
        private AudioSource _audioSource;

        public void StartPlayback(float duration, float startPercent, Action<float> onTick, AudioClip clip)
        {
            _duration = Mathf.Max(0.1f, duration);
            _elapsed = Mathf.Clamp01(startPercent) * _duration;
            _onTick = onTick;
            IsPlaying = true;

            if (clip != null)
            {
                if (_audioSource == null)
                {
                    _audioSource = gameObject.AddComponent<AudioSource>();
                }
                _audioSource.clip = clip;
                _audioSource.time = Mathf.Clamp(_elapsed, 0f, Mathf.Max(0f, clip.length - 0.01f));
                _audioSource.Play();
            }
        }

        public void StopPlayback()
        {
            IsPlaying = false;
            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.Stop();
            }
        }

        private void Update()
        {
            if (!IsPlaying) return;
            _elapsed += Time.unscaledDeltaTime;
            var p = Mathf.Clamp01(_elapsed / _duration);
            _onTick?.Invoke(p);
            if (p >= 1f)
            {
                StopPlayback();
            }
        }
    }
}
