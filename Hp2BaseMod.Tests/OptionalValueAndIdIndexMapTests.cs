using System;
using Hp2BaseMod.GameDataInfo;
using Newtonsoft.Json;
using Xunit;

namespace Hp2BaseMod.Tests;

public class OptionalValueAndIdIndexMapTests
{
    private static JsonSerializerSettings CreateSettings()
    {
        var settings = new JsonSerializerSettings();
        settings.Converters.Add(new OptionalValueJsonConverter());
        return settings;
    }

    [Fact]
    public void OptionalValue_DistinguishesUnsetFromNullOrDefault()
    {
        var unset = new OptionalValue<string>();
        Assert.False(unset.HasValue);
        Assert.False(unset.TryGetValue(out _));
        Assert.Throws<InvalidOperationException>(() => _ = unset.Value);

        var target = "keep";
        unset.AssignIfSet(ref target);
        Assert.Equal("keep", target);

        var setNull = new OptionalValue<string> { Value = null };
        Assert.True(setNull.HasValue);
        Assert.True(setNull.TryGetValue(out var val));
        Assert.Null(val);
        setNull.AssignIfSet(ref target);
        Assert.Null(target);

        var setDefaultInt = new OptionalValue<int> { Value = 0 };
        Assert.True(setDefaultInt.HasValue);
        Assert.Equal(0, setDefaultInt.Value);
    }

    [Fact]
    public void OptionalValue_RoundTripsThroughJsonConverter()
    {
        var settings = CreateSettings();

        var unsetJson = JsonConvert.SerializeObject(new OptionalValue<int>(), settings);
        Assert.Equal("null", unsetJson);
        var unsetDeserialized = JsonConvert.DeserializeObject<OptionalValue<int>>(unsetJson, settings);
        Assert.False(unsetDeserialized.HasValue);

        var set = new OptionalValue<int> { Value = 42 };
        var setJson = JsonConvert.SerializeObject(set, settings);
        Assert.Equal("42", setJson);
        var setDeserialized = JsonConvert.DeserializeObject<OptionalValue<int>>(setJson, settings);
        Assert.True(setDeserialized.HasValue);
        Assert.Equal(42, setDeserialized.Value);
    }

    [Fact]
    public void IdIndexMap_BidirectionalMappingAndOffset_Work()
    {
        var map = new IdIndexMap(2);
        var idA = new RelativeId(1, 0);
        var idB = new RelativeId(1, 1);

        Assert.Equal(-1, map.GetIndex(RelativeId.Default));
        Assert.Equal(2, map.GetIndex(idA));
        Assert.Equal(3, map.GetIndex(idB));
        Assert.Equal(2, map.GetIndex(idA));

        Assert.True(map.TryGetId(2, out var resolvedA));
        Assert.Equal(idA, resolvedA);
        Assert.False(map.TryGetId(99, out _));

        Assert.True(map.TryGetIndex(idB, out var indexB));
        Assert.Equal(3, indexB);
        Assert.False(map.TryGetIndex(new RelativeId(9, 9), out _));

        Assert.Equal(RelativeId.Default, map.GetId(0));
        Assert.Equal(new[] { idA, idB }, map.Ids);
        Assert.Equal(new[] { 2, 3 }, map.Indexes);
    }

    [Fact]
    public void IdIndexMap_RoundTripsThroughJsonConverter()
    {
        var map = new IdIndexMap(1);
        map.MapRelativeIdRange(2, startingIndex: 1, idOffset: 10);
        var customId = new RelativeId(2, 5);
        var customIndex = map.GetIndex(customId);

        var json = JsonConvert.SerializeObject(map);
        var roundTripped = JsonConvert.DeserializeObject<IdIndexMap>(json);

        Assert.Equal(1, roundTripped[new RelativeId(-1, 11)]);
        Assert.Equal(2, roundTripped[new RelativeId(-1, 12)]);
        Assert.Equal(customIndex, roundTripped[customId]);
        Assert.Equal(customId, roundTripped[customIndex]);
    }
}
