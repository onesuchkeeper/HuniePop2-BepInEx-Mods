using System;
using Hp2BaseMod.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Rogue Date themed UI facade delegating runtime uGUI + TextMeshPro creation to <see cref="ModUiFactory"/>.
/// </summary>
internal static class RogueUiFactory
{
    public static readonly Color PanelBgColor = new(0.04f, 0.12f, 0.25f, 0.94f);
    public static readonly Color CardBgColor = new(0.07f, 0.20f, 0.38f, 0.92f);
    public static readonly Color BorderColor = new(0.32f, 0.82f, 1f, 0.90f);
    public static readonly Color BtnNormalColor = new(0.08f, 0.26f, 0.48f, 0.96f);
    public static readonly Color BtnDisabledColor = new(0.14f, 0.18f, 0.26f, 0.75f);
    public static readonly Color AccentGoldColor = new(1f, 0.84f, 0.35f, 1f);
    public static readonly Color ShopBlueColor = new(10.2f, 0.35f, 0.85f, 1f);
    public static readonly Color TextLightColor = new(0.90f, 0.97f, 1f, 1f);
    public static readonly Color TextMutedColor = new(0.65f, 0.80f, 0.92f, 1f);

    // Canonical HP2 AppHeader colors
    public static readonly Color Hp2CyanText = new(0.7490196f, 1f, 1f, 1f);
    public static readonly Color Hp2WingsText = new(1f, 0.85882354f, 1f, 1f);
    public static readonly Color Hp2TalentText = new(0.8392157f, 0.9137255f, 1f, 1f);
    public static readonly Color Hp2FlirtText = new(0.8f, 1f, 0.8156863f, 1f);
    public static readonly Color Hp2RomanceText = new(1f, 0.9137255f, 0.8f, 1f);
    public static readonly Color Hp2SexualityText = new(1f, 0.8f, 0.8f, 1f);

    public static Font ResolveUiFont() => ModUiFactory.ResolveUiFont();

    public static TMP_FontAsset ResolveTmpFont(string preferredName = "exo_bold")
        => ModUiFactory.ResolveTmpFont(preferredName);

    public static Material ResolveTmpMaterial(string matName, TMP_FontAsset fontAsset = null)
        => ModUiFactory.ResolveTmpMaterial(matName, fontAsset);

    public static void EnsureSprites() => ModUiFactory.EnsureFallbackSprites();

    public static GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color bgColor,
        Sprite customSprite = null)
    {
        var sprite = customSprite ?? RogueUiSprites.GetRoguePanel9Slice();
        return ModUiFactory.CreatePanel(
            name,
            parent,
            anchorMin,
            anchorMax,
            offsetMin,
            offsetMax,
            sprite != null ? Color.white : bgColor,
            BorderColor,
            sprite);
    }

    public static GameObject CreateCardPanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color fallbackColor)
        => CreatePanel(name, parent, anchorMin, anchorMax, offsetMin, offsetMax, fallbackColor, RogueUiSprites.GetRogueCard9Slice());

    public static string FormatRichText(string raw) => ModUiFactory.FormatRichText(raw);

    public static TextMeshProUGUI CreateTmpText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
        string fontName = "exo_bold",
        string materialName = "exo_bold_phone")
        => ModUiFactory.CreateTmpText(name, parent, content, fontSize, color, alignment, fontName, materialName);

    public static Text CreateText(
        string name,
        Transform parent,
        string content,
        int fontSize,
        Color color,
        TextAnchor alignment = TextAnchor.MiddleLeft,
        FontStyle style = FontStyle.Normal)
        => ModUiFactory.CreateText(name, parent, content, fontSize, color, alignment, style);

    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        int fontSize,
        Action onClick,
        bool interactable = true,
        Color? bgColorOverride = null,
        bool playClickSfx = true,
        Sprite normalSpriteOverride = null,
        Sprite overSpriteOverride = null)
        => ModUiFactory.CreateButton(
            name,
            parent,
            label,
            fontSize,
            onClick,
            interactable,
            bgColorOverride ?? (normalSpriteOverride == null && RogueUiSprites.GetRogueButtonNormal() == null ? BtnNormalColor : null),
            BorderColor,
            Hp2CyanText,
            playClickSfx,
            normalSpriteOverride ?? RogueUiSprites.GetRogueButtonNormal(),
            overSpriteOverride ?? RogueUiSprites.GetRogueButtonOver());

    public static void SetLayoutElement(GameObject go, float minH = -1f, float prefH = -1f, float flexH = -1f, float minW = -1f, float prefW = -1f, float flexW = -1f)
        => ModUiFactory.SetLayoutElement(go, minH, prefH, flexH, minW, prefW, flexW);
}
