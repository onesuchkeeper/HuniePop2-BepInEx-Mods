using System;
using System.Collections.Generic;
using System.Linq;

namespace Hp2BaseMod.JsonData.Common;

/// <summary>
/// Registration descriptor for a JSON-serializable <see cref="Hp2BaseMod.GameDataInfo.Interface.ITextureRenderStep"/>.
/// Mods can register custom render step types during initialization.
/// </summary>
public sealed class TextureRenderStepDescriptor
{
    public string TypeId { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public Func<TextureRenderStepJson, GameDataInfo.Interface.ITextureRenderStep> BuildStep { get; }
    public Func<TextureRenderStepJson> CreateDefaultJson { get; }

    public TextureRenderStepDescriptor(
        string typeId,
        string displayName,
        Func<TextureRenderStepJson, GameDataInfo.Interface.ITextureRenderStep> buildStep,
        Func<TextureRenderStepJson> createDefaultJson = null,
        string description = null)
    {
        if (string.IsNullOrWhiteSpace(typeId))
        {
            throw new ArgumentException("Render step TypeId cannot be null or empty.", nameof(typeId));
        }

        TypeId = typeId.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? TypeId : displayName.Trim();
        Description = description;
        BuildStep = buildStep ?? throw new ArgumentNullException(nameof(buildStep));
        CreateDefaultJson = createDefaultJson ?? (() => new TextureRenderStepJson { Type = TypeId });
    }
}

/// <summary>
/// Global extensible registry of <see cref="TextureRenderStepDescriptor"/> types.
/// Pre-populated with built-in steps (<c>SCALE</c>, <c>CELLPHONE_OUTLINE</c>, <c>PAD</c>, <c>TRANSFORM</c>).
/// </summary>
public static class TextureRenderStepRegistry
{
    private static readonly object _sync = new();
    private static readonly List<TextureRenderStepDescriptor> _ordered = new();
    private static readonly Dictionary<string, TextureRenderStepDescriptor> _byId = new(StringComparer.OrdinalIgnoreCase);

    static TextureRenderStepRegistry()
    {
        RegisterBuiltIns();
    }

    public static void Register(TextureRenderStepDescriptor descriptor)
    {
        if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

        lock (_sync)
        {
            if (_byId.TryGetValue(descriptor.TypeId, out var existing))
            {
                var idx = _ordered.IndexOf(existing);
                if (idx >= 0) _ordered[idx] = descriptor;
                else _ordered.Add(descriptor);
            }
            else
            {
                _ordered.Add(descriptor);
            }

            _byId[descriptor.TypeId] = descriptor;
        }
    }

    public static void Register(
        string typeId,
        string displayName,
        Func<TextureRenderStepJson, GameDataInfo.Interface.ITextureRenderStep> buildStep,
        Func<TextureRenderStepJson> createDefaultJson = null,
        string description = null)
        => Register(new TextureRenderStepDescriptor(typeId, displayName, buildStep, createDefaultJson, description));

    public static bool TryGet(string typeId, out TextureRenderStepDescriptor descriptor)
    {
        if (string.IsNullOrWhiteSpace(typeId))
        {
            descriptor = null;
            return false;
        }

        lock (_sync)
        {
            return _byId.TryGetValue(typeId.Trim(), out descriptor);
        }
    }

    public static IReadOnlyList<TextureRenderStepDescriptor> GetAll()
    {
        lock (_sync)
        {
            return _ordered.ToList();
        }
    }

    public static TextureRenderStepJson CreateDefaultJson(string typeId)
    {
        if (TryGet(typeId, out var descriptor))
        {
            var json = descriptor.CreateDefaultJson?.Invoke() ?? new TextureRenderStepJson { Type = descriptor.TypeId };
            if (string.IsNullOrWhiteSpace(json.Type)) json.Type = descriptor.TypeId;
            return json;
        }

        return new TextureRenderStepJson { Type = typeId };
    }

    public static GameDataInfo.Interface.ITextureRenderStep CreateRenderStep(TextureRenderStepJson step)
    {
        if (step == null) throw new ArgumentNullException(nameof(step));
        if (string.IsNullOrWhiteSpace(step.Type))
        {
            throw new InvalidOperationException("TextureRenderStepJson Type cannot be empty.");
        }

        if (TryGet(step.Type, out var descriptor))
        {
            return descriptor.BuildStep(step);
        }

        throw new NotSupportedException($"Unsupported TextureRenderStep type '{step.Type}'. Ensure the mod providing it has registered it in TextureRenderStepRegistry.");
    }

    private static void RegisterBuiltIns()
    {
        Register(
            TextureRenderStepTypes.Scale,
            "Scale / Target Size",
            step =>
            {
                if (step.Scale != null)
                {
                    return new GameDataInfo.TextureRsScale(step.Scale.ToUnity());
                }
                if (step.TargetSize != null)
                {
                    return new TextureRenderStepJson.TargetSizeScaleStep(step.TargetSize.ToUnity());
                }
                throw new InvalidOperationException("TextureRenderStep SCALE requires Scale or TargetSize.");
            },
            () => new TextureRenderStepJson
            {
                Type = TextureRenderStepTypes.Scale,
                TargetSize = new Vector2Json { X = 2008f, Y = 1130f }
            },
            "Scales the texture by a multiplier factor or to exact pixel dimensions.");

        Register(
            TextureRenderStepTypes.CellphoneOutline,
            "Cellphone Outline",
            step => new GameDataInfo.TextureRsCellphoneOutline(
                step.BlueRadius ?? 3f,
                step.BlackRadius ?? 5f,
                step.OutlineAlpha ?? 0.64f),
            () => new TextureRenderStepJson
            {
                Type = TextureRenderStepTypes.CellphoneOutline,
                BlueRadius = 4f,
                BlackRadius = 0f,
                OutlineAlpha = 1f
            },
            "Adds the stylized cellphone icon outline around non-transparent pixels.");

        Register(
            TextureRenderStepTypes.Pad,
            "Pad Canvas",
            step =>
            {
                var padColor = step.Color != null ? step.Color.ToUnity() : UnityEngine.Color.clear;
                if (step.AllSides.HasValue)
                {
                    return new GameDataInfo.TextureRsPad(step.AllSides.Value, padColor);
                }
                if (step.Horizontal.HasValue || step.Vertical.HasValue)
                {
                    return new GameDataInfo.TextureRsPad(step.Horizontal ?? 0, step.Vertical ?? 0, padColor);
                }
                return new GameDataInfo.TextureRsPad(step.Left ?? 0, step.Right ?? 0, step.Top ?? 0, step.Bottom ?? 0, padColor);
            },
            () => new TextureRenderStepJson
            {
                Type = TextureRenderStepTypes.Pad,
                AllSides = 0,
                Color = new ColorJson { R = 0f, G = 0f, B = 0f, A = 0f }
            },
            "Pads pixels around the edges of the texture.");

        Register(
            TextureRenderStepTypes.Transform,
            "Flip / Transpose",
            step => new GameDataInfo.TextureRsTransform(step.FlipX, step.FlipY, step.Transpose),
            () => new TextureRenderStepJson
            {
                Type = TextureRenderStepTypes.Transform
            },
            "Flips horizontally/vertically or transposes X/Y axes.");
    }
}
