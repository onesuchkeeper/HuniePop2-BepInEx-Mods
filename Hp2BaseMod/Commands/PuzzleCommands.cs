// Hp2BaseMod 2026, By OneSuchKeeper

using System;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Adjusts an active puzzle resource (affection, moves, stamina, passion, sentiment, or broken).
/// </summary>
public class PuzzleResourceCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "puzzle_resource";

    /// <inheritdoc/>
    public string Help => "Usage: /puzzle_resource <affection|moves|stamina|passion|sentiment|broken> <amount> [left|right|focused|unfocused]. Adjusts a puzzle resource.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2 || inputs.Length > 3)
        {
            result = "Expected 2 or 3 arguments: <affection|moves|stamina|passion|sentiment|broken> <amount> [left|right|focused|unfocused]";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        var puzzle = session.Puzzle;
        if (puzzle == null || !puzzle.isPuzzleActive || puzzle.puzzleStatus == null)
        {
            result = "No puzzle is currently active.";
            return false;
        }

        if (!CommandLookup.TryParseResourceType(inputs[0], out var resourceType))
        {
            result = $"Unknown puzzle resource '{inputs[0]}'.";
            return false;
        }

        if (!int.TryParse(inputs[1], out var amount))
        {
            result = $"Invalid amount '{inputs[1]}'.";
            return false;
        }

        var altGirl = puzzle.puzzleStatus.altGirlFocused;
        if (inputs.Length == 3)
        {
            switch (inputs[2].Trim().ToUpperInvariant())
            {
                case "LEFT":
                case "0":
                case "FALSE":
                    altGirl = false;
                    break;
                case "RIGHT":
                case "1":
                case "TRUE":
                    altGirl = true;
                    break;
                case "FOCUSED":
                    altGirl = puzzle.puzzleStatus.altGirlFocused;
                    break;
                case "UNFOCUSED":
                    altGirl = !puzzle.puzzleStatus.altGirlFocused;
                    break;
                default:
                    result = $"Unknown girl target '{inputs[2]}'. Use left, right, focused, or unfocused.";
                    return false;
            }
        }

        var resourceId = resourceType == PuzzleResourceType.AFFECTION
            ? PuzzleResourceId.AffectionTalent
            : PuzzleResourceId.From(resourceType);

        puzzle.puzzleStatus.GetExpansion().AddResourceValue(resourceId, amount, altGirl);
        puzzle.puzzleStatus.CheckChanges();

        var newValue = puzzle.puzzleStatus.GetExpansion().GetResourceValue(
            resourceId,
            altGirl,
            false);

        result = $"{resourceType} adjusted by {amount} (now {newValue}).";
        return true;
    }
}

/// <summary>
/// Immediately fills affection to the current round's goal and triggers round-end evaluation.
/// </summary>
public class WinRoundCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "win_round";

    /// <inheritdoc/>
    public string Help => "Usage: /win_round. Fills the affection meter to win the active puzzle round.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        var puzzle = session.Puzzle;
        if (puzzle == null || !puzzle.isPuzzleActive || puzzle.puzzleStatus == null)
        {
            result = "No puzzle is currently active.";
            return false;
        }

        var status = puzzle.puzzleStatus;
        var needed = Math.Max(0, status.affectionGoal - status.affection);
        status.GetExpansion().AddResourceValue(PuzzleResourceId.AffectionTalent, needed, false);
        status.CheckChanges();
        puzzle.puzzleGrid?.ForceCheckRoundEnd();

        result = $"Filled affection to {status.affection}/{status.affectionGoal}.";
        return true;
    }
}

/// <summary>
/// Revives exhausted girls during an active puzzle.
/// </summary>
public class ReviveGirlsCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "revive_girls";

    /// <inheritdoc/>
    public string Help => "Usage: /revive_girls. Revives exhausted girls in the active puzzle.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        var puzzle = session.Puzzle;
        if (puzzle == null || !puzzle.isPuzzleActive || puzzle.puzzleStatus == null)
        {
            result = "No puzzle is currently active.";
            return false;
        }

        puzzle.puzzleStatus.ReviveGirls();
        puzzle.puzzleStatus.CheckChanges();
        result = "Revived exhausted girls.";
        return true;
    }
}

/// <summary>
/// Sets or toggles girl focus during an active puzzle.
/// </summary>
public class SetFocusCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_focus";

    /// <inheritdoc/>
    public string Help => "Usage: /set_focus <left|right|toggle>. Sets or toggles the active girl focus during a puzzle.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 1)
        {
            result = "Expected 1 argument: <left|right|toggle>";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        var status = session.Puzzle?.puzzleStatus;
        if (status == null || status.isEmpty)
        {
            result = "Puzzle status is not active.";
            return false;
        }

        switch (inputs[0].Trim().ToUpperInvariant())
        {
            case "LEFT":
            case "0":
                status.SetGirlFocus(false);
                break;
            case "RIGHT":
            case "1":
                status.SetGirlFocus(true);
                break;
            case "TOGGLE":
                status.ToggleGirlFocus();
                break;
            default:
                result = $"Invalid focus '{inputs[0]}'. Use left, right, or toggle.";
                return false;
        }

        result = $"Focused girl is now {(status.altGirlFocused ? "right" : "left")}.";
        return true;
    }
}

/// <summary>
/// Adds a global ailment via <see cref="ExpandedAilmentManager"/>.
/// </summary>
public class AddAilmentCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "add_ailment";

    /// <inheritdoc/>
    public string Help => "Usage: /add_ailment <ailment>. Adds a global ailment to the puzzle session.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 1)
        {
            result = "Expected 1 argument: <ailment>";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        if (session.Ailment == null)
        {
            result = "Ailment manager is not active.";
            return false;
        }

        if (!CommandLookup.TryFindAilment(inputs[0], out var ailment, out result))
        {
            return false;
        }

        session.Ailment.GetExpansion().AddGlobal(ailment);
        result = $"Added global ailment '{CommandLookup.SafeObjectName(ailment) ?? ailment.id.ToString()}'.";
        return true;
    }
}

/// <summary>
/// Excludes, unexcludes, or clears excluded token types from the puzzle grid.
/// </summary>
public class ExcludeTokenCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "exclude_token";

    /// <inheritdoc/>
    public string Help => "Usage: /exclude_token <token|clear> [remove]. Excludes or unexcludes a token type on the puzzle grid.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <token|clear> [remove]";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        var grid = session.Puzzle?.puzzleGrid;
        if (grid == null)
        {
            result = "Puzzle grid is not available.";
            return false;
        }

        var gridExp = grid.GetExpansion();
        if (string.Equals(inputs[0], "CLEAR", StringComparison.OrdinalIgnoreCase))
        {
            gridExp.ClearExcludedTokens();
            result = "Cleared all excluded tokens.";
            return true;
        }

        if (!CommandLookup.TryFindToken(inputs[0], out var token, out result))
        {
            return false;
        }

        var remove = inputs.Length == 2 && string.Equals(inputs[1], "REMOVE", StringComparison.OrdinalIgnoreCase);
        if (remove)
        {
            gridExp.RemoveExcludedToken(token);
            result = $"Removed '{token.tokenName}' from excluded tokens.";
        }
        else
        {
            gridExp.AddExcludedToken(token);
            result = $"Excluded token '{token.tokenName}'.";
        }

        return true;
    }
}

/// <summary>
/// Sets stamina freeze on a girl or all girls (<c>*</c>).
/// </summary>
public class SetStaminaFreezeCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_stamina_freeze";

    /// <inheritdoc/>
    public string Help => "Usage: /set_stamina_freeze <girl|*> <value:-1..6>. Freezes starting date stamina (-1 clears freeze).";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <girl|*> <value:-1..6>";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        if (!int.TryParse(inputs[1], out var value) || value < -1 || value > 6)
        {
            result = $"Invalid stamina freeze '{inputs[1]}'. Expected -1 to 6.";
            return false;
        }

        if (inputs[0] == "*" || string.Equals(inputs[0], "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var count = 0;
            foreach (var girl in CommandLookup.GetAllGirls(false))
            {
                playerFile.GetPlayerFileGirl(girl).staminaFreeze = value;
                count++;
            }

            result = $"Set staminaFreeze = {value} for {count} girl(s).";
            return true;
        }

        if (!CommandLookup.TryFindGirl(inputs[0], out var targetGirl, out result))
        {
            return false;
        }

        playerFile.GetPlayerFileGirl(targetGirl).staminaFreeze = value;
        result = $"Set {targetGirl.girlName} staminaFreeze = {value}.";
        return true;
    }
}
