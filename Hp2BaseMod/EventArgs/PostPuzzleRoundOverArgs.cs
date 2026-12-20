namespace Hp2BaseMod;

/// <summary>
/// Event arguments raised after any puzzle state finishes computing round-over outcomes
/// and cutscenes, allowing mods to inspect state or override round-over / new-round cutscenes.
/// </summary>
public class PostPuzzleRoundOverArgs
{
    /// <summary>
    /// Initializes a new instance of <see cref="PostPuzzleRoundOverArgs"/>.
    /// </summary>
    public PostPuzzleRoundOverArgs(
        PuzzleManager puzzleManager,
        IPuzzleState puzzleState,
        PuzzleStatus puzzleStatus,
        PuzzleRoundOverContext context,
        bool isBonusRound)
    {
        PuzzleManager = puzzleManager;
        PuzzleState = puzzleState;
        PuzzleStatus = puzzleStatus;
        Context = context;
        IsBonusRound = isBonusRound;
    }

    /// <summary>
    /// The active <see cref="PuzzleManager"/> instance.
    /// </summary>
    public PuzzleManager PuzzleManager { get; }

    /// <summary>
    /// The active <see cref="IPuzzleState"/> that processed the round over.
    /// </summary>
    public IPuzzleState PuzzleState { get; }

    /// <summary>
    /// The current <see cref="PuzzleStatus"/>.
    /// </summary>
    public PuzzleStatus PuzzleStatus { get; }

    /// <summary>
    /// The mutable round-over context.
    /// </summary>
    public PuzzleRoundOverContext Context { get; }

    /// <summary>
    /// Whether the date / puzzle ended.
    /// </summary>
    public bool IsGameOver
    {
        get => Context.GameOver;
        set => Context.GameOver = value;
    }

    /// <summary>
    /// Whether the round succeeded.
    /// </summary>
    public bool IsSuccess
    {
        get => Context.RoundSucceeded;
        set => Context.RoundSucceeded = value;
    }

    /// <summary>
    /// Whether this round was a bonus round.
    /// </summary>
    public bool IsBonusRound { get; }

    /// <summary>
    /// The round-over cutscene selected by the puzzle state (mutable).
    /// </summary>
    public CutsceneDefinition RoundOverCutscene
    {
        get => Context.RoundOverCutscene;
        set => Context.RoundOverCutscene = value;
    }

    /// <summary>
    /// The new-round cutscene selected by the puzzle state (mutable).
    /// </summary>
    public CutsceneDefinition NewRoundCutscene
    {
        get => Context.NewRoundCutscene;
        set => Context.NewRoundCutscene = value;
    }
}
