using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class PuzzleGridLayoutTests
{
    [Fact]
    public void DefaultDimensions_MatchVanillaLayout()
    {
        var layout = new PuzzleGridLayout(9, 7);

        Assert.Equal(9, layout.Cols);
        Assert.Equal(7, layout.Rows);
        Assert.Equal(1f, layout.TokenScale, 4);
        Assert.Equal(90f, layout.SlotStepX, 4);
        Assert.Equal(90f, layout.SlotStepY, 4);
        Assert.Equal(new Vector2(90f, 90f), layout.SlotSize);
        Assert.Equal(810f, layout.GridWidth, 4);
        Assert.Equal(630f, layout.GridHeight, 4);
        Assert.Equal(0f, layout.GetSideOffsetDeltaX(), 4);
        Assert.Equal(1f, layout.GetPixelsPerUnitMultiplier(), 4);

        Assert.Equal(new Vector2(-360f, 270f), layout.GetSlotPosition(0, 0));
        Assert.Equal(new Vector2(360f, -270f), layout.GetSlotPosition(8, 6));
        Assert.Equal(new Vector2(0f, 0f), layout.GetSlotPosition(4, 3));
        Assert.Equal(new Vector2(-360f, 360f), layout.GetSpawnerPosition(0));
    }

    [Fact]
    public void WiderGrid_ScalesDownToFitMaxWidth()
    {
        var layout = new PuzzleGridLayout(12, 7);

        Assert.Equal(0.75f, layout.TokenScale, 4);
        Assert.Equal(810f, layout.GridWidth, 3);
        Assert.Equal(472.5f, layout.GridHeight, 3);
        Assert.Equal(67.5f, layout.SlotStepX, 3);
        Assert.Equal(67.5f, layout.SlotStepY, 3);
        Assert.Equal(0f, layout.GetSideOffsetDeltaX(), 3);
        Assert.Equal(1f / 0.75f, layout.GetPixelsPerUnitMultiplier(), 4);
    }

    [Fact]
    public void TallerGrid_ScalesDownToFitMaxHeightAndShiftsSidesInward()
    {
        var layout = new PuzzleGridLayout(9, 14);

        Assert.Equal(0.5f, layout.TokenScale, 4);
        Assert.Equal(405f, layout.GridWidth, 3);
        Assert.Equal(630f, layout.GridHeight, 3);
        Assert.Equal(45f, layout.SlotSize.x, 3);
        Assert.Equal(45f, layout.SlotSize.y, 3);
        Assert.Equal(202.5f, layout.GetSideOffsetDeltaX(), 3);
        Assert.Equal(2f, layout.GetPixelsPerUnitMultiplier(), 4);
    }

    [Fact]
    public void SmallerGrid_DoesNotScaleTokensUpPastOne()
    {
        var layout = new PuzzleGridLayout(5, 4);

        Assert.Equal(1f, layout.TokenScale, 4);
        Assert.Equal(450f, layout.GridWidth, 3);
        Assert.Equal(360f, layout.GridHeight, 3);
        Assert.Equal(90f, layout.SlotSize.x, 3);
        Assert.Equal(180f, layout.GetSideOffsetDeltaX(), 3);
    }

    [Fact]
    public void NonPositiveDimensions_AreClampedToAtLeastOne()
    {
        var layout = new PuzzleGridLayout(0, -3);

        Assert.Equal(1, layout.Cols);
        Assert.Equal(1, layout.Rows);
        Assert.Equal(1f, layout.TokenScale, 4);
        Assert.Equal(Vector2.zero, layout.GetSlotPosition(0, 0));
    }

    [Fact]
    public void GridImagesAndGuides_ScalePaddingWithTokenScale()
    {
        var layout = new PuzzleGridLayout(18, 14);

        Assert.Equal(0.5f, layout.TokenScale, 4);
        Assert.Equal(new Vector2(828f, 648f), layout.GetGridImageSize(new Vector2(36f, 36f)));
        Assert.Equal(new Vector2(904f, 724f), layout.GetGridImageSize(new Vector2(94f, 94f), scalePadding: false));
        Assert.Equal(2f, layout.GetPixelsPerUnitMultiplier(scaleWithTokens: true), 4);
        Assert.Equal(1f, layout.GetPixelsPerUnitMultiplier(scaleWithTokens: false), 4);
        Assert.Equal(new Vector2(820f, 45f), layout.GetGuideHorizontalSize(20f, 90f));
        Assert.Equal(new Vector2(45f, 640f), layout.GetGuideVerticalSize(90f, 20f));
    }

    [Fact]
    public void ResolveGridImagePadding_HandlesTiledBorderAndExplicitOverride()
    {
        var layout = new PuzzleGridLayout(18, 14);

        var fallbackPadding = layout.ResolveGridImagePadding(
            isOverrideSprite: false,
            spriteBorder: Vector4.zero,
            spriteRectSize: Vector2.zero,
            spritePixelsPerUnit: 100f,
            Image.Type.Tiled,
            new Vector2(36f, 36f),
            overridePadding: null);

        Assert.Equal(new Vector2(36f, 36f), fallbackPadding);

        var pureTiledPadding = layout.ResolveGridImagePadding(
            isOverrideSprite: true,
            spriteBorder: Vector4.zero,
            spriteRectSize: new Vector2(180f, 180f),
            spritePixelsPerUnit: 100f,
            Image.Type.Tiled,
            new Vector2(36f, 36f),
            overridePadding: null);

        Assert.Equal(Vector2.zero, pureTiledPadding);

        var borderedTiledPadding = layout.ResolveGridImagePadding(
            isOverrideSprite: true,
            spriteBorder: new Vector4(16f, 12f, 16f, 12f),
            spriteRectSize: new Vector2(212f, 204f),
            spritePixelsPerUnit: 100f,
            Image.Type.Tiled,
            new Vector2(36f, 36f),
            overridePadding: null);

        Assert.Equal(new Vector2(32f, 24f), borderedTiledPadding);
        Assert.Equal(new Vector2(826f, 642f), layout.GetGridImageSize(borderedTiledPadding));

        var explicitPadding = layout.ResolveGridImagePadding(
            isOverrideSprite: false,
            spriteBorder: Vector4.zero,
            spriteRectSize: Vector2.zero,
            spritePixelsPerUnit: 100f,
            Image.Type.Sliced,
            new Vector2(36f, 36f),
            overridePadding: new Vector2(12f, 24f));

        Assert.Equal(new Vector2(12f, 24f), explicitPadding);
    }

    [Fact]
    public void GetAlignedTiledPatternRect_AlignsTopRowForOddAndEvenRows()
    {
        var oddLayout = new PuzzleGridLayout(9, 7);
        oddLayout.GetAlignedTiledPatternRect(180f, out var oddSize, out var oddPos);

        Assert.Equal(new Vector2(810f, 720f), oddSize);
        Assert.Equal(new Vector2(0f, -45f), oddPos);
        Assert.Equal(315f, oddPos.y + oddSize.y * 0.5f, 4);

        var evenScaledLayout = new PuzzleGridLayout(12, 10);
        evenScaledLayout.GetAlignedTiledPatternRect(180f, out var evenSize, out var evenPos);

        Assert.Equal(new Vector2(756f, 630f), evenSize);
        Assert.Equal(Vector2.zero, evenPos);

        var oddScaledLayout = new PuzzleGridLayout(12, 11);
        oddScaledLayout.GetAlignedTiledPatternRect(180f, out var oddScaledSize, out var oddScaledPos);

        var step = oddScaledLayout.SlotStepY;
        Assert.Equal(12 * step, oddScaledSize.x, 3);
        Assert.Equal(12 * step, oddScaledSize.y, 3);
        Assert.Equal(oddScaledLayout.GridHeight * 0.5f, oddScaledPos.y + oddScaledSize.y * 0.5f, 3);
    }

    [Fact]
    public void ModState_HasExpectedDefaultPuzzleGridProperties()
    {
        ModInterface.ResetForTesting();

        Assert.Equal(PuzzleManager.GRID_COLS, ModInterface.State.PuzzleGridCols);
        Assert.Equal(PuzzleManager.GRID_ROWS, ModInterface.State.PuzzleGridRows);
        Assert.Null(ModInterface.State.PuzzleGridColsOverride);
        Assert.Null(ModInterface.State.PuzzleGridRowsOverride);
        Assert.Equal(PuzzleManager.GRID_COLS, ModInterface.State.EffectivePuzzleGridCols);
        Assert.Equal(PuzzleManager.GRID_ROWS, ModInterface.State.EffectivePuzzleGridRows);

        // Non-positive overrides are ignored; positive overrides take precedence
        ModInterface.State.PuzzleGridColsOverride = -1;
        ModInterface.State.PuzzleGridRowsOverride = 0;
        Assert.Equal(PuzzleManager.GRID_COLS, ModInterface.State.EffectivePuzzleGridCols);
        Assert.Equal(PuzzleManager.GRID_ROWS, ModInterface.State.EffectivePuzzleGridRows);

        ModInterface.State.PuzzleGridColsOverride = 11;
        ModInterface.State.PuzzleGridRowsOverride = 8;
        Assert.Equal(11, ModInterface.State.EffectivePuzzleGridCols);
        Assert.Equal(8, ModInterface.State.EffectivePuzzleGridRows);
        Assert.NotNull(ModInterface.State.PuzzleGridVisuals);
        Assert.Null(ModInterface.State.PuzzleGridVisuals.BackgroundTileMask);
        Assert.Null(ModInterface.State.PuzzleGridVisuals.BackgroundTiles);
        Assert.Null(ModInterface.State.PuzzleGridVisuals.ForegroundStripesMask);
        Assert.Null(ModInterface.State.PuzzleGridVisuals.ForegroundStripes);
    }

    [Fact]
    public void TokenWeightHelpers_ScaleReplenishAndFallbackWhenDepleted()
    {
        var status = TestFixtures.CreateUninitialized<PuzzleStatus>();
        var tokenStatusList = new List<PuzzleStatusToken>();
        typeof(PuzzleStatus).GetField("_tokenStatus", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(status, tokenStatusList);

        var t1 = TestFixtures.CreateUninitialized<TokenDefinition>();
        t1.weight = 4;
        t1.bonusWeight = 3;
        var t2 = TestFixtures.CreateUninitialized<TokenDefinition>();
        t2.weight = 2;
        t2.bonusWeight = 5;

        var st1 = TestFixtures.CreateUninitialized<PuzzleStatusToken>();
        var st2 = TestFixtures.CreateUninitialized<PuzzleStatusToken>();
        var fStatus = typeof(PuzzleStatusToken).GetField("_status", BindingFlags.Instance | BindingFlags.NonPublic);
        var fDef = typeof(PuzzleStatusToken).GetField("_tokenDefinition", BindingFlags.Instance | BindingFlags.NonPublic);
        var fCurr = typeof(PuzzleStatusToken).GetField("_currentWeight", BindingFlags.Instance | BindingFlags.NonPublic);
        var fBonus = typeof(PuzzleStatusToken).GetField("_bonusCurrentWeight", BindingFlags.Instance | BindingFlags.NonPublic);

        fStatus.SetValue(st1, status);
        fDef.SetValue(st1, t1);
        fCurr.SetValue(st1, 4);
        fBonus.SetValue(st1, 3);

        fStatus.SetValue(st2, status);
        fDef.SetValue(st2, t2);
        fCurr.SetValue(st2, 2);
        fBonus.SetValue(st2, 5);

        tokenStatusList.Add(st1);
        tokenStatusList.Add(st2);

        // Scaling 3x adds 2x base and bonus weights
        ExpandedUiPuzzleGrid.ScaleTokenWeights(tokenStatusList, 3, d => d.weight);
        Assert.Equal(12, st1.GetCurrentWeight());
        Assert.Equal(6, st2.GetCurrentWeight());
        Assert.Equal(9, (int)fBonus.GetValue(st1));
        Assert.Equal(15, (int)fBonus.GetValue(st2));

        // Deplete all weights to 0, then verify replenishment restores base weights
        fCurr.SetValue(st1, 0);
        fCurr.SetValue(st2, 0);
        Assert.True(ExpandedUiPuzzleGrid.TryReplenishDepletedWeights(status, new HashSet<TokenDefinition>(), d => d.weight));
        Assert.Equal(4, st1.GetCurrentWeight());
        Assert.Equal(2, st2.GetCurrentWeight());

        // If only excluded tokens have remaining weight, replenishment returns false and fallback selects eligible token
        fCurr.SetValue(st2, 0);
        var exclude = new HashSet<TokenDefinition> { t1 };
        Assert.False(ExpandedUiPuzzleGrid.TryReplenishDepletedWeights(status, exclude, d => d.weight));
        Assert.Equal(1, ExpandedUiPuzzleGrid.SelectFallbackTokenIndex(status, exclude, (min, max) => min, d => d.weight));

        // If all tokens are excluded, fallback still finds a valid token instead of returning -1
        Assert.InRange(ExpandedUiPuzzleGrid.SelectFallbackTokenIndex(status, new HashSet<TokenDefinition> { t1, t2 }, (min, max) => min, d => d.weight), 0, 1);
    }

    [Fact]
    public void GetSideEdgeOffsetsX_AccountsForNarrowColumnsAndScaledBorderPadding()
    {
        var padX = 112f;

        // Narrow grid (5x7): TokenScale stays 1.0, both left and right edges move inward by (810 - 450) / 2 = 180
        var narrow = new PuzzleGridLayout(5, 7);
        narrow.GetSideEdgeOffsetsX(
            narrow.BaseGridWidth + padX,
            narrow.GetGridImageSize(new Vector2(padX, padX), true).x,
            0f,
            0f,
            out var narrowLeft,
            out var narrowRight);
        Assert.Equal(180f, narrowLeft, 3);
        Assert.Equal(-180f, narrowRight, 3);

        // Narrow and tall grid (5x9): TokenScale = 7/9 < 1, scaled frame padding shrinks alongside GridWidth
        var narrowTall = new PuzzleGridLayout(5, 9);
        narrowTall.GetSideEdgeOffsetsX(
            narrowTall.BaseGridWidth + padX,
            narrowTall.GetGridImageSize(new Vector2(padX, padX), true).x,
            0f,
            0f,
            out var scaledLeft,
            out var scaledRight);
        var expectedScaled = narrowTall.GetSideOffsetDeltaX() + padX * (1f - narrowTall.TokenScale) * 0.5f;
        Assert.Equal(expectedScaled, scaledLeft, 3);
        Assert.Equal(-expectedScaled, scaledRight, 3);

        // Fixed border padding (ScaleWithTokens = false) only shifts by slot GridWidth delta
        narrowTall.GetSideEdgeOffsetsX(
            narrowTall.BaseGridWidth + padX,
            narrowTall.GetGridImageSize(new Vector2(padX, padX), false).x,
            0f,
            0f,
            out var fixedLeft,
            out var fixedRight);
        Assert.Equal(narrowTall.GetSideOffsetDeltaX(), fixedLeft, 3);
        Assert.Equal(-narrowTall.GetSideOffsetDeltaX(), fixedRight, 3);
    }
}
