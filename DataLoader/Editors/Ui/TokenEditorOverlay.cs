using System;
using System.Collections.Generic;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Tokens;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace DataLoader.Editors.Ui;

public class TokenEditorOverlay : GameDataEditorOverlayBase<TokenDefinition>
{
    private static TokenEditorOverlay _activeInstance;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_TokenEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Token Editor";
    protected override GameDataType DataType => GameDataType.Token;
    protected override object GetDataContainer() => Game.Data?.Tokens;
    protected override IEnumerable<TokenDefinition> GetAllDefinitions() => Game.Data?.Tokens?.GetAll();
    protected override string FormatDisplayName(TokenDefinition def) => string.IsNullOrWhiteSpace(def?.tokenName) ? (def?.name ?? "(Unnamed Token)") : def.tokenName;

    protected override TokenDefinition CloneDefinition(TokenDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<TokenDefinition>();
        copy.tokenName = string.IsNullOrWhiteSpace(source.tokenName) ? $"Token {runtimeId}" : $"{source.tokenName} (Copy)";
        copy.name = copy.tokenName;
        copy.weight = source.weight;
        copy.difficultyWeightOffset = source.difficultyWeightOffset != null ? (int[])source.difficultyWeightOffset.Clone() : new int[3];
        copy.bonusWeight = source.bonusWeight;
        copy.negative = source.negative;
        copy.altBonusSprite = source.altBonusSprite;
        copy.energyDefinition = source.energyDefinition;
        copy.tokenSprite = source.tokenSprite;
        copy.overSprite = source.overSprite;
        copy.altTokenSprite = source.altTokenSprite;
        copy.altOverSprite = source.altOverSprite;
        copy.sfxMatch = source.sfxMatch != null ? new AudioKlip { clip = source.sfxMatch.clip, volume = source.sfxMatch.volume } : null;

        var srcExp = source.GetExpansion();
        var dstExp = copy.GetExpansion();
        if (srcExp != null && dstExp != null)
        {
            dstExp.PuzzleResource = srcExp.PuzzleResource;
            dstExp.TokenHandler = srcExp.TokenHandler;
        }
        return copy;
    }

    protected override TokenDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<TokenDefinition>();
        def.tokenName = $"Token {runtimeId}";
        def.name = def.tokenName;
        def.weight = 10;
        def.difficultyWeightOffset = new int[3];
        var exp = def.GetExpansion();
        if (exp != null && ModInterface.GameData != null)
        {
            exp.PuzzleResource = ModInterface.GameData.GetPuzzleResource(PuzzleResourceId.AffectionTalent);
            exp.TokenHandler = ModInterface.GameData.GetTokenHandler(TokenHandlerId.Default);
        }
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, TokenDefinition item)
    {
        var exp = item.GetExpansion();

        EditorUiHelpers.CreateSectionHeader(parent, "Token Identity & Handlers");
        EditorUiHelpers.BuildStringField(parent, "Token Name:", item.tokenName, v => { item.tokenName = v; item.name = v; MarkDirty(); });

        var curResId = GameDataJsonUtility.FindRegisteredId(ModInterface.GameData?.PuzzleResources, exp?.PuzzleResource);
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Puzzle Resource:", curResId,
            EditorUiHelpers.BuildRegistryChoices(ModInterface.GameData?.PuzzleResources, r => r.GetType().Name),
            id =>
            {
                if (exp != null) exp.PuzzleResource = id.HasValue ? ModInterface.GameData.GetPuzzleResource(id.Value) : null;
                MarkDirty();
            }, allowNone: true);

        var curHandId = GameDataJsonUtility.FindRegisteredId(ModInterface.GameData?.TokenHandlers, exp?.TokenHandler);
        EditorUiHelpers.BuildRelativeIdDropdown(parent, "Token Handler:", curHandId,
            EditorUiHelpers.BuildRegistryChoices(ModInterface.GameData?.TokenHandlers, h => h.GetType().Name),
            id =>
            {
                if (exp != null) exp.TokenHandler = id.HasValue ? ModInterface.GameData.GetTokenHandler(id.Value) : null;
                MarkDirty();
            }, allowNone: true);

        EditorUiHelpers.BuildDefinitionDropdown(parent, "Energy Type:", item.energyDefinition, Game.Data?.Energy?.GetAll(), e => e.name, e =>
        {
            item.energyDefinition = e;
            MarkDirty();
        });

        EditorUiHelpers.CreateSectionHeader(parent, "Weights & Rules");
        EditorUiHelpers.BuildIntField(parent, "Spawn Weight:", item.weight, v => { item.weight = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Bonus Weight:", item.bonusWeight, v => { item.bonusWeight = v; MarkDirty(); });

        item.difficultyWeightOffset ??= new int[3];
        if (item.difficultyWeightOffset.Length < 3) Array.Resize(ref item.difficultyWeightOffset, 3);
        EditorUiHelpers.BuildIntField(parent, "Easy Weight Offset:", item.difficultyWeightOffset[0], v => { item.difficultyWeightOffset[0] = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Normal Weight Offset:", item.difficultyWeightOffset[1], v => { item.difficultyWeightOffset[1] = v; MarkDirty(); });
        EditorUiHelpers.BuildIntField(parent, "Hard Weight Offset:", item.difficultyWeightOffset[2], v => { item.difficultyWeightOffset[2] = v; MarkDirty(); });

        EditorUiHelpers.BuildToggleField(parent, "Negative Token", item.negative, v => { item.negative = v; MarkDirty(); });
        EditorUiHelpers.BuildToggleField(parent, "Use Alt Bonus Sprite", item.altBonusSprite, v => { item.altBonusSprite = v; MarkDirty(); });

        EditorUiHelpers.CreateSectionHeader(parent, "Audio & Sprites");
        EditorUiHelpers.BuildAudioKlipRow(parent, transform, "Match SFX:", item.sfxMatch, k => { item.sfxMatch = k; MarkDirty(); }, RefreshInspector, 155f, Plugin.OverridesTokensDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Token Sprite:", item.tokenSprite, s => { item.tokenSprite = s; MarkDirty(); RefreshInspector(); }, 155f, Plugin.OverridesTokensDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Over Sprite:", item.overSprite, s => { item.overSprite = s; MarkDirty(); RefreshInspector(); }, 155f, Plugin.OverridesTokensDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Alt Token Sprite:", item.altTokenSprite, s => { item.altTokenSprite = s; MarkDirty(); RefreshInspector(); }, 155f, Plugin.OverridesTokensDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Alt Over Sprite:", item.altOverSprite, s => { item.altOverSprite = s; MarkDirty(); RefreshInspector(); }, 155f, Plugin.OverridesTokensDir);
    }

    protected override string SaveItemToDisk(TokenDefinition item, InsertStyle insertStyle, int priority)
        => TokenJson.SaveToFile(item, Plugin.OverridesTokensDir, insertStyle, priority);
}
