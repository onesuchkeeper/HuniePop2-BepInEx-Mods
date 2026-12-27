using Hp2BaseMod;

namespace DataLoader.CustomDate;

/// <summary>
/// Stores the user's most recent custom date configuration during the play session
/// and DataLoader's registered Custom Date puzzle type ID.
/// </summary>
public static class CustomDateSession
{
    public static RelativeId CustomDatePuzzleStateId { get; internal set; }

    public static PuzzleSetup LastSetup { get; set; }

    public static bool IncludeAllLocations { get; set; }

    public static bool ReturnToOriginSim { get; set; } = true;

    public static void ResetLastSetup()
    {
        LastSetup = null;
        IncludeAllLocations = false;
        ReturnToOriginSim = true;
    }
}
