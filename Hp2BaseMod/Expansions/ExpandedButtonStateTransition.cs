using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod;

/// <summary>
/// Expansion wrapper for <see cref="ButtonStateTransition"/> exposing transition configuration and target image.
/// </summary>
[Expansion(typeof(ButtonStateTransition))]
public partial class ExpandedButtonStateTransition
{
    internal ButtonStateTransitionDef TransitionDefInternal
    {
        get => _transitionDef;
        set => _transitionDef = value;
    }

    internal Sprite OrigSpriteInternal
    {
        get => _origSprite;
        set => _origSprite = value;
    }

    internal Image ImageTargetInternal => _imageTarget;
}
