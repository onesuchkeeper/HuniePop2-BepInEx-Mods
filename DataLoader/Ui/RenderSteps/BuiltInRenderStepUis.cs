using System;
using System.Globalization;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod.JsonData.Common;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui.RenderSteps;

internal static class BuiltInRenderStepUis
{
    public static void RegisterBuiltIns(TextureRenderStepUiRegistry registry)
    {
        registry.Register(
            TextureRenderStepTypes.Scale,
            "SCALE — Scale / Target Size",
            () => new ScaleRenderStepEditorUi(),
            () => TextureRenderStepRegistry.CreateDefaultJson(TextureRenderStepTypes.Scale));

        registry.Register(
            TextureRenderStepTypes.CellphoneOutline,
            "CELLPHONE_OUTLINE — Cellphone Outline",
            () => new CellphoneOutlineRenderStepEditorUi(),
            () => TextureRenderStepRegistry.CreateDefaultJson(TextureRenderStepTypes.CellphoneOutline));

        registry.Register(
            TextureRenderStepTypes.Pad,
            "PAD — Pad Canvas",
            () => new PadRenderStepEditorUi(),
            () => new TextureRenderStepJson
            {
                Type = TextureRenderStepTypes.Pad,
                AllSides = 4,
                Color = ColorJson.FromUnity(Color.clear)
            });

        registry.Register(
            TextureRenderStepTypes.Transform,
            "TRANSFORM — Flip / Transpose",
            () => new TransformRenderStepEditorUi(),
            () => TextureRenderStepRegistry.CreateDefaultJson(TextureRenderStepTypes.Transform));
    }

    internal static void BuildVector2Row(Transform parent, string label, Vector2Json vec)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, 130f);
        row.AddComponent<LayoutElement>().preferredHeight = 26f;

        UiFactory.CreateText("LX", row.transform, "X:", 11, TextAnchor.MiddleCenter, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 18f;
        var xIn = UiFactory.CreateInputField("InX", row.transform, vec.X.ToString("0.####", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) vec.X = parsed;
        }, false, 24f);
        xIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        UiFactory.CreateText("LY", row.transform, "Y:", 11, TextAnchor.MiddleCenter, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 18f;
        var yIn = UiFactory.CreateInputField("InY", row.transform, vec.Y.ToString("0.####", CultureInfo.InvariantCulture), s =>
        {
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) vec.Y = parsed;
        }, false, 24f);
        yIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    internal static void BuildOptionalIntField(Transform parent, string label, int? value, Action<int?> onChanged)
    {
        var row = UiFactory.CreateLabeledRow(parent, label, 130f);
        row.AddComponent<LayoutElement>().preferredHeight = 24f;
        var inp = UiFactory.CreateInputField($"OptInt_{label}", row.transform,
            value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
            s =>
            {
                if (string.IsNullOrWhiteSpace(s)) onChanged(null);
                else if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) onChanged(parsed);
            }, false, 24f, "(unset)");
        inp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }
}

internal sealed class ScaleRenderStepEditorUi : ITextureRenderStepEditorUi
{
    public void BuildUi(Transform parent, TextureRenderStepJson step, TextureRenderStepEditorContext context)
    {
        var useTargetSize = step.TargetSize != null || step.Scale == null;
        EditorUiHelpers.BuildToggleField(parent, "Use TargetSize (auto-scale to exact pixels)", useTargetSize, on =>
        {
            if (on)
            {
                step.TargetSize ??= new Vector2Json { X = 2008f, Y = 1130f };
                step.Scale = null;
            }
            else
            {
                step.Scale ??= new Vector2Json { X = 1f, Y = 1f };
                step.TargetSize = null;
            }
            context?.Refresh?.Invoke();
        });

        if (useTargetSize)
        {
            step.TargetSize ??= new Vector2Json { X = 2008f, Y = 1130f };
            BuiltInRenderStepUis.BuildVector2Row(parent, "Target Size (px):", step.TargetSize);
        }
        else
        {
            step.Scale ??= new Vector2Json { X = 1f, Y = 1f };
            BuiltInRenderStepUis.BuildVector2Row(parent, "Scale Factor:", step.Scale);
        }
    }
}

internal sealed class CellphoneOutlineRenderStepEditorUi : ITextureRenderStepEditorUi
{
    public void BuildUi(Transform parent, TextureRenderStepJson step, TextureRenderStepEditorContext context)
    {
        EditorUiHelpers.BuildFloatField(parent, "Blue Radius:", step.BlueRadius ?? 3f, v => step.BlueRadius = v, 130f);
        EditorUiHelpers.BuildFloatField(parent, "Black Radius:", step.BlackRadius ?? 5f, v => step.BlackRadius = v, 130f);
        EditorUiHelpers.BuildFloatField(parent, "Outline Alpha:", step.OutlineAlpha ?? 0.64f, v => step.OutlineAlpha = v, 130f);
    }
}

internal sealed class PadRenderStepEditorUi : ITextureRenderStepEditorUi
{
    public void BuildUi(Transform parent, TextureRenderStepJson step, TextureRenderStepEditorContext context)
    {
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "All Sides:", step.AllSides, v => step.AllSides = v);
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "Horizontal:", step.Horizontal, v => step.Horizontal = v);
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "Vertical:", step.Vertical, v => step.Vertical = v);
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "Left:", step.Left, v => step.Left = v);
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "Right:", step.Right, v => step.Right = v);
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "Top:", step.Top, v => step.Top = v);
        BuiltInRenderStepUis.BuildOptionalIntField(parent, "Bottom:", step.Bottom, v => step.Bottom = v);
        step.Color ??= ColorJson.FromUnity(Color.clear);
        EditorUiHelpers.BuildColorField(parent, "Pad Color:", step.Color.ToUnity(), c => step.Color = ColorJson.FromUnity(c), 130f);
    }
}

internal sealed class TransformRenderStepEditorUi : ITextureRenderStepEditorUi
{
    public void BuildUi(Transform parent, TextureRenderStepJson step, TextureRenderStepEditorContext context)
    {
        EditorUiHelpers.BuildToggleField(parent, "Flip X", step.FlipX, v => step.FlipX = v);
        EditorUiHelpers.BuildToggleField(parent, "Flip Y", step.FlipY, v => step.FlipY = v);
        EditorUiHelpers.BuildToggleField(parent, "Transpose", step.Transpose, v => step.Transpose = v);
    }
}

/// <summary>
/// Generic parameter inspector for mod-registered render steps that did not supply a custom
/// <see cref="ITextureRenderStepEditorUi"/>.
/// </summary>
internal sealed class GenericRenderStepEditorUi : ITextureRenderStepEditorUi
{
    public void BuildUi(Transform parent, TextureRenderStepJson step, TextureRenderStepEditorContext context)
    {
        if (TextureRenderStepRegistry.TryGet(step.Type, out var desc) && !string.IsNullOrWhiteSpace(desc.Description))
        {
            UiFactory.CreateText("Desc", parent, desc.Description, 11, TextAnchor.MiddleLeft, UiFactory.TextMuted);
        }

        step.Parameters ??= new JObject();
        string newKey = string.Empty;

        foreach (var prop in step.Parameters.Properties())
        {
            var key = prop.Name;
            var val = prop.Value;

            switch (val.Type)
            {
                case JTokenType.Boolean:
                    EditorUiHelpers.BuildToggleField(parent, key, val.Value<bool>(), b =>
                    {
                        step.Parameters[key] = b;
                    });
                    break;

                case JTokenType.Integer:
                    EditorUiHelpers.BuildIntField(parent, $"{key}:", val.Value<int>(), i =>
                    {
                        step.Parameters[key] = i;
                    }, 130f);
                    break;

                case JTokenType.Float:
                    EditorUiHelpers.BuildFloatField(parent, $"{key}:", val.Value<float>(), f =>
                    {
                        step.Parameters[key] = f;
                    }, 130f);
                    break;

                default:
                    var strVal = val.Type == JTokenType.String ? val.Value<string>() : val.ToString(Newtonsoft.Json.Formatting.None);
                    var row = UiFactory.CreateLabeledRow(parent, $"{key}:", 130f);
                    row.AddComponent<LayoutElement>().preferredHeight = 24f;
                    var inp = UiFactory.CreateInputField($"Param_{key}", row.transform, strVal ?? string.Empty, s =>
                    {
                        step.Parameters[key] = ParseSmartValue(s);
                    }, false, 24f);
                    inp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    UiFactory.CreateButton("RemP", row.transform, "-", () =>
                    {
                        step.Parameters.Remove(key);
                        context?.Refresh?.Invoke();
                    }, UiFactory.BgButtonDanger, 10, 22f, 22f);
                    break;
            }
        }

        var addRow = new GameObject("AddParamRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        addRow.transform.SetParent(parent, false);
        addRow.AddComponent<LayoutElement>().preferredHeight = 24f;
        var ah = addRow.GetComponent<HorizontalLayoutGroup>();
        ah.spacing = 4;
        ah.childControlWidth = true;
        ah.childControlHeight = true;
        ah.childForceExpandWidth = false;

        var keyIn = UiFactory.CreateInputField("NewKey", addRow.transform, string.Empty, s => newKey = s, false, 22f, "New parameter key");
        keyIn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UiFactory.CreateButton("AddParam", addRow.transform, "+ Param", () =>
        {
            if (string.IsNullOrWhiteSpace(newKey)) return;
            var clean = newKey.Trim();
            if (!step.Parameters.ContainsKey(clean))
            {
                step.Parameters[clean] = string.Empty;
                context?.Refresh?.Invoke();
            }
        }, UiFactory.BgButton, 10, 68f, 22f);
    }

    private static JToken ParseSmartValue(string raw)
    {
        if (bool.TryParse(raw, out var b)) return new JValue(b);
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) return new JValue(i);
        if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) return new JValue(f);
        return new JValue(raw ?? string.Empty);
    }
}
