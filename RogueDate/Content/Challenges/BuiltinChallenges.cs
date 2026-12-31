using System;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Challenges;

/// <summary>
/// Challenge 1: Require 4 Winged Pairs instead of 3.
/// </summary>
public sealed class FourWingsChallenge : IRogueChallenge
{
    public RelativeId Id => Ids.Challenges.FourWings;
    public int Order => 1;
    public string Name => "Challenge 1";
    public string ShortBadge => "C1";
    public string Description => "Challenge 1: Wings required from 4 pairs (instead of 3).";

    public bool IsUnlocked(RogueProfileData profile) => profile != null && profile.RunsCompleted > 0;

    public void Subscribe(RogueEventSubscription events)
    {
        events.CalculateRequiredWings += args =>
            args.Value = Math.Max(args.Value, RogueBalanceConfig.CHALLENGE_1_REQUIRED_WINGS);
    }
}

/// <summary>
/// Challenge 2: Start with 22 Reserve Moves instead of 30.
/// </summary>
public sealed class LeanReservesChallenge : IRogueChallenge
{
    public RelativeId Id => Ids.Challenges.LeanReserves;
    public int Order => 2;
    public string Name => "Challenge 2";
    public string ShortBadge => "C2";
    public string Description => $"Challenge 2: Start with {RogueBalanceConfig.CHALLENGE_2_STARTING_RESERVE_MOVES} Reserve Moves (instead of {RogueBalanceConfig.BASE_STARTING_RESERVE_MOVES}).";

    public bool IsUnlocked(RogueProfileData profile)
        => profile != null && profile.RunsCompleted > 0 && profile.HasClearedChallenge(Ids.Challenges.FourWings);

    public void Subscribe(RogueEventSubscription events)
    {
        events.CalculateStartingReserveMoves += args =>
            args.Value = Math.Min(args.Value, RogueBalanceConfig.CHALLENGE_2_STARTING_RESERVE_MOVES);
    }
}

/// <summary>
/// Challenge 3: Affection goals escalate faster (+30 per date).
/// </summary>
public sealed class SteepEscalationChallenge : IRogueChallenge
{
    public RelativeId Id => Ids.Challenges.SteepEscalation;
    public int Order => 3;
    public string Name => "Challenge 3";
    public string ShortBadge => "C3";
    public string Description => "Challenge 3: Affection goals escalate faster (+30 per date).";

    public bool IsUnlocked(RogueProfileData profile)
        => profile != null && profile.RunsCompleted > 0 && profile.HasClearedChallenge(Ids.Challenges.LeanReserves);

    public void Subscribe(RogueEventSubscription events)
    {
        events.CalculateGoalEscalation += args =>
            args.Value = Math.Max(args.Value, RogueBalanceConfig.CHALLENGE_3_GOAL_ESCALATION_PER_DATE);
    }
}

/// <summary>
/// Challenge 4: Rest restores 8 Reserve Moves instead of 12.
/// </summary>
public sealed class ShortRestChallenge : IRogueChallenge
{
    public RelativeId Id => Ids.Challenges.ShortRest;
    public int Order => 4;
    public string Name => "Challenge 4";
    public string ShortBadge => "C4";
    public string Description => $"Challenge 4: Rest restores {RogueBalanceConfig.CHALLENGE_4_REST_MOVES} Reserve Moves (instead of {RogueBalanceConfig.BASE_REST_MOVES}).";

    public bool IsUnlocked(RogueProfileData profile)
        => profile != null && profile.RunsCompleted > 0 && profile.HasClearedChallenge(Ids.Challenges.SteepEscalation);

    public void Subscribe(RogueEventSubscription events)
    {
        events.CalculateRestMoves += args =>
            args.Value -= RogueBalanceConfig.BASE_REST_MOVES - RogueBalanceConfig.CHALLENGE_4_REST_MOVES;
    }
}
