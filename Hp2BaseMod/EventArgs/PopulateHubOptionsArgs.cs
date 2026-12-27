using System;
using System.Collections.Generic;

namespace Hp2BaseMod;

/// <summary>
/// Describes a custom option displayed in the Hub's root dialog menu.
/// </summary>
public sealed class HubOptionRegistration
{
    public string Label { get; set; }
    public Action<HubOptionContext> OnSelected { get; set; }

    /// <summary>
    /// Ordering key among custom Hub options (lower values appear higher).
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// When true, slides the Hub doll, header, background, and bottom frame out before invoking <see cref="OnSelected"/>
    /// (matching the Photos menu) and slides them back in on <see cref="HubOptionContext.ReturnToHub"/>.
    /// </summary>
    public bool HideHubStageOnOpen { get; set; } = true;

    /// <summary>
    /// Optional dialog trigger spoken by the Hub doll after the option is picked.
    /// </summary>
    public DialogTriggerDefinition DialogTrigger { get; set; }

    /// <summary>
    /// When true, calling <see cref="HubOptionContext.Depart"/> plays the Hub doll's valediction line.
    /// </summary>
    public bool PlayValedictionOnDepart { get; set; }
}

/// <summary>
/// Event arguments passed to mods during <see cref="ModEvents.PopulateHubOptions"/>.
/// </summary>
public sealed class PopulateHubOptionsArgs : EventArgs
{
    private readonly List<HubOptionRegistration> _options = new();

    public IReadOnlyList<HubOptionRegistration> Options => _options;

    public void AddOption(
        string label,
        Action<HubOptionContext> onSelected,
        int order = 0,
        bool hideHubStageOnOpen = true,
        DialogTriggerDefinition dialogTrigger = null,
        bool playValedictionOnDepart = false)
    {
        if (string.IsNullOrWhiteSpace(label) || onSelected == null) return;

        _options.Add(new HubOptionRegistration
        {
            Label = label,
            OnSelected = onSelected,
            Order = order,
            HideHubStageOnOpen = hideHubStageOnOpen,
            DialogTrigger = dialogTrigger,
            PlayValedictionOnDepart = playValedictionOnDepart
        });
    }

    public void AddOption(HubOptionRegistration option)
    {
        if (option == null || string.IsNullOrWhiteSpace(option.Label) || option.OnSelected == null) return;
        _options.Add(option);
    }
}

/// <summary>
/// Active session context passed to a custom Hub option handler once selected.
/// </summary>
public sealed class HubOptionContext
{
    private readonly ExpandedHubManager _hub;
    private readonly bool _hideStage;
    private readonly bool _playValedictionOnDepart;
    private bool _finished;

    internal HubOptionContext(ExpandedHubManager hub, bool hideStage, bool playValedictionOnDepart = false)
    {
        _hub = hub;
        _hideStage = hideStage;
        _playValedictionOnDepart = playValedictionOnDepart;
    }

    internal bool TryMarkFinished()
    {
        if (_finished) return false;
        _finished = true;
        return true;
    }

    /// <summary>
    /// Closes the custom option flow and returns cleanly to the Hub root menu.
    /// </summary>
    public void ReturnToHub() => _hub?.CompleteCustomOption(this, _hideStage);

    /// <summary>
    /// Leaves the Hub directly into another location and game state (for example, starting a custom date).
    /// </summary>
    public void Depart(
        IGameStatePayload payload,
        LocationDefinition location,
        GirlPairDefinition girlPair = null,
        bool sidesFlipped = false)
        => _hub?.DepartFromCustomOption(this, payload, location, girlPair, sidesFlipped, _playValedictionOnDepart);

    /// <summary>
    /// Leaves the Hub directly into another location and game state, overriding whether the Hub valediction line plays.
    /// </summary>
    public void Depart(
        IGameStatePayload payload,
        LocationDefinition location,
        GirlPairDefinition girlPair,
        bool sidesFlipped,
        bool playValediction)
        => _hub?.DepartFromCustomOption(this, payload, location, girlPair, sidesFlipped, playValediction);
}
