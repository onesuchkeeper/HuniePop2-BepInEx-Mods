using System.Linq;
using System.Runtime.CompilerServices;
using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs;

/// <summary>
/// Isolated access to optional <c>SingleDate</c> APIs. Only invoke methods here after confirming <see cref="Plugin.HasSingleDate"/>.
/// </summary>
internal static class SingleDateBridge
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool IsCurrentDateSingle()
    {
        var pair = Game.Persistence?.playerFile?.girlPairDefinition;
        return pair != null && SingleDate.State.IsSingle(pair);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static float GetBrokenMult()
        => SingleDate.State.GetBrokenMult();

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void SimulateThreeBrokenHeartUpset(ExpandedPuzzleStatus puzzleStatus, PuzzleStatusGirl girl)
    {
        var statusCore = Game.Session.Puzzle.puzzleStatus;
        var allotment = -Mathf.Max(1, Mathf.FloorToInt(statusCore.affection * SingleDate.State.GetBrokenMult()));
        puzzleStatus.AddResourceValue(PuzzleResourceId.AffectionTalent, allotment * 3, true);

        girl.stamina -= girl.stamina;
        girl.GetExpansion().OnBrokenHeartMatched(3);
        statusCore.CheckChanges();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool HasMetSingleDatePrerequisites(RelativeId tiffanyId, RelativeId audreyId)
    {
        var playerFile = Game.Persistence?.playerFile;
        if (playerFile?.girlPairs == null)
        {
            return false;
        }

        var tiffanyPair = FindSingleDatePair(playerFile, tiffanyId);
        var audreyPair = FindSingleDatePair(playerFile, audreyId);

        var datedTiffany = tiffanyPair != null && tiffanyPair.relationshipType >= GirlPairRelationshipType.ATTRACTED;
        var loversWithAudrey = audreyPair != null && audreyPair.relationshipType >= GirlPairRelationshipType.LOVERS;

        return datedTiffany && loversWithAudrey;
    }

    private static PlayerFileGirlPair FindSingleDatePair(PlayerFile playerFile, RelativeId girlId)
    {
        var runtimeGirlId = ModInterface.Data.GetRuntimeDataId(GameDataType.Girl, girlId);
        if (runtimeGirlId < 0)
        {
            return null;
        }

        var girlDef = Game.Data.Girls.Get(runtimeGirlId);
        if (girlDef == null)
        {
            return null;
        }

        return playerFile.girlPairs.FirstOrDefault(p =>
            p?.girlPairDefinition != null
            && SingleDate.State.IsSingle(p.girlPairDefinition)
            && p.girlPairDefinition.HasGirlDef(girlDef));
    }
}
