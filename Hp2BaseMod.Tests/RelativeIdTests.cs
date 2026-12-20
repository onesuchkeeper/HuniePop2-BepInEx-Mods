using System.Collections.Generic;
using System.Globalization;
using Xunit;

namespace Hp2BaseMod.Tests;

public class RelativeIdTests
{
    [Fact]
    public void Constants_HaveExpectedValues()
    {
        Assert.Equal(new RelativeId(-1, -1), RelativeId.Default);
        Assert.Equal(new RelativeId(-1, 0), RelativeId.Zero);
    }

    [Fact]
    public void EqualityAndHashCode_WorkForEqualAndDifferentIds()
    {
        var a = new RelativeId(1, 5);
        var b = new RelativeId(1, 5);
        var c = new RelativeId(1, 6);
        var d = new RelativeId(2, 5);

        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals(b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());

        Assert.False(a == c);
        Assert.True(a != c);
        Assert.False(a.Equals(d));
        Assert.False(a.Equals("1.5"));

        var dict = new Dictionary<RelativeId, string> { { a, "found" } };
        Assert.Equal("found", dict[b]);
    }

    [Fact]
    public void CompareTo_OrdersBySourceIdThenLocalId()
    {
        var list = new List<RelativeId>
        {
            new RelativeId(2, 1),
            new RelativeId(-1, 10),
            new RelativeId(1, 5),
            new RelativeId(1, 2),
            new RelativeId(-1, 0),
        };

        list.Sort();

        Assert.Equal(new[]
        {
            new RelativeId(-1, 0),
            new RelativeId(-1, 10),
            new RelativeId(1, 2),
            new RelativeId(1, 5),
            new RelativeId(2, 1),
        }, list);
    }

    [Fact]
    public void ToString_FormatsSourceAndLocalId()
    {
        Assert.Equal("-1.-1", RelativeId.Default.ToString());
        Assert.Equal("3.42", new RelativeId(3, 42).ToString());
    }

    [Theory]
    [InlineData("3.42", true, 3, 42)]
    [InlineData("-1.-1", true, -1, -1)]
    [InlineData("0.0", true, 0, 0)]
    [InlineData(" 2 . 7 ", true, 2, 7)]
    [InlineData(null, false, -1, -1)]
    [InlineData("", false, -1, -1)]
    [InlineData("   ", false, -1, -1)]
    [InlineData("42", false, -1, -1)]
    [InlineData("1.2.3", false, -1, -1)]
    [InlineData("a.b", false, -1, -1)]
    [InlineData("1.b", false, -1, -1)]
    public void TryParse_HandlesValidAndInvalidInputs(string input, bool expectedSuccess, int expectedSource, int expectedLocal)
    {
        var success = RelativeId.TryParse(input, out var parsed);

        Assert.Equal(expectedSuccess, success);
        Assert.Equal(new RelativeId(expectedSource, expectedLocal), parsed);
    }

    [Fact]
    public void TypeConverter_ConvertsToAndFromString()
    {
        var converter = new RelativeId.Converter();

        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.False(converter.CanConvertFrom(typeof(int)));

        var id = new RelativeId(4, 19);
        var str = converter.ConvertTo(null, CultureInfo.InvariantCulture, id, typeof(string));
        Assert.Equal("4.19", str);

        var roundTripped = converter.ConvertFrom(null, CultureInfo.InvariantCulture, "4.19");
        Assert.Equal(id, roundTripped);
    }
}
