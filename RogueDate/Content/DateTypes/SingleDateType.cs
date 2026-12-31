using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;

namespace RogueDate.Content.DateTypes;

/// <summary>
/// Rogue Date solo date encounter (HP1 rules: 8x8 grid, no stamina, Broken Hearts reduce Affection,
/// optional post-date removal of one girl from the location).
/// </summary>
public sealed class SingleDateType : IRogueDateType
{
    public RelativeId Id => Ids.DateTypes.Single;
    public string Name => "Solo Date";
    public RelativeId PuzzleTypeId => PuzzleStateIds.RogueSingle;
    public bool ShowInDateChoice => true;
    public int Order => 1;
    public bool IsBossEncounter => false;
    public int MinimumGoal => 50;

    public int GetBaseAffectionGoal(RogueDateGoalContext context)
    {
        var escalation = Math.Max(0, context.CompletedDates) * context.GoalEscalationPerDate;
        var hmPenalty = Math.Max(0, context.HighMaintenancePriorDates) * RogueBalanceConfig.HIGH_MAINTENANCE_NORMAL_GOAL_PER_DATE;
        return RogueBalanceConfig.BASE_SINGLE_GOAL + escalation + hmPenalty;
    }

    public int GetBasePostDateFruitsPerGirl(RogueGirlState girlState)
    {
        var rel = girlState?.RelationshipLevel ?? 0;
        return RogueBalanceConfig.BASE_SOLO_POST_DATE_FRUITS
            + Math.Max(0, rel) * RogueBalanceConfig.FRUITS_PER_REL_LEVEL;
    }

    public IReadOnlyList<RogueDateChoiceOption> GetChoiceOptions(RogueDateChoiceContext context)
    {
        var offer = context.Offer;
        var leftName = context.LeftMeta?.Name ?? "Left";
        var rightName = context.RightMeta?.Name ?? "Right";

        return new[]
        {
            new RogueDateChoiceOption
            {
                Key = "BubbleSoloLeft",
                Label = $"Solo Date\n{leftName}",
                Visual = RogueBubbleVisual.SoloDate,
                IsAvailable = true,
                TargetGirlId = offer.LeftGirlId,
                SingleTargetIsRight = false
            },
            new RogueDateChoiceOption
            {
                Key = "BubbleSoloRight",
                Label = $"Solo Date\n{rightName}",
                Visual = RogueBubbleVisual.SoloDate,
                IsAvailable = true,
                TargetGirlId = offer.RightGirlId,
                SingleTargetIsRight = true
            }
        };
    }

    public PuzzleSetup BuildPuzzleSetup(RogueDateLaunchContext context)
    {
        var targetIsRight = ResolveTargetIsRight(context.Offer, context.ChosenOption);
        var chosenId = targetIsRight ? context.Offer.RightGirlId : context.Offer.LeftGirlId;
        var chosenDef = ModInterface.GameData.GetGirl(chosenId);

        var setup = new PuzzleSetup
        {
            PuzzleTypeId = PuzzleTypeId,
            Location = context.Location,
            SandboxMode = true,
            PlayIntroCutscene = false,
            ReturnLocation = context.ReturnLocation,
            ReturnStatePayload = context.ReturnStatePayload,
            SingleGirl = chosenDef,
            OnPuzzleEnded = context.OnPuzzleEnded
        };

        var charSetup = context.BuildCharacterSetup(chosenId, true, context.Location);
        if (targetIsRight)
        {
            setup.RightCharacterSetup = charSetup;
        }
        else
        {
            setup.LeftCharacterSetup = charSetup;
        }

        return setup;
    }

    public void LaunchInPlace(RogueDateLaunchContext context)
    {
        var targetIsRight = ResolveTargetIsRight(context.Offer, context.ChosenOption);
        var setup = BuildPuzzleSetup(context);
        context.PlaySoloValedictionAndSlideOut(targetIsRight, () =>
            context.StartPuzzleInPlace(setup, context.Location, targetIsRight));
    }

    public RogueDateOutcome CompleteDate(RogueDateCompleteContext context)
    {
        var outcome = new RogueDateOutcome();
        var run = context.Run;
        var left = run.GetGirl(context.LeftGirlId);
        var right = run.GetGirl(context.RightGirlId);

        var target = context.SelectedTargetGirlId.HasValue
            && context.SelectedTargetGirlId.Value != RelativeId.Default
            ? run.GetGirl(context.SelectedTargetGirlId.Value)
            : (context.SingleTargetIsRight ? right : left);

        if (target != null)
        {
            target.RelationshipLevel++;
            target.TimesDated++;
            RogueRunManager.NotifyPassiveDateCompleted(run, new[] { target }, outcome);
        }

        var canRemoveLeft = left != null
            && !left.Removed
            && RogueWinnabilityGuard.CanRemoveGirl(run, context.Catalog, left.GirlId, out _);
        var canRemoveRight = right != null
            && !right.Removed
            && RogueWinnabilityGuard.CanRemoveGirl(run, context.Catalog, right.GirlId, out _);

        outcome.CanChooseSoloRemoval = canRemoveLeft || canRemoveRight;
        if (outcome.CanChooseSoloRemoval)
        {
            outcome.NextPhaseId = Ids.Phases.PostSoloRemoval;
        }

        return outcome;
    }

    private static bool ResolveTargetIsRight(RogueLocationOffer offer, RogueDateChoiceOption option)
    {
        if (option != null)
        {
            if (option.TargetGirlId != RelativeId.Default && offer != null)
            {
                return option.TargetGirlId == offer.RightGirlId;
            }
            return option.SingleTargetIsRight;
        }

        return offer?.SingleTargetIsRight ?? true;
    }
}
