using System;
using System.Collections.Generic;
using DataLoader.Cutscenes;
using DataLoader.Cutscenes.Registry;
using Hp2BaseMod.ModGameData;
using Xunit;

namespace DataLoader.Tests;

public class CutsceneEditorTests
{
    private sealed class DummyFunctionalStep : FunctionalCutsceneStep
    {
        public DummyFunctionalStep() : base(done => done()) { }
    }

    [Fact]
    public void Registry_ResolvesAllBuiltInStepTypes_AndFunctionalSteps()
    {
        var registry = BuiltInStepDescriptors.CreateDefaultRegistry();

        foreach (CutsceneStepType stepType in Enum.GetValues(typeof(CutsceneStepType)))
        {
            var step = new CutsceneStepSubDefinition { stepType = stepType };
            var desc = registry.Resolve(step);
            Assert.NotNull(desc);
            Assert.Equal(stepType.ToString(), desc.Id);
        }

        var funcStep = new DummyFunctionalStep();
        var funcDesc = registry.Resolve(funcStep);
        Assert.IsType<FunctionalStepDescriptor>(funcDesc);
    }

    [Fact]
    public void DialogLineHelper_PurifyAndDurationAndPauses_WorkAsExpected()
    {
        var raw = "Hi▸▸ there!";
        Assert.Equal("Hi there!", DialogLineHelper.PurifyDialogText(raw));

        // 11 chars + 5 trailing = 16 * 0.05 = 0.80s
        var dur = DialogLineHelper.CalculateDuration(raw, (float?)null);
        Assert.Equal(0.80f, dur, 3);

        // Minimum duration 0.25s (empty = 5 trailing = 0.25s; short voiced 0.1s -> 0.25s)
        Assert.Equal(0.25f, DialogLineHelper.CalculateDuration("", (float?)null), 3);
        Assert.Equal(0.25f, DialogLineHelper.CalculateDuration("a", 0.1f), 3);

        // Insert pauses
        var inserted = DialogLineHelper.InsertPausesAt("Hello world", 5, 3);
        Assert.Equal("Hello▸▸▸ world", inserted);

        // Compute pause count for 0.5s unvoiced => 10
        Assert.Equal(10, DialogLineHelper.ComputePauseCountForSeconds(0.5f, "Hello", (float?)null));

        // Raw mouth character includes pauses and spaces (so mouth closes on pause/space)
        // "Hi▸▸ there!" + 5 trailing = 16 chars
        Assert.Null(DialogLineHelper.GetMouthCharAtPercent(raw, 0f));
        Assert.Equal('i', DialogLineHelper.GetMouthCharAtPercent(raw, 2f / 16f + 0.001f));
        Assert.Equal(DialogLineHelper.PauseChar, DialogLineHelper.GetMouthCharAtPercent(raw, 3f / 16f + 0.001f));
        Assert.Equal(' ', DialogLineHelper.GetMouthCharAtPercent(raw, 5f / 16f + 0.001f));
        Assert.Equal(DialogLineHelper.PauseChar, DialogLineHelper.GetMouthCharAtPercent(raw, 1.0f));
    }

    [Fact]
    public void DialogLineHelper_SortAndEvaluateExpressions_MaintainsOrder()
    {
        var line = new DialogLine
        {
            startExpression = new DialogLineExpression { expressionType = GirlExpressionType.NEUTRAL },
            endExpression = new DialogLineExpression { expressionType = GirlExpressionType.SHY },
            expressions = new List<DialogLineExpression>
            {
                new() { percentRead = 0.8f, expressionType = GirlExpressionType.HORNY },
                new() { percentRead = 0.25f, expressionType = GirlExpressionType.EXCITED, eyesClosed = true }
            }
        };

        DialogLineHelper.SortExpressions(line);
        Assert.Equal(0.25f, line.expressions[0].percentRead);
        Assert.Equal(0.8f, line.expressions[1].percentRead);

        Assert.Equal(GirlExpressionType.NEUTRAL, DialogLineHelper.EvaluateExpressionAtPercent(line, 0.1f).expressionType);
        Assert.Equal(GirlExpressionType.EXCITED, DialogLineHelper.EvaluateExpressionAtPercent(line, 0.5f).expressionType);
        Assert.Equal(GirlExpressionType.HORNY, DialogLineHelper.EvaluateExpressionAtPercent(line, 0.85f).expressionType);
        Assert.Equal(GirlExpressionType.SHY, DialogLineHelper.EvaluateExpressionAtPercent(line, 1.0f).expressionType);
    }

    [Fact]
    public void DialogLineHelper_TokenizeAndReconstruct_PreservesAndUpdatesPauses()
    {
        var raw = "Hey,▸▸ how are▸▸▸ you?▸";
        var tokens = DialogLineHelper.TokenizeWords(raw, out var suffix);

        Assert.Equal(4, tokens.Count);
        Assert.Equal("Hey,", tokens[0].WordText);
        Assert.Equal(0, tokens[0].LeadingPauses);
        Assert.Equal("how", tokens[1].WordText);
        Assert.Equal(2, tokens[1].LeadingPauses);
        Assert.Equal("are", tokens[2].WordText);
        Assert.Equal(0, tokens[2].LeadingPauses);
        Assert.Equal("you?", tokens[3].WordText);
        Assert.Equal(3, tokens[3].LeadingPauses);
        Assert.Equal("▸", suffix);
        Assert.Equal(raw, DialogLineHelper.ReconstructFromTokens(tokens, suffix));

        tokens[2].LeadingPauses = 4;
        Assert.Equal("Hey,▸▸ how ▸▸▸▸are▸▸▸ you?▸", DialogLineHelper.ReconstructFromTokens(tokens, suffix));

        // Verify character span indices and proportional gap fraction calculation
        Assert.Equal(4, tokens[1].GapStartCharIndex);
        Assert.Equal(7, tokens[1].StartCharIndex);
        Assert.Equal(10, tokens[1].EndCharIndex);

        // With 16 other chars + 1 whitespace = 17, requesting 50% gap fraction -> 16 pauses
        var pausesForHalf = DialogLineHelper.ComputePausesForGapFraction(tokens, suffix, 2, 0.5f);
        tokens[2].LeadingPauses = pausesForHalf;
        var total = DialogLineHelper.GetTotalEffectiveLength(DialogLineHelper.ReconstructFromTokens(tokens, suffix));
        var actualGapFrac = (float)(1 + pausesForHalf) / total;
        Assert.InRange(actualGapFrac, 0.45f, 0.55f);
    }

    [Fact]
    public void CutsceneStepCloner_DeepClonesStepsAndPreservesReferences()
    {
        var original = new List<CutsceneStepSubDefinition>
        {
            new()
            {
                stepType = CutsceneStepType.DIALOG_LINE,
                dialogLine = new DialogLine
                {
                    dialogText = "Hello",
                    expressions = new List<DialogLineExpression>
                    {
                        new() { expressionType = GirlExpressionType.EXCITED, percentRead = 0.4f }
                    }
                }
            }
        };

        var cloned = CutsceneStepCloner.CloneList(original);
        Assert.Single(cloned);
        Assert.NotSame(original[0], cloned[0]);
        Assert.NotSame(original[0].dialogLine, cloned[0].dialogLine);
        Assert.NotSame(original[0].dialogLine.expressions[0], cloned[0].dialogLine.expressions[0]);

        cloned[0].dialogLine.dialogText = "Modified";
        Assert.Equal("Hello", original[0].dialogLine.dialogText);
    }
}
