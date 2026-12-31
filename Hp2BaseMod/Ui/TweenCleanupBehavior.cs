using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Tracks active <see cref="Tween"/> instances attached to a <see cref="GameObject"/>
/// and kills them cleanly when the object is destroyed.
/// </summary>
public sealed class TweenCleanupBehavior : MonoBehaviour
{
    private readonly List<Tween> _tweens = new();

    /// <summary>
    /// Registers a tween to be killed when <see cref="KillAll"/> runs or this component is destroyed.
    /// </summary>
    /// <param name="tween">The tween to track.</param>
    public void Add(Tween tween)
    {
        if (tween != null)
        {
            _tweens.Add(tween);
        }
    }

    /// <summary>
    /// Kills all tracked active tweens and clears the tracking list.
    /// </summary>
    public void KillAll()
    {
        for (var i = _tweens.Count - 1; i >= 0; i--)
        {
            var tw = _tweens[i];
            if (tw != null && tw.active)
            {
                tw.Kill(false);
            }
        }

        _tweens.Clear();
    }

    private void OnDestroy()
    {
        KillAll();
    }
}
