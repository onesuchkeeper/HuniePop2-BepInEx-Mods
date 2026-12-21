using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using HpuCutscenes = HuniePopUltimate.Cutscenes;
using HpuGirls = HuniePopUltimate.Girls;

namespace ExtraPairs.Pair;

/// <summary>
/// Registers the Tiffany x Audrey girl pair and its photo definition.
/// </summary>
internal static class TiffanyAudreyRegistrar
{
    public static void RegisterDataMods(AssetLoader assets)
    {
        var photoMod = new PhotoDataMod(Ids.Photos.TiffanyAudrey, InsertStyle.replace)
        {
            HasAlts = false
        };

        var bigCensored = assets.TryCreateSpriteInfo("photo_tiffany_audrey_big_censored");
        var bigUncensored = assets.TryCreateSpriteInfo("photo_tiffany_audrey_big_uncensored");
        var bigWet = assets.TryCreateSpriteInfo("photo_tiffany_audrey_big_wet");
        var thumbCensored = assets.TryCreateSpriteInfo("photo_tiffany_audrey_thumb_censored");
        var thumbUncensored = assets.TryCreateSpriteInfo("photo_tiffany_audrey_thumb_uncensored");
        var thumbWet = assets.TryCreateSpriteInfo("photo_tiffany_audrey_thumb_wet");

        if (bigCensored != null) photoMod.BigPhotoCensored = bigCensored;
        if (bigUncensored != null) photoMod.BigPhotoUncensored = bigUncensored;
        if (bigWet != null) photoMod.BigPhotoWet = bigWet;
        if (thumbCensored != null) photoMod.ThumbnailCensored = thumbCensored;
        if (thumbUncensored != null) photoMod.ThumbnailUncensored = thumbUncensored;
        if (thumbWet != null) photoMod.ThumbnailWet = thumbWet;

        ModInterface.DataMod.AddDataMod(photoMod);

        ModInterface.DataMod.AddDataMod(new GirlPairDataMod(Ids.Pairs.TiffanyAudrey, InsertStyle.replace)
        {
            GirlDefinitionOneID = HpuGirls.Tiffany,
            GirlDefinitionTwoID = HpuGirls.Audrey,
            SpecialPair = false,
            IntroductionPair = false,
            IntroSidesFlipped = false,
            PhotoDefinitionID = Ids.Photos.TiffanyAudrey,

            MeetingLocationDefinitionID = LocationId.Airport,
            HasMeetingStyleOne = true,
            HasMeetingStyleTwo = true,

            SexLocationDefinitionID = LocationId.RooftopLounge,
            SexDayTime = ClockDaytimeType.EVENING,

            Styles = new PairStyleInfo
            {
                MeetingGirlOne = new GirlStyleInfo(StyleId.Relaxing),
                MeetingGirlTwo = new GirlStyleInfo(StyleId.Relaxing),
                SexGirlOne = new GirlStyleInfo(StyleId.Sexy),
                SexGirlTwo = new GirlStyleInfo(StyleId.Sexy)
            },

            IntroRelationshipCutsceneDefinitionID = Ids.Cutscenes.TiffanyAudreyIntro,
            AttractRelationshipCutsceneDefinitionID = Ids.Cutscenes.TiffanyAudreyAttract,
            PreSexRelationshipCutsceneDefinitionID = Ids.Cutscenes.TiffanyAudreyPreSex,
            PostSexRelationshipCutsceneDefinitionID = Ids.Cutscenes.TiffanyAudreyPostSex,

            SuccessCutsceneDefinitionID = new RelativeId(-1, 2),
            FailureCutsceneDefinitionID = new RelativeId(-1, 3),
            CompatibleSuccessCutsceneDefinitionID = new RelativeId(-1, 106),
            AttractSuccessCutsceneDefinitionID = HpuCutscenes.SuccessAttracted,
            BonusNewRoundCutsceneDefinitionID = new RelativeId(-1, 9),
            BonusSuccessCutsceneDefinitionID = HpuCutscenes.BonusRoundSuccess
        });
    }
}
