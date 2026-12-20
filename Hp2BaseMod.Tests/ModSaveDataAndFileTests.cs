using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Save;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class ModSaveDataAndFileTests
{
    private class StubHubFactory : IGameStateFactory<GameStateHub.Payload>
    {
        public bool ShouldValidate = true;
        public IGameState Create(GameStateHub.Payload payload) => null;
        public string GetProfileString(PlayerFile playerFile) => "Hub";
        public bool ValidateSave(SaveFile save, out string error)
        {
            error = ShouldValidate ? null : "hub invalid";
            return ShouldValidate;
        }
    }

    private class StubSpecialFactory : IGameStateFactory<GameStateSpecial.Payload>
    {
        public IGameState Create(GameStateSpecial.Payload payload) => null;
        public string GetProfileString(PlayerFile playerFile) => "Special";
        public bool ValidateSave(SaveFile save, out string error)
        {
            error = null;
            return true;
        }
    }

    private class StubNonSavableState : IGameState
    {
        public RelativeId Id => new RelativeId(1, 50);
        public bool IsSavable => false;
        public bool AllowGifts => false;
        public bool AllowsStore => false;
        public bool StoreShowsNotice => false;
        public bool AllowsPairApp => false;
        public bool HasGirlsPresent => false;
        public bool DialogIgnoresCellphone => false;
        public bool DollFocusIsInteractive => false;
        public bool HintsSimStaminaCost => false;
        public bool AutosavesOnArrival => false;
        public bool ShowsHubMenu => false;
        public bool AllowsPause => false;
        public bool UseStylesOnDatesFlag => false;
        public void DepartTransition(IGameStatePayload nextState, System.Action onFinish) { }
        public void DepartTransition(System.Action onFinish) { }
        public IGameStatePayload GeneratePayload() => null;
        public string GetGiftError(ItemDefinition item) => null;
        public bool HidesCellphone(UiCellphone cellphone) => false;
        public FinderStatus GetFinderStatus() => default;
        public bool OnFinderSlotChosen(UiCellphoneAppFinder finder, UiAppFinderSlot slot) => false;
        public void Dispose() { }
    }

    private class StubOtherPayload : IGameStatePayload { }

    private class StubOtherFactory : IGameStateFactory<StubOtherPayload>
    {
        public bool ShouldValidate = false;
        public IGameState Create(StubOtherPayload payload) => new StubNonSavableState();
        public string GetProfileString(PlayerFile playerFile) => "Other";
        public bool ValidateSave(SaveFile save, out string error)
        {
            error = ShouldValidate ? null : "other invalid";
            return ShouldValidate;
        }
    }

    private static GameDefinitionProvider SetupProvider(out StubHubFactory hubFactory, out StubOtherFactory otherFactory)
    {
        hubFactory = new StubHubFactory();
        otherFactory = new StubOtherFactory();

        var gameStates = new GameStateFactoryRegistry();
        gameStates.Register(GameStateId.Hub, hubFactory);
        gameStates.Register(GameStateId.Special, new StubSpecialFactory());
        gameStates.Register(new RelativeId(1, 50), otherFactory);

        var provider = new GameDefinitionProvider(
            TestFixtures.CreateUninitialized<GameData>(),
            new Dictionary<RelativeId, IItemStoreHandler>(),
            new Dictionary<RelativeId, IItemGiftHandler>(),
            new Dictionary<RelativeId, IAffection>(),
            new Dictionary<RelativeId, IPuzzleResource>(),
            new Dictionary<RelativeId, ITokenHandler>(),
            new Dictionary<RelativeId, IPuzzleStatusGirlState>(),
            new Dictionary<RelativeId, UiDollSpecialEffect>(),
            gameStates,
            new Dictionary<RelativeId, IPuzzleStateFactory>(),
            new List<IExpInfo>());

        ModInterface.SetGameDataForTesting(provider);
        return provider;
    }

    [Fact]
    public void ModSaveData_StripAndSetData_SeparatesCodesAndAdditionalFiles()
    {
        ModInterface.ResetForTesting();
        SetupProvider(out _, out _);

        var modCode = new RelativeId(1, 1);
        ModInterface.Data.TryRegisterDataId(GameDataType.Code, modCode);
        var modCodeRuntime = ModInterface.Data.GetRuntimeDataId(GameDataType.Code, modCode);

        var saveData = new SaveData(5);
        saveData.unlockedCodes.Add(1); // default code
        saveData.unlockedCodes.Add(modCodeRuntime);
        saveData.files[4].relationshipPoints = 77;

        var modSaveData = new ModSaveData();
        modSaveData.Strip(saveData, loadedFileIndex: -1);

        Assert.Equal(new[] { 1 }, saveData.unlockedCodes);
        Assert.Equal(4, saveData.files.Count);
        Assert.Equal(new[] { modCode }, modSaveData.UnlockedCodes);
        Assert.Single(modSaveData.AdditionalFiles);
        Assert.Equal(77, modSaveData.AdditionalFiles[0].relationshipPoints);

        // Restore via SetData
        modSaveData.SetData(saveData);
        Assert.Contains(modCodeRuntime, saveData.unlockedCodes);
        Assert.Equal(5, saveData.files.Count);
        Assert.Equal(77, saveData.files[4].relationshipPoints);
    }

    [Fact]
    public void ModSaveFile_Strip_SanitizesModdedIdsAndNonSavableState()
    {
        ModInterface.ResetForTesting();
        SetupProvider(out _, out _);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 21);
        ModInterface.GameState.ChangeState(new StubOtherPayload());

        var modGirl = new RelativeId(1, 10);
        ModInterface.Data.TryRegisterDataId(GameDataType.Girl, modGirl);
        var modGirlRuntime = ModInterface.Data.GetRuntimeDataId(GameDataType.Girl, modGirl);

        var saveFile = new SaveFile
        {
            started = true,
            fileIconGirlId = modGirlRuntime,
            locationId = 21,
            girlPairId = 5,
            flags = new List<SaveFileFlag>
            {
                new SaveFileFlag(Flags.WARDROBE_GIRL_ID) { flagValue = modGirlRuntime },
            },
        };

        var modFile = new ModSaveFile();
        // CurrentState is null/Title -> isCurrentFile = true strips to vanilla safe ids
        modFile.Strip(saveFile, isCurrentFile: true);

        Assert.Equal(1, saveFile.fileIconGirlId); // LOLA_GIRL_ID
        Assert.Equal(1, saveFile.flags[0].flagValue);
        Assert.Equal(-1, saveFile.girlPairId); // at hub (21) clears pair
        Assert.Equal(modGirl, modFile.FileIconGirlId);
        Assert.Equal(modGirl, modFile.WardrobeGirlId);
    }

    [Fact]
    public void ModSaveFile_ResolveGameState_FallsBackToHubWhenInvalid()
    {
        ModInterface.ResetForTesting();
        SetupProvider(out _, out var otherFactory);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 21);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 5);
        ModInterface.Data.RegisterDefaultData(GameDataType.GirlPair, 1);

        otherFactory.ShouldValidate = false;

        var saveFile = new SaveFile
        {
            started = true,
            locationId = 5,
            girlPairId = 1,
        };

        var modFile = new ModSaveFile
        {
            GameStatePayload = new StubOtherPayload(),
        };

        modFile.ResolveGameState(saveFile);

        Assert.IsType<GameStateHub.Payload>(modFile.GameStatePayload);
        Assert.Equal(21, saveFile.locationId);
        Assert.Equal(-1, saveFile.girlPairId);
    }

    [Fact]
    public void ModSaveGirl_StripAndInject_HandlesBaggageIndexShiftAndRecentQuestionsCap()
    {
        ModInterface.ResetForTesting();
        var provider = SetupProvider(out _, out _);

        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 1);
        ModInterface.Data.RegisterDefaultData(GameDataType.Item, 100);
        var modBaggageId = new RelativeId(1, 0);
        ModInterface.Data.TryRegisterDataId(GameDataType.Item, modBaggageId);
        var modBaggageRuntime = ModInterface.Data.GetRuntimeDataId(GameDataType.Item, modBaggageId);

        var modItemDef = TestFixtures.CreateUninitialized<ItemDefinition>();
        modItemDef.id = modBaggageRuntime;
        var baseItemDef = TestFixtures.CreateUninitialized<ItemDefinition>();
        baseItemDef.id = 100;

        var girlDef = TestFixtures.CreateUninitialized<GirlDefinition>();
        girlDef.id = 1;
        girlDef.baggageItemDefs = new List<ItemDefinition> { modItemDef, baseItemDef };
        girlDef.uniqueItemDefs = new List<ItemDefinition>();
        girlDef.shoesItemDefs = new List<ItemDefinition>();
        girlDef.herQuestions = new List<GirlQuestionSubDefinition>();
        girlDef.outfits = new List<GirlOutfitSubDefinition>();
        girlDef.hairstyles = new List<GirlHairstyleSubDefinition>();

        var girlsDict = new Dictionary<int, GirlDefinition> { { 1, girlDef } };
        var girlData = TestFixtures.CreateUninitialized<GirlData>();
        typeof(GirlData).GetField("_definitions", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(girlData, girlsDict);

        var gameData = TestFixtures.CreateUninitialized<GameData>();
        typeof(GameData).GetField("_girlData", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(gameData, girlData);
        provider = new GameDefinitionProvider(
            gameData,
            new(), new(), new(), new(), new(), new(), new(),
            provider.GameStates,
            new(), new());
        ModInterface.SetGameDataForTesting(provider);

        var expansion = girlDef.GetExpansion();
        for (int i = 0; i < 6; i++)
        {
            expansion.HerQuestionIdToIndex.ForceMap(new RelativeId(-1, i), i);
        }
        girlDef.herQuestions.AddRange(Enumerable.Repeat(TestFixtures.CreateUninitialized<GirlQuestionSubDefinition>(), 6));

        var saveGirl = new SaveFileGirl(1)
        {
            learnedBaggage = new List<int> { 0, 1 }, // modItem(0), baseItem(1)
            activeBaggageIndex = 1, // points at baseItem
            recentHerQuestions = new List<int> { 0, 1, 2, 3, 4, 5 },
        };

        var modGirl = new ModSaveGirl();
        modGirl.Strip(saveGirl);

        // In stripped base-game list, modItem was removed so baseItem shifted from 1 to 0
        Assert.Equal(new[] { 0 }, saveGirl.learnedBaggage);
        Assert.Equal(0, saveGirl.activeBaggageIndex);
        Assert.Equal(new RelativeId(-1, 100), modGirl.ActiveBaggage);

        // Inject back into runtime
        modGirl.SetData(saveGirl);
        Assert.Equal(new[] { 0, 1 }, saveGirl.learnedBaggage);
        Assert.Equal(1, saveGirl.activeBaggageIndex);
        // RecentHerQuestions capped at 4
        Assert.Equal(4, saveGirl.recentHerQuestions.Count);
        Assert.Equal(new[] { 2, 3, 4, 5 }, saveGirl.recentHerQuestions);
    }

    [Fact]
    public void SavePipeline_CreatedPipeline_ResetsSlotAndRunsStages()
    {
        ModInterface.ResetForTesting();
        SetupProvider(out _, out _);
        ModInterface.Save.GetFile(0).ExtraFruitCounts[new RelativeId(1, 1)] = 42;
        ModInterface.Save.GetFile(0).ExtraAffectionLevelExps[new RelativeId(1, 2)] = 12;

        var saveFile = new SaveFile { started = false };
        var pipeline = new CreatedSavePipeline(0);

        pipeline.Process(
            ModInterface.Save,
            saveFile,
            _ => null,
            () => new List<QuestionDefinition>());

        Assert.Empty(ModInterface.Save.GetFile(0).ExtraFruitCounts);
        Assert.Empty(ModInterface.Save.GetFile(0).ExtraAffectionLevelExps);
        Assert.IsType<GameStateSpecial.Payload>(ModInterface.Save.GetFile(0).GameStatePayload);
    }

    [Fact]
    public void Affection_AssignsFruitId_And_ExtraDictionariesExistOnModSaveFile()
    {
        var fruitId = new RelativeId(3, 7);
        var affection = new Affection(new RelativeId(3, 1), "CUSTOM", fruitId, null);

        Assert.Equal(fruitId, affection.FruitId);

        var modSaveFile = new ModSaveFile();
        modSaveFile.ExtraFruitCounts[fruitId] = 10;
        modSaveFile.ExtraAffectionLevelExps[affection.Id] = 18;

        Assert.Equal(10, modSaveFile.ExtraFruitCounts[fruitId]);
        Assert.Equal(18, modSaveFile.ExtraAffectionLevelExps[affection.Id]);
    }
}
