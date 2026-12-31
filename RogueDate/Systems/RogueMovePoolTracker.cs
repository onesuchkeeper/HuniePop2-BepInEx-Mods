using System;

namespace RogueDate.Systems;

/// <summary>
/// Tracks Rogue Date's two-pool move economy during a puzzle round:
/// In-Date moves are spent first and receive all Joy gains (uncapped),
/// and Reserve moves are drawn only after In-Date moves reach zero.
/// </summary>
public sealed class RogueMovePoolTracker
{
    public int InDateMoves { get; private set; }
    public int ReserveMoves { get; private set; }

    public int TotalMoves => InDateMoves + ReserveMoves;

    public RogueMovePoolTracker(int startingInDateMoves, int startingReserveMoves)
    {
        InDateMoves = Math.Max(0, startingInDateMoves);
        ReserveMoves = Math.Max(0, startingReserveMoves);
    }

    public void ResetForNextRound(int startingInDateMoves)
    {
        InDateMoves = Math.Max(0, startingInDateMoves);
    }

    public void ApplyDelta(int delta)
    {
        if (delta == 0) return;

        if (delta < 0)
        {
            var spend = -delta;
            var fromInDate = Math.Min(InDateMoves, spend);
            InDateMoves -= fromInDate;
            var fromReserve = spend - fromInDate;
            ReserveMoves = Math.Max(0, ReserveMoves - fromReserve);
            return;
        }

        InDateMoves += delta;
    }
}
