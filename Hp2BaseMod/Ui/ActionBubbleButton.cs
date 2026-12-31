using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Visual sprite and tint configuration for an <see cref="ActionBubbleButton"/>.
/// </summary>
public sealed class ActionBubbleStyle
{
    /// <summary>Base circle sprite displayed in the idle state.</summary>
    public Sprite NormalSprite { get; set; }

    /// <summary>Optional hover sprite displayed on pointer enter; falls back to <see cref="NormalSprite"/>.</summary>
    public Sprite OverSprite { get; set; }

    /// <summary>Optional background icon sprite layered behind the bubble circle.</summary>
    public Sprite IconSprite { get; set; }

    /// <summary>Optional top specular highlight sprite layered over the label.</summary>
    public Sprite ShineSprite { get; set; }

    /// <summary>Optional mask sprite for clipping <see cref="BlurSprite"/>; defaults to <c>ui_action_mask_big</c>.</summary>
    public Sprite MaskSprite { get; set; }

    /// <summary>Optional backdrop blur sprite; defaults to <c>ui_action_bgblur</c>.</summary>
    public Sprite BlurSprite { get; set; }

    /// <summary>Primary tint color applied to the bubble sprite and highlight.</summary>
    public Color TintColor { get; set; } = Color.white;
}

/// <summary>
/// Generic HuniePop 2 floating circular action bubble button with intro pop-in,
/// continuous organic float/warp/sway loops, hover/click audio, optional tooltip display,
/// and coordinated group exit burst animations.
/// </summary>
public class ActionBubbleButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    private RectTransform _rootRect;
    private CanvasGroup _rootCg;
    private RectTransform _containerRect;
    private Image _bubbleImg;
    private Sprite _normalSprite;
    private Sprite _overSprite;
    private Color _normalTint;
    private Color _overTint;
    private RectTransform _iconRect;
    private RectTransform _shineRect;
    private RectTransform _textRect;
    private bool _interactable;
    private string _tooltipText;
    private Func<bool> _suppressTooltip;
    private Action _onClick;
    private bool _isHovered;
    private readonly List<Tween> _loopTweens = new();

    /// <summary>
    /// Creates and starts an animated <see cref="ActionBubbleButton"/> under <paramref name="parent"/>.
    /// </summary>
    public static ActionBubbleButton Create(
        Transform parent,
        string name,
        ActionBubbleStyle style,
        string label,
        Vector2 centerPos,
        float diameter,
        bool interactable,
        string tooltipText,
        Action onClick,
        float popInDelay = 0f,
        IList<ActionBubbleButton> siblingList = null,
        Func<bool> suppressTooltip = null)
    {
        if (parent == null)
        {
            throw new ArgumentNullException(nameof(parent));
        }

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.layer = parent.gameObject.layer;

        var rootRect = go.GetComponent<RectTransform>();
        rootRect.SetParent(parent, false);
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = centerPos;
        rootRect.sizeDelta = new Vector2(diameter, diameter);

        var rootCg = go.GetComponent<CanvasGroup>();

        var containerGo = new GameObject("Container", typeof(RectTransform));
        containerGo.layer = go.layer;
        var containerRect = containerGo.GetComponent<RectTransform>();
        containerRect.SetParent(rootRect, false);
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        // Scale relative to HP2's canonical 220x220 ActionBubble hit circle.
        var s = diameter / 220f;

        var hitGo = new GameObject("Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hitGo.layer = go.layer;
        var hitRect = hitGo.GetComponent<RectTransform>();
        hitRect.SetParent(containerRect, false);
        hitRect.anchorMin = new Vector2(0.5f, 0.5f);
        hitRect.anchorMax = new Vector2(0.5f, 0.5f);
        hitRect.pivot = new Vector2(0.5f, 0.5f);
        hitRect.anchoredPosition = Vector2.zero;
        hitRect.sizeDelta = new Vector2(diameter, diameter);
        var hitImg = hitGo.GetComponent<Image>();
        hitImg.color = new Color(0f, 0f, 0f, 0f);
        hitImg.raycastTarget = true;

        var resolvedStyle = style ?? new ActionBubbleStyle();
        var bubbleSp = resolvedStyle.NormalSprite;
        var bubbleOverSp = resolvedStyle.OverSprite;
        var iconSp = resolvedStyle.IconSprite;
        var shineSp = resolvedStyle.ShineSprite;
        var tintColor = resolvedStyle.TintColor;
        var maskSp = resolvedStyle.MaskSprite ?? ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_action_mask_big");
        var blurSp = resolvedStyle.BlurSprite ?? ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_action_bgblur");

        // Layer 1 (back): Mask (248*s) -> BackgroundBlur (300*s) matching ActionBubblesWindow.prefab.
        if (blurSp != null)
        {
            if (maskSp != null)
            {
                var maskGo = new GameObject("Mask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
                maskGo.layer = go.layer;
                var maskRect = maskGo.GetComponent<RectTransform>();
                maskRect.SetParent(hitRect, false);
                maskRect.anchorMin = new Vector2(0.5f, 0.5f);
                maskRect.anchorMax = new Vector2(0.5f, 0.5f);
                maskRect.pivot = new Vector2(0.5f, 0.5f);
                maskRect.anchoredPosition = Vector2.zero;
                maskRect.sizeDelta = new Vector2(248f * s, 248f * s);
                var maskImg = maskGo.GetComponent<Image>();
                maskImg.sprite = maskSp;
                maskImg.raycastTarget = false;
                maskGo.GetComponent<Mask>().showMaskGraphic = false;

                var blurGo = new GameObject("BackgroundBlur", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                blurGo.layer = go.layer;
                var blurRect = blurGo.GetComponent<RectTransform>();
                blurRect.SetParent(maskRect, false);
                blurRect.anchorMin = new Vector2(0.5f, 0.5f);
                blurRect.anchorMax = new Vector2(0.5f, 0.5f);
                blurRect.pivot = new Vector2(0.5f, 0.5f);
                blurRect.anchoredPosition = Vector2.zero;
                blurRect.sizeDelta = new Vector2(300f * s, 300f * s);
                var blurImg = blurGo.GetComponent<Image>();
                blurImg.sprite = blurSp;
                blurImg.color = interactable ? new Color(1f, 1f, 1f, 0.749f) : new Color(0.5f, 0.5f, 0.55f, 0.42f);
                blurImg.raycastTarget = false;
            }
            else
            {
                var blurGo = new GameObject("BackgroundBlur", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                blurGo.layer = go.layer;
                var blurRect = blurGo.GetComponent<RectTransform>();
                blurRect.SetParent(hitRect, false);
                blurRect.anchorMin = new Vector2(0.5f, 0.5f);
                blurRect.anchorMax = new Vector2(0.5f, 0.5f);
                blurRect.pivot = new Vector2(0.5f, 0.5f);
                blurRect.anchoredPosition = Vector2.zero;
                blurRect.sizeDelta = new Vector2(248f * s, 248f * s);
                var blurImg = blurGo.GetComponent<Image>();
                blurImg.sprite = blurSp;
                blurImg.color = interactable ? new Color(1f, 1f, 1f, 0.749f) : new Color(0.5f, 0.5f, 0.55f, 0.42f);
                blurImg.raycastTarget = false;
            }
        }

        // Layer 2: Icon (242*s x 212*s at y = -10*s, alpha 0.48).
        RectTransform iconRect = null;
        if (iconSp != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.layer = go.layer;
            iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(hitRect, false);
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, -10f * s);
            iconRect.sizeDelta = new Vector2(242f * s, 212f * s);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSp;
            iconImg.useSpriteMesh = true;
            iconImg.preserveAspect = true;
            iconImg.color = interactable ? new Color(1f, 1f, 1f, 0.48f) : new Color(0.45f, 0.45f, 0.5f, 0.25f);
            iconImg.raycastTarget = false;
        }

        // Layer 3: Bubble circle (396*s when sprite has outer glow padding).
        var bubbleGo = new GameObject("Bubble", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bubbleGo.layer = go.layer;
        var bubbleRect = bubbleGo.GetComponent<RectTransform>();
        bubbleRect.SetParent(hitRect, false);
        bubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
        bubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
        bubbleRect.pivot = new Vector2(0.5f, 0.5f);
        bubbleRect.anchoredPosition = Vector2.zero;
        bubbleRect.sizeDelta = bubbleSp != null ? new Vector2(396f * s, 396f * s) : new Vector2(diameter, diameter);
        var bubbleImg = bubbleGo.GetComponent<Image>();
        bubbleImg.sprite = bubbleSp;
        bubbleImg.useSpriteMesh = true;
        bubbleImg.preserveAspect = true;
        bubbleImg.raycastTarget = false;

        var normalTint = interactable ? tintColor : new Color(0.48f, 0.50f, 0.56f, 0.65f);
        var overTint = interactable
            ? new Color(Mathf.Min(1f, tintColor.r * 1.15f), Mathf.Min(1f, tintColor.g * 1.15f), Mathf.Min(1f, tintColor.b * 1.15f), tintColor.a)
            : normalTint;
        bubbleImg.color = normalTint;

        // Layer 4: Action label using HP2 TMP SDF font.
        var text = ModUiFactory.CreateTmpText(
            "Text",
            hitRect,
            label,
            diameter >= 210f ? 27f : 22f,
            interactable ? Color.white : new Color(0.75f, 0.78f, 0.84f, 0.85f),
            TextAlignmentOptions.Center,
            "exo_extrabold",
            "exo_extrabold_phone");
        var textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(192f * s, 113f * s);
        text.outlineWidth = 0.22f;
        text.outlineColor = new Color32(10, 12, 26, 235);

        // Layer 5 (top): Shine (236*s, alpha 0.251).
        RectTransform shineRect = null;
        if (shineSp != null)
        {
            var shineGo = new GameObject("Shine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shineGo.layer = go.layer;
            shineRect = shineGo.GetComponent<RectTransform>();
            shineRect.SetParent(hitRect, false);
            shineRect.anchorMin = new Vector2(0.5f, 0.5f);
            shineRect.anchorMax = new Vector2(0.5f, 0.5f);
            shineRect.pivot = new Vector2(0.5f, 0.5f);
            shineRect.anchoredPosition = Vector2.zero;
            shineRect.sizeDelta = new Vector2(236f * s, 236f * s);
            var shineImg = shineGo.GetComponent<Image>();
            shineImg.sprite = shineSp;
            shineImg.preserveAspect = true;
            shineImg.color = interactable
                ? new Color(tintColor.r, tintColor.g, tintColor.b, 0.251f)
                : new Color(1f, 1f, 1f, 0.14f);
            shineImg.raycastTarget = false;
        }

        var btn = go.AddComponent<ActionBubbleButton>();
        btn._rootRect = rootRect;
        btn._rootCg = rootCg;
        btn._containerRect = containerRect;
        btn._bubbleImg = bubbleImg;
        btn._normalSprite = bubbleSp;
        btn._overSprite = bubbleOverSp ?? bubbleSp;
        btn._normalTint = normalTint;
        btn._overTint = overTint;
        btn._iconRect = iconRect;
        btn._shineRect = shineRect;
        btn._textRect = textRect;
        btn._interactable = interactable;
        btn._tooltipText = tooltipText;
        btn._suppressTooltip = suppressTooltip;
        btn._onClick = onClick;

        siblingList?.Add(btn);
        btn.PlayIntroAndStartFloat(popInDelay);
        return btn;
    }

    private void Update()
    {
        if (_containerRect == null) return;
        var cx = Mathf.Abs(_containerRect.localScale.x) > 0.001f ? _containerRect.localScale.x : 1f;
        var cy = Mathf.Abs(_containerRect.localScale.y) > 0.001f ? _containerRect.localScale.y : 1f;
        var invX = 1f / cx;
        var invY = 1f / cy;

        if (_iconRect != null)
        {
            _iconRect.localScale = new Vector3(invX, invY, 1f);
        }

        if (_shineRect != null)
        {
            _shineRect.localScale = new Vector3(invX, invY, 1f);
        }
    }

    private void PlayIntroAndStartFloat(float delay)
    {
        _rootRect.localScale = new Vector3(0.25f, 0.25f, 1f);
        _rootCg.alpha = 0f;

        var popSeq = DOTween.Sequence().SetTarget(_rootRect);
        popSeq.Insert(delay, _rootRect.DOScale(Vector3.one, 0.45f).SetEase(Ease.OutBack));
        popSeq.Insert(delay, _rootCg.DOFade(1f, 0.45f).SetEase(Ease.Linear));
        popSeq.Play();
        UiAnimationUtility.Track(gameObject, popSeq);

        StartBubbleLoops();
    }

    private void StartBubbleLoops()
    {
        var upFirst = UnityEngine.Random.Range(0, 2) == 0;
        var startY = upFirst ? -6f : 6f;
        _containerRect.localPosition = new Vector3(0f, startY, 0f);
        var floatY = _containerRect.DOLocalMoveY(startY + (upFirst ? 12f : -12f), 2f, false)
            .SetTarget(_containerRect).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
        floatY.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
        floatY.Play();
        _loopTweens.Add(UiAnimationUtility.Track(gameObject, floatY));

        var rightFirst = UnityEngine.Random.Range(0, 2) == 0;
        var floatX = DOTween.Sequence().SetTarget(_containerRect).SetLoops(-1, LoopType.Restart);
        floatX.Insert(0f, _containerRect.DOLocalMoveX(rightFirst ? 6f : -6f, 1f, false).SetEase(Ease.OutSine));
        floatX.Insert(1f, _containerRect.DOLocalMoveX(0f, 1f, false).SetEase(Ease.InSine));
        floatX.Insert(2f, _containerRect.DOLocalMoveX(rightFirst ? -6f : 6f, 1f, false).SetEase(Ease.OutSine));
        floatX.Insert(3f, _containerRect.DOLocalMoveX(0f, 1f, false).SetEase(Ease.InSine));
        floatX.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
        floatX.Play();
        _loopTweens.Add(UiAnimationUtility.Track(gameObject, floatX));

        _containerRect.localScale = new Vector3(0.96f, 1.04f, 1f);
        var warp = DOTween.Sequence().SetTarget(_containerRect).SetLoops(-1, LoopType.Restart);
        warp.Insert(0f, _containerRect.DOScale(new Vector3(1.04f, 0.96f, 1f), 1f).SetEase(Ease.InOutSine));
        warp.Insert(1f, _containerRect.DOScale(new Vector3(0.96f, 1.04f, 1f), 1f).SetEase(Ease.InOutSine));
        warp.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
        warp.Play();
        _loopTweens.Add(UiAnimationUtility.Track(gameObject, warp));

        if (_iconRect != null)
        {
            var rDir = UnityEngine.Random.Range(0, 2) == 0 ? 5f : -5f;
            _iconRect.localRotation = Quaternion.Euler(0f, 0f, rDir);
            var rot = _iconRect.DOLocalRotate(new Vector3(0f, 0f, -rDir), 2f, RotateMode.Fast)
                .SetTarget(_iconRect).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
            rot.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
            rot.Play();
            _loopTweens.Add(UiAnimationUtility.Track(gameObject, rot));
        }

        if (_textRect != null)
        {
            var tYDir = UnityEngine.Random.Range(0, 2) == 0 ? -5f : 5f;
            _textRect.localPosition = new Vector3(0f, tYDir, 0f);
            var textBob = _textRect.DOLocalMoveY(-tYDir, 2f, false)
                .SetTarget(_textRect).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
            textBob.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
            textBob.Play();
            _loopTweens.Add(UiAnimationUtility.Track(gameObject, textBob));

            var tDir = UnityEngine.Random.Range(0, 2) == 0 ? 3.5f : -3.5f;
            _textRect.localRotation = Quaternion.Euler(0f, 0f, tDir);
            var sway = _textRect.DOLocalRotate(new Vector3(0f, 0f, -tDir), 2f, RotateMode.Fast)
                .SetTarget(_textRect).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
            sway.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
            sway.Play();
            _loopTweens.Add(UiAnimationUtility.Track(gameObject, sway));
        }
    }

    /// <summary>
    /// Plays the synchronized group exit sequence (popping <paramref name="selected"/> up and out while
    /// shrinking siblings away), spawns a particle burst at <paramref name="selected"/>, and invokes <paramref name="onComplete"/>.
    /// </summary>
    public static void PlayGroupExitAndInvoke(
        IReadOnlyList<ActionBubbleButton> group,
        ActionBubbleButton selected,
        Action onComplete)
    {
        if (group == null || group.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        if (selected != null)
        {
            TrySpawnButtonBurst(selected.transform.position);
        }

        var seq = DOTween.Sequence();
        var order = 0;
        for (var i = 0; i < group.Count; i++)
        {
            var b = group[i];
            if (b == null) continue;
            b._rootCg.blocksRaycasts = false;

            if (b == selected)
            {
                seq.Insert(0f, b._rootRect.DOScale(new Vector3(1.65f, 1.65f, 1f), 0.16f).SetEase(Ease.InSine).SetTarget(b._rootRect));
                seq.Insert(0f, b._rootCg.DOFade(0f, 0.16f).SetEase(Ease.OutSine).SetTarget(b._rootCg));
            }
            else
            {
                var delay = 0.025f * order++;
                seq.Insert(delay, b._rootRect.DOScale(new Vector3(0.25f, 0.25f, 1f), 0.24f).SetEase(Ease.InBack).SetTarget(b._rootRect));
                seq.Insert(delay, b._rootCg.DOFade(0f, 0.24f).SetEase(Ease.Linear).SetTarget(b._rootCg));
            }
        }

        if (onComplete != null)
        {
            seq.OnComplete(() => onComplete());
        }

        seq.Play();
        if (selected != null)
        {
            UiAnimationUtility.Track(selected.gameObject, seq);
        }
    }

    private static void TrySpawnButtonBurst(Vector3 worldPos)
    {
        var win = Game.Session?.Location?.actionBubblesWindow as UiWindowActionBubbles;
        var effects = Game.Manager?.Ui?.GetEffectsContainer(0);
        if (win?.actionBubbles == null || effects == null) return;

        for (var i = 0; i < win.actionBubbles.Count; i++)
        {
            var emitterPrefab = win.actionBubbles[i]?.emitterBehavior;
            if (emitterPrefab != null)
            {
                var emitter = UnityEngine.Object.Instantiate(emitterPrefab);
                emitter.transform.SetParent(effects.particleContainer, false);
                emitter.transform.position = worldPos;
                emitter.Init();
                return;
            }
        }
    }

    /// <inheritdoc/>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!string.IsNullOrEmpty(_tooltipText) && (_suppressTooltip == null || !_suppressTooltip()))
        {
            _isHovered = true;
            UiTooltipUtility.ShowClampedSimpleTooltip(transform, _tooltipText, CardinalDirection.NORTH);
        }

        if (!_interactable) return;
        if (_bubbleImg != null)
        {
            if (_overSprite != null) _bubbleImg.sprite = _overSprite;
            _bubbleImg.color = _overTint;
        }

        UiAudioUtility.PlayBubbleOver();
    }

    /// <inheritdoc/>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (_isHovered)
        {
            _isHovered = false;
            UiTooltipUtility.HideAllTooltips();
        }

        if (_bubbleImg != null)
        {
            if (_normalSprite != null) _bubbleImg.sprite = _normalSprite;
            _bubbleImg.color = _normalTint;
        }
    }

    /// <inheritdoc/>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_interactable)
        {
            UiAudioUtility.PlayBlocked();
            return;
        }

        _isHovered = false;
        UiTooltipUtility.HideAllTooltips();
        UiAudioUtility.PlayBubbleSelect();
        _onClick?.Invoke();
    }

    private void OnDisable()
    {
        if (_isHovered)
        {
            _isHovered = false;
            UiTooltipUtility.HideAllTooltips();
        }
    }

    private void OnDestroy()
    {
        if (_isHovered)
        {
            _isHovered = false;
            UiTooltipUtility.HideAllTooltips();
        }

        for (var i = 0; i < _loopTweens.Count; i++)
        {
            var tw = _loopTweens[i];
            if (tw != null && tw.active) tw.Kill(false);
        }

        _loopTweens.Clear();
    }
}
