using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;
using UnityEngine;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: -1 column on all puzzle grids; +25% Affection from all matches.
/// </summary>
public sealed class TightFocusRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.TightFocus;
    public override string Name => "Tight Focus";
    public override string Category => "Grid -1 Col";
    public override string ShortBadge => "-C";
    public override string Description => "-1 column on all puzzle grids; +25% Affection from all matches.";
    public override uint BadgeColorRgba => 0xFF77AAFF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.CalculateGridDimensions += args => args.ColumnDelta -= 1;
        events.PostMatchReward += OnPostMatchReward;
    }

    private static void OnPostMatchReward(RoguePuzzleMatchArgs e)
    {
        var rewards = e?.MatchArgs?.Rewards;
        if (rewards == null) return;

        for (var i = 0; i < rewards.Count; i++)
        {
            var reward = rewards[i].Reward;
            var res = reward?.TokenDefinition?.PuzzleResource;
            if (res == null || reward.ResourceValue <= 0) continue;

            if (RogueTokenResourceHelper.IsAffectionOrPrismResource(res.Id))
            {
                reward.ResourceValue += Mathf.Max(
                    1,
                    Mathf.RoundToInt(reward.ResourceValue * (RogueBalanceConfig.TIGHT_FOCUS_AFFECTION_MULT - 1f)));
            }
        }
    }
}
