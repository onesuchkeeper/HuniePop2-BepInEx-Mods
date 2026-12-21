using System;

namespace Hp2BaseMod.Serialization;

/// <summary>
/// Default <see cref="ISourceIdResolver"/> backed by <see cref="ModInterface"/>.
/// </summary>
public sealed class ModInterfaceSourceIdResolver : ISourceIdResolver
{
    public static readonly ModInterfaceSourceIdResolver Instance = new();

    private ModInterfaceSourceIdResolver() { }

    public string GetSourceGuid(int sourceId)
    {
        return ModInterface.GetSourceGUID(sourceId);
    }

    public int GetSourceId(string sourceGuid)
    {
        if (string.IsNullOrWhiteSpace(sourceGuid))
        {
            throw new ArgumentException("Source GUID cannot be null or whitespace.", nameof(sourceGuid));
        }

        if (string.Equals(sourceGuid, "HP2", StringComparison.OrdinalIgnoreCase))
        {
            return -1;
        }

        return ModInterface.GetSourceId(sourceGuid);
    }
}
