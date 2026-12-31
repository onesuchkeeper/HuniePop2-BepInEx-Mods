using Hp2BaseMod;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: Smoothies and correct Talk answers grant +1 bonus token stat level.
/// </summary>
public sealed class SmoothieBlenderRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.SmoothieBlender;
    public override string Name => "Smoothie Blender";
    public override string Category => "Leveling";
    public override string ShortBadge => "LV";
    public override string Description => "Smoothies and correct Talk answers grant +1 bonus token stat level.";
    public override uint BadgeColorRgba => 0x66EE99FF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.ModifyTokenStatGain += args => args.Gain += 1;
    }
}
