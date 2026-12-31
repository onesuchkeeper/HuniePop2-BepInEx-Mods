using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using UnityEngine;

namespace SingleCore;

/// <summary>
/// Shared HuniePop 1 solo-date puzzle rule helpers (stamina suppression, stamina token exclusion,
/// Broken Heart affection loss, incompatible ailment filtering, and 8-column grid dimensions).
/// </summary>
public static class SingleDatePuzzleRulesHelper
{
    private static readonly HashSet<RelativeId> DEFAULT_DISABLED_AILMENTS = new()
    {
        new RelativeId(-1, 28), // Commitment Issues
        new RelativeId(-1, 31)  // Self Effacing
    };

    /// <summary>
    /// Built-in base-game ailments incompatible with solo dates.
    /// </summary>
    public static IReadOnlyCollection<RelativeId> DefaultDisabledAilments => DEFAULT_DISABLED_AILMENTS;

    /// <summary>
    /// Enables or disables stamina cost and stamina/exhaustion/upset warning tooltips on the puzzle grid.
    /// </summary>
    public static void SetStaminaSuppressed(bool suppressed, bool suppressUpsetWarning = true)
    {
        if (Game.Session?.Puzzle?.puzzleGrid == null) return;

        var grid = ExpandedUiPuzzleGrid.Get();
        grid.SuppressStaminaCost = suppressed;
        grid.SuppressStaminaWarning = suppressed;
        grid.SuppressExhaustionWarning = suppressed;
        grid.SuppressUpsetWarning = suppressed && suppressUpsetWarning;
    }

    /// <summary>
    /// Marks stamina tokens as invalid on the active solo girl's puzzle status so they cannot spawn or match.
    /// </summary>
    public static void MakeStaminaTokensInvalid(bool targetIsRight)
    {
        var staminaToken = Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.STAMINA);
        var girlStatus = targetIsRight
            ? Game.Session?.Puzzle?.puzzleStatus?.girlStatusRight
            : Game.Session?.Puzzle?.puzzleStatus?.girlStatusLeft;

        if (staminaToken != null && girlStatus != null && !girlStatus.invalidTokenDefs.Contains(staminaToken))
        {
            girlStatus.invalidTokenDefs.Add(staminaToken);
        }
    }

    /// <summary>
    /// Converts Broken Heart token rewards into negative Affection equal to a fraction of current affection
    /// (minimum loss of 1 per matched token), matching HuniePop 1 solo-date rules.
    /// </summary>
    public static void ApplyBrokenHeartAffectionLoss(
        AilmentTriggerArgs.PostMatchReward args,
        float brokenMultiplier,
        bool targetIsRight)
    {
        if (args?.Rewards == null) return;

        var puzzleStatus = Game.Session?.Puzzle?.puzzleStatus;
        if (puzzleStatus == null) return;

        var brokenRewards = args.Rewards
            .Where(x => x.Reward?.TokenDefinition?.PuzzleResource?.Id == PuzzleResourceId.Broken)
            .ToList();

        if (brokenRewards.Count == 0) return;

        var loss = -Mathf.Max(1, Mathf.FloorToInt(puzzleStatus.affection * brokenMultiplier));
        for (var i = 0; i < brokenRewards.Count; i++)
        {
            brokenRewards[i].Reward.ResourceValue = loss;
        }

        puzzleStatus.GetExpansion().AddResourceValue(
            PuzzleResourceId.AffectionTalent,
            loss * brokenRewards.Count,
            targetIsRight);
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="definition"/> should be prevented from enabling
    /// during a solo date because it is in the disabled list or relies solely on exhaustion/focus-switch triggers.
    /// </summary>
    public static bool ShouldCancelSingleDateAilment(
        AilmentDefinition definition,
        ICollection<RelativeId> extraDisabledIds = null,
        bool cancelFocusOrExhaustionOnly = true)
    {
        if (definition == null) return false;

        var id = ModInterface.Data != null
            ? definition.ModId()
            : new RelativeId(-1, definition.id);

        return ShouldCancelSingleDateAilment(id, definition.triggers, extraDisabledIds, cancelFocusOrExhaustionOnly);
    }

    /// <summary>
    /// Returns <see langword="true"/> when an ailment with <paramref name="ailmentId"/> and <paramref name="triggers"/>
    /// should be prevented from enabling during a solo date.
    /// </summary>
    public static bool ShouldCancelSingleDateAilment(
        RelativeId ailmentId,
        IReadOnlyList<AilmentTriggerSubDefinition> triggers,
        ICollection<RelativeId> extraDisabledIds = null,
        bool cancelFocusOrExhaustionOnly = true)
    {
        if (DEFAULT_DISABLED_AILMENTS.Contains(ailmentId)) return true;
        if (extraDisabledIds != null && extraDisabledIds.Contains(ailmentId)) return true;

        if (!cancelFocusOrExhaustionOnly) return false;

        if (triggers == null || triggers.Count == 0) return false;

        var hasTrigger = false;
        for (var i = 0; i < triggers.Count; i++)
        {
            var trigger = triggers[i];
            if (trigger == null) continue;

            hasTrigger = true;
            if (trigger.triggerType != AilmentTriggerType.ON_EXHAUSTION
                && trigger.triggerType != AilmentTriggerType.ON_FOCUS)
            {
                return false;
            }
        }

        return hasTrigger;
    }

    /// <summary>
    /// Captures the current global grid dimensions once and applies solo-date dimensions.
    /// </summary>
    public static void ApplyAndSaveGridDimensions(
        int cols,
        int rows,
        bool respectOverrides,
        ref bool hasSaved,
        ref int savedCols,
        ref int savedRows)
    {
        if (ModInterface.State == null) return;

        if (!hasSaved)
        {
            savedCols = ModInterface.State.PuzzleGridCols;
            savedRows = ModInterface.State.PuzzleGridRows;
            hasSaved = true;
        }

        if (!respectOverrides || (ModInterface.State.PuzzleGridColsOverride <= 0))
        {
            ModInterface.State.PuzzleGridCols = cols;
        }

        if (!respectOverrides || (ModInterface.State.PuzzleGridRowsOverride <= 0))
        {
            ModInterface.State.PuzzleGridRows = rows;
        }
    }

    /// <summary>
    /// Restores previously saved global grid dimensions if <see cref="ApplyAndSaveGridDimensions"/> was called.
    /// </summary>
    public static void RestoreGridDimensions(ref bool hasSaved, int savedCols, int savedRows)
    {
        if (!hasSaved) return;
        hasSaved = false;

        if (ModInterface.State != null)
        {
            ModInterface.State.PuzzleGridCols = savedCols;
            ModInterface.State.PuzzleGridRows = savedRows;
        }
    }
}
