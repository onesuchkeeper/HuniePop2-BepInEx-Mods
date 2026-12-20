using System;
using System.Collections.Generic;
using Hp2BaseMod.Extension;
using Xunit;

namespace Hp2BaseMod.Tests;

public class ExtensionTests
{
    [Fact]
    public void IList_FillSet_PadsOverwritesAndThrowsOnNegative()
    {
        var list = new List<string> { "a" };
        list.FillSet(3, "d", "pad");

        Assert.Equal(new[] { "a", "pad", "pad", "d" }, list);

        list.FillSet(1, "b", "pad");
        Assert.Equal(new[] { "a", "b", "pad", "d" }, list);

        var factoryCalls = 0;
        var factoryList = new List<List<int>>();
        factoryList.FillSet(2, new List<int> { 9 }, () =>
        {
            factoryCalls++;
            return new List<int>();
        });

        Assert.Equal(2, factoryCalls);
        Assert.NotSame(factoryList[0], factoryList[1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => list.FillSet(-1, "x"));
    }

    [Fact]
    public void IList_GetOrNew_TryGet_And_IsNullOrEmpty_Work()
    {
        IList<string> nullList = null;
        Assert.True(nullList.IsNullOrEmpty());

        var empty = new List<string>();
        Assert.True(empty.IsNullOrEmpty());
        Assert.False(empty.TryGet(0, out _));
        Assert.False(empty.TryGet(-1, out _));

        empty.Add("hello");
        Assert.False(empty.IsNullOrEmpty());
        Assert.True(empty.TryGet(0, out var item));
        Assert.Equal("hello", item);

        var objs = new List<List<int>>();
        var created = objs.GetOrNew(2);
        Assert.Equal(3, objs.Count);
        Assert.Same(created, objs[2]);
        Assert.Throws<ArgumentOutOfRangeException>(() => objs.GetOrNew(-1));
    }

    [Fact]
    public void Dictionary_GetOrDefault_And_GetOrNew_Work()
    {
        var dict = new Dictionary<string, int> { { "a", 10 } };
        Assert.Equal(10, dict.GetOrDefault("a"));
        Assert.Equal(0, dict.GetOrDefault("missing"));
        Assert.Equal(42, dict.GetOrDefault("missing", 42));

        var listDict = new Dictionary<string, List<int>>();
        var list = listDict.GetOrNew("k");
        list.Add(5);
        Assert.Same(list, listDict.GetOrNew("k"));
        Assert.Equal(new[] { 5 }, listDict["k"]);
    }

    [Fact]
    public void Int_InInclusiveRange_HandlesBoundsAndSwappedMinMax()
    {
        Assert.True(0.InInclusiveRange(5));
        Assert.True(5.InInclusiveRange(5));
        Assert.False(6.InInclusiveRange(5));
        Assert.False((-1).InInclusiveRange(5));

        Assert.True(3.InInclusiveRange(5, 1));
        Assert.False(6.InInclusiveRange(5, 1));
    }

    [Fact]
    public void IEnumerable_SelectManyNN_SkipsNullOuterAndInner()
    {
        var source = new[]
        {
            new[] { 1, 2 },
            null,
            new[] { 3 },
        };

        var result = source.SelectManyNN(x => x);
        Assert.Equal(new[] { 1, 2, 3 }, result);

        IEnumerable<int[]> nullSource = null;
        Assert.Empty(nullSource.SelectManyNN(x => x));
    }

    [Fact]
    public void String_Replace_HandlesNullWhitespaceAndMultiPattern()
    {
        string nullStr = null;
        Assert.Null(nullStr.Replace(("a", "b")));
        Assert.Equal("   ", "   ".Replace((" ", "x")));

        var result = "hello foo and bar".Replace(("foo", "FOO"), ("bar", "BAZ"));
        Assert.Equal("hello FOO and BAZ", result);
    }
}
