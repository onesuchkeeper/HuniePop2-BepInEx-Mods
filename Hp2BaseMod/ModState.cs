namespace Hp2BaseMod;

/// <summary>
/// Horizontal alignment of the puzzle grid and status UI.
/// </summary>
public enum PuzzleGridPosition
{
    Left = -1,
    Center = 0,
    Right = 1
}

/// <summary>
/// Values for controlling some basic game functions.
/// </summary>
public class ModState
{
    /// <summary>
    /// The number of favorite question options displayed when asking.
    /// </summary>
    public int FavQuestionOptionCount = 3;

    /// <summary>
    /// If the cellphone ui should appear on the left, same position as in the hub.
    /// </summary>
    public bool CellphoneOnLeft;

    /// <summary>
    /// Explicit horizontal position of the puzzle grid (<see cref="PuzzleGridPosition.Left"/>,
    /// <see cref="PuzzleGridPosition.Center"/>, or <see cref="PuzzleGridPosition.Right"/>).
    /// When <c>null</c>, falls back to <see cref="CellphoneOnLeft"/>.
    /// </summary>
    public PuzzleGridPosition? PuzzlePosition;

    /// <summary>
    /// Effective horizontal position of the puzzle grid, resolving <see cref="PuzzlePosition"/>
    /// or falling back to <see cref="CellphoneOnLeft"/>.
    /// </summary>
    public PuzzleGridPosition EffectivePuzzlePosition
        => PuzzlePosition ?? (CellphoneOnLeft ? PuzzleGridPosition.Left : PuzzleGridPosition.Center);

    /// <summary>
    /// Multiplies the speed at which you get rewards after the date (the fruit)
    /// </summary>
    public float RewardSpeedMult = 1f;

    /// <summary>
    /// When true, Hp2BaseMod UI patches set <c>useSpriteMesh = true</c> on modded sprite <see cref="UnityEngine.UI.Image"/> components.
    /// </summary>
    public bool UseSpriteMeshForModdedImages;

    /// <summary>
    /// Number of player inventory slots. Defaults to <see cref="PlayerFile.INVENTORY_SLOT_COUNT"/> (35).
    /// </summary>
    public int InventorySlotCount = PlayerFile.INVENTORY_SLOT_COUNT;

    /// <summary>
    /// Base number of columns in the puzzle grid. Defaults to <see cref="PuzzleManager.GRID_COLS"/> (9).
    /// </summary>
    public int PuzzleGridCols = PuzzleManager.GRID_COLS;

    /// <summary>
    /// Base number of rows in the puzzle grid. Defaults to <see cref="PuzzleManager.GRID_ROWS"/> (7).
    /// </summary>
    public int PuzzleGridRows = PuzzleManager.GRID_ROWS;

    /// <summary>
    /// Optional global override for the number of columns in the puzzle grid. Applied when greater than 0.
    /// </summary>
    public int? PuzzleGridColsOverride;

    /// <summary>
    /// Optional global override for the number of rows in the puzzle grid. Applied when greater than 0.
    /// </summary>
    public int? PuzzleGridRowsOverride;

    /// <summary>
    /// Effective puzzle grid columns: <see cref="PuzzleGridColsOverride"/> when greater than 0, otherwise <see cref="PuzzleGridCols"/>.
    /// </summary>
    public int EffectivePuzzleGridCols => System.Math.Max(1, PuzzleGridColsOverride is int cols && cols > 0 ? cols : PuzzleGridCols);

    /// <summary>
    /// Effective puzzle grid rows: <see cref="PuzzleGridRowsOverride"/> when greater than 0, otherwise <see cref="PuzzleGridRows"/>.
    /// </summary>
    public int EffectivePuzzleGridRows => System.Math.Max(1, PuzzleGridRowsOverride is int rows && rows > 0 ? rows : PuzzleGridRows);

    /// <summary>
    /// Scalable visual overrides for the puzzle grid UI.
    /// </summary>
    public PuzzleGridVisuals PuzzleGridVisuals => x_puzzleGridVisuals;
    private readonly PuzzleGridVisuals x_puzzleGridVisuals = new PuzzleGridVisuals();
}
