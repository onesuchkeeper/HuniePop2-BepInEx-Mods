using System;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using RogueDate.Data;
using RogueDate.Ids;
using UnityEngine;

namespace RogueDate.Content.Ailments;

/// <summary>
/// High Maintenance (Design Doc 5.1):
/// Harder to date after each completed date with her (+affection goal scaling),
/// but grants a bonus Affection multiplier during the Nymphojinn Gauntlet.
/// </summary>
internal sealed class HighMaintenanceAilment : IScriptedAilment
{
    private ExpandedAilmentManager _ailmentManager;
    private Ailment _ailment;

    public static void Register()
    {
        ModInterface.DataMod.AddDataMod(new AilmentDataMod(Ids.Ailments.HighMaintenance, InsertStyle.replace)
        {
            Name = "High Maintenance",
            EnableType = AilmentEnableType.NONE,
            ScriptedAilmentFactory = ailment => new HighMaintenanceAilment(ailment)
        });
    }

    private HighMaintenanceAilment(Ailment ailment)
    {
        _ailment = ailment;
    }

    public void Enable(ExpandedAilmentManager ailmentManager, object owner = null)
    {
        _ailmentManager = ailmentManager;
        _ailmentManager.PostMatchReward += On_PostMatchReward;
    }

    public void Disable()
    {
        if (_ailmentManager != null)
        {
            _ailmentManager.PostMatchReward -= On_PostMatchReward;
            _ailmentManager = null;
        }
    }

    private void On_PostMatchReward(AilmentTriggerArgs.PostMatchReward args)
    {
        if (args?.Rewards == null) return;
        var activePuzzle = States.PuzzleStateRogueBase.ActiveInstance;
        if (activePuzzle?.DateType == null || !activePuzzle.DateType.IsBossEncounter) return;

        var statusGirl = args.StatusGirl;
        if (statusGirl == null || !HasThisAilment(statusGirl)) return;

        var bonusTotal = 0;
        for (var i = 0; i < args.Rewards.Count; i++)
        {
            var entry = args.Rewards[i];
            if (entry.Reward?.TokenDefinition?.PuzzleResource is not PuzzleResourceAffection) continue;
            var baseVal = entry.Reward.ResourceValue;
            if (baseVal <= 0) continue;

            var extra = Mathf.Max(1, Mathf.RoundToInt(baseVal * (RogueBalanceConfig.HIGH_MAINTENANCE_BOSS_AFFECTION_MULT - 1f)));
            entry.Reward.ResourceValue = baseVal + extra;
            bonusTotal += extra;
        }

        if (bonusTotal > 0)
        {
            Game.Session.Puzzle.puzzleStatus.GetExpansion().AddResourceValue(
                PuzzleResourceId.AffectionTalent,
                bonusTotal,
                statusGirl.altGirl);
        }
    }

    private bool HasThisAilment(PuzzleStatusGirl girlStatus)
    {
        if (girlStatus?.ailments == null || _ailment == null) return false;
        for (var i = 0; i < girlStatus.ailments.Count; i++)
        {
            if (ReferenceEquals(girlStatus.ailments[i], _ailment)) return true;
        }
        return false;
    }
}
