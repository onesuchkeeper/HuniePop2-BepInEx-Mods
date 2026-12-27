// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Grants levels in affection stats (<c>talent</c>, <c>flirtation</c>, <c>romance</c>, <c>sexuality</c>),
/// <c>passion</c>, <c>style</c>, or <c>all</c>.
/// </summary>
public class GainLevelCommand : ICommand
{
    private const int EXP_PER_AFFECTION_LEVEL = 6;
    private const int EXP_PER_GIRLGIFT_LEVEL = 6;

    /// <inheritdoc/>
    public string Name => "gain_level";

    /// <inheritdoc/>
    public string Help => "Usage: /gain_level <talent|flirtation|romance|sexuality|passion|style|all> [levels]. Gains player stat levels.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <talent|flirtation|romance|sexuality|passion|style|all> [levels]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var levels = 1;
        if (inputs.Length == 2 && !int.TryParse(inputs[1], out levels))
        {
            result = $"Invalid level count '{inputs[1]}'.";
            return false;
        }

        var target = inputs[0].Trim().ToUpperInvariant();
        if (target == "ALL" || target == "*")
        {
            foreach (PuzzleAffectionType type in Enum.GetValues(typeof(PuzzleAffectionType)))
            {
                playerFile.AddAffectionLevelExp(type, levels * EXP_PER_AFFECTION_LEVEL);
            }

            if (levels > 0)
            {
                GrantGirlGifts(playerFile, levels * EXP_PER_GIRLGIFT_LEVEL, isShoes: false);
                GrantGirlGifts(playerFile, levels * EXP_PER_GIRLGIFT_LEVEL, isShoes: true);
            }

            playerFile.KeyValueChanged();
            CommandLookup.RefreshGameUi();
            result = $"Adjusted all levels by {levels}.";
            return true;
        }

        if (target == "PASSION")
        {
            if (levels <= 0)
            {
                result = "Passion level can only be increased (> 0).";
                return false;
            }

            var granted = GrantGirlGifts(playerFile, levels * EXP_PER_GIRLGIFT_LEVEL, isShoes: false);
            playerFile.KeyValueChanged();
            CommandLookup.RefreshGameUi();
            result = $"Granted {granted} unique gift(s); Passion is now level {playerFile.GetPassionLevel()}.";
            return true;
        }

        if (target == "STYLE")
        {
            if (levels <= 0)
            {
                result = "Style level can only be increased (> 0).";
                return false;
            }

            var granted = GrantGirlGifts(playerFile, levels * EXP_PER_GIRLGIFT_LEVEL, isShoes: true);
            playerFile.KeyValueChanged();
            CommandLookup.RefreshGameUi();
            result = $"Granted {granted} shoe gift(s); Style is now level {playerFile.GetStyleLevel()}.";
            return true;
        }

        if (CommandLookup.TryParseAffectionType(inputs[0], out var affectionType))
        {
            playerFile.AddAffectionLevelExp(affectionType, levels * EXP_PER_AFFECTION_LEVEL);
            playerFile.KeyValueChanged();
            CommandLookup.RefreshGameUi();
            result = $"{affectionType} is now level {playerFile.GetAffectionLevel(affectionType)} ({playerFile.GetAffectionLevelExp(affectionType)} EXP).";
            return true;
        }

        result = $"Unknown stat '{inputs[0]}'. Use talent, flirtation, romance, sexuality, passion, style, or all.";
        return false;
    }

    private static int GrantGirlGifts(PlayerFile playerFile, int count, bool isShoes)
    {
        var remaining = count;
        foreach (var girl in CommandLookup.GetAllGirls(false))
        {
            if (remaining <= 0) break;

            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            if (fileGirl == null) continue;

            fileGirl.playerMet = true;
            for (var b = 0; b < girl.baggageItemDefs.Count; b++)
            {
                fileGirl.LearnBaggage(girl.baggageItemDefs[b]);
            }

            var items = isShoes ? girl.shoesItemDefs : girl.uniqueItemDefs;
            for (var i = 0; i < items.Count && remaining > 0; i++)
            {
                var ok = isShoes
                    ? fileGirl.ReceiveShoes(items[i])
                    : fileGirl.ReceiveUnique(items[i]);
                if (ok)
                {
                    remaining--;
                }
            }
        }

        return count - remaining;
    }
}

/// <summary>
/// Adds raw affection EXP points to a stat or all affection stats (<c>*</c>).
/// </summary>
public class AddExpCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "add_exp";

    /// <inheritdoc/>
    public string Help => "Usage: /add_exp <talent|flirtation|romance|sexuality|all> <amount>. Adds affection EXP.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <talent|flirtation|romance|sexuality|all> <amount>";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!int.TryParse(inputs[1], out var amount))
        {
            result = $"Invalid EXP amount '{inputs[1]}'.";
            return false;
        }

        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            foreach (PuzzleAffectionType type in Enum.GetValues(typeof(PuzzleAffectionType)))
            {
                playerFile.AddAffectionLevelExp(type, amount);
            }

            playerFile.KeyValueChanged();
            CommandLookup.RefreshGameUi();
            result = $"Adjusted all affection EXP by {amount}.";
            return true;
        }

        if (!CommandLookup.TryParseAffectionType(inputs[0], out var affectionType))
        {
            result = $"Unknown affection type '{inputs[0]}'.";
            return false;
        }

        playerFile.AddAffectionLevelExp(affectionType, amount);
        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"{affectionType} EXP is now {playerFile.GetAffectionLevelExp(affectionType)} (level {playerFile.GetAffectionLevel(affectionType)}).";
        return true;
    }
}

/// <summary>
/// Adds or removes Fairy Wings (completed girl pairs).
/// </summary>
public class AddWingsCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "add_wings";

    /// <inheritdoc/>
    public string Help => "Usage: /add_wings <count>. Adds or removes completed girl pair wings.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 1 || !int.TryParse(inputs[0], out var count))
        {
            result = "Expected 1 integer argument: <count>";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (count > 0)
        {
            var available = CommandLookup.GetAllGirlPairs(false)
                .Where(pair => !playerFile.completedGirlPairs.Contains(pair))
                .ToList();
            var toAdd = Math.Min(count, Math.Max(0, PlayerFile.WING_COUNT_MAX - playerFile.completedGirlPairs.Count));
            toAdd = Math.Min(toAdd, available.Count);
            for (var i = 0; i < toAdd; i++)
            {
                playerFile.completedGirlPairs.Add(available[i]);
            }
        }
        else if (count < 0)
        {
            var toRemove = Math.Min(-count, playerFile.completedGirlPairs.Count);
            for (var i = 0; i < toRemove; i++)
            {
                playerFile.completedGirlPairs.RemoveAt(0);
            }
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi(refreshHeader: true, refreshCellphone: false);
        result = $"Wings count is now {playerFile.completedGirlPairs.Count}.";
        return true;
    }
}

/// <summary>
/// Gets or sets <see cref="PlayerFile.storyProgress"/>.
/// </summary>
public class SetStoryProgressCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_story";

    /// <inheritdoc/>
    public string Help => "Usage: /set_story [progress]. Gets or sets the storyProgress integer.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 1)
        {
            result = "Expected 0 or 1 argument: [progress]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (inputs == null || inputs.Length == 0)
        {
            result = $"storyProgress = {playerFile.storyProgress}";
            return true;
        }

        if (!int.TryParse(inputs[0], out var progress) || progress < 0)
        {
            result = $"Invalid progress value '{inputs[0]}'.";
            return false;
        }

        playerFile.storyProgress = progress;
        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"Set storyProgress to {playerFile.storyProgress}.";
        return true;
    }
}

/// <summary>
/// Gets, sets, or advances the in-game daytime elapsed counter.
/// </summary>
public class SetDaytimeCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_daytime";

    /// <inheritdoc/>
    public string Help => "Usage: /set_daytime [value|+delta|morning|afternoon|evening|night]. Gets, sets, or advances daytime.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 1)
        {
            result = "Expected 0 or 1 argument: [value|+delta|morning|afternoon|evening|night]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (inputs == null || inputs.Length == 0)
        {
            var period = (ClockDaytimeType)(playerFile.daytimeElapsed % 4);
            result = $"daytimeElapsed = {playerFile.daytimeElapsed} ({period})";
            return true;
        }

        var arg = inputs[0].Trim();
        if (arg.StartsWith("+") && int.TryParse(arg.Substring(1), out var delta))
        {
            playerFile.daytimeElapsed = Math.Max(0, playerFile.daytimeElapsed + delta);
        }
        else if (int.TryParse(arg, out var absolute) && absolute >= 0)
        {
            playerFile.daytimeElapsed = absolute;
        }
        else if (Enum.TryParse<ClockDaytimeType>(arg, true, out var targetPeriod)
            && Enum.IsDefined(typeof(ClockDaytimeType), targetPeriod))
        {
            while (playerFile.daytimeElapsed % 4 != (int)targetPeriod)
            {
                playerFile.daytimeElapsed++;
            }
        }
        else
        {
            result = $"Invalid daytime value '{inputs[0]}'.";
            return false;
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"Daytime is now {playerFile.daytimeElapsed} ({(ClockDaytimeType)(playerFile.daytimeElapsed % 4)}).";
        return true;
    }
}

/// <summary>
/// Gets or sets a named integer flag on the active <see cref="PlayerFile"/>.
/// </summary>
public class SetFlagCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_flag";

    /// <inheritdoc/>
    public string Help => "Usage: /set_flag <flagName> [value]. Gets or sets a PlayerFile flag.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <flagName> [value]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var flagName = inputs[0].Trim().ToLowerInvariant();
        if (inputs.Length == 1)
        {
            result = $"Flag '{flagName}' = {playerFile.GetFlagValue(flagName)}";
            return true;
        }

        if (!int.TryParse(inputs[1], out var flagValue))
        {
            result = $"Invalid integer flag value '{inputs[1]}'.";
            return false;
        }

        playerFile.SetFlagValue(flagName, flagValue);
        playerFile.KeyValueChanged();
        result = $"Flag '{flagName}' set to {playerFile.GetFlagValue(flagName)}.";
        return true;
    }
}

/// <summary>
/// Unlocks, locks, or toggles a <see cref="CodeDefinition"/> in player data.
/// </summary>
public class UnlockCodeCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "unlock_code";

    /// <inheritdoc/>
    public string Help => "Usage: /unlock_code <codeIdOrHash> [on|off|toggle]. Unlocks, removes, or toggles a CodeDefinition.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <codeIdOrHash> [on|off|toggle]";
            return false;
        }

        if (!CommandContext.TryGetPlayerData(out var playerData, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindCode(inputs[0], out var codeDef, out result))
        {
            return false;
        }

        var mode = inputs.Length == 2 ? inputs[1].Trim().ToUpperInvariant() : "ON";
        var hasCode = playerData.unlockedCodes.Contains(codeDef);
        bool enabled;

        switch (mode)
        {
            case "ON":
            case "TRUE":
            case "1":
                if (!hasCode) playerData.unlockedCodes.Add(codeDef);
                enabled = true;
                break;
            case "OFF":
            case "FALSE":
            case "0":
                if (hasCode) playerData.unlockedCodes.Remove(codeDef);
                enabled = false;
                break;
            case "TOGGLE":
                if (hasCode)
                {
                    playerData.unlockedCodes.Remove(codeDef);
                    enabled = false;
                }
                else
                {
                    playerData.unlockedCodes.Add(codeDef);
                    enabled = true;
                }
                break;
            default:
                result = $"Invalid mode '{inputs[1]}'. Use on, off, or toggle.";
                return false;
        }

        var codeLabel = CommandLookup.SafeObjectName(codeDef) ?? codeDef.codeHash ?? codeDef.id.ToString();
        result = $"Code '{codeLabel}' is now {(enabled ? "unlocked" : "locked")}.";
        return true;
    }
}

/// <summary>
/// Unlocks a Steam/GOG platform achievement by key.
/// </summary>
public class UnlockAchievementCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "unlock_achievement";

    /// <inheritdoc/>
    public string Help => "Usage: /unlock_achievement <achievementKey>. Unlocks a platform achievement.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 1 || string.IsNullOrWhiteSpace(inputs[0]))
        {
            result = "Expected 1 argument: <achievementKey>";
            return false;
        }

        var platform = CommandContext.GetPlatform();
        if (platform == null)
        {
            result = "Platform manager is not available.";
            return false;
        }

        var key = inputs[0].Trim().ToLowerInvariant();
        platform.UnlockAchievement(key, true);
        result = $"Triggered achievement unlock '{key}'.";
        return true;
    }
}

/// <summary>
/// Saves the current game and mod save data immediately.
/// </summary>
public class SaveGameCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "save_game";

    /// <inheritdoc/>
    public string Help => "Usage: /save_game. Saves the current player file immediately.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out _, out result))
        {
            return false;
        }

        CommandContext.SaveGame();
        result = "Game saved.";
        return true;
    }
}

/// <summary>
/// Completes all campaign progression on the current player file (useful for testing).
/// </summary>
public class CompleteAllCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "complete_all";

    /// <inheritdoc/>
    public string Help => "Usage: /complete_all. Unlocks all girls, pairs, baggage, uniques, shoes, favorites, styles, and story progress.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        playerFile.storyProgress = PlayerFile.STORY_PROGRESS_COMPLETE;
        playerFile.relationshipPoints = 1200;
        playerFile.relationshipUpCount = 48;

        foreach (PuzzleAffectionType type in Enum.GetValues(typeof(PuzzleAffectionType)))
        {
            playerFile.AddAffectionLevelExp(type, PlayerFile.AFFECTION_LEVEL_EXP_MAX);
        }

        var girlCount = 0;
        foreach (var girl in CommandLookup.GetAllGirls(false))
        {
            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            fileGirl.playerMet = true;
            fileGirl.relationshipPoints = 100;
            fileGirl.relationshipUpCount = 8;

            for (var i = 0; i < girl.baggageItemDefs.Count; i++)
            {
                fileGirl.LearnBaggage(girl.baggageItemDefs[i]);
            }

            for (var i = 0; i < girl.uniqueItemDefs.Count; i++)
            {
                fileGirl.ReceiveUnique(girl.uniqueItemDefs[i]);
            }

            for (var i = 0; i < girl.shoesItemDefs.Count; i++)
            {
                fileGirl.ReceiveShoes(girl.shoesItemDefs[i]);
            }

            for (var i = 0; i < girl.hairstyles.Count; i++)
            {
                fileGirl.UnlockHairstyle(i);
            }

            for (var i = 0; i < girl.outfits.Count; i++)
            {
                fileGirl.UnlockOutfit(i);
            }

            var girlExp = girl.GetExpansion();
            if (girlExp?.FavQuestionIdToAnswerId != null && CommandContext.TryGetGameData(out var gameData, out _))
            {
                foreach (var qId in girlExp.FavQuestionIdToAnswerId.Keys)
                {
                    var q = gameData.GetQuestion(qId);
                    if (q != null) fileGirl.LearnFavAnswer(q);
                }
            }

            girlCount++;
        }

        var pairCount = 0;
        foreach (var pair in CommandLookup.GetAllGirlPairs(false))
        {
            var filePair = playerFile.GetPlayerFileGirlPair(pair);
            filePair.relationshipType = GirlPairRelationshipType.LOVERS;
            if (!playerFile.metGirlPairs.Contains(pair)) playerFile.metGirlPairs.Add(pair);
            if (!playerFile.completedGirlPairs.Contains(pair)) playerFile.completedGirlPairs.Add(pair);
            pairCount++;
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"Completed save progression across {girlCount} girl(s) and {pairCount} pair(s).";
        return true;
    }
}
