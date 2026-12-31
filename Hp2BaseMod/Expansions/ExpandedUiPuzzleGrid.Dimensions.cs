using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod;

public partial class ExpandedUiPuzzleGrid
{
    private static readonly MethodInfo M_ON_SLOT_UNSETTLED = AccessTools.Method(typeof(UiPuzzleGrid), "OnSlotUnsettled");
    private static readonly MethodInfo M_ON_SLOT_SETTLED = AccessTools.Method(typeof(UiPuzzleGrid), "OnSlotSettled");
    private static readonly MethodInfo M_ON_TOKEN_DOWN = AccessTools.Method(typeof(UiPuzzleGrid), "OnTokenDown");
    private static readonly MethodInfo M_ON_SLOT_ENTER = AccessTools.Method(typeof(UiPuzzleGrid), "OnSlotEnter");
    private static readonly MethodInfo M_ON_SLOT_EXIT = AccessTools.Method(typeof(UiPuzzleGrid), "OnSlotExit");
    private static readonly MethodInfo M_ON_RESOURCE_CHANGED = AccessTools.Method(typeof(UiPuzzleGrid), "OnResourceChanged");
    private static readonly MethodInfo M_ON_GIRL_FOCUS_CHANGED = AccessTools.Method(typeof(UiPuzzleGrid), "OnGirlFocusChanged");
    private static readonly MethodInfo M_ON_FOCUS_BUTTON_PRESSED = AccessTools.Method(typeof(UiPuzzleGrid), "OnFocusButtonPressed");

    private sealed class CapturedImageState
    {
        public Image Image;
        public Vector2 OriginalSize;
        public Vector2 OriginalOffset;
        public Sprite OriginalSprite;
        public Image.Type OriginalType;
        public Color OriginalColor;
        public bool OriginalUseSpriteMesh;
        public bool HadMask;
        public bool OriginalShowMaskGraphic;
    }

    private sealed class CapturedRectMaskState
    {
        public RectTransform RectTransform;
        public Vector2 OriginalSize;
        public Vector2 OriginalOffset;
    }

    /// <summary>
    /// Current number of columns in this puzzle grid.
    /// </summary>
    public int Cols => _layout?.Cols ?? PuzzleManager.GRID_COLS;

    /// <summary>
    /// Current number of rows in this puzzle grid.
    /// </summary>
    public int Rows => _layout?.Rows ?? PuzzleManager.GRID_ROWS;

    /// <summary>
    /// Current uniform visual scale applied to tokens and slots (at most 1.0).
    /// </summary>
    public float TokenScale => _layout?.TokenScale ?? 1f;

    /// <summary>
    /// Scaled horizontal distance between adjacent slot centers.
    /// </summary>
    public float SlotStepX => _layout?.SlotStepX ?? PuzzleManager.GRID_SLOT_SIZE;

    /// <summary>
    /// Scaled vertical distance between adjacent slot centers.
    /// </summary>
    public float SlotStepY => _layout?.SlotStepY ?? PuzzleManager.GRID_SLOT_SIZE;

    /// <summary>
    /// Scaled slot rect size.
    /// </summary>
    public Vector2 SlotSize => _layout?.SlotSize ?? new Vector2(PuzzleManager.GRID_SLOT_SIZE, PuzzleManager.GRID_SLOT_SIZE);

    /// <summary>
    /// Current computed layout metrics for this puzzle grid.
    /// </summary>
    public PuzzleGridLayout Layout => _layout;

    private bool _layoutCaptured;
    private int _baseCols;
    private int _baseRows;
    private float _baseStepX;
    private float _baseStepY;
    private Vector2 _baseSlotSize;
    private Vector2 _baseGridCenter;
    private Vector3 _baseTokenScale = Vector3.one;
    private float _baseSpawnerGap;

    private int _lastAppliedStateCols;
    private int _lastAppliedStateRows;
    private bool _needsRefillOnNewRound;
    private PuzzleGridLayout _layout;

    private UiPuzzleSlot _slotTemplate;
    private RectTransform _slotParent;
    private RectTransform _spawnerTemplate;
    private RectTransform _spawnerParent;

    private CapturedImageState _gridBackground;
    private CapturedImageState _gridForeground;
    private CapturedImageState _blurMaskState;
    private Transform _origBlurParent;
    private readonly List<CapturedImageState> _gridMasks = new List<CapturedImageState>();
    private readonly List<CapturedRectMaskState> _gridRectMasks = new List<CapturedRectMaskState>();
    private Image _gridCellsImage;
    private Image _gridBlurMaskImage;
    private Image _gridBgTileMaskImage;
    private Image _gridBgTilesImage;
    private Image _gridFgStripesMaskImage;
    private Image _gridFgStripesImage;

    private Sprite _baseGuideHorSprite;
    private Image.Type _baseGuideHorType;
    private bool _baseGuideHorUseSpriteMesh;
    private float _baseGuideHorPadX;
    private float _baseGuideHorThickness;
    private float _baseGuideHorOffsetX;

    private Sprite _baseGuideVerSprite;
    private Image.Type _baseGuideVerType;
    private bool _baseGuideVerUseSpriteMesh;
    private float _baseGuideVerThickness;
    private float _baseGuideVerPadY;
    private float _baseGuideVerOffsetY;

    private float _baseGiftLeftX;
    private float _baseGiftRightX;
    private Vector3 _baseGiftLeftLocalPos;
    private Vector3 _baseGiftRightLocalPos;
    private bool _giftLeftOnRightSide;
    private bool _giftRightOnRightSide;
    private bool _hasGiftLeft;
    private bool _hasGiftRight;
    private readonly List<(RectTransform Rt, Vector3 BaseLocalPos)> _extraGiftLeftSlots = new List<(RectTransform, Vector3)>();
    private readonly List<(RectTransform Rt, Vector3 BaseLocalPos)> _extraGiftRightSlots = new List<(RectTransform, Vector3)>();

    private UiPuzzleSlot.UiPuzzleSlotDelegate _onSlotUnsettled;
    private UiPuzzleSlot.UiPuzzleSlotDelegate _onSlotSettled;
    private UiPuzzleSlot.UiPuzzleSlotDelegate _onTokenDown;
    private UiPuzzleSlot.UiPuzzleSlotDelegate _onSlotEnter;
    private UiPuzzleSlot.UiPuzzleSlotDelegate _onSlotExit;

    /// <summary>
    /// Updates the puzzle grid dimensions and rescales tokens, slots, spawners, guides, and grid visuals to fit.
    /// Can only be called when the grid is inactive (outside an active move/round).
    /// </summary>
    public void SetDimensions(int cols, int rows)
    {
        if (!_layoutCaptured)
        {
            ModInterface.Log.Warning($"{nameof(ExpandedUiPuzzleGrid)}.{nameof(SetDimensions)} called before Start; updating {nameof(ModState)} defaults instead.");
            ModInterface.State.PuzzleGridCols = Math.Max(1, cols);
            ModInterface.State.PuzzleGridRows = Math.Max(1, rows);
            return;
        }

        if (_state != PuzzleGameState.INACTIVE || (Game.Session?.Puzzle != null && Game.Session.Puzzle.isPuzzleActive))
        {
            ModInterface.Log.Warning($"Ignored {nameof(SetDimensions)}({cols}, {rows}) while puzzle is active.");
            return;
        }

        ApplyDimensionsInternal(cols, rows);
    }

    /// <summary>
    /// Resets the grid dimensions to <see cref="ModState.EffectivePuzzleGridCols"/> and <see cref="ModState.EffectivePuzzleGridRows"/>.
    /// </summary>
    public void ResetToBaseDimensions()
    {
        var cols = ModInterface.State.EffectivePuzzleGridCols;
        var rows = ModInterface.State.EffectivePuzzleGridRows;
        SetDimensions(cols, rows);
        _lastAppliedStateCols = cols;
        _lastAppliedStateRows = rows;
    }

    /// <summary>
    /// Re-applies <see cref="ModState.PuzzleGridVisuals"/> and current layout sizing to all puzzle grid UI elements.
    /// </summary>
    public void RefreshVisuals()
    {
        if (!_layoutCaptured || _layout == null) return;

        var visuals = ModInterface.State.PuzzleGridVisuals;
        var canvas = _core.GetComponentInParent<Canvas>();
        var refPpu = canvas != null && canvas.referencePixelsPerUnit > 0f ? canvas.referencePixelsPerUnit : 100f;
        var ppuMultiplier = _layout.GetPixelsPerUnitMultiplier();

        if (_core.backgroundBlur != null)
        {
            ApplyBlurMaskVisuals(visuals, ppuMultiplier, refPpu);
        }

        if (_gridBackground != null)
        {
            ApplyBackgroundVisuals(visuals, ppuMultiplier, refPpu);
        }

        if (_gridForeground != null)
        {
            ApplyForegroundVisuals(visuals, ppuMultiplier, refPpu);
        }

        foreach (var maskState in _gridMasks)
        {
            ApplyGridImage(maskState, visuals.Mask ?? visuals.Background, ppuMultiplier, refPpu);
            if (maskState.HadMask && !maskState.OriginalShowMaskGraphic && maskState.Image != null)
            {
                EnsureMaskComponent(maskState.Image.gameObject, enabled: true, showMaskGraphic: false);
            }
        }

        foreach (var rectMask in _gridRectMasks)
        {
            var basePadding = rectMask.OriginalSize - new Vector2(_layout.BaseGridWidth, _layout.BaseGridHeight);
            SetRectSize(rectMask.RectTransform, _layout.GetGridImageSize(basePadding));
            SetLocalCenterInCore(rectMask.RectTransform, _layout.GridCenter + rectMask.OriginalOffset * _layout.TokenScale);
        }

        ApplyCellsOverlay(visuals.Cells, ppuMultiplier);
        ApplyGuideVisuals(visuals, ppuMultiplier);
        ApplySidePanelPositions(visuals, refPpu);
    }

    private bool Start_Prefix()
    {
        _status = Game.Session.Puzzle.puzzleStatus;
        _dollLeft = Game.Session.gameCanvas.dollLeft;
        _dollRight = Game.Session.gameCanvas.dollRight;
        _warningTooltip = Game.Manager.Ui.GetTooltip<UiTooltipSimple>(TooltipType.SIMPLE);

        CreateEventDelegates();
        CaptureBaseLayout();

        var targetCols = ModInterface.State.EffectivePuzzleGridCols;
        var targetRows = ModInterface.State.EffectivePuzzleGridRows;
        _lastAppliedStateCols = targetCols;
        _lastAppliedStateRows = targetRows;

        ApplyDimensionsInternal(targetCols, targetRows);

        _status.ResourceChangedEvent += (PuzzleStatus.PuzzleStatusDelegate)Delegate.CreateDelegate(
            typeof(PuzzleStatus.PuzzleStatusDelegate),
            _core,
            M_ON_RESOURCE_CHANGED);
        _status.GirlFocusChangedEvent += (PuzzleStatus.PuzzleStatusDelegate)Delegate.CreateDelegate(
            typeof(PuzzleStatus.PuzzleStatusDelegate),
            _core,
            M_ON_GIRL_FOCUS_CHANGED);

        var focusHandler = (ButtonBehavior.ButtonDelegate)Delegate.CreateDelegate(
            typeof(ButtonBehavior.ButtonDelegate),
            _core,
            M_ON_FOCUS_BUTTON_PRESSED);
        _dollLeft.focusButton.ButtonPressedEvent += focusHandler;
        _dollRight.focusButton.ButtonPressedEvent += focusHandler;

        _core.rectTransform.localScale = Vector3.one * 0.8f;
        _core.canvasGroup.alpha = 0f;

        return false;
    }

    internal void SyncDimensionsToState(bool allowWhilePuzzleActive = false, bool refreshVisualsIfUnchanged = true)
    {
        if (!_layoutCaptured) return;

        var stateCols = ModInterface.State.EffectivePuzzleGridCols;
        var stateRows = ModInterface.State.EffectivePuzzleGridRows;
        if (stateCols != _lastAppliedStateCols || stateRows != _lastAppliedStateRows)
        {
            if (_state == PuzzleGameState.INACTIVE
                && (allowWhilePuzzleActive || !(Game.Session?.Puzzle != null && Game.Session.Puzzle.isPuzzleActive)))
            {
                _lastAppliedStateCols = stateCols;
                _lastAppliedStateRows = stateRows;
                ApplyDimensionsInternal(stateCols, stateRows);
                return;
            }
        }

        if (refreshVisualsIfUnchanged)
        {
            RefreshVisuals();
        }
    }

    /// <summary>
    /// Synchronizes grid dimensions between rounds while the grid is inactive and hidden,
    /// clearing stale tokens so the upcoming round refills cleanly at the new dimensions.
    /// </summary>
    public void SyncDimensionsBetweenRounds()
    {
        if (!_layoutCaptured || _state != PuzzleGameState.INACTIVE) return;

        var stateCols = ModInterface.State.EffectivePuzzleGridCols;
        var stateRows = ModInterface.State.EffectivePuzzleGridRows;
        if (stateCols == _lastAppliedStateCols && stateRows == _lastAppliedStateRows)
        {
            RefreshVisuals();
            return;
        }

        ClearTokensForResize();
        _lastAppliedStateCols = stateCols;
        _lastAppliedStateRows = stateRows;
        ApplyDimensionsInternal(stateCols, stateRows);
        _scaledWeightStatus = null;
        ScaleBagWeightsForGridSize();
    }

    private void ClearTokensForResize()
    {
        var slots = _core.puzzleSlots;
        if (slots != null)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                slots[i]?.GetExpansion().ClearTokenForResize();
            }
        }

        if (_core.tokenContainer != null)
        {
            for (var i = _core.tokenContainer.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(_core.tokenContainer.GetChild(i).gameObject);
            }
        }

        _core.preloadedTokens?.Clear();
        _needsRefillOnNewRound = true;
    }

    private void PostStartNewRound()
    {
        if (!_needsRefillOnNewRound || _slotRows == null || _core.puzzleSpawners == null)
        {
            return;
        }

        _needsRefillOnNewRound = false;
        _newTokenCount = 0;
        _initialRoundSettleComplete = false;

        var cols = _core.puzzleSpawners.Length;
        for (var row = _slotRows.Count - 1; row >= 0; row--)
        {
            var indices = ListUtils.GetIndexList(cols, 0);
            while (indices.Count > 0)
            {
                var pick = UnityEngine.Random.Range(0, indices.Count);
                CreateToken_Prefix(indices[pick], true);
                indices.RemoveAt(pick);
            }
        }
    }

    private void PreStartPuzzle()
    {
        SyncDimensionsToState(allowWhilePuzzleActive: true);
        ScaleBagWeightsForGridSize();
    }

    private void CreateEventDelegates()
    {
        _onSlotUnsettled = (UiPuzzleSlot.UiPuzzleSlotDelegate)Delegate.CreateDelegate(
            typeof(UiPuzzleSlot.UiPuzzleSlotDelegate),
            _core,
            M_ON_SLOT_UNSETTLED);
        _onSlotSettled = (UiPuzzleSlot.UiPuzzleSlotDelegate)Delegate.CreateDelegate(
            typeof(UiPuzzleSlot.UiPuzzleSlotDelegate),
            _core,
            M_ON_SLOT_SETTLED);
        _onTokenDown = (UiPuzzleSlot.UiPuzzleSlotDelegate)Delegate.CreateDelegate(
            typeof(UiPuzzleSlot.UiPuzzleSlotDelegate),
            _core,
            M_ON_TOKEN_DOWN);
        _onSlotEnter = (UiPuzzleSlot.UiPuzzleSlotDelegate)Delegate.CreateDelegate(
            typeof(UiPuzzleSlot.UiPuzzleSlotDelegate),
            _core,
            M_ON_SLOT_ENTER);
        _onSlotExit = (UiPuzzleSlot.UiPuzzleSlotDelegate)Delegate.CreateDelegate(
            typeof(UiPuzzleSlot.UiPuzzleSlotDelegate),
            _core,
            M_ON_SLOT_EXIT);
    }

    private void CaptureBaseLayout()
    {
        if (_layoutCaptured) return;
        _layoutCaptured = true;

        _baseCols = _core.puzzleSpawners != null && _core.puzzleSpawners.Length > 0
            ? _core.puzzleSpawners.Length
            : PuzzleManager.GRID_COLS;
        _baseRows = _core.puzzleSlots != null && _baseCols > 0
            ? Math.Max(1, _core.puzzleSlots.Count / _baseCols)
            : PuzzleManager.GRID_ROWS;

        if (_core.puzzleSlots != null && _core.puzzleSlots.Count > 0)
        {
            var firstSlot = _core.puzzleSlots[0];
            var lastSlot = _core.puzzleSlots[_core.puzzleSlots.Count - 1];
            _slotParent = firstSlot.rectTransform.parent as RectTransform;
            _baseSlotSize = firstSlot.rectTransform.sizeDelta;
            var firstSlotCenter = GetCenterInCore(firstSlot.rectTransform);
            var lastSlotCenter = GetCenterInCore(lastSlot.rectTransform);
            _baseStepX = _baseCols > 1
                ? Mathf.Abs(lastSlotCenter.x - firstSlotCenter.x) / (_baseCols - 1)
                : PuzzleManager.GRID_SLOT_SIZE;
            _baseStepY = _baseRows > 1
                ? Mathf.Abs(firstSlotCenter.y - lastSlotCenter.y) / (_baseRows - 1)
                : PuzzleManager.GRID_SLOT_SIZE;
            _baseGridCenter = (firstSlotCenter + lastSlotCenter) * 0.5f;

            _slotTemplate = UnityEngine.Object.Instantiate(firstSlot, _slotParent, false);
            _slotTemplate.gameObject.name = "Hp2BaseMod_SlotTemplate";
            _slotTemplate.gameObject.SetActive(false);
        }
        else
        {
            _baseSlotSize = new Vector2(PuzzleManager.GRID_SLOT_SIZE, PuzzleManager.GRID_SLOT_SIZE);
            _baseStepX = PuzzleManager.GRID_SLOT_SIZE;
            _baseStepY = PuzzleManager.GRID_SLOT_SIZE;
            _baseGridCenter = Vector2.zero;
        }

        _baseTokenScale = _core.tokenPrefab != null
            ? _core.tokenPrefab.rectTransform.localScale
            : Vector3.one;

        var baseGridWidth = _baseCols * _baseStepX;
        var baseGridHeight = _baseRows * _baseStepY;

        if (_core.puzzleSpawners != null && _core.puzzleSpawners.Length > 0 && _core.puzzleSpawners[0] != null)
        {
            var firstSpawner = _core.puzzleSpawners[0];
            _spawnerParent = firstSpawner.parent as RectTransform;
            var firstSpawnerCenter = GetCenterInCore(firstSpawner);
            _baseSpawnerGap = firstSpawnerCenter.y - (_baseGridCenter.y + baseGridHeight * 0.5f);

            _spawnerTemplate = UnityEngine.Object.Instantiate(firstSpawner, _spawnerParent, false);
            _spawnerTemplate.gameObject.name = "Hp2BaseMod_SpawnerTemplate";
            _spawnerTemplate.gameObject.SetActive(false);
        }
        else
        {
            _baseSpawnerGap = PuzzleManager.GRID_SLOT_SIZE * 0.5f;
        }

        CaptureVisualComponents(baseGridWidth, baseGridHeight);
        CaptureGuideComponents(baseGridWidth, baseGridHeight);
        CaptureSidePanels();
    }

    private void CaptureVisualComponents(float baseGridWidth, float baseGridHeight)
    {
        var excludedRoots = new List<Transform>();
        if (_core.ailmentsContainer != null) excludedRoots.Add(_core.ailmentsContainer.transform);
        if (_core.dateGiftsContainer != null) excludedRoots.Add(_core.dateGiftsContainer.transform);
        if (_core.backgroundBlur != null) excludedRoots.Add(_core.backgroundBlur.transform);
        if (_core.guideContainer != null) excludedRoots.Add(_core.guideContainer.transform);
        if (_core.tokenContainer != null) excludedRoots.Add(_core.tokenContainer);
        if (_core.puzzleSlots != null)
        {
            foreach (var slot in _core.puzzleSlots)
            {
                if (slot != null) excludedRoots.Add(slot.transform);
            }
        }

        static bool IsUnderAny(Transform target, List<Transform> roots)
        {
            for (var i = 0; i < roots.Count; i++)
            {
                if (target.IsChildOf(roots[i])) return true;
            }
            return false;
        }

        var images = _core.GetComponentsInChildren<Image>(true);
        var bgFallbackCandidates = new List<Image>();
        var fgFallbackCandidates = new List<Image>();

        foreach (var image in images)
        {
            if (image == null || image.transform == _core.transform || IsUnderAny(image.transform, excludedRoots))
            {
                continue;
            }

            var spriteName = image.sprite != null ? image.sprite.name : string.Empty;
            var objName = image.gameObject.name ?? string.Empty;
            var mask = image.GetComponent<Mask>();
            var isHiddenMask = mask != null && !mask.showMaskGraphic;

            if (!isHiddenMask && string.Equals(spriteName, "ui_puzzle_grid_background", StringComparison.OrdinalIgnoreCase))
            {
                if (_gridBackground == null)
                {
                    _gridBackground = CaptureImageState(image);
                }
                else if (_gridBackground.HadMask && mask == null)
                {
                    _gridMasks.Add(_gridBackground);
                    _gridBackground = CaptureImageState(image);
                }
                else if (mask != null)
                {
                    _gridMasks.Add(CaptureImageState(image));
                }
            }
            else if (!isHiddenMask && string.Equals(spriteName, "ui_puzzle_grid_foreground", StringComparison.OrdinalIgnoreCase))
            {
                if (_gridForeground == null)
                {
                    _gridForeground = CaptureImageState(image);
                }
                else if (_gridForeground.HadMask && mask == null)
                {
                    _gridMasks.Add(_gridForeground);
                    _gridForeground = CaptureImageState(image);
                }
                else if (mask != null)
                {
                    _gridMasks.Add(CaptureImageState(image));
                }
            }
            else if (mask != null)
            {
                _gridMasks.Add(CaptureImageState(image));
            }
            else if (objName.IndexOf("background", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bgFallbackCandidates.Add(image);
            }
            else if (objName.IndexOf("foreground", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                fgFallbackCandidates.Add(image);
            }
        }

        if (_gridBackground == null && bgFallbackCandidates.Count > 0)
        {
            _gridBackground = CaptureImageState(bgFallbackCandidates[0]);
        }

        if (_gridForeground == null && fgFallbackCandidates.Count > 0)
        {
            _gridForeground = CaptureImageState(fgFallbackCandidates[0]);
        }

        var rectMasks = _core.GetComponentsInChildren<RectMask2D>(true);
        foreach (var rectMask in rectMasks)
        {
            if (rectMask == null || rectMask.transform == _core.transform) continue;
            var rt = rectMask.GetComponent<RectTransform>();
            if (rt == null || rt.anchorMin != rt.anchorMax) continue;

            _gridRectMasks.Add(new CapturedRectMaskState
            {
                RectTransform = rt,
                OriginalSize = rt.rect.size,
                OriginalOffset = GetCenterInCore(rt) - _baseGridCenter
            });
        }

        if (_core.backgroundBlur != null)
        {
            _origBlurParent = _core.backgroundBlur.transform.parent;
            for (var i = 0; i < _gridMasks.Count; i++)
            {
                if (_gridMasks[i].Image.transform == _origBlurParent)
                {
                    _blurMaskState = _gridMasks[i];
                    _gridMasks.RemoveAt(i);
                    break;
                }
            }
        }

        var extraMaskDesc = _gridMasks.Count > 0
            ? string.Join(", ", _gridMasks.ConvertAll(DescribeImage))
            : "none";
        ModInterface.Log.Message(
            $"PuzzleGrid visuals captured: bg={DescribeImage(_gridBackground)}, fg={DescribeImage(_gridForeground)}, blurMask={DescribeImage(_blurMaskState)}, extraMasks=[{extraMaskDesc}], rectMasks={_gridRectMasks.Count}, blurParent={(_origBlurParent != null ? _origBlurParent.name : "null")}");
    }

    private static string DescribeImage(CapturedImageState state)
    {
        if (state?.Image == null) return "null";
        var img = state.Image;
        var parentName = img.transform.parent != null ? img.transform.parent.name : "null";
        return $"{img.gameObject.name}(parent={parentName},idx={img.transform.GetSiblingIndex()},sprite={(state.OriginalSprite != null ? state.OriginalSprite.name : "null")},color={state.OriginalColor},mask={state.HadMask}/{state.OriginalShowMaskGraphic})";
    }

    private CapturedImageState CaptureImageState(Image image)
    {
        var rt = image.rectTransform;
        var mask = image.GetComponent<Mask>();
        return new CapturedImageState
        {
            Image = image,
            OriginalSize = rt.rect.size,
            OriginalOffset = GetCenterInCore(rt) - _baseGridCenter,
            OriginalSprite = image.sprite,
            OriginalType = image.type,
            OriginalColor = image.color,
            OriginalUseSpriteMesh = image.useSpriteMesh,
            HadMask = mask != null,
            OriginalShowMaskGraphic = mask == null || mask.showMaskGraphic
        };
    }

    private void CaptureGuideComponents(float baseGridWidth, float baseGridHeight)
    {
        if (_core.guideContainer == null) return;

        var hor = _core.guideContainer.crossHorizontal;
        if (hor != null)
        {
            var size = hor.rectTransform.rect.size;
            _baseGuideHorSprite = hor.sprite;
            _baseGuideHorType = hor.type;
            _baseGuideHorUseSpriteMesh = hor.useSpriteMesh;
            _baseGuideHorPadX = size.x - baseGridWidth;
            _baseGuideHorThickness = size.y;
            _baseGuideHorOffsetX = GetCenterInCore(hor.rectTransform).x - _baseGridCenter.x;
        }

        var ver = _core.guideContainer.crossVertical;
        if (ver != null)
        {
            var size = ver.rectTransform.rect.size;
            _baseGuideVerSprite = ver.sprite;
            _baseGuideVerType = ver.type;
            _baseGuideVerUseSpriteMesh = ver.useSpriteMesh;
            _baseGuideVerThickness = size.x;
            _baseGuideVerPadY = size.y - baseGridHeight;
            _baseGuideVerOffsetY = GetCenterInCore(ver.rectTransform).y - _baseGridCenter.y;
        }
    }

    private void CaptureSidePanels()
    {
        _hasGiftLeft = false;
        _hasGiftRight = false;
        _extraGiftLeftSlots.Clear();
        _extraGiftRightSlots.Clear();

        if (_core.dateGiftsContainer != null)
        {
            if (_core.dateGiftsContainer.rectTransformLeft != null)
            {
                var rt = _core.dateGiftsContainer.rectTransformLeft;
                _hasGiftLeft = true;
                _baseGiftLeftX = rt.anchoredPosition.x;
                _baseGiftLeftLocalPos = rt.localPosition;
                _giftLeftOnRightSide = _core.transform.InverseTransformPoint(rt.position).x >= _baseGridCenter.x;
                CaptureUnparentedGiftSlots(_core.dateGiftsContainer.slotsLeft, rt, _extraGiftLeftSlots);
            }

            if (_core.dateGiftsContainer.rectTransformRight != null)
            {
                var rt = _core.dateGiftsContainer.rectTransformRight;
                _hasGiftRight = true;
                _baseGiftRightX = rt.anchoredPosition.x;
                _baseGiftRightLocalPos = rt.localPosition;
                _giftRightOnRightSide = _core.transform.InverseTransformPoint(rt.position).x >= _baseGridCenter.x;
                CaptureUnparentedGiftSlots(_core.dateGiftsContainer.slotsRight, rt, _extraGiftRightSlots);
            }

            ModInterface.Log.Message(
                $"PuzzleGrid date gifts captured: containerScale={_core.dateGiftsContainer.transform.localScale}, " +
                $"giftLeft={DescribePanel(_hasGiftLeft ? _core.dateGiftsContainer.rectTransformLeft : null)}(rightSide={_giftLeftOnRightSide},extra={_extraGiftLeftSlots.Count}), " +
                $"giftRight={DescribePanel(_hasGiftRight ? _core.dateGiftsContainer.rectTransformRight : null)}(rightSide={_giftRightOnRightSide},extra={_extraGiftRightSlots.Count})");
        }
    }

    private static void CaptureUnparentedGiftSlots(
        IReadOnlyList<UiPuzzleDateGiftSlot> slots,
        RectTransform sideRoot,
        List<(RectTransform Rt, Vector3 BaseLocalPos)> destination)
    {
        if (slots == null) return;
        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot == null || slot.rectTransform == null) continue;
            if (!slot.rectTransform.IsChildOf(sideRoot))
            {
                destination.Add((slot.rectTransform, slot.rectTransform.localPosition));
            }
        }
    }

    private static string DescribePanel(RectTransform rt)
    {
        if (rt == null) return "null";
        var parentName = rt.parent != null ? rt.parent.name : "null";
        return $"{rt.name}(parent={parentName},anch={rt.anchoredPosition},local={rt.localPosition},scale={rt.localScale})";
    }

    private void ApplyDimensionsInternal(int cols, int rows)
    {
        _layout = new PuzzleGridLayout(
            cols,
            rows,
            _baseCols,
            _baseRows,
            _baseStepX,
            _baseStepY,
            _baseSlotSize,
            _baseGridCenter,
            _baseSpawnerGap);

        _lastAppliedStateCols = _layout.Cols;
        _lastAppliedStateRows = _layout.Rows;

        RebuildSlots(_layout);
        RebuildSpawners(_layout);
        RefreshVisuals();
    }

    private void RebuildSlots(PuzzleGridLayout layout)
    {
        var slots = _core.puzzleSlots;
        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;
            slot.SlotUnsettledEvent -= _onSlotUnsettled;
            slot.SlotSettledEvent -= _onSlotSettled;
            slot.TokenDownEvent -= _onTokenDown;
            slot.SlotEnterEvent -= _onSlotEnter;
            slot.SlotExitEvent -= _onSlotExit;
        }

        var slotCols = _slotCols;
        var slotRows = _slotRows;
        var slotGrid = _slotGrid;

        slotCols.Clear();
        slotRows.Clear();
        slotGrid.Clear();

        for (var c = 0; c < layout.Cols; c++)
        {
            slotCols.Add(new List<UiPuzzleSlot>());
        }

        for (var r = 0; r < layout.Rows; r++)
        {
            slotRows.Add(new List<UiPuzzleSlot>());
        }

        var neededCount = layout.Cols * layout.Rows;
        for (var i = slots.Count - 1; i >= neededCount; i--)
        {
            var excess = slots[i];
            slots.RemoveAt(i);
            if (excess != null)
            {
                UnityEngine.Object.Destroy(excess.gameObject);
            }
        }

        while (slots.Count < neededCount && _slotTemplate != null)
        {
            var added = UnityEngine.Object.Instantiate(_slotTemplate, _slotParent, false);
            added.gameObject.name = $"PuzzleSlot_{slots.Count}";
            added.gameObject.SetActive(true);
            slots.Add(added);
        }

        var slotScale = Vector3.one * layout.TokenScale;
        for (var k = 0; k < slots.Count; k++)
        {
            var slot = slots[k];
            var col = k % layout.Cols;
            var row = k / layout.Cols;

            var slotExp = slot.GetExpansion();
            slotExp.SetGridExpansion(this);
            slotExp.ResetAndInit(col, row);

            slot.rectTransform.sizeDelta = _baseSlotSize;
            slot.rectTransform.localScale = slotScale;
            SetLocalCenterInCore(slot.rectTransform, layout.GetSlotPosition(col, row));

            slot.SlotUnsettledEvent += _onSlotUnsettled;
            slot.SlotSettledEvent += _onSlotSettled;
            slot.TokenDownEvent += _onTokenDown;
            slot.SlotEnterEvent += _onSlotEnter;
            slot.SlotExitEvent += _onSlotExit;

            slotCols[col].Add(slot);
            slotRows[row].Add(slot);
            slotGrid.Add(slot.key, slot);
        }

        for (var k = 0; k < slots.Count; k++)
        {
            slots[k].GetExpansion().RefreshAdjacents();
        }
    }

    private void RebuildSpawners(PuzzleGridLayout layout)
    {
        var existing = _core.puzzleSpawners ?? Array.Empty<RectTransform>();
        var updated = new RectTransform[layout.Cols];
        var keepCount = Math.Min(existing.Length, layout.Cols);

        for (var c = 0; c < keepCount; c++)
        {
            updated[c] = existing[c];
        }

        for (var c = layout.Cols; c < existing.Length; c++)
        {
            if (existing[c] != null)
            {
                UnityEngine.Object.Destroy(existing[c].gameObject);
            }
        }

        for (var c = keepCount; c < layout.Cols; c++)
        {
            if (_spawnerTemplate == null) break;
            var added = UnityEngine.Object.Instantiate(_spawnerTemplate, _spawnerParent, false);
            added.gameObject.name = $"PuzzleSpawner_{c}";
            added.gameObject.SetActive(true);
            updated[c] = added;
        }

        for (var c = 0; c < updated.Length; c++)
        {
            if (updated[c] != null)
            {
                SetLocalCenterInCore(updated[c], layout.GetSpawnerPosition(c));
            }
        }

        _core.puzzleSpawners = updated;
    }

    private void ApplyBlurMaskVisuals(PuzzleGridVisuals visuals, float ppuMultiplier, float refPpu)
    {
        var blurMaskOverride = visuals.BlurMask ?? visuals.Mask;

        if (_blurMaskState != null)
        {
            ApplyGridImage(_blurMaskState, blurMaskOverride ?? visuals.Background, ppuMultiplier, refPpu);
            if (blurMaskOverride?.Sprite != null && _blurMaskState.Image != null)
            {
                EnsureMaskComponent(_blurMaskState.Image.gameObject, enabled: true, showMaskGraphic: false);
            }

            if (_gridBackground?.Image != null && _blurMaskState.Image != null)
            {
                var blurMaskTf = _blurMaskState.Image.transform;
                var bgTf = _gridBackground.Image.transform;
                if (bgTf.parent == blurMaskTf && blurMaskTf.parent != null)
                {
                    bgTf.SetParent(blurMaskTf.parent, worldPositionStays: true);
                    var desiredBgIdx = blurMaskTf.GetSiblingIndex() + 1;
                    bgTf.SetSiblingIndex(desiredBgIdx);
                }
                else if (blurMaskTf.parent == bgTf.parent)
                {
                    var bgIdx = bgTf.GetSiblingIndex();
                    if (blurMaskTf.GetSiblingIndex() > bgIdx)
                    {
                        blurMaskTf.SetSiblingIndex(bgIdx);
                    }
                }
            }
            return;
        }

        if (blurMaskOverride?.Sprite != null && _core.backgroundBlur != null)
        {
            var targetParent = _gridBackground?.Image != null
                ? _gridBackground.Image.transform.parent
                : _core.transform;

            if (_gridBlurMaskImage == null)
            {
                var maskObj = new GameObject("Hp2BaseMod_PuzzleGridBlurMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
                var maskRt = maskObj.GetComponent<RectTransform>();
                maskRt.SetParent(targetParent, false);
                maskRt.anchorMin = new Vector2(0.5f, 0.5f);
                maskRt.anchorMax = new Vector2(0.5f, 0.5f);
                maskRt.pivot = new Vector2(0.5f, 0.5f);

                _gridBlurMaskImage = maskObj.GetComponent<Image>();
                _gridBlurMaskImage.raycastTarget = false;
            }
            else if (_gridBlurMaskImage.transform.parent != targetParent)
            {
                _gridBlurMaskImage.transform.SetParent(targetParent, false);
            }

            if (_gridBackground?.Image != null && _gridBackground.Image.transform.parent == targetParent)
            {
                var bgIndex = _gridBackground.Image.transform.GetSiblingIndex();
                if (_gridBlurMaskImage.transform.GetSiblingIndex() > bgIndex)
                {
                    _gridBlurMaskImage.transform.SetSiblingIndex(bgIndex);
                }
            }

            _gridBlurMaskImage.gameObject.SetActive(true);
            EnsureMaskComponent(_gridBlurMaskImage.gameObject, enabled: true, showMaskGraphic: false);

            var maskScaleWithTokens = blurMaskOverride.ScaleWithTokens;
            var maskType = PuzzleGridLayout.ResolveImageType(blurMaskOverride, blurMaskOverride.Sprite, Image.Type.Sliced);
            var originalPadding = _gridBackground != null
                ? _gridBackground.OriginalSize - new Vector2(_layout.BaseGridWidth, _layout.BaseGridHeight)
                : Vector2.zero;
            var maskPadding = _layout.ResolveGridImagePadding(blurMaskOverride, blurMaskOverride.Sprite, maskType, originalPadding, refPpu);

            _gridBlurMaskImage.sprite = blurMaskOverride.Sprite;
            _gridBlurMaskImage.type = maskType;
            _gridBlurMaskImage.color = Color.white;
            _gridBlurMaskImage.pixelsPerUnitMultiplier = _layout.GetPixelsPerUnitMultiplier(maskScaleWithTokens);
            _gridBlurMaskImage.useSpriteMesh = maskType == Image.Type.Simple
                && (blurMaskOverride.UseSpriteMesh ?? ModInterface.State.UseSpriteMeshForModdedImages);

            SetRectSize(_gridBlurMaskImage.rectTransform, _layout.GetGridImageSize(maskPadding, maskScaleWithTokens));
            SetLocalCenterInCore(_gridBlurMaskImage.rectTransform, _layout.GridCenter);

            if (_core.backgroundBlur.transform.parent != _gridBlurMaskImage.transform)
            {
                _core.backgroundBlur.transform.SetParent(_gridBlurMaskImage.transform, worldPositionStays: true);
            }
        }
        else if (_gridBlurMaskImage != null)
        {
            if (_core.backgroundBlur != null && _origBlurParent != null && _core.backgroundBlur.transform.parent == _gridBlurMaskImage.transform)
            {
                _core.backgroundBlur.transform.SetParent(_origBlurParent, worldPositionStays: true);
            }

            _gridBlurMaskImage.gameObject.SetActive(false);
        }
    }

    private void ApplyBackgroundVisuals(PuzzleGridVisuals visuals, float ppuMultiplier, float refPpu)
    {
        var bgImage = _gridBackground.Image;
        if (bgImage == null) return;

        ApplyGridImage(_gridBackground, visuals.Background, ppuMultiplier, refPpu);

        var tilesOverride = visuals.BackgroundTiles;
        var tileMaskOverride = visuals.BackgroundTileMask;

        if (tilesOverride?.Sprite != null)
        {
            Transform tilesParent;

            if (tileMaskOverride?.Sprite != null)
            {
                if (_core.backgroundBlur != null && _core.backgroundBlur.transform.parent == bgImage.transform)
                {
                    RestoreMaskComponent(_gridBackground);
                }
                else if (_gridBackground.HadMask)
                {
                    var existingMask = bgImage.GetComponent<Mask>();
                    if (existingMask != null)
                    {
                        existingMask.enabled = false;
                    }
                }

                if (_gridBgTileMaskImage == null)
                {
                    var maskObj = new GameObject("Hp2BaseMod_PuzzleGridBackgroundTileMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
                    var maskRt = maskObj.GetComponent<RectTransform>();
                    maskRt.SetParent(bgImage.transform.parent, false);
                    maskRt.anchorMin = new Vector2(0.5f, 0.5f);
                    maskRt.anchorMax = new Vector2(0.5f, 0.5f);
                    maskRt.pivot = new Vector2(0.5f, 0.5f);

                    _gridBgTileMaskImage = maskObj.GetComponent<Image>();
                    _gridBgTileMaskImage.raycastTarget = false;
                }
                else if (_gridBgTileMaskImage.transform.parent != bgImage.transform.parent)
                {
                    _gridBgTileMaskImage.transform.SetParent(bgImage.transform.parent, false);
                }

                var bgIndex = bgImage.transform.GetSiblingIndex();
                var tileMaskIndex = _gridBgTileMaskImage.transform.GetSiblingIndex();
                if (tileMaskIndex != bgIndex + 1)
                {
                    var desiredIndex = tileMaskIndex < bgIndex ? bgIndex : bgIndex + 1;
                    _gridBgTileMaskImage.transform.SetSiblingIndex(desiredIndex);
                }

                _gridBgTileMaskImage.gameObject.SetActive(true);
                EnsureMaskComponent(_gridBgTileMaskImage.gameObject, enabled: true, showMaskGraphic: false);

                var maskScaleWithTokens = tileMaskOverride.ScaleWithTokens;
                var maskType = PuzzleGridLayout.ResolveImageType(tileMaskOverride, tileMaskOverride.Sprite, Image.Type.Sliced);
                var originalPadding = _gridBackground.OriginalSize - new Vector2(_layout.BaseGridWidth, _layout.BaseGridHeight);
                var maskPadding = _layout.ResolveGridImagePadding(tileMaskOverride, tileMaskOverride.Sprite, maskType, originalPadding, refPpu);

                _gridBgTileMaskImage.sprite = tileMaskOverride.Sprite;
                _gridBgTileMaskImage.type = maskType;
                _gridBgTileMaskImage.color = Color.white;
                _gridBgTileMaskImage.pixelsPerUnitMultiplier = _layout.GetPixelsPerUnitMultiplier(maskScaleWithTokens);
                _gridBgTileMaskImage.useSpriteMesh = maskType == Image.Type.Simple
                    && (tileMaskOverride.UseSpriteMesh ?? ModInterface.State.UseSpriteMeshForModdedImages);

                SetRectSize(_gridBgTileMaskImage.rectTransform, _layout.GetGridImageSize(maskPadding, maskScaleWithTokens));
                SetLocalCenterInCore(_gridBgTileMaskImage.rectTransform, _layout.GridCenter);

                tilesParent = _gridBgTileMaskImage.transform;
            }
            else
            {
                if (_gridBgTileMaskImage != null)
                {
                    _gridBgTileMaskImage.gameObject.SetActive(false);
                }

                EnsureMaskComponent(bgImage.gameObject, enabled: true, showMaskGraphic: true);
                tilesParent = bgImage.transform;
            }

            if (_gridBgTilesImage == null)
            {
                var tilesObj = new GameObject("Hp2BaseMod_PuzzleGridBackgroundTiles", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = tilesObj.GetComponent<RectTransform>();
                rt.SetParent(tilesParent, false);
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);

                _gridBgTilesImage = tilesObj.GetComponent<Image>();
                _gridBgTilesImage.raycastTarget = false;
            }
            else if (_gridBgTilesImage.transform.parent != tilesParent)
            {
                _gridBgTilesImage.transform.SetParent(tilesParent, false);
            }

            if (tilesParent == bgImage.transform)
            {
                if (_core.backgroundBlur != null && _core.backgroundBlur.transform.parent == bgImage.transform)
                {
                    _gridBgTilesImage.transform.SetSiblingIndex(_core.backgroundBlur.transform.GetSiblingIndex() + 1);
                }
                else
                {
                    _gridBgTilesImage.transform.SetSiblingIndex(0);
                }
            }

            _gridBgTilesImage.gameObject.SetActive(true);
            var tilesSprite = tilesOverride.Sprite;
            var tilesType = tilesOverride.ImageType ?? Image.Type.Tiled;
            _gridBgTilesImage.sprite = tilesSprite;
            _gridBgTilesImage.type = tilesType;
            _gridBgTilesImage.color = Color.white;
            _gridBgTilesImage.pixelsPerUnitMultiplier = _layout.GetPixelsPerUnitMultiplier(tilesOverride.ScaleWithTokens);
            _gridBgTilesImage.useSpriteMesh = tilesType == Image.Type.Simple
                && (tilesOverride.UseSpriteMesh ?? ModInterface.State.UseSpriteMeshForModdedImages);

            var spritePpu = tilesSprite.pixelsPerUnit > 0f ? tilesSprite.pixelsPerUnit : 100f;
            var baseTileHeight = tilesSprite.rect.height * (refPpu / spritePpu);
            _layout.GetAlignedTiledPatternRect(baseTileHeight, out var patternSize, out var patternCenter);

            SetRectSize(_gridBgTilesImage.rectTransform, patternSize);
            SetLocalCenterInCore(_gridBgTilesImage.rectTransform, patternCenter);
        }
        else
        {
            RestoreMaskComponent(_gridBackground);
            if (_gridBgTileMaskImage != null)
            {
                _gridBgTileMaskImage.gameObject.SetActive(false);
            }
            if (_gridBgTilesImage != null)
            {
                _gridBgTilesImage.gameObject.SetActive(false);
            }
        }
    }

    private void ApplyForegroundVisuals(PuzzleGridVisuals visuals, float ppuMultiplier, float refPpu)
    {
        var fgImage = _gridForeground.Image;
        if (fgImage == null) return;

        ApplyGridImage(_gridForeground, visuals.Foreground, ppuMultiplier, refPpu);

        var stripesMaskOverride = visuals.ForegroundStripesMask;
        var stripesOverride = visuals.ForegroundStripes;
        if (stripesMaskOverride?.Sprite != null && stripesOverride?.Sprite != null)
        {
            if (_gridFgStripesMaskImage == null)
            {
                var maskObj = new GameObject("Hp2BaseMod_PuzzleGridForegroundStripesMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
                var maskRt = maskObj.GetComponent<RectTransform>();
                maskRt.SetParent(fgImage.transform, false);
                maskRt.anchorMin = Vector2.zero;
                maskRt.anchorMax = Vector2.one;
                maskRt.offsetMin = Vector2.zero;
                maskRt.offsetMax = Vector2.zero;
                maskRt.pivot = new Vector2(0.5f, 0.5f);

                _gridFgStripesMaskImage = maskObj.GetComponent<Image>();
                _gridFgStripesMaskImage.raycastTarget = false;
            }

            _gridFgStripesMaskImage.gameObject.SetActive(true);
            var maskComponent = EnsureMaskComponent(_gridFgStripesMaskImage.gameObject, enabled: true, showMaskGraphic: false);
            var maskType = PuzzleGridLayout.ResolveImageType(stripesMaskOverride, stripesMaskOverride.Sprite, Image.Type.Sliced);
            _gridFgStripesMaskImage.sprite = stripesMaskOverride.Sprite;
            _gridFgStripesMaskImage.type = maskType;
            _gridFgStripesMaskImage.color = Color.white;
            _gridFgStripesMaskImage.pixelsPerUnitMultiplier = _layout.GetPixelsPerUnitMultiplier(stripesMaskOverride.ScaleWithTokens);
            _gridFgStripesMaskImage.useSpriteMesh = maskType == Image.Type.Simple
                && (stripesMaskOverride.UseSpriteMesh ?? ModInterface.State.UseSpriteMeshForModdedImages);
            if (maskComponent != null) maskComponent.enabled = true;

            if (_gridFgStripesImage == null)
            {
                var stripesObj = new GameObject("Hp2BaseMod_PuzzleGridForegroundStripes", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var stripesRt = stripesObj.GetComponent<RectTransform>();
                stripesRt.SetParent(_gridFgStripesMaskImage.transform, false);
                stripesRt.anchorMin = Vector2.zero;
                stripesRt.anchorMax = Vector2.one;
                stripesRt.offsetMin = Vector2.zero;
                stripesRt.offsetMax = Vector2.zero;
                stripesRt.pivot = new Vector2(0.5f, 0.5f);

                _gridFgStripesImage = stripesObj.GetComponent<Image>();
                _gridFgStripesImage.raycastTarget = false;
            }

            _gridFgStripesImage.gameObject.SetActive(true);
            var stripesType = stripesOverride.ImageType ?? Image.Type.Tiled;
            _gridFgStripesImage.sprite = stripesOverride.Sprite;
            _gridFgStripesImage.type = stripesType;
            _gridFgStripesImage.color = Color.white;
            _gridFgStripesImage.pixelsPerUnitMultiplier = _layout.GetPixelsPerUnitMultiplier(stripesOverride.ScaleWithTokens);
            _gridFgStripesImage.useSpriteMesh = stripesType == Image.Type.Simple
                && (stripesOverride.UseSpriteMesh ?? ModInterface.State.UseSpriteMeshForModdedImages);
        }
        else
        {
            if (_gridFgStripesMaskImage != null)
            {
                _gridFgStripesMaskImage.gameObject.SetActive(false);
            }
            if (_gridFgStripesImage != null)
            {
                _gridFgStripesImage.gameObject.SetActive(false);
            }
        }
    }

    private static Mask EnsureMaskComponent(GameObject target, bool enabled, bool showMaskGraphic)
    {
        var mask = target.GetComponent<Mask>() ?? target.AddComponent<Mask>();
        mask.enabled = enabled;
        mask.showMaskGraphic = showMaskGraphic;
        return mask;
    }

    private static void RestoreMaskComponent(CapturedImageState state)
    {
        if (state.Image == null) return;
        var mask = state.Image.GetComponent<Mask>();
        if (mask == null) return;

        if (state.HadMask)
        {
            mask.enabled = true;
            mask.showMaskGraphic = state.OriginalShowMaskGraphic;
        }
        else
        {
            mask.enabled = false;
        }
    }

    private void ApplyGridImage(
        CapturedImageState state,
        ScalableSpriteOverride spriteOverride,
        float ppuMultiplier,
        float refPpu)
    {
        var image = state.Image;
        if (image == null) return;

        var activeSprite = spriteOverride?.Sprite ?? state.OriginalSprite;
        var targetType = PuzzleGridLayout.ResolveImageType(spriteOverride, activeSprite, state.OriginalType);
        var originalPadding = state.OriginalSize - new Vector2(_layout.BaseGridWidth, _layout.BaseGridHeight);
        var padding = _layout.ResolveGridImagePadding(spriteOverride, activeSprite, targetType, originalPadding, refPpu);

        var scaleWithTokens = spriteOverride?.ScaleWithTokens ?? true;
        image.sprite = activeSprite;
        image.type = targetType;
        image.color = spriteOverride?.Sprite != null ? Color.white : state.OriginalColor;
        image.pixelsPerUnitMultiplier = _layout.GetPixelsPerUnitMultiplier(scaleWithTokens);
        image.useSpriteMesh = targetType == Image.Type.Simple
            && (spriteOverride?.UseSpriteMesh ?? (spriteOverride?.Sprite != null ? ModInterface.State.UseSpriteMeshForModdedImages : state.OriginalUseSpriteMesh));

        SetRectSize(image.rectTransform, _layout.GetGridImageSize(padding, scaleWithTokens));
        var targetCenter = spriteOverride?.Sprite != null && !scaleWithTokens
            ? _layout.GridCenter
            : _layout.GridCenter + (scaleWithTokens ? state.OriginalOffset * _layout.TokenScale : state.OriginalOffset);
        SetLocalCenterInCore(image.rectTransform, targetCenter);
    }

    private void ApplyCellsOverlay(ScalableSpriteOverride cellsOverride, float ppuMultiplier)
    {
        if (cellsOverride?.Sprite == null)
        {
            if (_gridCellsImage != null)
            {
                _gridCellsImage.gameObject.SetActive(false);
            }
            return;
        }

        if (_gridCellsImage == null)
        {
            var parent = _core.guideContainer != null
                ? _core.guideContainer.transform.parent
                : _core.transform;

            var cellsObj = new GameObject("Hp2BaseMod_PuzzleGridCells", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = cellsObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var targetSiblingIndex = _core.guideContainer != null
                ? _core.guideContainer.transform.GetSiblingIndex()
                : 0;
            if (_core.slotCanvasGroup != null)
            {
                targetSiblingIndex = Math.Min(targetSiblingIndex, _core.slotCanvasGroup.transform.GetSiblingIndex());
            }
            rt.SetSiblingIndex(targetSiblingIndex);

            _gridCellsImage = cellsObj.GetComponent<Image>();
            _gridCellsImage.raycastTarget = false;
        }

        _gridCellsImage.gameObject.SetActive(true);
        _gridCellsImage.sprite = cellsOverride.Sprite;
        _gridCellsImage.type = cellsOverride.ImageType ?? Image.Type.Tiled;
        _gridCellsImage.color = Color.white;
        _gridCellsImage.pixelsPerUnitMultiplier = ppuMultiplier;
        _gridCellsImage.useSpriteMesh = _gridCellsImage.type == Image.Type.Simple
            && (cellsOverride.UseSpriteMesh ?? ModInterface.State.UseSpriteMeshForModdedImages);

        var padding = cellsOverride.Padding ?? Vector2.zero;
        SetRectSize(_gridCellsImage.rectTransform, _layout.GetGridImageSize(padding));
        SetLocalCenterInCore(_gridCellsImage.rectTransform, _layout.GridCenter);
    }

    private void ApplyGuideVisuals(PuzzleGridVisuals visuals, float ppuMultiplier)
    {
        if (_core.guideContainer == null) return;

        var hor = _core.guideContainer.crossHorizontal;
        if (hor != null)
        {
            var horOverride = visuals.GuideHorizontal;
            var activeSprite = horOverride?.Sprite ?? _baseGuideHorSprite;
            var targetType = PuzzleGridLayout.ResolveImageType(horOverride, activeSprite, _baseGuideHorType);

            hor.sprite = activeSprite;
            hor.type = targetType;
            hor.pixelsPerUnitMultiplier = ppuMultiplier;
            hor.useSpriteMesh = targetType == Image.Type.Simple
                && (horOverride?.UseSpriteMesh ?? (horOverride?.Sprite != null ? ModInterface.State.UseSpriteMeshForModdedImages : _baseGuideHorUseSpriteMesh));

            var curCenterY = GetCenterInCore(hor.rectTransform).y;
            var padX = horOverride?.Padding?.x ?? _baseGuideHorPadX;
            var thicknessY = horOverride?.Padding?.y is float padY ? _layout.BaseStepY + padY : _baseGuideHorThickness;
            SetRectSize(hor.rectTransform, _layout.GetGuideHorizontalSize(padX, thicknessY));
            SetLocalCenterInCore(hor.rectTransform, new Vector2(_layout.GridCenter.x + _baseGuideHorOffsetX * _layout.TokenScale, curCenterY));
        }

        var ver = _core.guideContainer.crossVertical;
        if (ver != null)
        {
            var verOverride = visuals.GuideVertical;
            var activeSprite = verOverride?.Sprite ?? _baseGuideVerSprite;
            var targetType = PuzzleGridLayout.ResolveImageType(verOverride, activeSprite, _baseGuideVerType);

            ver.sprite = activeSprite;
            ver.type = targetType;
            ver.pixelsPerUnitMultiplier = ppuMultiplier;
            ver.useSpriteMesh = targetType == Image.Type.Simple
                && (verOverride?.UseSpriteMesh ?? (verOverride?.Sprite != null ? ModInterface.State.UseSpriteMeshForModdedImages : _baseGuideVerUseSpriteMesh));

            var curCenterX = GetCenterInCore(ver.rectTransform).x;
            var thicknessX = verOverride?.Padding?.x is float padX ? _layout.BaseStepX + padX : _baseGuideVerThickness;
            var padY = verOverride?.Padding?.y ?? _baseGuideVerPadY;
            SetRectSize(ver.rectTransform, _layout.GetGuideVerticalSize(thicknessX, padY));
            SetLocalCenterInCore(ver.rectTransform, new Vector2(curCenterX, _layout.GridCenter.y + _baseGuideVerOffsetY * _layout.TokenScale));
        }
    }

    private void ApplySidePanelPositions(PuzzleGridVisuals visuals, float refPpu)
    {
        ComputeSideEdgeShifts(visuals, refPpu, out var leftShiftX, out var rightShiftX);

        if (_hasGiftLeft)
        {
            var giftLeftShift = _giftLeftOnRightSide ? rightShiftX : leftShiftX;
            ApplySidePanelShiftX(
                _core.dateGiftsContainer.rectTransformLeft,
                _baseGiftLeftX,
                _baseGiftLeftLocalPos,
                giftLeftShift);

            for (var i = 0; i < _extraGiftLeftSlots.Count; i++)
            {
                var entry = _extraGiftLeftSlots[i];
                if (entry.Rt == null) continue;
                ApplySidePanelShiftX(entry.Rt, entry.Rt.anchoredPosition.x, entry.BaseLocalPos, giftLeftShift);
            }
        }

        if (_hasGiftRight)
        {
            var giftRightShift = _giftRightOnRightSide ? rightShiftX : leftShiftX;
            ApplySidePanelShiftX(
                _core.dateGiftsContainer.rectTransformRight,
                _baseGiftRightX,
                _baseGiftRightLocalPos,
                giftRightShift);

            for (var i = 0; i < _extraGiftRightSlots.Count; i++)
            {
                var entry = _extraGiftRightSlots[i];
                if (entry.Rt == null) continue;
                ApplySidePanelShiftX(entry.Rt, entry.Rt.anchoredPosition.x, entry.BaseLocalPos, giftRightShift);
            }
        }
    }

    private void ComputeSideEdgeShifts(
        PuzzleGridVisuals visuals,
        float refPpu,
        out float leftShiftX,
        out float rightShiftX)
    {
        var frameState = _gridForeground?.Image != null ? _gridForeground : _gridBackground;
        if (frameState == null || frameState.Image == null)
        {
            var deltaX = _layout.GetSideOffsetDeltaX();
            leftShiftX = deltaX;
            rightShiftX = -deltaX;
            return;
        }

        var frameOverride = ReferenceEquals(frameState, _gridForeground)
            ? visuals?.Foreground
            : visuals?.Background;
        var activeSprite = frameOverride?.Sprite ?? frameState.OriginalSprite;
        var targetType = PuzzleGridLayout.ResolveImageType(frameOverride, activeSprite, frameState.OriginalType);
        var originalPadding = frameState.OriginalSize - new Vector2(_layout.BaseGridWidth, _layout.BaseGridHeight);
        var padding = _layout.ResolveGridImagePadding(frameOverride, activeSprite, targetType, originalPadding, refPpu);
        var scaleWithTokens = frameOverride?.ScaleWithTokens ?? true;

        var baseFrameWidth = _layout.BaseGridWidth + padding.x;
        var currentFrameWidth = _layout.GetGridImageSize(padding, scaleWithTokens).x;
        var baseOffsetX = frameOverride?.Sprite != null && !scaleWithTokens ? 0f : frameState.OriginalOffset.x;
        var currentOffsetX = frameOverride?.Sprite != null && !scaleWithTokens
            ? 0f
            : (scaleWithTokens ? frameState.OriginalOffset.x * _layout.TokenScale : frameState.OriginalOffset.x);

        _layout.GetSideEdgeOffsetsX(
            baseFrameWidth,
            currentFrameWidth,
            baseOffsetX,
            currentOffsetX,
            out leftShiftX,
            out rightShiftX,
            _baseGridCenter.x);
    }

    private void ApplySidePanelShiftX(RectTransform rt, float baseAnchoredX, Vector3 baseLocalPos, float shiftInCoreX)
    {
        if (rt == null) return;

        if (rt.parent == null || _core == null)
        {
            rt.anchoredPosition = new Vector2(baseAnchoredX + shiftInCoreX, rt.anchoredPosition.y);
            return;
        }

        var worldShift = _core.transform.TransformVector(new Vector3(shiftInCoreX, 0f, 0f));
        var localShift = rt.parent.InverseTransformVector(worldShift);
        rt.localPosition = new Vector3(
            baseLocalPos.x + localShift.x,
            baseLocalPos.y,
            baseLocalPos.z);
    }

    private Vector2 GetCenterInCore(RectTransform rectTransform)
    {
        var centerLocal = _core.transform.InverseTransformPoint(rectTransform.TransformPoint(rectTransform.rect.center));
        return new Vector2(centerLocal.x, centerLocal.y);
    }

    private void SetLocalCenterInCore(RectTransform rectTransform, Vector2 centerInCore)
    {
        if (rectTransform == null || rectTransform.parent == null) return;

        var centerWorld = _core.transform.TransformPoint(new Vector3(centerInCore.x, centerInCore.y, 0f));
        var centerInParent = rectTransform.parent.InverseTransformPoint(centerWorld);
        var scaledPivotOffset = rectTransform.localRotation * Vector3.Scale(
            new Vector3(rectTransform.rect.center.x, rectTransform.rect.center.y, 0f),
            rectTransform.localScale);

        rectTransform.localPosition = new Vector3(
            centerInParent.x - scaledPivotOffset.x,
            centerInParent.y - scaledPivotOffset.y,
            rectTransform.localPosition.z);
    }

    private static void SetRectSize(RectTransform rectTransform, Vector2 size)
    {
        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
    }

    private void OnDestroy()
    {
        _gridMasks.Clear();
        _gridRectMasks.Clear();
        _gridBackground = null;
        _gridForeground = null;
        _blurMaskState = null;
        _origBlurParent = null;
        _gridCellsImage = null;
        _gridBlurMaskImage = null;
        _gridBgTileMaskImage = null;
        _gridBgTilesImage = null;
        _gridFgStripesMaskImage = null;
        _gridFgStripesImage = null;
        _extraGiftLeftSlots.Clear();
        _extraGiftRightSlots.Clear();
        _slotTemplate = null;
        _spawnerTemplate = null;
    }
}
