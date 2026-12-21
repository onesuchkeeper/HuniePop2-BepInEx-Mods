using System;
using System.Collections.Generic;
using DataLoader.Ui;
using UnityEngine;

namespace DataLoader.Cutscenes.Registry;

/// <summary>
/// Shared context passed to step editor UIs so they can notify the editor of changes,
/// drill down into nested step lists (branches / dialog options), and look up game data.
/// </summary>
public class CutsceneEditorContext
{
    public Action MarkDirty { get; set; }
    public Action RefreshStepList { get; set; }
    public Action<string, List<CutsceneStepSubDefinition>> PushStepList { get; set; }
    public Func<GirlDefinition, string> FormatGirlName { get; set; }
    public Func<CutsceneDefinition, string> FormatCutsceneName { get; set; }
    public DollPreviewView DollPreview { get; set; }
}

/// <summary>
/// Interface for step inspector UI views mounted in the Step Inspector panel.
/// </summary>
public interface ICutsceneStepEditorUi
{
    void BuildUi(Transform parent, CutsceneEditorContext context);
    void Bind(CutsceneStepSubDefinition step);
    void Unbind();
}
