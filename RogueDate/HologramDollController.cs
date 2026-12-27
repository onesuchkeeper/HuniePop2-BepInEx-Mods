using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate;

/// <summary>
/// Composites a <see cref="UiDoll"/>'s layered parts into an offscreen <see cref="RenderTexture"/>
/// and displays the unified silhouette through <c>HologramMat</c>, preventing internal layer overlap
/// and keeping scanlines/sweep beams uniform across the entire character.
/// </summary>
internal sealed class HologramDollController : MonoBehaviour
{
    private const int HoloLayer = 30;
    private const float BoundsPadding = 64f;
    private const int MaxRenderTextureSize = 1536;
    private static readonly Vector3 StageOrigin = new(50000f, 50000f, 0f);

    private readonly List<Image> _sourceImages = new();
    private readonly List<Image> _mirrorImages = new();
    private readonly Vector3[] _corners = new Vector3[4];

    private UiDoll _doll;
    private Material _hologramMat;
    private CanvasGroup _partsCanvasGroup;
    private bool _addedCanvasGroup;
    private float _originalPartsAlpha = 1f;
    private bool _originalPartsBlocksRaycasts = true;

    private GameObject _stageRoot;
    private Camera _holoCamera;
    private Canvas _mirrorCanvas;
    private RectTransform _mirrorPartsRoot;
    private RawImage _rawImage;
    private RenderTexture _renderTexture;

    private Rect _captureBounds;
    private bool _hasBounds;
    private bool _cleanedUp;

    private float _baseOpacity = 0.72f;
    private float _baseBrightness = 1.15f;
    private float _baseGlitchStrength = 0.018f;
    private float _baseGlitchThreshold = 0.28f;
    private float _baseFlickerStrength = 0.07f;

    private float _power = 1f;
    private float _glitchBoost;
    private float _brightnessBoost;

    public static HologramDollController Attach(UiDoll doll, Material sourceMaterial, Shader fallbackShader)
    {
        if (doll == null || doll.partsLayer == null || sourceMaterial == null)
        {
            return null;
        }

        var existing = doll.GetComponent<HologramDollController>();
        if (existing != null)
        {
            existing.Cleanup();
            Destroy(existing);
        }

        var controller = doll.gameObject.AddComponent<HologramDollController>();
        controller.Initialize(doll, sourceMaterial, fallbackShader);
        return controller;
    }

    private void Initialize(UiDoll doll, Material sourceMaterial, Shader fallbackShader)
    {
        _doll = doll;

        _hologramMat = new Material(sourceMaterial);
        if ((_hologramMat.shader == null || _hologramMat.shader.name == "Standard") && fallbackShader != null)
        {
            _hologramMat.shader = fallbackShader;
        }
        if (_hologramMat.HasProperty("_UnpremultiplyAlpha"))
        {
            _hologramMat.SetFloat("_UnpremultiplyAlpha", 1f);
        }

        if (_hologramMat.HasProperty("_Opacity")) _baseOpacity = _hologramMat.GetFloat("_Opacity");
        if (_hologramMat.HasProperty("_Brightness")) _baseBrightness = _hologramMat.GetFloat("_Brightness");
        if (_hologramMat.HasProperty("_GlitchStrength")) _baseGlitchStrength = _hologramMat.GetFloat("_GlitchStrength");
        if (_hologramMat.HasProperty("_GlitchThreshold")) _baseGlitchThreshold = _hologramMat.GetFloat("_GlitchThreshold");
        if (_hologramMat.HasProperty("_FlickerStrength")) _baseFlickerStrength = _hologramMat.GetFloat("_FlickerStrength");

        var partsTransform = _doll.partsLayer;
        _partsCanvasGroup = partsTransform.GetComponent<CanvasGroup>();
        if (_partsCanvasGroup == null)
        {
            _partsCanvasGroup = partsTransform.gameObject.AddComponent<CanvasGroup>();
            _addedCanvasGroup = true;
        }
        else
        {
            _addedCanvasGroup = false;
            _originalPartsAlpha = _partsCanvasGroup.alpha;
            _originalPartsBlocksRaycasts = _partsCanvasGroup.blocksRaycasts;
        }
        _partsCanvasGroup.alpha = 0f;
        _partsCanvasGroup.blocksRaycasts = false;

        BuildOffscreenStage();
        BuildDisplayRawImage();
        SyncAndFrame();
        ApplyPowerUniforms();
    }

    public void SetPowerImmediate(float power)
    {
        _power = Mathf.Clamp01(power);
        _glitchBoost = 0f;
        _brightnessBoost = 0f;
        ApplyPowerUniforms();
    }

    public void AddFlickerInTweens(Sequence sequence, float startTime)
    {
        if (sequence == null || _hologramMat == null) return;

        SetPowerImmediate(0f);

        AddStep(sequence, startTime + 0.00f, 0.04f, 0.35f, 1.00f, 0.85f);
        AddStep(sequence, startTime + 0.05f, 0.03f, 0.00f, 1.00f, 0.00f);
        AddStep(sequence, startTime + 0.11f, 0.05f, 0.72f, 0.90f, 0.65f);
        AddStep(sequence, startTime + 0.18f, 0.03f, 0.12f, 0.95f, 0.20f);
        AddStep(sequence, startTime + 0.24f, 0.06f, 0.96f, 0.65f, 0.45f);
        AddStep(sequence, startTime + 0.33f, 0.04f, 0.38f, 0.50f, 0.25f);
        AddStep(sequence, startTime + 0.40f, 0.45f, 1.00f, 0.00f, 0.00f, Ease.OutCubic);
    }

    public void AddFlickerOutTweens(Sequence sequence, float startTime)
    {
        if (sequence == null || _hologramMat == null) return;

        AddStep(sequence, startTime + 0.00f, 0.06f, 0.45f, 0.90f, 0.55f);
        AddStep(sequence, startTime + 0.08f, 0.05f, 0.88f, 1.00f, 0.75f);
        AddStep(sequence, startTime + 0.15f, 0.05f, 0.18f, 0.95f, 0.30f);
        AddStep(sequence, startTime + 0.22f, 0.06f, 0.62f, 1.00f, 0.50f);
        AddStep(sequence, startTime + 0.30f, 0.05f, 0.08f, 0.90f, 0.15f);
        AddStep(sequence, startTime + 0.37f, 0.05f, 0.32f, 1.00f, 0.40f);
        AddStep(sequence, startTime + 0.44f, 0.28f, 0.00f, 0.00f, 0.00f, Ease.InQuad);
    }

    private void AddStep(
        Sequence sequence,
        float at,
        float duration,
        float targetPower,
        float targetGlitch,
        float targetBrightness,
        Ease ease = Ease.Linear)
    {
        sequence.Insert(at, DOTween.To(() => _power, v =>
        {
            _power = v;
            ApplyPowerUniforms();
        }, targetPower, duration).SetEase(ease));

        sequence.Insert(at, DOTween.To(() => _glitchBoost, v =>
        {
            _glitchBoost = v;
            ApplyPowerUniforms();
        }, targetGlitch, duration).SetEase(ease));

        sequence.Insert(at, DOTween.To(() => _brightnessBoost, v =>
        {
            _brightnessBoost = v;
            ApplyPowerUniforms();
        }, targetBrightness, duration).SetEase(ease));
    }

    private void ApplyPowerUniforms()
    {
        if (_hologramMat == null) return;

        float p = Mathf.Clamp01(_power);
        if (_hologramMat.HasProperty("_Opacity"))
        {
            _hologramMat.SetFloat("_Opacity", _baseOpacity * p);
        }
        if (_hologramMat.HasProperty("_Brightness"))
        {
            _hologramMat.SetFloat("_Brightness", _baseBrightness + _brightnessBoost);
        }
        if (_hologramMat.HasProperty("_GlitchStrength"))
        {
            _hologramMat.SetFloat("_GlitchStrength", _baseGlitchStrength + _glitchBoost * 0.045f);
        }
        if (_hologramMat.HasProperty("_GlitchThreshold"))
        {
            _hologramMat.SetFloat("_GlitchThreshold", Mathf.Clamp01(_baseGlitchThreshold + _glitchBoost * 0.72f));
        }
        if (_hologramMat.HasProperty("_FlickerStrength"))
        {
            _hologramMat.SetFloat("_FlickerStrength", Mathf.Clamp01(_baseFlickerStrength + _glitchBoost * 0.25f));
        }

        if (_rawImage != null)
        {
            _rawImage.enabled = _doll != null && _doll.girlDefinition != null && p > 0.001f && _sourceImages.Count > 0;
        }
    }

    private void BuildOffscreenStage()
    {
        _stageRoot = new GameObject("RogueDate_HologramStage");
        _stageRoot.layer = HoloLayer;
        _stageRoot.transform.position = StageOrigin;

        var camGo = new GameObject("RogueDate_HologramCamera");
        camGo.layer = HoloLayer;
        camGo.transform.SetParent(_stageRoot.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0f, -100f);

        _holoCamera = camGo.AddComponent<Camera>();
        _holoCamera.orthographic = true;
        _holoCamera.orthographicSize = 512f;
        _holoCamera.nearClipPlane = 0.1f;
        _holoCamera.farClipPlane = 500f;
        _holoCamera.clearFlags = CameraClearFlags.SolidColor;
        _holoCamera.backgroundColor = Color.clear;
        _holoCamera.cullingMask = 1 << HoloLayer;
        _holoCamera.depth = -100f;
        _holoCamera.allowHDR = false;
        _holoCamera.allowMSAA = false;

        var canvasGo = new GameObject("RogueDate_HologramCanvas");
        canvasGo.layer = HoloLayer;
        canvasGo.transform.SetParent(_stageRoot.transform, false);

        _mirrorCanvas = canvasGo.AddComponent<Canvas>();
        _mirrorCanvas.renderMode = RenderMode.WorldSpace;
        _mirrorCanvas.worldCamera = _holoCamera;

        var canvasRect = _mirrorCanvas.GetComponent<RectTransform>();
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one;
        canvasRect.sizeDelta = new Vector2(2048f, 2048f);

        var partsGo = new GameObject("MirrorPartsRoot", typeof(RectTransform));
        partsGo.layer = HoloLayer;
        _mirrorPartsRoot = partsGo.GetComponent<RectTransform>();
        _mirrorPartsRoot.SetParent(canvasRect, false);
    }

    private void BuildDisplayRawImage()
    {
        var parent = _doll.partsLayer.parent;
        var rawGo = new GameObject("RogueDate_HologramDisplay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        var rect = rawGo.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.SetSiblingIndex(_doll.partsLayer.GetSiblingIndex() + 1);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        _rawImage = rawGo.GetComponent<RawImage>();
        _rawImage.raycastTarget = false;
        _rawImage.material = _hologramMat;
        _rawImage.color = Color.white;
        _rawImage.enabled = false;
    }

    private void LateUpdate()
    {
        if (_cleanedUp || _doll == null || _doll.partsLayer == null)
        {
            return;
        }

        if (_doll.girlDefinition == null)
        {
            if (_rawImage != null)
            {
                _rawImage.enabled = false;
            }
            return;
        }

        SyncAndFrame();
    }

    private void SyncAndFrame()
    {
        var partsLayer = _doll.partsLayer;
        _mirrorPartsRoot.localPosition = partsLayer.localPosition;
        _mirrorPartsRoot.localRotation = partsLayer.localRotation;
        _mirrorPartsRoot.localScale = partsLayer.localScale;

        _sourceImages.Clear();
        bool hasAny = false;
        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;

        for (int i = 0; i < partsLayer.childCount; i++)
        {
            var child = partsLayer.GetChild(i);
            var part = child.GetComponent<UiDollPart>();
            if (part == null || !child.gameObject.activeInHierarchy)
            {
                continue;
            }

            float groupAlpha = part.canvasGroup != null ? part.canvasGroup.alpha : 1f;
            if (groupAlpha <= 0.001f)
            {
                continue;
            }

            var images = child.GetComponentsInChildren<Image>(includeInactive: false);
            for (int j = 0; j < images.Length; j++)
            {
                var srcImg = images[j];
                if (srcImg == null || !srcImg.enabled || srcImg.sprite == null || srcImg.color.a <= 0.001f)
                {
                    continue;
                }

                int mirrorIndex = _sourceImages.Count;
                _sourceImages.Add(srcImg);
                var mirrorImg = GetOrCreateMirrorImage(mirrorIndex);

                srcImg.rectTransform.GetWorldCorners(_corners);
                Vector3 localBL = partsLayer.InverseTransformPoint(_corners[0]);
                Vector3 localTR = partsLayer.InverseTransformPoint(_corners[2]);

                bool flipX = localTR.x < localBL.x;
                bool flipY = localTR.y < localBL.y;

                Vector2 partCenter = new((localBL.x + localTR.x) * 0.5f, (localBL.y + localTR.y) * 0.5f);
                Vector2 partSize = new(Mathf.Abs(localTR.x - localBL.x), Mathf.Abs(localTR.y - localBL.y));

                var mirrorRect = mirrorImg.rectTransform;
                mirrorRect.localPosition = new Vector3(partCenter.x, partCenter.y, 0f);
                mirrorRect.sizeDelta = partSize;
                mirrorRect.localScale = new Vector3(flipX ? -1f : 1f, flipY ? -1f : 1f, 1f);
                mirrorRect.localRotation = Quaternion.identity;

                mirrorImg.sprite = srcImg.sprite;
                mirrorImg.type = srcImg.type;
                mirrorImg.preserveAspect = srcImg.preserveAspect;
                mirrorImg.useSpriteMesh = srcImg.useSpriteMesh;
                var c = srcImg.color;
                c.a *= groupAlpha;
                mirrorImg.color = c;
                mirrorImg.enabled = true;

                Vector3 rootScale = _mirrorPartsRoot.localScale;
                Vector3 rootPos = _mirrorPartsRoot.localPosition;
                float worldMinX = rootPos.x + Mathf.Min(localBL.x, localTR.x) * rootScale.x;
                float worldMaxX = rootPos.x + Mathf.Max(localBL.x, localTR.x) * rootScale.x;
                float worldMinY = rootPos.y + Mathf.Min(localBL.y, localTR.y) * rootScale.y;
                float worldMaxY = rootPos.y + Mathf.Max(localBL.y, localTR.y) * rootScale.y;

                if (worldMinX < minX) minX = worldMinX;
                if (worldMinY < minY) minY = worldMinY;
                if (worldMaxX > maxX) maxX = worldMaxX;
                if (worldMaxY > maxY) maxY = worldMaxY;
                hasAny = true;
            }
        }

        for (int i = _sourceImages.Count; i < _mirrorImages.Count; i++)
        {
            _mirrorImages[i].enabled = false;
        }

        if (!hasAny)
        {
            _rawImage.enabled = false;
            return;
        }

        UpdateRenderTargetBounds(minX, minY, maxX, maxY);
        _rawImage.enabled = _power > 0.001f;
    }

    private Image GetOrCreateMirrorImage(int index)
    {
        while (_mirrorImages.Count <= index)
        {
            var go = new GameObject($"Part_{_mirrorImages.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = HoloLayer;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(_mirrorPartsRoot, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            _mirrorImages.Add(img);
        }

        var result = _mirrorImages[index];
        result.rectTransform.SetSiblingIndex(index);
        return result;
    }

    private void UpdateRenderTargetBounds(float minX, float minY, float maxX, float maxY)
    {
        if (!_hasBounds)
        {
            _captureBounds = Rect.MinMaxRect(
                minX - BoundsPadding,
                minY - BoundsPadding,
                maxX + BoundsPadding,
                maxY + BoundsPadding);
            _hasBounds = true;
            AllocateRenderTarget();
            return;
        }

        // Only expand if parts grow beyond the padded capture rectangle so UV scanlines never jitter.
        if (minX < _captureBounds.xMin
            || minY < _captureBounds.yMin
            || maxX > _captureBounds.xMax
            || maxY > _captureBounds.yMax)
        {
            _captureBounds = Rect.MinMaxRect(
                Mathf.Min(_captureBounds.xMin, minX - BoundsPadding),
                Mathf.Min(_captureBounds.yMin, minY - BoundsPadding),
                Mathf.Max(_captureBounds.xMax, maxX + BoundsPadding),
                Mathf.Max(_captureBounds.yMax, maxY + BoundsPadding));
            AllocateRenderTarget();
        }
    }

    private void AllocateRenderTarget()
    {
        float width = Mathf.Max(64f, _captureBounds.width);
        float height = Mathf.Max(64f, _captureBounds.height);

        float scale = Mathf.Min(1f, MaxRenderTextureSize / Mathf.Max(width, height));
        int texW = Mathf.Clamp(Mathf.CeilToInt(width * scale), 64, MaxRenderTextureSize);
        int texH = Mathf.Clamp(Mathf.CeilToInt(height * scale), 64, MaxRenderTextureSize);

        if (_renderTexture != null)
        {
            _holoCamera.targetTexture = null;
            _rawImage.texture = null;
            _renderTexture.Release();
            Destroy(_renderTexture);
        }

        _renderTexture = new RenderTexture(texW, texH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "RogueDate_HologramRT"
        };
        _renderTexture.Create();

        var center = _captureBounds.center;
        _holoCamera.targetTexture = _renderTexture;
        _holoCamera.orthographicSize = height * 0.5f;
        _holoCamera.aspect = width / height;
        _holoCamera.transform.position = _mirrorCanvas.transform.TransformPoint(new Vector3(center.x, center.y, -100f));

        _rawImage.texture = _renderTexture;
        _rawImage.rectTransform.localPosition = new Vector3(center.x, center.y, 0f);
        _rawImage.rectTransform.sizeDelta = new Vector2(width, height);
    }

    public void Cleanup()
    {
        if (_cleanedUp)
        {
            return;
        }
        _cleanedUp = true;

        if (_partsCanvasGroup != null)
        {
            if (_addedCanvasGroup)
            {
                Destroy(_partsCanvasGroup);
            }
            else
            {
                _partsCanvasGroup.alpha = _originalPartsAlpha;
                _partsCanvasGroup.blocksRaycasts = _originalPartsBlocksRaycasts;
            }
            _partsCanvasGroup = null;
        }

        if (_rawImage != null)
        {
            Destroy(_rawImage.gameObject);
            _rawImage = null;
        }

        if (_holoCamera != null)
        {
            _holoCamera.targetTexture = null;
        }

        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }

        if (_stageRoot != null)
        {
            Destroy(_stageRoot);
            _stageRoot = null;
        }

        if (_hologramMat != null)
        {
            Destroy(_hologramMat);
            _hologramMat = null;
        }

        _mirrorImages.Clear();
        _sourceImages.Clear();
    }

    private void OnDestroy()
    {
        Cleanup();
    }
}
