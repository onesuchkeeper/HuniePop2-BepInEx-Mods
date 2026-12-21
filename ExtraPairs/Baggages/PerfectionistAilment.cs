using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs.Baggages;

/// <summary>
/// Tiffany Baggage 3: Perfectionist - Power tokens have a 50% chance to not be scored and remain on the grid.
/// </summary>
internal sealed class PerfectionistAilment : BaseBaggageAilment
{
    public PerfectionistAilment(Ailment ailment) : base(ailment) { }

    protected override void OnEnable()
    {
        AilmentManager.PreMatchReward += OnPreMatchReward;
        AilmentManager.PuzzleEnded += OnPuzzleEnded;
    }

    protected override void OnDisable()
    {
        if (AilmentManager != null)
        {
            AilmentManager.PreMatchReward -= OnPreMatchReward;
            AilmentManager.PuzzleEnded -= OnPuzzleEnded;
        }

        BaggageCoordinator.ResetMatchTracking();
    }

    private void OnPuzzleEnded(AilmentTriggerArgs.PuzzleEnded args)
    {
        BaggageCoordinator.ResetMatchTracking();
    }

    private void OnPreMatchReward(AilmentTriggerArgs.PreMatchReward args)
    {
        if (!IsNormalDate || args?.Match == null || args.OrderedSlots == null)
        {
            return;
        }

        BaggageCoordinator.CapturePreMatch(args.Match, args.StatusGirl, args.ExcludedSlots);

        var preventedAny = false;
        foreach (var slot in args.OrderedSlots)
        {
            if (slot?.token == null || !slot.token.upgraded)
            {
                continue;
            }

            if (args.ExcludedSlots.Contains(slot))
            {
                continue;
            }

            if (Random.value < 0.5f)
            {
                args.ExcludedSlots.Add(slot);
                BaggageCoordinator.RecordPreventedPowerToken(args.Match);
                preventedAny = true;
            }
        }

        if (preventedAny)
        {
            BaggageCoordinator.ReadTrigger(OwnerGirl, Ids.DialogTriggers.PerfectionistTriggered);
        }
    }
}
