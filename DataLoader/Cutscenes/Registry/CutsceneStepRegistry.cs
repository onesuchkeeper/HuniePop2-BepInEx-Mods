using System;
using System.Collections.Generic;
using System.Linq;

namespace DataLoader.Cutscenes.Registry;

/// <summary>
/// Extensible registry of <see cref="CutsceneStepDescriptor"/> instances.
/// Mods can register custom step descriptors during initialization.
/// </summary>
public sealed class CutsceneStepRegistry
{
    private readonly List<CutsceneStepDescriptor> _descriptors = new();
    private readonly CutsceneStepDescriptor _fallback = new FallbackStepDescriptor();

    public IReadOnlyList<CutsceneStepDescriptor> Descriptors => _descriptors;

    public void Register(CutsceneStepDescriptor descriptor)
    {
        if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

        var existingIdx = _descriptors.FindIndex(d => string.Equals(d.Id, descriptor.Id, StringComparison.Ordinal));
        if (existingIdx >= 0)
        {
            _descriptors[existingIdx] = descriptor;
        }
        else
        {
            _descriptors.Add(descriptor);
        }
    }

    public CutsceneStepDescriptor Resolve(CutsceneStepSubDefinition step)
    {
        if (step == null) return _fallback;

        CutsceneStepDescriptor best = null;
        foreach (var d in _descriptors)
        {
            if (d.Matches(step))
            {
                if (best == null || d.Priority > best.Priority)
                {
                    best = d;
                }
            }
        }

        return best ?? _fallback;
    }

    public IEnumerable<CutsceneStepDescriptor> GetCreatableDescriptors()
        => _descriptors.Where(d => d is not FunctionalStepDescriptor);
}

internal sealed class FallbackStepDescriptor : CutsceneStepDescriptor
{
    public override string Id => "__FALLBACK__";
    public override string DisplayName => "Unknown Step";
    public override string Category => "Other";
    public override int Priority => int.MinValue;

    public override bool Matches(CutsceneStepSubDefinition step) => true;

    public override CutsceneStepSubDefinition CreateDefaultStep() => new()
    {
        stepType = CutsceneStepType.NOTHING,
        proceedType = CutsceneStepProceedType.AUTOMATIC
    };

    public override string GetSummary(CutsceneStepSubDefinition step)
        => step == null ? "(null)" : $"{step.stepType}";

    public override ICutsceneStepEditorUi CreateEditorUi()
        => new Ui.GenericStepEditorUi(includeCommonHeader: true, includeDollTarget: false, fields: Array.Empty<StepFieldBinding>());
}
