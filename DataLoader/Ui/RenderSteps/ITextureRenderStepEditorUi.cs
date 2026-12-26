using System;
using Hp2BaseMod.JsonData.Common;
using UnityEngine;

namespace DataLoader.Ui.RenderSteps;

/// <summary>
/// Context passed to <see cref="ITextureRenderStepEditorUi"/> when rendering step controls
/// inside <see cref="AssetOptionsModal"/>.
/// </summary>
public sealed class TextureRenderStepEditorContext
{
    public Action Refresh { get; set; }
    public Transform ModalHost { get; set; }
    public string JsonDirectory { get; set; }
}

/// <summary>
/// Custom editor UI contract for a <see cref="TextureRenderStepJson"/> type.
/// Mods registering custom render steps in <see cref="TextureRenderStepRegistry"/>
/// can register matching editor UIs in <see cref="TextureRenderStepUiRegistry"/>.
/// </summary>
public interface ITextureRenderStepEditorUi
{
    void BuildUi(Transform parent, TextureRenderStepJson step, TextureRenderStepEditorContext context);
}
