using System.Linq;
using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs.Baggages;

/// <summary>
/// Audrey Baggage 1: Mega Bitch - Audrey loses 5% Passion whenever sentiment is matched on her or her date.
/// </summary>
internal sealed class MegaBitchAilment : BaseBaggageAilment
{
    public MegaBitchAilment(Ailment ailment) : base(ailment) { }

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
        if (!IsNormalDate || args?.Rewards == null)
        {
            return;
        }

        var hasSentimentReward = args.Rewards.Any(entry =>
            entry.Reward?.TokenDefinition?.PuzzleResource?.Id == PuzzleResourceId.Sentiment
            && entry.Reward.ResourceValue > 0);

        if (!hasSentimentReward)
        {
            return;
        }

        PuzzleStatus?.AddResourceValue(PuzzleResourceId.Passion, -5, OwnerGirl.altGirl);

        var energyDef = Game.Data.Tokens.GetByResourceType(PuzzleResourceType.PASSION)?.energyDefinition;
        var doll = Game.Session?.gameCanvas?.GetDoll(OwnerGirl.altGirl);
        if (energyDef != null && doll != null && Game.Session?.Gift?.energyTrailPrefab != null)
        {
            var trail = Object.Instantiate(Game.Session.Gift.energyTrailPrefab);
            trail.Init(EnergyTrailFormat.START_AND_END, energyDef, null, doll, "-5% Passion");
        }

        Game.Session?.Puzzle?.puzzleStatus?.CheckChanges();
    }
}
