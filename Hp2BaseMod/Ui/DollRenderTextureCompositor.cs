using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Composites a <see cref="UiDoll"/>'s layered <see cref="UiDollPart"/>s (and any attached
/// <see cref="UiDollSpecialEffect"/> such as Nymphojinn wings/rings) into an isolated offscreen
/// <see cref="RenderTexture"/> and displays the unified silhouette on a <see cref="RawImage"/>
/// using a caller-supplied <see cref="Material"/>.
/// </summary>
public sealed class DollRenderTextureCompositor : MonoBehaviour
{
    private const int DEFAULT_OFFSCREEN_LAYER = 30;
    private const float BOUNDS_PADDING = 64f;
    private const int MAX_RENDER_TEXTURE_SIZE = 1536;
    private const float STAGE_SPACING = 6000f;

    private static readonly FieldInfo F_SPECIAL_EFFECT = AccessTools.Field(typeof(UiDoll), "_specialEffect");
    private static readonly List<bool> _usedStageSlots = new();

    /// <summary>
    /// Gets whether this compositor has been cleaned up and disposed.
    /// </summary>
    public bool IsDisposed => _cleanedUp;

    /// <summary>
    /// Gets the target <see cref="UiDoll"/> being composited.
    /// </summary>
    public UiDoll Doll => _doll;

    /// <summary>
    /// Gets the <see cref="RawImage"/> displaying the composited <see cref="RenderTexture"/>.
    /// </summary>
    public RawImage DisplayRawImage => _rawImage;

    /// <summary>
    /// Gets or sets the material applied to <see cref="DisplayRawImage"/>.
    /// </summary>
    public Material DisplayMaterial
    {
        get => _displayMaterial;
        set
        {
            _displayMaterial = value;
            if (_rawImage != null)
            {
                _rawImage.material = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the composited <see cref="DisplayRawImage"/> may be visible when parts are active.
    /// </summary>
    public bool DisplayEnabled
    {
        get => _displayEnabled;
        set
        {
            _displayEnabled = value;
            RefreshDisplayVisibility();
        }
    }

    /// <summary>
    /// Gets whether at least one visible doll or special-effect image was captured on the last frame sync.
    /// </summary>
    public bool HasCapturedParts => _sourceImages.Count > 0;

    private readonly List<Image> _sourceImages = new();
    private readonly List<Image> _mirrorImages = new();
    private readonly Vector3[] _corners = new Vector3[4];

    private int _offscreenLayer = DEFAULT_OFFSCREEN_LAYER;
    private int _stageSlot = -1;
    private UiDoll _doll;
    private Material _displayMaterial;
    private Material _compositeMat;
    private bool _displayEnabled = true;

    private CanvasGroup _partsCanvasGroup;
    private bool _addedCanvasGroup;
    private float _originalPartsAlpha = 1f;
    private bool _originalPartsBlocksRaycasts = true;

    private UiDollSpecialEffect _lastSpecialEffect;
    private CanvasGroup _specialEffectCanvasGroup;
    private bool _addedSpecialCanvasGroup;
    private float _originalSpecialAlpha = 1f;
    private bool _originalSpecialBlocksRaycasts = true;

    private GameObject _stageRoot;
    private Camera _offscreenCamera;
    private Canvas _mirrorCanvas;
    private RectTransform _mirrorPartsRoot;
    private RawImage _rawImage;
    private RenderTexture _renderTexture;

    private Rect _captureBounds;
    private bool _hasBounds;
    private bool _cleanedUp;
    private GirlDefinition _lastGirlDef;

    /// <summary>
    /// Returns the active, non-disposed <see cref="DollRenderTextureCompositor"/> on <paramref name="doll"/>, if any.
    /// </summary>
    public static DollRenderTextureCompositor GetActive(UiDoll doll)
    {
        if (doll == null) return null;

        var all = doll.GetComponents<DollRenderTextureCompositor>();
        for (var i = 0; i < all.Length; i++)
        {
            var compositor = all[i];
            if (compositor != null && !compositor._cleanedUp)
            {
                return compositor;
            }
        }

        return null;
    }

    /// <summary>
    /// Attaches a new <see cref="DollRenderTextureCompositor"/> to <paramref name="doll"/>, replacing any existing one.
    /// </summary>
    public static DollRenderTextureCompositor Attach(
        UiDoll doll,
        Material displayMaterial,
        int offscreenLayer = DEFAULT_OFFSCREEN_LAYER)
    {
        if (doll == null || doll.partsLayer == null)
        {
            return null;
        }

        Detach(doll);

        var compositor = doll.gameObject.AddComponent<DollRenderTextureCompositor>();
        compositor.Initialize(doll, displayMaterial, offscreenLayer);
        return compositor;
    }

    /// <summary>
    /// Cleans up and removes all <see cref="DollRenderTextureCompositor"/> instances attached to <paramref name="doll"/>.
    /// </summary>
    public static void Detach(UiDoll doll)
    {
        if (doll == null) return;

        var existingAll = doll.GetComponents<DollRenderTextureCompositor>();
        for (var i = 0; i < existingAll.Length; i++)
        {
            var existing = existingAll[i];
            if (existing != null)
            {
                existing.Cleanup();
                Destroy(existing);
            }
        }
    }

    private void Initialize(UiDoll doll, Material displayMaterial, int offscreenLayer)
    {
        _doll = doll;
        _displayMaterial = displayMaterial;
        _offscreenLayer = offscreenLayer;

        // Sprites/Default uses premultiplied Blend One OneMinusSrcAlpha so anti-aliased interior parts
        // (mouths, eyes, blush, hair) never punch semi-transparent holes in the composite RT alpha.
        var compositeShader = Shader.Find("Sprites/Default");
        if (compositeShader != null)
        {
            _compositeMat = new Material(compositeShader);
        }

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
    }

    /// <summary>
    /// Updates <see cref="DisplayRawImage"/> enabled state based on <see cref="DisplayEnabled"/>,
    /// active girl presence, and captured parts.
    /// </summary>
    public void RefreshDisplayVisibility()
    {
        if (_rawImage == null) return;

        _rawImage.enabled = _displayEnabled
            && _doll != null
            && _doll.girlDefinition != null
            && _sourceImages.Count > 0;
    }

    private static int AllocateStageSlot()
    {
        for (var i = 0; i < _usedStageSlots.Count; i++)
        {
            if (!_usedStageSlots[i])
            {
                _usedStageSlots[i] = true;
                return i;
            }
        }

        _usedStageSlots.Add(true);
        return _usedStageSlots.Count - 1;
    }

    private static void ReleaseStageSlot(int slot)
    {
        if (slot >= 0 && slot < _usedStageSlots.Count)
        {
            _usedStageSlots[slot] = false;
        }
    }

    private void BuildOffscreenStage()
    {
        _stageSlot = AllocateStageSlot();
        var col = _stageSlot % 8;
        var row = _stageSlot / 8;
        var origin = new Vector3(50000f + col * STAGE_SPACING, 50000f + row * STAGE_SPACING, 0f);

        _stageRoot = new GameObject($"Hp2BaseMod_DollStage_{_stageSlot}");
        _stageRoot.layer = _offscreenLayer;
        _stageRoot.transform.position = origin;

        var camGo = new GameObject("OffscreenCamera");
        camGo.layer = _offscreenLayer;
        camGo.transform.SetParent(_stageRoot.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0f, -100f);

        _offscreenCamera = camGo.AddComponent<Camera>();
        _offscreenCamera.orthographic = true;
        _offscreenCamera.orthographicSize = 512f;
        _offscreenCamera.nearClipPlane = 0.1f;
        _offscreenCamera.farClipPlane = 500f;
        _offscreenCamera.clearFlags = CameraClearFlags.SolidColor;
        _offscreenCamera.backgroundColor = Color.clear;
        _offscreenCamera.cullingMask = 1 << _offscreenLayer;
        _offscreenCamera.depth = -100f;
        _offscreenCamera.allowHDR = false;
        _offscreenCamera.allowMSAA = false;

        var canvasGo = new GameObject("OffscreenCanvas");
        canvasGo.layer = _offscreenLayer;
        canvasGo.transform.SetParent(_stageRoot.transform, false);

        _mirrorCanvas = canvasGo.AddComponent<Canvas>();
        _mirrorCanvas.renderMode = RenderMode.WorldSpace;
        _mirrorCanvas.worldCamera = _offscreenCamera;

        var canvasRect = _mirrorCanvas.GetComponent<RectTransform>();
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one;
        canvasRect.sizeDelta = new Vector2(2048f, 2048f);

        var partsGo = new GameObject("MirrorPartsRoot", typeof(RectTransform));
        partsGo.layer = _offscreenLayer;
        _mirrorPartsRoot = partsGo.GetComponent<RectTransform>();
        _mirrorPartsRoot.SetParent(canvasRect, false);
    }

    private void BuildDisplayRawImage()
    {
        var parent = _doll.partsLayer.parent;
        var rawGo = new GameObject("Hp2BaseMod_DollCompositeDisplay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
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
        _rawImage.material = _displayMaterial;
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
        var currentEffect = F_SPECIAL_EFFECT?.GetValue(_doll) as UiDollSpecialEffect;
        if (_doll.girlDefinition != _lastGirlDef || !ReferenceEquals(currentEffect, _lastSpecialEffect))
        {
            if (!ReferenceEquals(currentEffect, _lastSpecialEffect))
            {
                RestoreSpecialEffectCanvasGroup();
                _lastSpecialEffect = currentEffect;
                SuppressSpecialEffectCanvasGroup(currentEffect);
            }

            _lastGirlDef = _doll.girlDefinition;
            _hasBounds = false;
        }

        var partsLayer = _doll.partsLayer;
        if (_partsCanvasGroup != null)
        {
            _partsCanvasGroup.alpha = 0f;
            _partsCanvasGroup.blocksRaycasts = false;
        }

        if (_specialEffectCanvasGroup != null)
        {
            _specialEffectCanvasGroup.alpha = 0f;
            _specialEffectCanvasGroup.blocksRaycasts = false;
        }

        _mirrorPartsRoot.localPosition = partsLayer.localPosition;
        _mirrorPartsRoot.localRotation = partsLayer.localRotation;
        _mirrorPartsRoot.localScale = partsLayer.localScale;

        _sourceImages.Clear();
        var hasAny = false;
        var minX = float.MaxValue;
        var minY = float.MaxValue;
        var maxX = float.MinValue;
        var maxY = float.MinValue;

        // Capture SpecialEffect (e.g. Nymphojinn wings/rings) first so it composites behind doll body parts.
        if (currentEffect != null && currentEffect.gameObject.activeInHierarchy)
        {
            var effectImages = currentEffect.GetComponentsInChildren<Image>(includeInactive: false);
            for (var j = 0; j < effectImages.Length; j++)
            {
                AppendMirrorImage(
                    effectImages[j],
                    currentEffect.transform,
                    partsLayer,
                    1f,
                    ref hasAny,
                    ref minX,
                    ref minY,
                    ref maxX,
                    ref maxY);
            }
        }

        for (var i = 0; i < partsLayer.childCount; i++)
        {
            var child = partsLayer.GetChild(i);
            var part = child.GetComponent<UiDollPart>();
            if (part == null || !child.gameObject.activeInHierarchy)
            {
                continue;
            }

            var groupAlpha = part.canvasGroup != null ? part.canvasGroup.alpha : 1f;
            if (groupAlpha <= 0.001f)
            {
                continue;
            }

            if (part.backImage != null)
            {
                AppendMirrorImage(part.backImage, child, partsLayer, groupAlpha, ref hasAny, ref minX, ref minY, ref maxX, ref maxY);
            }

            if (part.image != null)
            {
                AppendMirrorImage(part.image, child, partsLayer, groupAlpha, ref hasAny, ref minX, ref minY, ref maxX, ref maxY);
            }

            if (part.frontImage != null)
            {
                AppendMirrorImage(part.frontImage, child, partsLayer, groupAlpha, ref hasAny, ref minX, ref minY, ref maxX, ref maxY);
            }
        }

        for (var i = _sourceImages.Count; i < _mirrorImages.Count; i++)
        {
            _mirrorImages[i].enabled = false;
        }

        if (!hasAny)
        {
            _rawImage.enabled = false;
            return;
        }

        UpdateRenderTargetBounds(minX, minY, maxX, maxY);
        RefreshDisplayVisibility();
    }

    private void AppendMirrorImage(
        Image srcImg,
        Transform hierarchyStopAt,
        RectTransform partsLayer,
        float baseAlpha,
        ref bool hasAny,
        ref float minX,
        ref float minY,
        ref float maxX,
        ref float maxY)
    {
        if (srcImg == null || !srcImg.enabled || srcImg.sprite == null || srcImg.color.a <= 0.001f)
        {
            return;
        }

        var hierarchyAlpha = ComputeHierarchyAlpha(srcImg.transform, hierarchyStopAt);
        var effectiveAlpha = srcImg.color.a * baseAlpha * hierarchyAlpha;
        if (effectiveAlpha <= 0.001f)
        {
            return;
        }

        var mirrorIndex = _sourceImages.Count;
        _sourceImages.Add(srcImg);
        var mirrorImg = GetOrCreateMirrorImage(mirrorIndex);

        var srcRt = srcImg.rectTransform;
        var rect = srcRt.rect;
        var localCenter = partsLayer.InverseTransformPoint(srcRt.TransformPoint(new Vector3(rect.center.x, rect.center.y, 0f)));
        var localRight = partsLayer.InverseTransformVector(srcRt.TransformVector(Vector3.right));
        var localUp = partsLayer.InverseTransformVector(srcRt.TransformVector(Vector3.up));

        var width = Math.Abs(localRight.magnitude * rect.width);
        var height = Math.Abs(localUp.magnitude * rect.height);
        if (width <= 0.01f || height <= 0.01f)
        {
            _sourceImages.RemoveAt(mirrorIndex);
            mirrorImg.enabled = false;
            return;
        }

        var cross = localRight.x * localUp.y - localRight.y * localUp.x;
        var flippedX = cross < 0f;
        var angleDeg = flippedX
            ? Mathf.Atan2(-localUp.x, localUp.y) * Mathf.Rad2Deg
            : Mathf.Atan2(localRight.y, localRight.x) * Mathf.Rad2Deg;

        var mirrorRect = mirrorImg.rectTransform;
        mirrorRect.localPosition = new Vector3(localCenter.x, localCenter.y, 0f);
        mirrorRect.sizeDelta = new Vector2(width, height);
        mirrorRect.localScale = new Vector3(flippedX ? -1f : 1f, 1f, 1f);
        mirrorRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

        mirrorImg.sprite = srcImg.sprite;
        mirrorImg.type = srcImg.type;
        mirrorImg.preserveAspect = srcImg.preserveAspect;
        mirrorImg.useSpriteMesh = srcImg.useSpriteMesh;
        var c = srcImg.color;
        c.a = effectiveAlpha;
        mirrorImg.color = c;
        mirrorImg.enabled = true;

        srcRt.GetWorldCorners(_corners);
        var rootScale = _mirrorPartsRoot.localScale;
        var rootPos = _mirrorPartsRoot.localPosition;
        for (var k = 0; k < 4; k++)
        {
            var lp = partsLayer.InverseTransformPoint(_corners[k]);
            var wx = rootPos.x + lp.x * rootScale.x;
            var wy = rootPos.y + lp.y * rootScale.y;
            if (wx < minX) minX = wx;
            if (wy < minY) minY = wy;
            if (wx > maxX) maxX = wx;
            if (wy > maxY) maxY = wy;
        }

        hasAny = true;
    }

    private static float ComputeHierarchyAlpha(Transform start, Transform stopAt)
    {
        var alpha = 1f;
        var cur = start;
        while (cur != null)
        {
            if (cur == stopAt) break;

            var cg = cur.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                alpha *= cg.alpha;
                if (alpha <= 0.001f) return 0f;
            }

            cur = cur.parent;
        }

        return alpha;
    }

    private void SuppressSpecialEffectCanvasGroup(UiDollSpecialEffect effect)
    {
        if (effect == null) return;

        var cg = effect.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = effect.gameObject.AddComponent<CanvasGroup>();
            _addedSpecialCanvasGroup = true;
            _originalSpecialAlpha = 1f;
            _originalSpecialBlocksRaycasts = true;
        }
        else
        {
            _addedSpecialCanvasGroup = false;
            _originalSpecialAlpha = cg.alpha;
            _originalSpecialBlocksRaycasts = cg.blocksRaycasts;
        }

        _specialEffectCanvasGroup = cg;
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
    }

    private void RestoreSpecialEffectCanvasGroup()
    {
        if (_specialEffectCanvasGroup == null) return;

        // Restore visibility without calling deferred Destroy(CanvasGroup), which would break a
        // newly attached compositor reusing the same component within the same frame.
        _specialEffectCanvasGroup.alpha = _addedSpecialCanvasGroup ? 1f : _originalSpecialAlpha;
        _specialEffectCanvasGroup.blocksRaycasts = _addedSpecialCanvasGroup || _originalSpecialBlocksRaycasts;
        _specialEffectCanvasGroup = null;
        _addedSpecialCanvasGroup = false;
    }

    private Image GetOrCreateMirrorImage(int index)
    {
        while (_mirrorImages.Count <= index)
        {
            var go = new GameObject($"Part_{_mirrorImages.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = _offscreenLayer;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(_mirrorPartsRoot, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            var img = go.GetComponent<Image>();
            if (_compositeMat != null)
            {
                img.material = _compositeMat;
            }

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
                minX - BOUNDS_PADDING,
                minY - BOUNDS_PADDING,
                maxX + BOUNDS_PADDING,
                maxY + BOUNDS_PADDING);
            _hasBounds = true;
            AllocateRenderTarget();
            return;
        }

        // Only expand if parts grow beyond the padded capture rectangle so shader UVs never jitter.
        if (minX < _captureBounds.xMin
            || minY < _captureBounds.yMin
            || maxX > _captureBounds.xMax
            || maxY > _captureBounds.yMax)
        {
            _captureBounds = Rect.MinMaxRect(
                Mathf.Min(_captureBounds.xMin, minX - BOUNDS_PADDING),
                Mathf.Min(_captureBounds.yMin, minY - BOUNDS_PADDING),
                Mathf.Max(_captureBounds.xMax, maxX + BOUNDS_PADDING),
                Mathf.Max(_captureBounds.yMax, maxY + BOUNDS_PADDING));
            AllocateRenderTarget();
        }
    }

    private void AllocateRenderTarget()
    {
        var width = Mathf.Max(64f, _captureBounds.width);
        var height = Mathf.Max(64f, _captureBounds.height);

        var scale = Mathf.Min(1f, MAX_RENDER_TEXTURE_SIZE / Mathf.Max(width, height));
        var texW = Mathf.Clamp(Mathf.CeilToInt(width * scale), 64, MAX_RENDER_TEXTURE_SIZE);
        var texH = Mathf.Clamp(Mathf.CeilToInt(height * scale), 64, MAX_RENDER_TEXTURE_SIZE);

        if (_renderTexture != null)
        {
            _offscreenCamera.targetTexture = null;
            _rawImage.texture = null;
            _renderTexture.Release();
            Destroy(_renderTexture);
        }

        _renderTexture = new RenderTexture(texW, texH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "Hp2BaseMod_DollCompositeRT"
        };
        _renderTexture.Create();

        var center = _captureBounds.center;
        _offscreenCamera.targetTexture = _renderTexture;
        _offscreenCamera.orthographicSize = height * 0.5f;
        _offscreenCamera.aspect = width / height;
        _offscreenCamera.transform.position = _mirrorCanvas.transform.TransformPoint(new Vector3(center.x, center.y, -100f));

        _rawImage.texture = _renderTexture;
        _rawImage.rectTransform.localPosition = new Vector3(center.x, center.y, 0f);
        _rawImage.rectTransform.sizeDelta = new Vector2(width, height);
    }

    /// <summary>
    /// Restores the target doll's part/special-effect visibility and releases the offscreen stage and <see cref="RenderTexture"/>.
    /// </summary>
    public void Cleanup()
    {
        if (_cleanedUp) return;
        _cleanedUp = true;

        RestoreSpecialEffectCanvasGroup();
        _lastSpecialEffect = null;

        if (_stageSlot >= 0)
        {
            ReleaseStageSlot(_stageSlot);
            _stageSlot = -1;
        }

        if (_partsCanvasGroup != null)
        {
            // Restore alpha/raycasts without deferred Destroy(CanvasGroup) so same-frame re-attach works cleanly.
            _partsCanvasGroup.alpha = _addedCanvasGroup ? 1f : _originalPartsAlpha;
            _partsCanvasGroup.blocksRaycasts = _addedCanvasGroup || _originalPartsBlocksRaycasts;
            _partsCanvasGroup = null;
        }

        if (_rawImage != null)
        {
            Destroy(_rawImage.gameObject);
            _rawImage = null;
        }

        if (_offscreenCamera != null)
        {
            _offscreenCamera.targetTexture = null;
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

        if (_compositeMat != null)
        {
            Destroy(_compositeMat);
            _compositeMat = null;
        }

        _mirrorImages.Clear();
        _sourceImages.Clear();
    }

    private void OnDestroy()
    {
        Cleanup();
    }
}
