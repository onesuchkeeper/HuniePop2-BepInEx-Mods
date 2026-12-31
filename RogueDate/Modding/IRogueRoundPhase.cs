using System;
using RogueDate.Data;
using RogueDate.Systems;
using UnityEngine;

namespace RogueDate.Modding;

/// <summary>
/// Context passed to <see cref="IRogueRoundPhase.BuildView"/> when rendering a round phase in <see cref="UI.RogueRoundOverlay"/>.
/// </summary>
public sealed class RoguePhaseViewContext
{
    public RogueRunState Run { get; }
    public RogueProfileData Profile { get; }
    public RogueGirlCatalog Catalog { get; }
    public RectTransform ContentRoot { get; }
    internal UI.RogueRoundOverlay Overlay { get; }

    internal RoguePhaseViewContext(
        RogueRunState run,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        RectTransform contentRoot,
        UI.RogueRoundOverlay overlay)
    {
        Run = run;
        Profile = profile;
        Catalog = catalog;
        ContentRoot = contentRoot;
        Overlay = overlay;
    }

    public void RefreshView() => Overlay.RefreshView();

    public void TransitionToPhase(Hp2BaseMod.RelativeId phaseId)
    {
        if (Run != null)
        {
            Run.PhaseId = phaseId;
        }
        Overlay.RefreshView();
    }
}

/// <summary>
/// Encapsulates a phase in the Rogue Date round state machine, replacing hardcoded phase strings and switches.
/// </summary>
public interface IRogueRoundPhase : IRogueIdentifiable
{
    /// <summary>Whether this phase takes place at The Holodeck with Celeste on the right.</summary>
    bool IsHolodeckPhase { get; }

    /// <summary>Whether the left and right baggage/gift edge strips should be visible.</summary>
    bool ShowLocationEdgeStrips { get; }

    /// <summary>Whether arriving at a date location in this phase triggers a girl greeting.</summary>
    bool PlayLocationArrivalGreeting { get; }

    /// <summary>Whether in-place holograms should remain attached when exiting a puzzle into this phase.</summary>
    bool PreserveInPlaceHologramsOnPuzzleExit { get; }

    /// <summary>Builds the UI content for this phase inside <see cref="RoguePhaseViewContext.ContentRoot"/>.</summary>
    void BuildView(RoguePhaseViewContext context);
}
