using System;
using System.Linq;
using Hp2BaseMod.Elements;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

public class IntSetCheckerAndRangeSetTests
{
    [Fact]
    public void IntSetChecker_HandlesNullAndEmpty()
    {
        var fromNull = new IntSetChecker(null);
        var fromEmpty = new IntSetChecker(Array.Empty<int>());

        Assert.False(fromNull.Contains(0));
        Assert.False(fromEmpty.Contains(0));
    }

    [Fact]
    public void IntSetChecker_CompressesContiguousAndNegativeRanges()
    {
        var checker = new IntSetChecker(new[] { 5, -3, -2, -1, 5, 10, 11, 12, 0 });

        foreach (var n in new[] { -3, -2, -1, 0, 5, 10, 11, 12 })
        {
            Assert.True(checker.Contains(n));
        }

        foreach (var n in new[] { -4, 1, 4, 6, 9, 13 })
        {
            Assert.False(checker.Contains(n));
        }
    }

    [Fact]
    public void RangeSet_MaintainsSortedUniqueValuesAndMergesBoundaries()
    {
        var set = new RangeSet<int>(new IntOperator(), new[] { 5, 1, 3, 2, 5, 4, 10, 12 });

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 10, 12 }, set.ToArray());
        Assert.True(set.Contains(3));
        Assert.False(set.Contains(6));

        // Adding 11 bridges [10, 10] and [12, 12] into [10, 12]
        set.Add(11);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 10, 11, 12 }, set.ToArray());
        Assert.Equal("[1, 5], [10, 12]", set.ToString());

        // Removing middle value splits range
        set.Remove(3);
        Assert.False(set.Contains(3));
        Assert.Equal(new[] { 1, 2, 4, 5, 10, 11, 12 }, set.ToArray());
    }

    [Fact]
    public void RangeSet_AddRangeAndAddUnused_WorkAcrossGaps()
    {
        var set = new RangeSet<int>(new IntOperator());
        set.AddRange(0, 2);
        set.AddRange(4, 5);

        // Next unused fills the gap at 3 and merges [0,2] with [4,5]
        var unused = set.AddUnused();
        Assert.Equal(3, unused);
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, set.ToArray());

        // Next unused extends max to 6
        Assert.Equal(6, set.AddUnused());
        Assert.True(set.Contains(6));

        set.Clear();
        Assert.Empty(set);
    }

    [Fact]
    public void RangeSet_AddRangeThrowsWhenMinGreaterThanMax()
    {
        var set = new RangeSet<int>(new IntOperator());
        Assert.Throws<ArgumentException>(() => set.AddRange(5, 2));
    }
}
