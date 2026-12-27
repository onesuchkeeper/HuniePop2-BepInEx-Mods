// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Lists all registered command names, optionally filtered by substring.
/// </summary>
public class CommandsCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "commands";

    /// <inheritdoc/>
    public string Help => "Usage: /commands [filter]. Lists all registered commands (optionally filtered by substring).";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        var filter = inputs != null && inputs.Length > 0 ? inputs[0].Trim() : string.Empty;
        var names = ModInterface.Commands.Values
            .Select(x => x.Name)
            .Where(x => string.IsNullOrEmpty(filter) || x.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        result = $"Commands ({names.Length}): {string.Join(", ", names)}";
        return true;
    }
}

/// <summary>
/// Executes a list of commands in order.
/// Supports quoted command strings (<c>/batch "cmd1 a" "cmd2 b"</c>) or
/// semicolon-separated commands (<c>/batch cmd1 a ; cmd2 b</c>).
/// </summary>
public class BatchCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "batch";

    /// <inheritdoc/>
    public string Help => "Usage: /batch [--continue|-c] \"cmd1 args\" \"cmd2 args\" OR /batch cmd1 args ; cmd2 args. Runs a list of commands sequentially.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length == 0)
        {
            result = "Expected one or more commands to run.";
            return false;
        }

        var continueOnError = false;
        var filtered = new List<string>(inputs.Length);
        for (var i = 0; i < inputs.Length; i++)
        {
            var token = inputs[i];
            if (string.Equals(token, "--continue", StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, "-c", StringComparison.OrdinalIgnoreCase))
            {
                continueOnError = true;
                continue;
            }

            filtered.Add(token);
        }

        var commands = CommandParser.SplitCommandList(filtered.ToArray());
        if (commands.Count == 0)
        {
            result = "No valid commands found in list.";
            return false;
        }

        var succeeded = 0;
        var failed = 0;
        var results = new List<string>(commands.Count);

        for (var i = 0; i < commands.Count; i++)
        {
            var ok = ModInterface.TryExecuteCommandLine(commands[i], out var stepResult);
            if (ok)
            {
                succeeded++;
                results.Add(stepResult);
            }
            else
            {
                failed++;
                results.Add($"[FAIL #{i + 1}] {stepResult}");
                if (!continueOnError)
                {
                    result = $"Batch stopped at step {i + 1}/{commands.Count}: {stepResult}";
                    return false;
                }
            }
        }

        result = failed == 0
            ? $"Ran {succeeded}/{commands.Count} commands: {string.Join(" | ", results)}"
            : $"Ran {commands.Count} commands ({succeeded} ok, {failed} failed): {string.Join(" | ", results)}";
        return failed == 0;
    }
}

/// <summary>
/// Accepts a decryption key and an encrypted command string, decrypts it, and executes the resulting command.
/// </summary>
public class DecryptCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "decrypt";

    /// <inheritdoc/>
    public string Help => "Usage: /decrypt <key> <encryptedCommand>. Decrypts an encrypted command payload with the given key and executes it.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <key> <encryptedCommand>";
            return false;
        }

        return ModInterface.TryExecuteEncryptedCommand(inputs[0], inputs[1], out result);
    }
}

/// <summary>
/// Attempts to decrypt and execute an encrypted command using the player's current Steam ID as the key.
/// </summary>
public class SteamDecryptCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "steam_decrypt";

    /// <inheritdoc/>
    public string Help => "Usage: /steam_decrypt <encryptedCommand> [salt]. Decrypts and executes a command encrypted for your Steam ID.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <encryptedCommand> [salt]";
            return false;
        }

        var salt = inputs.Length == 2 ? inputs[1] : string.Empty;
        return ModInterface.TryExecuteEncryptedCommandForSteam(inputs[0], out result, salt);
    }
}

/// <summary>
/// Encrypts a plaintext command string with a key into a Base32 payload suitable for <see cref="DecryptCommand"/> or easter eggs.
/// </summary>
public class EncryptCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "encrypt";

    /// <inheritdoc/>
    public string Help => "Usage: /encrypt <key> <command...>. Encrypts a command using the given key and logs the payload.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2)
        {
            result = "Expected at least 2 arguments: <key> <command...>";
            return false;
        }

        var key = inputs[0];
        if (string.IsNullOrEmpty(key))
        {
            result = "Encryption key cannot be empty.";
            return false;
        }

        var commandText = string.Join(" ", inputs.Skip(1));
        var encrypted = CommandCrypto.Encrypt(commandText, key);
        ModInterface.Log.Message($"Encrypted command payload: {encrypted}");
        result = encrypted;
        return true;
    }
}

/// <summary>
/// Computes a SHA-256 hash of a value (with optional salt), useful for checking Steam IDs or secrets without storing them in plain text.
/// </summary>
public class HashCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "hash";

    /// <inheritdoc/>
    public string Help => "Usage: /hash <value> [salt]. Computes and logs the SHA-256 hex digest.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 2)
        {
            result = "Expected 1 or 2 arguments: <value> [salt]";
            return false;
        }

        var salt = inputs.Length == 2 ? inputs[1] : string.Empty;
        var digest = CommandCrypto.HashSha256(inputs[0], salt);
        ModInterface.Log.Message($"SHA-256 hash: {digest}");
        result = digest;
        return true;
    }
}

/// <summary>
/// Displays the active player's Steam64 ID (and optional salted SHA-256 hash).
/// </summary>
public class SteamIdCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "steam_id";

    /// <inheritdoc/>
    public string Help => "Usage: /steam_id [salt]. Shows your Steam64 ID (or its salted SHA-256 hash if a salt is provided).";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 1)
        {
            result = "Expected 0 or 1 arguments: [salt]";
            return false;
        }

        if (!CommandCrypto.TryGetSteamId(out var steamId))
        {
            result = "Steam is not initialized or no Steam ID is available.";
            return false;
        }

        if (inputs != null && inputs.Length == 1 && !string.IsNullOrEmpty(inputs[0]))
        {
            var hash = CommandCrypto.HashSha256(steamId.ToString(), inputs[0]);
            ModInterface.Log.Message($"Steam ID hash: {hash}");
            result = $"Steam ID Hash: {hash}";
            return true;
        }

        result = $"Steam ID: {steamId}";
        return true;
    }
}

/// <summary>
/// Executes a command only when the active player's Steam ID matches the expected SHA-256 hash.
/// </summary>
public class IfSteamCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "if_steam";

    /// <inheritdoc/>
    public string Help => "Usage: /if_steam <sha256Hash> [salt:<salt>] <command...>. Runs the command only if the player's Steam ID matches the hash.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2)
        {
            result = "Expected at least 2 arguments: <sha256Hash> [salt:<salt>] <command...>";
            return false;
        }

        if (!CommandCrypto.TryGetSteamId(out var steamId))
        {
            result = "Steam ID is not available.";
            return false;
        }

        var expectedHash = inputs[0];
        var salt = string.Empty;
        var commandStartIndex = 1;

        if (inputs.Length >= 3 && inputs[1].StartsWith("salt:", StringComparison.OrdinalIgnoreCase))
        {
            salt = inputs[1].Substring(5);
            commandStartIndex = 2;
        }

        if (!CommandCrypto.MatchesSha256(steamId.ToString(), expectedHash, salt))
        {
            result = "Steam ID did not match.";
            return false;
        }

        var commandLine = string.Join(" ", inputs.Skip(commandStartIndex));
        return ModInterface.TryExecuteCommandLine(commandLine, out result);
    }
}
