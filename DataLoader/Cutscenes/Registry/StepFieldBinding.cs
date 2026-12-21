using System;

namespace DataLoader.Cutscenes.Registry;

public enum StepFieldKind
{
    Bool,
    Int,
    Float,
    String,
    Enum,
    Vector2,
    GirlDefinition,
    DialogTriggerDefinition,
    CutsceneDefinition,
    AudioKlip,
    LogicAction,
    PrefabName
}

/// <summary>
/// Declarative binding between a UI control in <see cref="GenericStepEditorUi"/>
/// and a property/field on <see cref="CutsceneStepSubDefinition"/>.
/// </summary>
public class StepFieldBinding
{
    public string Label { get; set; }
    public StepFieldKind Kind { get; set; }
    public Type EnumType { get; set; }
    public Func<CutsceneStepSubDefinition, object> Getter { get; set; }
    public Action<CutsceneStepSubDefinition, object> Setter { get; set; }
    public Func<CutsceneStepSubDefinition, bool> VisibleWhen { get; set; }
    public string Tooltip { get; set; }
}
