using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Lifecycle-tracked <c>DOTween</c> UI animation helpers for panels, HUD strips, buttons, and modals.
/// Every returned tween is registered on its target <see cref="GameObject"/> via <see cref="TweenCleanupBehavior"/>
/// so destroying a view mid-animation never leaks or throws.
/// </summary>
public static class UiAnimationUtility
{
    private static void PrepareBeforeAnimate(RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return;

        if (!CanvasUpdateRegistry.IsRebuildingLayout() && !CanvasUpdateRegistry.IsRebuildingGraphics())
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            Canvas.ForceUpdateCanvases();
        }
    }

    /// <summary>
    /// Slides <paramref name="rect"/> into <paramref name="shownPos"/> from above.
    /// </summary>
    public static Tween SlideFromTop(RectTransform rect, Vector2 shownPos, float offsetY = 100f, float duration = 0.36f)
    {
        if (rect == null) return null;

        KillOwnedTweens(rect.gameObject);
        PrepareBeforeAnimate(rect);
        rect.anchoredPosition = new Vector2(shownPos.x, shownPos.y + offsetY);
        var tw = rect.DOAnchorPos(shownPos, duration, false).SetEase(Ease.OutCubic).SetTarget(rect);
        tw.Play();
        return Track(rect.gameObject, tw);
    }

    /// <summary>
    /// Slides <paramref name="rect"/> out toward the top of the screen and invokes <paramref name="onComplete"/>.
    /// </summary>
    public static Tween SlideToTop(RectTransform rect, Vector2 shownPos, float offsetY = 100f, float duration = 0.30f, Action onComplete = null)
    {
        if (rect == null)
        {
            onComplete?.Invoke();
            return null;
        }

        KillOwnedTweens(rect.gameObject);
        var tw = rect.DOAnchorPos(new Vector2(shownPos.x, shownPos.y + offsetY), duration, false).SetEase(Ease.InCubic).SetTarget(rect);
        if (onComplete != null)
        {
            tw.OnComplete(() => onComplete());
        }

        tw.Play();
        return Track(rect.gameObject, tw);
    }

    /// <summary>
    /// Slides <paramref name="rect"/> horizontally into <paramref name="shownPos"/>.
    /// </summary>
    public static Tween SlideFromSide(RectTransform rect, Vector2 shownPos, float offsetX, float duration = 0.36f)
    {
        if (rect == null) return null;

        KillOwnedTweens(rect.gameObject);
        PrepareBeforeAnimate(rect);
        rect.anchoredPosition = new Vector2(shownPos.x + offsetX, shownPos.y);
        var tw = rect.DOAnchorPos(shownPos, duration, false).SetEase(Ease.OutCubic).SetTarget(rect);
        tw.Play();
        return Track(rect.gameObject, tw);
    }

    /// <summary>
    /// Pops <paramref name="rect"/> in with scale and <see cref="CanvasGroup"/> fade.
    /// </summary>
    public static Tween PopIn(RectTransform rect, float delay = 0f, float duration = 0.36f)
    {
        if (rect == null) return null;

        KillOwnedTweens(rect.gameObject);
        PrepareBeforeAnimate(rect);
        var cg = rect.GetComponent<CanvasGroup>() ?? rect.gameObject.AddComponent<CanvasGroup>();
        rect.localScale = new Vector3(0.25f, 0.25f, 1f);
        cg.alpha = 0f;

        var seq = DOTween.Sequence().SetTarget(rect);
        seq.Insert(delay, rect.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
        seq.Insert(delay, cg.DOFade(1f, duration * 0.75f).SetEase(Ease.Linear));
        seq.Play();
        return Track(rect.gameObject, seq);
    }

    /// <summary>
    /// Pops <paramref name="rect"/> out with scale and <see cref="CanvasGroup"/> fade.
    /// </summary>
    public static Tween PopOut(RectTransform rect, float delay = 0f, float duration = 0.22f, Action onComplete = null)
    {
        if (rect == null)
        {
            onComplete?.Invoke();
            return null;
        }

        KillOwnedTweens(rect.gameObject);
        var cg = rect.GetComponent<CanvasGroup>() ?? rect.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        var seq = DOTween.Sequence().SetTarget(rect);
        seq.Insert(delay, rect.DOScale(new Vector3(0.25f, 0.25f, 1f), duration).SetEase(Ease.InBack));
        seq.Insert(delay, cg.DOFade(0f, duration).SetEase(Ease.Linear));
        if (onComplete != null)
        {
            seq.OnComplete(() => onComplete());
        }

        seq.Play();
        return Track(rect.gameObject, seq);
    }

    /// <summary>
    /// Slides <paramref name="rect"/> up from below <paramref name="targetPos"/> with a fade-in.
    /// </summary>
    public static Tween RiseFromBottom(RectTransform rect, Vector2 targetPos, float dropDistance = 760f, float duration = 0.38f)
    {
        if (rect == null) return null;

        KillOwnedTweens(rect.gameObject);
        PrepareBeforeAnimate(rect);
        var cg = rect.GetComponent<CanvasGroup>() ?? rect.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        rect.anchoredPosition = new Vector2(targetPos.x, targetPos.y - dropDistance);

        var seq = DOTween.Sequence().SetTarget(rect);
        seq.Insert(0f, rect.DOAnchorPos(targetPos, duration, false).SetEase(Ease.OutCubic));
        seq.Insert(0f, cg.DOFade(1f, duration * 0.6f).SetEase(Ease.Linear));
        seq.Play();
        return Track(rect.gameObject, seq);
    }

    /// <summary>
    /// Drops <paramref name="rect"/> down below <paramref name="targetPos"/> with a fade-out and invokes <paramref name="onComplete"/>.
    /// </summary>
    public static Tween DropToBottom(RectTransform rect, Vector2 targetPos, float dropDistance = 760f, float duration = 0.28f, Action onComplete = null)
    {
        if (rect == null)
        {
            onComplete?.Invoke();
            return null;
        }

        KillOwnedTweens(rect.gameObject);
        var cg = rect.GetComponent<CanvasGroup>();
        var seq = DOTween.Sequence().SetTarget(rect);
        seq.Insert(0f, rect.DOAnchorPos(new Vector2(targetPos.x, targetPos.y - dropDistance), duration, false).SetEase(Ease.InCubic));
        if (cg != null)
        {
            seq.Insert(0f, cg.DOFade(0f, duration).SetEase(Ease.Linear));
        }

        if (onComplete != null)
        {
            seq.OnComplete(() => onComplete());
        }

        seq.Play();
        return Track(rect.gameObject, seq);
    }

    /// <summary>
    /// Attaches <paramref name="tween"/> to <paramref name="owner"/> via <see cref="TweenCleanupBehavior"/>.
    /// </summary>
    public static Tween Track(GameObject owner, Tween tween)
    {
        if (owner == null || tween == null) return tween;

        var killer = owner.GetComponent<TweenCleanupBehavior>() ?? owner.AddComponent<TweenCleanupBehavior>();
        killer.Add(tween);
        return tween;
    }

    /// <summary>
    /// Kills all tracked tweens and rect target tweens on <paramref name="owner"/>.
    /// </summary>
    public static void KillOwnedTweens(GameObject owner)
    {
        if (owner == null) return;

        owner.GetComponent<TweenCleanupBehavior>()?.KillAll();
        var rect = owner.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.DOKill(false);
        }
    }

    /// <summary>
    /// Kills all tracked tweens under <paramref name="root"/>, including inactive children.
    /// </summary>
    public static void KillSubtreeTweens(Transform root)
    {
        if (root == null) return;

        var killers = root.GetComponentsInChildren<TweenCleanupBehavior>(true);
        for (var i = 0; i < killers.Length; i++)
        {
            killers[i]?.KillAll();
        }
    }
}
