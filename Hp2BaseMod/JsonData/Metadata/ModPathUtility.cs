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
    public Dictionary<string, string> PathRoots { get; set; } = new();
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

    /// <summary>
    /// Optional scoped <see cref="IPathResolver"/> for the JSON file currently being converted into a DataMod.
    /// </summary>
    public static IPathResolver CurrentPathResolver { get; set; }

    private static readonly List<IPathResolver> GlobalResolvers = new();
    private static readonly PathTokenResolver GlobalTokenResolver = new();

    public static void RegisterPathResolver(IPathResolver resolver)
    {
        if (resolver == null) throw new ArgumentNullException(nameof(resolver));
        if (!GlobalResolvers.Contains(resolver))
        {
            GlobalResolvers.Add(resolver);
        }
    }

    public static bool UnregisterPathResolver(IPathResolver resolver)
        => resolver != null && GlobalResolvers.Remove(resolver);

    public static void RegisterPathRoot(string token, string rootPath)
        => GlobalTokenResolver.WithRoot(token, rootPath);

    public static void RegisterPathRoot(string token, Func<string> rootProvider)
        => GlobalTokenResolver.WithRoot(token, rootProvider);

    public static string ResolvePath(string baseDirectory, string pathOrRelative, IPathResolver scopedResolver = null)
    {
        if (string.IsNullOrWhiteSpace(pathOrRelative)) return pathOrRelative;

        if (scopedResolver != null && scopedResolver.TryResolvePath(pathOrRelative, out var scopedResolved))
        {
            return scopedResolved;
        }

        var currentResolver = CurrentPathResolver;
        if (currentResolver != null && !ReferenceEquals(currentResolver, scopedResolver)
            && currentResolver.TryResolvePath(pathOrRelative, out var currentResolved))
        {
            return currentResolved;
        }

        foreach (var resolver in GlobalResolvers)
        {
            if (resolver.TryResolvePath(pathOrRelative, out var globalResolved))
            {
                return globalResolved;
            }
        }

        if (GlobalTokenResolver.TryResolvePath(pathOrRelative, out var tokenResolved))
        {
            return tokenResolved;
        }

        // Unhandled ${token}/... paths should not be treated as literal relative directories.
        if (PathTokenResolver.TryParseToken(pathOrRelative, out _, out _))
        {
            return null;
        }

        return ResolveRelativePath(baseDirectory, pathOrRelative);
    }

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
