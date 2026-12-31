using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using RogueDate.Data;
using RogueDate.Ids;
using UnityEngine;

namespace RogueDate.Content.Ailments;

/// <summary>
/// Stage Fright (Design Doc 5.1):
/// Grants bonus Sentiment and Passion on normal dates, but reduces them in the Nymphojinn Gauntlet.
/// </summary>
internal sealed class StageFrightAilment : IScriptedAilment
{
    private ExpandedAilmentManager _ailmentManager;
    private Ailment _ailment;

    public static void Register()
    {
        ModInterface.DataMod.AddDataMod(new AilmentDataMod(Ids.Ailments.StageFright, InsertStyle.replace)
        {
            Name = "Stage Fright",
            EnableType = AilmentEnableType.NONE,
            ScriptedAilmentFactory = ailment => new StageFrightAilment(ailment)
        });
    }

    private StageFrightAilment(Ailment ailment)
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
        var dateType = States.PuzzleStateRogueBase.ActiveInstance?.DateType;
        if (dateType == null) return;

        var isBoss = dateType.IsBossEncounter;

        var statusGirl = args.StatusGirl;
        if (statusGirl == null || !HasThisAilment(statusGirl)) return;

        var mult = isBoss
            ? RogueBalanceConfig.STAGE_FRIGHT_BOSS_RESOURCE_MULT
            : RogueBalanceConfig.STAGE_FRIGHT_NORMAL_RESOURCE_MULT;

        var sentimentDelta = 0;
        var passionDelta = 0;

        for (var i = 0; i < args.Rewards.Count; i++)
        {
            var entry = args.Rewards[i];
            var resId = entry.Reward?.TokenDefinition?.PuzzleResource?.Id;
            if (!resId.HasValue) continue;

            var baseVal = entry.Reward.ResourceValue;
            if (baseVal <= 0) continue;

            if (resId.Value == PuzzleResourceId.Sentiment)
            {
                var newVal = Mathf.Max(1, Mathf.RoundToInt(baseVal * mult));
                var diff = newVal - baseVal;
                entry.Reward.ResourceValue = newVal;
                sentimentDelta += diff;
            }
            else if (resId.Value == PuzzleResourceId.Passion)
            {
                var newVal = Mathf.Max(1, Mathf.RoundToInt(baseVal * mult));
                var diff = newVal - baseVal;
                entry.Reward.ResourceValue = newVal;
                passionDelta += diff;
            }
        }

        var statusExp = Game.Session.Puzzle.puzzleStatus.GetExpansion();
        if (sentimentDelta != 0)
        {
            statusExp.AddResourceValue(PuzzleResourceId.Sentiment, sentimentDelta, statusGirl.altGirl);
        }
        if (passionDelta != 0)
        {
            statusExp.AddResourceValue(PuzzleResourceId.Passion, passionDelta, statusGirl.altGirl);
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
