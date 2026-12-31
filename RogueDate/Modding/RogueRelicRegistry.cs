using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;

namespace RogueDate.Modding;

/// <summary>
/// Registry of <see cref="IRogueRelic"/> implementations.
/// Automatically wires each registered relic's <see cref="IRogueRelic.Subscribe"/>
/// to <see cref="RogueEvents"/> scoped by relic ownership on the run.
/// </summary>
public sealed class RogueRelicRegistry : RogueRegistry<IRogueRelic>
{
    private readonly RogueEvents _events;
    private readonly Dictionary<RelativeId, RogueEventSubscription> _subscriptions = new();

    internal RogueRelicRegistry(RogueEvents events, Action ensureBuiltIn = null) : base(ensureBuiltIn)
    {
        _events = events ?? throw new ArgumentNullException(nameof(events));
    }

    protected override void OnRegistered(IRogueRelic entry)
    {
        _events.ClearOwner(entry);
        var id = entry.Id;
        var sub = new RogueEventSubscription(_events, entry, args => args?.Run != null && args.Run.HasRelic(id));
        _subscriptions[id] = sub;
        entry.Subscribe(sub);
    }

    protected override void OnCleared()
    {
        _subscriptions.Clear();
    }

    /// <summary>
    /// Draws up to <paramref name="count"/> distinct eligible relic IDs for the Wings relic draft.
    /// </summary>
    public List<RelativeId> DrawChoices(
        RogueRunState run,
        Random rng,
        int count = RogueBalanceConfig.RELIC_CHOICES_PER_WING)
    {
        var all = All;
        var candidates = new List<IRogueRelic>(all.Count);
        for (var i = 0; i < all.Count; i++)
        {
            var relic = all[i];
            if (relic != null && relic.CanOffer(run))
            {
                candidates.Add(relic);
            }
        }

        _events.NotifyPopulateRelicPool(new RogueRelicPoolArgs(run, candidates));

        var available = new List<RelativeId>(candidates.Count);
        for (var i = 0; i < candidates.Count; i++)
        {
            if (candidates[i] != null && !available.Contains(candidates[i].Id))
            {
                available.Add(candidates[i].Id);
            }
        }

        for (var i = available.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (available[i], available[j]) = (available[j], available[i]);
        }

        if (available.Count > count)
        {
            available.RemoveRange(count, available.Count - count);
        }

        return available;
    }

    /// <summary>
    /// Computes the net puzzle grid column delta for <paramref name="run"/> via <see cref="RogueEvents.CalculateGridDimensions"/>.
    /// </summary>
    public int GetGridColumnDelta(RogueRunState run, RelativeId? dateTypeId = null)
    {
        if (run == null) return 0;
        var args = new RogueGridDimensionsArgs(run, dateTypeId ?? RelativeId.Default);
        _events.NotifyCalculateGridDimensions(args);
        return args.ColumnDelta;
    }

    /// <summary>
    /// Computes the net puzzle grid row delta for <paramref name="run"/> via <see cref="RogueEvents.CalculateGridDimensions"/>.
    /// </summary>
    public int GetGridRowDelta(RogueRunState run, RelativeId? dateTypeId = null)
    {
        if (run == null) return 0;
        var args = new RogueGridDimensionsArgs(run, dateTypeId ?? RelativeId.Default);
        _events.NotifyCalculateGridDimensions(args);
        return args.RowDelta;
    }

    /// <summary>
    /// Computes bonus shop discount percentage contributed by active relics/modifiers on <paramref name="run"/>.
    /// </summary>
    public int GetShopDiscountBonus(RogueRunState run)
    {
        if (run == null) return 0;
        var args = new RogueShopDiscountArgs(run, 0);
        _events.NotifyCalculateShopDiscount(args);
        return args.DiscountPercent;
    }

    /// <summary>
    /// Computes bonus post-date fruits per girl contributed by active relics/modifiers on <paramref name="run"/>.
    /// </summary>
    public int GetPostDateBonusFruits(RogueRunState run, IRogueDateType dateType = null, RogueGirlState girlState = null)
    {
        if (run == null) return 0;
        var args = new RoguePostDateFruitsArgs(run, dateType, girlState, 0);
        _events.NotifyCalculatePostDateFruits(args);
        return args.FruitCount;
    }
}
