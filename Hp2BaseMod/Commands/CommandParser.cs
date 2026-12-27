// Hp2BaseMod 2026, By OneSuchKeeper

using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Tokenizes command lines and command lists while respecting quoted arguments and escape sequences.
/// </summary>
public static class CommandParser
{
    /// <summary>
    /// Parses a full command line (with or without a leading <c>/</c>) into a command name and arguments.
    /// </summary>
    /// <param name="commandLine">The raw command line text.</param>
    /// <param name="commandName">The parsed command name, or <see cref="string.Empty"/> if empty.</param>
    /// <param name="parameters">The parsed argument array.</param>
    /// <returns><see langword="true"/> if a non-empty command name was parsed; otherwise <see langword="false"/>.</returns>
    public static bool ParseCommandLine(string commandLine, out string commandName, out string[] parameters)
    {
        commandName = string.Empty;
        parameters = [];

        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return false;
        }

        var trimmed = commandLine.Trim();
        if (trimmed.StartsWith("/"))
        {
            trimmed = trimmed.Substring(1).TrimStart();
        }

        var tokens = Tokenize(trimmed);
        if (tokens.Count == 0)
        {
            return false;
        }

        commandName = tokens[0];
        parameters = tokens.Skip(1).ToArray();
        return true;
    }

    /// <summary>
    /// Splits a string into whitespace-delimited tokens, keeping quoted spans intact.
    /// </summary>
    public static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return tokens;
        }

        var current = new StringBuilder();
        var inQuotes = false;
        var hasToken = false;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];

            if (ch == '\\' && i + 1 < text.Length && (text[i + 1] == '"' || text[i + 1] == '\\'))
            {
                current.Append(text[i + 1]);
                i++;
                hasToken = true;
                continue;
            }

            if (ch == '"')
            {
                inQuotes = !inQuotes;
                hasToken = true;
                continue;
            }

            if (!inQuotes && char.IsWhiteSpace(ch))
            {
                if (hasToken)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }

                continue;
            }

            current.Append(ch);
            hasToken = true;
        }

        if (hasToken)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    /// <summary>
    /// Extracts individual command lines from batch arguments.
    /// Supports both quoted command arguments (e.g. <c>"cmd1 a" "cmd2 b"</c>) and
    /// semicolon-separated unquoted commands (e.g. <c>cmd1 a ; cmd2 b</c>).
    /// </summary>
    public static List<string> SplitCommandList(string[] inputs)
    {
        var commands = new List<string>();
        if (inputs == null || inputs.Length == 0)
        {
            return commands;
        }

        if (inputs.Any(x => !string.IsNullOrEmpty(x) && x.Any(char.IsWhiteSpace)))
        {
            foreach (var entry in inputs)
            {
                var trimmed = entry?.Trim();
                if (!string.IsNullOrEmpty(trimmed) && trimmed != ";")
                {
                    commands.Add(trimmed);
                }
            }

            return commands;
        }

        var joined = string.Join(" ", inputs);
        var parts = joined.Split(';');
        for (var i = 0; i < parts.Length; i++)
        {
            var trimmed = parts[i].Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                commands.Add(trimmed);
            }
        }

        return commands;
    }
}
