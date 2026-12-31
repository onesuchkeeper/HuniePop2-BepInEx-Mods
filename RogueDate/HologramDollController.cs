using DG.Tweening;
using Hp2BaseMod.Ui;
using UnityEngine;

namespace RogueDate;

/// <summary>
/// Drives <c>HologramMat</c> shader uniforms and flicker-in/out animations on top of
/// <see cref="DollRenderTextureCompositor"/>.
/// </summary>
internal sealed class HologramDollController : MonoBehaviour
{
    private UiDoll _doll;
    private Material _hologramMat;
    private DollRenderTextureCompositor _compositor;
    private bool _cleanedUp;

    private float _baseOpacity = 0.72f;
    private float _baseBrightness = 1.15f;
    private float _baseGlitchStrength = 0.018f;
    private float _baseGlitchThreshold = 0.28f;
    private float _baseFlickerStrength = 0.07f;

    private float _power = 1f;
    private float _glitchBoost;
    private float _brightnessBoost;

    public bool IsDisposed => _cleanedUp;
    public float Power => _power;

    public static HologramDollController GetActive(UiDoll doll)
    {
        if (doll == null) return null;

        var all = doll.GetComponents<HologramDollController>();
        for (var i = 0; i < all.Length; i++)
        {
            var c = all[i];
            if (c != null && !c._cleanedUp) return c;
        }

        return null;
    }

    public static HologramDollController Attach(UiDoll doll, Material sourceMaterial, Shader fallbackShader)
    {
        if (doll == null || doll.partsLayer == null || sourceMaterial == null)
        {
            return null;
        }

        var existingAll = doll.GetComponents<HologramDollController>();
        for (var i = 0; i < existingAll.Length; i++)
        {
            var existing = existingAll[i];
            if (existing != null)
            {
                existing.Cleanup();
                Destroy(existing);
            }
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

        _compositor = DollRenderTextureCompositor.Attach(doll, _hologramMat);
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

        var p = Mathf.Clamp01(_power);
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

        if (_compositor != null)
        {
            _compositor.DisplayEnabled = p > 0.001f;
        }
    }

    public void Cleanup()
    {
        if (_cleanedUp) return;
        _cleanedUp = true;

        if (_compositor != null)
        {
            _compositor.Cleanup();
            Destroy(_compositor);
            _compositor = null;
        }

        if (_hologramMat != null)
        {
            Destroy(_hologramMat);
            _hologramMat = null;
        }
    }

    private void OnDestroy()
    {
        Cleanup();
    }
}
