using System;
using HarmonyLib;
using UnityEngine;

namespace Hp2BaseMod;

/// <summary>
/// Companion expansion for <see cref="UiPuzzleSlot"/> supporting dynamic grid dimensions and scaled token movement.
/// </summary>
[Expansion(typeof(UiPuzzleSlot))]
public partial class ExpandedUiPuzzleSlot
{
    [HarmonyPatch(typeof(UiPuzzleSlot))]
    private static class Patch
    {
        [HarmonyPatch("Update")]
        [HarmonyPrefix]
        private static bool Update(UiPuzzleSlot __instance)
            => ExpandedUiPuzzleSlot.Get(__instance).Update_Prefix();

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy(UiPuzzleSlot __instance)
            => ExpandedUiPuzzleSlot.Destroy(__instance);
    }

    private ExpandedUiPuzzleGrid _gridExpansion;

    internal void SetGridExpansion(ExpandedUiPuzzleGrid gridExpansion)
    {
        _gridExpansion = gridExpansion;
    }

    internal void ResetAndInit(int col, int row)
    {
        _inited = false;
        _core.Init(col, row);
        _state = PuzzleSlotState.EMPTY;
    }

    internal void ClearTokenForResize()
    {
        if (_token != null)
        {
            UnityEngine.Object.Destroy(_token.gameObject);
            _token = null;
        }
        if (_tempToken != null)
        {
            UnityEngine.Object.Destroy(_tempToken.gameObject);
            _tempToken = null;
        }
        _state = PuzzleSlotState.EMPTY;
    }

    internal void RefreshAdjacents()
    {
        _slotUp = _core.puzzleGrid.GetSlotByColRow(_col, _row - 1);
        _slotRight = _core.puzzleGrid.GetSlotByColRow(_col + 1, _row);
        _slotDown = _core.puzzleGrid.GetSlotByColRow(_col, _row + 1);
        _slotLeft = _core.puzzleGrid.GetSlotByColRow(_col - 1, _row);
        _slotsAdjacents = new UiPuzzleSlot[] { _slotUp, _slotRight, _slotDown, _slotLeft };
    }

    private bool Update_Prefix()
    {
        if (_gridExpansion == null && _core.puzzleGrid != null)
        {
            _gridExpansion = ExpandedUiPuzzleGrid.Get(_core.puzzleGrid);
        }

        if (_gridExpansion == null)
        {
            return true;
        }

        var tokenScale = _gridExpansion.TokenScale;
        var slotStepY = _gridExpansion.SlotStepY;
        if (Math.Abs(tokenScale - 1f) < 0.0001f && Math.Abs(slotStepY - PuzzleManager.GRID_SLOT_SIZE) < 0.001f)
        {
            return true;
        }

        if (_state == PuzzleSlotState.EMPTY || Game.Manager.Time.IsPaused(_core.puzzleGrid.pauseDefinition))
        {
            return false;
        }

        switch (_state)
        {
            case PuzzleSlotState.PREDROP:
                if (Game.Manager.Time.Lifetime(_core.puzzleGrid.pauseDefinition) - _tokenTimestamp >= _tokenDelay)
                {
                    _tokenTimestamp = Game.Manager.Time.Lifetime(_core.puzzleGrid.pauseDefinition);
                    ChangeState(PuzzleSlotState.DROPPING);
                }
                break;

            case PuzzleSlotState.DROPPING:
                {
                    var targetY = _core.rectTransform.position.y;
                    if (_slotDown != null && _slotDown.token != null && _slotDown.state != PuzzleSlotState.SETTLED)
                    {
                        targetY = (_slotDown.token.rectTransform.position
                            + Game.Manager.gameCamera.mainCamera.WorldToScreenPoint(Vector3.one * slotStepY)).y;
                    }

                    var accel = Mathf.Pow(1f + (Game.Manager.Time.Lifetime(_core.puzzleGrid.pauseDefinition) - _tokenTimestamp) + _tokenDelay * 0.25f, 2.5f);
                    var nextY = (_token.rectTransform.position
                        - Game.Manager.gameCamera.mainCamera.WorldToScreenPoint(Vector3.one * (400f * accel * Time.deltaTime))).y;
                    _token.rectTransform.position = new Vector3(_token.rectTransform.position.x, Mathf.Max(nextY, targetY), 0f);

                    if (_token.rectTransform.position.y <= _core.rectTransform.position.y)
                    {
                        _token.rectTransform.position = _core.rectTransform.position;
                        ChangeState(PuzzleSlotState.SETTLED);
                    }
                }
                break;

            case PuzzleSlotState.SLIDING:
                {
                    var maxDelta = Game.Manager.gameCamera.mainCamera.WorldToScreenPoint(Vector3.one * (1000f * tokenScale * Time.deltaTime)).x;
                    _core.tempToken.rectTransform.position = Vector3.MoveTowards(_core.tempToken.rectTransform.position, _core.rectTransform.position, maxDelta);
                    if (_core.tempToken.rectTransform.position == _core.rectTransform.position)
                    {
                        _core.tempToken.rectTransform.position = _core.rectTransform.position;
                        ChangeState(PuzzleSlotState.SETTLED);
                    }
                }
                break;
        }

        return false;
    }

    private void OnDestroy()
    {
        _gridExpansion = null;
    }
}
