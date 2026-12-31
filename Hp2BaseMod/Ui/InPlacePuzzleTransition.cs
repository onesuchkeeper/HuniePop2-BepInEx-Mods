using System;
using DG.Tweening;
using UnityEngine;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Helpers for launching, shifting, revealing, and hiding <see cref="UiPuzzleGrid"/> and <see cref="UiCellphone"/>
/// in place without triggering a full <see cref="LocationManager.Depart"/> screen fade.
/// </summary>
public static class InPlacePuzzleTransition
{
    private static Vector2? _defaultPuzzleGridPos;

    /// <summary>
    /// Syncs <see cref="ExpandedUiPuzzleGrid"/> dimensions from <see cref="ModInterface.State"/>
    /// and optionally refreshes its visuals and ailment container before showing the grid.
    /// </summary>
    public static void SyncPuzzleGridBeforeShow(UiPuzzleGrid puzzleGrid, bool repopulateAilments = true)
    {
        if (puzzleGrid == null || ModInterface.State == null) return;

        var expanded = ExpandedUiPuzzleGrid.Get(puzzleGrid);
        expanded?.SetDimensions(ModInterface.State.EffectivePuzzleGridCols, ModInterface.State.EffectivePuzzleGridRows);
        expanded?.RefreshVisuals();

        if (repopulateAilments && puzzleGrid.ailmentsContainer != null)
        {
            puzzleGrid.ailmentsContainer.Deactivate();
            puzzleGrid.ailmentsContainer.Activate();
            puzzleGrid.ailmentsContainer.RePopulate();
        }
    }

    /// <summary>
    /// Animates <paramref name="puzzleGrid"/> and the closed <see cref="UiCellphone"/> status bar onto the screen
    /// with <c>gridShiftDirection</c> (<c>-1</c> left, <c>0</c> center, <c>1</c> right), ensures active dolls are visible,
    /// and starts the puzzle once the transition completes.
    /// </summary>
    public static Sequence ShowPuzzleGridAndStart(
        UiPuzzleGrid puzzleGrid,
        int gridShiftDirection,
        Action onBeforeSlidePhone = null,
        Action<Sequence, UiDoll, DollPositionType> customDollReveal = null,
        Action onStarted = null)
    {
        if (puzzleGrid == null)
        {
            (onStarted ?? (() => Game.Session?.Puzzle?.StartPuzzle())).Invoke();
            return null;
        }

        var canvas = Game.Session?.gameCanvas;
        var gridRect = puzzleGrid.rectTransform;
        if (!_defaultPuzzleGridPos.HasValue)
        {
            _defaultPuzzleGridPos = gridRect.anchoredPosition;
        }

        var shiftDelta = canvas?.header != null
            ? Mathf.Abs(canvas.header.xValues.y - canvas.header.xValues.x)
            : 360f;
        if (shiftDelta < 1f) shiftDelta = 360f;

        var defaultX = _defaultPuzzleGridPos.Value.x;
        var targetX = defaultX + gridShiftDirection * shiftDelta;

        if (ModInterface.State != null)
        {
            ModInterface.State.PuzzlePosition = gridShiftDirection < 0
                ? PuzzleGridPosition.Left
                : gridShiftDirection > 0
                    ? PuzzleGridPosition.Right
                    : PuzzleGridPosition.Center;
            ModInterface.State.CellphoneOnLeft = gridShiftDirection < 0;
        }

        gridRect.anchoredPosition = new Vector2(targetX, _defaultPuzzleGridPos.Value.y);
        gridRect.DOKill(false);
        gridRect.localScale = Vector3.one * 0.8f;

        puzzleGrid.gameObject.SetActive(true);
        puzzleGrid.backgroundBlur?.Enable();
        if (puzzleGrid.canvasGroup != null)
        {
            puzzleGrid.canvasGroup.alpha = 0f;
            puzzleGrid.canvasGroup.blocksRaycasts = true;
        }

        var seq = DOTween.Sequence();
        seq.Insert(0f, gridRect.DOScale(Vector3.one, 0.45f).SetEase(Ease.OutBack));
        if (puzzleGrid.canvasGroup != null)
        {
            seq.Insert(0f, puzzleGrid.canvasGroup.DOFade(1f, 0.45f).SetEase(Ease.Linear));
        }

        var gifts = puzzleGrid.dateGiftsContainer;
        if (gifts?.canvasGroup != null)
        {
            seq.Insert(0.45f, gifts.canvasGroup.DOFade(1f, 0f).SetEase(Ease.Linear));
        }

        if (canvas?.cellphone != null)
        {
            var phone = canvas.cellphone;
            phone.gameObject.SetActive(true);
            if (phone.canvasGroup != null)
            {
                phone.canvasGroup.blocksRaycasts = true;
            }

            phone.rectTransform.DOKill(false);
            phone.rectTransform.anchoredPosition = new Vector2(targetX, phone.yValues.x);
            phone.Refresh(true);
            onBeforeSlidePhone?.Invoke();

            seq.Insert(0f, phone.rectTransform
                .DOAnchorPos(new Vector2(targetX, phone.yValues.y), 0.45f, false)
                .SetEase(Ease.OutCubic));
        }

        var targetPosType = gridShiftDirection != 0 ? DollPositionType.INNER : DollPositionType.OUTER;
        if (customDollReveal != null)
        {
            customDollReveal(seq, canvas?.dollLeft, targetPosType);
            customDollReveal(seq, canvas?.dollRight, targetPosType);
        }
        else
        {
            EnsureDollVisible(seq, canvas?.dollLeft, targetPosType);
            EnsureDollVisible(seq, canvas?.dollRight, targetPosType);
        }

        seq.OnComplete(() =>
        {
            if (onStarted != null)
            {
                onStarted();
            }
            else
            {
                Game.Session?.Puzzle?.StartPuzzle();
            }
        });
        seq.Play();
        return seq;
    }

    /// <summary>
    /// Slides a non-null loaded <see cref="UiDoll"/> onto the screen if it is currently at <see cref="DollPositionType.HIDDEN"/>
    /// or needs to move to <see cref="DollPositionType.INNER"/>.
    /// </summary>
    public static void EnsureDollVisible(Sequence seq, UiDoll doll, DollPositionType targetPosType)
    {
        if (seq == null || doll?.slideLayer == null || doll.girlDefinition == null) return;

        var hiddenX = doll.GetPositionByType(DollPositionType.HIDDEN).x;
        var isAtHidden = Mathf.Abs(doll.slideLayer.anchoredPosition.x - hiddenX) < 120f;
        if (isAtHidden || targetPosType == DollPositionType.INNER)
        {
            seq.Insert(0f, doll.slideLayer
                .DOAnchorPos(doll.GetPositionByType(targetPosType), 0.45f, false)
                .SetEase(Ease.OutCubic));
        }
    }

    /// <summary>
    /// Immediately hides <see cref="UiPuzzleGrid"/> and slides <see cref="UiCellphone"/> off-screen before restoring positions.
    /// </summary>
    public static void HidePuzzleGridImmediate(Action onPhoneHidden = null, Action onNoPhoneFallback = null)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas?.cellphone != null)
        {
            canvas.cellphone.rectTransform
                .DOAnchorPosY(canvas.cellphone.yValues.x, 0.35f, false)
                .SetEase(Ease.InCubic)
                .OnComplete(() =>
                {
                    RestoreGridAndPhonePosition();
                    onPhoneHidden?.Invoke();
                })
                .Play();
        }
        else
        {
            onNoPhoneFallback?.Invoke();
            RestoreGridAndPhonePosition();
        }

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid == null) return;

        puzzleGrid.backgroundBlur?.Disable();
        puzzleGrid.rectTransform.localScale = Vector3.one * 0.8f;
        if (puzzleGrid.canvasGroup != null)
        {
            puzzleGrid.canvasGroup.alpha = 0f;
            puzzleGrid.canvasGroup.blocksRaycasts = false;
        }

        if (puzzleGrid.dateGiftsContainer?.canvasGroup != null)
        {
            puzzleGrid.dateGiftsContainer.canvasGroup.alpha = 0f;
        }
    }

    /// <summary>
    /// Restores <see cref="ModInterface.State"/> puzzle alignment flags and resets grid/phone X positions to defaults.
    /// </summary>
    public static void RestoreGridAndPhonePosition()
    {
        if (ModInterface.State != null)
        {
            ModInterface.State.PuzzlePosition = null;
            ModInterface.State.CellphoneOnLeft = false;
        }

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid?.rectTransform != null && _defaultPuzzleGridPos.HasValue)
        {
            puzzleGrid.rectTransform.anchoredPosition = _defaultPuzzleGridPos.Value;
        }

        var phone = Game.Session?.gameCanvas?.cellphone;
        if (phone?.rectTransform != null)
        {
            phone.rectTransform.anchoredPosition = new Vector2(phone.xValues.x, phone.rectTransform.anchoredPosition.y);
        }
    }

    /// <summary>
    /// Re-centers <see cref="UiPuzzleGrid"/> and <see cref="UiCellphone"/> between in-place rounds without closing the grid.
    /// </summary>
    public static void RecenterGridAndPhoneInPlace(bool keepPhoneHidden = false)
    {
        if (ModInterface.State != null)
        {
            ModInterface.State.PuzzlePosition = PuzzleGridPosition.Center;
            ModInterface.State.CellphoneOnLeft = false;
        }

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid?.rectTransform != null && _defaultPuzzleGridPos.HasValue)
        {
            puzzleGrid.rectTransform.anchoredPosition = _defaultPuzzleGridPos.Value;
        }

        var phone = Game.Session?.gameCanvas?.cellphone;
        if (phone?.rectTransform != null)
        {
            var y = keepPhoneHidden ? phone.yValues.x : phone.rectTransform.anchoredPosition.y;
            phone.rectTransform.anchoredPosition = new Vector2(phone.xValues.x, y);
        }
    }
}
