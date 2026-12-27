// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.IO;
using Hp2BaseMod.Utility;
using Newtonsoft.Json.Linq;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Registry mapping MD5-hashed Steam64 IDs to encrypted command strings that are decrypted
/// and executed once startup completes for matching Steam users.
/// </summary>
public sealed class SteamCommandRegistry
{
    private readonly Dictionary<string, List<string>> _entries = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registers an encrypted command string (created by <see cref="CommandCrypto.Encrypt"/>
    /// keyed to the target Steam64 ID string) under the MD5 hash of that Steam64 ID.
    /// Multiple mods may register commands for the same hashed Steam ID.
    /// </summary>
    /// <param name="hashedSteamId">
    /// Uppercase or lowercase hexadecimal MD5 hash of the Steam64 ID, matching <see cref="MD5Utility.Encrypt"/>.
    /// </param>
    /// <param name="encryptedCommand">
    /// Base32 encrypted command string produced by <see cref="CommandCrypto.Encrypt"/> using the raw Steam64 ID as key.
    /// </param>
    public void Register(string hashedSteamId, string encryptedCommand)
    {
        if (string.IsNullOrWhiteSpace(hashedSteamId))
        {
            throw new ArgumentException("Hashed Steam ID cannot be null or whitespace.", nameof(hashedSteamId));
        }

        if (string.IsNullOrWhiteSpace(encryptedCommand))
        {
            throw new ArgumentException("Encrypted command cannot be null or whitespace.", nameof(encryptedCommand));
        }

        var normalizedHash = hashedSteamId.Trim().ToUpperInvariant();
        if (!_entries.TryGetValue(normalizedHash, out var commands))
        {
            commands = new List<string>();
            _entries[normalizedHash] = commands;
        }

        if (!commands.Contains(encryptedCommand))
        {
            commands.Add(encryptedCommand);
        }
    }

    /// <summary>
    /// Registers Steam commands from a JSON object mapping MD5-hashed Steam64 IDs to either
    /// a single encrypted command string or an array of encrypted command strings.
    /// </summary>
    public void LoadFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("JSON content cannot be null or whitespace.", nameof(json));
        }

        var root = JObject.Parse(json);
        foreach (var property in root.Properties())
        {
            var hash = property.Name;
            if (property.Value.Type == JTokenType.String)
            {
                var encrypted = property.Value.Value<string>();
                if (!string.IsNullOrWhiteSpace(encrypted))
                {
                    Register(hash, encrypted);
                }
            }
            else if (property.Value is JArray array)
            {
                foreach (var item in array)
                {
                    if (item.Type == JTokenType.String)
                    {
                        var encrypted = item.Value<string>();
                        if (!string.IsNullOrWhiteSpace(encrypted))
                        {
                            Register(hash, encrypted);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Loads Steam command registrations from a JSON file if it exists.
    /// </summary>
    public void LoadFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            ModInterface.Log?.Warning($"Steam commands file not found at '{filePath}'.");
            return;
        }

        LoadFromJson(File.ReadAllText(filePath));
    }

    /// <summary>
    /// Loads Steam command registrations from all <c>*.json</c> files in <paramref name="directoryPath"/>.
    /// </summary>
    public void LoadFromDirectory(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            return;
        }

        foreach (var filePath in Directory.GetFiles(directoryPath, "*.json"))
        {
            LoadFromFile(filePath);
        }
    }

    /// <summary>
    /// Returns whether any encrypted commands are registered for <paramref name="hashedSteamId"/>.
    /// </summary>
    public bool ContainsHash(string hashedSteamId)
    {
        if (string.IsNullOrWhiteSpace(hashedSteamId))
        {
            return false;
        }

        return _entries.ContainsKey(hashedSteamId.Trim());
    }

    /// <summary>
    /// Attempts to retrieve the encrypted command strings registered for <paramref name="hashedSteamId"/>.
    /// </summary>
    public bool TryGetEncryptedCommands(string hashedSteamId, out IReadOnlyList<string> encryptedCommands)
    {
        if (!string.IsNullOrWhiteSpace(hashedSteamId)
            && _entries.TryGetValue(hashedSteamId.Trim(), out var commands))
        {
            encryptedCommands = commands;
            return true;
        }

        encryptedCommands = Array.Empty<string>();
        return false;
    }

    /// <summary>
    /// Checks the active player's Steam64 ID (if available), hashes it with MD5, and decrypts
    /// and executes any matching registered commands.
    /// </summary>
    /// <returns>The number of registered commands that executed successfully.</returns>
    public int ExecuteForCurrentSteamId()
    {
        if (!CommandCrypto.TryGetSteamId(out var steamId))
        {
            return 0;
        }

        var steamIdText = steamId.ToString();
        var hashedSteamId = MD5Utility.Encrypt(steamIdText);
        if (!TryGetEncryptedCommands(hashedSteamId, out var encryptedCommands))
        {
            return 0;
        }

        var executedCount = 0;
        for (var i = 0; i < encryptedCommands.Count; i++)
        {
            if (!CommandCrypto.TryDecrypt(encryptedCommands[i], steamIdText, out var commandLine))
            {
                ModInterface.Log?.Warning($"Failed to decrypt registered Steam command #{i + 1} for hash {hashedSteamId}.");
                continue;
            }

            if (ModInterface.TryExecuteCommandLine(commandLine, out var result))
            {
                executedCount++;
            }
            else
            {
                ModInterface.Log?.Warning($"Registered Steam command #{i + 1} for hash {hashedSteamId} failed: {result}");
            }
        }

        return executedCount;
    }
}
