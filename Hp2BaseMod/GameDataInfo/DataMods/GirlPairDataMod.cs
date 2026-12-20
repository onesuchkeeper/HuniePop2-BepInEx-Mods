// Hp2BaseMod 2021, By OneSuchKeeper

using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.GameDataInfo
{
    /// <summary>
    /// Information to make a <see cref="GirlPairDefinition"/>.
    /// </summary>
    public class GirlPairDataMod : DataMod, IGirlPairDataMod
    {
        public RelativeId? GirlDefinitionOneID;

        public RelativeId? GirlDefinitionTwoID;

        /// <summary>
        /// Ordered list of involved girl ids (supports any number of girls). When set alongside
        /// <see cref="GirlDefinitionOneID"/>/<see cref="GirlDefinitionTwoID"/>, overrides the expansion's participant list.
        /// </summary>
        public List<RelativeId?> GirlDefinitionIDs;

        /// <summary>
        /// Optional pool of sex date location ids for this pairing.
        /// </summary>
        public List<RelativeId?> SexLocationPoolIDs;

        /// <summary>
        /// Optional custom UI provider for this pairing.
        /// </summary>
        public IGirlPairUiProvider UiProvider;

        public bool? SpecialPair;

        public RelativeId? PhotoDefinitionID;

        public bool? IntroductionPair;

        public bool? IntroSidesFlipped;

        public bool? HasMeetingStyleOne;

        public bool? HasMeetingStyleTwo;

        public RelativeId? MeetingLocationDefinitionID;

        public ClockDaytimeType? SexDayTime;

        public PairStyleInfo Styles;

        public RelativeId? SexLocationDefinitionID;

        public RelativeId? IntroRelationshipCutsceneDefinitionID;

        public RelativeId? SuccessCutsceneDefinitionID;

        public RelativeId? FailureCutsceneDefinitionID;

        public RelativeId? CompatibleSuccessCutsceneDefinitionID;

        public RelativeId? AttractSuccessCutsceneDefinitionID;

        public RelativeId? BonusNewRoundCutsceneDefinitionID;

        public RelativeId? BonusSuccessCutsceneDefinitionID;

        public RelativeId? AttractRelationshipCutsceneDefinitionID;

        public RelativeId? PreSexRelationshipCutsceneDefinitionID;

        public RelativeId? PostSexRelationshipCutsceneDefinitionID;

        /// <inheritdoc/>
        public GirlPairDataMod() { }

        public GirlPairDataMod(RelativeId id, InsertStyle insertStyle, int loadPriority = 0)
            : base(id, insertStyle, loadPriority)
        {
        }

        internal GirlPairDataMod(GirlPairDefinition def)
            : base(new RelativeId(def), InsertStyle.replace, 0)
        {
            GirlDefinitionOneID = new RelativeId(def.girlDefinitionOne);
            GirlDefinitionTwoID = new RelativeId(def.girlDefinitionTwo);
            HasMeetingStyleOne = def.hasMeetingStyleOne;
            HasMeetingStyleTwo = def.hasMeetingStyleTwo;
            IntroductionPair = def.introductionPair;
            IntroSidesFlipped = def.introSidesFlipped;
            MeetingLocationDefinitionID = new RelativeId(def.meetingLocationDefinition);

            PhotoDefinitionID = new RelativeId(def.photoDefinition);

            var cutsceneIt = def.relationshipCutsceneDefinitions.GetEnumerator();
            cutsceneIt.MoveNext();
            IntroRelationshipCutsceneDefinitionID = new RelativeId(cutsceneIt.Current);
            cutsceneIt.MoveNext();
            AttractRelationshipCutsceneDefinitionID = new RelativeId(cutsceneIt.Current);
            cutsceneIt.MoveNext();
            PreSexRelationshipCutsceneDefinitionID = new RelativeId(cutsceneIt.Current);
            cutsceneIt.MoveNext();
            PostSexRelationshipCutsceneDefinitionID = new RelativeId(cutsceneIt.Current);

            SexDayTime = def.sexDaytime;
            SexLocationDefinitionID = new RelativeId(def.sexLocationDefinition);

            SpecialPair = def.specialPair;

            Styles = new PairStyleInfo()
            {
                MeetingGirlOne = new GirlStyleInfo() { 
                    HairstyleId = new RelativeId(-1, (int)def.meetingStyleTypeOne), 
                    OutfitId = new RelativeId(-1, (int)def.meetingStyleTypeOne) 
                },
                MeetingGirlTwo = new GirlStyleInfo() { 
                    HairstyleId = new RelativeId(-1, (int)def.meetingStyleTypeTwo), 
                    OutfitId = new RelativeId(-1, (int)def.meetingStyleTypeTwo) 
                },
                SexGirlOne = new GirlStyleInfo() { 
                    HairstyleId = new RelativeId(-1, (int)def.sexStyleTypeOne), 
                    OutfitId = new RelativeId(-1, (int)def.sexStyleTypeOne) 
                },
                SexGirlTwo = new GirlStyleInfo() { 
                    HairstyleId = new RelativeId(-1, (int)def.sexStyleTypeTwo), 
                    OutfitId = new RelativeId(-1, (int)def.sexStyleTypeTwo) 
                }
            };
        }

        /// <inheritdoc/>
        public void SetData(GirlPairDefinition def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.introductionPair, IntroductionPair);
            ValidatedSet.SetValue(ref def.introSidesFlipped, IntroSidesFlipped);
            ValidatedSet.SetValue(ref def.sexDaytime, SexDayTime);
            ValidatedSet.SetValue(ref def.specialPair, SpecialPair);
            ValidatedSet.SetValue(ref def.hasMeetingStyleOne, HasMeetingStyleOne);
            ValidatedSet.SetValue(ref def.hasMeetingStyleTwo, HasMeetingStyleTwo);

            ValidatedSet.SetValue(ref def.girlDefinitionOne, (GirlDefinition)gameDataProvider.GetDefinition(GameDataType.Girl, GirlDefinitionOneID), InsertStyle);
            ValidatedSet.SetValue(ref def.girlDefinitionTwo, (GirlDefinition)gameDataProvider.GetDefinition(GameDataType.Girl, GirlDefinitionTwoID), InsertStyle);
            ValidatedSet.SetValue(ref def.meetingLocationDefinition, (LocationDefinition)gameDataProvider.GetDefinition(GameDataType.Location, MeetingLocationDefinitionID), InsertStyle);
            ValidatedSet.SetValue(ref def.photoDefinition, (PhotoDefinition)gameDataProvider.GetDefinition(GameDataType.Photo, PhotoDefinitionID), InsertStyle);
            ValidatedSet.SetValue(ref def.sexLocationDefinition, (LocationDefinition)gameDataProvider.GetDefinition(GameDataType.Location, SexLocationDefinitionID), InsertStyle);

            ValidatedSet.SetListValue(ref def.relationshipCutsceneDefinitions,
                                      [ gameDataProvider.GetCutscene(IntroRelationshipCutsceneDefinitionID),
                                              gameDataProvider.GetCutscene(AttractRelationshipCutsceneDefinitionID),
                                              gameDataProvider.GetCutscene(PreSexRelationshipCutsceneDefinitionID),
                                              gameDataProvider.GetCutscene(PostSexRelationshipCutsceneDefinitionID)],
                                      InsertStyle);

            var expansion = def.GetExpansion();

            if (GirlDefinitionIDs != null)
            {
                var resolvedGirls = GirlDefinitionIDs
                    .Select(id => (GirlDefinition)gameDataProvider.GetDefinition(GameDataType.Girl, id))
                    .Where(g => g != null)
                    .ToList();

                expansion.SetGirls(resolvedGirls);

                if (GirlDefinitionOneID == null && def.girlDefinitionOne == null && resolvedGirls.Count > 0)
                {
                    def.girlDefinitionOne = resolvedGirls[0];
                }

                if (GirlDefinitionTwoID == null && def.girlDefinitionTwo == null && resolvedGirls.Count > 1)
                {
                    def.girlDefinitionTwo = resolvedGirls[1];
                }
            }

            if (SexLocationPoolIDs != null)
            {
                ValidatedSet.SetListValue(
                    ref expansion.SexLocationPool,
                    SexLocationPoolIDs.Select(gameDataProvider.GetLocation).Where(l => l != null),
                    InsertStyle);
            }

            if (UiProvider != null)
            {
                expansion.UiProvider = UiProvider;
            }
            ValidatedSet.SetValue(ref expansion.CutsceneNormalCompatibleSuccessId, CompatibleSuccessCutsceneDefinitionID);
            ValidatedSet.SetValue(ref expansion.CutsceneNormalAttractedSuccessId, AttractSuccessCutsceneDefinitionID);
            ValidatedSet.SetValue(ref expansion.CutsceneNormalBonusNewRoundId, BonusNewRoundCutsceneDefinitionID);
            ValidatedSet.SetValue(ref expansion.CutsceneNormalBonusSuccessId, BonusSuccessCutsceneDefinitionID);
            ValidatedSet.SetValue(ref expansion.CutsceneNormalFailureId, FailureCutsceneDefinitionID);
            ValidatedSet.SetValue(ref expansion.CutsceneNormalSuccessId, SuccessCutsceneDefinitionID);
        }

        public PairStyleInfo GetStyles() => Styles;

        /// <inheritdoc/>
        public void RequestInternals(AssetProvider assetProvider)
        {
        }
    }
}
