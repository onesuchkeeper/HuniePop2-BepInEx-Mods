using System;
using System.Collections.Generic;
using System.IO;

namespace Hp2BaseMod.JsonData.Metadata;

/// <summary>
/// Resolves symbolic or local-installation asset paths (such as token-prefixed paths
/// like <c>${ost}/track.wav</c> or <c>${dac}/img.jpg</c>) to local filesystem paths.
/// </summary>
public interface IPathResolver
{
    /// <summary>
    /// Attempts to resolve <paramref name="path"/> to a local filesystem path.
    /// Returns <c>true</c> if this resolver owns the path syntax (even when
    /// <paramref name="resolvedPath"/> is <c>null</c> because the target installation/root
    /// is unconfigured or unavailable), or <c>false</c> to let other resolvers or
    /// relative-path resolution handle it.
    /// </summary>
    bool TryResolvePath(string path, out string resolvedPath);
}

/// <summary>
/// An <see cref="IPathResolver"/> that expands leading <c>${token}</c> prefixes
/// using registered root directories or dynamic root-path providers.
/// </summary>
public sealed class PathTokenResolver : IPathResolver
{
    private readonly Dictionary<string, Func<string>> _roots = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registers a static root path for <paramref name="token"/> (without <c>${}</c>).
    /// </summary>
    public PathTokenResolver WithRoot(string token, string rootPath)
    {
        if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("Token cannot be empty.", nameof(token));
        _roots[token.Trim()] = () => rootPath;
        return this;
    }

    /// <summary>
    /// Registers a dynamic root-path provider for <paramref name="token"/> (without <c>${}</c>).
    /// </summary>
    public PathTokenResolver WithRoot(string token, Func<string> rootProvider)
    {
        if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("Token cannot be empty.", nameof(token));
        _roots[token.Trim()] = rootProvider ?? throw new ArgumentNullException(nameof(rootProvider));
        return this;
    }

    public bool TryResolvePath(string path, out string resolvedPath)
    {
        resolvedPath = null;
        if (!TryParseToken(path, out var token, out var remainder))
        {
            return false;
        }

        if (!_roots.TryGetValue(token, out var provider))
        {
            return false;
        }

        var root = provider?.Invoke();
        if (string.IsNullOrWhiteSpace(root))
        {
            return true;
        }

        var combined = string.IsNullOrEmpty(remainder)
            ? root
            : Path.Combine(root, remainder.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar));

        try
        {
            resolvedPath = Path.GetFullPath(combined);
        }
        catch
        {
            resolvedPath = combined;
        }

        return true;
    }

    public static bool TryParseToken(string path, out string token, out string remainder)
    {
        token = null;
        remainder = null;

        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("${", StringComparison.Ordinal))
        {
            return false;
        }

        var endIdx = path.IndexOf('}', 2);
        if (endIdx <= 2)
        {
            return false;
        }

        token = path.Substring(2, endIdx - 2).Trim();
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        var rest = path.Substring(endIdx + 1);
        if (rest.Length == 0)
        {
            remainder = string.Empty;
            return true;
        }

        if (rest[0] != '/' && rest[0] != '\\')
        {
            return false;
        }

        remainder = rest.TrimStart('/', '\\');
        return true;
    }
}
