// Hp2BaseMod 2025, By OneSuchKeeper

using System.Collections.Generic;
using Hp2BaseMod.Extension;
using UnityEngine;

namespace Hp2BaseMod;
public static class PuzzleAffectionId
{
    internal static readonly Dictionary<RelativeId, PuzzleAffectionType> _lookup = new()
    {
        {Talent, PuzzleAffectionType.TALENT},
        {Flirtation, PuzzleAffectionType.FLIRTATION},
        {Romance, PuzzleAffectionType.ROMANCE},
        {Sexuality, PuzzleAffectionType.SEXUALITY},
    };

    public static RelativeId Talent => new RelativeId(-1, 0);
    public static RelativeId Flirtation => new RelativeId(-1, 1);
    public static RelativeId Romance => new RelativeId(-1, 2);
    public static RelativeId Sexuality => new RelativeId(-1, 3);

    public static int GetAffectionLevelExp(this PlayerFile playerFile, RelativeId puzzleAffectionId, bool ofLevel = false)
    {
        if (_lookup.TryGetValue(puzzleAffectionId, out var puzzleAffectionType))
        {
            return playerFile.GetAffectionLevelExp(puzzleAffectionType, ofLevel);
        }

        var fileIndex = playerFile.GetIndex();
        var exp = 0;

        if (fileIndex >= 0)
        {
            var modPlayerFile = ModInterface.Save.GetFile(fileIndex);
            exp = modPlayerFile.ExtraAffectionLevelExps?.GetOrDefault(puzzleAffectionId) ?? 0;
        }
        else
        {
            ModInterface.Log.Warning($"Failed to get affection level exp for {puzzleAffectionId}: player file not found in persistence");
        }

        if (ofLevel)
        {
            return exp - PlayerFile.AFFECTION_LEVEL_EXPS[GetAffectionLevelFromExp(exp, true)];
        }

        return exp;
    }

    public static int GetAffectionLevelGoal(this PlayerFile playerFile, RelativeId puzzleAffectionId, bool ofLevel = false)
    {
        if (_lookup.TryGetValue(puzzleAffectionId, out var puzzleAffectionType))
        {
            return playerFile.GetAffectionLevelGoal(puzzleAffectionType, ofLevel);
        }

        var affectionLevel = playerFile.GetAffectionLevel(puzzleAffectionId, true);
        var goal = PlayerFile.AFFECTION_LEVEL_EXPS[Mathf.Min(affectionLevel + 1, PlayerFile.AFFECTION_LEVEL_EXPS.Length - 1)];

        if (ofLevel)
        {
            goal -= PlayerFile.AFFECTION_LEVEL_EXPS[affectionLevel];
        }

        return goal;
    }

    public static int GetAffectionLevel(this PlayerFile playerFile, RelativeId puzzleAffectionId, bool raw = false)
    {
        if (_lookup.TryGetValue(puzzleAffectionId, out var puzzleAffectionType))
        {
            return playerFile.GetAffectionLevel(puzzleAffectionType, raw);
        }

        var affectionLevelExp = playerFile.GetAffectionLevelExp(puzzleAffectionId, false);
        return GetAffectionLevelFromExp(affectionLevelExp, raw);
    }

    public static void AddAffectionLevelExp(this PlayerFile playerFile, RelativeId puzzleAffectionId, int amount)
    {
        if (_lookup.TryGetValue(puzzleAffectionId, out var puzzleAffectionType))
        {
            playerFile.AddAffectionLevelExp(puzzleAffectionType, amount);
            return;
        }

        var fileIndex = playerFile.GetIndex();
        if (fileIndex < 0)
        {
            ModInterface.Log.Warning($"Failed to add affection level exp for {puzzleAffectionId}: player file not found in persistence");
            return;
        }

        var modPlayerFile = ModInterface.Save.GetFile(fileIndex);
        modPlayerFile.ExtraAffectionLevelExps ??= new();

        modPlayerFile.ExtraAffectionLevelExps.TryGetValue(puzzleAffectionId, out var currentExp);

        var maxExp = PlayerFile.AFFECTION_LEVEL_EXPS[PlayerFile.AFFECTION_LEVEL_EXPS.Length - 1];
        modPlayerFile.ExtraAffectionLevelExps[puzzleAffectionId] = Mathf.Clamp(currentExp + amount, 0, maxExp);
    }

    private static int GetAffectionLevelFromExp(int affectionLevelExp, bool raw)
    {
        var level = 0;
        for (int i = PlayerFile.AFFECTION_LEVEL_EXPS.Length - 1; i >= 0; i--)
        {
            if (affectionLevelExp >= PlayerFile.AFFECTION_LEVEL_EXPS[i])
            {
                level = i;
                break;
            }
        }

        return level + (raw ? 0 : 1);
    }
}