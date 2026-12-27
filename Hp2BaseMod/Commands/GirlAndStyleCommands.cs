// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Marks one girl or all girls (<c>*</c>) as met or unmet.
/// </summary>
public class MeetGirlCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "meet_girl";

    /// <inheritdoc/>
    public string Help => "Usage: /meet_girl <girl|*> [true|false]. Marks a girl (or all girls) as met.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <girl|*> [true|false]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var met = true;
        if (inputs.Length == 2 && !CommandLookup.TryParseBool(inputs[1], out met))
        {
            result = $"Invalid boolean '{inputs[1]}'.";
            return false;
        }

        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var count = 0;
            foreach (var girl in CommandLookup.GetAllGirls(false))
            {
                playerFile.GetPlayerFileGirl(girl).playerMet = met;
                count++;
            }

            playerFile.KeyValueChanged();
            CommandLookup.RefreshGameUi();
            result = $"Set playerMet = {met} for {count} girl(s).";
            return true;
        }

        if (!CommandLookup.TryFindGirl(inputs[0], out var targetGirl, out result))
        {
            return false;
        }

        playerFile.GetPlayerFileGirl(targetGirl).playerMet = met;
        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"{targetGirl.girlName} playerMet = {met}.";
        return true;
    }
}

/// <summary>
/// Sets relationship points and optional up-count for a girl.
/// </summary>
public class SetGirlRelationshipCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_girl_rel";

    /// <inheritdoc/>
    public string Help => "Usage: /set_girl_rel <girl> <points> [upCount]. Sets relationship points (and optional upCount) for a girl.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2 || inputs.Length > 3)
        {
            result = "Expected 2 or 3 arguments: <girl> <points> [upCount]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindGirl(inputs[0], out var girl, out result))
        {
            return false;
        }

        if (!int.TryParse(inputs[1], out var points))
        {
            result = $"Invalid points '{inputs[1]}'.";
            return false;
        }

        var fileGirl = playerFile.GetPlayerFileGirl(girl);
        fileGirl.relationshipPoints = points;

        if (inputs.Length == 3)
        {
            if (!int.TryParse(inputs[2], out var upCount))
            {
                result = $"Invalid upCount '{inputs[2]}'.";
                return false;
            }

            fileGirl.relationshipUpCount = upCount;
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"{girl.girlName} relationshipPoints = {fileGirl.relationshipPoints}, relationshipUpCount = {fileGirl.relationshipUpCount}.";
        return true;
    }
}

/// <summary>
/// Sets the relationship stage for a girl pair or all pairs (<c>*</c>).
/// </summary>
public class SetPairRelationshipCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_pair_rel";

    /// <inheritdoc/>
    public string Help => "Usage: /set_pair_rel <pair|*> <unknown|compatible|attracted|lovers>. Sets pair relationship level.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <pair|*> <unknown|compatible|attracted|lovers>";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!Enum.TryParse<GirlPairRelationshipType>(inputs[1].Trim(), true, out var relType)
            || !Enum.IsDefined(typeof(GirlPairRelationshipType), relType))
        {
            result = $"Invalid relationship type '{inputs[1]}'. Use unknown, compatible, attracted, or lovers.";
            return false;
        }

        var pairs = new List<GirlPairDefinition>();
        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            pairs.AddRange(CommandLookup.GetAllGirlPairs(false));
        }
        else
        {
            if (!CommandLookup.TryFindGirlPair(inputs[0], out var pair, out result))
            {
                return false;
            }

            pairs.Add(pair);
        }

        foreach (var pair in pairs)
        {
            var filePair = playerFile.GetPlayerFileGirlPair(pair);
            filePair.relationshipType = relType;

            if (relType >= GirlPairRelationshipType.COMPATIBLE)
            {
                if (!playerFile.metGirlPairs.Contains(pair)) playerFile.metGirlPairs.Add(pair);
            }
            else
            {
                playerFile.metGirlPairs.Remove(pair);
            }

            if (relType == GirlPairRelationshipType.LOVERS)
            {
                if (!playerFile.completedGirlPairs.Contains(pair)) playerFile.completedGirlPairs.Add(pair);
            }
            else
            {
                playerFile.completedGirlPairs.Remove(pair);
            }
        }

        playerFile.KeyValueChanged();
        CommandLookup.RefreshGameUi();
        result = $"Set {pairs.Count} pair(s) to {relType}.";
        return true;
    }
}

/// <summary>
/// Learns one or all favorite answers for a girl or all girls (<c>*</c>).
/// </summary>
public class LearnFavCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "learn_fav";

    /// <inheritdoc/>
    public string Help => "Usage: /learn_fav <girl|*> [question|*]. Marks favorite question answers as learned.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <girl|*> [question|*]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!CommandContext.TryGetGameData(out var gameData, out result))
        {
            return false;
        }

        var girls = new List<GirlDefinition>();
        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            girls.AddRange(CommandLookup.GetAllGirls(false));
        }
        else
        {
            if (!CommandLookup.TryFindGirl(inputs[0], out var girl, out result))
            {
                return false;
            }

            girls.Add(girl);
        }

        QuestionDefinition specificQuestion = null;
        var allQuestions = inputs.Length < 2 || inputs[1] == "*";
        if (!allQuestions && !CommandLookup.TryFindQuestion(inputs[1], out specificQuestion, out result))
        {
            return false;
        }

        var learned = 0;
        foreach (var girl in girls)
        {
            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            var expansion = girl.GetExpansion();
            if (fileGirl == null || expansion?.FavQuestionIdToAnswerId == null) continue;

            foreach (var qId in expansion.FavQuestionIdToAnswerId.Keys)
            {
                var q = gameData.GetQuestion(qId);
                if (q == null || (!allQuestions && q != specificQuestion))
                {
                    continue;
                }

                if (fileGirl.LearnFavAnswer(q))
                {
                    learned++;
                }
            }
        }

        CommandLookup.RefreshGameUi();
        result = $"Learned {learned} favorite answer(s).";
        return true;
    }
}

/// <summary>
/// Learns baggage item(s) for a girl or all girls (<c>*</c>).
/// </summary>
public class LearnBaggageCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "learn_baggage";

    /// <inheritdoc/>
    public string Help => "Usage: /learn_baggage <girl|*> [index|*]. Marks baggage item(s) as learned.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <girl|*> [index|*]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var girls = new List<GirlDefinition>();
        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            girls.AddRange(CommandLookup.GetAllGirls(false));
        }
        else
        {
            if (!CommandLookup.TryFindGirl(inputs[0], out var girl, out result))
            {
                return false;
            }

            girls.Add(girl);
        }

        var specificIndex = -1;
        var allIndices = inputs.Length < 2 || inputs[1] == "*";
        if (!allIndices && (!int.TryParse(inputs[1], out specificIndex) || specificIndex < 0))
        {
            result = $"Invalid baggage index '{inputs[1]}'.";
            return false;
        }

        var learned = 0;
        foreach (var girl in girls)
        {
            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            if (fileGirl == null) continue;

            for (var i = 0; i < girl.baggageItemDefs.Count; i++)
            {
                if (!allIndices && i != specificIndex) continue;
                if (fileGirl.LearnBaggage(girl.baggageItemDefs[i]))
                {
                    learned++;
                }
            }
        }

        CommandLookup.RefreshGameUi();
        result = $"Learned {learned} baggage item(s).";
        return true;
    }
}

/// <summary>
/// Unlocks hairstyles and/or outfits for a girl or all girls (<c>*</c>).
/// </summary>
public class UnlockStyleCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "unlock_style";

    /// <inheritdoc/>
    public string Help => "Usage: /unlock_style <girl|*> [hair|outfit|both] [index|*]. Unlocks hairstyles and/or outfits.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 3)
        {
            result = "Expected 1 to 3 arguments: <girl|*> [hair|outfit|both] [index|*]";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        var girls = new List<GirlDefinition>();
        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            girls.AddRange(CommandLookup.GetAllGirls(true));
        }
        else
        {
            if (!CommandLookup.TryFindGirl(inputs[0], out var girl, out result))
            {
                return false;
            }

            girls.Add(girl);
        }

        var kind = inputs.Length >= 2 ? inputs[1].Trim().ToUpperInvariant() : "BOTH";
        var unlockHair = kind == "HAIR" || kind == "HAIRSTYLE" || kind == "BOTH";
        var unlockOutfit = kind == "OUTFIT" || kind == "BOTH";
        if (!unlockHair && !unlockOutfit)
        {
            result = $"Invalid style kind '{inputs[1]}'. Use hair, outfit, or both.";
            return false;
        }

        var index = -1;
        var allIndices = inputs.Length < 3 || inputs[2] == "*";
        if (!allIndices && (!int.TryParse(inputs[2], out index) || index < 0))
        {
            result = $"Invalid style index '{inputs[2]}'.";
            return false;
        }

        var unlocked = 0;
        foreach (var girl in girls)
        {
            var fileGirl = playerFile.GetPlayerFileGirl(girl);
            if (fileGirl == null) continue;

            if (unlockHair)
            {
                for (var i = 0; i < girl.hairstyles.Count; i++)
                {
                    if ((allIndices || i == index) && fileGirl.UnlockHairstyle(i))
                    {
                        unlocked++;
                    }
                }
            }

            if (unlockOutfit)
            {
                for (var i = 0; i < girl.outfits.Count; i++)
                {
                    if ((allIndices || i == index) && fileGirl.UnlockOutfit(i))
                    {
                        unlocked++;
                    }
                }
            }
        }

        CommandLookup.RefreshGameUi();
        result = $"Unlocked {unlocked} style(s).";
        return true;
    }
}

/// <summary>
/// Changes a doll's active hairstyle and/or outfit immediately and persists the selection.
/// </summary>
public class SetStyleCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_style";

    /// <inheritdoc/>
    public string Help => "Usage: /set_style <doll> <hairIndex|-1> [outfitIndex|-1]. Changes a doll's hairstyle/outfit.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2 || inputs.Length > 3)
        {
            result = "Expected 2 or 3 arguments: <doll> <hairIndex|-1> [outfitIndex|-1]";
            return false;
        }

        if (!CommandLookup.TryFindDoll(inputs[0], out var doll, out result))
        {
            return false;
        }

        if (doll.girlDefinition == null)
        {
            result = "Target doll has no girl loaded.";
            return false;
        }

        if (!int.TryParse(inputs[1], out var hairIndex))
        {
            result = $"Invalid hairstyle index '{inputs[1]}'.";
            return false;
        }

        var outfitIndex = -1;
        if (inputs.Length == 3 && !int.TryParse(inputs[2], out outfitIndex))
        {
            result = $"Invalid outfit index '{inputs[2]}'.";
            return false;
        }

        var playerFile = CommandContext.TryGetPlayerFile(out var pf, out _) ? pf : null;
        var fileGirl = playerFile?.GetPlayerFileGirl(doll.girlDefinition);

        if (hairIndex >= 0)
        {
            if (fileGirl != null) fileGirl.hairstyleIndex = hairIndex;
            doll.ChangeHairstyle(hairIndex);
        }

        if (outfitIndex >= 0)
        {
            if (fileGirl != null) fileGirl.outfitIndex = outfitIndex;
            doll.ChangeOutfit(outfitIndex);
        }

        result = $"Updated {doll.girlDefinition.girlName} style (hair={doll.currentHairstyleIndex}, outfit={doll.currentOutfitIndex}).";
        return true;
    }
}

/// <summary>
/// Switches a girl's <see cref="ExpandedGirlDefinition"/> body and reloads any active doll displaying her.
/// </summary>
public class SetBodyCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_body";

    /// <inheritdoc/>
    public string Help => "Usage: /set_body <girl> <bodyRelativeId>. Sets a girl's active body.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <girl> <bodyRelativeId>";
            return false;
        }

        if (!CommandLookup.TryFindGirl(inputs[0], out var girl, out result))
        {
            return false;
        }

        if (!CommandLookup.TryParseRelativeId(inputs[1], out var bodyId))
        {
            result = $"Invalid body RelativeId '{inputs[1]}'.";
            return false;
        }

        var expansion = girl.GetExpansion();
        if (expansion == null || !expansion.Bodies.ContainsKey(bodyId))
        {
            result = $"Girl '{girl.girlName}' does not have body '{bodyId}'.";
            return false;
        }

        expansion.SetBody(bodyId);

        if (CommandContext.TryGetSession(out var session, out _) && session.gameCanvas != null)
        {
            var doll = session.gameCanvas.GetDoll(girl);
            if (doll != null)
            {
                doll.LoadGirl(girl, -1, -1, -1, doll.soulGirlDefinition == girl ? null : doll.soulGirlDefinition);
            }
        }

        result = $"Set {girl.girlName}'s body to {bodyId}.";
        return true;
    }
}

/// <summary>
/// Changes a doll's facial expression live.
/// </summary>
public class SetExpressionCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_expression";

    /// <inheritdoc/>
    public string Help => "Usage: /set_expression <doll> <expressionTypeOrIndex> [eyesClosed]. Changes a doll's facial expression.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2 || inputs.Length > 3)
        {
            result = "Expected 2 or 3 arguments: <doll> <expressionTypeOrIndex> [eyesClosed]";
            return false;
        }

        if (!CommandLookup.TryFindDoll(inputs[0], out var doll, out result))
        {
            return false;
        }

        if (doll.girlDefinition == null)
        {
            result = "Target doll has no girl loaded.";
            return false;
        }

        var eyesClosed = false;
        if (inputs.Length == 3 && !CommandLookup.TryParseBool(inputs[2], out eyesClosed))
        {
            result = $"Invalid boolean '{inputs[2]}'.";
            return false;
        }

        if (int.TryParse(inputs[1], out var exprIndex))
        {
            doll.ChangeExpression(exprIndex, eyesClosed);
            result = $"Changed {doll.girlDefinition.girlName}'s expression to index {exprIndex}.";
            return true;
        }

        if (Enum.TryParse<GirlExpressionType>(inputs[1].Trim(), true, out var exprType)
            && Enum.IsDefined(typeof(GirlExpressionType), exprType))
        {
            doll.ChangeExpression(exprType, eyesClosed);
            result = $"Changed {doll.girlDefinition.girlName}'s expression to {exprType}.";
            return true;
        }

        result = $"Invalid expression '{inputs[1]}'. Provide an expression index or GirlExpressionType.";
        return false;
    }
}
