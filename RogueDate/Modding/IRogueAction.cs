using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Systems;
using RogueDate.UI;
using UnityEngine;

namespace RogueDate.Modding;

/// <summary>
/// Context passed to <see cref="IRogueAction.GetChoices"/> when populating the Actions phase.
/// </summary>
public sealed class RogueActionContext
{
    public RogueRunState Run { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueLocationOffer Offer { get; }
    public GirlDefinition LeftGirlDef { get; }
    public GirlDefinition RightGirlDef { get; }
    public RogueGirlMetadata LeftMeta { get; }
    public RogueGirlMetadata RightMeta { get; }

    public RogueActionContext(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RogueLocationOffer offer,
        GirlDefinition leftGirlDef,
        GirlDefinition rightGirlDef,
        RogueGirlMetadata leftMeta,
        RogueGirlMetadata rightMeta)
    {
        Run = run;
        Catalog = catalog;
        Offer = offer;
        LeftGirlDef = leftGirlDef;
        RightGirlDef = rightGirlDef;
        LeftMeta = leftMeta;
        RightMeta = rightMeta;
    }
}

/// <summary>
/// Context passed to a selected <see cref="RogueActionChoice.Execute"/> callback.
/// </summary>
public sealed class RogueActionExecuteContext
{
    public RogueRunState Run { get; }
    public RogueProfileData Profile { get; }
    public RogueGirlCatalog Catalog { get; }
    public RogueLocationOffer Offer { get; }
    public GirlDefinition LeftGirlDef { get; }
    public GirlDefinition RightGirlDef { get; }
    public Vector3 BubbleWorldPosition { get; }

    private readonly Action _openShop;
    private readonly Action<bool> _setCutscenePlaying;
    private readonly Action<Vector3, int> _spawnRestEnergy;

    internal RogueActionExecuteContext(
        RogueRunState run,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        RogueLocationOffer offer,
        GirlDefinition leftGirlDef,
        GirlDefinition rightGirlDef,
        Vector3 bubbleWorldPosition,
        Action openShop,
        Action<bool> setCutscenePlaying,
        Action<Vector3, int> spawnRestEnergy)
    {
        Run = run;
        Profile = profile;
        Catalog = catalog;
        Offer = offer;
        LeftGirlDef = leftGirlDef;
        RightGirlDef = rightGirlDef;
        BubbleWorldPosition = bubbleWorldPosition;
        _openShop = openShop;
        _setCutscenePlaying = setCutscenePlaying;
        _spawnRestEnergy = spawnRestEnergy;
    }

    /// <summary>Marks whether a talk/cutscene sequence is playing, hiding overlay controls while active.</summary>
    public void SetCutscenePlaying(bool playing) => _setCutscenePlaying?.Invoke(playing);

    /// <summary>Spawns reserve-move energy particles flying to the HUD reserve counter.</summary>
    public void SpawnRestMovesEnergy(Vector3 startWorldPos, int moveAmount) => _spawnRestEnergy?.Invoke(startWorldPos, moveAmount);

    /// <summary>Proceeds from the Actions phase to the Shop phase.</summary>
    public void ProceedToShop() => _openShop?.Invoke();
}

/// <summary>
/// One selectable action bubble offered during the Actions phase.
/// </summary>
public sealed class RogueActionChoice
{
    public string Key { get; set; }
    public string Label { get; set; }
    public string Tooltip { get; set; }
    public RogueBubbleVisual Visual { get; set; } = RogueBubbleVisual.Continue;
    public bool IsAvailable { get; set; } = true;
    public Action<RogueActionExecuteContext> Execute { get; set; }
}

/// <summary>
/// Extensible round action presented during the Actions phase (e.g. Rest, Talk, or mod-added actions).
/// </summary>
public interface IRogueAction : IRogueIdentifiable
{
    /// <summary>Display ordering key (lower appears earlier).</summary>
    int Order { get; }

    /// <summary>Produces zero or more selectable action bubbles for the current offer.</summary>
    IEnumerable<RogueActionChoice> GetChoices(RogueActionContext context);
}
