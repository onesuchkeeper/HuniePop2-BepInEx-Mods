using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Common;

public enum TextureRenderStepType
{
    SCALE,
    CELLPHONE_OUTLINE,
    PAD,
    TRANSFORM
}

public static class TextureRenderStepTypes
{
    public const string Scale = "SCALE";
    public const string CellphoneOutline = "CELLPHONE_OUTLINE";
    public const string Pad = "PAD";
    public const string Transform = "TRANSFORM";
}

/// <summary>
/// Serializable description of an <see cref="ITextureRenderStep"/> resolved via <see cref="TextureRenderStepRegistry"/>.
/// Supports built-in step properties as well as arbitrary mod parameters via <see cref="Parameters"/>.
/// </summary>
public class TextureRenderStepJson
{
    public string Type { get; set; } = TextureRenderStepTypes.Scale;

    // SCALE
    public Vector2Json Scale { get; set; }
    public Vector2Json TargetSize { get; set; }

    // CELLPHONE_OUTLINE
    public float? BlueRadius { get; set; }
    public float? BlackRadius { get; set; }
    public float? OutlineAlpha { get; set; }

    // PAD
    public int? AllSides { get; set; }
    public int? Horizontal { get; set; }
    public int? Vertical { get; set; }
    public int? Left { get; set; }
    public int? Right { get; set; }
    public int? Top { get; set; }
    public int? Bottom { get; set; }
    public ColorJson Color { get; set; }

    // TRANSFORM
    public bool FlipX { get; set; }
    public bool FlipY { get; set; }
    public bool Transpose { get; set; }

    /// <summary>
    /// Arbitrary parameters for custom mod-registered render steps.
    /// </summary>
    public JObject Parameters { get; set; }

    [JsonExtensionData]
    private IDictionary<string, JToken> _extensionData = null;

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        if (_extensionData == null || _extensionData.Count == 0) return;
        Parameters ??= new JObject();
        foreach (var kv in _extensionData)
        {
            if (!Parameters.ContainsKey(kv.Key))
            {
                Parameters[kv.Key] = kv.Value;
            }
        }
        _extensionData.Clear();
    }

    public static TextureRenderStepJson FromType(TextureRenderStepType type)
        => TextureRenderStepRegistry.CreateDefaultJson(type.ToString());

    public T GetParameter<T>(string key, T defaultValue = default)
    {
        if (Parameters == null || string.IsNullOrWhiteSpace(key)) return defaultValue;
        if (Parameters.TryGetValue(key, StringComparison.OrdinalIgnoreCase, out var token) && token != null && token.Type != JTokenType.Null)
        {
            try
            {
                return token.ToObject<T>();
            }
            catch
            {
                return defaultValue;
            }
        }
        return defaultValue;
    }

    public void SetParameter(string key, object value)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        Parameters ??= new JObject();
        Parameters[key] = value == null ? JValue.CreateNull() : JToken.FromObject(value);
    }

    public TextureRenderStepJson Clone() => new()
    {
        Type = Type,
        Scale = Scale != null ? new Vector2Json { X = Scale.X, Y = Scale.Y } : null,
        TargetSize = TargetSize != null ? new Vector2Json { X = TargetSize.X, Y = TargetSize.Y } : null,
        BlueRadius = BlueRadius,
        BlackRadius = BlackRadius,
        OutlineAlpha = OutlineAlpha,
        AllSides = AllSides,
        Horizontal = Horizontal,
        Vertical = Vertical,
        Left = Left,
        Right = Right,
        Top = Top,
        Bottom = Bottom,
        Color = Color != null ? new ColorJson { R = Color.R, G = Color.G, B = Color.B, A = Color.A } : null,
        FlipX = FlipX,
        FlipY = FlipY,
        Transpose = Transpose,
        Parameters = Parameters != null ? (JObject)Parameters.DeepClone() : null
    };

    public ITextureRenderStep ToRenderStep()
        => TextureRenderStepRegistry.CreateRenderStep(this);

    internal sealed class TargetSizeScaleStep : ITextureRenderStep
    {
        private readonly Vector2 _targetSize;

        public TargetSizeScaleStep(Vector2 targetSize)
        {
            _targetSize = targetSize;
        }

        public void Apply(ref Texture2D target)
        {
            if (target == null || target.width <= 0 || target.height <= 0) return;
            var scale = new Vector2(_targetSize.x / target.width, _targetSize.y / target.height);
            new TextureRsScale(scale).Apply(ref target);
        }
    }
}
