namespace Hp2BaseMod;

/// <summary>
/// Context passed to custom <see cref="ITalkTopicHandler"/> implementations during date conversations.
/// </summary>
public sealed class TalkTopicContext
{
    public TalkManager TalkManager { get; }
    public ExpandedTalkManager ExpandedTalkManager { get; }
    public GirlPairDefinition GirlPair { get; }
    public PlayerFileGirlPair FileGirlPair { get; }
    public PuzzleStatusGirl StatusGirl { get; }
    public PuzzleStatusGirl OppositeStatusGirl { get; }
    public UiDoll TargetDoll { get; }
    public UiDoll OppositeDoll { get; }
    public PlayerFileGirl FileGirl { get; }
    public PlayerFileGirl OppositeFileGirl { get; }
    public bool AltGirl { get; }

    public TalkTopicContext(
        TalkManager talkManager,
        ExpandedTalkManager expandedTalkManager,
        GirlPairDefinition girlPair,
        PlayerFileGirlPair fileGirlPair,
        PuzzleStatusGirl statusGirl,
        PuzzleStatusGirl oppositeStatusGirl,
        UiDoll targetDoll,
        UiDoll oppositeDoll,
        PlayerFileGirl fileGirl,
        PlayerFileGirl oppositeFileGirl,
        bool altGirl)
    {
        TalkManager = talkManager;
        ExpandedTalkManager = expandedTalkManager;
        GirlPair = girlPair;
        FileGirlPair = fileGirlPair;
        StatusGirl = statusGirl;
        OppositeStatusGirl = oppositeStatusGirl;
        TargetDoll = targetDoll;
        OppositeDoll = oppositeDoll;
        FileGirl = fileGirl;
        OppositeFileGirl = oppositeFileGirl;
        AltGirl = altGirl;
    }
}

/// <summary>
/// Polymorphic handler for custom conversation topics beyond vanilla <see cref="TalkWithType"/> values.
/// </summary>
public interface ITalkTopicHandler
{
    /// <summary>
    /// Whether selecting this topic grants +2 relationship points.
    /// </summary>
    bool GrantsRelationshipPoints { get; }

    /// <summary>
    /// Called when the topic starts, before the first <see cref="TryAdvanceStep"/> call.
    /// </summary>
    void Start(TalkTopicContext context);

    /// <summary>
    /// Advances the conversation to <paramref name="nextStepIndex"/>.
    /// Return <see langword="true"/> when handled; return <see langword="false"/> to end talking via <c>TalkEnd</c>.
    /// </summary>
    bool TryAdvanceStep(TalkTopicContext context, int nextStepIndex);
}

/// <summary>
/// Optional interface implemented by <see cref="IGirlTalkHandler"/> implementations that select
/// custom <see cref="ITalkTopicHandler"/> instances instead of vanilla <see cref="TalkWithType"/> values.
/// </summary>
public interface ITalkTopicSelector
{
    /// <summary>
    /// Returns a custom topic handler for <paramref name="playerFileGirl"/>, or <see langword="null"/>
    /// to fall back to <see cref="IGirlTalkHandler.SelectTalkType"/>.
    /// </summary>
    ITalkTopicHandler SelectTopic(PlayerFileGirl playerFileGirl);
}
