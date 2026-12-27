// Hp2BaseMod 2026, By OneSuchKeeper

using DG.Tweening;
using Hp2BaseMod.Ui;
using UnityEngine;
using UnityEngine.UI;

public class LogPopupBehaviour : MonoBehaviour
{
    private const float OPEN_DURATION = 0.24f;
    private const float CLOSE_DURATION = 0.14f;
    private const float BLOCKER_ALPHA = 0.75f;

    private GameObject _canvasGO;
    private GameObject _windowGO;
    private RectTransform _windowRT;
    private CanvasGroup _windowGroup;
    private Image _blockerImg;
    private Text _titleText;
    private Text _text;
    private ScrollRect _scrollRect;
    private Image _cornerImage;
    private Sequence _animSequence;
    private bool _isClosing;
    public Texture2D cornerTexture;

    public void ShowMessage(string message, string title, Color accentColor, int sortingOrder, Sprite cornerSprite = null)
    {
        if (_canvasGO == null)
        {
            CreateUI(title, accentColor, sortingOrder);
        }

        if (_titleText != null)
        {
            _titleText.text = title;
        }

        if (cornerSprite != null)
        {
            ApplyCornerSprite(cornerSprite);
        }
        else if (cornerTexture != null)
        {
            ApplyCornerTexture(cornerTexture);
        }
        else if (_cornerImage != null)
        {
            _cornerImage.enabled = false;
        }

        _canvasGO.SetActive(true);
        SetMessage(message);
        PlayOpenAnimation();
    }

    public void ApplyCornerTexture(Texture2D texture)
    {
        if (_cornerImage != null && texture != null)
        {
            ApplyCornerSprite(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f)));
        }
    }

    public void ApplyCornerSprite(Sprite sprite)
    {
        if (_cornerImage != null)
        {
            _cornerImage.sprite = sprite;
            _cornerImage.preserveAspect = true;
            _cornerImage.enabled = sprite != null;
        }
    }

    private void Update()
    {
        if (_canvasGO != null && _canvasGO.activeSelf && !_isClosing && Input.GetKeyDown(KeyCode.Escape))
        {
            Hide();
        }
    }

    private void OnDestroy()
    {
        _animSequence?.Kill();
    }

    private void PlayOpenAnimation()
    {
        _animSequence?.Kill();
        _isClosing = false;

        if (_blockerImg != null)
        {
            _blockerImg.raycastTarget = true;
            _blockerImg.color = new Color(0f, 0f, 0f, 0f);
        }

        if (_windowGroup != null)
        {
            _windowGroup.blocksRaycasts = true;
            _windowGroup.alpha = 0f;
        }

        if (_windowRT != null)
        {
            _windowRT.localScale = new Vector3(0.84f, 0.84f, 1f);
        }

        var hasCorner = _cornerImage != null && _cornerImage.enabled;
        if (hasCorner)
        {
            _cornerImage.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
            _cornerImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -15f);
        }

        _animSequence = DOTween.Sequence().SetUpdate(true);
        if (_blockerImg != null)
        {
            _animSequence.Insert(0f, _blockerImg.DOFade(BLOCKER_ALPHA, OPEN_DURATION * 0.8f).SetEase(Ease.OutQuad));
        }

        if (_windowGroup != null)
        {
            _animSequence.Insert(0f, _windowGroup.DOFade(1f, OPEN_DURATION * 0.75f).SetEase(Ease.OutQuad));
        }

        if (_windowRT != null)
        {
            _animSequence.Insert(0f, _windowRT.DOScale(Vector3.one, OPEN_DURATION).SetEase(Ease.OutBack));
        }

        if (hasCorner)
        {
            _animSequence.Insert(0.05f, _cornerImage.rectTransform.DOScale(Vector3.one, OPEN_DURATION).SetEase(Ease.OutBack));
            _animSequence.Insert(0.05f, _cornerImage.rectTransform.DOLocalRotate(Vector3.zero, OPEN_DURATION).SetEase(Ease.OutBack));
        }

        _animSequence.Play();
    }

    private void Hide()
    {
        if (_isClosing || _canvasGO == null || !_canvasGO.activeSelf)
        {
            return;
        }

        _isClosing = true;
        _animSequence?.Kill();

        if (_windowGroup != null)
        {
            _windowGroup.blocksRaycasts = false;
        }

        if (_blockerImg != null)
        {
            _blockerImg.raycastTarget = false;
        }

        _animSequence = DOTween.Sequence().SetUpdate(true);
        if (_blockerImg != null)
        {
            _animSequence.Insert(0f, _blockerImg.DOFade(0f, CLOSE_DURATION).SetEase(Ease.InQuad));
        }

        if (_windowGroup != null)
        {
            _animSequence.Insert(0f, _windowGroup.DOFade(0f, CLOSE_DURATION).SetEase(Ease.InQuad));
        }

        if (_windowRT != null)
        {
            _animSequence.Insert(0f, _windowRT.DOScale(new Vector3(0.9f, 0.9f, 1f), CLOSE_DURATION).SetEase(Ease.InQuad));
        }

        _animSequence.OnComplete(() =>
        {
            _isClosing = false;
            if (_canvasGO != null)
            {
                _canvasGO.SetActive(false);
            }
        });
        _animSequence.Play();
    }

    private void CreateUI(string title, Color accentColor, int sortingOrder)
    {
        var uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var logFont = BaseModAssets.MonospaceFont ?? uiFont;

        // Canvas
        _canvasGO = new GameObject("PopupCanvas");
        _canvasGO.transform.SetParent(transform);
        var canvas = _canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        _canvasGO.AddComponent<CanvasScaler>();
        _canvasGO.AddComponent<GraphicRaycaster>();
        // Fullscreen blocker with darker overlay 
        var blocker = new GameObject("Blocker");
        blocker.transform.SetParent(_canvasGO.transform);
        _blockerImg = blocker.AddComponent<Image>();
        _blockerImg.color = new Color(0, 0, 0, BLOCKER_ALPHA);
        var blockerRT = blocker.GetComponent<RectTransform>();
        blockerRT.anchorMin = Vector2.zero;
        blockerRT.anchorMax = Vector2.one;
        blockerRT.offsetMin = Vector2.zero;
        blockerRT.offsetMax = Vector2.zero;
        // Window
        _windowGO = new GameObject("Window");
        _windowGO.transform.SetParent(_canvasGO.transform);
        var windowImg = _windowGO.AddComponent<Image>();
        windowImg.color = new Color(0.15f, 0.12f, 0.15f, 1f);
        // Dark purple-gray 
        _windowRT = _windowGO.GetComponent<RectTransform>();
        _windowRT.sizeDelta = new Vector2(1120, 640);
        _windowRT.anchorMin = new Vector2(0.5f, 0.5f);
        _windowRT.anchorMax = new Vector2(0.5f, 0.5f);
        _windowRT.pivot = new Vector2(0.5f, 0.5f);
        _windowRT.anchoredPosition = Vector2.zero;
        _windowGroup = _windowGO.AddComponent<CanvasGroup>();
        // Window Shadow (parented to window so it animates together)
        var shadowGO = new GameObject("Shadow");
        shadowGO.transform.SetParent(_windowGO.transform);
        shadowGO.transform.SetAsFirstSibling();
        var shadowImg = shadowGO.AddComponent<Image>();
        shadowImg.color = new Color(0, 0, 0, 0.6f);
        shadowImg.raycastTarget = false;
        var shadowRT = shadowGO.GetComponent<RectTransform>();
        shadowRT.anchorMin = Vector2.zero;
        shadowRT.anchorMax = Vector2.one;
        shadowRT.offsetMin = new Vector2(-5, -10);
        shadowRT.offsetMax = new Vector2(10, 5);
        // Window border 
        var borderGO = new GameObject("Border");
        borderGO.transform.SetParent(_windowGO.transform);
        var borderOutline = borderGO.AddComponent<Outline>();
        borderOutline.effectColor = new Color(
            Mathf.Min(1f, accentColor.r + 0.1f),
            Mathf.Min(1f, accentColor.g + 0.1f),
            Mathf.Min(1f, accentColor.b + 0.1f),
            1f);
        borderOutline.effectDistance = new Vector2(3, -3);
        var borderImg = borderGO.AddComponent<Image>();
        borderImg.color = Color.clear;
        var borderRT = borderGO.GetComponent<RectTransform>();
        borderRT.anchorMin = Vector2.zero;
        borderRT.anchorMax = Vector2.one;
        borderRT.offsetMin = Vector2.zero;
        borderRT.offsetMax = Vector2.zero;
        // Title Bar
        var titleBarGO = new GameObject("TitleBar");
        titleBarGO.transform.SetParent(_windowGO.transform);
        var titleBarImg = titleBarGO.AddComponent<Image>();
        titleBarImg.color = accentColor;
        var titleBarRT = titleBarGO.GetComponent<RectTransform>();
        titleBarRT.anchorMin = new Vector2(0, 1);
        titleBarRT.anchorMax = new Vector2(1, 1);
        titleBarRT.pivot = new Vector2(0.5f, 1);
        titleBarRT.anchoredPosition = Vector2.zero;
        titleBarRT.sizeDelta = new Vector2(0, 60);
        // Title Text 
        var titleTextGO = new GameObject("TitleText");
        titleTextGO.transform.SetParent(titleBarGO.transform);
        _titleText = titleTextGO.AddComponent<Text>();
        _titleText.text = title;
        _titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        _titleText.fontSize = 24;
        _titleText.fontStyle = FontStyle.Bold;
        _titleText.color = Color.white;
        _titleText.alignment = TextAnchor.MiddleLeft;
        var titleTextRT = titleTextGO.GetComponent<RectTransform>();
        titleTextRT.anchorMin = new Vector2(0, 0);
        titleTextRT.anchorMax = new Vector2(1, 1);
        titleTextRT.offsetMin = new Vector2(20, 0);
        titleTextRT.offsetMax = new Vector2(-20, 0);
        // Title shadow 
        var titleShadow = titleTextGO.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(0, 0, 0, 0.5f);
        titleShadow.effectDistance = new Vector2(2, -2);
        // Content Background
        var contentBgGO = new GameObject("ContentBackground");
        contentBgGO.transform.SetParent(_windowGO.transform);
        var contentBgImg = contentBgGO.AddComponent<Image>();
        contentBgImg.color = new Color(0.08f, 0.08f, 0.1f, 1f);
        // Darker background 
        var contentBgRT = contentBgGO.GetComponent<RectTransform>();
        contentBgRT.anchorMin = new Vector2(0.05f, 0.2f);
        contentBgRT.anchorMax = new Vector2(0.95f, 0.88f);
        contentBgRT.offsetMin = Vector2.zero;
        contentBgRT.offsetMax = Vector2.zero;
        // Content border 
        var contentBorder = contentBgGO.AddComponent<Outline>();
        contentBorder.effectColor = new Color(0.3f, 0.3f, 0.35f, 1f);
        contentBorder.effectDistance = new Vector2(1, -1);
        // Scrollable Text

        var scrollGO = new GameObject("Scroll");
        var scrollImg = scrollGO.AddComponent<Image>();
        scrollImg.color = Color.clear;
        scrollGO.transform.SetParent(_windowGO.transform);
        _scrollRect = scrollGO.AddComponent<ScrollRect>();
        var scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.08f, 0.23f);
        scrollRT.anchorMax = new Vector2(0.92f, 0.85f);
        scrollRT.offsetMin = Vector2.zero; scrollRT.offsetMax = Vector2.zero;

        var viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollGO.transform);
        var vpRT = viewport.AddComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = Vector2.zero; vpRT.offsetMax = Vector2.zero;

        viewport.AddComponent<RectMask2D>();
        _scrollRect.viewport = vpRT;

        _scrollRect.viewport = vpRT;

        var content = new GameObject("Content");
        content.transform.SetParent(viewport.transform);
        var contentRT = content.AddComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0, 1);
        contentRT.anchorMax = new Vector2(1, 1);
        contentRT.pivot = new Vector2(0.5f, 1);
        contentRT.anchoredPosition = Vector2.zero;
        contentRT.sizeDelta = new Vector2(0, 500);
        // Give it initial height 
        _text = content.AddComponent<Text>();
        _text.font = logFont;
        _text.fontSize = 16;
        _text.color = Color.white;
        _text.alignment = TextAnchor.UpperLeft;
        _text.horizontalOverflow = HorizontalWrapMode.Wrap;
        _text.verticalOverflow = VerticalWrapMode.Overflow;
        // Add ContentSizeFitter directly to content with text 
        var fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _scrollRect.content = contentRT;
        _scrollRect.horizontal = false;
        _scrollRect.vertical = true;
        // Buttons
        CreateButton("COPY", new Vector2(-130, 60), new Color(0.35f, 0.35f, 0.55f, 1f), () => GUIUtility.systemCopyBuffer = _text.text);
        CreateButton("OK", new Vector2(130, 60), accentColor, Hide);
        // Corner Image (Top Right) Created last so it's in front
        var cornerImageGO = new GameObject("CornerImage");
        cornerImageGO.transform.SetParent(_windowGO.transform);
        _cornerImage = cornerImageGO.AddComponent<Image>();
        _cornerImage.color = Color.white;
        _cornerImage.preserveAspect = true;
        _cornerImage.enabled = false;
        var cornerRT = cornerImageGO.GetComponent<RectTransform>();
        cornerRT.anchorMin = new Vector2(1, 1);
        cornerRT.anchorMax = new Vector2(1, 1);
        cornerRT.pivot = new Vector2(0.5f, 0.5f);
        // Center pivot so it overflows evenly 
        cornerRT.anchoredPosition = new Vector2(40, 40);
        // Move it 40px outside top and right 
        cornerRT.sizeDelta = new Vector2(180, 180);
        // Set corner texture if available 
        if (cornerTexture != null)
        {
            ApplyCornerTexture(cornerTexture);
        }
    }
    private void CreateButton(string text, Vector2 anchoredPos, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var btnGO = new GameObject(text);
        btnGO.transform.SetParent(_windowGO.transform);
        var rt = btnGO.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(180, 55);
        rt.anchorMin = new Vector2(0.5f, 0);
        rt.anchorMax = new Vector2(0.5f, 0);
        rt.anchoredPosition = anchoredPos;
        var img = btnGO.AddComponent<Image>();
        img.color = color;
        // Button border 
        var outline = btnGO.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.3f);
        outline.effectDistance = new Vector2(2, -2);
        var btn = btnGO.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        // Button highlight 
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.selectedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        btn.colors = colors;
        var txtGO = new GameObject("Text");
        txtGO.transform.SetParent(btnGO.transform);
        var txtRT = txtGO.AddComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;
        var txt = txtGO.AddComponent<Text>();
        txt.text = text;
        txt.color = Color.white;
        txt.fontSize = 16;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        // Text shadow 
        var txtShadow = txtGO.AddComponent<Shadow>();
        txtShadow.effectColor = new Color(0, 0, 0, 0.5f);
        txtShadow.effectDistance = new Vector2(1, -1);
    }
    private void SetMessage(string message)
    {
        _text.text = message;
        // Force canvas and layout updates 
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_scrollRect.content);
        Canvas.ForceUpdateCanvases();
        _scrollRect.verticalNormalizedPosition = 1f;
        // scroll to top 
    }
}

public static class ErrorPopup
{
    private static LogPopupBehaviour _instance;

    public static void Show(string message) => Show(message, "ERROR");

    public static void Show(string message, string title)
    {
        if (_instance == null)
        {
            var go = new GameObject("ErrorPopup");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<LogPopupBehaviour>();
        }

        _instance.ShowMessage(
            message,
            string.IsNullOrWhiteSpace(title) ? "ERROR" : title,
            new Color(0.9f, 0.3f, 0.6f, 1f),
            9999,
            BaseModAssets.IconError);
    }

    public static void SetCornerTexture(Texture2D texture)
    {
        if (_instance != null)
        {
            _instance.ApplyCornerTexture(texture);
        }
    }
}

public static class WarningPopup
{
    private static LogPopupBehaviour _instance;

    public static void Show(string message) => Show(message, "WARNING");

    public static void Show(string message, string title)
    {
        if (_instance == null)
        {
            var go = new GameObject("WarningPopup");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<LogPopupBehaviour>();
        }

        _instance.ShowMessage(
            message,
            string.IsNullOrWhiteSpace(title) ? "WARNING" : title,
            new Color(0.9f, 0.65f, 0.15f, 1f),
            9998,
            BaseModAssets.IconWarning);
    }

    public static void SetCornerTexture(Texture2D texture)
    {
        if (_instance != null)
        {
            _instance.ApplyCornerTexture(texture);
        }
    }
}

public static class SaveChangesPopup
{
    private static LogPopupBehaviour _instance;

    public static void Show(string message)
    {
        if (_instance == null)
        {
            var go = new GameObject("SaveChangesPopup");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<LogPopupBehaviour>();
        }

        _instance.ShowMessage(message, "SAVE FILE CHANGES", new Color(0.3f, 0.55f, 0.9f, 1f), 9998, BaseModAssets.IconInformation);
    }
}

public static class InfoPopup
{
    private static LogPopupBehaviour _instance;

    public static void Show(string message) => Show(message, "INFORMATION");

    public static void Show(string message, string title)
    {
        if (_instance == null)
        {
            var go = new GameObject("InfoPopup");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<LogPopupBehaviour>();
        }

        _instance.ShowMessage(
            message,
            string.IsNullOrWhiteSpace(title) ? "INFORMATION" : title,
            new Color(0.25f, 0.6f, 0.85f, 1f),
            9997,
            BaseModAssets.IconInformation);
    }

    public static void SetCornerTexture(Texture2D texture)
    {
        if (_instance != null)
        {
            _instance.ApplyCornerTexture(texture);
        }
    }
}