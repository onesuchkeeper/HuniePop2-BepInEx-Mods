using System;
using System.Collections.Generic;
using System.IO;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Serialization;

namespace Hp2BaseMod.JsonData.Cutscenes;

/// <summary>
/// Reads and writes <see cref="CutsceneJson"/> documents on disk,
/// and registers loaded cutscenes with <see cref="ModInterface.DataMod"/>.
/// </summary>
public static class CutsceneFileManager
{
    public static void LoadFromDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories))
        {
            try
            {
                var json = File.ReadAllText(file);
                var cutscene = DataSerializer.Deserialize<CutsceneJson>(json);
                if (cutscene == null)
                {
                    ModInterface.Log.Warning($"DataLoader: Skipped empty cutscene file '{file}'.");
                    continue;
                }

                ModPathUtility.CurrentJsonDirectory = Path.GetDirectoryName(file);
                try
                {
                    ModInterface.DataMod.AddDataMod(cutscene.ToDataMod());
                }
                finally
                {
                    ModPathUtility.CurrentJsonDirectory = null;
                }
                ModInterface.Log.Message($"DataLoader: Loaded cutscene {cutscene.Id} ({cutscene.Name ?? Path.GetFileNameWithoutExtension(file)}) from '{file}'.");
            }
            catch (Exception ex)
            {
                ModInterface.Log.Error($"DataLoader: Failed to load cutscene file '{file}': {ex}");
            }
        }
    }

    public static string SaveToFile(CutsceneDefinition def, string directory, string fileNameOverride = null)
    {
        if (def == null) throw new ArgumentNullException(nameof(def));
        ModPathUtility.CurrentJsonDirectory = directory;
        CutsceneJson jsonModel;
        try
        {
            jsonModel = CutsceneJson.FromDefinition(def);
        }
        finally
        {
            ModPathUtility.CurrentJsonDirectory = null;
        }
        return SaveToFile(jsonModel, directory, fileNameOverride);
    }

    public static string SaveToFile(CutsceneJson cutscene, string directory, string fileNameOverride = null)
    {
        if (cutscene == null) throw new ArgumentNullException(nameof(cutscene));
        if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));

        Directory.CreateDirectory(directory);

        var baseName = !string.IsNullOrWhiteSpace(fileNameOverride)
            ? fileNameOverride
            : (!string.IsNullOrWhiteSpace(cutscene.Name)
                ? cutscene.Name
                : $"cutscene_{cutscene.Id.SourceId}_{cutscene.Id.LocalId}");

        foreach (var c in Path.GetInvalidFileNameChars())
        {
            baseName = baseName.Replace(c, '_');
        }

        var path = Path.Combine(directory, baseName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? baseName
            : baseName + ".json");

        var json = DataSerializer.Serialize(cutscene);
        File.WriteAllText(path, json);
        return path;
    }

    public static IReadOnlyList<CutsceneJson> ReadAllFromDirectory(string directory)
    {
        var result = new List<CutsceneJson>();
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return result;
        }

        foreach (var file in Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories))
        {
            var json = File.ReadAllText(file);
            var cutscene = DataSerializer.Deserialize<CutsceneJson>(json);
            if (cutscene != null)
            {
                result.Add(cutscene);
            }
        }

        return result;
    }
}
