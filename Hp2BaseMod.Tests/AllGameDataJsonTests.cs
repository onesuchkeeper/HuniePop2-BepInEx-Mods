using System;
using System.Collections.Generic;
using Hp2BaseMod.JsonData.Abilities;
using Hp2BaseMod.JsonData.Ailments;
using Hp2BaseMod.JsonData.Codes;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.JsonData.DialogTriggers;
using Hp2BaseMod.JsonData.Dlcs;
using Hp2BaseMod.JsonData.Energy;
using Hp2BaseMod.JsonData.GirlPairs;
using Hp2BaseMod.JsonData.Items;
using Hp2BaseMod.JsonData.Locations;
using Hp2BaseMod.JsonData.Photos;
using Hp2BaseMod.JsonData.Questions;
using Hp2BaseMod.JsonData.Tokens;
using Hp2BaseMod.Serialization;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

public class AllGameDataJsonTests
{
    private sealed class MapResolver : ISourceIdResolver
    {
        private readonly Dictionary<int, string> _idToGuid = new();
        private readonly Dictionary<string, int> _guidToId = new(StringComparer.OrdinalIgnoreCase);

        public MapResolver(params (int id, string guid)[] entries)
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

    private static (MapResolver write, MapResolver read) MakeResolvers() =>
        (new MapResolver((5, "com.example.modA"), (12, "com.example.modB")),
         new MapResolver((88, "com.example.modA"), (204, "com.example.modB")));

    [Fact]
    public void CutsceneJson_ToDataMod_PreservesFields()
    {
        var cs = new CutsceneJson
        {
            Id = new RelativeId(3, 5),
            Name = "intro",
            InsertStyle = InsertStyle.replace,
            LoadPriority = 10,
            CleanUpType = CutsceneCleanUpType.EMPTY,
            Steps = new List<CutsceneStepJson>
            {
                new()
                {
                    StepType = CutsceneStepType.REWIND,
                    IntValue = 2
                }
            }
        };

        var mod = cs.ToDataMod();
        Assert.Equal(new RelativeId(3, 5), mod.Id);
        Assert.Equal("intro", mod.Name);
        Assert.Equal(InsertStyle.replace, mod.InsertStyle);
        Assert.Equal(10, mod.LoadPriority);
        Assert.Equal(CutsceneCleanUpType.EMPTY, mod.CleanUpType);
        Assert.Single(mod.Steps);
    }

    [Fact]
    public void Dlc_And_Code_And_Energy_RoundTrip_RemapsIdsAndPreservesFields()
    {
        var (writeRes, readRes) = MakeResolvers();

        var dlc = new DlcJson { Id = new RelativeId(5, 1), DlcName = "Bonus Pack" };
        var dlcDoc = DataSerializer.DeserializeDocument<DlcJson>(DataSerializer.Serialize(dlc, writeRes), readRes);
        Assert.Equal("com.example.modA", dlcDoc.Sources[0]);
        Assert.Equal(new RelativeId(88, 1), dlcDoc.Data.Id);
        Assert.Equal("Bonus Pack", dlcDoc.Data.DlcName);
        Assert.Equal(new RelativeId(88, 1), dlcDoc.Data.ToDataMod().Id);

        var code = new CodeJson
        {
            Id = new RelativeId(12, 2),
            CodeType = CodeType.TOGGLE,
            CodeHash = "ABC123",
            OnMessage = "Enabled",
            OffMessage = "Disabled",
            Disabled = true
        };
        var codeRt = DataSerializer.Deserialize<CodeJson>(DataSerializer.Serialize(code, writeRes), readRes);
        Assert.Equal(new RelativeId(204, 2), codeRt.Id);
        Assert.Equal(CodeType.TOGGLE, codeRt.CodeType);
        Assert.True(codeRt.Disabled);

        var energy = new EnergyJson
        {
            Id = new RelativeId(5, 3),
            TextMaterialName = "EnergyMat",
            TextColor = new ColorJson { R = 0.2f, G = 0.4f, B = 0.6f, A = 1f },
            SurgeExpression = GirlExpressionType.EXCITED,
            SurgeEyesClosed = true,
            SurgeSprites = new List<SpriteJson> { new() { Path = "surge_0", IsExternal = false } }
        };
        var energyRt = DataSerializer.Deserialize<EnergyJson>(DataSerializer.Serialize(energy, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 3), energyRt.Id);
        Assert.Equal("EnergyMat", energyRt.TextMaterialName);
        Assert.Equal(0.4f, energyRt.TextColor.G);
        Assert.Single(energyRt.SurgeSprites);
    }

    [Fact]
    public void DialogTrigger_Token_Photo_Item_RoundTrip_RemapsForeignKeys()
    {
        var (writeRes, readRes) = MakeResolvers();

        var dt = new DialogTriggerJson
        {
            Id = new RelativeId(5, 10),
            ForceType = DialogTriggerForceType.DATE_LOCATION,
            ResponseTriggerDefinitionId = new RelativeId(12, 9),
            Priority = 5,
            LinesByGirl = new List<DialogTriggerGirlLinesJson>
            {
                new()
                {
                    GirlId = new RelativeId(12, 1),
                    Lines = new List<DialogLineJson> { new() { DialogText = "Hi!" } }
                }
            }
        };
        var dtRt = DataSerializer.Deserialize<DialogTriggerJson>(DataSerializer.Serialize(dt, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 10), dtRt.Id);
        Assert.Equal(new RelativeId(204, 9), dtRt.ResponseTriggerDefinitionId);
        Assert.Equal(new RelativeId(204, 1), dtRt.LinesByGirl[0].GirlId);

        var tok = new TokenJson
        {
            Id = new RelativeId(5, 11),
            TokenName = "Heart",
            PuzzleResourceId = new RelativeId(-1, 1),
            TokenHandlerId = new RelativeId(12, 4),
            EnergyDefinitionId = new RelativeId(5, 3),
            Weight = 15,
            DifficultyWeightOffset = new[] { 0, -2, -5 },
            TokenSprite = new SpriteJson { Path = "tok.png", IsExternal = true }
        };
        var tokRt = DataSerializer.Deserialize<TokenJson>(DataSerializer.Serialize(tok, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 11), tokRt.Id);
        Assert.Equal(new RelativeId(-1, 1), tokRt.PuzzleResourceId);
        Assert.Equal(new RelativeId(204, 4), tokRt.TokenHandlerId);
        Assert.Equal(new RelativeId(88, 3), tokRt.EnergyDefinitionId);

        var photo = new PhotoJson
        {
            Id = new RelativeId(5, 12),
            GirlPairDefinitionId = new RelativeId(12, 8),
            NextPhotoDefinitionId = new RelativeId(5, 13),
            AltCodeDefinitionId = new RelativeId(-1, 2),
            HasAlts = true,
            AltFlagName = "wet_unlock"
        };
        var photoRt = DataSerializer.Deserialize<PhotoJson>(DataSerializer.Serialize(photo, writeRes), readRes);
        Assert.Equal(new RelativeId(204, 8), photoRt.GirlPairDefinitionId);
        Assert.Equal(new RelativeId(88, 13), photoRt.NextPhotoDefinitionId);
        Assert.Equal(new RelativeId(-1, 2), photoRt.AltCodeDefinitionId);

        var item = new ItemJson
        {
            Id = new RelativeId(5, 14),
            ItemName = "Sparkling Smoothie",
            CategoryPrefix = "Smoothie",
            IsPerishable = true,
            ItemGiftHandlerId = new RelativeId(12, 2),
            ItemStoreHandlerId = new RelativeId(12, 3),
            AffectionId = new RelativeId(-1, 0),
            GirlDefinitionId = new RelativeId(5, 1),
            AbilityDefinitionId = new RelativeId(12, 5),
            AilmentDefinitionId = new RelativeId(5, 6),
            CutsceneDefinitionId = new RelativeId(12, 7)
        };
        var itemRt = DataSerializer.Deserialize<ItemJson>(DataSerializer.Serialize(item, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 14), itemRt.Id);
        Assert.Equal(new RelativeId(204, 2), itemRt.ItemGiftHandlerId);
        Assert.Equal(new RelativeId(204, 3), itemRt.ItemStoreHandlerId);
        Assert.Equal(new RelativeId(204, 5), itemRt.AbilityDefinitionId);
        Assert.Equal(new RelativeId(88, 6), itemRt.AilmentDefinitionId);
        Assert.True(itemRt.IsPerishable);
    }

    [Fact]
    public void FavQuestion_Location_Ability_Ailment_GirlPair_RoundTrip()
    {
        var (writeRes, readRes) = MakeResolvers();

        var fq = new FavQuestionJson
        {
            Id = new RelativeId(5, 20),
            QuestionName = "Favorite Drink",
            QuestionText = "What do you drink?",
            QuestionAnswers = new List<FavQuestionAnswerJson>
            {
                new() { Id = new RelativeId(5, 1), Text = "Coffee" },
                new() { Id = new RelativeId(12, 2), Text = "Tea" }
            }
        };
        var fqRt = DataSerializer.Deserialize<FavQuestionJson>(DataSerializer.Serialize(fq, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 20), fqRt.Id);
        var fqMod = fqRt.ToDataMod();
        Assert.Equal(new[] { new RelativeId(88, 1), new RelativeId(204, 2) }, fqMod.GetAnswerIds());

        var loc = new LocationJson
        {
            Id = new RelativeId(5, 21),
            LocationName = "Sunset Pier",
            AllowNormal = true,
            StaticBackground = true,
            DefaultStyle = StyleId.Water,
            DateTimes = new List<ClockDaytimeType> { ClockDaytimeType.EVENING, ClockDaytimeType.NIGHT },
            ArriveBundleList = new List<LogicBundleJson>
            {
                new()
                {
                    Conditions = new List<LogicConditionJson> { new() { GirlDefinitionId = new RelativeId(12, 4) } },
                    Actions = new List<LogicActionJson> { new() { CutsceneDefinitionId = new RelativeId(5, 9) } }
                }
            }
        };
        var locRt = DataSerializer.Deserialize<LocationJson>(DataSerializer.Serialize(loc, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 21), locRt.Id);
        Assert.Equal(new RelativeId(204, 4), locRt.ArriveBundleList[0].Conditions[0].GirlDefinitionId);
        Assert.Equal(new RelativeId(88, 9), locRt.ArriveBundleList[0].Actions[0].CutsceneDefinitionId);

        var ab = new AbilityJson
        {
            Id = new RelativeId(5, 22),
            SelectableTarget = true,
            TargetMinimumCount = 2,
            TargetConditionSet = new TokenConditionSetJson
            {
                Conditions = new List<TokenConditionJson> { new() { TokenDefinitionId = new RelativeId(12, 7) } }
            },
            Steps = new List<AbilityStepJson>
            {
                new() { StepType = AbilityStepType.ADD_RESOURCE, EnergyDefinitionId = new RelativeId(5, 3), AilmentDefinitionId = new RelativeId(12, 8) }
            }
        };
        var abRt = DataSerializer.Deserialize<AbilityJson>(DataSerializer.Serialize(ab, writeRes), readRes);
        Assert.Equal(new RelativeId(204, 7), abRt.TargetConditionSet.Conditions[0].TokenDefinitionId);
        Assert.Equal(new RelativeId(88, 3), abRt.Steps[0].EnergyDefinitionId);

        var ail = new AilmentJson
        {
            Id = new RelativeId(5, 23),
            ItemDefinitionId = new RelativeId(12, 14),
            EnableAbilityDefId = new RelativeId(5, 22),
            Triggers = new List<AilmentTriggerJson>
            {
                new()
                {
                    TriggerType = AilmentTriggerType.PRE_MATCH,
                    Steps = new List<AilmentStepJson>
                    {
                        new()
                        {
                            StepType = AilmentStepType.MODIFY_MATCH,
                            MatchModifier = new MatchModifierJson { TokenDefinitionId = new RelativeId(12, 1), ReplaceDefinitionId = new RelativeId(5, 2) },
                            GirlConditions = new List<GirlConditionJson> { new() { AilmentDefinitionId = new RelativeId(12, 3) } }
                        }
                    }
                }
            }
        };
        var ailRt = DataSerializer.Deserialize<AilmentJson>(DataSerializer.Serialize(ail, writeRes), readRes);
        Assert.Equal(new RelativeId(204, 14), ailRt.ItemDefinitionId);
        Assert.Equal(new RelativeId(204, 1), ailRt.Triggers[0].Steps[0].MatchModifier.TokenDefinitionId);
        Assert.Equal(new RelativeId(88, 2), ailRt.Triggers[0].Steps[0].MatchModifier.ReplaceDefinitionId);

        var gp = new GirlPairJson
        {
            Id = new RelativeId(5, 24),
            GirlDefinitionOneId = new RelativeId(5, 1),
            GirlDefinitionTwoId = new RelativeId(12, 2),
            GirlDefinitionIds = new List<RelativeId?> { new RelativeId(5, 1), new RelativeId(12, 2), new RelativeId(-1, 4) },
            SexLocationPoolIds = new List<RelativeId?> { new RelativeId(5, 21) },
            MeetingStyleGirlOne = new GirlStyleInfo(new RelativeId(5, 10), new RelativeId(5, 11)),
            SuccessCutsceneId = new RelativeId(12, 30)
        };
        var gpRt = DataSerializer.Deserialize<GirlPairJson>(DataSerializer.Serialize(gp, writeRes), readRes);
        Assert.Equal(new RelativeId(88, 24), gpRt.Id);
        Assert.Equal(new RelativeId(204, 2), gpRt.GirlDefinitionIds[1]);
        Assert.Equal(new RelativeId(88, 10), gpRt.MeetingStyleGirlOne.OutfitId);
        Assert.Equal(new RelativeId(204, 30), gpRt.SuccessCutsceneId);
        Assert.Equal(new RelativeId(88, 11), gpRt.ToDataMod().GetStyles().MeetingGirlOne.HairstyleId);
    }
}
