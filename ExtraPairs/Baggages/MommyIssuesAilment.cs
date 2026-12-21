using Hp2BaseMod;

namespace ExtraPairs.Baggages;

/// <summary>
/// Tiffany Baggage 1: Mommy Issues - Romance tokens also count as Tiffany's least desired affection type.
/// </summary>
internal sealed class MommyIssuesAilment : BaseBaggageAilment
{
    public MommyIssuesAilment(Ailment ailment) : base(ailment) { }

    protected override void OnEnable()
    {
        AilmentManager.PreAffectionMatchReward += OnPreAffectionMatchReward;
    }

    protected override void OnDisable()
    {
        if (AilmentManager != null)
        {
            AilmentManager.PreAffectionMatchReward -= OnPreAffectionMatchReward;
        }
    }

    private void OnPreAffectionMatchReward(AilmentTriggerArgs.PreAffectionMatchReward args)
    {
        if (!IsNormalDate || args == null || args.StatusGirl != OwnerGirl)
        {
            return;
        }

        if (args.AffectionId == PuzzleAffectionId.Romance)
        {
            args.IsLeastFav = true;
        }
    }
}
