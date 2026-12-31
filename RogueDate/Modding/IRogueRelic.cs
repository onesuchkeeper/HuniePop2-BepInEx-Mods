using Hp2BaseMod;
using RogueDate.Data;

namespace RogueDate.Modding;

/// <summary>
/// Passive run-wide relic drafted when the player earns Wings (or granted by mod logic).
/// Implementations encapsulate their own metadata, eligibility, acquisition effects, and
/// event subscriptions.
/// </summary>
public interface IRogueRelic : IRogueIdentifiable
{
    /// <summary>Display name shown in the draft screen and HUD tooltip.</summary>
    string Name { get; }

    /// <summary>Short category label (e.g. "Economy", "Moves").</summary>
    string Category { get; }

    /// <summary>Two-character or compact badge code rendered on the HUD strip.</summary>
    string ShortBadge { get; }

    /// <summary>Full effect description shown in draft cards, Stats tab, and tooltips.</summary>
    string Description { get; }

    /// <summary>Badge tint color packed as RGBA (0xRRGGBBAA).</summary>
    uint BadgeColorRgba { get; }

    /// <summary>Returns whether this relic may be offered in the draft pool for <paramref name="run"/>.</summary>
    bool CanOffer(RogueRunState run);

    /// <summary>Called immediately when this relic is added to <paramref name="run"/>.</summary>
    void OnAcquired(RogueRunState run);

    /// <summary>
    /// Subscribes this relic's passive behavior to <paramref name="events"/>.
    /// Handlers attached here are automatically invoked only when <see cref="RogueRunEventArgs.Run"/> owns this relic.
    /// </summary>
    void Subscribe(RogueEventSubscription events);
}

/// <summary>
/// Convenience base class for <see cref="IRogueRelic"/> implementations.
/// </summary>
public abstract class RogueRelicBase : IRogueRelic
{
    public abstract RelativeId Id { get; }
    public abstract string Name { get; }
    public abstract string Category { get; }
    public abstract string ShortBadge { get; }
    public abstract string Description { get; }
    public abstract uint BadgeColorRgba { get; }

    public virtual bool CanOffer(RogueRunState run) => run == null || !run.HasRelic(Id);

    public virtual void OnAcquired(RogueRunState run)
    {
    }

    public virtual void Subscribe(RogueEventSubscription events)
    {
    }
}
