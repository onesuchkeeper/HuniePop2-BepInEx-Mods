using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: -10% Affection Goal on regular dates and -15% Affection Goal in the Nymphojinn Gauntlet.
/// </summary>
public sealed class VelvetRibbonRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.VelvetRibbon;
    public override string Name => "Velvet Ribbon";
    public override string Category => "Goal Reduction";
    public override string ShortBadge => "-G";
    public override string Description => "-10% Affection Goal on regular dates and -15% Affection Goal in the Nymphojinn Gauntlet.";
    public override uint BadgeColorRgba => 0xAA88FFFF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.CalculateDateGoal += args =>
        {
            var isBoss = args.DateType?.IsBossEncounter ?? false;
            var mult = isBoss
                ? RogueBalanceConfig.VELVET_RIBBON_BOSS_GOAL_MULT
                : RogueBalanceConfig.VELVET_RIBBON_NORMAL_GOAL_MULT;
            args.Multiplier *= mult;
            var pct = isBoss ? 15 : 10;
            args.ModifierLabels.Add($"-{pct}% {Name}");
        };
    }
}
