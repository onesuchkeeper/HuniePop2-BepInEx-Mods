using System.Collections.Generic;
using System.IO;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

public class ValidatedSetTests
{
    [Fact]
    public void SetValue_ScalarAndNullable_RespectInsertStyle()
    {
        string target = "initial";
        ValidatedSet.SetValue(ref target, null, InsertStyle.replace);
        Assert.Equal("initial", target);

        ValidatedSet.SetValue(ref target, "updated", InsertStyle.replace);
        Assert.Equal("updated", target);

        ValidatedSet.SetValue(ref target, null, InsertStyle.assignNull);
        Assert.Null(target);

        int structTarget = 10;
        ValidatedSet.SetValue(ref structTarget, (int?)null);
        Assert.Equal(10, structTarget);
        ValidatedSet.SetValue(ref structTarget, 25);
        Assert.Equal(25, structTarget);

        int? nullableTarget = 5;
        ValidatedSet.SetValue(ref nullableTarget, null, InsertStyle.replace);
        Assert.Equal(5, nullableTarget);
        ValidatedSet.SetValue(ref nullableTarget, null, InsertStyle.assignNull);
        Assert.Null(nullableTarget);
    }

    [Fact]
    public void SetListValue_ReferenceTypes_HandlesAllFourInsertStyles()
    {
        var appendList = new List<string> { "a", "b" };
        ValidatedSet.SetListValue(ref appendList, new[] { "c", "d" }, InsertStyle.append);
        Assert.Equal(new[] { "a", "b", "c", "d" }, appendList);

        var prependList = new List<string> { "a", "b" };
        ValidatedSet.SetListValue(ref prependList, new[] { "x", "y" }, InsertStyle.prepend);
        Assert.Equal(new[] { "x", "y", "a", "b" }, prependList);

        var replaceList = new List<string> { "a", "b", "c" };
        ValidatedSet.SetListValue(ref replaceList, new[] { null, "B", null, "D" }, InsertStyle.replace);
        Assert.Equal(new[] { "a", "B", "c", "D" }, replaceList);

        var assignNullList = new List<string> { "a" };
        ValidatedSet.SetListValue(ref assignNullList, (IEnumerable<string>)null, InsertStyle.assignNull);
        Assert.Null(assignNullList);
    }

    [Fact]
    public void SetListValue_NullableStructs_HandlesAllFourInsertStyles()
    {
        var appendList = new List<int> { 1, 2 };
        ValidatedSet.SetListValue(ref appendList, new int?[] { 3, null }, InsertStyle.append);
        Assert.Equal(new[] { 1, 2, 3, 0 }, appendList);

        var prependList = new List<int> { 1, 2 };
        ValidatedSet.SetListValue(ref prependList, new int?[] { 9 }, InsertStyle.prepend);
        Assert.Equal(new[] { 9, 1, 2 }, prependList);

        var replaceList = new List<int> { 1, 2, 3 };
        ValidatedSet.SetListValue(ref replaceList, new int?[] { null, 20, null, 40 }, InsertStyle.replace);
        Assert.Equal(new[] { 1, 20, 3, 40 }, replaceList);

        var assignNullList = new List<int> { 1 };
        ValidatedSet.SetListValue(ref assignNullList, (IEnumerable<int?>)null, InsertStyle.assignNull);
        Assert.Null(assignNullList);
    }

    [Fact]
    public void SetDictValues_UpsertsAndAssignNullClears()
    {
        var dict = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } };
        ValidatedSet.SetDictValues(ref dict, new Dictionary<string, int> { { "b", 20 }, { "c", 30 } }, InsertStyle.replace);

        Assert.Equal(1, dict["a"]);
        Assert.Equal(20, dict["b"]);
        Assert.Equal(30, dict["c"]);

        ValidatedSet.SetDictValues(ref dict, null, InsertStyle.assignNull);
        Assert.Null(dict);
    }

    [Fact]
    public void SetModIds_And_TrySetFromRelativeId_ResolveAndWarnOnMissing()
    {
        var data = new ModData();
        var id1 = new RelativeId(1, 1);
        var id2 = new RelativeId(1, 2);
        var missing = new RelativeId(1, 99);
        data.TryRegisterDataId(GameDataType.Item, id1);
        data.TryRegisterDataId(GameDataType.Item, id2);

        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        var saveIds = new List<int>();
        ValidatedSet.SetModIds(ref saveIds, new List<RelativeId> { id1, id1, missing, id2 }, GameDataType.Item, data, log);

        Assert.Equal(new[] { 1000000, 1000001 }, saveIds);
        Assert.Contains("WARNING:", writer.ToString());

        int target = -1;
        Assert.True(ValidatedSet.TrySetFromRelativeId(ref target, GameDataType.Item, id2, data, log));
        Assert.Equal(1000001, target);

        Assert.False(ValidatedSet.TrySetFromRelativeId(ref target, GameDataType.Item, (RelativeId?)null, data, log));
        Assert.False(ValidatedSet.TrySetFromRelativeId(ref target, GameDataType.Item, missing, data, log));
        Assert.Equal(1000001, target);
    }
}
