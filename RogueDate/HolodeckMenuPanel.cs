using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod;
using RogueDate.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate;

/// <summary>
/// Generic floating action-bubble-style menu panel shown in The Holodeck.
/// </summary>
internal sealed class HolodeckMenuPanel : MonoBehaviour
{
    private sealed class MenuButtonEntry
    {
        public RectTransform Root;
        public CanvasGroup CanvasGroup;
        public RectTransform FloatContainer;
        public ButtonBehavior ButtonBehavior;
        public Image BackgroundImage;
        public Image BorderImage;
        public Action OnClick;
        public Tweener FloatY;
        public Sequence FloatX;
        public Tweener HoverScale;
        public Vector3 BaseScale = Vector3.one;
    }

    private static readonly Color BgNormalColor = new(0.05f, 0.16f, 0.34f, 0.86f);
    private static readonly Color BgHoverColor = new(0.09f, 0.28f, 0.54f, 0.94f);
    private static readonly Color BorderNormalColor = new(0.32f, 0.82f, 1f, 0.85f);
    private static readonly Color BorderHoverColor = new(0.68f, 0.96f, 1f, 1f);

    private static Sprite _pillFillSprite;
    private static Sprite _pillBorderSprite;

    private readonly List<MenuButtonEntry> _buttons = new();
    private CanvasGroup _panelCanvasGroup;
    private Sequence _showHideSequence;
    private AudioKlip _sfxOver;
    private AudioKlip _sfxSelect;
    private PauseDefinition _pauseDef;
    private bool _isClosing;
    private bool _destroyed;
    private float _showElapsed;
    private bool _loggedDiagnostics;

    public static HolodeckMenuPanel Create(
        Action onStartNewRun,
        Action onContinueRun,
        bool canContinueRun,
        Action onTutorial,
        Action onRunHistory,
        Action onReturnToHub)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null || canvas.windowContainerLow == null)
        {
            return null;
        }

        var canvasRect = canvas.GetComponent<RectTransform>();
        var parentTransform = canvasRect != null ? (Transform)canvasRect : canvas.windowContainerLow.parent;

        var go = new GameObject("RogueDate_HolodeckMenuPanel", typeof(RectTransform), typeof(CanvasGroup));
        go.layer = canvas.windowContainerLow.gameObject.layer;

        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parentTransform, false);
        if (canvas.windowContainerLow.parent == parentTransform)
        {
            rect.SetSiblingIndex(canvas.windowContainerLow.GetSiblingIndex() + 1);
        }
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        var panel = go.AddComponent<HolodeckMenuPanel>();
        panel.Initialize(onStartNewRun, onContinueRun, canContinueRun, onTutorial, onRunHistory, onReturnToHub);
        return panel;
    }

    private void Initialize(
        Action onStartNewRun,
        Action onContinueRun,
        bool canContinueRun,
        Action onTutorial,
        Action onRunHistory,
        Action onReturnToHub)
    {
        EnsureSprites();

        _panelCanvasGroup = GetComponent<CanvasGroup>();
        _panelCanvasGroup.alpha = 1f;
        _panelCanvasGroup.blocksRaycasts = true;

        var actionWindow = Game.Session?.Location?.actionBubblesWindow as UiWindowActionBubbles;
        if (actionWindow != null)
        {
            _sfxOver = actionWindow.sfxBubbleOver;
            _sfxSelect = actionWindow.sfxBubbleSelect;
            _pauseDef = actionWindow.pauseDefinition;
        }

        if (Game.Session?.Dialog?.dialogOptionsWindow is UiWindowDialogOptions dialogWindow)
        {
            if (_sfxOver == null) _sfxOver = dialogWindow.sfxOptionOver;
            if (_sfxSelect == null) _sfxSelect = dialogWindow.sfxOptionSelect;
            if (_pauseDef == null) _pauseDef = dialogWindow.pauseDefinition;
        }

        var font = ResolveUiFont();

        ModInterface.Log.Message(
            $"RogueDate: HolodeckMenuPanel initialized (pauseDef={(_pauseDef != null ? _pauseDef.name : "null")}, "
            + $"isPaused={(_pauseDef != null && Game.Manager.Time.IsPaused(_pauseDef))}, "
            + $"containerActive={transform.parent.gameObject.activeInHierarchy}, "
            + $"font={(font != null ? font.name : "null")}).");

        AddButton("Start New Run", new Vector2(-390f, 195f), font, onStartNewRun, true);
        AddButton("Continue Run", new Vector2(-345f, 95f), font, onContinueRun, canContinueRun);
        AddButton("Tutorial", new Vector2(-390f, -5f), font, onTutorial, true);
        AddButton("Run History", new Vector2(-345f, -105f), font, onRunHistory, true);
        AddButton("Return to Hub", new Vector2(-390f, -205f), font, onReturnToHub, true);

        Show();
    }

    private void AddButton(string label, Vector2 position, Font font, Action onClick, bool interactable)
    {
        var rootGo = new GameObject($"HolodeckBtn_{label}", typeof(RectTransform), typeof(CanvasGroup));
        rootGo.layer = gameObject.layer;

        var rootRect = rootGo.GetComponent<RectTransform>();
        rootRect.SetParent(transform, false);
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = position;
        rootRect.sizeDelta = new Vector2(310f, 82f);

        var cg = rootGo.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = true;
        rootRect.localScale = new Vector3(0.25f, 0.25f, 1f);

        var floatGo = new GameObject("FloatContainer", typeof(RectTransform));
        floatGo.layer = gameObject.layer;
        var floatRect = floatGo.GetComponent<RectTransform>();
        floatRect.SetParent(rootRect, false);
        floatRect.anchorMin = Vector2.zero;
        floatRect.anchorMax = Vector2.one;
        floatRect.offsetMin = Vector2.zero;
        floatRect.offsetMax = Vector2.zero;

        var bgGo = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ButtonBehavior));
        bgGo.layer = gameObject.layer;
        var bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.SetParent(floatRect, false);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        var bgImage = bgGo.GetComponent<Image>();
        bgImage.sprite = _pillFillSprite;
        bgImage.type = Image.Type.Sliced;
        bgImage.color = BgNormalColor;
        bgImage.raycastTarget = true;

        var borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderGo.layer = gameObject.layer;
        var borderRect = borderGo.GetComponent<RectTransform>();
        borderRect.SetParent(floatRect, false);
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;

        var borderImage = borderGo.GetComponent<Image>();
        borderImage.sprite = _pillBorderSprite;
        borderImage.type = Image.Type.Sliced;
        borderImage.color = BorderNormalColor;
        borderImage.raycastTarget = false;

        var labelColor = interactable
            ? new Color(0.84f, 0.97f, 1f, 1f)
            : new Color(0.55f, 0.68f, 0.78f, 0.65f);
        var tmpFont = RogueUiFactory.ResolveTmpFont("exo_bold");
        if (tmpFont != null)
        {
            var labelTmp = RogueUiFactory.CreateTmpText(
                "Label",
                floatRect,
                label,
                27f,
                labelColor,
                TextAlignmentOptions.Center,
                "exo_bold",
                "exo_bold_phone");
            labelTmp.rectTransform.offsetMin = new Vector2(16f, 6f);
            labelTmp.rectTransform.offsetMax = new Vector2(-16f, -6f);
        }
        else
        {
            var shadowText = RogueUiFactory.CreateText(
                "LabelShadow",
                floatRect,
                label,
                28,
                new Color(0f, 0.05f, 0.14f, 0.85f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            shadowText.rectTransform.offsetMin = new Vector2(18f, 4f);
            shadowText.rectTransform.offsetMax = new Vector2(-14f, -8f);

            var text = RogueUiFactory.CreateText(
                "Label",
                floatRect,
                label,
                28,
                labelColor,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            text.rectTransform.offsetMin = new Vector2(16f, 6f);
            text.rectTransform.offsetMax = new Vector2(-16f, -6f);
        }

        var buttonBehavior = bgGo.GetComponent<ButtonBehavior>();
        buttonBehavior.ignoreDragDrop = true;

        var entry = new MenuButtonEntry
        {
            Root = rootRect,
            CanvasGroup = cg,
            FloatContainer = floatRect,
            ButtonBehavior = buttonBehavior,
            BackgroundImage = bgImage,
            BorderImage = borderImage,
            OnClick = interactable ? onClick : null
        };

        if (!interactable)
        {
            bgImage.color = new Color(0.08f, 0.11f, 0.16f, 0.55f);
            borderImage.color = new Color(0.32f, 0.50f, 0.62f, 0.45f);
            bgImage.raycastTarget = false;
        }
        else
        {
            buttonBehavior.ButtonEnterEvent += _ => OnButtonEnter(entry);
            buttonBehavior.ButtonExitEvent += _ => OnButtonExit(entry);
            buttonBehavior.ButtonPressedEvent += _ => OnButtonPressed(entry);
        }

        _buttons.Add(entry);
    }

    public void Show()
    {
        if (_destroyed) return;

        if (!CanvasUpdateRegistry.IsRebuildingLayout() && !CanvasUpdateRegistry.IsRebuildingGraphics())
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
            Canvas.ForceUpdateCanvases();
        }

        _panelCanvasGroup.alpha = 1f;
        _panelCanvasGroup.blocksRaycasts = true;
        _showElapsed = 0f;
        _loggedDiagnostics = false;

        TweenUtils.KillTween(_showHideSequence, false, true);
        _showHideSequence = DOTween.Sequence();

        for (int i = 0; i < _buttons.Count; i++)
        {
            var entry = _buttons[i];
            StartIdleFloat(entry);

            float delay = 0.045f * i;
            _showHideSequence.Insert(delay, entry.Root.DOScale(Vector3.one, 0.45f).SetEase(Ease.OutBack));
            _showHideSequence.Insert(delay, entry.CanvasGroup.DOFade(1f, 0.35f).SetEase(Ease.Linear));
        }

        _showHideSequence.OnComplete(() =>
        {
            if (_destroyed) return;
            EnsureButtonsVisible();
        });

        _showHideSequence.Play();
    }

    private void Update()
    {
        if (_destroyed || _isClosing || _loggedDiagnostics) return;

        _showElapsed += Time.unscaledDeltaTime;
        if (_showElapsed < 0.75f) return;

        _loggedDiagnostics = true;
        EnsureButtonsVisible();
    }

    private void EnsureButtonsVisible()
    {
        _panelCanvasGroup.alpha = 1f;
        _panelCanvasGroup.blocksRaycasts = true;

        for (int i = 0; i < _buttons.Count; i++)
        {
            var entry = _buttons[i];
            entry.Root.localScale = Vector3.one;
            entry.CanvasGroup.alpha = 1f;
            entry.CanvasGroup.blocksRaycasts = true;
        }
    }

    public void Hide() => HideInternal(null);

    private void HideInternal(MenuButtonEntry selected)
    {
        if (_destroyed || _isClosing) return;
        _isClosing = true;
        _panelCanvasGroup.blocksRaycasts = false;

        TweenUtils.KillTween(_showHideSequence, false, true);
        _showHideSequence = DOTween.Sequence();

        int staggerIdx = 0;
        for (int i = 0; i < _buttons.Count; i++)
        {
            var entry = _buttons[i];
            if (entry == selected)
            {
                _showHideSequence.Insert(0f, entry.Root.DOScale(new Vector3(1.35f, 1.35f, 1f), 0.16f).SetEase(Ease.InSine));
                _showHideSequence.Insert(0f, entry.CanvasGroup.DOFade(0f, 0.16f).SetEase(Ease.OutSine));
            }
            else
            {
                float delay = 0.032f * staggerIdx++;
                _showHideSequence.Insert(delay, entry.Root.DOScale(new Vector3(0.25f, 0.25f, 1f), 0.38f).SetEase(Ease.InBack));
                _showHideSequence.Insert(delay, entry.CanvasGroup.DOFade(0f, 0.38f).SetEase(Ease.Linear));
            }
        }

        _showHideSequence.Play();
    }

    private void StartIdleFloat(MenuButtonEntry entry)
    {
        bool dirY = UnityEngine.Random.Range(0, 2) == 0;
        entry.FloatContainer.localPosition = new Vector3(0f, dirY ? -6f : 6f, 0f);

        entry.FloatY = entry.FloatContainer
            .DOLocalMoveY(dirY ? 6f : -6f, 2f, false)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
        PlayTween(entry.FloatY, UnityEngine.Random.Range(0f, 2f));
        entry.FloatY.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);

        bool dirX = UnityEngine.Random.Range(0, 2) == 0;
        entry.FloatX = DOTween.Sequence().SetLoops(-1, LoopType.Restart);
        entry.FloatX.Insert(0f, entry.FloatContainer.DOLocalMoveX(dirX ? 6f : -6f, 1.2f, false).SetEase(Ease.OutSine));
        entry.FloatX.Insert(1.2f, entry.FloatContainer.DOLocalMoveX(0f, 1.2f, false).SetEase(Ease.InSine));
        entry.FloatX.Insert(2.4f, entry.FloatContainer.DOLocalMoveX(dirX ? -6f : 6f, 1.2f, false).SetEase(Ease.OutSine));
        entry.FloatX.Insert(3.6f, entry.FloatContainer.DOLocalMoveX(0f, 1.2f, false).SetEase(Ease.InSine));
        PlayTween(entry.FloatX, UnityEngine.Random.Range(0f, 4.8f));
        entry.FloatX.timeScale = UnityEngine.Random.Range(0.8f, 1.25f);
    }

    private void OnButtonEnter(MenuButtonEntry entry)
    {
        if (_isClosing) return;

        entry.BackgroundImage.color = BgHoverColor;
        entry.BorderImage.color = BorderHoverColor;

        Game.Manager.Time.KillTween(entry.HoverScale, false, true);
        entry.HoverScale = entry.FloatContainer.DOScale(new Vector3(1.07f, 1.07f, 1f), 0.14f).SetEase(Ease.OutBack);
        PlayTween(entry.HoverScale, 0f);

        if (_sfxOver != null)
        {
            var link = Game.Manager.Audio.Play(AudioCategory.SOUND, _sfxOver, null);
            if (link?.audioSource != null)
            {
                link.audioSource.pitch = UnityEngine.Random.Range(1f, 2f);
            }
        }
    }

    private void OnButtonExit(MenuButtonEntry entry)
    {
        if (_isClosing) return;

        entry.BackgroundImage.color = BgNormalColor;
        entry.BorderImage.color = BorderNormalColor;

        Game.Manager.Time.KillTween(entry.HoverScale, false, true);
        entry.HoverScale = entry.FloatContainer.DOScale(entry.BaseScale, 0.14f).SetEase(Ease.OutSine);
        PlayTween(entry.HoverScale, 0f);
    }

    private void PlayTween(Sequence sequence, float goTo)
    {
        if (sequence == null) return;

        if (_pauseDef != null)
        {
            Game.Manager.Time.Play(sequence, _pauseDef, goTo);
            return;
        }

        PlayTweenFallback(sequence, goTo);
    }

    private void PlayTween(Tweener tweener, float goTo)
    {
        if (tweener == null) return;

        if (_pauseDef != null)
        {
            Game.Manager.Time.Play(tweener, _pauseDef, goTo);
            return;
        }

        PlayTweenFallback(tweener, goTo);
    }

    private static void PlayTweenFallback(Tween tween, float goTo)
    {
        if (goTo > 0f)
        {
            tween.Goto(goTo, true);
        }

        tween.Play();
    }

    private void OnButtonPressed(MenuButtonEntry entry)
    {
        if (_isClosing) return;

        if (_sfxSelect != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, _sfxSelect, _pauseDef);
        }

        if (entry == _buttons[_buttons.Count - 1])
        {
            HideInternal(entry);
        }

        entry.OnClick?.Invoke();
    }

    private static Font ResolveUiFont()
    {
        var dialogFont = Game.Session?.gameCanvas?.dollRight?.dialogText?.font;
        if (dialogFont != null) return dialogFont;

        if (Game.Session?.Dialog?.dialogOptionsWindow is UiWindowDialogOptions optWin
            && optWin.dialogOptions?.Count > 0
            && optWin.dialogOptions[0]?.dialogLabel?.font != null)
        {
            return optWin.dialogOptions[0].dialogLabel.font;
        }

        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private static void EnsureSprites()
    {
        if (_pillFillSprite != null && _pillBorderSprite != null) return;

        const int w = 96;
        const int h = 64;
        const float radius = 22f;
        const float borderThickness = 3f;
        var borderVec = new Vector4(26f, 26f, 26f, 26f);

        var fillPixels = new Color32[w * h];
        var borderPixels = new Color32[w * h];

        float halfW = w * 0.5f;
        float halfH = h * 0.5f;
        float boxW = halfW - radius - 1f;
        float boxH = halfH - radius - 1f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = Mathf.Abs(x + 0.5f - halfW) - boxW;
                float py = Mathf.Abs(y + 0.5f - halfH) - boxH;
                float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                    + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                float fillAlpha = Mathf.Clamp01(0.5f - dist);
                float vGrad = Mathf.Lerp(0.82f, 1.0f, (float)y / h);
                byte lum = (byte)Mathf.RoundToInt(255f * vGrad);
                fillPixels[y * w + x] = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(fillAlpha * 255f));

                float innerAlpha = Mathf.Clamp01(0.5f - (dist + borderThickness));
                float borderAlpha = Mathf.Clamp01(fillAlpha - innerAlpha);
                borderPixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(borderAlpha * 255f));
            }
        }

        _pillFillSprite = CreateSlicedSprite("RogueDate_PillFill", w, h, fillPixels, borderVec);
        _pillBorderSprite = CreateSlicedSprite("RogueDate_PillBorder", w, h, borderPixels, borderVec);
    }

    private static Sprite CreateSlicedSprite(string name, int w, int h, Color32[] pixels, Vector4 border)
    {
        var tex = new Texture2D(w, h, TextureFormat.ARGB32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        return Sprite.Create(
            tex,
            new Rect(0f, 0f, w, h),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            border);
    }

    private void OnDestroy()
    {
        _destroyed = true;
        ModInterface.Log.Message("RogueDate: HolodeckMenuPanel destroyed.");
        TweenUtils.KillTween(_showHideSequence, false, true);

        for (int i = 0; i < _buttons.Count; i++)
        {
            var entry = _buttons[i];
            Game.Manager?.Time?.KillTween(entry.FloatY, false, true);
            Game.Manager?.Time?.KillTween(entry.FloatX, false, true);
            Game.Manager?.Time?.KillTween(entry.HoverScale, false, true);
        }
        _buttons.Clear();
    }
}
