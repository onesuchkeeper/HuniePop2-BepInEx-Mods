using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;

namespace RogueDate.Content.DateTypes;

/// <summary>
/// Standard Rogue Date double date encounter (both girls, HP2 rules, Wings eligible).
/// </summary>
public sealed class DoubleDateType : IRogueDateType
{
    public RelativeId Id => Ids.DateTypes.Double;
    public string Name => "Double Date";
    public RelativeId PuzzleTypeId => PuzzleStateIds.RogueDouble;
    public bool ShowInDateChoice => true;
    public int Order => 0;
    public bool IsBossEncounter => false;
    public int MinimumGoal => 50;

    public int GetBaseAffectionGoal(RogueDateGoalContext context)
    {
        var escalation = MathUtils.Max(0, context.CompletedDates) * context.GoalEscalationPerDate;
        var hmPenalty = MathUtils.Max(0, context.HighMaintenancePriorDates) * RogueBalanceConfig.HIGH_MAINTENANCE_NORMAL_GOAL_PER_DATE;
        var baseGoal = RogueBalanceConfig.BASE_DOUBLE_GOAL + escalation + hmPenalty;
        return context.BonusRound ? baseGoal + 80 : baseGoal;
    }

    public int GetBasePostDateFruitsPerGirl(RogueGirlState girlState)
    {
        var rel = girlState?.RelationshipLevel ?? 0;
        return RogueBalanceConfig.BASE_DOUBLE_POST_DATE_FRUITS
            + MathUtils.Max(0, rel) * RogueBalanceConfig.FRUITS_PER_REL_LEVEL;
    }

    public IReadOnlyList<RogueDateChoiceOption> GetChoiceOptions(RogueDateChoiceContext context)
    {
        return new[]
        {
            new RogueDateChoiceOption
            {
                Key = "BubbleDouble",
                Label = "Double Date",
                Visual = RogueBubbleVisual.Date,
                IsAvailable = true,
                TargetGirlId = RelativeId.Default,
                SingleTargetIsRight = true
            }
        };
    }

    public PuzzleSetup BuildPuzzleSetup(RogueDateLaunchContext context)
    {
        var leftId = context.Offer.LeftGirlId;
        var rightId = context.Offer.RightGirlId;
        var leftDef = ModInterface.GameData.GetGirl(leftId);
        var rightDef = ModInterface.GameData.GetGirl(rightId);

        return new PuzzleSetup
        {
            PuzzleTypeId = PuzzleTypeId,
            Location = context.Location,
            SandboxMode = true,
            PlayIntroCutscene = false,
            ReturnLocation = context.ReturnLocation,
            ReturnStatePayload = context.ReturnStatePayload,
            LeftGirl = leftDef,
            RightGirl = rightDef,
            LeftCharacterSetup = context.BuildCharacterSetup(leftId, true, context.Location),
            RightCharacterSetup = context.BuildCharacterSetup(rightId, true, context.Location),
            OnPuzzleEnded = context.OnPuzzleEnded
        };
    }

    public void LaunchInPlace(RogueDateLaunchContext context)
    {
        var setup = BuildPuzzleSetup(context);
        context.StartPuzzleInPlace(setup, context.Location, true);
    }

    public RogueDateOutcome CompleteDate(RogueDateCompleteContext context)
    {
        var outcome = new RogueDateOutcome();
        var run = context.Run;
        var left = run.GetGirl(context.LeftGirlId);
        var right = run.GetGirl(context.RightGirlId);

        if (left != null && right != null)
        {
            var bothAlreadyLevelOne = left.RelationshipLevel >= 1 && right.RelationshipLevel >= 1;
            if (bothAlreadyLevelOne && context.Catalog.AreCompatible(left.GirlId, right.GirlId))
            {
                outcome.AwardedWings = run.TryAwardWings(left.GirlId, right.GirlId);
            }

            RogueGirlState[] dated = { left, right };
            for (var i = 0; i < dated.Length; i++)
            {
                dated[i].RelationshipLevel++;
                dated[i].TimesDated++;
            }

            RogueRunManager.NotifyPassiveDateCompleted(run, dated, outcome);
        }

        return outcome;
    }

    private static class MathUtils
    {
        public static int Max(int a, int b) => a > b ? a : b;
    }
}
