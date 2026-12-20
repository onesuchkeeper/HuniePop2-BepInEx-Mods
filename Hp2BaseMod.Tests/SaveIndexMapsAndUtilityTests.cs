using System.Collections.Generic;
using System.IO;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Save;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class SaveIndexMapsAndUtilityTests
{
    private static ItemDefinition MakeItem(int runtimeId)
    {
        var item = TestFixtures.CreateUninitialized<ItemDefinition>();
        item.id = runtimeId;
        return item;
    }

    [Fact]
    public void IndexedIdLists_Strip_SplitsBaseAndModEntriesPreservesPreviousAndDropsInvalid()
    {
        var modData = new ModData();
        modData.RegisterDefaultData(GameDataType.Item, 10);
        modData.RegisterDefaultData(GameDataType.Item, 20);
        var modItemId = new RelativeId(1, 0);
        var disabledModId = new RelativeId(2, 99);
        modData.TryRegisterDataId(GameDataType.Item, modItemId);

        // Runtime list: [modItem, base10, base20]
        var defs = new[]
        {
            MakeItem(modData.GetRuntimeDataId(GameDataType.Item, modItemId)),
            MakeItem(10),
            MakeItem(20),
        };
        var map = new ItemListIndexMap(defs, modData);

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        // Runtime indexes: mod(0), base10(1), duplicate base10(1), out-of-range(99), base20(2)
        var stripped = IndexedIdLists.Strip(
            new[] { 0, 1, 1, 99, 2 },
            map,
            "test list",
            new[] { disabledModId },
            log);

        Assert.Equal(new[] { modItemId, new RelativeId(-1, 10), new RelativeId(-1, 20), disabledModId }, stripped.Ids);
        // BaseGameIndexes has base10 -> 0, base20 -> 1
        Assert.Equal(new[] { 0, 1 }, stripped.BaseGameIndexes);
        Assert.Equal(-1, stripped.BaseGamePositionByEntry[0]);
        Assert.Equal(0, stripped.BaseGamePositionByEntry[1]);
        Assert.Equal(1, stripped.BaseGamePositionByEntry[4]);
        Assert.Contains("SAVE_CHANGE:", writer.ToString());
    }

    [Fact]
    public void IndexedIdLists_Merge_RespectsStoredOrderHandlesLegacyAndDropsUnresolved()
    {
        var modData = new ModData();
        modData.RegisterDefaultData(GameDataType.Item, 10);
        modData.RegisterDefaultData(GameDataType.Item, 20);
        var modItemId = new RelativeId(1, 0);
        modData.TryRegisterDataId(GameDataType.Item, modItemId);

        // Runtime list: [base10(0), modItem(1), base20(2)]
        var defs = new[]
        {
            MakeItem(10),
            MakeItem(modData.GetRuntimeDataId(GameDataType.Item, modItemId)),
            MakeItem(20),
        };
        var map = new ItemListIndexMap(defs, modData);

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        // Stored order puts modItem first, base10 second; baseGameIndexes also has base20 (base index 1) and invalid (99)
        var merged = IndexedIdLists.Merge(
            new[] { 0, 1, 99 },
            new[] { modItemId, new RelativeId(-1, 10), new RelativeId(9, 9) },
            map,
            legacy: false,
            "test merge",
            out var runtimeIndexOfBase,
            log);

        Assert.Equal(new[] { 1, 0, 2 }, merged);
        Assert.Equal(new[] { 0, 2, -1 }, runtimeIndexOfBase);
        Assert.Contains("SAVE_CHANGE:", writer.ToString());

        // Legacy mode: out-of-base-range index 2 is tried as runtime index 2
        var legacyMerged = IndexedIdLists.Merge(
            new[] { 2 },
            null,
            map,
            legacy: true,
            "legacy merge",
            out var legacyBaseMap,
            log);

        Assert.Equal(new[] { 2 }, legacyMerged);
        Assert.Equal(new[] { 2 }, legacyBaseMap);
    }

    [Fact]
    public void IndexedIdLists_FindActivePosition_And_IdIndexMapAdapter_Work()
    {
        var map = new IdIndexMap();
        var base0 = new RelativeId(-1, 0);
        var mod0 = new RelativeId(1, 0);
        map.ForceMap(base0, 0);
        map.ForceMap(mod0, 1);

        var adapter = new IdIndexMapAdapter(map, 2);
        Assert.True(adapter.TryGetBaseGameIndex(0, out var bg0));
        Assert.Equal(0, bg0);
        Assert.False(adapter.TryGetBaseGameIndex(1, out _));
        Assert.False(adapter.TryGetId(2, out _));

        var merged = new[] { 1, 0 };
        Assert.Equal(0, IndexedIdLists.FindActivePosition(merged, adapter, mod0, 1));
        Assert.Equal(1, IndexedIdLists.FindActivePosition(merged, adapter, new RelativeId(9, 9), 0));
        Assert.Equal(0, IndexedIdLists.FindActivePosition(merged, adapter, null, -1));
    }

    [Fact]
    public void SaveUtility_MatchListLength_And_HandleModSaves_Work()
    {
        ModInterface.ResetForTesting();
        var list = new List<ModSaveFinderSlot>
        {
            new ModSaveFinderSlot { SidesFlipped = true },
            new ModSaveFinderSlot { SidesFlipped = false },
            new ModSaveFinderSlot { SidesFlipped = true },
        };

        SaveUtility.MatchListLength(2, list);
        Assert.Equal(2, list.Count);
        Assert.True(list[0].SidesFlipped);

        SaveUtility.MatchListLength(4, list);
        Assert.Equal(4, list.Count);
        Assert.NotNull(list[3]);

        // HandleModSaves
        var girlId1 = new RelativeId(-1, 1);
        var girlId2 = new RelativeId(1, 0);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 1);
        ModInterface.Data.TryRegisterDataId(GameDataType.Girl, girlId2);
        var runtime2 = ModInterface.Data.GetRuntimeDataId(GameDataType.Girl, girlId2);

        var modGirls = new Dictionary<RelativeId, ModSaveGirl>
        {
            { girlId1, new ModSaveGirl { PlayerMet = true } },
            { girlId2, new ModSaveGirl { PlayerMet = true, RelationshipUpCount = 3 } },
        };

        var saveGirls = new List<SaveFileGirl> { new SaveFileGirl(1) };
        SaveUtility.HandleModSaves(GameDataType.Girl, modGirls, saveGirls, new[] { 1 });

        Assert.Equal(2, saveGirls.Count);
        Assert.Equal(runtime2, saveGirls[1].girlId);
        Assert.Equal(3, saveGirls[1].relationshipUpCount);
    }

    [Fact]
    public void CodeUtility_ValidateCode_IsIdempotent()
    {
        ModInterface.ResetForTesting();
        var codeId = new RelativeId(1, 5);
        ModInterface.Data.TryRegisterDataId(GameDataType.Code, codeId);
        var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Code, codeId);

        var saveData = new SaveData(0);
        CodeUtility.ValidateCode(saveData, codeId, true);
        CodeUtility.ValidateCode(saveData, codeId, true);
        Assert.Equal(new[] { runtimeId }, saveData.unlockedCodes);

        CodeUtility.ValidateCode(saveData, codeId, false);
        Assert.Empty(saveData.unlockedCodes);
    }

    [Fact]
    public void SaveCopy_PreservesRelationshipUpCountAndIsolatesMutations()
    {
        var original = new SaveData(1);
        original.unlockedCodes.Add(42);
        var file = original.files[0];
        file.relationshipPoints = 15;
        file.relationshipUpCount = 12;
        file.alphaDateCount = 4;
        file.nonstopDateCount = 3;
        file.fruitCounts[0] = 99;
        file.affectionLevelExps[1] = 18;
        file.girls.Add(new SaveFileGirl(1) { relationshipUpCount = 5 });

        var copy = original.Copy();
        // Mutating copy must not affect original
        copy.unlockedCodes.Clear();
        copy.files[0].fruitCounts[0] = 0;
        copy.files[0].relationshipUpCount = 0;
        copy.files[0].girls[0].relationshipUpCount = 0;

        Assert.Equal(new[] { 42 }, original.unlockedCodes);
        Assert.Equal(99, original.files[0].fruitCounts[0]);
        Assert.Equal(12, original.files[0].relationshipUpCount);
        Assert.Equal(5, original.files[0].girls[0].relationshipUpCount);

        // Verify copy preserved all scalar values before mutation
        var cleanCopy = original.Copy();
        Assert.Equal(15, cleanCopy.files[0].relationshipPoints);
        Assert.Equal(12, cleanCopy.files[0].relationshipUpCount);
        Assert.Equal(4, cleanCopy.files[0].alphaDateCount);
        Assert.Equal(3, cleanCopy.files[0].nonstopDateCount);
        Assert.Equal(18, cleanCopy.files[0].affectionLevelExps[1]);
    }
}
