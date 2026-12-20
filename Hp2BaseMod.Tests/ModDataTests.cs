using System.Linq;
using Xunit;

namespace Hp2BaseMod.Tests;

public class ModDataTests
{
    [Fact]
    public void RegisterDefaultData_MapsBidirectionallyAndRecordsId()
    {
        var data = new ModData();
        data.RegisterDefaultData(GameDataType.Girl, 5);

        var expected = new RelativeId(-1, 5);
        Assert.True(data.IsRegistered(GameDataType.Girl, expected));
        Assert.Contains(expected, data.GetIds(GameDataType.Girl));
        Assert.Equal(5, data.GetRuntimeDataId(GameDataType.Girl, expected));
        Assert.Equal(expected, data.GetDataId(GameDataType.Girl, 5));
    }

    [Fact]
    public void TryRegisterDataId_AssignsSequentialIdsPerTypeAndRejectsInvalidOrDuplicate()
    {
        var data = new ModData();

        // SourceId == -1 is reserved for base game
        Assert.False(data.TryRegisterDataId(GameDataType.Item, new RelativeId(-1, 99)));

        var itemA = new RelativeId(1, 0);
        var itemB = new RelativeId(1, 1);
        var girlA = new RelativeId(1, 0);

        Assert.True(data.TryRegisterDataId(GameDataType.Item, itemA));
        // Duplicate does not register and does not increment counter
        Assert.False(data.TryRegisterDataId(GameDataType.Item, itemA));
        Assert.True(data.TryRegisterDataId(GameDataType.Item, itemB));
        Assert.True(data.TryRegisterDataId(GameDataType.Girl, girlA));

        Assert.Equal(1000000, data.GetRuntimeDataId(GameDataType.Item, itemA));
        Assert.Equal(1000001, data.GetRuntimeDataId(GameDataType.Item, itemB));
        Assert.Equal(1000000, data.GetRuntimeDataId(GameDataType.Girl, girlA));
    }

    [Fact]
    public void Lookup_HandlesNullableMissingAndPrepopulatedDefaults()
    {
        var data = new ModData();

        Assert.True(data.TryGetRuntimeDataId(GameDataType.Girl, RelativeId.Default, out var defRuntime));
        Assert.Equal(-1, defRuntime);

        Assert.True(data.TryGetRuntimeDataId(GameDataType.Girl, RelativeId.Zero, out var zeroRuntime));
        Assert.Equal(0, zeroRuntime);

        RelativeId? nullId = null;
        Assert.False(data.TryGetRuntimeDataId(GameDataType.Girl, nullId, out var nullResult));
        Assert.Equal(-1, nullResult);

        Assert.False(data.TryGetDataId(GameDataType.Girl, 999999, out var missingId));
        Assert.Equal(RelativeId.Default, missingId);
    }
}
