using Hp2BaseMod.Ui;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class Phase3UiHelpersTests
{
    [Fact]
    public void InPlacePuzzleTransition_UpdatesModStateOnRecenterAndRestore()
    {
        ModInterface.ResetForTesting();

        InPlacePuzzleTransition.RecenterGridAndPhoneInPlace(keepPhoneHidden: false);
        Assert.Equal(PuzzleGridPosition.Center, ModInterface.State.PuzzlePosition);
        Assert.False(ModInterface.State.CellphoneOnLeft);

        ModInterface.State.CellphoneOnLeft = true;
        InPlacePuzzleTransition.RestoreGridAndPhonePosition();
        Assert.Null(ModInterface.State.PuzzlePosition);
        Assert.False(ModInterface.State.CellphoneOnLeft);
    }
}
