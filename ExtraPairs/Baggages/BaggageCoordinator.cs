using System;
using System.Collections.Generic;
using Hp2BaseMod;

namespace ExtraPairs.Baggages;

/// <summary>
/// Shared puzzle state for coordinating Perfectionist and Addict within a puzzle round,
/// plus common helpers for all six scripted baggages.
/// </summary>
internal static class BaggageCoordinator
{
    internal sealed class MatchSnapshot
    {
        public PuzzleMatch Match;
        public PuzzleStatusGirl StatusGirl;
        public List<UiPuzzleSlot> ExcludedSlots;
        public bool HadAnyPowerToken;
        public int PreventedPowerTokenCount;
    }

    private static MatchSnapshot _currentMatch;

    public static void ResetMatchTracking()
    {
        _currentMatch = null;
    }

    public static void CapturePreMatch(PuzzleMatch match, PuzzleStatusGirl statusGirl, List<UiPuzzleSlot> excludedSlots)
    {
        if (match == null)
        {
            _currentMatch = null;
            return;
        }

        if (_currentMatch != null && ReferenceEquals(_currentMatch.Match, match))
        {
            _currentMatch.StatusGirl = statusGirl;
            _currentMatch.ExcludedSlots = excludedSlots;
            return;
        }

        _currentMatch = new MatchSnapshot
        {
            Match = match,
            StatusGirl = statusGirl,
            ExcludedSlots = excludedSlots,
            HadAnyPowerToken = match.HasPowerToken(),
            PreventedPowerTokenCount = 0
        };
    }

    public static void RecordPreventedPowerToken(PuzzleMatch match)
    {
        if (_currentMatch != null && ReferenceEquals(_currentMatch.Match, match))
        {
            _currentMatch.PreventedPowerTokenCount++;
        }
    }

    public static MatchSnapshot GetCurrentMatchSnapshot()
        => _currentMatch;

    public static bool HasAnyScoredPowerToken(MatchSnapshot snapshot)
    {
        if (snapshot?.Match == null)
        {
            return false;
        }

        foreach (var slot in snapshot.Match.slots)
        {
            if (slot?.token == null || !slot.token.upgraded)
            {
                continue;
            }

            if (snapshot.ExcludedSlots == null || !snapshot.ExcludedSlots.Contains(slot))
            {
                return true;
            }
        }

        return false;
    }

    public static PuzzleStatusGirl ResolveOwningGirl(Ailment ailment, PuzzleStatus puzzleStatus)
    {
        if (ailment == null || puzzleStatus == null)
        {
            return null;
        }

        if (puzzleStatus.girlStatusLeft?.ailments != null && puzzleStatus.girlStatusLeft.ailments.Contains(ailment))
        {
            return puzzleStatus.girlStatusLeft;
        }

        if (puzzleStatus.girlStatusRight?.ailments != null && puzzleStatus.girlStatusRight.ailments.Contains(ailment))
        {
            return puzzleStatus.girlStatusRight;
        }

        return null;
    }

    public static PuzzleStatusGirl GetOtherGirl(PuzzleStatusGirl girl, PuzzleStatus puzzleStatus)
    {
        if (girl == null || puzzleStatus == null)
        {
            return null;
        }

        return girl == puzzleStatus.girlStatusLeft
            ? puzzleStatus.girlStatusRight
            : puzzleStatus.girlStatusLeft;
    }

    public static void ReadTrigger(PuzzleStatusGirl girl, RelativeId triggerId, int priority = -1)
    {
        if (girl == null || triggerId == null)
        {
            return;
        }

        var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.DialogTrigger, triggerId);
        var dt = Game.Data.DialogTriggers.Get(runtimeId);
        if (dt == null)
        {
            return;
        }

        var doll = Game.Session?.gameCanvas?.GetDoll(girl.altGirl);
        doll?.ReadDialogTrigger(dt, DialogLineFormat.UNCHECKED, priority);
    }
}

/// <summary>
/// Base class handling safe ownership resolution and enable/disable lifecycle for scripted baggages.
/// </summary>
internal abstract class BaseBaggageAilment : IScriptedAilment
{
    protected readonly Ailment Ailment;
    protected ExpandedAilmentManager AilmentManager { get; private set; }
    protected ExpandedPuzzleStatus PuzzleStatus { get; private set; }
    protected ExpandedUiPuzzleGrid Grid { get; private set; }
    protected PuzzleStatusGirl OwnerGirl { get; private set; }
    protected PuzzleStatusGirl OtherGirl { get; private set; }

    private bool _enabled;

    protected BaseBaggageAilment(Ailment ailment)
    {
        Ailment = ailment;
    }

    public void Enable(ExpandedAilmentManager ailmentManager, object owner = null)
    {
        if (_enabled)
        {
            return;
        }

        AilmentManager = ailmentManager;
        var coreStatus = Game.Session?.Puzzle?.puzzleStatus;
        PuzzleStatus = coreStatus?.GetExpansion();
        Grid = Game.Session?.Puzzle?.puzzleGrid?.GetExpansion();
        OwnerGirl = BaggageCoordinator.ResolveOwningGirl(Ailment, coreStatus) ?? owner as PuzzleStatusGirl;
        OtherGirl = BaggageCoordinator.GetOtherGirl(OwnerGirl, coreStatus);

        if (AilmentManager == null || OwnerGirl == null)
        {
            return;
        }

        _enabled = true;
        OnEnable();
    }

    public void Disable()
    {
        if (!_enabled)
        {
            return;
        }

        _enabled = false;
        try
        {
            OnDisable();
        }
        catch (Exception ex)
        {
            ModInterface.Log.Error($"Error disabling {GetType().Name}: {ex}");
        }
    }

    protected bool IsNormalDate => Game.Session?.Puzzle?.puzzleStatus != null && !Game.Session.Puzzle.puzzleStatus.bonusRound;

    protected abstract void OnEnable();
    protected abstract void OnDisable();
}
