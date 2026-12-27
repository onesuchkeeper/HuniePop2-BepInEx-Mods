// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Shared argument parsing and game-definition lookup helpers for commands.
/// </summary>
public static class CommandLookup
{
    /// <summary>
    /// Parses a <see cref="RelativeId"/> from a vanilla integer (<c>5</c> -> <c>-1.5</c>),
    /// dotted format (<c>-1.5</c>), or source-GUID format (<c>HP2:5</c> or <c>my.mod.guid:5</c>).
    /// </summary>
    public static bool TryParseRelativeId(string input, out RelativeId id)
    {
        id = RelativeId.Default;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var trimmed = input.Trim();
        if (int.TryParse(trimmed, out var localOnly))
        {
            id = new RelativeId(-1, localOnly);
            return true;
        }

        if (RelativeId.TryParse(trimmed, out id))
        {
            return true;
        }

        var separatorIndex = trimmed.LastIndexOf(':');
        if (separatorIndex < 0)
        {
            separatorIndex = trimmed.LastIndexOf('.');
        }

        if (separatorIndex > 0 && separatorIndex < trimmed.Length - 1)
        {
            var sourcePart = trimmed.Substring(0, separatorIndex);
            var localPart = trimmed.Substring(separatorIndex + 1);
            if (int.TryParse(localPart, out var localId) && ModInterface.TryGetSourceId(sourcePart, out var sourceId))
            {
                id = new RelativeId(sourceId, localId);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Parses a boolean value from <c>true/false</c>, <c>1/0</c>, <c>on/off</c>, or <c>yes/no</c>.
    /// </summary>
    public static bool TryParseBool(string input, out bool value)
    {
        value = false;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        switch (input.Trim().ToUpperInvariant())
        {
            case "TRUE":
            case "1":
            case "ON":
            case "YES":
                value = true;
                return true;
            case "FALSE":
            case "0":
            case "OFF":
            case "NO":
                value = false;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Resolves a <see cref="GirlDefinition"/> by <see cref="RelativeId"/>, integer ID, girl name, nickname, or asset name.
    /// </summary>
    public static bool TryFindGirl(string input, out GirlDefinition girl, out string error)
    {
        girl = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Girl, id))
        {
            girl = gameData.GetGirl(id);
            if (girl != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Girl))
        {
            var candidate = gameData.GetGirl(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, candidate.girlName)
                || MatchesName(normalized, candidate.girlNickName)
                || MatchesName(normalized, SafeObjectName(candidate)))
            {
                girl = candidate;
                return true;
            }
        }

        error = $"No girl found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves an <see cref="ItemDefinition"/> by <see cref="RelativeId"/>, integer ID, item name, or asset name.
    /// </summary>
    public static bool TryFindItem(string input, out ItemDefinition item, out string error)
    {
        item = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Item, id))
        {
            item = gameData.GetItem(id);
            if (item != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        ItemDefinition partialMatch = null;
        var partialCount = 0;

        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Item))
        {
            var candidate = gameData.GetItem(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, candidate.itemName) || MatchesName(normalized, SafeObjectName(candidate)))
            {
                item = candidate;
                return true;
            }

            if (!string.IsNullOrEmpty(normalized)
                && (NormalizeName(candidate.itemName).Contains(normalized)
                    || NormalizeName(SafeObjectName(candidate)).Contains(normalized)))
            {
                partialMatch = candidate;
                partialCount++;
            }
        }

        if (partialCount == 1)
        {
            item = partialMatch;
            return true;
        }

        error = partialCount > 1
            ? $"Multiple items match '{input}'. Please provide a more specific name or RelativeId."
            : $"No item found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="LocationDefinition"/> by <see cref="RelativeId"/>, integer ID, location name, or asset name.
    /// </summary>
    public static bool TryFindLocation(string input, out LocationDefinition location, out string error)
    {
        location = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Location, id))
        {
            location = gameData.GetLocation(id);
            if (location != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Location))
        {
            var candidate = gameData.GetLocation(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, candidate.locationName) || MatchesName(normalized, SafeObjectName(candidate)))
            {
                location = candidate;
                return true;
            }
        }

        error = $"No location found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="GirlPairDefinition"/> by <see cref="RelativeId"/>, asset name,
    /// or pair specifier like <c>lola+abia</c> or <c>lola/abia</c>.
    /// </summary>
    public static bool TryFindGirlPair(string input, out GirlPairDefinition pair, out string error)
    {
        pair = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.GirlPair, id))
        {
            pair = gameData.GetGirlPair(id);
            if (pair != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.GirlPair))
        {
            var candidate = gameData.GetGirlPair(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, SafeObjectName(candidate)))
            {
                pair = candidate;
                return true;
            }
        }

        var separators = new[] { '+', '/', '&' };
        var split = input.Split(separators, StringSplitOptions.RemoveEmptyEntries);
        if (split.Length == 2
            && TryFindGirl(split[0], out var girlOne, out _)
            && TryFindGirl(split[1], out var girlTwo, out _))
        {
            foreach (var regId in ModInterface.Data.GetIds(GameDataType.GirlPair))
            {
                var candidate = gameData.GetGirlPair(regId);
                if (candidate == null) continue;

                if ((candidate.girlDefinitionOne == girlOne && candidate.girlDefinitionTwo == girlTwo)
                    || (candidate.girlDefinitionOne == girlTwo && candidate.girlDefinitionTwo == girlOne))
                {
                    pair = candidate;
                    return true;
                }
            }
        }

        error = $"No girl pair found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="CutsceneDefinition"/> by <see cref="RelativeId"/> or asset name.
    /// </summary>
    public static bool TryFindCutscene(string input, out CutsceneDefinition cutscene, out string error)
    {
        cutscene = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Cutscene, id))
        {
            cutscene = gameData.GetCutscene(id);
            if (cutscene != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Cutscene))
        {
            var candidate = gameData.GetCutscene(regId);
            if (candidate != null && MatchesName(normalized, SafeObjectName(candidate)))
            {
                cutscene = candidate;
                return true;
            }
        }

        error = $"No cutscene found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="DialogTriggerDefinition"/> by <see cref="RelativeId"/> or asset name.
    /// </summary>
    public static bool TryFindDialogTrigger(string input, out DialogTriggerDefinition dialogTrigger, out string error)
    {
        dialogTrigger = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.DialogTrigger, id))
        {
            dialogTrigger = gameData.GetDialogTrigger(id);
            if (dialogTrigger != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.DialogTrigger))
        {
            var candidate = gameData.GetDialogTrigger(regId);
            if (candidate != null && MatchesName(normalized, SafeObjectName(candidate)))
            {
                dialogTrigger = candidate;
                return true;
            }
        }

        error = $"No dialog trigger found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="CodeDefinition"/> by <see cref="RelativeId"/>, asset name, or code hash.
    /// </summary>
    public static bool TryFindCode(string input, out CodeDefinition code, out string error)
    {
        code = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Code, id))
        {
            code = gameData.GetCode(id);
            if (code != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Code))
        {
            var candidate = gameData.GetCode(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, SafeObjectName(candidate))
                || string.Equals(candidate.codeHash, input.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                code = candidate;
                return true;
            }
        }

        error = $"No code definition found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves an <see cref="AilmentDefinition"/> by <see cref="RelativeId"/>, linked item name, or asset name.
    /// </summary>
    public static bool TryFindAilment(string input, out AilmentDefinition ailment, out string error)
    {
        ailment = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Ailment, id))
        {
            ailment = gameData.GetAilment(id);
            if (ailment != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Ailment))
        {
            var candidate = gameData.GetAilment(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, SafeObjectName(candidate))
                || (candidate.itemDefinition != null && MatchesName(normalized, candidate.itemDefinition.itemName)))
            {
                ailment = candidate;
                return true;
            }
        }

        error = $"No ailment found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="TokenDefinition"/> by <see cref="RelativeId"/>, token name, resource name, or asset name.
    /// </summary>
    public static bool TryFindToken(string input, out TokenDefinition token, out string error)
    {
        token = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Token, id))
        {
            token = gameData.GetToken(id);
            if (token != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Token))
        {
            var candidate = gameData.GetToken(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, candidate.tokenName)
                || MatchesName(normalized, SafeObjectName(candidate)))
            {
                token = candidate;
                return true;
            }
        }

        error = $"No token found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Resolves a <see cref="QuestionDefinition"/> by <see cref="RelativeId"/>, question name, or asset name.
    /// </summary>
    public static bool TryFindQuestion(string input, out QuestionDefinition question, out string error)
    {
        question = null;
        if (!CommandContext.TryGetGameData(out var gameData, out error))
        {
            return false;
        }

        if (TryParseRelativeId(input, out var id) && ModInterface.Data.IsRegistered(GameDataType.Question, id))
        {
            question = gameData.GetQuestion(id);
            if (question != null)
            {
                return true;
            }
        }

        var normalized = NormalizeName(input);
        foreach (var regId in ModInterface.Data.GetIds(GameDataType.Question))
        {
            var candidate = gameData.GetQuestion(regId);
            if (candidate == null) continue;

            if (MatchesName(normalized, candidate.questionName) || MatchesName(normalized, SafeObjectName(candidate)))
            {
                question = candidate;
                return true;
            }
        }

        error = $"No question found matching '{input}'.";
        return false;
    }

    /// <summary>
    /// Parses a <see cref="PuzzleAffectionType"/> from its name or index.
    /// </summary>
    public static bool TryParseAffectionType(string input, out PuzzleAffectionType affectionType)
    {
        affectionType = default;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        if (Enum.TryParse(input.Trim(), true, out affectionType)
            && Enum.IsDefined(typeof(PuzzleAffectionType), affectionType))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses a <see cref="PuzzleResourceType"/> from its name or index.
    /// </summary>
    public static bool TryParseResourceType(string input, out PuzzleResourceType resourceType)
    {
        resourceType = default;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        if (Enum.TryParse(input.Trim(), true, out resourceType)
            && Enum.IsDefined(typeof(PuzzleResourceType), resourceType))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Resolves a <see cref="UiDoll"/> by orientation (<c>left</c>/<c>0</c>, <c>right</c>/<c>1</c>,
    /// <c>middle</c>/<c>2</c>), puzzle focus (<c>focused</c>/<c>unfocused</c>), or loaded girl.
    /// </summary>
    public static bool TryFindDoll(string input, out UiDoll doll, out string error)
    {
        doll = null;
        if (!CommandContext.TryGetSession(out var session, out error))
        {
            return false;
        }

        var canvas = session.gameCanvas;
        if (canvas == null)
        {
            error = "Game canvas is not active.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Doll target cannot be empty.";
            return false;
        }

        switch (input.Trim().ToUpperInvariant())
        {
            case "LEFT":
            case "L":
            case "0":
                doll = canvas.dollLeft;
                return doll != null || Fail(out error, "Left doll is unavailable.");
            case "RIGHT":
            case "R":
            case "1":
                doll = canvas.dollRight;
                return doll != null || Fail(out error, "Right doll is unavailable.");
            case "MIDDLE":
            case "MID":
            case "M":
            case "2":
                doll = canvas.dollMiddle;
                return doll != null || Fail(out error, "Middle doll is unavailable.");
            case "FOCUSED":
                var focusedAlt = session.Puzzle?.puzzleStatus?.altGirlFocused ?? false;
                doll = canvas.GetDoll(focusedAlt);
                return doll != null || Fail(out error, "Focused doll is unavailable.");
            case "UNFOCUSED":
                var unfocusedAlt = !(session.Puzzle?.puzzleStatus?.altGirlFocused ?? false);
                doll = canvas.GetDoll(unfocusedAlt);
                return doll != null || Fail(out error, "Unfocused doll is unavailable.");
        }

        if (TryFindGirl(input, out var girl, out _))
        {
            doll = canvas.GetDoll(girl);
            if (doll != null)
            {
                return true;
            }
        }

        error = $"No active doll found for '{input}'. Use left/right/middle/focused/unfocused or a loaded girl name.";
        return false;
    }

    internal static IEnumerable<GirlDefinition> GetAllGirls(bool includeSpecial)
    {
        if (!CommandContext.TryGetGameData(out var gameData, out _))
        {
            yield break;
        }

        foreach (var id in ModInterface.Data.GetIds(GameDataType.Girl))
        {
            var girl = gameData.GetGirl(id);
            if (girl != null && (includeSpecial || !girl.specialCharacter))
            {
                yield return girl;
            }
        }
    }

    internal static IEnumerable<GirlPairDefinition> GetAllGirlPairs(bool includeSpecial)
    {
        if (!CommandContext.TryGetGameData(out var gameData, out _))
        {
            yield break;
        }

        foreach (var id in ModInterface.Data.GetIds(GameDataType.GirlPair))
        {
            var pair = gameData.GetGirlPair(id);
            if (pair != null && (includeSpecial || !pair.specialPair))
            {
                yield return pair;
            }
        }
    }

    internal static IEnumerable<ItemDefinition> GetAllItems()
    {
        if (!CommandContext.TryGetGameData(out var gameData, out _))
        {
            yield break;
        }

        foreach (var id in ModInterface.Data.GetIds(GameDataType.Item))
        {
            var item = gameData.GetItem(id);
            if (item != null)
            {
                yield return item;
            }
        }
    }

    internal static void RefreshGameUi(bool refreshHeader = true, bool refreshCellphone = true)
    {
        if (!CommandContext.TryGetSession(out var session, out _))
        {
            return;
        }

        var canvas = session.gameCanvas;
        if (canvas == null)
        {
            return;
        }

        if (refreshHeader && canvas.header != null)
        {
            canvas.header.Refresh(false);
        }

        if (refreshCellphone && canvas.cellphone != null)
        {
            canvas.cellphone.Refresh(false);
        }
    }

    private static string NormalizeName(string input)
    {
        return string.IsNullOrWhiteSpace(input)
            ? string.Empty
            : input.Trim().Replace('_', ' ').ToUpperInvariant();
    }

    private static bool MatchesName(string normalizedInput, string candidate)
    {
        if (string.IsNullOrEmpty(normalizedInput) || string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        return string.Equals(normalizedInput, NormalizeName(candidate), StringComparison.Ordinal);
    }

    internal static string SafeObjectName(UnityEngine.Object obj)
    {
        if (ReferenceEquals(obj, null)) return null;
        try
        {
            return obj.name;
        }
        catch
        {
            return null;
        }
    }

    private static bool Fail(out string error, string message)
    {
        error = message;
        return false;
    }
}
