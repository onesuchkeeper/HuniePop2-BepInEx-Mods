using System;
using System.Collections.Generic;

namespace Hp2BaseMod.Utility;

/// <summary>
/// Helpers for comparing favorite question answers across girls.
/// </summary>
public static class GirlQuestionUtility
{
    /// <summary>
    /// Returns true if two girls share at least one favorite question with the same answer.
    /// </summary>
    public static bool HasFavoritesInCommon(GirlDefinition left, GirlDefinition right)
        => GetSharedFavoriteQuestionIds(left, right).Count > 0;

    /// <summary>
    /// Returns all favorite <c>(QuestionId, AnswerId)</c> pairs that <paramref name="left"/> and
    /// <paramref name="right"/> share, ordered by the loaded question definitions when available.
    /// </summary>
    public static List<(RelativeId QuestionId, RelativeId AnswerId)> GetSharedFavoriteQuestionIds(
        GirlDefinition left,
        GirlDefinition right)
    {
        if (left == null || right == null)
        {
            return new List<(RelativeId, RelativeId)>();
        }

        var leftFavs = left.GetExpansion()?.FavQuestionIdToAnswerId;
        var rightFavs = right.GetExpansion()?.FavQuestionIdToAnswerId;
        if (leftFavs == null || rightFavs == null || leftFavs.Count == 0 || rightFavs.Count == 0)
        {
            return new List<(RelativeId, RelativeId)>();
        }

        var allQuestions = Game.Data?.Questions?.GetAll();
        return GetSharedFavoriteQuestionIds(
            left,
            right,
            allQuestions,
            id => ModInterface.GameData?.GetQuestion(id) != null);
    }

    /// <summary>
    /// Pure overload that resolves shared favorite <c>(QuestionId, AnswerId)</c> pairs against
    /// an explicit question list without requiring runtime <c>Game.Data</c> access.
    /// </summary>
    public static List<(RelativeId QuestionId, RelativeId AnswerId)> GetSharedFavoriteQuestionIds(
        GirlDefinition left,
        GirlDefinition right,
        IReadOnlyList<QuestionDefinition> availableQuestions)
        => GetSharedFavoriteQuestionIds(left, right, availableQuestions, null);

    internal static List<(RelativeId QuestionId, RelativeId AnswerId)> GetSharedFavoriteQuestionIds(
        GirlDefinition left,
        GirlDefinition right,
        IReadOnlyList<QuestionDefinition> availableQuestions,
        Func<RelativeId, bool> fallbackHasQuestion)
    {
        var result = new List<(RelativeId, RelativeId)>();
        if (left == null || right == null)
        {
            return result;
        }

        var leftFavs = left.GetExpansion()?.FavQuestionIdToAnswerId;
        var rightFavs = right.GetExpansion()?.FavQuestionIdToAnswerId;
        if (leftFavs == null || rightFavs == null)
        {
            return result;
        }

        if (availableQuestions != null && availableQuestions.Count > 0)
        {
            for (var i = 0; i < availableQuestions.Count; i++)
            {
                var q = availableQuestions[i];
                if (q == null)
                {
                    continue;
                }

                var qId = q.ModId();
                if (leftFavs.TryGetValue(qId, out var leftAns)
                    && rightFavs.TryGetValue(qId, out var rightAns)
                    && leftAns == rightAns)
                {
                    result.Add((qId, leftAns));
                }
            }

            return result;
        }

        if (fallbackHasQuestion == null)
        {
            return result;
        }

        foreach (var kvp in leftFavs)
        {
            if (rightFavs.TryGetValue(kvp.Key, out var rightAns)
                && rightAns == kvp.Value
                && fallbackHasQuestion(kvp.Key))
            {
                result.Add((kvp.Key, kvp.Value));
            }
        }

        return result;
    }
}
