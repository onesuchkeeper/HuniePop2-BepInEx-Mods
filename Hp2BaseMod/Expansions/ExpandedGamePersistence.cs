namespace Hp2BaseMod;

/// <summary>
/// Expansion wrapper for <see cref="GamePersistence"/> exposing private save state.
/// </summary>
[Expansion(typeof(GamePersistence))]
public partial class ExpandedGamePersistence
{
    internal SaveData SaveDataInternal => _saveData;
    internal int LoadedFileIndexInternal => _loadedFileIndex;
}
