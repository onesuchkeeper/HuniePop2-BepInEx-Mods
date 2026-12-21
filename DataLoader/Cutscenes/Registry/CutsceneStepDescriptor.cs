namespace DataLoader.Cutscenes.Registry;

/// <summary>
/// Describes a cutscene step type for the Cutscene Editor's "+ Add Step" picker,
/// step list summary, and step inspector UI.
/// </summary>
public abstract class CutsceneStepDescriptor
{
    public abstract string Id { get; }
    public abstract string DisplayName { get; }
    public virtual string Category => "General";
    public virtual int Priority => 0;

    public abstract bool Matches(CutsceneStepSubDefinition step);
    public abstract CutsceneStepSubDefinition CreateDefaultStep();
    public abstract string GetSummary(CutsceneStepSubDefinition step);
    public abstract ICutsceneStepEditorUi CreateEditorUi();
}
