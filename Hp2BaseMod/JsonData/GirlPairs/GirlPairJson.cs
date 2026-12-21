using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.GirlPairs;

public class GirlPairJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public RelativeId? GirlDefinitionOneId { get; set; }
    public RelativeId? GirlDefinitionTwoId { get; set; }
    public List<RelativeId?> GirlDefinitionIds { get; set; }
    public List<RelativeId?> SexLocationPoolIds { get; set; }

    public bool? SpecialPair { get; set; }
    public RelativeId? PhotoDefinitionId { get; set; }
    public bool? IntroductionPair { get; set; }
    public bool? IntroSidesFlipped { get; set; }
    public bool? HasMeetingStyleOne { get; set; }
    public bool? HasMeetingStyleTwo { get; set; }

    public RelativeId? MeetingLocationDefinitionId { get; set; }
    public RelativeId? SexLocationDefinitionId { get; set; }
    public ClockDaytimeType? SexDayTime { get; set; }

    public GirlStyleInfo MeetingStyleGirlOne { get; set; }
    public GirlStyleInfo MeetingStyleGirlTwo { get; set; }
    public GirlStyleInfo SexStyleGirlOne { get; set; }
    public GirlStyleInfo SexStyleGirlTwo { get; set; }

    public RelativeId? IntroRelationshipCutsceneId { get; set; }
    public RelativeId? AttractRelationshipCutsceneId { get; set; }
    public RelativeId? PreSexRelationshipCutsceneId { get; set; }
    public RelativeId? PostSexRelationshipCutsceneId { get; set; }

    public RelativeId? SuccessCutsceneId { get; set; }
    public RelativeId? FailureCutsceneId { get; set; }
    public RelativeId? CompatibleSuccessCutsceneId { get; set; }
    public RelativeId? AttractSuccessCutsceneId { get; set; }
    public RelativeId? BonusNewRoundCutsceneId { get; set; }
    public RelativeId? BonusSuccessCutsceneId { get; set; }

    public GirlPairJson() { }

    public static GirlPairJson FromDefinition(GirlPairDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        var exp = def.GetExpansion();

        RelativeId? RelAt(int idx) => def.relationshipCutsceneDefinitions != null && idx < def.relationshipCutsceneDefinitions.Count
            ? GameDataJsonUtility.GetIdOrNull(def.relationshipCutsceneDefinitions[idx], modData)
            : null;

        var ps = exp?.PairStyle;
        var g1Style = new GirlStyleInfo(new RelativeId(-1, (int)def.meetingStyleTypeOne));
        var g2Style = new GirlStyleInfo(new RelativeId(-1, (int)def.meetingStyleTypeTwo));
        var s1Style = new GirlStyleInfo(new RelativeId(-1, (int)def.sexStyleTypeOne));
        var s2Style = new GirlStyleInfo(new RelativeId(-1, (int)def.sexStyleTypeTwo));

        if (ps != null)
        {
            if (ps.MeetingGirlOne != null) g1Style = new GirlStyleInfo { HairstyleId = ps.MeetingGirlOne.HairstyleId, OutfitId = ps.MeetingGirlOne.OutfitId };
            if (ps.MeetingGirlTwo != null) g2Style = new GirlStyleInfo { HairstyleId = ps.MeetingGirlTwo.HairstyleId, OutfitId = ps.MeetingGirlTwo.OutfitId };
            if (ps.SexGirlOne != null) s1Style = new GirlStyleInfo { HairstyleId = ps.SexGirlOne.HairstyleId, OutfitId = ps.SexGirlOne.OutfitId };
            if (ps.SexGirlTwo != null) s2Style = new GirlStyleInfo { HairstyleId = ps.SexGirlTwo.HairstyleId, OutfitId = ps.SexGirlTwo.OutfitId };
        }

        RelativeId? NormalizeCutsceneId(RelativeId id) => id == RelativeId.Default ? null : id;

        var girls = exp?.GetGirls();
        return new GirlPairJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            GirlDefinitionOneId = GameDataJsonUtility.GetIdOrNull(def.girlDefinitionOne, modData),
            GirlDefinitionTwoId = GameDataJsonUtility.GetIdOrNull(def.girlDefinitionTwo, modData),
            GirlDefinitionIds = girls?.Select(g => GameDataJsonUtility.GetIdOrNull(g, modData)).Where(x => x.HasValue).ToList(),
            SexLocationPoolIds = exp?.SexLocationPool?.Select(l => GameDataJsonUtility.GetIdOrNull(l, modData)).Where(x => x.HasValue).ToList(),
            SpecialPair = def.specialPair,
            PhotoDefinitionId = GameDataJsonUtility.GetIdOrNull(def.photoDefinition, modData),
            IntroductionPair = def.introductionPair,
            IntroSidesFlipped = def.introSidesFlipped,
            HasMeetingStyleOne = def.hasMeetingStyleOne,
            HasMeetingStyleTwo = def.hasMeetingStyleTwo,
            MeetingLocationDefinitionId = GameDataJsonUtility.GetIdOrNull(def.meetingLocationDefinition, modData),
            SexLocationDefinitionId = GameDataJsonUtility.GetIdOrNull(def.sexLocationDefinition, modData),
            SexDayTime = def.sexDaytime,
            MeetingStyleGirlOne = g1Style,
            MeetingStyleGirlTwo = g2Style,
            SexStyleGirlOne = s1Style,
            SexStyleGirlTwo = s2Style,
            IntroRelationshipCutsceneId = RelAt(0),
            AttractRelationshipCutsceneId = RelAt(1),
            PreSexRelationshipCutsceneId = RelAt(2),
            PostSexRelationshipCutsceneId = RelAt(3),
            SuccessCutsceneId = exp != null ? NormalizeCutsceneId(exp.CutsceneNormalSuccessId) : null,
            FailureCutsceneId = exp != null ? NormalizeCutsceneId(exp.CutsceneNormalFailureId) : null,
            CompatibleSuccessCutsceneId = exp != null ? NormalizeCutsceneId(exp.CutsceneNormalCompatibleSuccessId) : null,
            AttractSuccessCutsceneId = exp != null ? NormalizeCutsceneId(exp.CutsceneNormalAttractedSuccessId) : null,
            BonusNewRoundCutsceneId = exp != null ? NormalizeCutsceneId(exp.CutsceneNormalBonusNewRoundId) : null,
            BonusSuccessCutsceneId = exp != null ? NormalizeCutsceneId(exp.CutsceneNormalBonusSuccessId) : null
        };
    }

    public IGirlPairDataMod ToDataMod() => new GirlPairMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<GirlPairJson>(dir, "GirlPair", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded GirlPair {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(GirlPairDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        var model = FromDefinition(def);
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"girlpair_{model.Id.SourceId}_{model.Id.LocalId}_{def.name}");
    }

    private sealed class GirlPairMod : Hp2BaseMod.GameDataInfo.DataMod, IGirlPairDataMod
    {
        private readonly GirlPairJson _src;

        public GirlPairMod(GirlPairJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public PairStyleInfo GetStyles() => new()
        {
            MeetingGirlOne = _src.MeetingStyleGirlOne,
            MeetingGirlTwo = _src.MeetingStyleGirlTwo,
            SexGirlOne = _src.SexStyleGirlOne,
            SexGirlTwo = _src.SexStyleGirlTwo
        };

        public void SetData(GirlPairDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.specialPair, _src.SpecialPair);
            ValidatedSet.SetValue(ref def.introductionPair, _src.IntroductionPair);
            ValidatedSet.SetValue(ref def.introSidesFlipped, _src.IntroSidesFlipped);
            ValidatedSet.SetValue(ref def.hasMeetingStyleOne, _src.HasMeetingStyleOne);
            ValidatedSet.SetValue(ref def.hasMeetingStyleTwo, _src.HasMeetingStyleTwo);
            ValidatedSet.SetValue(ref def.sexDaytime, _src.SexDayTime);

            ValidatedSet.SetValue(ref def.girlDefinitionOne, gameData.GetGirl(_src.GirlDefinitionOneId), InsertStyle);
            ValidatedSet.SetValue(ref def.girlDefinitionTwo, gameData.GetGirl(_src.GirlDefinitionTwoId), InsertStyle);
            ValidatedSet.SetValue(ref def.photoDefinition, gameData.GetPhoto(_src.PhotoDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.meetingLocationDefinition, gameData.GetLocation(_src.MeetingLocationDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.sexLocationDefinition, gameData.GetLocation(_src.SexLocationDefinitionId), InsertStyle);

            ValidatedSet.SetListValue(ref def.relationshipCutsceneDefinitions,
                new[]
                {
                    gameData.GetCutscene(_src.IntroRelationshipCutsceneId),
                    gameData.GetCutscene(_src.AttractRelationshipCutsceneId),
                    gameData.GetCutscene(_src.PreSexRelationshipCutsceneId),
                    gameData.GetCutscene(_src.PostSexRelationshipCutsceneId)
                },
                InsertStyle);

            var exp = def.GetExpansion();

            if (_src.GirlDefinitionIds != null)
            {
                var resolved = _src.GirlDefinitionIds
                    .Select(id => gameData.GetGirl(id))
                    .Where(g => g != null)
                    .ToList();
                exp.SetGirls(resolved);
                if (resolved.Count > 0) def.girlDefinitionOne ??= resolved[0];
                if (resolved.Count > 1) def.girlDefinitionTwo ??= resolved[1];
            }

            if (_src.SexLocationPoolIds != null)
            {
                ValidatedSet.SetListValue(ref exp.SexLocationPool,
                    _src.SexLocationPoolIds.Select(gameData.GetLocation).Where(l => l != null),
                    InsertStyle);
            }

            exp.PairStyle ??= new PairStyleInfo();
            GetStyles().SetData(ref exp.PairStyle);

            exp.CutsceneNormalSuccessId = _src.SuccessCutsceneId ?? RelativeId.Default;
            exp.CutsceneNormalFailureId = _src.FailureCutsceneId ?? RelativeId.Default;
            exp.CutsceneNormalCompatibleSuccessId = _src.CompatibleSuccessCutsceneId ?? RelativeId.Default;
            exp.CutsceneNormalAttractedSuccessId = _src.AttractSuccessCutsceneId ?? RelativeId.Default;
            exp.CutsceneNormalBonusNewRoundId = _src.BonusNewRoundCutsceneId ?? RelativeId.Default;
            exp.CutsceneNormalBonusSuccessId = _src.BonusSuccessCutsceneId ?? RelativeId.Default;
        }

        public void RequestInternals(AssetProvider assetProvider) { }
    }
}
