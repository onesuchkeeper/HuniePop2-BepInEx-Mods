using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;
using UnityEngine;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: +25% chance to spawn Power Tokens on matches, and Power Token matches grant +35% Affection.
/// </summary>
public sealed class SparklingCharmRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.SparklingCharm;
    public override string Name => "Sparkling Charm";
    public override string Category => "Power Tokens";
    public override string ShortBadge => "PW";
    public override string Description => "+25% chance to spawn Power Tokens on matches, and Power Token matches grant +35% Affection.";
    public override uint BadgeColorRgba => 0xFFEE66FF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.PostMatchReward += OnPostMatchReward;
    }

    private static void OnPostMatchReward(RoguePuzzleMatchArgs e)
    {
        var rewards = e?.MatchArgs?.Rewards;
        if (rewards == null || rewards.Count < 3) return;

        TokenDefinition firstAffectionTokenDef = null;
        var matchedUpgradedAffection = false;

        for (var i = 0; i < rewards.Count; i++)
        {
            var entry = rewards[i];
            var res = entry.Reward?.TokenDefinition?.PuzzleResource;
            if (res == null) continue;

            if (RogueTokenResourceHelper.IsAffectionOrPrismResource(res.Id))
            {
                firstAffectionTokenDef ??= entry.Reward.TokenDefinition?.Core;
                if (entry.Slot?.token?.upgraded == true)
                {
                    matchedUpgradedAffection = true;
                }
            }
        }

        if (firstAffectionTokenDef == null) return;

        if (matchedUpgradedAffection)
        {
            for (var i = 0; i < rewards.Count; i++)
            {
                var reward = rewards[i].Reward;
                var res = reward?.TokenDefinition?.PuzzleResource;
                if (res == null || reward.ResourceValue <= 0) continue;

                if (RogueTokenResourceHelper.IsAffectionOrPrismResource(res.Id))
                {
                    reward.ResourceValue += Mathf.Max(
                        1,
                        Mathf.RoundToInt(reward.ResourceValue * (RogueBalanceConfig.SPARKLING_CHARM_POWER_AFFECTION_MULT - 1f)));
                }
            }
        }

        if (rewards[0].Reward.ReplaceDefinition == null
            && Game.Session?.Puzzle?.puzzleStatus?.bonusRound != true
            && Random.value <= RogueBalanceConfig.SPARKLING_CHARM_SPAWN_CHANCE)
        {
            rewards[0].Reward.ReplaceDefinition = firstAffectionTokenDef;
            rewards[0].Reward.ReplaceUpgraded = true;
        }
    }
}
