using System;
using System.Collections.Generic;
using System.IO;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Serialization;

namespace Hp2BaseMod.JsonData.Common;

/// <summary>
/// Shared serialization, ID resolution, and directory loading/saving helpers for GameData JSON documents.
/// </summary>
public static class GameDataJsonUtility
{
    public static RelativeId GetId(Definition def, ModData modData = null)
    {
        if (def == null) return RelativeId.Default;
        modData ??= SafeModData();
        return modData != null ? modData.GetDataId(def) : new RelativeId(-1, def.id);
    }

    public static RelativeId? GetIdOrNull(Definition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= SafeModData();
        return modData != null ? modData.GetDataId(def) : new RelativeId(-1, def.id);
    }

    public static RelativeId? FindRegisteredId<T>(IReadOnlyDictionary<RelativeId, T> dict, T value)
        where T : class
    {
        if (dict == null || ReferenceEquals(value, null)) return null;
        foreach (var kv in dict)
        {
            if (ReferenceEquals(kv.Value, value)) return kv.Key;
        }
        return null;
    }

    public static ModData SafeModData()
    {
        try
        {
            return ModInterface.Data;
        }
        catch
        {
            return null;
        }
    }

    public static GameDefinitionProvider SafeGameData()
    {
        try
        {
            return ModInterface.GameData;
        }
        catch
        {
            return null;
        }
    }

    public static string SanitizeFileName(string name, string fallback)
    {
        var baseName = string.IsNullOrWhiteSpace(name) ? fallback : name;
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            baseName = baseName.Replace(c, '_');
        }
        return baseName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? baseName
            : baseName + ".json";
    }

    public static string SaveJson<TJson>(TJson model, string directory, string fileName)
    {
        if (model == null) throw new ArgumentNullException(nameof(model));
        if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));

        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, SanitizeFileName(fileName, "data"));
        var json = DataSerializer.Serialize(model);
        File.WriteAllText(path, json);
        return path;
    }

    public static void LoadDirectory<TJson>(string directory, string typeLabel, Action<TJson, string> registerAction)
        => LoadDirectory(directory, typeLabel, registerAction, null);

    public static void LoadDirectory<TJson>(string directory, string typeLabel, Action<TJson, string> registerAction, IPathResolver pathResolver)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return;

        foreach (var file in Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories))
        {
            LoadFile(file, typeLabel, registerAction, pathResolver);
        }
    }

    public static bool LoadFile<TJson>(string file, string typeLabel, Action<TJson, string> registerAction, IPathResolver pathResolver = null)
    {
        if (string.IsNullOrWhiteSpace(file) || !File.Exists(file)) return false;

        try
        {
            var json = File.ReadAllText(file);
            var model = DataSerializer.Deserialize<TJson>(json);
            if (model == null)
            {
                ModInterface.Log.Warning($"DataLoader: Skipped empty {typeLabel} file '{file}'.");
                return false;
            }

            var prevDir = ModPathUtility.CurrentJsonDirectory;
            var prevResolver = ModPathUtility.CurrentPathResolver;
            ModPathUtility.CurrentJsonDirectory = Path.GetDirectoryName(file);
            if (pathResolver != null)
            {
                ModPathUtility.CurrentPathResolver = pathResolver;
            }
            try
            {
                registerAction(model, file);
            }
            finally
            {
                ModPathUtility.CurrentJsonDirectory = prevDir;
                ModPathUtility.CurrentPathResolver = prevResolver;
            }

            return true;
        }
        catch (Exception ex)
        {
            ModInterface.Log.Error($"DataLoader: Failed to load {typeLabel} file '{file}': {ex}");
            return false;
        }
    }
}
