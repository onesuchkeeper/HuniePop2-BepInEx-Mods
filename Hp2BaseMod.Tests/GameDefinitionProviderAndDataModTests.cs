using System;
using System.Collections.Generic;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class GameDefinitionProviderAndDataModTests
{
    private class StubAffection : IAffection
    {
        public RelativeId Id { get; set; }
        public string Name => "Custom";
        public bool HasFruit => false;
        public RelativeId FruitId => RelativeId.Default;
        public ItemDefinition GetRandomFruitItem() => null;
    }

    [Fact]
    public void GameDefinitionProvider_HandlesSubsystemLookupsAndSafeNullOrDefault()
    {
        ModInterface.ResetForTesting();
        var affectionId = new RelativeId(1, 5);
        var affection = new StubAffection { Id = affectionId };

        var provider = new GameDefinitionProvider(
            TestFixtures.CreateUninitialized<GameData>(),
            new Dictionary<RelativeId, IItemStoreHandler>(),
            new Dictionary<RelativeId, IItemGiftHandler>(),
            new Dictionary<RelativeId, IAffection> { { affectionId, affection } },
            new Dictionary<RelativeId, IPuzzleResource>(),
            new Dictionary<RelativeId, ITokenHandler>(),
            new Dictionary<RelativeId, IPuzzleStatusGirlState>(),
            new Dictionary<RelativeId, UiDollSpecialEffect>(),
            new GameStateFactoryRegistry(),
            new Dictionary<RelativeId, IPuzzleStateFactory>(),
            new List<IExpInfo>());

        Assert.Same(affection, provider.GetAffection(affectionId));
        Assert.Same(affection, provider.GetAffection((RelativeId?)affectionId));
        Assert.Null(provider.GetAffection((RelativeId?)null));
        Assert.Null(provider.GetAffection(RelativeId.Default));

        Assert.Null(provider.GetDefinition(GameDataType.Girl, (RelativeId?)null));
        Assert.Null(provider.GetDefinition(GameDataType.Girl, RelativeId.Default));
        Assert.Null(provider.GetDefinition(GameDataType.Affection, 1));
    }

    [Fact]
    public void CodeDataMod_And_DlcDataMod_SetFieldsOnUninitializedDefinitions()
    {
        var code = TestFixtures.CreateUninitialized<CodeDefinition>();
        var codeMod = new CodeDataMod(new RelativeId(1, 1), InsertStyle.replace)
        {
            CodeType = CodeType.TOGGLE,
            OnMessage = "Enabled",
            OffMessage = "Disabled",
            CodeHash = "HASH123",
        };
        codeMod.SetData(code, null, null);

        Assert.Equal(CodeType.TOGGLE, code.codeType);
        Assert.Equal("Enabled", code.onMessage);
        Assert.Equal("Disabled", code.offMessage);
        Assert.Equal("HASH123", code.codeHash);

        var dlc = TestFixtures.CreateUninitialized<DlcDefinition>();
        var dlcMod = new DlcDataMod(new RelativeId(1, 2), InsertStyle.replace)
        {
            DlcName = "TestDLC",
        };
        dlcMod.SetData(dlc, null, null);

        Assert.Equal("TestDLC", dlc.dlcName);
    }

    [Fact]
    public void FavQuestionDataMod_PopulatesQuestionAnswersViaAnswerLookup()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.Question, 1);

        var question = TestFixtures.CreateUninitialized<QuestionDefinition>();
        question.id = 1;
        question.questionAnswers = new List<string>();
        var expansion = question.GetExpansion();
        var answerId = new RelativeId(1, 0);
        // Prime AnswerLookup so the answer is mapped to index 2
        expansion.AnswerLookup.ForceMap(answerId, 2);

        var mod = new FavQuestionDataMod(new RelativeId(1, 3), InsertStyle.replace)
        {
            QuestionName = "Q1",
            QuestionText = "Favorite color?",
            QuestionAnswers = new Dictionary<RelativeId, string> { { answerId, "Blue" } },
        };

        mod.SetData(question, null, null);

        Assert.Equal("Q1", question.questionName);
        Assert.Equal("Favorite color?", question.questionText);
        Assert.Equal(3, question.questionAnswers.Count);
        Assert.Equal("Blue", question.questionAnswers[2]);
    }

    [Fact]
    public void ModInterface_LoadSaveFromJson_ParsesMetaAndDataHeadlessly()
    {
        ModInterface.ResetForTesting();
        var json = @"{
            ""Meta"": { ""SourceGUID_Id"": { ""com.example.mod"": 7 } },
            ""Data"": { ""UnlockedCodes"": [] }
        }";

        ModInterface.LoadSaveFromJson(json);

        Assert.Equal(7, ModInterface.SaveMeta.SourceGUID_Id["com.example.mod"]);
    }
}
