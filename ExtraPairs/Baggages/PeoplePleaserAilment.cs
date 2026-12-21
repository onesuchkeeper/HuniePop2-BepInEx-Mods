using System.Linq;
using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs.Baggages;

/// <summary>
/// Tiffany Baggage 2: People Pleaser - Sentiment, Stamina, and Passion matches on Tiffany have a 50% chance to go to her date instead.
/// </summary>
internal sealed class PeoplePleaserAilment : BaseBaggageAilment
{
    public PeoplePleaserAilment(Ailment ailment) : base(ailment) { }

    protected override void OnEnable()
    {
        AilmentManager.PostMatchReward += OnPostMatchReward;
    }

    protected override void OnDisable()
    {
        if (AilmentManager != null)
        {
            AilmentManager.PostMatchReward -= OnPostMatchReward;
        }
    }

    private void OnPostMatchReward(AilmentTriggerArgs.PostMatchReward args)
    {
        if (!IsNormalDate || args?.Rewards == null || args.StatusGirl != OwnerGirl)
        {
            return;
        }

        if (OtherGirl == null || OtherGirl.girlDefinition == null || (Plugin.HasSingleDate && SingleDateBridge.IsCurrentDateSingle()))
        {
            return;
        }

        if (!args.Rewards.Any(entry => IsRedirectable(entry.Reward)))
        {
            return;
        }

        if (Random.value >= 0.5f)
        {
            return;
        }

        for (var i = 0; i < args.Rewards.Count; i++)
        {
            var entry = args.Rewards[i];
            if (!IsRedirectable(entry.Reward) || entry.Reward is not TokenPuzzleReward tokenReward)
            {
                continue;
            }

            var clone = new TokenPuzzleReward(tokenReward.TokenDefinition, tokenReward.ResourceValue, OtherGirl)
            {
                ZeroedValue = tokenReward.ZeroedValue,
                ReplaceDefinition = tokenReward.ReplaceDefinition,
                ReplaceUpgraded = tokenReward.ReplaceUpgraded,
                FruitDefinition = tokenReward.FruitDefinition
            };

            args.Rewards[i] = (entry.Slot, clone);
        }
    }

    private static bool IsRedirectable(IPuzzleReward reward)
    {
        if (reward == null || reward.ResourceValue <= 0)
        {
            return false;
        }

        var resourceId = reward.TokenDefinition?.PuzzleResource?.Id;
        return resourceId == PuzzleResourceId.Sentiment
            || resourceId == PuzzleResourceId.Stamina
            || resourceId == PuzzleResourceId.Passion;
    }
}
