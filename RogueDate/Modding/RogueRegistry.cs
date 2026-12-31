using System;
using System.Collections.Generic;
using Hp2BaseMod;

namespace RogueDate.Modding;

/// <summary>
/// Common contract for objects registered by <see cref="RelativeId"/> in a <see cref="RogueRegistry{T}"/>.
/// </summary>
public interface IRogueIdentifiable
{
    /// <summary>
    /// Unique mod-scoped identifier for this entry.
    /// </summary>
    RelativeId Id { get; }
}

/// <summary>
/// Ordered registry keyed by <see cref="RelativeId"/>, allowing RogueDate and dependent mods
/// to register, replace, and query extensible gameplay definitions without enums or hardcoded IDs.
/// </summary>
/// <typeparam name="T">The registered entry type.</typeparam>
public class RogueRegistry<T> where T : class, IRogueIdentifiable
{
    /// <summary>
    /// All registered entries in registration order.
    /// </summary>
    public IReadOnlyList<T> All
    {
        get
        {
            _ensureBuiltIn?.Invoke();
            return _items;
        }
    }

    private readonly List<T> _items = new();
    private readonly Dictionary<RelativeId, T> _byId = new();
    private readonly Action _ensureBuiltIn;

    internal RogueRegistry(Action ensureBuiltIn = null)
    {
        _ensureBuiltIn = ensureBuiltIn;
    }

    /// <summary>
    /// Registers an entry under its <see cref="IRogueIdentifiable.Id"/>.
    /// If an entry with the same ID already exists, it is replaced in place.
    /// </summary>
    public virtual void Register(T entry)
    {
        if (entry == null) throw new ArgumentNullException(nameof(entry));
        _ensureBuiltIn?.Invoke();
        RegisterDirect(entry);
    }

    internal void RegisterDirect(T entry)
    {
        if (entry == null) throw new ArgumentNullException(nameof(entry));

        if (_byId.TryGetValue(entry.Id, out var existing))
        {
            var idx = _items.IndexOf(existing);
            if (idx >= 0)
            {
                _items[idx] = entry;
            }
            else
            {
                _items.Add(entry);
            }
        }
        else
        {
            _items.Add(entry);
        }

        _byId[entry.Id] = entry;
        OnRegistered(entry);
    }

    /// <summary>
    /// Gets the registered entry for <paramref name="id"/>, or null if not registered.
    /// </summary>
    public T Get(RelativeId id)
    {
        _ensureBuiltIn?.Invoke();
        return _byId.TryGetValue(id, out var entry) ? entry : null;
    }

    /// <summary>
    /// Attempts to retrieve the registered entry for <paramref name="id"/>.
    /// </summary>
    public bool TryGet(RelativeId id, out T entry)
    {
        _ensureBuiltIn?.Invoke();
        return _byId.TryGetValue(id, out entry);
    }

    /// <summary>
    /// Returns whether an entry is registered under <paramref name="id"/>.
    /// </summary>
    public bool Contains(RelativeId id)
    {
        _ensureBuiltIn?.Invoke();
        return _byId.ContainsKey(id);
    }

    internal void Clear()
    {
        _items.Clear();
        _byId.Clear();
        OnCleared();
    }

    /// <summary>
    /// Called immediately after an entry is added or replaced.
    /// </summary>
    protected virtual void OnRegistered(T entry)
    {
    }

    /// <summary>
    /// Called when the registry is cleared for testing.
    /// </summary>
    protected virtual void OnCleared()
    {
    }
}
