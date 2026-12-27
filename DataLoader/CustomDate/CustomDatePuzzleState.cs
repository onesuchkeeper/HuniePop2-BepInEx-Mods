using Hp2BaseMod;

namespace DataLoader.CustomDate;

/// <summary>
/// Registered puzzle type for arbitrary 2-character custom dates ("any 2 characters"),
/// delegating full rule, baggage, inventory, style, and sandbox handling to <see cref="PuzzleStateNormal"/>
/// and <see cref="PuzzleSetup"/>.
/// </summary>
public sealed class CustomDatePuzzleState : PuzzleStateNormal
{
    public new class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new CustomDatePuzzleState(gameState);
    }

    public CustomDatePuzzleState(IGameStateLocation owner) : base(owner) { }

    public override bool IsRepeatDate
        => Setup?.RelationshipStatus == GirlPairRelationshipType.LOVERS
            ? Game.Persistence.playerFile.storyProgress < PlayerFile.STORY_PROGRESS_COMPLETE
            : base.IsRepeatDate;
}
