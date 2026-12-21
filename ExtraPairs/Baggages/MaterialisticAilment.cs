using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs.Baggages;

/// <summary>
/// Audrey Baggage 2: Materialistic - Audrey earns 50% affection until given a date gift.
/// </summary>
internal sealed class MaterialisticAilment : BaseBaggageAilment
{
    public MaterialisticAilment(Ailment ailment) : base(ailment) { }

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

        if (OwnerGirl.GiftGivenCount() > 0)
        {
            return;
        }

        foreach (var entry in args.Rewards)
        {
            var reward = entry.Reward;
            if (reward?.TokenDefinition?.PuzzleResource is PuzzleResourceAffection && reward.ResourceValue > 0)
            {
                reward.ResourceValue = Mathf.Max(1, Mathf.RoundToInt(reward.ResourceValue * 0.5f));
            }
        }
    }
}
