using System;

namespace Hp2BaseMod;

/// <summary>
/// A state of the game: what the player is doing (the title, the hub, a sim, a puzzle...).
/// Exactly one is current at a time (<c>ModInterface.GameState.CurrentState</c>).
/// </summary>
/// <remarks>
/// A state owns only its identity, savability, transitions, and disposal. Subsystem- and UI-specific behaviors
/// (cellphone visibility, apps, gifts, dolls, hub menu, pause, autosave, stamina hints) are handled by each state
/// subscribing to events on <see cref="ModEvents"/> and manager expansions during its lifetime and unsubscribing in
/// <see cref="IDisposable.Dispose"/>.
/// </remarks>
public interface IGameState : IDisposable
{
    // ---- identity ----

    /// <summary>
    /// Unique relative ID identifying this game state.
    /// </summary>
    RelativeId Id { get; }

    /// <summary>
    /// Whether the game can be saved while in this state. When true, <see cref="GeneratePayload"/> must produce a payload that
    /// restores the state.
    /// </summary>
    bool IsSavable { get; }

    // ---- leaving ----

    /// <summary>
    /// The player is leaving this state for another one. Do whatever the state does on the way out (a valediction line,
    /// a cutscene), then call <paramref name="continueTransitionCallback"/> exactly once; the departure waits for it.
    /// Call it straight away if there is nothing to do.
    /// </summary>
    /// <param name="payload">
    /// The state to arrive in, when the caller knows it. Null leaves it to whatever was queued earlier
    /// (<see cref="IGameStateLocation.QueueTransition"/>); a non-null payload replaces what was queued.
    /// </param>
    /// <param name="continueTransitionCallback">Continues the departure. Must be called once.</param>
    void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback);

    /// <summary>
    /// <see cref="DepartTransition(IGameStatePayload, Action)"/> for a departure that doesn't say where it is going, so
    /// whatever was queued earlier is used.
    /// </summary>
    void DepartTransition(Action continueTransitionCallback);

    /// <summary>
    /// Produces a serializable payload that can be saved and used to restore the state.
    /// </summary>
    IGameStatePayload GeneratePayload();
}
