using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Metadata;
using Newtonsoft.Json;

namespace DataLoader.GameData.Metadata;

/// <summary>
/// Manages mod metadata (<c>metadata.json</c>), active mod GUID/source ID, and
/// forwards configured folders/AssetBundles to <see cref="ModAssetCatalog"/>.
/// </summary>
public static class ModMetadataManager
{
    public static string ActiveModGuid { get; private set; } = MyPluginInfo.PLUGIN_GUID;

    public static readonly List<string> ResolvedAssetFolders = new();
    public static readonly List<string> ResolvedAssetBundles = new();
    public static readonly Dictionary<string, string> ResolvedPathRoots = new(StringComparer.OrdinalIgnoreCase);

    public static void SetActiveModGuid(string guid)
    {
        ActiveModGuid = string.IsNullOrWhiteSpace(guid) ? MyPluginInfo.PLUGIN_GUID : guid.Trim();
        if (ModInterface.Log != null)
        {
            _ = ModInterface.GetSourceId(ActiveModGuid);
        }
    }

    public static int GetActiveSourceId()
        => ModInterface.GetSourceId(string.IsNullOrWhiteSpace(ActiveModGuid) ? MyPluginInfo.PLUGIN_GUID : ActiveModGuid);

    public static void SetPathRoot(string token, string resolvedPath)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        var cleanToken = token.Trim();
        ResolvedPathRoots[cleanToken] = resolvedPath;
        ModPathUtility.RegisterPathRoot(cleanToken, () =>
            ResolvedPathRoots.TryGetValue(cleanToken, out var p) && !string.IsNullOrWhiteSpace(p) && Directory.Exists(p)
                ? p
                : null);
    }

    public static void RemovePathRoot(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        ResolvedPathRoots.Remove(token.Trim());
    }

    public static void RescanCatalog()
        => ModAssetCatalog.Rescan(ResolvedAssetFolders, ResolvedAssetBundles, ResolvedPathRoots);

    public static void LoadFromFileIfExists(string metadataFilePath)
    {
        if (string.IsNullOrWhiteSpace(metadataFilePath) || !File.Exists(metadataFilePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(metadataFilePath);
            var model = JsonConvert.DeserializeObject<ModMetadataJson>(json);
            if (model == null) return;

            if (!string.IsNullOrWhiteSpace(model.ModGuid))
            {
                SetActiveModGuid(model.ModGuid);
            }

            var baseDir = Path.GetDirectoryName(metadataFilePath);
            if (model.AssetFolders != null)
            {
                foreach (var folder in model.AssetFolders)
                {
                    if (string.IsNullOrWhiteSpace(folder)) continue;
                    var resolved = ModPathUtility.ResolveRelativePath(baseDir, folder);
                    if (!ResolvedAssetFolders.Contains(resolved, StringComparer.OrdinalIgnoreCase))
                    {
                        ResolvedAssetFolders.Add(resolved);
                    }
                }
            }

            if (model.AssetBundlePaths != null)
            {
                foreach (var bundle in model.AssetBundlePaths)
                {
                    if (string.IsNullOrWhiteSpace(bundle)) continue;
                    var resolved = ModPathUtility.ResolveRelativePath(baseDir, bundle);
                    if (!ResolvedAssetBundles.Contains(resolved, StringComparer.OrdinalIgnoreCase))
                    {
                        ResolvedAssetBundles.Add(resolved);
                    }
                }
            }

            if (model.PathRoots != null)
            {
                foreach (var kv in model.PathRoots)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key) || string.IsNullOrWhiteSpace(kv.Value)) continue;
                    var resolved = ModPathUtility.ResolveRelativePath(baseDir, kv.Value);
                    SetPathRoot(kv.Key, resolved);
                }
            }

            ModInterface.Log?.Message($"DataLoader: Loaded metadata from '{metadataFilePath}' (ModGuid='{ActiveModGuid}', Folders={ResolvedAssetFolders.Count}, Bundles={ResolvedAssetBundles.Count}, PathRoots={ResolvedPathRoots.Count}).");
        }
        catch (Exception ex)
        {
            ModInterface.Log?.Error($"DataLoader: Failed to load metadata '{metadataFilePath}': {ex}");
        }
    }

    public static string SaveToFile(string metadataFilePath)
    {
        if (string.IsNullOrWhiteSpace(metadataFilePath)) throw new ArgumentNullException(nameof(metadataFilePath));

        var baseDir = Path.GetDirectoryName(metadataFilePath);
        if (!string.IsNullOrEmpty(baseDir)) Directory.CreateDirectory(baseDir);

        var model = new ModMetadataJson
        {
            ModGuid = ActiveModGuid,
            AssetFolders = ResolvedAssetFolders
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Select(f => ModPathUtility.MakeRelativePath(baseDir, f))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            AssetBundlePaths = ResolvedAssetBundles
                .Where(b => !string.IsNullOrWhiteSpace(b))
                .Select(b => ModPathUtility.MakeRelativePath(baseDir, b))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            PathRoots = ResolvedPathRoots
                .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
                .ToDictionary(
                    kv => kv.Key,
                    kv => ModPathUtility.MakeRelativePath(baseDir, kv.Value),
                    StringComparer.OrdinalIgnoreCase)
        };

        var json = JsonConvert.SerializeObject(model, Formatting.Indented);
        File.WriteAllText(metadataFilePath, json);
        return metadataFilePath;
    }
}
