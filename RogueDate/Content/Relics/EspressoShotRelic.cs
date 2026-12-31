using System;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: Double dates start with +1 Stamina per girl, and Rest grants +4 extra Reserve Moves.
/// </summary>
public sealed class EspressoShotRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.EspressoShot;
    public override string Name => "Espresso Shot";
    public override string Category => "Stamina & Rest";
    public override string ShortBadge => "ST";
    public override string Description => "Double dates start with +1 Stamina per girl, and Rest grants +4 extra Reserve Moves.";
    public override uint BadgeColorRgba => 0xD49466FF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.CalculateRestMoves += args =>
        {
            args.Value += RogueBalanceConfig.ESPRESSO_REST_BONUS_MOVES;
            args.ModifierLabels.Add($"+{RogueBalanceConfig.ESPRESSO_REST_BONUS_MOVES} {Name}");
        };

        events.CalculateStartingStamina += args =>
        {
            if (args.OverriddenByPassive) return;
            args.Stamina = Math.Min(args.MaxStamina, args.Stamina + RogueBalanceConfig.ESPRESSO_BONUS_START_STAMINA);
        };
    }
}
