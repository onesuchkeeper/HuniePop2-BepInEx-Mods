using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Serialization;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.ModGameData;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Girls;

public class GirlPartOffsetJson
{
    public RelativeId Id { get; set; }
    public GirlPartType? PartType { get; set; }
    public string PartName { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int? MirroredPartIndex { get; set; }
    public int? AltPartIndex { get; set; }
    public RelativeId? MirroredPartId { get; set; }
    public RelativeId? AltPartId { get; set; }
    public string SpritePath { get; set; }
    public string SpriteBundlePath { get; set; }
    public string SpriteAssetName { get; set; }
}

public class GirlOutfitOverrideJson
{
    public RelativeId Id { get; set; }
    public string Name { get; set; }
    public RelativeId? OutfitPartId { get; set; }
    public RelativeId? PairHairstyleId { get; set; }
    public bool TightlyPaired { get; set; }
    public bool HideNipples { get; set; }

    // ExpandedStyleDefinition properties
    public bool IsNSFW { get; set; }
    public bool IsCodeUnlocked { get; set; }
    public bool IsPurchased { get; set; }
    public bool HideSpecial { get; set; }
}

public class GirlHairstyleOverrideJson
{
    public RelativeId Id { get; set; }
    public string Name { get; set; }
    public RelativeId? FrontHairPartId { get; set; }
    public RelativeId? BackHairPartId { get; set; }
    public RelativeId? PairOutfitId { get; set; }
    public bool TightlyPaired { get; set; }
    public bool HideSpecials { get; set; }

    // ExpandedStyleDefinition properties
    public bool IsNSFW { get; set; }
    public bool IsCodeUnlocked { get; set; }
    public bool IsPurchased { get; set; }
    public bool HideSpecial { get; set; }
}

public class GirlExpressionOverrideJson
{
    public RelativeId Id { get; set; }
    public GirlExpressionType ExpressionType { get; set; }
    public RelativeId? EyesPartId { get; set; }
    public RelativeId? EyesGlowPartId { get; set; }
    public RelativeId? EyebrowsPartId { get; set; }
    public RelativeId? MouthClosedPartId { get; set; }
    public RelativeId? MouthOpenPartId { get; set; }
    public bool EyesClosed { get; set; }
    public bool MouthOpen { get; set; }
}

public class GirlSpecialPartOverrideJson
{
    public RelativeId Id { get; set; }
    public string Name { get; set; }
    public RelativeId? SpecialPartId { get; set; }
    public GirlPartType SortingPartType { get; set; }
    public DollPartSpecialAnimType AnimType { get; set; }

    // ExpandedGirlSpecialPartSubDefinition properties
    public List<RelativeId> RequiredHairstyles { get; set; }
    public List<RelativeId> RequiredOutfits { get; set; }
}

public class GirlLocationStyleOverrideJson
{
    public RelativeId LocationId { get; set; }
    public RelativeId? OutfitId { get; set; }
    public RelativeId? HairstyleId { get; set; }
}

public class GirlBodyPropertiesOverrideJson
{
    public string BodyName { get; set; }
    public float? Scale { get; set; }
    public RelativeId? SpecialEffectId { get; set; }
    public bool ClearSpecialEffect { get; set; }
    public Vector2Json BreathEmitterPos { get; set; }
    public Vector2Json UpsetEmitterPos { get; set; }
    public Vector2Json BackPos { get; set; }
    public Vector2Json HeadPos { get; set; }

    public RelativeId? PartBodyId { get; set; }
    public RelativeId? PartNipplesId { get; set; }
    public RelativeId? PartBlushLightId { get; set; }
    public RelativeId? PartBlushHeavyId { get; set; }
    public RelativeId? PartBlinkId { get; set; }
    public RelativeId? PartMouthNeutralId { get; set; }

    public List<RelativeId?> PhonemePartIds { get; set; }
    public List<RelativeId?> PhonemeTeethPartIds { get; set; }

    public RelativeId? DefaultExpressionId { get; set; }
    public RelativeId? FailureExpressionId { get; set; }
    public RelativeId? DefaultHairstyleId { get; set; }
    public RelativeId? DefaultOutfitId { get; set; }

    public List<GirlLocationStyleOverrideJson> LocationStyles { get; set; }
}

public class GirlFavAnswerOverrideJson
{
    public RelativeId QuestionId { get; set; }
    public RelativeId AnswerId { get; set; }
}

public class GirlFavQuestionResponseOverrideJson
{
    public RelativeId QuestionId { get; set; }
    public DialogLineJson ResponseLine { get; set; }
}

public class GirlHerQuestionAnswerOverrideJson
{
    public RelativeId? AnswerId { get; set; }
    public string Text { get; set; }
    public string AltText { get; set; }
    public bool HasAlt { get; set; }
    public int? ResponseIndex { get; set; }
    public DialogLineJson ResponseLine { get; set; }
}

public class GirlHerQuestionOverrideJson
{
    public RelativeId QuestionId { get; set; }
    public string PromptText { get; set; }
    public DialogLineJson PromptLine { get; set; }
    public List<GirlHerQuestionAnswerOverrideJson> Answers { get; set; } = new();
}

public class GirlDateGreetingOverrideJson
{
    public RelativeId LocationId { get; set; }
    public DialogLineJson GreetingLine { get; set; }
}

public class GirlCharacterOverrideJson
{
    public string GirlName { get; set; }
    public string GirlNickName { get; set; }
    public int? GirlAge { get; set; }
    public bool? SpecialCharacter { get; set; }
    public bool? BossCharacter { get; set; }
    public float? VoiceVolume { get; set; }
    public float? SexVoiceVolume { get; set; }

    public RelativeId? FavoriteAffectionId { get; set; }
    public RelativeId? LeastFavoriteAffectionId { get; set; }
    public string TalkHandlerTypeName { get; set; }

    public RelativeId? DefaultSpecialEffectId { get; set; }
    public bool ClearDefaultSpecialEffect { get; set; }

    public List<ItemFoodType> BadFoodTypes { get; set; }

    public bool? HasAltStyles { get; set; }
    public string AltStylesFlagName { get; set; }
    public RelativeId? AltStylesCodeId { get; set; }
    public bool ClearAltStylesCode { get; set; }
    public RelativeId? UnlockStyleCodeId { get; set; }
    public bool ClearUnlockStyleCode { get; set; }

    public EditorDialogTriggerTab? DialogTriggerTab { get; set; }

    public List<RelativeId?> BaggageItemIds { get; set; }
    public List<RelativeId?> UniqueItemIds { get; set; }
    public List<RelativeId?> ShoesItemIds { get; set; }
    public List<GirlFavAnswerOverrideJson> FavQuestionAnswers { get; set; }
    public bool ReplaceFavAnswers { get; set; }
    public List<GirlFavQuestionResponseOverrideJson> FavQuestionResponseLines { get; set; }
    public List<GirlHerQuestionOverrideJson> HerQuestions { get; set; }
    public bool ReplaceHerQuestions { get; set; }
    public List<GirlDateGreetingOverrideJson> DateGreetingLines { get; set; }
}

/// <summary>
/// JSON-serializable character + body overrides (all GirlDefinition, ExpandedGirlDefinition, GirlBodySubDefinition,
/// Parts, Outfits, Hairstyles, Expressions, and SpecialParts fields), using <see cref="RelativeId"/>
/// so mod source IDs remap cleanly via <see cref="DataSerializer"/>.
/// </summary>
public class GirlBodyPartsJson
{
    public RelativeId GirlId { get; set; }
    public string GirlName { get; set; }
    public RelativeId BodyId { get; set; }
    public string BodyName { get; set; }
    public int LoadPriority { get; set; } = 100;
    public float? Scale { get; set; }
    public GirlCharacterOverrideJson Character { get; set; }
    public GirlBodyPropertiesOverrideJson BodyProperties { get; set; }
    public List<GirlPartOffsetJson> Parts { get; set; } = new();
    public List<GirlOutfitOverrideJson> Outfits { get; set; } = new();
    public List<GirlHairstyleOverrideJson> Hairstyles { get; set; } = new();
    public List<GirlExpressionOverrideJson> Expressions { get; set; } = new();
    public List<GirlSpecialPartOverrideJson> SpecialParts { get; set; } = new();

    public GirlDataMod ToDataMod()
    {
        var girlMod = new CharacterAndBodyGirlDataMod(this)
        {
            bodies = new List<IGirlBodyDataMod>
            {
                new BodyOverridesDataMod(this)
            }
        };

        var c = Character;
        if (c != null)
        {
            girlMod.GirlName = c.GirlName;
            girlMod.GirlNickName = c.GirlNickName;
            girlMod.GirlAge = c.GirlAge;
            girlMod.SpecialCharacter = c.SpecialCharacter;
            girlMod.BossCharacter = c.BossCharacter;
            girlMod.VoiceVolume = c.VoiceVolume;
            girlMod.SexVoiceVolume = c.SexVoiceVolume;
            girlMod.FavoriteAffectionId = c.FavoriteAffectionId;
            girlMod.LeastFavoriteAffectionId = c.LeastFavoriteAffectionId;
            girlMod.HasAltStyles = c.HasAltStyles;
            girlMod.AltStylesFlagName = c.AltStylesFlagName;
            girlMod.AltStylesCodeDefinitionID = c.AltStylesCodeId;
            girlMod.UnlockStyleCodeDefinitionID = c.UnlockStyleCodeId;
            girlMod.BaggageItemDefIDs = c.BaggageItemIds;
            girlMod.UniqueItemDefIDs = c.UniqueItemIds;
            girlMod.ShoesItemDefIDs = c.ShoesItemIds;

            if (c.FavQuestionAnswers != null)
            {
                girlMod.FavAnswers = new Dictionary<RelativeId, RelativeId>();
                foreach (var entry in c.FavQuestionAnswers)
                {
                    if (entry != null) girlMod.FavAnswers[entry.QuestionId] = entry.AnswerId;
                }
            }

            if (!string.IsNullOrWhiteSpace(c.TalkHandlerTypeName))
            {
                girlMod.TalkHandler = ResolveTalkHandler(c.TalkHandlerTypeName);
            }
        }

        return girlMod;
    }

    internal static IGirlTalkHandler ResolveTalkHandler(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName)) return null;
        try
        {
            var type = Type.GetType(typeName);
            if (type == null)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = asm.GetTypes().FirstOrDefault(t =>
                        !t.IsAbstract && !t.IsInterface
                        && typeof(IGirlTalkHandler).IsAssignableFrom(t)
                        && (string.Equals(t.FullName, typeName, StringComparison.Ordinal)
                            || string.Equals(t.Name, typeName, StringComparison.Ordinal)));
                    if (type != null) break;
                }
            }

            if (type != null && typeof(IGirlTalkHandler).IsAssignableFrom(type))
            {
                return Activator.CreateInstance(type) as IGirlTalkHandler;
            }
        }
        catch (Exception ex)
        {
            ModInterface.Log.Warning($"DataLoader: Could not instantiate TalkHandler '{typeName}': {ex.Message}");
        }
        return null;
    }

    private static int ResolveOptionalIndex(IdIndexMap map, RelativeId? id)
        => id.HasValue ? map[id.Value] : -1;

    private sealed class CharacterAndBodyGirlDataMod : GirlDataMod, IGameDataMod<GirlDefinition>
    {
        private readonly GirlBodyPartsJson _source;

        public CharacterAndBodyGirlDataMod(GirlBodyPartsJson source)
            : base(source.GirlId, InsertStyle.append, source.LoadPriority)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        void IGameDataMod<GirlDefinition>.SetData(GirlDefinition def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider) => SetData(def, gameDataProvider, assetProvider);

        public new void SetData(GirlDefinition def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider)
        {
            base.SetData(def, gameDataProvider, assetProvider);
            if (ReferenceEquals(def, null)) return;

            var c = _source.Character;
            if (c == null) return;

            if (c.ClearDefaultSpecialEffect)
            {
                def.specialEffectPrefab = null;
            }
            else if (c.DefaultSpecialEffectId.HasValue)
            {
                def.specialEffectPrefab = gameDataProvider.GetSpecialEffect(c.DefaultSpecialEffectId.Value);
            }

            if (c.ClearAltStylesCode) def.altStylesCodeDefinition = null;
            if (c.ClearUnlockStyleCode) def.unlockStyleCodeDefinition = null;

            if (c.BadFoodTypes != null)
            {
                def.badFoodTypes = new List<ItemFoodType>(c.BadFoodTypes);
            }

            if (c.DialogTriggerTab.HasValue) def.dialogTriggerTab = c.DialogTriggerTab.Value;

            var girlExp = def.GetExpansion();
            if (c.FavQuestionAnswers != null)
            {
                if (c.ReplaceFavAnswers)
                {
                    girlExp.FavQuestionIdToAnswerId.Clear();
                }

                def.favAnswers ??= new List<int>();
                foreach (var entry in c.FavQuestionAnswers)
                {
                    if (entry == null) continue;
                    girlExp.FavQuestionIdToAnswerId[entry.QuestionId] = entry.AnswerId;
                    if (entry.QuestionId.SourceId == -1 && entry.QuestionId.LocalId >= 1)
                    {
                        var idx = entry.QuestionId.LocalId - 1;
                        while (def.favAnswers.Count <= idx) def.favAnswers.Add(0);
                        def.favAnswers[idx] = entry.AnswerId.LocalId;
                    }
                }
            }

            if (c.FavQuestionResponseLines != null)
            {
                var favRespDt = gameDataProvider.GetDialogTrigger(DialogTriggerId.FavQuestionResponse);
                var favRespSet = favRespDt != null ? favRespDt.GetExpansion().GetLineSetOrNew(favRespDt, _source.GirlId) : null;
                if (favRespSet != null)
                {
                    foreach (var entry in c.FavQuestionResponseLines)
                    {
                        if (entry?.ResponseLine == null) continue;
                        var lineIdx = ExpandedQuestionDefinition.DialogTriggerIndexes[entry.QuestionId];
                        while (favRespSet.dialogLines.Count <= lineIdx) favRespSet.dialogLines.Add(new DialogLine());
                        if (favRespSet.dialogLines[lineIdx] == null) favRespSet.dialogLines[lineIdx] = new DialogLine();
                        entry.ResponseLine.ToDataMod(entry.QuestionId).SetData(favRespSet.dialogLines[lineIdx], gameDataProvider, assetProvider);
                    }
                }
            }

            if (c.DateGreetingLines != null)
            {
                var dgDt = gameDataProvider.GetDialogTrigger(DialogTriggerId.DateGreeting);
                var dgSet = dgDt != null ? dgDt.GetExpansion().GetLineSetOrNew(dgDt, _source.GirlId) : null;
                if (dgSet != null)
                {
                    foreach (var entry in c.DateGreetingLines)
                    {
                        if (entry?.GreetingLine == null) continue;
                        var lineIdx = girlExp.DateGreetingLocIdToDtIndex[entry.LocationId];
                        while (dgSet.dialogLines.Count <= lineIdx) dgSet.dialogLines.Add(new DialogLine());
                        if (dgSet.dialogLines[lineIdx] == null) dgSet.dialogLines[lineIdx] = new DialogLine();
                        entry.GreetingLine.ToDataMod(entry.LocationId).SetData(dgSet.dialogLines[lineIdx], gameDataProvider, assetProvider);
                    }
                }
            }

            if (c.HerQuestions != null)
            {
                def.herQuestions ??= new List<GirlQuestionSubDefinition>();
                if (c.ReplaceHerQuestions)
                {
                    def.herQuestions.Clear();
                }

                var herQuestionDt = gameDataProvider.GetDialogTrigger(DialogTriggerId.HerQuestion);
                var herQuestionSet = herQuestionDt != null ? herQuestionDt.GetExpansion().GetLineSetOrNew(herQuestionDt, _source.GirlId) : null;
                var goodRespDt = gameDataProvider.GetDialogTrigger(DialogTriggerId.HerQuestionGoodResponse);
                var goodRespSet = goodRespDt != null ? goodRespDt.GetExpansion().GetLineSetOrNew(goodRespDt, _source.GirlId) : null;
                var badRespDt = gameDataProvider.GetDialogTrigger(DialogTriggerId.HerQuestionBadResponse);
                var badRespSet = badRespDt != null ? badRespDt.GetExpansion().GetLineSetOrNew(badRespDt, _source.GirlId) : null;

                foreach (var hq in c.HerQuestions)
                {
                    if (hq == null) continue;
                    var qIdx = girlExp.HerQuestionIdToIndex[hq.QuestionId];
                    while (def.herQuestions.Count <= qIdx) def.herQuestions.Add(new GirlQuestionSubDefinition());
                    var qDef = def.herQuestions[qIdx] ?? new GirlQuestionSubDefinition();
                    def.herQuestions[qIdx] = qDef;

                    if (hq.Answers != null)
                    {
                        qDef.answers = new List<GirlQuestionAnswerSubDefinition>();
                        var ansMap = girlExp.GetQuestionAnswerIndexMap(hq.QuestionId);
                        for (int ai = 0; ai < hq.Answers.Count; ai++)
                        {
                            var a = hq.Answers[ai];
                            if (a == null) continue;
                            if (ai > 0 && a.AnswerId.HasValue)
                            {
                                _ = ansMap[a.AnswerId.Value];
                            }

                            var rIdx = a.ResponseIndex ?? -1;
                            if (a.ResponseLine != null)
                            {
                                if (ai == 0 && goodRespSet != null)
                                {
                                    var gIdx = girlExp.HerQuestionGoodResponseIdToDtIndex[hq.QuestionId];
                                    while (goodRespSet.dialogLines.Count <= gIdx) goodRespSet.dialogLines.Add(new DialogLine());
                                    if (goodRespSet.dialogLines[gIdx] == null) goodRespSet.dialogLines[gIdx] = new DialogLine();
                                    a.ResponseLine.ToDataMod(hq.QuestionId).SetData(goodRespSet.dialogLines[gIdx], gameDataProvider, assetProvider);
                                }
                                else if (ai > 0 && badRespSet != null)
                                {
                                    if (rIdx < 0)
                                    {
                                        rIdx = badRespSet.dialogLines.Count;
                                    }
                                    while (badRespSet.dialogLines.Count <= rIdx) badRespSet.dialogLines.Add(new DialogLine());
                                    if (badRespSet.dialogLines[rIdx] == null) badRespSet.dialogLines[rIdx] = new DialogLine();
                                    a.ResponseLine.ToDataMod(a.AnswerId ?? hq.QuestionId).SetData(badRespSet.dialogLines[rIdx], gameDataProvider, assetProvider);
                                }
                            }

                            qDef.answers.Add(new GirlQuestionAnswerSubDefinition
                            {
                                answerText = a.Text ?? string.Empty,
                                answerTextAlt = a.AltText ?? string.Empty,
                                hasAlt = a.HasAlt,
                                responseIndex = rIdx
                            });
                        }
                    }

                    if (herQuestionSet != null)
                    {
                        if (hq.PromptLine != null)
                        {
                            while (herQuestionSet.dialogLines.Count <= qIdx) herQuestionSet.dialogLines.Add(new DialogLine());
                            if (herQuestionSet.dialogLines[qIdx] == null) herQuestionSet.dialogLines[qIdx] = new DialogLine();
                            hq.PromptLine.ToDataMod(hq.QuestionId).SetData(herQuestionSet.dialogLines[qIdx], gameDataProvider, assetProvider);
                        }
                        else if (hq.PromptText != null)
                        {
                            while (herQuestionSet.dialogLines.Count <= qIdx) herQuestionSet.dialogLines.Add(new DialogLine());
                            if (herQuestionSet.dialogLines[qIdx] == null) herQuestionSet.dialogLines[qIdx] = new DialogLine();
                            herQuestionSet.dialogLines[qIdx].dialogText = hq.PromptText;
                        }
                    }
                }
            }

            if (c.FavoriteAffectionId.HasValue && Enum.TryParse<PuzzleAffectionType>(def.GetExpansion()?.FavAffection?.Name, true, out var favEnum))
            {
                def.favoriteAffectionType = favEnum;
            }
            if (c.LeastFavoriteAffectionId.HasValue && Enum.TryParse<PuzzleAffectionType>(def.GetExpansion()?.LeastFavAffection?.Name, true, out var leastEnum))
            {
                def.leastFavoriteAffectionType = leastEnum;
            }
        }
    }

    private sealed class BodyOverridesDataMod : DataMod, IGirlBodyDataMod
    {
        private readonly GirlBodyPartsJson _source;

        public BodyOverridesDataMod(GirlBodyPartsJson source)
            : base(source.BodyId, InsertStyle.append, source.LoadPriority)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public IEnumerable<IBodySubDataMod<GirlPartSubDefinition>> GetPartDataMods()
        {
            if (_source.Parts == null) yield break;
            foreach (var part in _source.Parts)
            {
                if (part == null) continue;
                yield return new PartOffsetMod(part, _source.LoadPriority);
            }
        }

        public IEnumerable<IBodySubDataMod<GirlOutfitSubDefinition>> GetOutfits()
        {
            if (_source.Outfits == null) yield break;
            foreach (var outfit in _source.Outfits)
            {
                if (outfit != null) yield return new OutfitOverrideMod(outfit, _source.LoadPriority);
            }
        }

        public IEnumerable<IBodySubDataMod<GirlHairstyleSubDefinition>> GetHairstyles()
        {
            if (_source.Hairstyles == null) yield break;
            foreach (var hair in _source.Hairstyles)
            {
                if (hair != null) yield return new HairstyleOverrideMod(hair, _source.LoadPriority);
            }
        }

        public IEnumerable<IBodySubDataMod<GirlExpressionSubDefinition>> GetExpressions()
        {
            if (_source.Expressions == null) yield break;
            foreach (var expr in _source.Expressions)
            {
                if (expr != null) yield return new ExpressionOverrideMod(expr, _source.LoadPriority);
            }
        }

        public IEnumerable<IBodySubDataMod<GirlSpecialPartSubDefinition>> GetSpecialPartMods()
        {
            if (_source.SpecialParts == null) yield break;
            foreach (var sp in _source.SpecialParts)
            {
                if (sp != null) yield return new SpecialPartOverrideMod(sp, _source.LoadPriority);
            }
        }

        public void RequestInternals(AssetProvider assetProvider) { }

        public void SetData(
            GirlBodySubDefinition def,
            GameDefinitionProvider gameData,
            AssetProvider assetProvider,
            GirlDefinition girlDef)
        {
            if (ReferenceEquals(def, null)) return;
            ValidatedSet.SetValue(ref def.Scale, _source.Scale);

            var bp = _source.BodyProperties;
            if (bp == null) return;

            if (bp.BodyName != null) def.BodyName = bp.BodyName;
            ValidatedSet.SetValue(ref def.Scale, bp.Scale);

            if (bp.ClearSpecialEffect)
            {
                def.SpecialEffectPrefab = null;
            }
            else if (bp.SpecialEffectId.HasValue)
            {
                def.SpecialEffectPrefab = gameData.GetSpecialEffect(bp.SpecialEffectId.Value);
            }

            if (bp.BreathEmitterPos != null) def.BreathEmitterPos = bp.BreathEmitterPos.ToUnity();
            if (bp.UpsetEmitterPos != null) def.UpsetEmitterPos = bp.UpsetEmitterPos.ToUnity();
            if (bp.BackPos != null) def.BackPos = bp.BackPos.ToUnity();
            if (bp.HeadPos != null) def.HeadPos = bp.HeadPos.ToUnity();

            if (bp.PartBodyId.HasValue) def.PartIndexBody = ResolveOptionalIndex(def.PartLookup, bp.PartBodyId);
            if (bp.PartNipplesId.HasValue) def.PartIndexNipples = ResolveOptionalIndex(def.PartLookup, bp.PartNipplesId);
            if (bp.PartBlushLightId.HasValue) def.PartIndexBlushLight = ResolveOptionalIndex(def.PartLookup, bp.PartBlushLightId);
            if (bp.PartBlushHeavyId.HasValue) def.PartIndexBlushHeavy = ResolveOptionalIndex(def.PartLookup, bp.PartBlushHeavyId);
            if (bp.PartBlinkId.HasValue) def.PartIndexBlink = ResolveOptionalIndex(def.PartLookup, bp.PartBlinkId);
            if (bp.PartMouthNeutralId.HasValue) def.PartIndexMouthNeutral = ResolveOptionalIndex(def.PartLookup, bp.PartMouthNeutralId);

            ApplyPhonemeList(def.PartLookup, ref def.PartIndexesPhonemes, bp.PhonemePartIds);
            ApplyPhonemeList(def.PartLookup, ref def.PartIndexesPhonemesTeeth, bp.PhonemeTeethPartIds);

            var girlExp = girlDef?.GetExpansion();
            if (girlExp != null)
            {
                if (bp.DefaultExpressionId.HasValue) def.DefaultExpressionIndex = ResolveOptionalIndex(girlExp.ExpressionLookup, bp.DefaultExpressionId);
                if (bp.FailureExpressionId.HasValue) def.FailureExpressionIndex = ResolveOptionalIndex(girlExp.ExpressionLookup, bp.FailureExpressionId);
                if (bp.DefaultHairstyleId.HasValue) def.DefaultHairstyleIndex = ResolveOptionalIndex(girlExp.HairstyleLookup, bp.DefaultHairstyleId);
                if (bp.DefaultOutfitId.HasValue) def.DefaultOutfitIndex = ResolveOptionalIndex(girlExp.OutfitLookup, bp.DefaultOutfitId);
            }

            if (bp.LocationStyles != null)
            {
                def.LocationIdToOutfitId ??= new Dictionary<RelativeId, GirlStyleInfo>();
                foreach (var entry in bp.LocationStyles)
                {
                    if (entry == null) continue;
                    def.LocationIdToOutfitId[entry.LocationId] = new GirlStyleInfo
                    {
                        OutfitId = entry.OutfitId,
                        HairstyleId = entry.HairstyleId
                    };
                }
            }
        }

        private static void ApplyPhonemeList(IdIndexMap partLookup, ref List<int> target, List<RelativeId?> ids)
        {
            if (ids == null) return;
            target ??= new List<int> { -1, -1, -1, -1, -1 };
            for (int i = 0; i < ids.Count; i++)
            {
                while (target.Count <= i) target.Add(-1);
                target[i] = ResolveOptionalIndex(partLookup, ids[i]);
            }
        }
    }

    private sealed class PartOffsetMod : DataMod, IBodySubDataMod<GirlPartSubDefinition>
    {
        private readonly GirlPartOffsetJson _data;
        private readonly string _baseDir;

        public PartOffsetMod(GirlPartOffsetJson data, int priority)
            : base(data.Id, InsertStyle.append, priority)
        {
            _data = data;
            _baseDir = ModPathUtility.CurrentJsonDirectory;
        }

        public void RequestInternals(AssetProvider assetProvider) { }
        public IEnumerable<IBodySubDataMod<GirlPartSubDefinition>> GetPartDataMods() => Enumerable.Empty<IBodySubDataMod<GirlPartSubDefinition>>();

        public void SetData(
            GirlPartSubDefinition def,
            GameDefinitionProvider gameDataProvider,
            AssetProvider assetProvider,
            GirlDefinition girlDef,
            GirlBodySubDefinition bodyDef)
        {
            if (ReferenceEquals(def, null)) return;
            if (_data.PartType.HasValue) def.partType = _data.PartType.Value;
            if (_data.PartName != null) def.partName = _data.PartName;
            def.x = _data.X;
            def.y = _data.Y;
            if (_data.MirroredPartId.HasValue)
            {
                def.mirroredPartIndex = ResolveOptionalIndex(bodyDef.PartLookup, _data.MirroredPartId);
            }
            else if (_data.MirroredPartIndex.HasValue)
            {
                def.mirroredPartIndex = _data.MirroredPartIndex.Value;
            }

            if (_data.AltPartId.HasValue)
            {
                def.altPartIndex = ResolveOptionalIndex(bodyDef.PartLookup, _data.AltPartId);
            }
            else if (_data.AltPartIndex.HasValue)
            {
                def.altPartIndex = _data.AltPartIndex.Value;
            }

            if (!string.IsNullOrWhiteSpace(_data.SpriteBundlePath))
            {
                var bundleFull = ModPathUtility.ResolveRelativePath(_baseDir, _data.SpriteBundlePath);
                var sp = ModAssetCatalog.LoadSpriteFromBundle(bundleFull, _data.SpriteAssetName);
                if (sp != null) def.sprite = sp;
            }
            else if (!string.IsNullOrWhiteSpace(_data.SpritePath))
            {
                var imgFull = ModPathUtility.ResolveRelativePath(_baseDir, _data.SpritePath);
                var sp = ModAssetCatalog.LoadSpriteFromFile(imgFull);
                if (sp != null) def.sprite = sp;
            }
        }
    }

    private sealed class OutfitOverrideMod : DataMod, IBodySubDataMod<GirlOutfitSubDefinition>
    {
        private readonly GirlOutfitOverrideJson _data;

        public OutfitOverrideMod(GirlOutfitOverrideJson data, int priority)
            : base(data.Id, InsertStyle.append, priority)
        {
            _data = data;
        }

        public void RequestInternals(AssetProvider assetProvider) { }
        public IEnumerable<IBodySubDataMod<GirlPartSubDefinition>> GetPartDataMods() => Enumerable.Empty<IBodySubDataMod<GirlPartSubDefinition>>();

        public void SetData(
            GirlOutfitSubDefinition def,
            GameDefinitionProvider gameDataProvider,
            AssetProvider assetProvider,
            GirlDefinition girlDef,
            GirlBodySubDefinition bodyDef)
        {
            if (def == null || bodyDef == null || ReferenceEquals(girlDef, null)) return;
            if (_data.Name != null) def.outfitName = _data.Name;
            def.partIndexOutfit = ResolveOptionalIndex(bodyDef.PartLookup, _data.OutfitPartId);
            def.pairHairstyleIndex = ResolveOptionalIndex(girlDef.GetExpansion().HairstyleLookup, _data.PairHairstyleId);
            def.tightlyPaired = _data.TightlyPaired;
            def.hideNipples = _data.HideNipples;

            var exp = def.GetExpansion();
            exp.IsNSFW = _data.IsNSFW;
            exp.IsCodeUnlocked = _data.IsCodeUnlocked;
            exp.IsPurchased = _data.IsPurchased;
            exp.HideSpecial = _data.HideSpecial;
        }
    }

    private sealed class HairstyleOverrideMod : DataMod, IBodySubDataMod<GirlHairstyleSubDefinition>
    {
        private readonly GirlHairstyleOverrideJson _data;

        public HairstyleOverrideMod(GirlHairstyleOverrideJson data, int priority)
            : base(data.Id, InsertStyle.append, priority)
        {
            _data = data;
        }

        public void RequestInternals(AssetProvider assetProvider) { }
        public IEnumerable<IBodySubDataMod<GirlPartSubDefinition>> GetPartDataMods() => Enumerable.Empty<IBodySubDataMod<GirlPartSubDefinition>>();

        public void SetData(
            GirlHairstyleSubDefinition def,
            GameDefinitionProvider gameDataProvider,
            AssetProvider assetProvider,
            GirlDefinition girlDef,
            GirlBodySubDefinition bodyDef)
        {
            if (def == null || bodyDef == null || ReferenceEquals(girlDef, null)) return;
            if (_data.Name != null) def.hairstyleName = _data.Name;
            def.partIndexFronthair = ResolveOptionalIndex(bodyDef.PartLookup, _data.FrontHairPartId);
            def.partIndexBackhair = ResolveOptionalIndex(bodyDef.PartLookup, _data.BackHairPartId);
            def.pairOutfitIndex = ResolveOptionalIndex(girlDef.GetExpansion().OutfitLookup, _data.PairOutfitId);
            def.tightlyPaired = _data.TightlyPaired;
            def.hideSpecials = _data.HideSpecials;

            var exp = def.GetExpansion();
            exp.IsNSFW = _data.IsNSFW;
            exp.IsCodeUnlocked = _data.IsCodeUnlocked;
            exp.IsPurchased = _data.IsPurchased;
            exp.HideSpecial = _data.HideSpecial;
        }
    }

    private sealed class ExpressionOverrideMod : DataMod, IBodySubDataMod<GirlExpressionSubDefinition>
    {
        private readonly GirlExpressionOverrideJson _data;

        public ExpressionOverrideMod(GirlExpressionOverrideJson data, int priority)
            : base(data.Id, InsertStyle.append, priority)
        {
            _data = data;
        }

        public void RequestInternals(AssetProvider assetProvider) { }
        public IEnumerable<IBodySubDataMod<GirlPartSubDefinition>> GetPartDataMods() => Enumerable.Empty<IBodySubDataMod<GirlPartSubDefinition>>();

        public void SetData(
            GirlExpressionSubDefinition def,
            GameDefinitionProvider gameDataProvider,
            AssetProvider assetProvider,
            GirlDefinition girlDef,
            GirlBodySubDefinition bodyDef)
        {
            if (def == null || bodyDef == null) return;
            def.expressionType = _data.ExpressionType;
            def.partIndexEyes = ResolveOptionalIndex(bodyDef.PartLookup, _data.EyesPartId);
            def.partIndexEyesGlow = ResolveOptionalIndex(bodyDef.PartLookup, _data.EyesGlowPartId);
            def.partIndexEyebrows = ResolveOptionalIndex(bodyDef.PartLookup, _data.EyebrowsPartId);
            def.partIndexMouthClosed = ResolveOptionalIndex(bodyDef.PartLookup, _data.MouthClosedPartId);
            def.partIndexMouthOpen = ResolveOptionalIndex(bodyDef.PartLookup, _data.MouthOpenPartId);
            def.eyesClosed = _data.EyesClosed;
            def.mouthOpen = _data.MouthOpen;
        }
    }

    private sealed class SpecialPartOverrideMod : DataMod, IBodySubDataMod<GirlSpecialPartSubDefinition>
    {
        private readonly GirlSpecialPartOverrideJson _data;

        public SpecialPartOverrideMod(GirlSpecialPartOverrideJson data, int priority)
            : base(data.Id, InsertStyle.append, priority)
        {
            _data = data;
        }

        public void RequestInternals(AssetProvider assetProvider) { }
        public IEnumerable<IBodySubDataMod<GirlPartSubDefinition>> GetPartDataMods() => Enumerable.Empty<IBodySubDataMod<GirlPartSubDefinition>>();

        public void SetData(
            GirlSpecialPartSubDefinition def,
            GameDefinitionProvider gameDataProvider,
            AssetProvider assetProvider,
            GirlDefinition girlDef,
            GirlBodySubDefinition bodyDef)
        {
            if (def == null || bodyDef == null) return;
            if (_data.Name != null) def.specialPartName = _data.Name;
            def.partIndexSpecial = ResolveOptionalIndex(bodyDef.PartLookup, _data.SpecialPartId);
            def.sortingPartType = _data.SortingPartType;
            def.animType = _data.AnimType;

            var exp = def.GetExpansion();
            exp.RequiredHairstyles = _data.RequiredHairstyles != null ? new List<RelativeId>(_data.RequiredHairstyles) : new List<RelativeId>();
            exp.RequiredOutfits = _data.RequiredOutfits != null ? new List<RelativeId>(_data.RequiredOutfits) : new List<RelativeId>();
        }
    }
}

/// <summary>
/// Reads and writes <see cref="GirlBodyPartsJson"/> files on disk and registers overrides with <see cref="ModInterface.DataMod"/>.
/// </summary>
public static class GirlFileManager
{
    public static void LoadFromDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories))
        {
            LoadFromFile(file);
        }
    }

    public static bool LoadFromFile(string file)
    {
        if (string.IsNullOrWhiteSpace(file) || !File.Exists(file))
        {
            return false;
        }

        try
        {
            var json = File.ReadAllText(file);
            var bodyPatch = DataSerializer.Deserialize<GirlBodyPartsJson>(json);
            if (bodyPatch == null)
            {
                ModInterface.Log.Warning($"DataLoader: Skipped empty character body file '{file}'.");
                return false;
            }

            ModPathUtility.CurrentJsonDirectory = Path.GetDirectoryName(file);
            try
            {
                ModInterface.DataMod.AddDataMod(bodyPatch.ToDataMod());
            }
            finally
            {
                ModPathUtility.CurrentJsonDirectory = null;
            }
            var count = (bodyPatch.Parts?.Count ?? 0)
                        + (bodyPatch.Outfits?.Count ?? 0)
                        + (bodyPatch.Hairstyles?.Count ?? 0)
                        + (bodyPatch.Expressions?.Count ?? 0)
                        + (bodyPatch.SpecialParts?.Count ?? 0)
                        + (bodyPatch.BodyProperties != null ? 1 : 0)
                        + (bodyPatch.Character != null ? 1 : 0);
            ModInterface.Log.Message($"DataLoader: Loaded character/body overrides for girl {bodyPatch.GirlId} body {bodyPatch.BodyId} ({count} entries) from '{file}'.");
            return true;
        }
        catch (Exception ex)
        {
            ModInterface.Log.Error($"DataLoader: Failed to load character body file '{file}': {ex}");
            return false;
        }
    }

    public static RelativeId? FindSpecialEffectId(UiDollSpecialEffect prefab)
    {
        if (prefab == null || ModInterface.GameData?.DollSpecialEffects == null) return null;
        foreach (var kv in ModInterface.GameData.DollSpecialEffects)
        {
            if (kv.Value == prefab) return kv.Key;
        }
        return null;
    }

    public static string SaveBodyOverridesToFile(
        GirlDefinition girl,
        RelativeId girlId,
        GirlBodySubDefinition body,
        RelativeId bodyId,
        bool saveCharacterProperties,
        bool saveBodyProperties,
        IEnumerable<int> editedPartIndices,
        IEnumerable<int> editedOutfitIndices,
        IEnumerable<int> editedHairstyleIndices,
        IEnumerable<int> editedExpressionIndices,
        IEnumerable<int> editedSpecialPartIndices,
        string directory)
    {
        if (girl == null) throw new ArgumentNullException(nameof(girl));
        if (body == null) throw new ArgumentNullException(nameof(body));
        if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));

        Directory.CreateDirectory(directory);
        var path = BuildFilePath(girl, girlId, body, bodyId, directory);

        GirlBodyPartsJson model = null;
        if (File.Exists(path))
        {
            try
            {
                model = DataSerializer.Deserialize<GirlBodyPartsJson>(File.ReadAllText(path));
            }
            catch
            {
                model = null;
            }
        }

        model ??= new GirlBodyPartsJson();
        model.GirlId = girlId;
        model.GirlName = girl.girlName;
        model.BodyId = bodyId;
        model.BodyName = body.BodyName;
        model.Parts ??= new List<GirlPartOffsetJson>();
        model.Outfits ??= new List<GirlOutfitOverrideJson>();
        model.Hairstyles ??= new List<GirlHairstyleOverrideJson>();
        model.Expressions ??= new List<GirlExpressionOverrideJson>();
        model.SpecialParts ??= new List<GirlSpecialPartOverrideJson>();

        var expansion = girl.GetExpansion();

        ModPathUtility.CurrentJsonDirectory = directory;
        try
        {
            if (saveCharacterProperties)
            {
                var defaultFxId = FindSpecialEffectId(girl.specialEffectPrefab);
                model.Character = new GirlCharacterOverrideJson
                {
                    GirlName = girl.girlName,
                    GirlNickName = girl.girlNickName,
                    GirlAge = girl.girlAge,
                    SpecialCharacter = girl.specialCharacter,
                    BossCharacter = girl.bossCharacter,
                    VoiceVolume = girl.voiceVolume,
                    SexVoiceVolume = girl.sexVoiceVolume,
                    FavoriteAffectionId = expansion?.FavAffection?.Id,
                    LeastFavoriteAffectionId = expansion?.LeastFavAffection?.Id,
                    TalkHandlerTypeName = expansion?.TalkHandler?.GetType().AssemblyQualifiedName,
                    DefaultSpecialEffectId = defaultFxId,
                    ClearDefaultSpecialEffect = girl.specialEffectPrefab == null,
                    BadFoodTypes = girl.badFoodTypes != null ? new List<ItemFoodType>(girl.badFoodTypes) : null,
                    HasAltStyles = girl.hasAltStyles,
                    AltStylesFlagName = girl.altStylesFlagName,
                    AltStylesCodeId = girl.altStylesCodeDefinition != null ? ModInterface.Data.GetDataId(girl.altStylesCodeDefinition) : null,
                    ClearAltStylesCode = girl.altStylesCodeDefinition == null,
                    UnlockStyleCodeId = girl.unlockStyleCodeDefinition != null ? ModInterface.Data.GetDataId(girl.unlockStyleCodeDefinition) : null,
                    ClearUnlockStyleCode = girl.unlockStyleCodeDefinition == null,
                    BaggageItemIds = girl.baggageItemDefs?.Where(x => x != null).Select(x => (RelativeId?)ModInterface.Data.GetDataId(x)).ToList(),
                    UniqueItemIds = girl.uniqueItemDefs?.Where(x => x != null).Select(x => (RelativeId?)ModInterface.Data.GetDataId(x)).ToList(),
                    ShoesItemIds = girl.shoesItemDefs?.Where(x => x != null).Select(x => (RelativeId?)ModInterface.Data.GetDataId(x)).ToList(),
                    FavQuestionAnswers = expansion?.FavQuestionIdToAnswerId?
                        .OrderBy(k => k.Key.SourceId).ThenBy(k => k.Key.LocalId)
                        .Select(k => new GirlFavAnswerOverrideJson { QuestionId = k.Key, AnswerId = k.Value })
                        .ToList(),
                    ReplaceFavAnswers = true,
                    FavQuestionResponseLines = BuildFavQuestionResponseLines(girlId, expansion),
                    HerQuestions = BuildHerQuestionOverrides(girl, girlId, expansion),
                    ReplaceHerQuestions = true,
                    DateGreetingLines = BuildDateGreetingLines(girlId, expansion)
                };
            }

        if (saveBodyProperties)
        {
            var bodyFxId = FindSpecialEffectId(body.SpecialEffectPrefab);
            model.BodyProperties = new GirlBodyPropertiesOverrideJson
            {
                BodyName = body.BodyName,
                Scale = body.Scale,
                SpecialEffectId = bodyFxId,
                ClearSpecialEffect = body.SpecialEffectPrefab == null,
                BreathEmitterPos = new Vector2Json(body.BreathEmitterPos),
                UpsetEmitterPos = new Vector2Json(body.UpsetEmitterPos),
                BackPos = new Vector2Json(body.BackPos),
                HeadPos = new Vector2Json(body.HeadPos),
                PartBodyId = TryGetOptionalId(body.PartLookup, body.PartIndexBody),
                PartNipplesId = TryGetOptionalId(body.PartLookup, body.PartIndexNipples),
                PartBlushLightId = TryGetOptionalId(body.PartLookup, body.PartIndexBlushLight),
                PartBlushHeavyId = TryGetOptionalId(body.PartLookup, body.PartIndexBlushHeavy),
                PartBlinkId = TryGetOptionalId(body.PartLookup, body.PartIndexBlink),
                PartMouthNeutralId = TryGetOptionalId(body.PartLookup, body.PartIndexMouthNeutral),
                PhonemePartIds = body.PartIndexesPhonemes?.Select(pIdx => TryGetOptionalId(body.PartLookup, pIdx)).ToList(),
                PhonemeTeethPartIds = body.PartIndexesPhonemesTeeth?.Select(pIdx => TryGetOptionalId(body.PartLookup, pIdx)).ToList(),
                DefaultExpressionId = TryGetOptionalId(expansion?.ExpressionLookup, body.DefaultExpressionIndex),
                FailureExpressionId = TryGetOptionalId(expansion?.ExpressionLookup, body.FailureExpressionIndex),
                DefaultHairstyleId = TryGetOptionalId(expansion?.HairstyleLookup, body.DefaultHairstyleIndex),
                DefaultOutfitId = TryGetOptionalId(expansion?.OutfitLookup, body.DefaultOutfitIndex),
                LocationStyles = body.LocationIdToOutfitId?
                    .Select(kv => new GirlLocationStyleOverrideJson
                    {
                        LocationId = kv.Key,
                        OutfitId = kv.Value?.OutfitId,
                        HairstyleId = kv.Value?.HairstyleId
                    }).ToList()
            };
        }

        // Merge Parts
        var partById = model.Parts.Where(p => p != null).ToDictionary(p => p.Id);
        var parts = body.Parts ?? girl.parts;
        if (parts != null && editedPartIndices != null)
        {
            foreach (var idx in editedPartIndices)
            {
                if (idx < 0 || idx >= parts.Count || parts[idx] == null) continue;
                var part = parts[idx];
                var id = GetId(body.PartLookup, idx);
                string spritePath = null;
                string spriteBundlePath = null;
                string spriteAssetName = null;
                if (part.sprite != null && ModAssetCatalog.TryGetSpriteOrigin(part.sprite, out var spOrigin))
                {
                    if (!string.IsNullOrEmpty(spOrigin.BundlePath))
                    {
                        spriteBundlePath = ModPathUtility.MakeRelativePath(directory, spOrigin.BundlePath);
                        spriteAssetName = spOrigin.AssetName ?? part.sprite.name;
                    }
                    else if (!string.IsNullOrEmpty(spOrigin.FullFilePath))
                    {
                        spritePath = ModPathUtility.MakeRelativePath(directory, spOrigin.FullFilePath);
                    }
                }
                partById[id] = new GirlPartOffsetJson
                {
                    Id = id,
                    PartType = part.partType,
                    PartName = part.partName,
                    X = part.x,
                    Y = part.y,
                    MirroredPartIndex = part.mirroredPartIndex,
                    AltPartIndex = part.altPartIndex,
                    MirroredPartId = TryGetOptionalId(body.PartLookup, part.mirroredPartIndex),
                    AltPartId = TryGetOptionalId(body.PartLookup, part.altPartIndex),
                    SpritePath = spritePath,
                    SpriteBundlePath = spriteBundlePath,
                    SpriteAssetName = spriteAssetName
                };
            }
        }
        model.Parts = partById.Values.OrderBy(p => p.Id.SourceId).ThenBy(p => p.Id.LocalId).ToList();

        // Merge Outfits
        var outfitById = model.Outfits.Where(o => o != null).ToDictionary(o => o.Id);
        var outfits = body.Outfits ?? girl.outfits;
        if (outfits != null && editedOutfitIndices != null)
        {
            foreach (var idx in editedOutfitIndices)
            {
                if (idx < 0 || idx >= outfits.Count || outfits[idx] == null) continue;
                var o = outfits[idx];
                var oExp = o.GetExpansion();
                var id = GetId(expansion?.OutfitLookup, idx);
                outfitById[id] = new GirlOutfitOverrideJson
                {
                    Id = id,
                    Name = o.outfitName,
                    OutfitPartId = TryGetOptionalId(body.PartLookup, o.partIndexOutfit),
                    PairHairstyleId = TryGetOptionalId(expansion?.HairstyleLookup, o.pairHairstyleIndex),
                    TightlyPaired = o.tightlyPaired,
                    HideNipples = o.hideNipples,
                    IsNSFW = oExp.IsNSFW,
                    IsCodeUnlocked = oExp.IsCodeUnlocked,
                    IsPurchased = oExp.IsPurchased,
                    HideSpecial = oExp.HideSpecial
                };
            }
        }
        model.Outfits = outfitById.Values.OrderBy(o => o.Id.SourceId).ThenBy(o => o.Id.LocalId).ToList();

        // Merge Hairstyles
        var hairById = model.Hairstyles.Where(h => h != null).ToDictionary(h => h.Id);
        var hairs = body.Hairstyles ?? girl.hairstyles;
        if (hairs != null && editedHairstyleIndices != null)
        {
            foreach (var idx in editedHairstyleIndices)
            {
                if (idx < 0 || idx >= hairs.Count || hairs[idx] == null) continue;
                var h = hairs[idx];
                var hExp = h.GetExpansion();
                var id = GetId(expansion?.HairstyleLookup, idx);
                hairById[id] = new GirlHairstyleOverrideJson
                {
                    Id = id,
                    Name = h.hairstyleName,
                    FrontHairPartId = TryGetOptionalId(body.PartLookup, h.partIndexFronthair),
                    BackHairPartId = TryGetOptionalId(body.PartLookup, h.partIndexBackhair),
                    PairOutfitId = TryGetOptionalId(expansion?.OutfitLookup, h.pairOutfitIndex),
                    TightlyPaired = h.tightlyPaired,
                    HideSpecials = h.hideSpecials,
                    IsNSFW = hExp.IsNSFW,
                    IsCodeUnlocked = hExp.IsCodeUnlocked,
                    IsPurchased = hExp.IsPurchased,
                    HideSpecial = hExp.HideSpecial
                };
            }
        }
        model.Hairstyles = hairById.Values.OrderBy(h => h.Id.SourceId).ThenBy(h => h.Id.LocalId).ToList();

        // Merge Expressions
        var exprById = model.Expressions.Where(e => e != null).ToDictionary(e => e.Id);
        var exprs = body.Expressions ?? girl.expressions;
        if (exprs != null && editedExpressionIndices != null)
        {
            foreach (var idx in editedExpressionIndices)
            {
                if (idx < 0 || idx >= exprs.Count || exprs[idx] == null) continue;
                var e = exprs[idx];
                var id = GetId(expansion?.ExpressionLookup, idx);
                exprById[id] = new GirlExpressionOverrideJson
                {
                    Id = id,
                    ExpressionType = e.expressionType,
                    EyesPartId = TryGetOptionalId(body.PartLookup, e.partIndexEyes),
                    EyesGlowPartId = TryGetOptionalId(body.PartLookup, e.partIndexEyesGlow),
                    EyebrowsPartId = TryGetOptionalId(body.PartLookup, e.partIndexEyebrows),
                    MouthClosedPartId = TryGetOptionalId(body.PartLookup, e.partIndexMouthClosed),
                    MouthOpenPartId = TryGetOptionalId(body.PartLookup, e.partIndexMouthOpen),
                    EyesClosed = e.eyesClosed,
                    MouthOpen = e.mouthOpen
                };
            }
        }
        model.Expressions = exprById.Values.OrderBy(e => e.Id.SourceId).ThenBy(e => e.Id.LocalId).ToList();

        // Merge Special Parts
        var spById = model.SpecialParts.Where(s => s != null).ToDictionary(s => s.Id);
        var specials = body.SpecialParts ?? girl.specialParts;
        if (specials != null && editedSpecialPartIndices != null)
        {
            foreach (var idx in editedSpecialPartIndices)
            {
                if (idx < 0 || idx >= specials.Count || specials[idx] == null) continue;
                var sp = specials[idx];
                var spExp = sp.GetExpansion();
                var id = GetId(body.SpecialPartLookup, idx);
                spById[id] = new GirlSpecialPartOverrideJson
                {
                    Id = id,
                    Name = sp.specialPartName,
                    SpecialPartId = TryGetOptionalId(body.PartLookup, sp.partIndexSpecial),
                    SortingPartType = sp.sortingPartType,
                    AnimType = sp.animType,
                    RequiredHairstyles = spExp.RequiredHairstyles != null ? new List<RelativeId>(spExp.RequiredHairstyles) : new List<RelativeId>(),
                    RequiredOutfits = spExp.RequiredOutfits != null ? new List<RelativeId>(spExp.RequiredOutfits) : new List<RelativeId>()
                };
            }
        }
        model.SpecialParts = spById.Values.OrderBy(s => s.Id.SourceId).ThenBy(s => s.Id.LocalId).ToList();

        File.WriteAllText(path, DataSerializer.Serialize(model));
        return path;
        }
        finally
        {
            ModPathUtility.CurrentJsonDirectory = null;
        }
    }

    private static List<GirlFavQuestionResponseOverrideJson> BuildFavQuestionResponseLines(
        RelativeId girlId,
        ExpandedGirlDefinition expansion)
    {
        if (expansion?.FavQuestionIdToAnswerId == null) return null;
        DialogTriggerLineSet favRespSet = null;
        try
        {
            var dt = ModInterface.GameData?.GetDialogTrigger(DialogTriggerId.FavQuestionResponse);
            if (dt != null && dt.GetExpansion().TryGetLineSet(dt, girlId, out var set))
            {
                favRespSet = set;
            }
        }
        catch { }

        if (favRespSet?.dialogLines == null) return null;
        var list = new List<GirlFavQuestionResponseOverrideJson>();
        foreach (var qId in expansion.FavQuestionIdToAnswerId.Keys.OrderBy(k => k.SourceId).ThenBy(k => k.LocalId))
        {
            if (ExpandedQuestionDefinition.DialogTriggerIndexes.TryGetIndex(qId, out var idx)
                && idx >= 0 && idx < favRespSet.dialogLines.Count
                && favRespSet.dialogLines[idx] != null)
            {
                list.Add(new GirlFavQuestionResponseOverrideJson
                {
                    QuestionId = qId,
                    ResponseLine = DialogLineJson.FromDefinition(favRespSet.dialogLines[idx])
                });
            }
        }
        return list;
    }

    private static List<GirlDateGreetingOverrideJson> BuildDateGreetingLines(
        RelativeId girlId,
        ExpandedGirlDefinition expansion)
    {
        if (expansion?.DateGreetingLocIdToDtIndex == null) return null;
        DialogTriggerLineSet dgSet = null;
        try
        {
            var dt = ModInterface.GameData?.GetDialogTrigger(DialogTriggerId.DateGreeting);
            if (dt != null && dt.GetExpansion().TryGetLineSet(dt, girlId, out var set))
            {
                dgSet = set;
            }
        }
        catch { }

        if (dgSet?.dialogLines == null) return null;
        var list = new List<GirlDateGreetingOverrideJson>();
        foreach (var locId in expansion.DateGreetingLocIdToDtIndex.Ids.OrderBy(k => k.SourceId).ThenBy(k => k.LocalId))
        {
            if (expansion.DateGreetingLocIdToDtIndex.TryGetIndex(locId, out var idx)
                && idx >= 0 && idx < dgSet.dialogLines.Count
                && dgSet.dialogLines[idx] != null)
            {
                list.Add(new GirlDateGreetingOverrideJson
                {
                    LocationId = locId,
                    GreetingLine = DialogLineJson.FromDefinition(dgSet.dialogLines[idx])
                });
            }
        }
        return list;
    }

    private static List<GirlHerQuestionOverrideJson> BuildHerQuestionOverrides(
        GirlDefinition girl,
        RelativeId girlId,
        ExpandedGirlDefinition expansion)
    {
        if (girl?.herQuestions == null) return null;

        DialogTriggerLineSet herQuestionSet = null;
        DialogTriggerLineSet goodRespSet = null;
        DialogTriggerLineSet badRespSet = null;
        try
        {
            var dt = ModInterface.GameData?.GetDialogTrigger(DialogTriggerId.HerQuestion);
            if (dt != null && dt.GetExpansion().TryGetLineSet(dt, girlId, out var set)) herQuestionSet = set;
            var gdt = ModInterface.GameData?.GetDialogTrigger(DialogTriggerId.HerQuestionGoodResponse);
            if (gdt != null && gdt.GetExpansion().TryGetLineSet(gdt, girlId, out var gset)) goodRespSet = gset;
            var bdt = ModInterface.GameData?.GetDialogTrigger(DialogTriggerId.HerQuestionBadResponse);
            if (bdt != null && bdt.GetExpansion().TryGetLineSet(bdt, girlId, out var bset)) badRespSet = bset;
        }
        catch { }

        var list = new List<GirlHerQuestionOverrideJson>();
        for (int i = 0; i < girl.herQuestions.Count; i++)
        {
            var q = girl.herQuestions[i];
            if (q == null) continue;
            var qId = GetId(expansion?.HerQuestionIdToIndex, i);
            var ansMap = expansion?.GetQuestionAnswerIndexMap(qId);
            var answers = new List<GirlHerQuestionAnswerOverrideJson>();
            if (q.answers != null)
            {
                for (int ai = 0; ai < q.answers.Count; ai++)
                {
                    var a = q.answers[ai];
                    if (a == null) continue;
                    RelativeId? aId = ai > 0 && ansMap != null && ansMap.TryGetId(ai, out var resolvedAnsId)
                        ? resolvedAnsId
                        : (ai > 0 ? new RelativeId(-1, ai) : null);

                    DialogLineJson respLine = null;
                    if (ai == 0 && goodRespSet?.dialogLines != null)
                    {
                        var gIdx = expansion != null && expansion.HerQuestionGoodResponseIdToDtIndex.TryGetIndex(qId, out var gi) ? gi : i;
                        if (gIdx >= 0 && gIdx < goodRespSet.dialogLines.Count && goodRespSet.dialogLines[gIdx] != null)
                        {
                            respLine = DialogLineJson.FromDefinition(goodRespSet.dialogLines[gIdx]);
                        }
                    }
                    else if (ai > 0 && badRespSet?.dialogLines != null && a.responseIndex >= 0 && a.responseIndex < badRespSet.dialogLines.Count && badRespSet.dialogLines[a.responseIndex] != null)
                    {
                        respLine = DialogLineJson.FromDefinition(badRespSet.dialogLines[a.responseIndex]);
                    }

                    answers.Add(new GirlHerQuestionAnswerOverrideJson
                    {
                        AnswerId = aId,
                        Text = a.answerText,
                        AltText = a.answerTextAlt,
                        HasAlt = a.hasAlt,
                        ResponseIndex = a.responseIndex,
                        ResponseLine = respLine
                    });
                }
            }

            string promptText = null;
            DialogLineJson promptLine = null;
            if (herQuestionSet?.dialogLines != null && i < herQuestionSet.dialogLines.Count && herQuestionSet.dialogLines[i] != null)
            {
                promptText = herQuestionSet.dialogLines[i].dialogText;
                promptLine = DialogLineJson.FromDefinition(herQuestionSet.dialogLines[i]);
            }

            list.Add(new GirlHerQuestionOverrideJson
            {
                QuestionId = qId,
                PromptText = promptText,
                PromptLine = promptLine,
                Answers = answers
            });
        }
        return list;
    }

    private static RelativeId GetId(IdIndexMap map, int idx)
        => map != null && map.TryGetId(idx, out var id) ? id : new RelativeId(-1, idx);

    private static RelativeId? TryGetOptionalId(IdIndexMap map, int idx)
        => idx < 0 ? null : GetId(map, idx);

    private static string BuildFilePath(
        GirlDefinition girl,
        RelativeId girlId,
        GirlBodySubDefinition body,
        RelativeId bodyId,
        string directory)
    {
        var gName = string.IsNullOrWhiteSpace(girl.girlName) ? $"girl_{girlId.SourceId}_{girlId.LocalId}" : girl.girlName;
        var bName = string.IsNullOrWhiteSpace(body.BodyName) ? $"body_{bodyId.SourceId}_{bodyId.LocalId}" : body.BodyName;
        var fileBase = $"{gName}_{bName}_{bodyId.SourceId}_{bodyId.LocalId}";
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            fileBase = fileBase.Replace(c, '_');
        }
        return Path.Combine(directory, fileBase + ".json");
    }
}
