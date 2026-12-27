using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataLoader.Cutscenes.Ui;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.CustomDate;

/// <summary>
/// Full-screen overlay opened from the Hub menu (e.g. like Photos or Wardrobe) to configure and launch
/// any registered puzzle type (<see cref="PuzzleTypeDescriptor"/>) using <see cref="PuzzleSetup"/>.
/// </summary>
public sealed class CustomDateOverlay : MonoBehaviour
{
    private static CustomDateOverlay _activeInstance;

    public static bool IsOpen => _activeInstance != null;

    private UiGameCanvas _gameCanvas;
    private HubOptionContext _hubContext;
    private bool _prevCanvasLocked;
    private bool _prevCellphoneLocked;
    private bool _prevHeaderLocked;

    private PuzzleSetup _setup;
    private List<PuzzleTypeDescriptor> _puzzleTypes = new();
    private PuzzleTypeDescriptor _selectedType;
    private bool _includeAllLocations;
    private bool _returnToOriginSim;
    private readonly Dictionary<string, bool> _sectionExpanded = new(StringComparer.Ordinal);

    private RectTransform _previewContainer;
    private RectTransform _bodyContent;
    private Text _statusLabel;

    public static void Open(UiGameCanvas gameCanvas, HubOptionContext hubContext = null)
    {
        if (_activeInstance != null || gameCanvas == null) return;

        var go = new GameObject("DataLoader_CustomDateOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = go.AddComponent<CustomDateOverlay>();
        _activeInstance = overlay;
        overlay.Initialize(gameCanvas, hubContext);
    }

    private void Initialize(UiGameCanvas gameCanvas, HubOptionContext hubContext)
    {
        _gameCanvas = gameCanvas;
        _hubContext = hubContext;
        _prevCanvasLocked = gameCanvas.canvasLocked;
        _prevCellphoneLocked = gameCanvas.cellphone != null && gameCanvas.cellphone.isLocked;
        _prevHeaderLocked = gameCanvas.header != null && gameCanvas.header.isLocked;

        gameCanvas.canvasLocked = true;
        if (gameCanvas.cellphone != null) gameCanvas.cellphone.isLocked = true;
        if (gameCanvas.header != null) gameCanvas.header.isLocked = true;

        _puzzleTypes = ModInterface.GameData?.PuzzleTypes?.Values
            ?.Where(t => t != null && t.ShowInCustomMenu)
            .OrderBy(t => t.Id.SourceId == -1 ? 0 : 1)
            .ThenBy(t => t.Id.SourceId)
            .ThenBy(t => t.Id.LocalId)
            .ToList() ?? new List<PuzzleTypeDescriptor>();

        _includeAllLocations = CustomDateSession.IncludeAllLocations;
        _returnToOriginSim = CustomDateSession.ReturnToOriginSim;
        _setup = CreateInitialSetup();
        _selectedType = ResolveSelectedDescriptor(_setup.PuzzleTypeId);

        BuildLayout();
        RebuildForm();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    private void OnDestroy()
    {
        RestoreCanvasLocks();
        if (_activeInstance == this)
        {
            _activeInstance = null;
        }
    }

    private void RestoreCanvasLocks()
    {
        if (_gameCanvas == null) return;
        _gameCanvas.canvasLocked = _prevCanvasLocked;
        if (_gameCanvas.cellphone != null) _gameCanvas.cellphone.isLocked = _prevCellphoneLocked;
        if (_gameCanvas.header != null) _gameCanvas.header.isLocked = _prevHeaderLocked;
    }

    private PuzzleTypeDescriptor ResolveSelectedDescriptor(RelativeId puzzleTypeId)
    {
        var match = _puzzleTypes.FirstOrDefault(t => t.Id == puzzleTypeId);
        if (match != null) return match;

        return _puzzleTypes.FirstOrDefault(t => t.Id == CustomDateSession.CustomDatePuzzleStateId)
            ?? _puzzleTypes.FirstOrDefault(t => t.Id == PuzzleStateId.Normal)
            ?? _puzzleTypes.FirstOrDefault();
    }

    private PuzzleSetup CreateInitialSetup()
    {
        var setup = CustomDateSession.LastSetup != null
            ? CustomDateSession.LastSetup.Clone()
            : new PuzzleSetup
            {
                PuzzleTypeId = CustomDateSession.CustomDatePuzzleStateId != RelativeId.Default
                    ? CustomDateSession.CustomDatePuzzleStateId
                    : PuzzleStateId.Normal,
                SandboxMode = true,
                PlayIntroCutscene = true
            };

        var allPairs = Game.Data?.GirlPairs?.GetAll();
        var allGirls = Game.Data?.Girls?.GetAll();
        var allLocations = Game.Data?.Locations?.GetAll();

        if (setup.Pair == null || (allPairs != null && !allPairs.Contains(setup.Pair)))
        {
            setup.Pair = Game.Session?.Location?.currentGirlPair ?? allPairs?.FirstOrDefault(p => p != null && !p.specialPair) ?? allPairs?.FirstOrDefault();
            setup.SidesFlipped = Game.Session?.Location?.currentSidesFlipped ?? false;
        }

        if (setup.LeftGirl == null || (allGirls != null && !allGirls.Contains(setup.LeftGirl)))
        {
            PuzzleSetup.ResolveGirlsFromPair(setup.Pair, setup.SidesFlipped, out var left, out _);
            setup.LeftGirl = left ?? allGirls?.FirstOrDefault(g => g != null && !g.specialCharacter) ?? allGirls?.FirstOrDefault();
        }

        if (setup.RightGirl == null || (allGirls != null && !allGirls.Contains(setup.RightGirl)))
        {
            PuzzleSetup.ResolveGirlsFromPair(setup.Pair, setup.SidesFlipped, out _, out var right);
            setup.RightGirl = right ?? allGirls?.Skip(1).FirstOrDefault(g => g != null && !g.specialCharacter) ?? allGirls?.FirstOrDefault();
        }

        if (setup.SingleGirl == null || (allGirls != null && !allGirls.Contains(setup.SingleGirl)))
        {
            setup.SingleGirl = setup.RightGirl ?? setup.LeftGirl ?? allGirls?.FirstOrDefault(g => g != null && !g.specialCharacter) ?? allGirls?.FirstOrDefault();
        }

        if (setup.Pairs == null || setup.Pairs.Count == 0)
        {
            setup.Pairs = new List<PuzzlePairEntry>();
            if (setup.Pair != null)
            {
                setup.Pairs.Add(new PuzzlePairEntry { Pair = setup.Pair, SidesFlipped = setup.SidesFlipped });
            }
        }

        if (setup.GirlPool == null || setup.GirlPool.Count == 0)
        {
            setup.GirlPool = BuildDefaultGirlPool(allGirls);
        }

        if (setup.Location == null || (allLocations != null && !allLocations.Contains(setup.Location)))
        {
            setup.Location = PickDefaultDateLocation(allLocations);
        }

        return setup;
    }

    private static List<GirlDefinition> BuildDefaultGirlPool(IReadOnlyList<GirlDefinition> allGirls)
    {
        var pool = new List<GirlDefinition>();
        if (allGirls == null) return pool;

        var met = allGirls
            .Where(g => g != null && !g.specialCharacter && (Game.Persistence?.playerFile?.GetPlayerFileGirl(g)?.playerMet ?? false))
            .ToList();

        if (met.Count >= 2)
        {
            pool.AddRange(met);
            return pool;
        }

        foreach (var g in allGirls)
        {
            if (g != null && !g.specialCharacter && !pool.Contains(g))
            {
                pool.Add(g);
            }
        }

        if (pool.Count < 2)
        {
            foreach (var g in allGirls)
            {
                if (g != null && !pool.Contains(g)) pool.Add(g);
            }
        }

        return pool;
    }

    private static LocationDefinition PickDefaultDateLocation(IReadOnlyList<LocationDefinition> allLocations)
    {
        if (allLocations == null || allLocations.Count == 0) return null;

        return allLocations.FirstOrDefault(l => l != null && (l.GetExpansion()?.IsValidForNormalDate() ?? false))
            ?? allLocations.FirstOrDefault(CustomDateSetupHelper.IsDateLocation)
            ?? allLocations.FirstOrDefault(l => l != null);
    }

    private void BuildLayout()
    {
        var backdrop = UiFactory.CreatePanel("Backdrop", transform, new Color(0.04f, 0.05f, 0.07f, 0.78f));
        var bdRt = backdrop.GetComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;

        var modal = UiFactory.CreatePanel("ModalPanel", backdrop.transform, UiFactory.BgDark);
        var modalRt = modal.GetComponent<RectTransform>();
        modalRt.anchorMin = new Vector2(0.13f, 0.05f);
        modalRt.anchorMax = new Vector2(0.87f, 0.95f);
        modalRt.offsetMin = Vector2.zero;
        modalRt.offsetMax = Vector2.zero;

        var vlg = modal.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 6, 6);
        vlg.spacing = 4;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Compact top header bar
        var bar = UiFactory.CreatePanel("TopToolbar", modal.transform, UiFactory.BgPanel);
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minHeight = 26f;
        barLe.preferredHeight = 26f;
        barLe.flexibleHeight = 0f;

        var barHlg = bar.AddComponent<HorizontalLayoutGroup>();
        barHlg.padding = new RectOffset(8, 6, 2, 2);
        barHlg.spacing = 6;
        barHlg.childControlWidth = true;
        barHlg.childControlHeight = true;
        barHlg.childForceExpandWidth = false;

        UiFactory.CreateText("Title", bar.transform, "DataLoader — Custom Date Setup", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("ResetBtn", bar.transform, "Reset Defaults", () =>
        {
            CustomDateSession.ResetLastSetup();
            _includeAllLocations = false;
            _returnToOriginSim = true;
            _setup = CreateInitialSetup();
            _selectedType = ResolveSelectedDescriptor(_setup.PuzzleTypeId);
            RebuildForm();
        }, UiFactory.BgButton, 11, 104f, 22f);

        UiFactory.CreateButton("StartBtn", bar.transform, "Start Custom Date", OnStartClicked, new Color(0.76f, 0.28f, 0.52f, 1f), 12, 140f, 22f);
        UiFactory.CreateButton("CloseBtn", bar.transform, "Cancel", Close, UiFactory.BgButtonDanger, 11, 68f, 22f);

        // Compact visual face-icon + name matchup preview strip
        var previewPanel = UiFactory.CreatePanel("MatchupPreview", modal.transform, UiFactory.BgPanel);
        var prevLe = previewPanel.AddComponent<LayoutElement>();
        prevLe.minHeight = 38f;
        prevLe.preferredHeight = 38f;
        prevLe.flexibleHeight = 0f;
        var prevHlg = previewPanel.AddComponent<HorizontalLayoutGroup>();
        prevHlg.padding = new RectOffset(8, 8, 2, 2);
        prevHlg.spacing = 6;
        prevHlg.childAlignment = TextAnchor.MiddleLeft;
        prevHlg.childControlWidth = true;
        prevHlg.childControlHeight = true;
        prevHlg.childForceExpandWidth = false;
        prevHlg.childForceExpandHeight = false;
        _previewContainer = previewPanel.GetComponent<RectTransform>();

        // Scrollable form body
        var bodyPanel = UiFactory.CreatePanel("BodyPanel", modal.transform, UiFactory.BgPanel);
        bodyPanel.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var bodyVlg = bodyPanel.AddComponent<VerticalLayoutGroup>();
        bodyVlg.padding = new RectOffset(6, 6, 6, 6);
        bodyVlg.spacing = 4;
        bodyVlg.childControlWidth = true;
        bodyVlg.childControlHeight = true;
        bodyVlg.childForceExpandWidth = true;
        bodyVlg.childForceExpandHeight = true;

        var (scroll, content) = UiFactory.CreateScrollView("FormScroll", bodyPanel.transform);
        var scLe = scroll.gameObject.AddComponent<LayoutElement>();
        scLe.minHeight = 0f;
        scLe.flexibleHeight = 1f;
        _bodyContent = content;

        // Compact bottom status footer
        _statusLabel = UiFactory.CreateText("StatusBar", modal.transform, string.Empty, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        var stLe = _statusLabel.gameObject.AddComponent<LayoutElement>();
        stLe.minHeight = 18f;
        stLe.preferredHeight = 18f;
        stLe.flexibleHeight = 0f;
    }

    private bool IsSectionExpanded(string key, bool defaultExpanded = true)
        => _sectionExpanded.TryGetValue(key, out var expanded) ? expanded : defaultExpanded;

    private void BuildCollapsibleSection(
        Transform parent,
        string key,
        string title,
        bool defaultExpanded,
        Action<Transform> buildBody,
        string rightNote = null)
    {
        var expanded = IsSectionExpanded(key, defaultExpanded);

        var hdr = UiFactory.CreatePanel($"SecHdr_{key}", parent, new Color(0.14f, 0.16f, 0.22f, 0.98f));
        var hdrLe = hdr.AddComponent<LayoutElement>();
        hdrLe.minHeight = 24f;
        hdrLe.preferredHeight = 24f;
        hdrLe.flexibleHeight = 0f;

        var hlg = hdr.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(6, 8, 2, 2);
        hlg.spacing = 6f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        var accentText = new Color(0.78f, 0.87f, 1f, 1f);
        var arrow = expanded ? "v" : ">";
        UiFactory.CreateText("Arrow", hdr.transform, arrow, 11, TextAnchor.MiddleCenter, accentText, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 14f;

        UiFactory.CreateText("Title", hdr.transform, title, 12, TextAnchor.MiddleLeft, accentText, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (!string.IsNullOrEmpty(rightNote))
        {
            UiFactory.CreateText("Note", hdr.transform, rightNote, 11, TextAnchor.MiddleRight, UiFactory.TextMuted);
        }

        var btn = hdr.AddComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        btn.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(1.15f, 1.15f, 1.25f, 1f),
            pressedColor = new Color(0.9f, 0.9f, 1f, 1f),
            selectedColor = Color.white,
            disabledColor = Color.gray,
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };
        var capturedKey = key;
        var capturedNext = !expanded;
        btn.onClick.AddListener(() =>
        {
            _sectionExpanded[capturedKey] = capturedNext;
            RebuildForm();
        });

        if (expanded)
        {
            buildBody?.Invoke(parent);
        }
    }

    private void RebuildForm()
    {
        RebuildPreviewBanner();

        if (_bodyContent == null) return;
        for (int i = _bodyContent.childCount - 1; i >= 0; i--)
        {
            Destroy(_bodyContent.GetChild(i).gameObject);
        }

        BuildPuzzleTypeSection(_bodyContent);
        BuildParticipantsSection(_bodyContent);
        BuildLocationSection(_bodyContent);
        BuildCharacterLoadoutsSection(_bodyContent);
        BuildCutscenesSection(_bodyContent);
        BuildRulesAndOverridesSection(_bodyContent);

        UpdateStatusText();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bodyContent);
    }

    private void RebuildPreviewBanner()
    {
        if (_previewContainer == null) return;
        for (int i = _previewContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_previewContainer.GetChild(i).gameObject);
        }

        var req = _selectedType?.InputRequirement ?? PuzzleInputRequirement.TwoGirls;

        if (req == PuzzleInputRequirement.SingleGirl)
        {
            CustomDatePickerModal.CreateGirlBadge(_previewContainer, "PrevSingle", _setup.SingleGirl, 28f, 12);
        }
        else if (req == PuzzleInputRequirement.Pair || req == PuzzleInputRequirement.TwoGirls)
        {
            var left = _setup.LeftGirl;
            var right = _setup.RightGirl;
            if ((left == null || right == null) && _setup.Pair != null)
            {
                PuzzleSetup.ResolveGirlsFromPair(_setup.Pair, _setup.SidesFlipped, out var pL, out var pR);
                left ??= pL;
                right ??= pR;
            }

            CustomDatePickerModal.CreateGirlBadge(_previewContainer, "PrevLeft", left, 28f, 12);
            UiFactory.CreateText("PrevAmp", _previewContainer, "&", 13, TextAnchor.MiddleCenter, UiFactory.TextMuted, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 16f;
            CustomDatePickerModal.CreateGirlBadge(_previewContainer, "PrevRight", right, 28f, 12);
        }
        else if (req == PuzzleInputRequirement.GirlPool)
        {
            var pool = _setup.GirlPool;
            var shown = 0;
            if (pool != null)
            {
                for (int i = 0; i < pool.Count && i < 3; i++)
                {
                    if (pool[i] == null) continue;
                    CustomDatePickerModal.CreateGirlBadge(_previewContainer, $"Pool_{i}", pool[i], 26f, 11);
                    shown++;
                }
            }

            var total = pool?.Count(g => g != null) ?? 0;
            var summary = total == 0
                ? "Empty pool"
                : (total > shown ? $"+{total - shown} more ({total} in pool)" : $"{total} in pool");
            UiFactory.CreateText("PrevPoolLbl", _previewContainer, summary, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        }
        else if (req == PuzzleInputRequirement.ManyPairs)
        {
            var pairs = _setup.Pairs;
            var shown = 0;
            if (pairs != null)
            {
                for (int i = 0; i < pairs.Count && i < 2; i++)
                {
                    pairs[i].ResolveGirls(out var l, out var r);
                    if (i > 0)
                    {
                        UiFactory.CreateText($"Sep_{i}", _previewContainer, "|", 12, TextAnchor.MiddleCenter, UiFactory.TextMuted)
                            .gameObject.AddComponent<LayoutElement>().preferredWidth = 10f;
                    }
                    CustomDatePickerModal.CreateGirlBadge(_previewContainer, $"PrevL_{i}", l, 26f, 11);
                    UiFactory.CreateText($"Amp_{i}", _previewContainer, "&", 11, TextAnchor.MiddleCenter, UiFactory.TextMuted)
                        .gameObject.AddComponent<LayoutElement>().preferredWidth = 12f;
                    CustomDatePickerModal.CreateGirlBadge(_previewContainer, $"PrevR_{i}", r, 26f, 11);
                    shown++;
                }
            }

            var extra = (pairs?.Count ?? 0) > shown ? $" (+{pairs.Count - shown} more rounds)" : string.Empty;
            var summary = pairs == null || pairs.Count == 0
                ? "No pairs added"
                : $"{pairs.Count} round(s){extra}";
            UiFactory.CreateText("PrevManyLbl", _previewContainer, summary, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        }
        else
        {
            if (_selectedType?.Id == PuzzleStateId.Tutorial)
            {
                var tLeft = ModInterface.GameData?.GetGirl(GirlId.Lola);
                var tRight = ModInterface.GameData?.GetGirl(GirlId.Kyu);
                CustomDatePickerModal.CreateGirlBadge(_previewContainer, "PrevTutL", tLeft, 28f, 12);
                UiFactory.CreateText("PrevAmp", _previewContainer, "&", 13, TextAnchor.MiddleCenter, UiFactory.TextMuted, FontStyle.Bold)
                    .gameObject.AddComponent<LayoutElement>().preferredWidth = 16f;
                CustomDatePickerModal.CreateGirlBadge(_previewContainer, "PrevTutR", tRight, 28f, 12);
            }
            else
            {
                UiFactory.CreateText("PrevNoneLbl", _previewContainer, $"{_selectedType?.Name ?? "Scripted Puzzle"}",
                    13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold);
            }
        }

        var prevSpacer = new GameObject("PrevSpacer", typeof(RectTransform));
        prevSpacer.transform.SetParent(_previewContainer, false);
        prevSpacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var locName = _setup.Location?.locationName ?? "(No Location)";
        var gridStr = _selectedType?.SupportsGridSize == false
            ? " | 9x7"
            : (_setup.GridColsOverride.HasValue || _setup.GridRowsOverride.HasValue
                ? $" | {_setup.GridColsOverride ?? ModInterface.State?.EffectivePuzzleGridCols ?? PuzzleManager.GRID_COLS}x{_setup.GridRowsOverride ?? ModInterface.State?.EffectivePuzzleGridRows ?? PuzzleManager.GRID_ROWS}"
                : string.Empty);
        var relStr = _selectedType?.SupportsRelationshipStatus == true && _setup.RelationshipStatus.HasValue
            ? $" | {_setup.RelationshipStatus.Value}"
            : string.Empty;
        var rightBadge = UiFactory.CreateText("PrevMeta", _previewContainer,
            $"{_selectedType?.Name ?? "Date"} @ {locName}{gridStr}{relStr}",
            12, TextAnchor.MiddleRight, UiFactory.TextMuted);
        rightBadge.gameObject.AddComponent<LayoutElement>().minWidth = 180f;
    }

    private void BuildPuzzleTypeSection(Transform parent)
    {
        BuildCollapsibleSection(parent, "type", "Date / Puzzle Type", true, body =>
        {
            if (_puzzleTypes.Count == 0)
            {
                UiFactory.CreateText("NoTypes", body, "No puzzle types registered.", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
                return;
            }

            var labels = _puzzleTypes.Select(t => $"{t.Name} ({FormatRequirementShort(t)})").ToList();
            var selIdx = Math.Max(0, _puzzleTypes.IndexOf(_selectedType));

            var row = UiFactory.CreateLabeledRow(body, "Puzzle Type:", 175f);
            row.AddComponent<LayoutElement>().preferredHeight = 28f;
            var dd = UiFactory.CreateDropdown("Dd_PuzzleType", row.transform, labels, selIdx, idx =>
            {
                if (idx >= 0 && idx < _puzzleTypes.Count)
                {
                    _selectedType = _puzzleTypes[idx];
                    _setup.PuzzleTypeId = _selectedType.Id;
                    if (_selectedType.InputRequirement == PuzzleInputRequirement.GirlPool
                        && (_setup.GirlPool == null || _setup.GirlPool.Count < 2))
                    {
                        _setup.GirlPool = BuildDefaultGirlPool(Game.Data?.Girls?.GetAll());
                    }
                    if (_selectedType.Id == PuzzleStateId.Tutorial && Game.Session?.Puzzle?.tutorialLocationDefinition != null)
                    {
                        _setup.Location = Game.Session.Puzzle.tutorialLocationDefinition;
                    }
                    else if (_selectedType.Id != PuzzleStateId.Tutorial
                        && _setup.Location == Game.Session?.Puzzle?.tutorialLocationDefinition)
                    {
                        _setup.Location = PickDefaultDateLocation(Game.Data?.Locations?.GetAll());
                    }
                    RebuildForm();
                }
            }, 28f);
            dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            if (!string.IsNullOrWhiteSpace(_selectedType?.Description))
            {
                var desc = UiFactory.CreateText("TypeDesc", body, _selectedType.Description, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted);
                desc.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
            }
        }, _selectedType?.Name);
    }

    private void BuildParticipantsSection(Transform parent)
    {
        var req = _selectedType?.InputRequirement ?? PuzzleInputRequirement.TwoGirls;
        BuildCollapsibleSection(parent, "participants", $"Participants ({FormatRequirementShort(_selectedType)})", true, body =>
        {
            switch (req)
            {
                case PuzzleInputRequirement.None:
                    if (_selectedType?.Id == PuzzleStateId.Tutorial)
                    {
                        var tutRow = UiFactory.CreatePanel("TutorialForcedPair", body, UiFactory.BgRow);
                        tutRow.AddComponent<LayoutElement>().preferredHeight = 40f;
                        var tHlg = tutRow.AddComponent<HorizontalLayoutGroup>();
                        tHlg.padding = new RectOffset(8, 8, 3, 3);
                        tHlg.spacing = 6;
                        tHlg.childAlignment = TextAnchor.MiddleLeft;
                        tHlg.childControlWidth = true;
                        tHlg.childControlHeight = true;
                        tHlg.childForceExpandWidth = false;

                        CustomDatePickerModal.CreateGirlBadge(tutRow.transform, "TutL", ModInterface.GameData?.GetGirl(GirlId.Lola), 28f, 12);
                        UiFactory.CreateText("Amp", tutRow.transform, "&", 12, TextAnchor.MiddleCenter, UiFactory.TextMuted)
                            .gameObject.AddComponent<LayoutElement>().preferredWidth = 14f;
                        CustomDatePickerModal.CreateGirlBadge(tutRow.transform, "TutR", ModInterface.GameData?.GetGirl(GirlId.Kyu), 28f, 12);
                        UiFactory.CreateText("TutNote", tutRow.transform, "(Forced for Tutorial — uses default 9x7 grid)", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                    else
                    {
                        UiFactory.CreateText("NoneReq", body, "Uses scripted characters.", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                            .gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
                    }
                    break;

                case PuzzleInputRequirement.SingleGirl:
                    BuildSingleGirlSelector(body);
                    break;

                case PuzzleInputRequirement.Pair:
                case PuzzleInputRequirement.TwoGirls:
                    BuildTwoGirlsSelector(body);
                    break;

                case PuzzleInputRequirement.ManyPairs:
                    BuildManyPairsSelector(body);
                    break;

                case PuzzleInputRequirement.GirlPool:
                    BuildGirlPoolSelector(body);
                    break;
            }

            if (_selectedType?.SupportsRelationshipStatus == true && req != PuzzleInputRequirement.None)
            {
                var relLabels = new[] { "Keep Current (Save)", "Unknown", "Compatible", "Attracted", "Lovers" };
                var relIdx = _setup.RelationshipStatus.HasValue ? (int)_setup.RelationshipStatus.Value + 1 : 0;

                var relRow = UiFactory.CreateLabeledRow(body, "Relationship Status:", 175f);
                relRow.AddComponent<LayoutElement>().preferredHeight = 26f;
                var relDd = UiFactory.CreateDropdown("Dd_RelStatus", relRow.transform, relLabels, relIdx, idx =>
                {
                    _setup.RelationshipStatus = idx <= 0 ? null : (GirlPairRelationshipType)(idx - 1);
                    RebuildPreviewBanner();
                    UpdateStatusText();
                }, 26f);
                relDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
        });
    }

    private void BuildSingleGirlSelector(Transform parent)
    {
        var row = UiFactory.CreatePanel("SingleGirlRow", parent, UiFactory.BgRow);
        row.AddComponent<LayoutElement>().preferredHeight = 48f;
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 4, 4);
        hlg.spacing = 8;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        CustomDatePickerModal.CreateFaceIcon(row.transform, "Face", _setup.SingleGirl, 40f);
        UiFactory.CreateText("Label", row.transform,
            _setup.SingleGirl != null ? $"Character: {_setup.SingleGirl.girlName}" : "Character: (None)",
            13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("PickChar", row.transform, "Pick Character...", () =>
        {
            CustomDatePickerModal.OpenCharacterPicker(transform, _setup.SingleGirl, g =>
            {
                _setup.SingleGirl = g;
                RebuildForm();
            });
        }, UiFactory.BgButtonAccent, 12, 130f, 30f);
    }

    private void BuildTwoGirlsSelector(Transform parent)
    {
        if ((_setup.LeftGirl == null || _setup.RightGirl == null) && _setup.Pair != null)
        {
            PuzzleSetup.ResolveGirlsFromPair(_setup.Pair, _setup.SidesFlipped, out var pL, out var pR);
            _setup.LeftGirl ??= pL;
            _setup.RightGirl ??= pR;
        }

        var quickBar = EditorUiHelpers.CreateListRow(parent, "TwoGirlsQuickBar", 28f, 6f);
        UiFactory.CreateButton("SelectByPairBtn", quickBar.transform, "Select by Pair...", () =>
        {
            CustomDatePickerModal.OpenPairPicker(transform, _setup.Pair, p =>
            {
                if (p == null) return;
                _setup.Pair = p;
                _setup.SidesFlipped = false;
                PuzzleSetup.ResolveGirlsFromPair(p, false, out var l, out var r);
                _setup.LeftGirl = l;
                _setup.RightGirl = r;
                RebuildForm();
            });
        }, UiFactory.BgButtonAccent, 12, 136f, 26f);

        UiFactory.CreateButton("SwapCharsBtn", quickBar.transform, "Swap Left <-> Right", () =>
        {
            (_setup.LeftGirl, _setup.RightGirl) = (_setup.RightGirl, _setup.LeftGirl);
            (_setup.LeftCharacterSetup, _setup.RightCharacterSetup) = (_setup.RightCharacterSetup, _setup.LeftCharacterSetup);
            if (_setup.Pair != null) _setup.SidesFlipped = !_setup.SidesFlipped;
            RebuildForm();
        }, UiFactory.BgButton, 12, 148f, 26f);

        if (_setup.Pair != null)
        {
            UiFactory.CreateText("PairMetaLbl", quickBar.transform, $"Pair link: {EditorUiHelpers.FormatPairLabel(_setup.Pair)}", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("UnlinkPairBtn", quickBar.transform, "Unlink Pair", () =>
            {
                _setup.Pair = null;
                _setup.SidesFlipped = false;
                RebuildForm();
            }, UiFactory.BgButtonDanger, 11, 88f, 24f);
        }

        BuildCharacterPickCard(parent, "Left Character", _setup.LeftGirl, g =>
        {
            _setup.LeftGirl = g;
            _setup.Pair = null;
            _setup.SidesFlipped = false;
            RebuildForm();
        });

        BuildCharacterPickCard(parent, "Right Character", _setup.RightGirl, g =>
        {
            _setup.RightGirl = g;
            _setup.Pair = null;
            _setup.SidesFlipped = false;
            RebuildForm();
        });
    }

    private void BuildCharacterPickCard(Transform parent, string roleLabel, GirlDefinition current, Action<GirlDefinition> onPicked)
    {
        var row = UiFactory.CreatePanel($"Card_{roleLabel}", parent, UiFactory.BgRow);
        row.AddComponent<LayoutElement>().preferredHeight = 48f;
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 4, 4);
        hlg.spacing = 8;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        CustomDatePickerModal.CreateFaceIcon(row.transform, "Face", current, 40f);
        var special = current != null && current.specialCharacter ? " (Special)" : string.Empty;
        UiFactory.CreateText("Label", row.transform,
            $"{roleLabel}: {(current != null ? current.girlName + special : "(None)")}",
            13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateButton("PickBtn", row.transform, "Pick Character...", () =>
        {
            CustomDatePickerModal.OpenCharacterPicker(transform, current, onPicked);
        }, UiFactory.BgButtonAccent, 12, 130f, 30f);
    }

    private void BuildManyPairsSelector(Transform parent)
    {
        _setup.Pairs ??= new List<PuzzlePairEntry>();

        var toolbar = EditorUiHelpers.CreateListRow(parent, "ManyPairsTools", 28f, 6f);
        UiFactory.CreateButton("AddExistingPair", toolbar.transform, "+ Add Existing Pair", () =>
        {
            CustomDatePickerModal.OpenPairPicker(transform, null, p =>
            {
                if (p != null)
                {
                    _setup.Pairs.Add(new PuzzlePairEntry { Pair = p });
                    RebuildForm();
                }
            });
        }, UiFactory.BgButtonAccent, 12, 148f, 26f);

        UiFactory.CreateButton("AddCustomPair", toolbar.transform, "+ Add Custom 2-Girl Pair", () =>
        {
            var l = _setup.LeftGirl ?? Game.Data?.Girls?.GetAll()?.FirstOrDefault(g => g != null && !g.specialCharacter);
            var r = _setup.RightGirl ?? Game.Data?.Girls?.GetAll()?.Skip(1).FirstOrDefault(g => g != null && !g.specialCharacter) ?? l;
            _setup.Pairs.Add(new PuzzlePairEntry { LeftGirl = l, RightGirl = r });
            RebuildForm();
        }, UiFactory.BgButton, 12, 174f, 26f);

        UiFactory.CreateButton("FillMetPairs", toolbar.transform, "Fill Met Girls", () =>
        {
            var regularGirls = Game.Data?.Girls?.GetAllBySpecial(false)
                ?.Where(g => g != null)
                .ToList() ?? new List<GirlDefinition>();
            var met = regularGirls
                .Where(g => Game.Persistence?.playerFile?.GetPlayerFileGirl(g)?.playerMet ?? false)
                .ToList();
            if (met.Count < 2) met = regularGirls;

            ListUtils.ShuffleList(met);
            _setup.Pairs.Clear();
            for (int i = 0; i + 1 < met.Count; i += 2)
            {
                _setup.Pairs.Add(new PuzzlePairEntry { LeftGirl = met[i], RightGirl = met[i + 1] });
            }
            RebuildForm();
        }, UiFactory.BgButton, 12, 114f, 26f);

        UiFactory.CreateButton("ClearPairs", toolbar.transform, "Clear", () =>
        {
            _setup.Pairs.Clear();
            RebuildForm();
        }, UiFactory.BgButtonDanger, 12, 68f, 26f);

        for (int i = 0; i < _setup.Pairs.Count; i++)
        {
            var idx = i;
            var entry = _setup.Pairs[idx] ??= new PuzzlePairEntry();
            entry.ResolveGirls(out var left, out var right);

            var row = UiFactory.CreatePanel($"RoundPair_{idx}", parent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 46f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 3, 3);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var isBossLast = _selectedType?.Id == PuzzleStateId.Boss && idx == _setup.Pairs.Count - 1 && _setup.Pairs.Count >= 2;
            var roundTag = isBossLast ? $"#{idx + 1} (Boss)" : $"#{idx + 1}";
            UiFactory.CreateText("Idx", row.transform, roundTag, 12, TextAnchor.MiddleLeft, UiFactory.TextMuted, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 66f;

            CustomDatePickerModal.CreateFaceIcon(row.transform, "FaceL", left, 36f);
            UiFactory.CreateButton("PickL", row.transform, left?.girlName ?? "(Left)", () =>
            {
                CustomDatePickerModal.OpenCharacterPicker(transform, left, g =>
                {
                    entry.Pair = null;
                    entry.SidesFlipped = false;
                    entry.LeftGirl = g;
                    entry.RightGirl ??= right;
                    RebuildForm();
                });
            }, UiFactory.BgButton, 12, 125f, 28f);

            UiFactory.CreateText("Amp", row.transform, "&", 13, TextAnchor.MiddleCenter, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 16f;

            CustomDatePickerModal.CreateFaceIcon(row.transform, "FaceR", right, 36f);
            UiFactory.CreateButton("PickR", row.transform, right?.girlName ?? "(Right)", () =>
            {
                CustomDatePickerModal.OpenCharacterPicker(transform, right, g =>
                {
                    entry.Pair = null;
                    entry.SidesFlipped = false;
                    entry.LeftGirl ??= left;
                    entry.RightGirl = g;
                    RebuildForm();
                });
            }, UiFactory.BgButton, 12, 125f, 28f);

            if (_selectedType?.SupportsRelationshipStatus == true)
            {
                var relOpts = new[] { "(Default)", "Unknown", "Compat", "Attracted", "Lovers" };
                var relVal = entry.RelationshipStatus.HasValue ? (int)entry.RelationshipStatus.Value + 1 : 0;
                var relDd = UiFactory.CreateDropdown($"Rel_{idx}", row.transform, relOpts, relVal, v =>
                {
                    entry.RelationshipStatus = v <= 0 ? null : (GirlPairRelationshipType)(v - 1);
                }, 26f);
                relDd.gameObject.AddComponent<LayoutElement>().preferredWidth = 108f;
            }

            var spacer = new GameObject("Sp", typeof(RectTransform));
            spacer.transform.SetParent(row.transform, false);
            spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("PairRowBtn", row.transform, "By Pair", () =>
            {
                CustomDatePickerModal.OpenPairPicker(transform, entry.Pair, p =>
                {
                    if (p == null) return;
                    entry.Pair = p;
                    entry.SidesFlipped = false;
                    PuzzleSetup.ResolveGirlsFromPair(p, false, out var pl, out var pr);
                    entry.LeftGirl = pl;
                    entry.RightGirl = pr;
                    RebuildForm();
                });
            }, UiFactory.BgButtonAccent, 11, 58f, 26f);

            UiFactory.CreateButton("Swap", row.transform, "<->", () =>
            {
                if (entry.Pair != null && entry.LeftGirl == null && entry.RightGirl == null)
                {
                    entry.SidesFlipped = !entry.SidesFlipped;
                }
                else
                {
                    (entry.LeftGirl, entry.RightGirl) = (entry.RightGirl, entry.LeftGirl);
                }
                RebuildForm();
            }, UiFactory.BgButton, 11, 34f, 26f);

            UiFactory.CreateButton("Up", row.transform, "^", () =>
            {
                if (idx > 0)
                {
                    (_setup.Pairs[idx - 1], _setup.Pairs[idx]) = (_setup.Pairs[idx], _setup.Pairs[idx - 1]);
                    RebuildForm();
                }
            }, UiFactory.BgButton, 11, 26f, 26f);

            UiFactory.CreateButton("Dn", row.transform, "v", () =>
            {
                if (idx < _setup.Pairs.Count - 1)
                {
                    (_setup.Pairs[idx + 1], _setup.Pairs[idx]) = (_setup.Pairs[idx], _setup.Pairs[idx + 1]);
                    RebuildForm();
                }
            }, UiFactory.BgButton, 11, 26f, 26f);

            UiFactory.CreateButton("Del", row.transform, "X", () =>
            {
                _setup.Pairs.RemoveAt(idx);
                RebuildForm();
            }, UiFactory.BgButtonDanger, 11, 28f, 26f);
        }
    }

    private void BuildGirlPoolSelector(Transform parent)
    {
        _setup.GirlPool ??= new List<GirlDefinition>();

        var toolbar = EditorUiHelpers.CreateListRow(parent, "GirlPoolTools", 28f, 6f);
        UiFactory.CreateButton("AddPoolGirl", toolbar.transform, "+ Add Character...", () =>
        {
            CustomDatePickerModal.OpenCharacterPicker(transform, null, g =>
            {
                if (g != null && !_setup.GirlPool.Contains(g))
                {
                    _setup.GirlPool.Add(g);
                    RebuildForm();
                }
            });
        }, UiFactory.BgButtonAccent, 12, 134f, 26f);

        UiFactory.CreateButton("AddPoolByPair", toolbar.transform, "+ Add Pair Members...", () =>
        {
            CustomDatePickerModal.OpenPairPicker(transform, null, p =>
            {
                if (p == null) return;
                PuzzleSetup.ResolveGirlsFromPair(p, false, out var g1, out var g2);
                if (g1 != null && !_setup.GirlPool.Contains(g1)) _setup.GirlPool.Add(g1);
                if (g2 != null && !_setup.GirlPool.Contains(g2)) _setup.GirlPool.Add(g2);
                RebuildForm();
            });
        }, UiFactory.BgButton, 12, 152f, 26f);

        UiFactory.CreateButton("FillMetPool", toolbar.transform, "Fill Met Girls", () =>
        {
            _setup.GirlPool = BuildDefaultGirlPool(Game.Data?.Girls?.GetAll());
            RebuildForm();
        }, UiFactory.BgButton, 12, 108f, 26f);

        UiFactory.CreateButton("FillAllRegular", toolbar.transform, "All Regular", () =>
        {
            var regs = Game.Data?.Girls?.GetAllBySpecial(false)?.Where(g => g != null).ToList();
            if (regs != null && regs.Count > 0)
            {
                _setup.GirlPool = regs;
                RebuildForm();
            }
        }, UiFactory.BgButton, 12, 96f, 26f);

        UiFactory.CreateButton("ClearPool", toolbar.transform, "Clear", () =>
        {
            _setup.GirlPool.Clear();
            RebuildForm();
        }, UiFactory.BgButtonDanger, 12, 64f, 26f);

        for (int i = 0; i < _setup.GirlPool.Count; i++)
        {
            var idx = i;
            var girl = _setup.GirlPool[idx];
            if (girl == null) continue;

            var row = UiFactory.CreatePanel($"PoolGirl_{idx}", parent, UiFactory.BgRow);
            row.AddComponent<LayoutElement>().preferredHeight = 40f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 2, 2);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            CustomDatePickerModal.CreateFaceIcon(row.transform, "Face", girl, 34f);
            var specialTag = girl.specialCharacter ? " [Special]" : string.Empty;
            UiFactory.CreateText("Name", row.transform, $"{girl.girlName}{specialTag}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("Rem", row.transform, "Remove", () =>
            {
                _setup.GirlPool.RemoveAt(idx);
                RebuildForm();
            }, UiFactory.BgButtonDanger, 11, 68f, 24f);
        }
    }

    private void BuildLocationSection(Transform parent)
    {
        BuildCollapsibleSection(parent, "location", "Location & Time", true, body =>
        {
            var allLocations = Game.Data?.Locations?.GetAll()?.Where(l => l != null).ToList() ?? new List<LocationDefinition>();
            var filteredLocations = (_includeAllLocations
                ? allLocations
                : allLocations.Where(CustomDateSetupHelper.IsDateLocation))
                .OrderBy(l => CustomDateSetupHelper.IsDateLocation(l) ? 0 : 1)
                .ThenBy(l => GameDataJsonUtility.GetId(l).SourceId)
                .ThenBy(l => GameDataJsonUtility.GetId(l).LocalId)
                .ToList();

            if (_setup.Location != null && !filteredLocations.Contains(_setup.Location))
            {
                filteredLocations.Insert(0, _setup.Location);
            }

            EditorUiHelpers.BuildDefinitionDropdown(
                body,
                "Date Location:",
                _setup.Location,
                filteredLocations,
                FormatLocationOption,
                l =>
                {
                    _setup.Location = l;
                    RebuildPreviewBanner();
                    UpdateStatusText();
                },
                allowNone: false,
                labelWidth: 175f);

            EditorUiHelpers.BuildToggleField(body, "Include Non-Date Locations (Sim / Hub / Special)", _includeAllLocations, v =>
            {
                _includeAllLocations = v;
                CustomDateSession.IncludeAllLocations = v;
                RebuildForm();
            });

            var currentDaytime = (ClockDaytimeType)((Game.Persistence?.playerFile?.daytimeElapsed ?? 0) % 4);
            var daytimeLabels = new[] { $"Keep Current ({currentDaytime})", "Morning", "Afternoon", "Evening", "Night" };
            var daytimeIdx = _setup.DaytimeOverride.HasValue ? (int)_setup.DaytimeOverride.Value + 1 : 0;

            var dtRow = UiFactory.CreateLabeledRow(body, "Time of Day:", 175f);
            dtRow.AddComponent<LayoutElement>().preferredHeight = 26f;
            var dtDd = UiFactory.CreateDropdown("Dd_Daytime", dtRow.transform, daytimeLabels, daytimeIdx, idx =>
            {
                _setup.DaytimeOverride = idx <= 0 ? null : (ClockDaytimeType)(idx - 1);
                UpdateStatusText();
            }, 26f);
            dtDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }, _setup.Location?.locationName);
    }

    private void BuildCharacterLoadoutsSection(Transform parent)
    {
        var supportsBaggage = _selectedType?.SupportsBaggage ?? true;
        var supportsInv = _selectedType?.SupportsInventoryItems ?? true;
        if (!supportsBaggage && !supportsInv) return;

        var participants = CustomDateSetupHelper.CollectParticipatingCharacters(_setup, _selectedType);
        if (participants.Count == 0) return;

        BuildCollapsibleSection(parent, "loadouts", "Character Loadouts (Baggage, Gifts, Styles & Stats)", true, body =>
        {
            var defaultCardExpanded = participants.Count <= 2;
            foreach (var (girl, roleHint) in participants)
            {
                var charSetup = GetOrCreateCharacterSetup(girl);
                BuildCharacterLoadoutCard(body, girl, roleHint, charSetup, supportsBaggage, supportsInv, defaultCardExpanded);
            }
        }, $"{participants.Count} character(s)");
    }

    private PuzzleCharacterSetup GetOrCreateCharacterSetup(GirlDefinition girl)
    {
        _setup.CharacterSetups ??= new Dictionary<GirlDefinition, PuzzleCharacterSetup>();
        if (!_setup.CharacterSetups.TryGetValue(girl, out var charSetup) || charSetup == null)
        {
            charSetup = new PuzzleCharacterSetup();
            _setup.CharacterSetups[girl] = charSetup;
        }
        return charSetup;
    }

    private void BuildCharacterLoadoutCard(
        Transform parent,
        GirlDefinition girl,
        string roleHint,
        PuzzleCharacterSetup charSetup,
        bool supportsBaggage,
        bool supportsInv,
        bool defaultExpanded)
    {
        var charKey = $"char_{GameDataJsonUtility.GetId(girl)}";
        var expanded = IsSectionExpanded(charKey, defaultExpanded);

        var card = UiFactory.CreatePanel($"Loadout_{girl.girlName}", parent, UiFactory.BgRow);
        var vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 4, 4);
        vlg.spacing = 4;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Clickable collapsible character header with face icon + name
        var hdr = new GameObject("Hdr", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hdr.transform.SetParent(card.transform, false);
        hdr.AddComponent<LayoutElement>().preferredHeight = 36f;
        var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
        hHlg.spacing = 6;
        hHlg.childAlignment = TextAnchor.MiddleLeft;
        hHlg.childControlWidth = true;
        hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false;

        UiFactory.CreateText("Arrow", hdr.transform, expanded ? "v" : ">", 11, TextAnchor.MiddleCenter, new Color(0.78f, 0.87f, 1f, 1f), FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 14f;
        CustomDatePickerModal.CreateFaceIcon(hdr.transform, "Face", girl, 32f);
        UiFactory.CreateText("CharName", hdr.transform, $"{girl.girlName}  [{roleHint}]", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var hdrImg = hdr.AddComponent<Image>();
        hdrImg.color = new Color(1f, 1f, 1f, 0.01f);
        var hdrBtn = hdr.AddComponent<Button>();
        var nextExpanded = !expanded;
        hdrBtn.onClick.AddListener(() =>
        {
            _sectionExpanded[charKey] = nextExpanded;
            RebuildForm();
        });

        if (!expanded) return;

        var fileGirl = Game.Persistence?.playerFile?.GetPlayerFileGirl(girl);

        // 1. Baggage
        if (supportsBaggage)
        {
            BuildCharacterBaggageControls(card.transform, girl, fileGirl, charSetup);
        }

        // 2. Inventory Items (Date Gifts)
        if (supportsInv)
        {
            BuildCharacterInventoryControls(card.transform, girl, fileGirl, charSetup);
        }

        // 3. Outfit / Hairstyle
        BuildCharacterStyleControls(card.transform, girl, charSetup);

        // 4. Starting Stamina / Passion / Sentiment
        BuildCharacterStatsControls(card.transform, charSetup);
    }

    private void BuildCharacterBaggageControls(
        Transform parent,
        GirlDefinition girl,
        PlayerFileGirl fileGirl,
        PuzzleCharacterSetup charSetup)
    {
        var baggageItems = girl.baggageItemDefs;
        var baggageCount = baggageItems?.Count ?? 0;

        var modeLabels = new[]
        {
            "Default (Save / Difficulty Rules)",
            "None (Disabled)",
            baggageCount > 0 ? $"All Girl Baggage ({baggageCount})" : "All Girl Baggage (0)",
            "Custom / Specific Baggage & Ailments"
        };

        var row = UiFactory.CreateLabeledRow(parent, "Active Baggage:", 165f);
        row.AddComponent<LayoutElement>().preferredHeight = 26f;
        var dd = UiFactory.CreateDropdown("Dd_BaggageMode", row.transform, modeLabels, (int)charSetup.BaggageMode, idx =>
        {
            charSetup.BaggageMode = (PuzzleBaggageMode)idx;
            RebuildForm();
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (charSetup.BaggageMode != PuzzleBaggageMode.Specific) return;

        charSetup.SpecificBaggageItems ??= new List<ItemDefinition>();
        charSetup.SpecificAilments ??= new List<AilmentDefinition>();

        if (baggageCount > 0)
        {
            var learned = fileGirl?.learnedBaggage;
            for (int i = 0; i < baggageItems.Count; i++)
            {
                var item = baggageItems[i];
                if (item == null) continue;

                var isLearned = learned != null && learned.Contains(i);
                var isSelected = charSetup.SpecificBaggageItems.Contains(item);
                var bRow = EditorUiHelpers.CreateListRow(parent, $"BagItem_{i}", 28f, 6f);
                CustomDatePickerModal.CreateItemIcon(bRow.transform, "Icon", item, 26f);

                var tog = UiFactory.CreateToggle($"TogBag_{i}", bRow.transform,
                    $"[{i}] {item.itemName} {(isLearned ? "[Learned]" : "[Unlearned]")}",
                    isSelected,
                    on =>
                    {
                        if (on)
                        {
                            if (!charSetup.SpecificBaggageItems.Contains(item)) charSetup.SpecificBaggageItems.Add(item);
                        }
                        else
                        {
                            charSetup.SpecificBaggageItems.Remove(item);
                        }
                    });
                tog.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }
        else
        {
            UiFactory.CreateText("NoGirlBag", parent, "  Character has no built-in baggage items.", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
        }

        // Extra arbitrary ailments
        for (int i = 0; i < charSetup.SpecificAilments.Count; i++)
        {
            var idx = i;
            var ail = charSetup.SpecificAilments[idx];
            if (ail == null) continue;

            var aRow = EditorUiHelpers.CreateListRow(parent, $"ExtraAil_{idx}", 28f, 6f);
            CustomDatePickerModal.CreateItemIcon(aRow.transform, "Icon", ail.itemDefinition, 26f);
            var name = !string.IsNullOrWhiteSpace(ail.itemDefinition?.itemName) ? ail.itemDefinition.itemName : ail.name;
            UiFactory.CreateText("Name", aRow.transform, $"Extra Ailment: {name}", 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("RemAil", aRow.transform, "Remove", () =>
            {
                charSetup.SpecificAilments.RemoveAt(idx);
                RebuildForm();
            }, UiFactory.BgButtonDanger, 11, 68f, 24f);
        }

        var addRow = EditorUiHelpers.CreateListRow(parent, "AddExtraAilRow", 24f, 6f);
        UiFactory.CreateButton("AddExtraAil", addRow.transform, "+ Add Any Ailment...", () =>
        {
            CustomDatePickerModal.OpenAilmentPicker(transform, ail =>
            {
                if (ail != null && !charSetup.SpecificAilments.Contains(ail))
                {
                    charSetup.SpecificAilments.Add(ail);
                    RebuildForm();
                }
            });
        }, UiFactory.BgButton, 11, 155f, 24f);
    }

    private void BuildCharacterInventoryControls(
        Transform parent,
        GirlDefinition girl,
        PlayerFileGirl fileGirl,
        PuzzleCharacterSetup charSetup)
    {
        charSetup.InventoryItems ??= new List<ItemDefinition>();

        var modeRow = UiFactory.CreateLabeledRow(parent, "Inventory Items:", 165f);
        modeRow.AddComponent<LayoutElement>().preferredHeight = 26f;

        var modeLabels = new[] { "Use Saved Date Gifts", "Custom Date Gifts (4 Slots)" };
        var dd = UiFactory.CreateDropdown("Dd_InvMode", modeRow.transform, modeLabels, charSetup.OverrideInventoryItems ? 1 : 0, idx =>
        {
            var nextOverride = idx == 1;
            if (nextOverride && !charSetup.OverrideInventoryItems && charSetup.InventoryItems.Count == 0 && fileGirl != null)
            {
                CopySavedDateGiftsInto(fileGirl, charSetup.InventoryItems);
            }
            charSetup.OverrideInventoryItems = nextOverride;
            RebuildForm();
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (!charSetup.OverrideInventoryItems)
        {
            if (fileGirl != null)
            {
                var savedRow = EditorUiHelpers.CreateListRow(parent, "SavedInvPreview", 32f, 6f);
                UiFactory.CreateText("SavedLbl", savedRow.transform, "Saved Slots:", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                    .gameObject.AddComponent<LayoutElement>().preferredWidth = 165f;

                var anySaved = false;
                for (int i = 0; i < PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT; i++)
                {
                    var item = fileGirl.GetPlayerFileDateGiftSlot(i)?.itemDefinition;
                    CustomDatePickerModal.CreateItemIcon(savedRow.transform, $"SlotIcon_{i}", item, 28f);
                    if (item != null) anySaved = true;
                }

                if (!anySaved)
                {
                    UiFactory.CreateText("EmptyInv", savedRow.transform, "(Empty)", 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
                }
            }
            return;
        }

        while (charSetup.InventoryItems.Count < PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT)
        {
            charSetup.InventoryItems.Add(null);
        }

        var quickRow = EditorUiHelpers.CreateListRow(parent, "InvQuickRow", 24f, 6f);
        UiFactory.CreateButton("CopySaved", quickRow.transform, "Copy from Save", () =>
        {
            if (fileGirl != null)
            {
                CopySavedDateGiftsInto(fileGirl, charSetup.InventoryItems);
                RebuildForm();
            }
        }, UiFactory.BgButton, 11, 118f, 22f);
        UiFactory.CreateButton("ClearInv", quickRow.transform, "Clear All", () =>
        {
            charSetup.InventoryItems.Clear();
            RebuildForm();
        }, UiFactory.BgButtonDanger, 11, 82f, 22f);

        for (int i = 0; i < PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT; i++)
        {
            var slotIdx = i;
            var item = charSetup.InventoryItems[slotIdx];

            var sRow = EditorUiHelpers.CreateListRow(parent, $"InvSlot_{slotIdx}", 32f, 6f);
            UiFactory.CreateText("SlotLbl", sRow.transform, $"  Slot #{slotIdx + 1}:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 80f;

            CustomDatePickerModal.CreateItemIcon(sRow.transform, "Icon", item, 28f);

            var itemLabel = item != null
                ? $"{item.itemName} (Cost: {item.useCost})"
                : "(Empty)";
            UiFactory.CreateText("ItemName", sRow.transform, itemLabel, 12, TextAnchor.MiddleLeft, UiFactory.TextPrimary)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("PickItem", sRow.transform, "Pick...", () =>
            {
                CustomDatePickerModal.OpenItemPicker(transform, item, picked =>
                {
                    charSetup.InventoryItems[slotIdx] = picked;
                    RebuildForm();
                });
            }, UiFactory.BgButtonAccent, 11, 64f, 26f);

            if (item != null)
            {
                UiFactory.CreateButton("ClrItem", sRow.transform, "X", () =>
                {
                    charSetup.InventoryItems[slotIdx] = null;
                    RebuildForm();
                }, UiFactory.BgButtonDanger, 11, 26f, 26f);
            }
        }
    }

    private static void CopySavedDateGiftsInto(PlayerFileGirl fileGirl, List<ItemDefinition> dest)
    {
        dest.Clear();
        for (int i = 0; i < PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT; i++)
        {
            dest.Add(fileGirl.GetPlayerFileDateGiftSlot(i)?.itemDefinition);
        }
    }

    private void BuildCharacterStyleControls(Transform parent, GirlDefinition girl, PuzzleCharacterSetup charSetup)
    {
        var styleLabels = new[] { "Auto (Normal Date Rules)", "Saved Wardrobe", "Location Default", "Sex Style", "Custom Outfit / Hair" };
        var row = UiFactory.CreateLabeledRow(parent, "Outfit / Hair Style:", 165f);
        row.AddComponent<LayoutElement>().preferredHeight = 26f;
        var dd = UiFactory.CreateDropdown("Dd_StyleMode", row.transform, styleLabels, (int)charSetup.StyleMode, idx =>
        {
            charSetup.StyleMode = (PuzzleStyleMode)idx;
            RebuildForm();
        }, 26f);
        dd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (charSetup.StyleMode != PuzzleStyleMode.Custom) return;

        var gExp = girl.GetExpansion();
        var outfits = CustomDateSetupHelper.GetOutfitsForGirl(girl);
        var hairs = CustomDateSetupHelper.GetHairstylesForGirl(girl);

        var outfitChoices = new List<(RelativeId id, string label)>();
        for (int i = 0; i < outfits.Count; i++)
        {
            if (outfits[i] == null) continue;
            var oId = gExp != null && gExp.OutfitLookup.TryGetId(i, out var r) ? r : new RelativeId(-1, i);
            outfitChoices.Add((oId, $"[{oId}] {outfits[i].outfitName ?? $"Outfit #{i}"}"));
        }

        var hairChoices = new List<(RelativeId id, string label)>();
        for (int i = 0; i < hairs.Count; i++)
        {
            if (hairs[i] == null) continue;
            var hId = gExp != null && gExp.HairstyleLookup.TryGetId(i, out var r) ? r : new RelativeId(-1, i);
            hairChoices.Add((hId, $"[{hId}] {hairs[i].hairstyleName ?? $"Hair #{i}"}"));
        }

        EditorUiHelpers.BuildRelativeIdDropdown(parent, "  Custom Outfit:", charSetup.CustomOutfitId, outfitChoices, id => charSetup.CustomOutfitId = id, true, 165f);
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "  Custom Hairstyle:", charSetup.CustomHairstyleId, hairChoices, id => charSetup.CustomHairstyleId = id, true, 165f);
    }

    private static void BuildCharacterStatsControls(Transform parent, PuzzleCharacterSetup charSetup)
    {
        var row = EditorUiHelpers.CreateListRow(parent, "StatsRow", 26f, 6f);
        UiFactory.CreateText("StamLbl", row.transform, "Stamina:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 60f;
        var stamLabels = new[] { "Auto", "0", "1", "2", "3", "4", "5", "6" };
        var stamSel = charSetup.StartingStamina.HasValue ? Mathf.Clamp(charSetup.StartingStamina.Value, 0, 6) + 1 : 0;
        var stamDd = UiFactory.CreateDropdown("Dd_Stam", row.transform, stamLabels, stamSel, idx =>
        {
            charSetup.StartingStamina = idx <= 0 ? null : idx - 1;
        }, 24f);
        stamDd.gameObject.AddComponent<LayoutElement>().preferredWidth = 76f;

        UiFactory.CreateText("PasLbl", row.transform, "Passion (0-100):", 12, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 104f;
        var pasIn = UiFactory.CreateInputField("In_Pas", row.transform, charSetup.InitialPassion.ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                charSetup.InitialPassion = Mathf.Clamp(parsed, 0, 100);
            }
        }, false, 24f);
        pasIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateText("SenLbl", row.transform, "Sentiment (0-40):", 12, TextAnchor.MiddleRight, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 112f;
        var senIn = UiFactory.CreateInputField("In_Sen", row.transform, charSetup.InitialSentiment.ToString(CultureInfo.InvariantCulture), s =>
        {
            if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                charSetup.InitialSentiment = Mathf.Clamp(parsed, 0, 40);
            }
        }, false, 24f);
        senIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void BuildCutscenesSection(Transform parent)
    {
        var slots = CustomDateSetupHelper.GetCutsceneSlotsForType(_selectedType?.Id ?? PuzzleStateId.Normal);
        var overrideCount = slots.Count(s => _setup.HasCutsceneOverride(s));
        var summary = overrideCount > 0 ? $"{overrideCount} overridden" : "All Default";

        BuildCollapsibleSection(parent, "cutscenes", "Cutscenes", false, body =>
        {
            var toolsRow = EditorUiHelpers.CreateListRow(body, "CutsceneTools", 24f, 6f);
            UiFactory.CreateText("CutsceneHint", toolsRow.transform,
                "Configure any date cutscene slot (Default = game/pair automatic, Disabled = skip, or pick any cutscene).",
                11, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UiFactory.CreateButton("ResetCutscenes", toolsRow.transform, "Reset All to Default", () =>
            {
                _setup.CutsceneOverrides?.Clear();
                _setup.DisabledCutscenes?.Clear();
                _setup.PlayIntroCutscene = true;
                RebuildForm();
            }, UiFactory.BgButton, 11, 140f, 22f);

            foreach (var slot in slots)
            {
                var capturedSlot = slot;
                var isDisabled = (slot == PuzzleCutsceneSlot.Intro && !_setup.PlayIntroCutscene)
                    || (_setup.DisabledCutscenes != null && _setup.DisabledCutscenes.Contains(slot));
                CutsceneDefinition custom = null;
                _setup.CutsceneOverrides?.TryGetValue(slot, out custom);

                var row = EditorUiHelpers.CreateListRow(body, $"Cutscene_{slot}", 26f, 6f);
                UiFactory.CreateText("Lbl", row.transform, CustomDateSetupHelper.GetCutsceneSlotLabel(slot) + ":", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                    .gameObject.AddComponent<LayoutElement>().preferredWidth = 175f;

                string valueText;
                Color valueColor;
                if (isDisabled)
                {
                    valueText = "Disabled (None)";
                    valueColor = new Color(0.95f, 0.55f, 0.55f, 1f);
                }
                else if (custom != null)
                {
                    var id = GameDataJsonUtility.GetId(custom);
                    valueText = $"[{id}] {custom.name}";
                    valueColor = UiFactory.TextPrimary;
                }
                else
                {
                    valueText = "(Default)";
                    valueColor = UiFactory.TextMuted;
                }

                UiFactory.CreateText("Val", row.transform, valueText, 12, TextAnchor.MiddleLeft, valueColor)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("PickCs", row.transform, "Pick...", () =>
                {
                    CustomDatePickerModal.OpenCutscenePicker(
                        transform,
                        CustomDateSetupHelper.GetCutsceneSlotLabel(capturedSlot),
                        custom,
                        isDisabled,
                        (picked, disable) =>
                        {
                            if (disable)
                            {
                                _setup.DisableCutscene(capturedSlot);
                            }
                            else if (picked != null)
                            {
                                _setup.SetCutsceneOverride(capturedSlot, picked);
                            }
                            else
                            {
                                _setup.ClearCutsceneOverride(capturedSlot);
                            }
                            RebuildForm();
                        });
                }, UiFactory.BgButtonAccent, 11, 64f, 22f);

                if (isDisabled || custom != null)
                {
                    UiFactory.CreateButton("ClrCs", row.transform, "Def", () =>
                    {
                        _setup.ClearCutsceneOverride(capturedSlot);
                        RebuildForm();
                    }, UiFactory.BgButton, 11, 38f, 22f);
                }
            }
        }, summary);
    }

    private void BuildRulesAndOverridesSection(Transform parent)
    {
        BuildCollapsibleSection(parent, "rules", "Date Rules & Overrides", true, body =>
        {
            var saveDiff = Game.Persistence?.playerFile?.settingDifficulty ?? SettingDifficulty.NORMAL;
            var diffLabels = new[] { $"Keep Current ({saveDiff})", "Easy", "Normal", "Hard" };
            var diffIdx = _setup.DifficultyOverride.HasValue ? (int)_setup.DifficultyOverride.Value + 1 : 0;
            var diffRow = UiFactory.CreateLabeledRow(body, "Difficulty:", 175f);
            diffRow.AddComponent<LayoutElement>().preferredHeight = 26f;
            var diffDd = UiFactory.CreateDropdown("Dd_Difficulty", diffRow.transform, diffLabels, diffIdx, idx =>
            {
                _setup.DifficultyOverride = idx <= 0 ? null : (SettingDifficulty)(idx - 1);
                UpdateStatusText();
            }, 26f);
            diffDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var focusLabels = new[] { "Auto (Default Rules)", "Lock Left Character", "Lock Right Character" };
            var focusIdx = _setup.LockedAltGirlFocus switch
            {
                false => 1,
                true => 2,
                _ => 0
            };
            var focusRow = UiFactory.CreateLabeledRow(body, "Focus Lock:", 175f);
            focusRow.AddComponent<LayoutElement>().preferredHeight = 26f;
            var focusDd = UiFactory.CreateDropdown("Dd_FocusLock", focusRow.transform, focusLabels, focusIdx, idx =>
            {
                _setup.LockedAltGirlFocus = idx switch
                {
                    1 => false,
                    2 => true,
                    _ => null
                };
            }, 26f);
            focusDd.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            BuildNullableIntField(body, "Starting Moves:", _setup.StartingMovesOverride, "Auto (by difficulty/type)", v =>
            {
                _setup.StartingMovesOverride = v.HasValue ? Mathf.Max(1, v.Value) : null;
            });

            BuildNullableIntField(body, "Affection Goal:", _setup.AffectionGoalOverride, "Auto (by progression/type)", v =>
            {
                _setup.AffectionGoalOverride = v.HasValue ? Mathf.Max(1, v.Value) : null;
            });

            BuildGridSizeControls(body);

            EditorUiHelpers.BuildToggleField(body, "Force Sex Date (Enable Bonus Round After Round 1)", _setup.ForceSexDate, v => _setup.ForceSexDate = v);
            EditorUiHelpers.BuildToggleField(body, "Start Directly in Bonus Round", _setup.ForceBonusRound, v => _setup.ForceBonusRound = v);
            EditorUiHelpers.BuildToggleField(body, "Sandbox Mode (Do Not Modify Save Progress / Rewards)", _setup.SandboxMode, v =>
            {
                _setup.SandboxMode = v;
                UpdateStatusText();
            });

            EditorUiHelpers.BuildToggleField(body, "Return to Hub After Date", _returnToOriginSim, v =>
            {
                _returnToOriginSim = v;
                CustomDateSession.ReturnToOriginSim = v;
            });
        });
    }

    private void BuildGridSizeControls(Transform parent)
    {
        var defaultCols = ModInterface.State?.EffectivePuzzleGridCols ?? PuzzleManager.GRID_COLS;
        var defaultRows = ModInterface.State?.EffectivePuzzleGridRows ?? PuzzleManager.GRID_ROWS;

        if (_selectedType?.SupportsGridSize == false)
        {
            var forcedRow = UiFactory.CreateLabeledRow(parent, "Puzzle Grid Size:", 175f);
            forcedRow.AddComponent<LayoutElement>().preferredHeight = 24f;
            UiFactory.CreateText("ForcedGrid", forcedRow.transform,
                $"Default ({PuzzleManager.GRID_COLS} x {PuzzleManager.GRID_ROWS} — forced by Tutorial)",
                12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return;
        }

        var row = EditorUiHelpers.CreateListRow(parent, "GridSizeRow", 26f, 6f);
        UiFactory.CreateText("GridLbl", row.transform, "Puzzle Grid Size:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 175f;

        UiFactory.CreateText("ColsLbl", row.transform, "Cols:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;

        var colsIn = UiFactory.CreateInputField(
            "In_GridCols",
            row.transform,
            _setup.GridColsOverride.HasValue ? _setup.GridColsOverride.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
            s =>
            {
                if (string.IsNullOrWhiteSpace(s))
                {
                    _setup.GridColsOverride = null;
                }
                else if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                {
                    _setup.GridColsOverride = Mathf.Clamp(parsed, 3, 20);
                }
                RebuildPreviewBanner();
            },
            false,
            24f,
            defaultCols.ToString(CultureInfo.InvariantCulture));
        colsIn.gameObject.AddComponent<LayoutElement>().preferredWidth = 54f;

        UiFactory.CreateText("XSep", row.transform, "x", 12, TextAnchor.MiddleCenter, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 12f;

        UiFactory.CreateText("RowsLbl", row.transform, "Rows:", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 38f;

        var rowsIn = UiFactory.CreateInputField(
            "In_GridRows",
            row.transform,
            _setup.GridRowsOverride.HasValue ? _setup.GridRowsOverride.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
            s =>
            {
                if (string.IsNullOrWhiteSpace(s))
                {
                    _setup.GridRowsOverride = null;
                }
                else if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                {
                    _setup.GridRowsOverride = Mathf.Clamp(parsed, 3, 20);
                }
                RebuildPreviewBanner();
            },
            false,
            24f,
            defaultRows.ToString(CultureInfo.InvariantCulture));
        rowsIn.gameObject.AddComponent<LayoutElement>().preferredWidth = 54f;

        void AddPreset(string label, int? cols, int? rows)
        {
            UiFactory.CreateButton($"Preset_{label}", row.transform, label, () =>
            {
                _setup.GridColsOverride = cols;
                _setup.GridRowsOverride = rows;
                RebuildForm();
            }, _setup.GridColsOverride == cols && _setup.GridRowsOverride == rows ? UiFactory.BgButtonAccent : UiFactory.BgButton, 11, 52f, 22f);
        }

        AddPreset("Auto", null, null);
        AddPreset("7x5", 7, 5);
        AddPreset("9x7", 9, 7);
        AddPreset("11x8", 11, 8);
        AddPreset("13x9", 13, 9);

        var sp = new GameObject("Sp", typeof(RectTransform));
        sp.transform.SetParent(row.transform, false);
        sp.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static void BuildNullableIntField(Transform parent, string label, int? value, string placeholder, Action<int?> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, 175f);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 26f;
        le.preferredHeight = 26f;
        le.flexibleHeight = 0f;

        var initialText = value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        var input = UiFactory.CreateInputField($"OptInt_{label}", row.transform, initialText, s =>
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                onChanged(null);
                return;
            }

            if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                onChanged(parsed);
            }
        }, false, 26f, placeholder);
        input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void UpdateStatusText()
    {
        if (_statusLabel == null) return;
        if (!CustomDateSetupHelper.TryValidate(_setup, _selectedType, out var error))
        {
            _statusLabel.color = new Color(0.95f, 0.45f, 0.45f, 1f);
            _statusLabel.text = error;
            return;
        }

        var modeTag = _setup.SandboxMode ? "Sandbox" : "Progression";
        _statusLabel.color = UiFactory.TextMuted;
        _statusLabel.text = $"Ready: {_selectedType?.Name ?? "Custom Date"} @ {_setup.Location?.locationName} ({modeTag})";
    }

    private void OnStartClicked()
    {
        if (!CustomDateSetupHelper.TryValidate(_setup, _selectedType, out var error))
        {
            UpdateStatusText();
            ModInterface.Log.Warning($"DataLoader CustomDate: Cannot start date - {error}");
            return;
        }

        if (Game.Session?.Location == null || Game.Session.Location.isLocked)
        {
            if (_statusLabel != null)
            {
                _statusLabel.color = new Color(0.95f, 0.45f, 0.45f, 1f);
                _statusLabel.text = "Location is currently locked/transitioning.";
            }
            return;
        }

        var launchSetup = _setup.Clone();
        launchSetup.PuzzleTypeId = _selectedType?.Id ?? CustomDateSession.CustomDatePuzzleStateId;
        if (launchSetup.PuzzleTypeId == PuzzleStateId.Tutorial)
        {
            launchSetup.Pair = null;
            launchSetup.SidesFlipped = false;
            launchSetup.LeftGirl = ModInterface.GameData?.GetGirl(GirlId.Lola);
            launchSetup.RightGirl = ModInterface.GameData?.GetGirl(GirlId.Kyu);
            launchSetup.GridColsOverride = null;
            launchSetup.GridRowsOverride = null;
        }
        else if (_selectedType?.SupportsGridSize == false)
        {
            launchSetup.GridColsOverride = null;
            launchSetup.GridRowsOverride = null;
        }
        if (_returnToOriginSim)
        {
            launchSetup.ReturnLocation = Game.Session.Location.currentLocation;
            launchSetup.ReturnGirlPair = Game.Session.Location.currentGirlPair;
            launchSetup.ReturnSidesFlipped = Game.Session.Location.currentSidesFlipped;
            launchSetup.ReturnStatePayload = ModInterface.GameState?.CurrentState?.GeneratePayload();
        }
        else
        {
            launchSetup.ReturnLocation = null;
            launchSetup.ReturnGirlPair = null;
            launchSetup.ReturnSidesFlipped = false;
            launchSetup.ReturnStatePayload = null;
        }

        CustomDateSession.LastSetup = _setup.Clone();

        var allPairs = Game.Data?.GirlPairs?.GetAll();
        CustomDateSetupHelper.ResolveDepartTarget(launchSetup, _selectedType, allPairs, out var departPair, out var departSidesFlipped);

        DestroyOverlayOnly();

        launchSetup.ApplyTemporaryOverrides(Game.Persistence?.playerFile, departPair);

        if (_hubContext != null)
        {
            _hubContext.Depart(
                new GameStatePuzzle.Payload(launchSetup.PuzzleTypeId, launchSetup),
                launchSetup.Location,
                departPair,
                departSidesFlipped);
            return;
        }

        if (ModInterface.GameState.CurrentState is GameStateLocation locState)
        {
            locState.QueueTransition(new GameStatePuzzle.Payload(launchSetup.PuzzleTypeId, launchSetup));
        }

        Game.Session.Location.Depart(launchSetup.Location, departPair, departSidesFlipped);
    }

    private void DestroyOverlayOnly()
    {
        RestoreCanvasLocks();
        Destroy(gameObject);
    }

    private void Close()
    {
        var hubCtx = _hubContext;
        _hubContext = null;
        DestroyOverlayOnly();
        hubCtx?.ReturnToHub();
    }

    private static string FormatRequirementShort(PuzzleTypeDescriptor descriptor)
    {
        if (descriptor == null) return "2 Characters";
        return descriptor.InputRequirement switch
        {
            PuzzleInputRequirement.None => "No Inputs",
            PuzzleInputRequirement.SingleGirl => "1 Character",
            PuzzleInputRequirement.Pair => "Any 2 Characters",
            PuzzleInputRequirement.TwoGirls => "Any 2 Characters",
            PuzzleInputRequirement.ManyPairs => descriptor.MinPairs > 1 ? $"Many Matchups (Min {descriptor.MinPairs})" : "Many Matchups",
            PuzzleInputRequirement.GirlPool => descriptor.MinGirls > 2 ? $"Character Pool (Min {descriptor.MinGirls})" : "Character Pool (Min 2)",
            _ => descriptor.InputRequirement.ToString()
        };
    }

    private static string FormatLocationOption(LocationDefinition loc)
    {
        if (loc == null) return "(None)";
        var name = string.IsNullOrWhiteSpace(loc.locationName) ? loc.name : loc.locationName;
        return CustomDateSetupHelper.IsDateLocation(loc) ? name : $"{name} (Non-Date)";
    }
}
