using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod;
using SingleCore;
using UnityEngine;

namespace SingleDate;

/// <summary>
/// SingleDate wrapper delegating to <see cref="SharedCharmAnimationRegistry.Global"/> so charm
/// idle animations and registrations are shared across SingleDate, RogueDate, and addon mods.
/// </summary>
public class CharmAnimationRegistry
{
    public Sequence CreateSequence(CharmAnimationContext context, float budget)
    {
        var sharedCtx = new SharedCharmAnimationContext
        {
            Transform = context.Transform,
            Dir = context.Dir,
            GirlId = context.GirlId
        };
        var seq = SharedCharmAnimationRegistry.Global.CreateSequence(sharedCtx, budget);
        context.Dir = sharedCtx.Dir;
        return seq;
    }

    public void Register(
        float weight,
        float cost,
        Func<Sequence, (RectTransform transform, bool dir, RelativeId girlId), bool> build,
        HashSet<RelativeId> allowedCharacters)
        => SharedCharmAnimationRegistry.Global.Register(weight, cost, build, allowedCharacters);
}
