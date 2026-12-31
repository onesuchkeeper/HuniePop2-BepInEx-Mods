using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: Start every date with +15 Passion and +10 Sentiment on active girls.
/// </summary>
public sealed class StarlightBroochRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.StarlightBrooch;
    public override string Name => "Starlight Brooch";
    public override string Category => "Opening Boost";
    public override string ShortBadge => "SB";
    public override string Description => "Start every date with +15 Passion and +10 Sentiment on active girls.";
    public override uint BadgeColorRgba => 0xFF88DDFF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.ModifyCharacterSetup += args =>
        {
            if (args?.CharacterSetup == null) return;
            args.CharacterSetup.InitialPassion += RogueBalanceConfig.STARLIGHT_BROOCH_PASSION;
            args.CharacterSetup.InitialSentiment += RogueBalanceConfig.STARLIGHT_BROOCH_SENTIMENT;
        };
    }
}
