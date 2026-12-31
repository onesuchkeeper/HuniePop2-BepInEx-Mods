using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;

namespace RogueDate.Content.Actions;

/// <summary>
/// Round action: Rest to recover shared Reserve Moves before entering the shop.
/// </summary>
public sealed class RestAction : IRogueAction
{
    public RelativeId Id => Ids.Actions.Rest;
    public int Order => 0;

    public IEnumerable<RogueActionChoice> GetChoices(RogueActionContext context)
    {
        var restGain = RogueBalanceConfig.GetRestMoves(context.Run);
        yield return new RogueActionChoice
        {
            Key = "ActRest",
            Label = "Rest",
            Tooltip = $"Rest\n+{restGain} Reserve Moves",
            Visual = RogueBubbleVisual.Rest,
            IsAvailable = true,
            Execute = exec =>
            {
                RogueRunManager.ApplyRest(exec.Run);
                exec.ProceedToShop();
                exec.SpawnRestMovesEnergy(exec.BubbleWorldPosition, restGain);
            }
        };
    }
}
