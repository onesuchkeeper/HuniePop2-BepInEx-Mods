using System;
using System.Collections.Generic;

namespace Hp2BaseMod;

/// <summary>
/// Base class for priority-ordered UI session handlers registered with <see cref="ModInterface.Ui"/>.
/// </summary>
public abstract class UiHandler
{
    /// <summary>
    /// Competing claim priority; higher values take precedence when multiple handlers claim a session.
    /// </summary>
    public virtual int Priority => 0;

    /// <summary>
    /// Creates a session-bound handler instance for <paramref name="core"/>,
    /// or returns <see langword="this"/> if the handler is shared across instances.
    /// Generated automatically for classes decorated with <see cref="UiHandlerAttribute"/>.
    /// </summary>
    protected virtual UiHandler CreateSessionCore(object core) => this;

    internal UiHandler CreateSession(object core) => CreateSessionCore(core);
}

/// <summary>
/// Pool of registered <typeparamref name="THandler"/> instances for a UI surface.
/// </summary>
public sealed class UiHandlerPool<THandler> where THandler : UiHandler
{
    private readonly List<THandler> _handlers = new();
    private readonly Dictionary<object, THandler> _sessions = new();

    /// <summary>
    /// Registered handlers in this pool.
    /// </summary>
    public IReadOnlyList<THandler> Handlers => _handlers;

    /// <summary>
    /// Registers a handler instance in this pool.
    /// </summary>
    public void Register(THandler handler)
    {
        if (handler == null) throw new ArgumentNullException(nameof(handler));

        if (!_handlers.Contains(handler))
        {
            _handlers.Add(handler);
        }
    }

    /// <summary>
    /// Removes a previously registered handler instance from this pool.
    /// </summary>
    public bool Unregister(THandler handler)
        => handler != null && _handlers.Remove(handler);

    internal void Clear()
    {
        _handlers.Clear();
        _sessions.Clear();
    }

    /// <summary>
    /// Evaluates which registered handlers want to claim the session and returns the winning prototype.
    /// </summary>
    internal THandler Select(Func<THandler, bool> wantsClaim)
    {
        THandler winner = null;
        var bestPriority = int.MinValue;

        foreach (var handler in _handlers)
        {
            if (wantsClaim(handler) && (winner == null || handler.Priority > bestPriority))
            {
                winner = handler;
                bestPriority = handler.Priority;
            }
        }

        return winner;
    }

    /// <summary>
    /// Claims a new session for <paramref name="target"/> using the highest-priority handler
    /// matching <paramref name="wantsClaim"/>, instantiating a per-session handler when supported.
    /// </summary>
    internal THandler ClaimSession(object target, Func<THandler, bool> wantsClaim)
    {
        var winner = Select(wantsClaim);
        var session = winner != null ? (THandler)winner.CreateSession(target) : null;

        if (target != null)
        {
            _sessions[target] = session;
        }

        return session;
    }

    /// <summary>
    /// Gets the active handler session bound to <paramref name="target"/>, or <see langword="null"/> if none.
    /// </summary>
    public THandler GetSession(object target)
        => target != null && _sessions.TryGetValue(target, out var session) ? session : null;

    /// <summary>
    /// Gets the active handler session bound to <paramref name="target"/>, or claims one using
    /// <paramref name="wantsClaim"/> if <paramref name="target"/> has not yet been claimed.
    /// </summary>
    public THandler GetOrClaimSession(object target, Func<THandler, bool> wantsClaim)
    {
        if (target != null && _sessions.TryGetValue(target, out var existing))
        {
            return existing;
        }

        return ClaimSession(target, wantsClaim);
    }

    /// <summary>
    /// Releases and returns the active handler session bound to <paramref name="target"/>.
    /// </summary>
    internal THandler ReleaseSession(object target)
    {
        if (target == null || !_sessions.TryGetValue(target, out var session))
        {
            return null;
        }

        _sessions.Remove(target);
        return session;
    }
}
