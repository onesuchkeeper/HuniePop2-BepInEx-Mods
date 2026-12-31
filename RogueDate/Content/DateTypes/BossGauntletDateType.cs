using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;

namespace RogueDate.Content.DateTypes;

/// <summary>
/// Rogue Date Nymphojinn Gauntlet encounter type (3+ consecutive double dates followed by Moxie &amp; Jewn).
/// </summary>
public sealed class BossGauntletDateType : IRogueDateType
{
    public RelativeId Id => Ids.DateTypes.BossGauntlet;
    public string Name => "Nymphojinn Gauntlet";
    public RelativeId PuzzleTypeId => PuzzleStateIds.RogueBoss;
    public bool ShowInDateChoice => false;
    public int Order => 100;
    public bool IsBossEncounter => true;
    public int MinimumGoal => 100;

    public int GetBaseAffectionGoal(RogueDateGoalContext context)
    {
        var escalation = Math.Max(0, context.CompletedDates) * (context.GoalEscalationPerDate / 2);
        var roundStep = Math.Max(0, context.RoundIndex) * 35;
        var baseGoal = RogueBalanceConfig.BASE_BOSS_GOAL + escalation + roundStep;
        return context.BonusRound ? baseGoal + 120 : baseGoal;
    }

    public int GetBasePostDateFruitsPerGirl(RogueGirlState girlState) => 0;

    public IReadOnlyList<RogueDateChoiceOption> GetChoiceOptions(RogueDateChoiceContext context)
        => Array.Empty<RogueDateChoiceOption>();

    public PuzzleSetup BuildPuzzleSetup(RogueDateLaunchContext context) => null;

    public void LaunchInPlace(RogueDateLaunchContext context)
    {
    }

    public RogueDateOutcome CompleteDate(RogueDateCompleteContext context) => new();
}
