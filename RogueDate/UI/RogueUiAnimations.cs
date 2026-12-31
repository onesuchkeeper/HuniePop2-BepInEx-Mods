using System;
using DG.Tweening;
using Hp2BaseMod.Ui;
using UnityEngine;

namespace RogueDate.UI;

/// <summary>
/// Rogue Date UI tween helpers delegating to <see cref="UiAnimationUtility"/>.
/// </summary>
internal static class RogueUiAnimations
{
    public static Tween SlideFromTop(RectTransform rect, Vector2 shownPos, float offsetY = 100f, float duration = 0.36f)
        => UiAnimationUtility.SlideFromTop(rect, shownPos, offsetY, duration);

    public static Tween SlideToTop(RectTransform rect, Vector2 shownPos, float offsetY = 100f, float duration = 0.30f, Action onComplete = null)
        => UiAnimationUtility.SlideToTop(rect, shownPos, offsetY, duration, onComplete);

    public static Tween SlideFromSide(RectTransform rect, Vector2 shownPos, float offsetX, float duration = 0.36f)
        => UiAnimationUtility.SlideFromSide(rect, shownPos, offsetX, duration);

    public static Tween PopIn(RectTransform rect, float delay = 0f, float duration = 0.36f)
        => UiAnimationUtility.PopIn(rect, delay, duration);

    public static Tween PopOut(RectTransform rect, float delay = 0f, float duration = 0.22f, Action onComplete = null)
        => UiAnimationUtility.PopOut(rect, delay, duration, onComplete);

    public static Tween RiseFromBottom(RectTransform rect, Vector2 targetPos, float dropDistance = 760f, float duration = 0.38f)
        => UiAnimationUtility.RiseFromBottom(rect, targetPos, dropDistance, duration);

    public static Tween DropToBottom(RectTransform rect, Vector2 targetPos, float dropDistance = 760f, float duration = 0.28f, Action onComplete = null)
        => UiAnimationUtility.DropToBottom(rect, targetPos, dropDistance, duration, onComplete);

    public static Tween Track(GameObject owner, Tween tween)
        => UiAnimationUtility.Track(owner, tween);

    public static void KillOwnedTweens(GameObject owner)
        => UiAnimationUtility.KillOwnedTweens(owner);

    public static void KillSubtreeTweens(Transform root)
        => UiAnimationUtility.KillSubtreeTweens(root);
}
