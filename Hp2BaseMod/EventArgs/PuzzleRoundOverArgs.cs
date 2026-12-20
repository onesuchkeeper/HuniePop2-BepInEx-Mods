namespace Hp2BaseMod;

public class PuzzleRoundOverArgs
{
    public enum CutsceneType
    {
        None,
        AttractToLovers,
        CompatToAttract
    }

    public CutsceneType LevelUpType;
    public bool IsSexDate;
    public bool IsGameOver;
    public bool IsSuccess;

    /// <summary>
    /// The active <see cref="PuzzleStatus"/> during round over, when available.
    /// </summary>
    public PuzzleStatus PuzzleStatus;

    /// <summary>
    /// Whether the completed round was a bonus round.
    /// </summary>
    public bool IsBonusRound;

    /// <summary>
    /// Optional round-over cutscene override (or populated cutscene after selection).
    /// </summary>
    public CutsceneDefinition RoundOverCutscene;

    /// <summary>
    /// Optional new-round cutscene override (or populated cutscene after selection).
    /// </summary>
    public CutsceneDefinition NewRoundCutscene;

    public override string ToString()
        => $"IsSexDate: {IsSexDate} IsGameOver: {IsGameOver}, IsSuccess: {IsSuccess}, LevelUpType: {LevelUpType}";
}
