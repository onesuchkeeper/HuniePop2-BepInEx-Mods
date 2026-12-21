using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Tokens;

public class TokenJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public string TokenName { get; set; }
    public RelativeId? PuzzleResourceId { get; set; }
    public RelativeId? TokenHandlerId { get; set; }
    public RelativeId? EnergyDefinitionId { get; set; }

    public int? Weight { get; set; }
    public int[] DifficultyWeightOffset { get; set; }
    public int? BonusWeight { get; set; }
    public bool? Negative { get; set; }
    public bool? AltBonusSprite { get; set; }

    public AudioKlipJson SfxMatch { get; set; }
    public SpriteJson TokenSprite { get; set; }
    public SpriteJson OverSprite { get; set; }
    public SpriteJson AltTokenSprite { get; set; }
    public SpriteJson AltOverSprite { get; set; }

    public TokenJson() { }

#pragma warning disable HP001
    public static TokenJson FromDefinition(TokenDefinition def, ModData modData = null, GameDefinitionProvider gameData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        gameData ??= GameDataJsonUtility.SafeGameData();

        var exp = def.GetExpansion();
        var resourceId = GameDataJsonUtility.FindRegisteredId(gameData?.PuzzleResources, exp?.PuzzleResource);
        if (!resourceId.HasValue)
        {
            resourceId = ResolveFallbackResourceId(def.resourceType, def.affectionType);
        }

        var handlerId = GameDataJsonUtility.FindRegisteredId(gameData?.TokenHandlers, exp?.TokenHandler);
        if (!handlerId.HasValue)
        {
            handlerId = def.resourceType switch
            {
                PuzzleResourceType.STAMINA => Hp2BaseMod.TokenHandlerId.Stamina,
                PuzzleResourceType.MOVES => Hp2BaseMod.TokenHandlerId.Moves,
                _ => Hp2BaseMod.TokenHandlerId.Default
            };
        }

        return new TokenJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            TokenName = def.tokenName,
            PuzzleResourceId = resourceId,
            TokenHandlerId = handlerId,
            EnergyDefinitionId = GameDataJsonUtility.GetIdOrNull(def.energyDefinition, modData),
            Weight = def.weight,
            DifficultyWeightOffset = def.difficultyWeightOffset != null ? (int[])def.difficultyWeightOffset.Clone() : null,
            BonusWeight = def.bonusWeight,
            Negative = def.negative,
            AltBonusSprite = def.altBonusSprite,
            SfxMatch = AudioKlipJson.FromDefinition(def.sfxMatch),
            TokenSprite = SpriteJson.FromUnity(def.tokenSprite),
            OverSprite = SpriteJson.FromUnity(def.overSprite),
            AltTokenSprite = SpriteJson.FromUnity(def.altTokenSprite),
            AltOverSprite = SpriteJson.FromUnity(def.altOverSprite)
        };
    }

    private static RelativeId? ResolveFallbackResourceId(PuzzleResourceType resourceType, PuzzleAffectionType affectionType)
    {
        if (resourceType == PuzzleResourceType.AFFECTION)
        {
            return affectionType switch
            {
                PuzzleAffectionType.TALENT => Hp2BaseMod.PuzzleResourceId.AffectionTalent,
                PuzzleAffectionType.FLIRTATION => Hp2BaseMod.PuzzleResourceId.AffectionFlirtation,
                PuzzleAffectionType.ROMANCE => Hp2BaseMod.PuzzleResourceId.AffectionRomance,
                PuzzleAffectionType.SEXUALITY => Hp2BaseMod.PuzzleResourceId.AffectionSexuality,
                _ => Hp2BaseMod.PuzzleResourceId.AffectionTalent
            };
        }

        return resourceType switch
        {
            PuzzleResourceType.MOVES => Hp2BaseMod.PuzzleResourceId.Moves,
            PuzzleResourceType.STAMINA => Hp2BaseMod.PuzzleResourceId.Stamina,
            PuzzleResourceType.PASSION => Hp2BaseMod.PuzzleResourceId.Passion,
            PuzzleResourceType.SENTIMENT => Hp2BaseMod.PuzzleResourceId.Sentiment,
            PuzzleResourceType.BROKEN => Hp2BaseMod.PuzzleResourceId.Broken,
            _ => null
        };
    }
#pragma warning restore HP001

    public IGameDataMod<TokenDefinition> ToDataMod() => new TokenMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<TokenJson>(dir, "Token", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Token {m.Id} ({m.TokenName}) from '{f}'.");
        });
    }

    public static string SaveToFile(TokenDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        TokenJson model;
        try
        {
            model = FromDefinition(def);
        }
        finally
        {
            Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = null;
        }
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"token_{model.Id.SourceId}_{model.Id.LocalId}_{model.TokenName}");
    }

    private sealed class TokenMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<TokenDefinition>
    {
        private readonly TokenJson _src;

        public TokenMod(TokenJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(TokenDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            var exp = def.GetExpansion();
            if (_src.PuzzleResourceId.HasValue) exp.PuzzleResource = gameData.GetPuzzleResource(_src.PuzzleResourceId.Value);
            if (_src.TokenHandlerId.HasValue) exp.TokenHandler = gameData.GetTokenHandler(_src.TokenHandlerId.Value);

            ValidatedSet.SetValue(ref def.tokenName, _src.TokenName, InsertStyle);
            ValidatedSet.SetValue(ref def.weight, _src.Weight);
            ValidatedSet.SetValue(ref def.difficultyWeightOffset, _src.DifficultyWeightOffset, InsertStyle);
            ValidatedSet.SetValue(ref def.bonusWeight, _src.BonusWeight);
            ValidatedSet.SetValue(ref def.negative, _src.Negative);
            ValidatedSet.SetValue(ref def.altBonusSprite, _src.AltBonusSprite);
            ValidatedSet.SetValue(ref def.energyDefinition, gameData.GetEnergy(_src.EnergyDefinitionId), InsertStyle);

            ValidatedSet.SetValue(ref def.sfxMatch, _src.SfxMatch?.ToInfo(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetValue(ref def.tokenSprite, _src.TokenSprite?.ToInfo(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetValue(ref def.overSprite, _src.OverSprite?.ToInfo(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetValue(ref def.altTokenSprite, _src.AltTokenSprite?.ToInfo(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetValue(ref def.altOverSprite, _src.AltOverSprite?.ToInfo(), InsertStyle, gameData, assetProvider);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            _src.SfxMatch?.ToInfo()?.RequestInternals(assetProvider);
            _src.TokenSprite?.ToInfo()?.RequestInternals(assetProvider);
            _src.OverSprite?.ToInfo()?.RequestInternals(assetProvider);
            _src.AltTokenSprite?.ToInfo()?.RequestInternals(assetProvider);
            _src.AltOverSprite?.ToInfo()?.RequestInternals(assetProvider);
        }
    }
}
