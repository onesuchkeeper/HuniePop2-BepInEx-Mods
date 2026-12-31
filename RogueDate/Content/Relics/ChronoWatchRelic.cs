using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: +3 Starting In-Date Moves on every date, and +6 Reserve Moves immediately on acquisition.
/// </summary>
public sealed class ChronoWatchRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.ChronoWatch;
    public override string Name => "Chrono Watch";
    public override string Category => "Moves";
    public override string ShortBadge => "+M";
    public override string Description => "+3 Starting In-Date Moves on every date, and +6 Reserve Moves immediately.";
    public override uint BadgeColorRgba => 0x66E6FFFF;

    public override void OnAcquired(RogueRunState run)
    {
        if (run != null)
        {
            run.ReserveMoves += RogueBalanceConfig.CHRONO_WATCH_IMMEDIATE_RESERVE_MOVES;
        }
    }

    public override void Subscribe(RogueEventSubscription events)
    {
        events.CalculateStartingInDateMoves += args =>
        {
            args.Value += RogueBalanceConfig.CHRONO_WATCH_BONUS_IN_DATE_MOVES;
            args.ModifierLabels.Add($"+{RogueBalanceConfig.CHRONO_WATCH_BONUS_IN_DATE_MOVES} {Name}");
        };
    }
}
