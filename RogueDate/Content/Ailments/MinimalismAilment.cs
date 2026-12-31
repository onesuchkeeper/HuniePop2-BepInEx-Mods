using System;
using System.Collections.Generic;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using RogueDate.Ids;
using RogueDate.States;

namespace RogueDate.Content.Ailments;

/// <summary>
/// Replaces Beli's first baggage item (when HuniePop Ultimate is installed) with Minimalism:
/// makes the active puzzle grid 1 column narrower whenever enabled in a non-bonus round.
/// </summary>
public sealed class MinimalismAilment : IScriptedAilment
{
    private const int VANILLA_MIN_GRID_COLS = 4;

    private readonly Ailment _ailment;
    private ExpandedAilmentManager _ailmentManager;
    private bool _appliedVanillaDelta;

    public static void Register()
    {
        if (ExternalIds.HpuSourceId < 0 || ExternalIds.BeliBaggage1 == RelativeId.Default)
        {
            return;
        }

        var id = ExternalIds.BeliBaggage1;
        ModInterface.DataMod.AddDataMod(new ItemDataMod(id, InsertStyle.replace, loadPriority: 100)
        {
            ItemName = "Minimalism",
            ItemDescription = "Makes the puzzle grid 1 column narrower.",
            AilmentDefinitionID = id
        });

        ModInterface.DataMod.AddDataMod(new AilmentDataMod(id, InsertStyle.replace, loadPriority: 100)
        {
            Name = "Minimalism",
            ItemDefinitionID = id,
            ScriptedAilmentFactory = ailment => new MinimalismAilment(ailment)
        });
    }

    private MinimalismAilment(Ailment ailment)
    {
        _ailment = ailment;
    }

    public void Enable(ExpandedAilmentManager ailmentManager, object owner = null)
    {
        _ailmentManager = ailmentManager;

        // Inside RogueDate, PuzzleStateRogueBase.ApplyGridDimensions computes exact round dimensions.
        if (PuzzleStateRogueBase.ActiveInstance != null) return;

        if (!_appliedVanillaDelta && ModInterface.State != null && ModInterface.State.PuzzleGridCols > VANILLA_MIN_GRID_COLS)
        {
            _appliedVanillaDelta = true;
            ModInterface.State.PuzzleGridCols = Math.Max(VANILLA_MIN_GRID_COLS, ModInterface.State.PuzzleGridCols - 1);
            var grid = Game.Session?.Puzzle?.puzzleGrid?.GetExpansion();
            grid?.SyncDimensionsBetweenRounds();
        }
    }

    public void Disable()
    {
        _ailmentManager = null;

        if (_appliedVanillaDelta && ModInterface.State != null)
        {
            _appliedVanillaDelta = false;
            ModInterface.State.PuzzleGridCols += 1;
        }
    }

    /// <summary>
    /// Returns the grid column delta contributed by Minimalism ailments active in <paramref name="status"/>.
    /// </summary>
    public static int GetColumnDeltaForStatus(PuzzleStatus status)
    {
        if (status == null || status.bonusRound) return 0;

        var minimalismId = ExternalIds.BeliBaggage1;
        if (minimalismId == RelativeId.Default) return 0;

        var delta = 0;
        if (HasMinimalismAilment(status.girlStatusLeft?.ailments, minimalismId)) delta--;
        if (HasMinimalismAilment(status.girlStatusRight?.ailments, minimalismId)) delta--;
        return delta;
    }

    /// <summary>
    /// Computes the expected column delta for an upcoming round configured by <paramref name="leftSetup"/> and <paramref name="rightSetup"/>.
    /// </summary>
    public static int GetColumnDeltaForSetup(PuzzleCharacterSetup leftSetup, PuzzleCharacterSetup rightSetup)
    {
        var minimalismId = ExternalIds.BeliBaggage1;
        if (minimalismId == RelativeId.Default) return 0;

        var delta = 0;
        if (HasMinimalismItem(leftSetup?.SpecificBaggageItems, minimalismId)) delta--;
        if (HasMinimalismItem(rightSetup?.SpecificBaggageItems, minimalismId)) delta--;
        return delta;
    }

    private static bool HasMinimalismAilment(IList<Ailment> ailments, RelativeId minimalismId)
    {
        if (ailments == null) return false;
        for (var i = 0; i < ailments.Count; i++)
        {
            var def = ailments[i]?.definition;
            if (def != null && def.ModId() == minimalismId)
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasMinimalismItem(IList<ItemDefinition> items, RelativeId minimalismId)
    {
        if (items == null) return false;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item != null && item.ModId() == minimalismId)
            {
                return true;
            }
        }
        return false;
    }
}
