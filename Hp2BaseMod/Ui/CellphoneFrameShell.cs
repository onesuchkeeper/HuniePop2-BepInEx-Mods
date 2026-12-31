using System;
using DG.Tweening;
using Hp2BaseMod.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Reusable HuniePop 2 cellphone shell matching the canonical 1138x690 metal frame,
/// 1056x566 clipped screen layers, flash overlay, backdrop scrim, bottom bezel tab bar,
/// and slide open/close transitions.
/// </summary>
public sealed class CellphoneFrameShell : MonoBehaviour
{
    private const float PHONE_WIDTH = 1138f;
    private const float PHONE_HEIGHT = 690f;
    private const float CLOSED_Y = -720f;
    private const float SCREEN_WIDTH = 1056f;
    private const float SCREEN_HEIGHT = 566f;
    private const float SCREEN_OFFSET_Y = 83f;
    private const float TAB_BAR_HEIGHT = 64f;
    private const float TAB_BAR_OFFSET_Y = 38f;

    private RectTransform _phoneRect;
    private RectTransform _screenRoot;
    private RectTransform _tabBarRect;
    private CanvasGroup _scrimCg;
    private CanvasGroup _flashCg;
    private bool _isOpen;
    private Tween _slideTween;
    private Tween _flashTween;

    /// <summary>Root container inside the clipped cellphone screen for active tab/view content.</summary>
    public RectTransform ScreenRoot => _screenRoot;

    /// <summary>Root container along the bottom bezel holding app tab buttons.</summary>
    public RectTransform TabBarRoot => _tabBarRect;

    /// <summary>RectTransform of the sliding 1138x690 phone frame.</summary>
    public RectTransform PhoneRect => _phoneRect;

    /// <summary>CanvasGroup controlling the dim backdrop scrim behind the phone frame.</summary>
    public CanvasGroup ScrimCanvasGroup => _scrimCg;

    /// <summary>True while the phone frame is currently open or sliding open.</summary>
    public bool IsOpen => _isOpen;

    /// <summary>Invoked when the user clicks the backdrop scrim.</summary>
    public Action OnScrimClicked { get; set; }

    /// <summary>Invoked whenever the shell is destroyed (e.g., to release modal state or pause tokens).</summary>
    public Action OnDestroyed { get; set; }

    /// <summary>
    /// Creates an initially hidden <see cref="CellphoneFrameShell"/> under <paramref name="parent"/>.
    /// </summary>
    public static CellphoneFrameShell Create(Transform parent, string name = "Mod_CellphoneHost")
    {
        if (parent == null)
        {
            throw new ArgumentNullException(nameof(parent));
        }

        var hostGo = new GameObject(name, typeof(RectTransform));
        hostGo.layer = parent.gameObject.layer;
        var hostRect = hostGo.GetComponent<RectTransform>();
        hostRect.SetParent(parent, false);
        hostRect.anchorMin = Vector2.zero;
        hostRect.anchorMax = Vector2.one;
        hostRect.offsetMin = Vector2.zero;
        hostRect.offsetMax = Vector2.zero;

        var scrimGo = new GameObject("BackdropScrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(Button));
        scrimGo.layer = hostGo.layer;
        var scrimRect = scrimGo.GetComponent<RectTransform>();
        scrimRect.SetParent(hostRect, false);
        scrimRect.anchorMin = Vector2.zero;
        scrimRect.anchorMax = Vector2.one;
        scrimRect.offsetMin = Vector2.zero;
        scrimRect.offsetMax = Vector2.zero;
        scrimGo.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.08f, 0.45f);
        var scrimCg = scrimGo.GetComponent<CanvasGroup>();
        scrimCg.alpha = 0f;
        scrimCg.blocksRaycasts = false;

        var phoneGo = new GameObject("PhoneFrame", typeof(RectTransform));
        phoneGo.layer = hostGo.layer;
        var phoneRect = phoneGo.GetComponent<RectTransform>();
        phoneRect.SetParent(hostRect, false);
        phoneRect.anchorMin = new Vector2(0.5f, 0f);
        phoneRect.anchorMax = new Vector2(0.5f, 0f);
        phoneRect.pivot = new Vector2(0.5f, 0f);
        phoneRect.sizeDelta = new Vector2(PHONE_WIDTH, PHONE_HEIGHT);
        phoneRect.anchoredPosition = new Vector2(0f, CLOSED_Y);

        var screenMaskGo = new GameObject("ScreenMask", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        screenMaskGo.layer = hostGo.layer;
        var screenMaskRect = screenMaskGo.GetComponent<RectTransform>();
        screenMaskRect.SetParent(phoneRect, false);
        screenMaskRect.anchorMin = new Vector2(0.5f, 0f);
        screenMaskRect.anchorMax = new Vector2(0.5f, 0f);
        screenMaskRect.pivot = new Vector2(0.5f, 0f);
        screenMaskRect.sizeDelta = new Vector2(SCREEN_WIDTH, SCREEN_HEIGHT);
        screenMaskRect.anchoredPosition = new Vector2(0f, SCREEN_OFFSET_Y);
        screenMaskGo.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.18f, 1f);

        AddFullscreenScreenLayer(screenMaskRect, hostGo.layer, "Darkness", ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_black"), Color.black, 1f);
        var phoneBg = ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_background");
        AddFullscreenScreenLayer(screenMaskRect, hostGo.layer, "Background", phoneBg, phoneBg != null ? Color.white : new Color(0.05f, 0.12f, 0.25f, 1f), 1f);
        AddFullscreenScreenLayer(screenMaskRect, hostGo.layer, "Checkboard", ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_checkboard"), Color.white, 15f / 255f, new Vector2(1156f, 666f));
        AddFullscreenScreenLayer(screenMaskRect, hostGo.layer, "Scanlines", ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_scanlines"), Color.white, 10f / 255f, new Vector2(1056f, 590f));

        var contentGo = new GameObject("ScreenContent", typeof(RectTransform));
        contentGo.layer = hostGo.layer;
        var screenRect = contentGo.GetComponent<RectTransform>();
        screenRect.SetParent(screenMaskRect, false);
        screenRect.anchorMin = Vector2.zero;
        screenRect.anchorMax = Vector2.one;
        screenRect.offsetMin = Vector2.zero;
        screenRect.offsetMax = Vector2.zero;

        AddFullscreenScreenLayer(screenMaskRect, hostGo.layer, "InnerShadow", ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_shadow"), Color.white, 1f);

        var flashGo = new GameObject("Flasher", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        flashGo.layer = hostGo.layer;
        var flashRect = flashGo.GetComponent<RectTransform>();
        flashRect.SetParent(screenMaskRect, false);
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;
        var flashImg = flashGo.GetComponent<Image>();
        flashImg.sprite = ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_flasher");
        flashImg.color = Color.white;
        flashImg.raycastTarget = false;
        var flashCg = flashGo.GetComponent<CanvasGroup>();
        flashCg.alpha = 0f;
        flashCg.blocksRaycasts = false;
        flashCg.interactable = false;

        var borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderGo.layer = hostGo.layer;
        var borderRect = borderGo.GetComponent<RectTransform>();
        borderRect.SetParent(phoneRect, false);
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;
        var borderSprite = ModInterface.Assets.TryFindLoadedAsset<Sprite>("ui_phone_border");
        var borderImg = borderGo.GetComponent<Image>();
        borderImg.raycastTarget = false;
        if (borderSprite != null)
        {
            borderImg.sprite = borderSprite;
            borderImg.type = Image.Type.Simple;
            borderImg.preserveAspect = false;
            borderImg.color = Color.white;
        }
        else
        {
            ModUiFactory.EnsureFallbackSprites();
            borderImg.color = new Color(0.06f, 0.14f, 0.28f, 0.98f);
        }

        var tabBarGo = new GameObject("TabBar", typeof(RectTransform));
        tabBarGo.layer = hostGo.layer;
        var tabBarRect = tabBarGo.GetComponent<RectTransform>();
        tabBarRect.SetParent(phoneRect, false);
        tabBarRect.anchorMin = new Vector2(0.5f, 0f);
        tabBarRect.anchorMax = new Vector2(0.5f, 0f);
        tabBarRect.pivot = new Vector2(0.5f, 0f);
        tabBarRect.sizeDelta = new Vector2(SCREEN_WIDTH, TAB_BAR_HEIGHT);
        tabBarRect.anchoredPosition = new Vector2(0f, TAB_BAR_OFFSET_Y);

        var shell = hostGo.AddComponent<CellphoneFrameShell>();
        shell._phoneRect = phoneRect;
        shell._screenRoot = screenRect;
        shell._tabBarRect = tabBarRect;
        shell._scrimCg = scrimCg;
        shell._flashCg = flashCg;

        scrimGo.GetComponent<Button>().onClick.AddListener(() =>
        {
            shell.OnScrimClicked?.Invoke();
        });

        hostGo.SetActive(false);
        return shell;
    }

    /// <summary>
    /// Adds a cellphone app button along <see cref="TabBarRoot"/> at <paramref name="xPos"/>.
    /// </summary>
    public Button AddTabButton(
        string name,
        string fallbackLabel,
        string spriteName,
        float xPos,
        Action onClick,
        out Image tabImage,
        float width = 170f,
        float height = 56f)
    {
        var normal = !string.IsNullOrEmpty(spriteName) ? ModInterface.Assets.TryFindLoadedAsset<Sprite>(spriteName) : null;
        var over = !string.IsNullOrEmpty(spriteName) ? ModInterface.Assets.TryFindLoadedAsset<Sprite>(spriteName + "_over") : null;

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(_tabBarRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(xPos, -32f);

        var img = go.GetComponent<Image>();
        img.sprite = normal;
        img.preserveAspect = normal != null;
        if (normal != null)
        {
            img.SetNativeSize();
        }
        else
        {
            img.color = new Color(0.10f, 0.26f, 0.48f, 0.96f);
            var lbl = ModUiFactory.CreateTmpText(
                "Lbl",
                go.transform,
                fallbackLabel ?? string.Empty,
                16f,
                Color.white,
                TextAlignmentOptions.Center,
                "exo_bold",
                "exo_bold_phone");
            lbl.raycastTarget = false;
        }

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            UiAudioUtility.PlayPhoneTab();
            onClick?.Invoke();
        });

        var hover = go.AddComponent<ModUiFactory.ButtonHoverSwapBehavior>();
        hover.Image = img;
        hover.Normal = normal;
        hover.Over = over;
        hover.Button = btn;

        tabImage = img;
        return btn;
    }

    /// <summary>
    /// Shows or hides the bottom bezel tab bar.
    /// </summary>
    public void SetTabBarVisible(bool visible)
    {
        if (_tabBarRect != null)
        {
            _tabBarRect.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Activates the host and slides the phone frame up onto screen.
    /// </summary>
    public void Open(float targetX = 0f, float scrimAlpha = 0.65f, bool scrimBlocksRaycasts = true)
    {
        gameObject.SetActive(true);
        if (_isOpen)
        {
            _phoneRect.anchoredPosition = new Vector2(targetX, 0f);
            return;
        }

        _isOpen = true;
        _scrimCg.blocksRaycasts = scrimBlocksRaycasts;
        KillTweens();
        _phoneRect.anchoredPosition = new Vector2(targetX, CLOSED_Y);

        var seq = DOTween.Sequence();
        seq.Insert(0f, _phoneRect.DOAnchorPosY(0f, 0.28f, false).SetEase(Ease.OutCubic).SetTarget(_phoneRect));
        seq.Insert(0f, _scrimCg.DOFade(scrimAlpha, 0.24f).SetEase(Ease.Linear).SetTarget(_scrimCg));
        seq.Play();
        _slideTween = UiAnimationUtility.Track(gameObject, seq);
        Flash(0.65f, 0.20f);
        UiAudioUtility.PlayPhoneOpen();
    }

    /// <summary>
    /// Slides the phone frame back down off screen, deactivates the host, and invokes <paramref name="onClosed"/>.
    /// </summary>
    public void Close(Action onClosed = null)
    {
        if (!_isOpen)
        {
            onClosed?.Invoke();
            return;
        }

        UiTooltipUtility.HideAllTooltips();
        _isOpen = false;
        _scrimCg.blocksRaycasts = false;
        KillTweens();
        Flash(0.55f, 0.16f);

        var seq = DOTween.Sequence();
        seq.Insert(0f, _phoneRect.DOAnchorPosY(CLOSED_Y, 0.24f, false).SetEase(Ease.InCubic).SetTarget(_phoneRect));
        seq.Insert(0f, _scrimCg.DOFade(0f, 0.22f).SetEase(Ease.Linear).SetTarget(_scrimCg));
        seq.OnComplete(() =>
        {
            if (gameObject != null) gameObject.SetActive(false);
            onClosed?.Invoke();
        });
        seq.Play();
        _slideTween = UiAnimationUtility.Track(gameObject, seq);
        UiAudioUtility.PlayPhoneClose();
    }

    /// <summary>
    /// Triggers the white screen flash transition overlay on the cellphone screen.
    /// </summary>
    public void Flash(float startAlpha = 0.50f, float duration = 0.14f)
    {
        if (_flashCg == null) return;
        if (_flashTween != null && _flashTween.active)
        {
            _flashTween.Kill(false);
        }

        _flashCg.DOKill(false);
        _flashCg.alpha = startAlpha;
        var tw = _flashCg.DOFade(0f, duration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetTarget(_flashCg);
        tw.Play();
        _flashTween = UiAnimationUtility.Track(gameObject, tw);
    }

    private static void AddFullscreenScreenLayer(Transform parent, int layer, string name, Sprite sp, Color tint, float alpha, Vector2? fixedSize = null)
    {
        if (sp == null && name != "Darkness" && name != "Background") return;

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        if (fixedSize.HasValue)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = fixedSize.Value;
        }
        else
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = new Color(tint.r, tint.g, tint.b, alpha);
        img.raycastTarget = false;
    }

    private void KillTweens()
    {
        if (_slideTween != null && _slideTween.active)
        {
            _slideTween.Kill(false);
        }

        _slideTween = null;
        if (_flashTween != null && _flashTween.active)
        {
            _flashTween.Kill(false);
        }

        _flashTween = null;
    }

    private void OnDestroy()
    {
        KillTweens();
        OnDestroyed?.Invoke();
    }
}
