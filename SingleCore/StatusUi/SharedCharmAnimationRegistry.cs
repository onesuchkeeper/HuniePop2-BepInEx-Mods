using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod;
using UnityEngine;

namespace SingleCore;

/// <summary>
/// Context passed to registered charm idle animations when building a sequence.
/// </summary>
public sealed class SharedCharmAnimationContext
{
    /// <summary>
    /// The charm's <see cref="RectTransform"/>.
    /// </summary>
    public RectTransform Transform;

    /// <summary>
    /// Current horizontal facing multiplier (<c>1</c> or <c>-1</c>).
    /// </summary>
    public float Dir;

    /// <summary>
    /// The girl whose charm is being animated.
    /// </summary>
    public RelativeId GirlId;
}

/// <summary>
/// Weighted idle animation definition for single-date girl charms.
/// </summary>
public sealed class SharedCharmAnimationDefinition
{
    /// <summary>
    /// Selection weight relative to other valid animations.
    /// </summary>
    public float Weight;

    /// <summary>
    /// Sequence budget consumed when this animation is chosen.
    /// </summary>
    public float Cost;

    /// <summary>
    /// Optional set of allowed character IDs, or <see langword="null"/> for all girls.
    /// </summary>
    public HashSet<RelativeId> AllowedCharacters;

    /// <summary>
    /// Callback that appends tween steps to the sequence.
    /// </summary>
    public Action<Sequence, SharedCharmAnimationContext> Build;
}

/// <summary>
/// Shared pool of charm idle animations usable across <c>SingleDate</c>, <c>RogueDate</c>, and addon mods.
/// </summary>
public sealed class SharedCharmAnimationRegistry
{
    /// <summary>
    /// Global shared charm animation registry instance.
    /// </summary>
    public static SharedCharmAnimationRegistry Global { get; } = new();

    private readonly List<SharedCharmAnimationDefinition> _animations = new();

    /// <summary>
    /// Initializes a new registry populated with built-in charm animations.
    /// </summary>
    public SharedCharmAnimationRegistry()
    {
        RegisterBuiltins();
    }

    /// <summary>
    /// Registers a charm idle animation in the shared pool.
    /// </summary>
    /// <param name="weight">Selection weight relative to other valid animations.</param>
    /// <param name="cost">Budget cost consumed by the animation.</param>
    /// <param name="build">Callback building the animation; return <see langword="true"/> to flip direction afterward.</param>
    /// <param name="allowedCharacters">Optional character whitelist, or <see langword="null"/> for all girls.</param>
    public void Register(
        float weight,
        float cost,
        Func<Sequence, (RectTransform transform, bool dir, RelativeId girlId), bool> build,
        HashSet<RelativeId> allowedCharacters = null)
    {
        if (build == null) return;

        _animations.Add(new SharedCharmAnimationDefinition
        {
            Weight = weight,
            Cost = cost,
            AllowedCharacters = allowedCharacters,
            Build = (seq, c) =>
            {
                if (build(seq, (c.Transform, c.Dir > 0f, c.GirlId)))
                {
                    c.Dir *= -1f;
                }
            }
        });
    }

    /// <summary>
    /// Builds a randomized idle <see cref="Sequence"/> up to the specified budget.
    /// </summary>
    /// <param name="context">Charm animation context.</param>
    /// <param name="budget">Total animation cost budget.</param>
    public Sequence CreateSequence(SharedCharmAnimationContext context, float budget)
    {
        var seq = DOTween.Sequence();
        var remaining = budget;
        var safety = 0;

        while (remaining > 0.01f && safety++ < 20)
        {
            var pool = GetValidAnimations(context.GirlId, remaining);
            if (pool.Count == 0)
            {
                seq.AppendInterval(0.5f);
                break;
            }

            var anim = WeightedPick(pool);
            remaining -= anim.Cost;
            anim.Build(seq, context);
        }

        return seq;
    }

    private List<SharedCharmAnimationDefinition> GetValidAnimations(RelativeId id, float budget)
    {
        var result = new List<SharedCharmAnimationDefinition>();
        for (var i = 0; i < _animations.Count; i++)
        {
            var anim = _animations[i];
            if (anim.Cost > budget) continue;
            if (anim.AllowedCharacters != null && !anim.AllowedCharacters.Contains(id)) continue;
            result.Add(anim);
        }

        return result;
    }

    private static SharedCharmAnimationDefinition WeightedPick(List<SharedCharmAnimationDefinition> list)
    {
        var total = 0f;
        for (var i = 0; i < list.Count; i++)
        {
            total += list[i].Weight;
        }

        var roll = UnityEngine.Random.value * total;
        for (var i = 0; i < list.Count; i++)
        {
            roll -= list[i].Weight;
            if (roll <= 0f) return list[i];
        }

        return list[list.Count - 1];
    }

    private void RegisterBuiltins()
    {
        void AddAnim(float weight, Action<Sequence, SharedCharmAnimationContext> build, HashSet<RelativeId> allowed = null)
        {
            _animations.Add(new SharedCharmAnimationDefinition
            {
                Weight = weight,
                Cost = 1f,
                AllowedCharacters = allowed,
                Build = build
            });
        }

        AddAnim(2f, (seq, c) =>
        {
            seq.Append(c.Transform.DOLocalJump(
                c.Transform.localPosition + new Vector3(UnityEngine.Random.Range(-60f, 60f), 0f),
                UnityEngine.Random.Range(10f, 20f),
                UnityEngine.Random.Range(1, 2),
                1.2f).SetEase(Ease.Linear));
        });

        AddAnim(2f, (seq, c) => { c.Dir *= -1f; });

        AddAnim(1f, (seq, c) =>
        {
            seq.Join(c.Transform.DOScaleY(0.95f, 1f).SetEase(Ease.InOutElastic));
            seq.Join(c.Transform.DOScaleX(1.05f * c.Dir, 1f).SetEase(Ease.InOutElastic));
        });

        AddAnim(1f, (seq, c) =>
        {
            seq.Join(c.Transform.DOScaleY(1.05f, 1f).SetEase(Ease.InOutElastic));
            seq.Join(c.Transform.DOScaleX(0.95f * c.Dir, 1.2f).SetEase(Ease.InOutElastic));
        });

        AddAnim(2f, (seq, c) =>
        {
            seq.Append(c.Transform.DOScaleX(-1f * c.Dir, 1f).SetEase(Ease.InSine));
            seq.Append(c.Transform.DOScaleX(1f * c.Dir, 1f).SetEase(Ease.OutSine));
        });

        AddAnim(1f, (seq, c) =>
        {
            seq.Append(c.Transform.DOScaleX(1.4f * c.Dir, 1.2f).SetEase(Ease.InOutSine));
            seq.Join(c.Transform.DOScaleY(0.75f, 1.2f).SetEase(Ease.InOutSine));
            seq.AppendInterval(0.45f);
            seq.Append(c.Transform.DOLocalJump(c.Transform.localPosition, 200f, 1, 3.5f).SetEase(Ease.OutBack));

            var squashNSpin = DOTween.Sequence().SetLoops(1, LoopType.Incremental);
            squashNSpin.Append(c.Transform.DOScaleX(0.85f * c.Dir, 0.25f).SetEase(Ease.OutSine));
            squashNSpin.Join(c.Transform.DOScaleY(1.1f, 0.25f).SetEase(Ease.OutSine));
            squashNSpin.Append(c.Transform.DORotate(new Vector3(0f, 0f, c.Dir * 360f), 2.3f, RotateMode.FastBeyond360).SetEase(Ease.OutBack));
            squashNSpin.Append(c.Transform.DOScaleX(c.Dir, 1f).SetEase(Ease.OutElastic));
            squashNSpin.Join(c.Transform.DOScaleY(1f, 1f).SetEase(Ease.OutElastic));
            squashNSpin.OnComplete(() => c.Transform.pivot = new Vector2(0.5f, 0f));
            seq.Join(squashNSpin);
        });

        AddAnim(5f, (seq, c) => seq.AppendInterval(2f));

        AddAnim(1f, (seq, c) =>
        {
            seq.Append(c.Transform.DOScaleX(c.Dir * 1.3f, 0.4f).SetEase(Ease.OutElastic));
            seq.Join(c.Transform.DOScaleY(0.5f, 0.4f).SetEase(Ease.OutElastic));
            seq.Append(c.Transform.DOScaleX(c.Dir * 0.5f, 0.4f).SetEase(Ease.OutElastic));
            seq.Join(c.Transform.DOScaleY(1.3f, 0.4f).SetEase(Ease.OutElastic));
            seq.Append(c.Transform.DOScaleX(c.Dir * 1.3f, 0.4f).SetEase(Ease.OutElastic));
            seq.Join(c.Transform.DOScaleY(0.5f, 0.4f).SetEase(Ease.OutElastic));
            seq.Append(c.Transform.DOScaleX(c.Dir * 0.5f, 0.4f).SetEase(Ease.OutElastic));
            seq.Join(c.Transform.DOScaleY(1.3f, 0.4f).SetEase(Ease.OutElastic));
        }, new HashSet<RelativeId> { GirlId.Sarah });

        AddAnim(1f, (seq, c) =>
        {
            seq.Append(c.Transform.DOLocalMoveX(c.Transform.localPosition.x + (90f * c.Dir), 1.2f));
            seq.Join(c.Transform.DOLocalMoveY(c.Transform.localPosition.y + 48f, 1.2f));
            seq.Join(c.Transform.DOScaleY(0.9f, 1.2f));
            seq.Join(c.Transform.DOScaleX(1.1f * c.Dir, 1.2f));
            seq.Join(c.Transform.DORotate(new Vector3(0f, 0f, c.Dir * 90f), 1.2f));
            seq.Append(c.Transform.DOScaleY(1.1f, 1.2f).SetEase(Ease.InOutElastic));
            seq.Join(c.Transform.DOScaleX(0.9f * c.Dir, 1.2f).SetEase(Ease.InOutElastic));
            seq.AppendInterval(UnityEngine.Random.Range(8f, 30f));
            seq.Append(c.Transform.DOScaleY(0.9f, 1.2f).SetEase(Ease.InOutSine));
            seq.Join(c.Transform.DOScaleX(1.1f * c.Dir, 1.2f).SetEase(Ease.InOutSine));
            seq.Join(c.Transform.DORotate(Vector3.zero, 1.2f));
            seq.Join(c.Transform.DOLocalMoveX(c.Transform.localPosition.x, 1.2f));
            seq.Join(c.Transform.DOLocalMoveY(c.Transform.localPosition.y, 1.2f));
            seq.Append(c.Transform.DOScaleY(1f, 1.2f).SetEase(Ease.InOutElastic));
            seq.Join(c.Transform.DOScaleX(1f * c.Dir, 1.2f).SetEase(Ease.InOutElastic));
        }, new HashSet<RelativeId> { GirlId.Lillian });

        AddAnim(1f, (seq, c) =>
        {
            seq.Append(c.Transform.DOShakeAnchorPos(4f, 30f));
        }, new HashSet<RelativeId> { GirlId.Abia });
    }
}
