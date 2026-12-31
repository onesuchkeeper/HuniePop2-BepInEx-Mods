using System;
using DG.Tweening;

namespace Hp2BaseMod;

public class ArrivalCompletedArgs
{
    public CutsceneDefinition ArrivalCutscene;
}

public class ResolveDollStylesArgs
{
    /// <summary>The location dolls are being styled for.</summary>
    public LocationDefinition Location;
 
    /// <summary>The currently loaded pair, or null if none is loaded (e.g. Hub).</summary>
    public GirlPairDefinition GirlPair;
 
    /// <summary>Whether the pair's left/right sides are currently flipped.</summary>
    public bool SidesFlipped;
}

public class LocationArriveArgs
{ 
    /// <summary>
    /// The location to arrive at.
    /// </summary>
    public LocationDefinition locationDef;

    /// <summary>
    /// The pair to be at the location we arrive at
    /// </summary>
    public GirlPairDefinition girlPairDef;

    /// <summary>
    /// If the sides of the pair should be flipped
    /// </summary>
    public bool sidesFlipped;

    /// <summary>
    /// If this is the first arrival in the game session
    /// </summary>
    public bool initialArrive;

    /// <summary>
    /// Whether arriving at this location should autosave the game (ignored on initial arrival).
    /// </summary>
    public bool autosave;

    /// <summary>
    /// If the cellphone should be placed on the left when arriving
    /// </summary>
    public bool cellphoneOnLeft;

    /// <summary>
    /// Optional explicit horizontal alignment for the puzzle and status UI
    /// (<see cref="PuzzleGridPosition.Left"/>, <see cref="PuzzleGridPosition.Center"/>, or <see cref="PuzzleGridPosition.Right"/>).
    /// </summary>
    public PuzzleGridPosition? puzzlePosition;

    /// <summary>
    /// Cutscene to play when arriving
    /// </summary>
    public CutsceneDefinition arrivalCutscene;

    /// <summary>
    /// The location the player is arriving from.
    /// </summary>
    public LocationDefinition previousLocationDef;
}

public class LocationArriveReadonlyArgs
{
    /// <summary>
    /// The location to arrive at.
    /// </summary>
    public LocationDefinition locationDef => _arriveArgs.locationDef;

    /// <summary>
    /// The pair to be at the location we arrive at
    /// </summary>
    public GirlPairDefinition girlPairDef => _arriveArgs.girlPairDef;

    /// <summary>
    /// If the sides of the pair should be flipped
    /// </summary>
    public bool sidesFlipped => _arriveArgs.sidesFlipped;

    /// <summary>
    /// If this is the first arrival in the game session
    /// </summary>
    public bool initialArrive => _arriveArgs.initialArrive;

    /// <summary>
    /// Whether arriving at this location should autosave the game (ignored on initial arrival).
    /// </summary>
    public bool autosave => _arriveArgs.autosave;

    /// <summary>
    /// If the cellphone should be placed on the left when arriving
    /// </summary>
    public bool cellphoneOnLeft => _arriveArgs.cellphoneOnLeft;

    /// <summary>
    /// Optional explicit horizontal alignment for the puzzle and status UI.
    /// </summary>
    public PuzzleGridPosition? puzzlePosition => _arriveArgs.puzzlePosition;

    /// <summary>
    /// Cutscene to play when arriving
    /// </summary>
    public CutsceneDefinition arrivalCutscene => _arriveArgs.arrivalCutscene;

    /// <summary>
    /// The location the player is arriving from.
    /// </summary>
    public LocationDefinition previousLocationDef => _arriveArgs.previousLocationDef;

    private LocationArriveArgs _arriveArgs;

    public LocationArriveReadonlyArgs(LocationArriveArgs arriveArgs)
    {
        _arriveArgs = arriveArgs;
    }
}

public class LocationArriveCancelArgs : LocationArriveReadonlyArgs
{ 
    /// <summary>
    /// If set to true, aborts the arrival transition.
    /// </summary>
    public bool Canceled;

    public LocationArriveCancelArgs(LocationArriveArgs arriveArgs) 
        : base(arriveArgs)
    {

    }
}

/// <summary>
/// Args used in <see cref="ModEvents.LocationArriveSequence"/>.
/// </summary>
public class LocationArriveSequenceArgs : EventArgs
{
    /// <summary>
    /// Sequence played upon arriving.
    /// </summary>
    public Sequence Sequence;

    /// <summary>
    /// Position left doll should move to on arrival.
    /// </summary>
    public DollPositionType LeftDollPosition;

    /// <summary>
    /// Position right doll should move to on arrival.
    /// </summary>
    public DollPositionType RightDollPosition;
}

public class LocationDepartArgs
{
    public LocationDefinition to;
    public LocationDefinition from;
    public GirlPairDefinition girlPairDef;
    public bool sidesFlipped;

    /// <summary>
    /// Set to true to cancel standard LocationManager.Depart execution.
    /// </summary>
    public bool Canceled;

    /// <summary>
    /// Transition instance to use for this departure/arrival.
    /// </summary>
    public LocationTransition transition;
}

/// <summary>
/// Args used in <see cref="ModEvents.LocationDepartSequence"/>.
/// </summary>
public class LocationDepartSequenceArgs : EventArgs
{
    /// <summary>
    /// Sequence played when departing location.
    /// </summary>
    public Sequence Sequence;

    /// <summary>
    /// Whether the left doll slides off-screen to <see cref="DollPositionType.HIDDEN"/> during departure.
    /// </summary>
    public bool SlideLeftDollOut = true;

    /// <summary>
    /// Whether the right doll slides off-screen to <see cref="DollPositionType.HIDDEN"/> during departure.
    /// </summary>
    public bool SlideRightDollOut = true;
}

public class LocationSettledArgs
{
    public UiWindow actionBubblesWindow;

    public bool hasArrivalCutscene;
}