using System.Collections.Generic;

namespace Hp2BaseMod.Serialization;

/// <summary>
/// Root JSON document containing a mapping of assumed <see cref="Hp2BaseMod.RelativeId"/> source IDs
/// to mod GUIDs/names alongside the serialized GameData payload.
/// </summary>
public class DataDocument<T>
{
    /// <summary>
    /// Maps assumed <see cref="Hp2BaseMod.RelativeId.SourceId"/> values in <see cref="Data"/>
    /// to mod GUIDs/names. On read, assumed IDs are remapped to the real runtime source IDs.
    /// </summary>
    public Dictionary<int, string> Sources { get; set; } = new();

    /// <summary>
    /// The serialized GameData payload.
    /// </summary>
    public T Data { get; set; }
}
