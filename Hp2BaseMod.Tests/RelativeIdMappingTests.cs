using System;
using System.Collections.Generic;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.JsonData.Girls;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Serialization;
using Hp2BaseMod.Utility;
using Newtonsoft.Json;
using Xunit;

namespace Hp2BaseMod.Tests;

public class RelativeIdMappingTests
{
    private sealed class TestTalkHandler : IGirlTalkHandler
    {
        public TalkWithType SelectTalkType(PlayerFileGirl playerFileGirl) => default;
        public ItemDefinition GetBaggageItem(PlayerFileGirl playerFileGirl) => null;
    }

    private sealed class DictResolver : ISourceIdResolver
    {
        private readonly Dictionary<int, string> _idToGuid = new();
        private readonly Dictionary<string, int> _guidToId = new(StringComparer.OrdinalIgnoreCase);

        public DictResolver(params (int id, string guid)[] entries)
        {
            _idToGuid[-1] = "HP2";
            _guidToId["HP2"] = -1;
            foreach (var (id, guid) in entries)
            {
                _idToGuid[id] = guid;
                _guidToId[guid] = id;
            }
        }

        public string GetSourceGuid(int sourceId) => _idToGuid[sourceId];
        public int GetSourceId(string sourceGuid) => _guidToId[sourceGuid];
    }

    [Fact]
    public void SerializeAndDeserialize_RemapsAssumedSourceIdsToRuntimeIds()
    {
        var writeResolver = new DictResolver(
            (5, "com.example.modA"),
            (12, "com.example.modB"));

        var cutscene = new CutsceneJson
        {
            Id = new RelativeId(5, 101),
            Name = "test_cutscene",
            InsertStyle = InsertStyle.replace,
            CleanUpType = CutsceneCleanUpType.FULL,
            Steps = new List<CutsceneStepJson>
            {
                new()
                {
                    StepType = CutsceneStepType.DIALOG_LINE,
                    TargetGirlDefinitionId = new RelativeId(-1, 3),
                    DialogLine = new DialogLineJson
                    {
                        DialogText = "Hello▸▸ world",
                        StartExpression = new DialogLineExpressionJson
                        {
                            ExpressionType = GirlExpressionType.EXCITED,
                            EyesClosed = false,
                            PercentRead = 0f
                        }
                    }
                },
                new()
                {
                    StepType = CutsceneStepType.GAME_ACTION,
                    LogicAction = new LogicActionJson
                    {
                        Type = LogicActionType.START_CUTSCENE,
                        CutsceneDefinitionId = new RelativeId(12, 7),
                        LocationDefinitionId = new RelativeId(5, 2)
                    }
                },
                new()
                {
                    StepType = CutsceneStepType.BRANCH,
                    Branches = new List<CutsceneBranchJson>
                    {
                        new()
                        {
                            CutsceneDefinitionId = new RelativeId(12, 99),
                            Conditions = new List<LogicConditionJson>
                            {
                                new()
                                {
                                    Type = LogicConditionType.LOCATION,
                                    ItemDefinitionId = new RelativeId(5, 44)
                                }
                            }
                        }
                    }
                }
            }
        };

        var json = DataSerializer.Serialize(cutscene, writeResolver);

        // Read back on a different runtime where modA=42 and modB=77
        var readResolver = new DictResolver(
            (42, "com.example.modA"),
            (77, "com.example.modB"));

        var doc = DataSerializer.DeserializeDocument<CutsceneJson>(json, readResolver);

        Assert.Equal("HP2", doc.Sources[-1]);
        Assert.Equal("com.example.modA", doc.Sources[0]);
        Assert.Equal("com.example.modB", doc.Sources[1]);

        Assert.Equal(new RelativeId(42, 101), doc.Data.Id);
        Assert.Equal(new RelativeId(-1, 3), doc.Data.Steps[0].TargetGirlDefinitionId);
        Assert.Equal(new RelativeId(77, 7), doc.Data.Steps[1].LogicAction.CutsceneDefinitionId);
        Assert.Equal(new RelativeId(42, 2), doc.Data.Steps[1].LogicAction.LocationDefinitionId);
        Assert.Equal(new RelativeId(77, 99), doc.Data.Steps[2].Branches[0].CutsceneDefinitionId);
        Assert.Equal(new RelativeId(42, 44), doc.Data.Steps[2].Branches[0].Conditions[0].ItemDefinitionId);
    }

    [Fact]
    public void Deserialize_ThrowsWhenAssumedSourceMissingFromSourcesMap()
    {
        var json = """
        {
          "Sources": { "-1": "HP2" },
          "Data": { "Id": "99.1", "Name": "broken" }
        }
        """;

        var resolver = new DictResolver();
        Assert.Throws<JsonSerializationException>(() => DataSerializer.Deserialize<CutsceneJson>(json, resolver));
    }

    [Fact]
    public void GirlBodyPartsJson_RemapsSourcesAndBuildsDataMod()
    {
        var writeResolver = new DictResolver(
            (3, "com.example.girlMod"),
            (8, "com.example.outfitMod"));

        var patch = new GirlBodyPartsJson
        {
            GirlId = new RelativeId(3, 2),
            GirlName = "Tiffany",
            BodyId = new RelativeId(3, 0),
            BodyName = "HuniePop 1",
            Parts = new List<GirlPartOffsetJson>
            {
                new()
                {
                    Id = new RelativeId(8, 17),
                    PartType = GirlPartType.EYES,
                    PartName = "eyes_happy",
                    X = 123,
                    Y = -45
                }
            },
            Outfits = new List<GirlOutfitOverrideJson>
            {
                new()
                {
                    Id = new RelativeId(8, 1),
                    Name = "Summer Dress",
                    OutfitPartId = new RelativeId(8, 20),
                    PairHairstyleId = new RelativeId(3, 2),
                    HideNipples = true,
                    IsNSFW = true,
                    IsCodeUnlocked = true
                }
            },
            Hairstyles = new List<GirlHairstyleOverrideJson>
            {
                new()
                {
                    Id = new RelativeId(3, 2),
                    Name = "Ponytail",
                    FrontHairPartId = new RelativeId(8, 21),
                    BackHairPartId = null,
                    HideSpecials = true,
                    IsPurchased = true
                }
            },
            Expressions = new List<GirlExpressionOverrideJson>
            {
                new()
                {
                    Id = new RelativeId(-1, 0),
                    ExpressionType = GirlExpressionType.EXCITED,
                    EyesPartId = new RelativeId(8, 17),
                    EyesClosed = true
                }
            },
            SpecialParts = new List<GirlSpecialPartOverrideJson>
            {
                new()
                {
                    Id = new RelativeId(3, 4),
                    Name = "Wings",
                    SpecialPartId = new RelativeId(8, 30),
                    RequiredHairstyles = new List<RelativeId> { new(3, 2) },
                    RequiredOutfits = new List<RelativeId> { new(8, 1) }
                }
            },
            Character = new GirlCharacterOverrideJson
            {
                GirlName = "Tiffany (Mod)",
                FavoriteAffectionId = new RelativeId(8, 2),
                LeastFavoriteAffectionId = new RelativeId(-1, 3),
                TalkHandlerTypeName = typeof(TestTalkHandler).AssemblyQualifiedName,
                DefaultSpecialEffectId = new RelativeId(8, 9),
                AltStylesCodeId = new RelativeId(8, 12),
                FavQuestionAnswers = new List<GirlFavAnswerOverrideJson>
                {
                    new() { QuestionId = new RelativeId(3, 10), AnswerId = new RelativeId(8, 4) }
                },
                ReplaceFavAnswers = true,
                HerQuestions = new List<GirlHerQuestionOverrideJson>
                {
                    new()
                    {
                        QuestionId = new RelativeId(3, 15),
                        PromptText = "Favorite color?",
                        Answers = new List<GirlHerQuestionAnswerOverrideJson>
                        {
                            new() { Text = "Pink" },
                            new() { AnswerId = new RelativeId(8, 1), Text = "Blue", ResponseIndex = 2 }
                        }
                    }
                }
            },
            BodyProperties = new GirlBodyPropertiesOverrideJson
            {
                BodyName = "HuniePop 1",
                Scale = 1.15f,
                DefaultOutfitId = new RelativeId(8, 1),
                SpecialEffectId = new RelativeId(8, 9),
                LocationStyles = new List<GirlLocationStyleOverrideJson>
                {
                    new()
                    {
                        LocationId = new RelativeId(3, 5),
                        OutfitId = new RelativeId(8, 1),
                        HairstyleId = new RelativeId(3, 2)
                    }
                }
            }
        };

        var json = DataSerializer.Serialize(patch, writeResolver);

        var readResolver = new DictResolver(
            (21, "com.example.girlMod"),
            (54, "com.example.outfitMod"));

        var doc = DataSerializer.DeserializeDocument<GirlBodyPartsJson>(json, readResolver);
        Assert.Equal("com.example.girlMod", doc.Sources[0]);
        Assert.Equal("com.example.outfitMod", doc.Sources[1]);
        Assert.Equal(new RelativeId(21, 2), doc.Data.GirlId);
        Assert.Equal(new RelativeId(21, 0), doc.Data.BodyId);
        Assert.Single(doc.Data.Parts);
        Assert.Equal(new RelativeId(54, 17), doc.Data.Parts[0].Id);
        Assert.Equal(123, doc.Data.Parts[0].X);
        Assert.Equal(-45, doc.Data.Parts[0].Y);
        Assert.Equal(new RelativeId(54, 20), doc.Data.Outfits[0].OutfitPartId);
        Assert.Equal(new RelativeId(21, 2), doc.Data.Outfits[0].PairHairstyleId);
        Assert.True(doc.Data.Outfits[0].IsNSFW);
        Assert.True(doc.Data.Outfits[0].IsCodeUnlocked);
        Assert.Null(doc.Data.Hairstyles[0].BackHairPartId);
        Assert.True(doc.Data.Hairstyles[0].IsPurchased);
        Assert.Equal(new RelativeId(54, 17), doc.Data.Expressions[0].EyesPartId);
        Assert.Equal(new RelativeId(54, 30), doc.Data.SpecialParts[0].SpecialPartId);
        Assert.Equal(new RelativeId(21, 2), doc.Data.SpecialParts[0].RequiredHairstyles[0]);
        Assert.Equal(new RelativeId(54, 1), doc.Data.BodyProperties.DefaultOutfitId);
        Assert.Equal(new RelativeId(54, 9), doc.Data.BodyProperties.SpecialEffectId);
        Assert.Single(doc.Data.BodyProperties.LocationStyles);
        Assert.Equal(new RelativeId(21, 5), doc.Data.BodyProperties.LocationStyles[0].LocationId);
        Assert.Equal(new RelativeId(54, 1), doc.Data.BodyProperties.LocationStyles[0].OutfitId);
        Assert.Equal(new RelativeId(21, 2), doc.Data.BodyProperties.LocationStyles[0].HairstyleId);

        Assert.NotNull(doc.Data.Character);
        Assert.Equal("Tiffany (Mod)", doc.Data.Character.GirlName);
        Assert.Equal(new RelativeId(54, 2), doc.Data.Character.FavoriteAffectionId);
        Assert.Equal(new RelativeId(-1, 3), doc.Data.Character.LeastFavoriteAffectionId);
        Assert.Equal(new RelativeId(54, 9), doc.Data.Character.DefaultSpecialEffectId);
        Assert.Equal(new RelativeId(54, 12), doc.Data.Character.AltStylesCodeId);
        Assert.Single(doc.Data.Character.FavQuestionAnswers);
        Assert.Equal(new RelativeId(21, 10), doc.Data.Character.FavQuestionAnswers[0].QuestionId);
        Assert.Equal(new RelativeId(54, 4), doc.Data.Character.FavQuestionAnswers[0].AnswerId);
        Assert.Single(doc.Data.Character.HerQuestions);
        Assert.Equal(new RelativeId(21, 15), doc.Data.Character.HerQuestions[0].QuestionId);
        Assert.Equal(new RelativeId(54, 1), doc.Data.Character.HerQuestions[0].Answers[1].AnswerId);

        var girlMod = doc.Data.ToDataMod();
        Assert.Equal(new RelativeId(21, 2), girlMod.Id);
        Assert.Equal("Tiffany (Mod)", girlMod.GirlName);
        Assert.Equal(new RelativeId(54, 2), girlMod.FavoriteAffectionId);
        Assert.Equal(new RelativeId(-1, 3), girlMod.LeastFavoriteAffectionId);
        Assert.Equal(new RelativeId(54, 12), girlMod.AltStylesCodeDefinitionID);
        Assert.Equal(new RelativeId(54, 4), girlMod.FavAnswers[new RelativeId(21, 10)]);
        Assert.IsType<TestTalkHandler>(girlMod.TalkHandler);
        Assert.Single(girlMod.bodies);
        Assert.Single(System.Linq.Enumerable.ToList(girlMod.bodies[0].GetPartDataMods()));
        Assert.Single(System.Linq.Enumerable.ToList(girlMod.bodies[0].GetOutfits()));
        Assert.Single(System.Linq.Enumerable.ToList(girlMod.bodies[0].GetHairstyles()));
        Assert.Single(System.Linq.Enumerable.ToList(girlMod.bodies[0].GetExpressions()));
        Assert.Single(System.Linq.Enumerable.ToList(girlMod.bodies[0].GetSpecialPartMods()));
    }

    [Fact]
    public void ModPathUtility_RelativePathsSurviveFolderMove()
    {
        var origCutsceneDir = @"C:\Mods\MyMod\Cutscenes";
        var origAudioFile = @"C:\Mods\MyMod\Assets\Audio\voice.ogg";

        var storedRelPath = ModPathUtility.MakeRelativePath(origCutsceneDir, origAudioFile);
        Assert.Equal(@"..\Assets\Audio\voice.ogg", storedRelPath);

        var movedCutsceneDir = @"D:\Games\HuniePop2\BepInEx\plugins\MyMod\Cutscenes";
        var resolvedMoved = ModPathUtility.ResolveRelativePath(movedCutsceneDir, storedRelPath);
        Assert.Equal(@"D:\Games\HuniePop2\BepInEx\plugins\MyMod\Assets\Audio\voice.ogg", resolvedMoved);
    }
}
