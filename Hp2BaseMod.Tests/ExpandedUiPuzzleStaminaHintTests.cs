using Xunit;

namespace Hp2BaseMod.Tests;

public class ExpandedUiPuzzleStaminaHintTests
{
    [Fact]
    public void ResolvePuzzleStaminaCost_ReturnsZeroWhenStaminaSuppressed()
    {
        Assert.Equal(
            0,
            ExpandedUiPuzzleStaminaHint.ResolvePuzzleStaminaCost(
                suppressStaminaCost: true,
                gridState: PuzzleGameState.MOVING,
                sameGirlFocused: true,
                matchStaminaCost: 2));
    }

    [Fact]
    public void ResolvePuzzleStaminaCost_ReturnsCostOnlyWhenMovingFocusedGirlUnsuppressed()
    {
        Assert.Equal(
            2,
            ExpandedUiPuzzleStaminaHint.ResolvePuzzleStaminaCost(
                suppressStaminaCost: false,
                gridState: PuzzleGameState.MOVING,
                sameGirlFocused: true,
                matchStaminaCost: 2));

        Assert.Equal(
            0,
            ExpandedUiPuzzleStaminaHint.ResolvePuzzleStaminaCost(
                suppressStaminaCost: false,
                gridState: PuzzleGameState.WAITING,
                sameGirlFocused: true,
                matchStaminaCost: 2));

        Assert.Equal(
            0,
            ExpandedUiPuzzleStaminaHint.ResolvePuzzleStaminaCost(
                suppressStaminaCost: false,
                gridState: PuzzleGameState.MOVING,
                sameGirlFocused: false,
                matchStaminaCost: 2));
    }
}
