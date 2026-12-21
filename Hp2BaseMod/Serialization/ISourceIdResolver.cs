namespace Hp2BaseMod.Serialization;

/// <summary>
/// Resolves between runtime <see cref="Hp2BaseMod.RelativeId.SourceId"/> integers and mod GUID/names.
/// </summary>
public interface ISourceIdResolver
{
    /// <summary>
    /// Gets the mod GUID/name for a runtime source ID (e.g. -1 => "HP2").
    /// </summary>
    string GetSourceGuid(int sourceId);

    /// <summary>
    /// Gets or assigns the runtime source ID for a mod GUID/name (e.g. "HP2" => -1).
    /// </summary>
    int GetSourceId(string sourceGuid);
}
