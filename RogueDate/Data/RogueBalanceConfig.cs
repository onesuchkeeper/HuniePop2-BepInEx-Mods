using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Ids;
using RogueDate.Modding;

namespace RogueDate.Data;

/// <summary>
/// Centralized tunable balance constants and event-driven calculation helpers for Rogue Date.
/// </summary>
public static class RogueBalanceConfig
{
    public const int MIN_GIRL_POOL_SIZE = 6;
    public const int MIN_GAUNTLET_PAIRS = MIN_GIRL_POOL_SIZE / 2;
    public const int LOCATIONS_PER_ROUND = 3;
    public const int GIRLS_PER_LOCATION = 2;

    public const int BASE_REQUIRED_WINGS = 3;
    public const int CHALLENGE_1_REQUIRED_WINGS = 4;
    public const int RELIC_CHOICES_PER_WING = 3;

    public const int INITIAL_UNLOCKED_SLOTS = 1;
    public const int MAX_UNLOCKED_SLOTS = 4;
    public const int BAGGAGE_POOL_SIZE = 3;

    public const int STARTING_IN_DATE_MOVES = 10;
    public const int CHRONO_WATCH_BONUS_IN_DATE_MOVES = 3;
    public const int CHRONO_WATCH_IMMEDIATE_RESERVE_MOVES = 6;
    public const int BASE_STARTING_RESERVE_MOVES = 30;
    public const int CHALLENGE_2_STARTING_RESERVE_MOVES = 22;

    public const int BASE_REST_MOVES = 8;
    public const int CHALLENGE_4_REST_MOVES = 6;
    public const int ESPRESSO_REST_BONUS_MOVES = 4;

    public const int DEFAULT_DOUBLE_START_STAMINA = 3;
    public const int ESPRESSO_BONUS_START_STAMINA = 1;
    public const int COFFEE_START_STAMINA = 6;
    public const int MAX_STAMINA = 6;

    public const int DATES_PER_SHOP_RESTOCK = 3;
    public const int SHOP_STOCK_SIZE = 24;
    public const int SHOPPING_BAG_DISCOUNT_PERCENT = 25;
    public const int GOLDEN_LEDGER_DISCOUNT_PERCENT = 15;
    public const int GOLDEN_LEDGER_BONUS_FRUITS = 2;

    public const int STARTING_CURRENCY_EACH = 5;
    public const int BASE_SOLO_POST_DATE_FRUITS = 6;
    public const int BASE_DOUBLE_POST_DATE_FRUITS = 3;
    public const int FRUITS_PER_REL_LEVEL = 1;

    public const float VELVET_RIBBON_NORMAL_GOAL_MULT = 0.90f;
    public const float VELVET_RIBBON_BOSS_GOAL_MULT = 0.85f;
    public const float TIGHT_FOCUS_AFFECTION_MULT = 1.25f;
    public const float PRISM_AFFECTION_MULT = 1.35f;
    public const int PRISM_BONUS_PASSION = 2;
    public const float SPARKLING_CHARM_SPAWN_CHANCE = 0.25f;
    public const float SPARKLING_CHARM_POWER_AFFECTION_MULT = 1.35f;
    public const int STARLIGHT_BROOCH_PASSION = 15;
    public const int STARLIGHT_BROOCH_SENTIMENT = 10;

    public const int BASE_SINGLE_GOAL = 160;
    public const int BASE_DOUBLE_GOAL = 180;
    public const int BASE_BOSS_GOAL = 340;
    public const int BASE_GOAL_ESCALATION_PER_DATE = 20;
    public const int CHALLENGE_3_GOAL_ESCALATION_PER_DATE = 30;
    public const int HIGH_MAINTENANCE_NORMAL_GOAL_PER_DATE = 25;
    public const float HIGH_MAINTENANCE_BOSS_AFFECTION_MULT = 1.25f;
    public const float STAGE_FRIGHT_NORMAL_RESOURCE_MULT = 1.30f;
    public const float STAGE_FRIGHT_BOSS_RESOURCE_MULT = 0.70f;
    public const float DOUBLE_DATE_SENTIMENT_MULT = 1.35f;
    public const float DOUBLE_DATE_PASSION_MULT = 1.35f;
    public const float FOOD_EASY_GOAL_MULT = 0.80f;

    public const int SMOOTHIE_PRICE = 5;
    public const int FOOD_PRICE = 4;
    public const int DATE_GIFT_PRICE = 6;
    public const int PASSIVE_GIFT_PRICE = 8;
    public const int BONK_HAMMER_PRICE = 10;
    public const int RESERVE_MOVES_SHOP_PRICE = 6;
    public const int RESERVE_MOVES_SHOP_AMOUNT = 8;
    public const int SHOP_REMOVAL_PRICE = 7;

    public static IReadOnlyList<RelativeId> AllTokenAffectionIds { get; } = new[]
    {
        PuzzleAffectionId.Talent,
        PuzzleAffectionId.Flirtation,
        PuzzleAffectionId.Romance,
        PuzzleAffectionId.Sexuality
    };

    public static int GetRequiredWings(RogueRunState run)
    {
        RogueModInterface.EnsureBuiltInRegistered();
        var args = new RogueIntModifierArgs(run, BASE_REQUIRED_WINGS);
        RogueModInterface.Events.NotifyCalculateRequiredWings(args);
        return Math.Max(1, args.Value);
    }

    public static int GetStartingReserveMoves(RogueRunState run)
    {
        RogueModInterface.EnsureBuiltInRegistered();
        var args = new RogueIntModifierArgs(run, BASE_STARTING_RESERVE_MOVES);
        RogueModInterface.Events.NotifyCalculateStartingReserveMoves(args);
        return Math.Max(1, args.Value);
    }

    public static int GetStartingInDateMoves(RogueRunState run)
    {
        var args = new RogueIntModifierArgs(run, STARTING_IN_DATE_MOVES);
        RogueModInterface.Events.NotifyCalculateStartingInDateMoves(args);
        if (run?.NextDateModifiers != null && run.NextDateModifiers.BonusInDateMoves > 0)
        {
            args.Value += run.NextDateModifiers.BonusInDateMoves;
            args.ModifierLabels.Add($"+{run.NextDateModifiers.BonusInDateMoves} Energy Gel");
        }
        return Math.Max(1, args.Value);
    }

    public static int GetRestMoves(RogueRunState run)
    {
        var args = new RogueIntModifierArgs(run, BASE_REST_MOVES);
        RogueModInterface.Events.NotifyCalculateRestMoves(args);
        return Math.Max(1, args.Value);
    }

    public static int GetGoalEscalationPerDate(RogueRunState run)
    {
        var args = new RogueIntModifierArgs(run, BASE_GOAL_ESCALATION_PER_DATE);
        RogueModInterface.Events.NotifyCalculateGoalEscalation(args);
        return Math.Max(0, args.Value);
    }

    public static RogueDateGoalArgs CalculateDateGoal(
        RogueRunState run,
        IRogueDateType dateType,
        int roundIndex = 0,
        bool bonusRound = false,
        int highMaintenancePriorDates = 0,
        bool applyNextDateModifiers = true)
    {
        dateType ??= RogueModInterface.DateTypes.Get(DateTypes.Double);
        var completedDates = run?.CompletedDates ?? 0;
        var escalation = GetGoalEscalationPerDate(run);
        var goalContext = new RogueDateGoalContext(
            run,
            completedDates,
            roundIndex,
            bonusRound,
            highMaintenancePriorDates,
            escalation);

        var baseGoal = dateType != null
            ? dateType.GetBaseAffectionGoal(goalContext)
            : BASE_DOUBLE_GOAL + Math.Max(0, completedDates) * escalation;
        var minGoal = dateType?.MinimumGoal ?? 50;

        var args = new RogueDateGoalArgs(
            run,
            dateType,
            completedDates,
            roundIndex,
            bonusRound,
            highMaintenancePriorDates,
            baseGoal,
            minGoal);

        if (applyNextDateModifiers
            && (dateType == null || !dateType.IsBossEncounter)
            && (run?.NextDateModifiers?.EasyGoal ?? false))
        {
            args.Multiplier *= FOOD_EASY_GOAL_MULT;
            args.ModifierLabels.Add("-20% Holo-Mint");
        }

        RogueModInterface.Events.NotifyCalculateDateGoal(args);
        return args;
    }

    public static int GetDateAffectionGoal(
        RogueRunState run,
        RelativeId dateTypeId,
        int roundIndex = 0,
        bool bonusRound = false,
        int highMaintenancePriorDates = 0,
        bool applyNextDateModifiers = true)
    {
        var dateType = RogueModInterface.DateTypes.Get(dateTypeId);
        return CalculateDateGoal(run, dateType, roundIndex, bonusRound, highMaintenancePriorDates, applyNextDateModifiers)
            .ComputeFinalGoal();
    }

    public static int GetPostDateFruitCountForGirl(
        RogueRunState run,
        IRogueDateType dateType,
        RogueGirlState girlState)
    {
        if (dateType == null) return 0;
        var baseFruits = dateType.GetBasePostDateFruitsPerGirl(girlState);
        var args = new RoguePostDateFruitsArgs(run, dateType, girlState, baseFruits);
        RogueModInterface.Events.NotifyCalculatePostDateFruits(args);
        return Math.Max(0, args.FruitCount);
    }

    public static int ApplyDiscount(int basePrice, int discountPercent)
    {
        if (discountPercent <= 0) return basePrice;
        var clamped = Math.Min(90, Math.Max(0, discountPercent));
        var discounted = (int)Math.Floor(basePrice * (100 - clamped) / 100f);
        return Math.Max(1, discounted);
    }
}
