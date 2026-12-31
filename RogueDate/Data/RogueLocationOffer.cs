using System;
using Hp2BaseMod;

namespace RogueDate.Data;

/// <summary>
/// One of the 3 location + girl-pair options presented at the start of a round.
/// </summary>
[Serializable]
public sealed class RogueLocationOffer
{
    public RelativeId LocationId { get; set; }
    public RelativeId LeftGirlId { get; set; }
    public RelativeId RightGirlId { get; set; }
    public RelativeId SelectedDateTypeId { get; set; } = RelativeId.Default;
    public RelativeId SelectedTargetGirlId { get; set; } = RelativeId.Default;
    public bool SingleTargetIsRight { get; set; } = true;
    public RelativeId? RapLeftBaggageId { get; set; }
    public RelativeId? RapRightBaggageId { get; set; }
}
