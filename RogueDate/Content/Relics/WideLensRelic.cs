using Hp2BaseMod;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: +1 column on all puzzle grids.
/// </summary>
public sealed class WideLensRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.WideLens;
    public override string Name => "Wide Lens";
    public override string Category => "Grid +1 Col";
    public override string ShortBadge => "+C";
    public override string Description => "+1 column on all puzzle grids.";
    public override uint BadgeColorRgba => 0x44C8FFFF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.CalculateGridDimensions += args => args.ColumnDelta += 1;
    }
}
