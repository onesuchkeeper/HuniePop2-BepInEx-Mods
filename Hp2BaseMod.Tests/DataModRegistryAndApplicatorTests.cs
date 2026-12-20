using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class DataModRegistryAndApplicatorTests
{
    private class StubGiftHandler : IItemGiftHandler
    {
        public bool CanGive(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, PlayerFileGirl fileGirl, bool altGirl) => false;
        public int GetStaminaHintCost(ItemDefinition item, int foodGiftCount, GirlDefinition girlDefinition) => 0;
        public void OnGiveFailed(ExpandedItemDefinition item, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, UiDoll doll) { }
        public string OnGiveSucceed(ExpandedItemDefinition item, UiDoll doll, ExpandedGirlDefinition girl, PuzzleStatusGirl statusGirl, PlayerFileGirl playerFileGirl, bool isAltGirl) => string.Empty;
        public bool TryGetDirectGiftGiveError(out string errorStr) { errorStr = null; return false; }
    }

    private class StubAffection : IAffection
    {
        public RelativeId Id => new RelativeId(1, 1);
        public string Name => "Stub";
        public bool HasFruit => false;
        public RelativeId FruitId => RelativeId.Default;
        public ItemDefinition GetRandomFruitItem() => null;
    }

    [Fact]
    public void DataModRegistry_RegistersDataModsAndSubsystemHandlers()
    {
        ModInterface.ResetForTesting();
        var registry = ModInterface.DataMod;

        var codeId = new RelativeId(1, 1);
        var codeMod = new CodeDataMod(codeId, InsertStyle.replace) { OnMessage = "On" };
        registry.AddDataMod(codeMod);

        Assert.True(ModInterface.Data.IsRegistered(GameDataType.Code, codeId));
        Assert.Single(registry.CodeDataMods);

        var giftHandler = new StubGiftHandler();
        var affection = new StubAffection();
        registry.AddData(new RelativeId(1, 2), giftHandler);
        registry.AddData(affection.Id, affection);

        // Null handlers should log error without throwing
        registry.AddData(new RelativeId(1, 3), (IItemGiftHandler)null);
    }

    [Fact]
    public void GameDataModApplicator_ExecutesModsInAscendingLoadPriority()
    {
        ModInterface.ResetForTesting();
        var id = new RelativeId(1, 10);
        ModInterface.Data.TryRegisterDataId(GameDataType.Dlc, id);
        var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Dlc, id);

        var dlcDef = TestFixtures.CreateUninitialized<DlcDefinition>();
        dlcDef.id = runtimeId;

        var lowPriority = new DlcDataMod(id, InsertStyle.replace, loadPriority: 10) { DlcName = "Final" };
        var highPriority = new DlcDataMod(id, InsertStyle.replace, loadPriority: -5) { DlcName = "First" };

        var context = CreateEmptyContext();
        context.dlcDataDict[runtimeId] = dlcDef;
        // Pass higher LoadPriority first to verify applicator sorts ascending
        context.dlcDataMods = new IGameDataMod<DlcDefinition>[] { lowPriority, highPriority };

        GameDataModApplicator.ApplyDataMods(
            TestFixtures.CreateUninitialized<GameData>(),
            null,
            null,
            context,
            new Dictionary<RelativeId, Dictionary<RelativeId, BodyData>>(),
            new Dictionary<RelativeId, Dictionary<RelativeId, Dictionary<RelativeId, List<IDialogLineDataMod>>>>());

        Assert.Equal("Final", dlcDef.dlcName);
    }

    [Fact]
    public void GameDataModApplicator_ThrowsClearErrorWhenRuntimeDefinitionMissing()
    {
        ModInterface.ResetForTesting();
        var id = new RelativeId(1, 77);
        ModInterface.Data.TryRegisterDataId(GameDataType.Dlc, id);

        var context = CreateEmptyContext();
        context.dlcDataMods = new IGameDataMod<DlcDefinition>[] { new DlcDataMod(id, InsertStyle.replace) };

        var ex = Assert.Throws<Exception>(() => GameDataModApplicator.ApplyDataMods(
            TestFixtures.CreateUninitialized<GameData>(),
            null,
            null,
            context,
            new Dictionary<RelativeId, Dictionary<RelativeId, BodyData>>(),
            new Dictionary<RelativeId, Dictionary<RelativeId, Dictionary<RelativeId, List<IDialogLineDataMod>>>>()));

        Assert.Contains("not found in Dlc data dictionary", ex.Message);
    }

    private static GameDataContext CreateEmptyContext() => new()
    {
        abilityDataDict = new(),
        abilityDataMods = Enumerable.Empty<IGameDataMod<AbilityDefinition>>(),
        ailmentDataDict = new(),
        ailmentDataMods = Enumerable.Empty<IGameDataMod<AilmentDefinition>>(),
        codeDataDict = new(),
        codeDataMods = Enumerable.Empty<IGameDataMod<CodeDefinition>>(),
        cutsceneDataDict = new(),
        cutsceneDataMods = Enumerable.Empty<IGameDataMod<CutsceneDefinition>>(),
        dialogTriggerDataDict = new(),
        dialogTriggerDataMods = Enumerable.Empty<IGameDataMod<DialogTriggerDefinition>>(),
        dlcDataDict = new(),
        dlcDataMods = Enumerable.Empty<IGameDataMod<DlcDefinition>>(),
        energyDataDict = new(),
        energyDataMods = Enumerable.Empty<IGameDataMod<EnergyDefinition>>(),
        girlDataDict = new(),
        girlDataMods = Enumerable.Empty<IGirlDataMod>(),
        girlPairDataDict = new(),
        girlPairDataMods = Enumerable.Empty<IGirlPairDataMod>(),
        itemDataDict = new(),
        itemDataMods = Enumerable.Empty<IGameDataMod<ItemDefinition>>(),
        locationDataDict = new(),
        locationDataMods = Enumerable.Empty<IGameDataMod<LocationDefinition>>(),
        photoDataDict = new(),
        photoDataMods = Enumerable.Empty<IGameDataMod<PhotoDefinition>>(),
        questionDataDict = new(),
        questionDataMods = Enumerable.Empty<IFavQuestionDataMod>(),
        tokenDataDict = new(),
        tokenDataMods = Enumerable.Empty<IGameDataMod<TokenDefinition>>(),
        dollSpecialEffects = new(),
        puzzleResources = new(),
    };
}
