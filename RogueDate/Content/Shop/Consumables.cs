using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;

namespace RogueDate.Content.Shop;

/// <summary>
/// Consumable: +6 Reserve Moves immediately.
/// </summary>
public sealed class ReserveBoostFood : IRogueConsumable
{
    public RelativeId Id => Ids.Items.FoodReserveBoost;
    public string DisplayName => "Cosmic Ration";
    public string Description => "+6 Reserve Moves immediately.";
    public int Price => RogueBalanceConfig.FOOD_PRICE;

    public void Apply(RogueRunState run)
    {
        if (run != null)
        {
            run.ReserveMoves += 6;
        }
    }
}

/// <summary>
/// Consumable: +4 In-Date Moves on the next date.
/// </summary>
public sealed class InDateBoostFood : IRogueConsumable
{
    public RelativeId Id => Ids.Items.FoodInDateBoost;
    public string DisplayName => "Energy Gel";
    public string Description => "+4 In-Date Moves on your next date.";
    public int Price => RogueBalanceConfig.FOOD_PRICE;

    public void Apply(RogueRunState run)
    {
        if (run?.NextDateModifiers != null)
        {
            run.NextDateModifiers.BonusInDateMoves += 4;
        }
    }
}

/// <summary>
/// Consumable: -20% Affection Goal on the next date.
/// </summary>
public sealed class EasyGoalFood : IRogueConsumable
{
    public RelativeId Id => Ids.Items.FoodEasyGoal;
    public string DisplayName => "Holo-Mint";
    public string Description => "-20% Affection Goal on your next date.";
    public int Price => RogueBalanceConfig.FOOD_PRICE;

    public void Apply(RogueRunState run)
    {
        if (run?.NextDateModifiers != null)
        {
            run.NextDateModifiers.EasyGoal = true;
        }
    }
}

/// <summary>
/// Consumable: Start the next date with +20 Passion and +10 Sentiment.
/// </summary>
public sealed class StartingSparkFood : IRogueConsumable
{
    public RelativeId Id => Ids.Items.FoodStartingSpark;
    public string DisplayName => "Spark Fizz";
    public string Description => "Start your next date with +20 Passion and +10 Sentiment.";
    public int Price => RogueBalanceConfig.FOOD_PRICE;

    public void Apply(RogueRunState run)
    {
        if (run?.NextDateModifiers != null)
        {
            run.NextDateModifiers.StartingPassion += 20;
            run.NextDateModifiers.StartingSentiment += 10;
        }
    }
}
