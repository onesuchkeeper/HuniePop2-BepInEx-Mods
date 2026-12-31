using System;
using Hp2BaseMod;
using Hp2BaseMod.Serialization;

namespace RogueDate.Data;

/// <summary>
/// Manages persistent Rogue Date progression and active run state inside Hp2BaseMod's isolated ModSaveData.
/// </summary>
public static class RogueSaveManager
{
    private static RogueSaveData _saveData = new();
    private static bool _hasLoadedFromModSave;

    public static RogueSaveData SaveData
    {
        get
        {
            EnsureLoaded();
            return _saveData;
        }
    }

    public static RogueProfileData CurrentProfile
    {
        get
        {
            var slot = Game.Persistence != null ? Game.Persistence.loadedFileIndex : 0;
            return SaveData.GetOrCreateProfile(Math.Max(0, slot));
        }
    }

    public static void EnsureLoaded()
    {
        if (_hasLoadedFromModSave) return;
        if (ModInterface.Save == null) return;

        _hasLoadedFromModSave = true;
        var rawJson = ModInterface.GetSourceSave(Plugin.ModId);
        LoadFromJson(rawJson);
    }

    public static void Initialize()
    {
        ModInterface.Events.PreGameSave += On_PreGameSave;
        ModInterface.Events.PreLoadPlayerFile += On_PreLoadPlayerFile;
        ModInterface.Events.SaveFileReset += On_SaveFileReset;
    }

    public static void Shutdown()
    {
        ModInterface.Events.PreGameSave -= On_PreGameSave;
        ModInterface.Events.PreLoadPlayerFile -= On_PreLoadPlayerFile;
        ModInterface.Events.SaveFileReset -= On_SaveFileReset;
    }

    public static void LoadFromJson(string json, ISourceIdResolver resolver = null)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            _saveData = new RogueSaveData();
            _saveData.Clean();
            return;
        }

        try
        {
            _saveData = DataSerializer.Deserialize<RogueSaveData>(json, resolver) ?? new RogueSaveData();
            _saveData.Clean();
        }
        catch (Exception ex)
        {
            ModInterface.Log.Error($"RogueDate: Failed to deserialize save data, resetting cleanly. {ex}");
            _saveData = new RogueSaveData();
            _saveData.Clean();
        }
    }

    public static string SerializeToJson(ISourceIdResolver resolver = null)
    {
        _saveData.Clean();
        return DataSerializer.Serialize(_saveData, resolver);
    }

    public static void SaveGame()
    {
        if (Game.Persistence == null) return;
        EnsureLoaded();
        ModInterface.SetSourceSave(Plugin.ModId, SerializeToJson());
        Game.Persistence.SaveGame();
    }

    private static void On_PreLoadPlayerFile(PlayerFile _)
    {
        _hasLoadedFromModSave = true;
        var rawJson = ModInterface.GetSourceSave(Plugin.ModId);
        LoadFromJson(rawJson);
    }

    private static void On_PreGameSave()
    {
        ModInterface.SetSourceSave(Plugin.ModId, SerializeToJson());
    }

    private static void On_SaveFileReset(int slotIndex)
    {
        for (var i = _saveData.Profiles.Count - 1; i >= 0; i--)
        {
            if (_saveData.Profiles[i].SlotIndex == slotIndex)
            {
                _saveData.Profiles.RemoveAt(i);
            }
        }
    }
}
