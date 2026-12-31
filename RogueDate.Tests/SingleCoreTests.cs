using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Hp2BaseMod;
using SingleCore;
using Xunit;

namespace RogueDate.Tests;

public class SingleCoreTests
{
    private static readonly FieldInfo F_CACHED_PTR =
        typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic);

    private static int _nextUnityPtr = 1000;

    private static T CreateUnityDef<T>() where T : UnityEngine.Object
    {
        var obj = (T)FormatterServices.GetUninitializedObject(typeof(T));
        F_CACHED_PTR.SetValue(obj, new IntPtr(_nextUnityPtr++));
        return obj;
    }

    [Fact]
    public void ShouldCancelSingleDateAilment_BlocksBuiltInAndExtraIds()
    {
        var commitmentIssues = CreateUnityDef<AilmentDefinition>();
        commitmentIssues.id = 28;
        commitmentIssues.triggers = new List<AilmentTriggerSubDefinition>();

        var selfEffacing = CreateUnityDef<AilmentDefinition>();
        selfEffacing.id = 31;
        selfEffacing.triggers = new List<AilmentTriggerSubDefinition>();

        var customAilment = CreateUnityDef<AilmentDefinition>();
        customAilment.id = 999;
        customAilment.triggers = new List<AilmentTriggerSubDefinition>();
        var extraDisabled = new HashSet<RelativeId> { new(-1, 999) };

        Assert.True(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(commitmentIssues));
        Assert.True(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(selfEffacing));
        Assert.False(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(customAilment));
        Assert.True(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(customAilment, extraDisabled));
    }

    [Fact]
    public void ShouldCancelSingleDateAilment_BlocksExhaustionAndFocusOnlyTriggers()
    {
        var focusOnly = CreateUnityDef<AilmentDefinition>();
        focusOnly.id = 500;
        focusOnly.triggers = new List<AilmentTriggerSubDefinition>
        {
            new() { triggerType = AilmentTriggerType.ON_FOCUS },
            new() { triggerType = AilmentTriggerType.ON_EXHAUSTION }
        };

        var mixed = CreateUnityDef<AilmentDefinition>();
        mixed.id = 501;
        mixed.triggers = new List<AilmentTriggerSubDefinition>
        {
            new() { triggerType = AilmentTriggerType.ON_FOCUS },
            new() { triggerType = AilmentTriggerType.POST_MOVE }
        };

        Assert.True(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(focusOnly, cancelFocusOrExhaustionOnly: true));
        Assert.False(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(focusOnly, cancelFocusOrExhaustionOnly: false));
        Assert.False(SingleDatePuzzleRulesHelper.ShouldCancelSingleDateAilment(mixed, cancelFocusOrExhaustionOnly: true));
    }

    [Fact]
    public void GridDimensionsSaveAndRestore_RoundTripsState()
    {
        var origCols = ModInterface.State.PuzzleGridCols;
        var origRows = ModInterface.State.PuzzleGridRows;

        try
        {
            ModInterface.State.PuzzleGridCols = 9;
            ModInterface.State.PuzzleGridRows = 7;

            var hasSaved = false;
            var savedCols = 0;
            var savedRows = 0;

            SingleDatePuzzleRulesHelper.ApplyAndSaveGridDimensions(
                8, 8, respectOverrides: false,
                ref hasSaved, ref savedCols, ref savedRows);

            Assert.True(hasSaved);
            Assert.Equal(8, ModInterface.State.PuzzleGridCols);
            Assert.Equal(8, ModInterface.State.PuzzleGridRows);

            SingleDatePuzzleRulesHelper.RestoreGridDimensions(ref hasSaved, savedCols, savedRows);

            Assert.False(hasSaved);
            Assert.Equal(9, ModInterface.State.PuzzleGridCols);
            Assert.Equal(7, ModInterface.State.PuzzleGridRows);
        }
        finally
        {
            ModInterface.State.PuzzleGridCols = origCols;
            ModInterface.State.PuzzleGridRows = origRows;
        }
    }

    [Fact]
    public void GirlEmptySlotChecks_HandleNullGracefully()
    {
        Assert.False(SingleDollLayoutHelper.IsEmptySlotGirl(null));
        Assert.False(SingleDollLayoutHelper.IsRealGirl(null));
    }
}
