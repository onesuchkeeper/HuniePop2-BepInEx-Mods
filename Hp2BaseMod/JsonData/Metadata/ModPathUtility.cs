using System;
using System.Collections.Generic;
using System.IO;

namespace Hp2BaseMod.JsonData.Metadata;

/// <summary>
/// Serializable project metadata storing the active mod GUID and relative paths
/// to asset folders and Unity AssetBundles.
/// </summary>
public class ModMetadataJson
{
    public string ModGuid { get; set; }
    public List<string> AssetFolders { get; set; } = new();
    public List<string> AssetBundlePaths { get; set; } = new();
}

/// <summary>
/// Utilities for converting paths to/from paths relative to a JSON file's directory
/// so exported mods remain portable when moved to another folder with the same structure.
/// </summary>
public static class ModPathUtility
{
    /// <summary>
    /// Directory of the JSON file currently being deserialized/converted into a DataMod.
    /// </summary>
    public static string CurrentJsonDirectory { get; set; }

    public static string MakeRelativePath(string baseDirectory, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(targetPath)) return targetPath;
        if (string.IsNullOrWhiteSpace(baseDirectory)) return targetPath;

        try
        {
            var fullBase = Path.GetFullPath(baseDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                           + Path.DirectorySeparatorChar;
            var fullTarget = Path.GetFullPath(targetPath);

            var baseUri = new Uri(fullBase);
            var targetUri = new Uri(fullTarget);
            if (!string.Equals(baseUri.Scheme, targetUri.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                return targetPath;
            }

            var rel = Uri.UnescapeDataString(baseUri.MakeRelativeUri(targetUri).ToString())
                .Replace('/', Path.DirectorySeparatorChar);
            return string.IsNullOrEmpty(rel) ? "." : rel;
        }
        catch
        {
            return targetPath;
        }
    }

    public static string ResolveRelativePath(string baseDirectory, string pathOrRelative)
    {
        if (string.IsNullOrWhiteSpace(pathOrRelative)) return pathOrRelative;
        if (Path.IsPathRooted(pathOrRelative) || string.IsNullOrWhiteSpace(baseDirectory))
        {
            return Path.GetFullPath(pathOrRelative);
        }

        try
        {
            return Path.GetFullPath(Path.Combine(baseDirectory, pathOrRelative));
        }
        catch
        {
            return pathOrRelative;
        }
    }
}
