using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;

namespace RogueDate.Modding;

/// <summary>
/// Extensible run-level challenge modifier selectable when configuring a Rogue Date run.
/// </summary>
public interface IRogueChallenge : IRogueIdentifiable
{
    int Order { get; }
    string Name { get; }
    string ShortBadge { get; }
    string Description { get; }

    bool IsUnlocked(RogueProfileData profile);
    void Subscribe(RogueEventSubscription events);
}

/// <summary>
/// Registry of <see cref="IRogueChallenge"/> modifiers.
/// Automatically binds each challenge's <see cref="IRogueChallenge.Subscribe"/> to <see cref="RogueEvents"/>
/// scoped by whether <see cref="RogueRunEventArgs.Run"/> has that challenge active.
/// </summary>
public sealed class RogueChallengeRegistry : RogueRegistry<IRogueChallenge>
{
    private readonly RogueEvents _events;
    private readonly Dictionary<RelativeId, RogueEventSubscription> _subscriptions = new();

    internal RogueChallengeRegistry(RogueEvents events, Action ensureBuiltIn = null) : base(ensureBuiltIn)
    {
        _events = events ?? throw new ArgumentNullException(nameof(events));
    }

    protected override void OnRegistered(IRogueChallenge entry)
    {
        _events.ClearOwner(entry);
        var id = entry.Id;
        var sub = new RogueEventSubscription(_events, entry, args => args?.Run != null && args.Run.HasChallenge(id));
        _subscriptions[id] = sub;
        entry.Subscribe(sub);
    }

    protected override void OnCleared()
    {
        _subscriptions.Clear();
    }
}
