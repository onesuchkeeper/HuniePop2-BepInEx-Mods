using System;
using System.Collections.Generic;

namespace RogueDate.Modding;

internal sealed class RogueEventChannel<TArgs> where TArgs : RogueRunEventArgs
{
    private readonly List<(object Owner, Predicate<RogueRunEventArgs> Filter, Action<TArgs> Handler)> _conditional = new();

    public event Action<TArgs> Global;

    public void AddConditional(object owner, Predicate<RogueRunEventArgs> filter, Action<TArgs> handler)
    {
        if (filter == null || handler == null) return;
        _conditional.Add((owner, filter, handler));
    }

    public void RemoveConditional(object owner, Action<TArgs> handler)
    {
        if (handler == null) return;
        for (var i = _conditional.Count - 1; i >= 0; i--)
        {
            if (Equals(_conditional[i].Owner, owner) && _conditional[i].Handler == handler)
            {
                _conditional.RemoveAt(i);
            }
        }
    }

    public void ClearOwner(object owner)
    {
        for (var i = _conditional.Count - 1; i >= 0; i--)
        {
            if (Equals(_conditional[i].Owner, owner))
            {
                _conditional.RemoveAt(i);
            }
        }
    }

    public void Invoke(TArgs args)
    {
        Global?.Invoke(args);
        for (var i = 0; i < _conditional.Count; i++)
        {
            var entry = _conditional[i];
            if (entry.Filter(args))
            {
                entry.Handler(args);
            }
        }
    }

    public void Clear()
    {
        Global = null;
        _conditional.Clear();
    }
}

/// <summary>
/// Event bus raised by Rogue Date across run management, shop, date choice, and puzzle gameplay.
/// Dependent mods can subscribe globally via <see cref="RogueModInterface.Events"/>, while
/// relics and challenges receive scoped <see cref="RogueEventSubscription"/>s that only invoke
/// when active in the event's <see cref="RogueRunEventArgs.Run"/>.
/// </summary>
public sealed class RogueEvents
{
    internal readonly RogueEventChannel<RogueIntModifierArgs> _calculateRequiredWings = new();
    internal readonly RogueEventChannel<RogueIntModifierArgs> _calculateStartingReserveMoves = new();
    internal readonly RogueEventChannel<RogueIntModifierArgs> _calculateStartingInDateMoves = new();
    internal readonly RogueEventChannel<RogueIntModifierArgs> _calculateRestMoves = new();
    internal readonly RogueEventChannel<RogueIntModifierArgs> _calculateGoalEscalation = new();
    internal readonly RogueEventChannel<RogueDateGoalArgs> _calculateDateGoal = new();
    internal readonly RogueEventChannel<RogueGridDimensionsArgs> _calculateGridDimensions = new();
    internal readonly RogueEventChannel<RogueShopDiscountArgs> _calculateShopDiscount = new();
    internal readonly RogueEventChannel<RoguePostDateFruitsArgs> _calculatePostDateFruits = new();
    internal readonly RogueEventChannel<RogueStaminaArgs> _calculateStartingStamina = new();
    internal readonly RogueEventChannel<RogueStatGainArgs> _modifyTokenStatGain = new();
    internal readonly RogueEventChannel<RogueCharacterSetupArgs> _modifyCharacterSetup = new();
    internal readonly RogueEventChannel<RogueTokenSpawnArgs> _queryTokenCanSpawn = new();
    internal readonly RogueEventChannel<RogueRelicPoolArgs> _populateRelicPool = new();
    internal readonly RogueEventChannel<RogueRelicAcquiredArgs> _relicAcquired = new();
    internal readonly RogueEventChannel<RogueRunLifecycleArgs> _runStarted = new();
    internal readonly RogueEventChannel<RogueRunCompletedArgs> _runCompleted = new();
    internal readonly RogueEventChannel<RogueRoundArgs> _roundStarted = new();
    internal readonly RogueEventChannel<RogueShopArgs> _shopRestocked = new();
    internal readonly RogueEventChannel<RogueShopPurchaseEventArgs> _shopOfferPurchased = new();
    internal readonly RogueEventChannel<RogueActionExecutedArgs> _actionExecuted = new();
    internal readonly RogueEventChannel<RogueDateCompletedArgs> _dateCompleted = new();
    internal readonly RogueEventChannel<RoguePuzzleLifecycleArgs> _puzzleStarting = new();
    internal readonly RogueEventChannel<RoguePuzzleMatchArgs> _postMatchReward = new();
    internal readonly RogueEventChannel<RoguePuzzleMoveArgs> _postMove = new();
    internal readonly RogueEventChannel<RoguePuzzleResourceArgs> _resourceChanged = new();
    internal readonly RogueEventChannel<RoguePuzzleEndedArgs> _puzzleEnded = new();

    public event Action<RogueIntModifierArgs> CalculateRequiredWings { add => _calculateRequiredWings.Global += value; remove => _calculateRequiredWings.Global -= value; }
    public event Action<RogueIntModifierArgs> CalculateStartingReserveMoves { add => _calculateStartingReserveMoves.Global += value; remove => _calculateStartingReserveMoves.Global -= value; }
    public event Action<RogueIntModifierArgs> CalculateStartingInDateMoves { add => _calculateStartingInDateMoves.Global += value; remove => _calculateStartingInDateMoves.Global -= value; }
    public event Action<RogueIntModifierArgs> CalculateRestMoves { add => _calculateRestMoves.Global += value; remove => _calculateRestMoves.Global -= value; }
    public event Action<RogueIntModifierArgs> CalculateGoalEscalation { add => _calculateGoalEscalation.Global += value; remove => _calculateGoalEscalation.Global -= value; }
    public event Action<RogueDateGoalArgs> CalculateDateGoal { add => _calculateDateGoal.Global += value; remove => _calculateDateGoal.Global -= value; }
    public event Action<RogueGridDimensionsArgs> CalculateGridDimensions { add => _calculateGridDimensions.Global += value; remove => _calculateGridDimensions.Global -= value; }
    public event Action<RogueShopDiscountArgs> CalculateShopDiscount { add => _calculateShopDiscount.Global += value; remove => _calculateShopDiscount.Global -= value; }
    public event Action<RoguePostDateFruitsArgs> CalculatePostDateFruits { add => _calculatePostDateFruits.Global += value; remove => _calculatePostDateFruits.Global -= value; }
    public event Action<RogueStaminaArgs> CalculateStartingStamina { add => _calculateStartingStamina.Global += value; remove => _calculateStartingStamina.Global -= value; }
    public event Action<RogueStatGainArgs> ModifyTokenStatGain { add => _modifyTokenStatGain.Global += value; remove => _modifyTokenStatGain.Global -= value; }
    public event Action<RogueCharacterSetupArgs> ModifyCharacterSetup { add => _modifyCharacterSetup.Global += value; remove => _modifyCharacterSetup.Global -= value; }
    public event Action<RogueTokenSpawnArgs> QueryTokenCanSpawn { add => _queryTokenCanSpawn.Global += value; remove => _queryTokenCanSpawn.Global -= value; }
    public event Action<RogueRelicPoolArgs> PopulateRelicPool { add => _populateRelicPool.Global += value; remove => _populateRelicPool.Global -= value; }
    public event Action<RogueRelicAcquiredArgs> RelicAcquired { add => _relicAcquired.Global += value; remove => _relicAcquired.Global -= value; }
    public event Action<RogueRunLifecycleArgs> RunStarted { add => _runStarted.Global += value; remove => _runStarted.Global -= value; }
    public event Action<RogueRunCompletedArgs> RunCompleted { add => _runCompleted.Global += value; remove => _runCompleted.Global -= value; }
    public event Action<RogueRoundArgs> RoundStarted { add => _roundStarted.Global += value; remove => _roundStarted.Global -= value; }
    public event Action<RogueShopArgs> ShopRestocked { add => _shopRestocked.Global += value; remove => _shopRestocked.Global -= value; }
    public event Action<RogueShopPurchaseEventArgs> ShopOfferPurchased { add => _shopOfferPurchased.Global += value; remove => _shopOfferPurchased.Global -= value; }
    public event Action<RogueActionExecutedArgs> ActionExecuted { add => _actionExecuted.Global += value; remove => _actionExecuted.Global -= value; }
    public event Action<RogueDateCompletedArgs> DateCompleted { add => _dateCompleted.Global += value; remove => _dateCompleted.Global -= value; }
    public event Action<RoguePuzzleLifecycleArgs> PuzzleStarting { add => _puzzleStarting.Global += value; remove => _puzzleStarting.Global -= value; }
    public event Action<RoguePuzzleMatchArgs> PostMatchReward { add => _postMatchReward.Global += value; remove => _postMatchReward.Global -= value; }
    public event Action<RoguePuzzleMoveArgs> PostMove { add => _postMove.Global += value; remove => _postMove.Global -= value; }
    public event Action<RoguePuzzleResourceArgs> ResourceChanged { add => _resourceChanged.Global += value; remove => _resourceChanged.Global -= value; }
    public event Action<RoguePuzzleEndedArgs> PuzzleEnded { add => _puzzleEnded.Global += value; remove => _puzzleEnded.Global -= value; }

    internal void NotifyCalculateRequiredWings(RogueIntModifierArgs args) => _calculateRequiredWings.Invoke(args);
    internal void NotifyCalculateStartingReserveMoves(RogueIntModifierArgs args) => _calculateStartingReserveMoves.Invoke(args);
    internal void NotifyCalculateStartingInDateMoves(RogueIntModifierArgs args) => _calculateStartingInDateMoves.Invoke(args);
    internal void NotifyCalculateRestMoves(RogueIntModifierArgs args) => _calculateRestMoves.Invoke(args);
    internal void NotifyCalculateGoalEscalation(RogueIntModifierArgs args) => _calculateGoalEscalation.Invoke(args);
    internal void NotifyCalculateDateGoal(RogueDateGoalArgs args) => _calculateDateGoal.Invoke(args);
    internal void NotifyCalculateGridDimensions(RogueGridDimensionsArgs args) => _calculateGridDimensions.Invoke(args);
    internal void NotifyCalculateShopDiscount(RogueShopDiscountArgs args) => _calculateShopDiscount.Invoke(args);
    internal void NotifyCalculatePostDateFruits(RoguePostDateFruitsArgs args) => _calculatePostDateFruits.Invoke(args);
    internal void NotifyCalculateStartingStamina(RogueStaminaArgs args) => _calculateStartingStamina.Invoke(args);
    internal void NotifyModifyTokenStatGain(RogueStatGainArgs args) => _modifyTokenStatGain.Invoke(args);
    internal void NotifyModifyCharacterSetup(RogueCharacterSetupArgs args) => _modifyCharacterSetup.Invoke(args);
    internal void NotifyQueryTokenCanSpawn(RogueTokenSpawnArgs args) => _queryTokenCanSpawn.Invoke(args);
    internal void NotifyPopulateRelicPool(RogueRelicPoolArgs args) => _populateRelicPool.Invoke(args);
    internal void NotifyRelicAcquired(RogueRelicAcquiredArgs args) => _relicAcquired.Invoke(args);
    internal void NotifyRunStarted(RogueRunLifecycleArgs args) => _runStarted.Invoke(args);
    internal void NotifyRunCompleted(RogueRunCompletedArgs args) => _runCompleted.Invoke(args);
    internal void NotifyRoundStarted(RogueRoundArgs args) => _roundStarted.Invoke(args);
    internal void NotifyShopRestocked(RogueShopArgs args) => _shopRestocked.Invoke(args);
    internal void NotifyShopOfferPurchased(RogueShopPurchaseEventArgs args) => _shopOfferPurchased.Invoke(args);
    internal void NotifyActionExecuted(RogueActionExecutedArgs args) => _actionExecuted.Invoke(args);
    internal void NotifyDateCompleted(RogueDateCompletedArgs args) => _dateCompleted.Invoke(args);
    internal void NotifyPuzzleStarting(RoguePuzzleLifecycleArgs args) => _puzzleStarting.Invoke(args);
    internal void NotifyPostMatchReward(RoguePuzzleMatchArgs args) => _postMatchReward.Invoke(args);
    internal void NotifyPostMove(RoguePuzzleMoveArgs args) => _postMove.Invoke(args);
    internal void NotifyResourceChanged(RoguePuzzleResourceArgs args) => _resourceChanged.Invoke(args);
    internal void NotifyPuzzleEnded(RoguePuzzleEndedArgs args) => _puzzleEnded.Invoke(args);

    internal void ClearOwner(object owner)
    {
        _calculateRequiredWings.ClearOwner(owner);
        _calculateStartingReserveMoves.ClearOwner(owner);
        _calculateStartingInDateMoves.ClearOwner(owner);
        _calculateRestMoves.ClearOwner(owner);
        _calculateGoalEscalation.ClearOwner(owner);
        _calculateDateGoal.ClearOwner(owner);
        _calculateGridDimensions.ClearOwner(owner);
        _calculateShopDiscount.ClearOwner(owner);
        _calculatePostDateFruits.ClearOwner(owner);
        _calculateStartingStamina.ClearOwner(owner);
        _modifyTokenStatGain.ClearOwner(owner);
        _modifyCharacterSetup.ClearOwner(owner);
        _queryTokenCanSpawn.ClearOwner(owner);
        _populateRelicPool.ClearOwner(owner);
        _relicAcquired.ClearOwner(owner);
        _runStarted.ClearOwner(owner);
        _runCompleted.ClearOwner(owner);
        _roundStarted.ClearOwner(owner);
        _shopRestocked.ClearOwner(owner);
        _shopOfferPurchased.ClearOwner(owner);
        _actionExecuted.ClearOwner(owner);
        _dateCompleted.ClearOwner(owner);
        _puzzleStarting.ClearOwner(owner);
        _postMatchReward.ClearOwner(owner);
        _postMove.ClearOwner(owner);
        _resourceChanged.ClearOwner(owner);
        _puzzleEnded.ClearOwner(owner);
    }

    internal void ClearAll()
    {
        _calculateRequiredWings.Clear();
        _calculateStartingReserveMoves.Clear();
        _calculateStartingInDateMoves.Clear();
        _calculateRestMoves.Clear();
        _calculateGoalEscalation.Clear();
        _calculateDateGoal.Clear();
        _calculateGridDimensions.Clear();
        _calculateShopDiscount.Clear();
        _calculatePostDateFruits.Clear();
        _calculateStartingStamina.Clear();
        _modifyTokenStatGain.Clear();
        _modifyCharacterSetup.Clear();
        _queryTokenCanSpawn.Clear();
        _populateRelicPool.Clear();
        _relicAcquired.Clear();
        _runStarted.Clear();
        _runCompleted.Clear();
        _roundStarted.Clear();
        _shopRestocked.Clear();
        _shopOfferPurchased.Clear();
        _actionExecuted.Clear();
        _dateCompleted.Clear();
        _puzzleStarting.Clear();
        _postMatchReward.Clear();
        _postMove.Clear();
        _resourceChanged.Clear();
        _puzzleEnded.Clear();
    }
}

/// <summary>
/// Scoped event subscription passed to <see cref="IRogueRelic.Subscribe"/> and
/// <see cref="IRogueChallenge.Subscribe"/>. Handlers attached here are automatically
/// invoked only when the owning relic or challenge is active on the event's run.
/// </summary>
public sealed class RogueEventSubscription
{
    private readonly RogueEvents _events;
    private readonly object _owner;
    private readonly Predicate<RogueRunEventArgs> _filter;

    internal RogueEventSubscription(RogueEvents events, object owner, Predicate<RogueRunEventArgs> filter)
    {
        _events = events;
        _owner = owner;
        _filter = filter;
    }

    public event Action<RogueIntModifierArgs> CalculateRequiredWings { add => _events._calculateRequiredWings.AddConditional(_owner, _filter, value); remove => _events._calculateRequiredWings.RemoveConditional(_owner, value); }
    public event Action<RogueIntModifierArgs> CalculateStartingReserveMoves { add => _events._calculateStartingReserveMoves.AddConditional(_owner, _filter, value); remove => _events._calculateStartingReserveMoves.RemoveConditional(_owner, value); }
    public event Action<RogueIntModifierArgs> CalculateStartingInDateMoves { add => _events._calculateStartingInDateMoves.AddConditional(_owner, _filter, value); remove => _events._calculateStartingInDateMoves.RemoveConditional(_owner, value); }
    public event Action<RogueIntModifierArgs> CalculateRestMoves { add => _events._calculateRestMoves.AddConditional(_owner, _filter, value); remove => _events._calculateRestMoves.RemoveConditional(_owner, value); }
    public event Action<RogueIntModifierArgs> CalculateGoalEscalation { add => _events._calculateGoalEscalation.AddConditional(_owner, _filter, value); remove => _events._calculateGoalEscalation.RemoveConditional(_owner, value); }
    public event Action<RogueDateGoalArgs> CalculateDateGoal { add => _events._calculateDateGoal.AddConditional(_owner, _filter, value); remove => _events._calculateDateGoal.RemoveConditional(_owner, value); }
    public event Action<RogueGridDimensionsArgs> CalculateGridDimensions { add => _events._calculateGridDimensions.AddConditional(_owner, _filter, value); remove => _events._calculateGridDimensions.RemoveConditional(_owner, value); }
    public event Action<RogueShopDiscountArgs> CalculateShopDiscount { add => _events._calculateShopDiscount.AddConditional(_owner, _filter, value); remove => _events._calculateShopDiscount.RemoveConditional(_owner, value); }
    public event Action<RoguePostDateFruitsArgs> CalculatePostDateFruits { add => _events._calculatePostDateFruits.AddConditional(_owner, _filter, value); remove => _events._calculatePostDateFruits.RemoveConditional(_owner, value); }
    public event Action<RogueStaminaArgs> CalculateStartingStamina { add => _events._calculateStartingStamina.AddConditional(_owner, _filter, value); remove => _events._calculateStartingStamina.RemoveConditional(_owner, value); }
    public event Action<RogueStatGainArgs> ModifyTokenStatGain { add => _events._modifyTokenStatGain.AddConditional(_owner, _filter, value); remove => _events._modifyTokenStatGain.RemoveConditional(_owner, value); }
    public event Action<RogueCharacterSetupArgs> ModifyCharacterSetup { add => _events._modifyCharacterSetup.AddConditional(_owner, _filter, value); remove => _events._modifyCharacterSetup.RemoveConditional(_owner, value); }
    public event Action<RogueTokenSpawnArgs> QueryTokenCanSpawn { add => _events._queryTokenCanSpawn.AddConditional(_owner, _filter, value); remove => _events._queryTokenCanSpawn.RemoveConditional(_owner, value); }
    public event Action<RogueRelicPoolArgs> PopulateRelicPool { add => _events._populateRelicPool.AddConditional(_owner, _filter, value); remove => _events._populateRelicPool.RemoveConditional(_owner, value); }
    public event Action<RogueRelicAcquiredArgs> RelicAcquired { add => _events._relicAcquired.AddConditional(_owner, _filter, value); remove => _events._relicAcquired.RemoveConditional(_owner, value); }
    public event Action<RogueRunLifecycleArgs> RunStarted { add => _events._runStarted.AddConditional(_owner, _filter, value); remove => _events._runStarted.RemoveConditional(_owner, value); }
    public event Action<RogueRunCompletedArgs> RunCompleted { add => _events._runCompleted.AddConditional(_owner, _filter, value); remove => _events._runCompleted.RemoveConditional(_owner, value); }
    public event Action<RogueRoundArgs> RoundStarted { add => _events._roundStarted.AddConditional(_owner, _filter, value); remove => _events._roundStarted.RemoveConditional(_owner, value); }
    public event Action<RogueShopArgs> ShopRestocked { add => _events._shopRestocked.AddConditional(_owner, _filter, value); remove => _events._shopRestocked.RemoveConditional(_owner, value); }
    public event Action<RogueShopPurchaseEventArgs> ShopOfferPurchased { add => _events._shopOfferPurchased.AddConditional(_owner, _filter, value); remove => _events._shopOfferPurchased.RemoveConditional(_owner, value); }
    public event Action<RogueActionExecutedArgs> ActionExecuted { add => _events._actionExecuted.AddConditional(_owner, _filter, value); remove => _events._actionExecuted.RemoveConditional(_owner, value); }
    public event Action<RogueDateCompletedArgs> DateCompleted { add => _events._dateCompleted.AddConditional(_owner, _filter, value); remove => _events._dateCompleted.RemoveConditional(_owner, value); }
    public event Action<RoguePuzzleLifecycleArgs> PuzzleStarting { add => _events._puzzleStarting.AddConditional(_owner, _filter, value); remove => _events._puzzleStarting.RemoveConditional(_owner, value); }
    public event Action<RoguePuzzleMatchArgs> PostMatchReward { add => _events._postMatchReward.AddConditional(_owner, _filter, value); remove => _events._postMatchReward.RemoveConditional(_owner, value); }
    public event Action<RoguePuzzleMoveArgs> PostMove { add => _events._postMove.AddConditional(_owner, _filter, value); remove => _events._postMove.RemoveConditional(_owner, value); }
    public event Action<RoguePuzzleResourceArgs> ResourceChanged { add => _events._resourceChanged.AddConditional(_owner, _filter, value); remove => _events._resourceChanged.RemoveConditional(_owner, value); }
    public event Action<RoguePuzzleEndedArgs> PuzzleEnded { add => _events._puzzleEnded.AddConditional(_owner, _filter, value); remove => _events._puzzleEnded.RemoveConditional(_owner, value); }
}
