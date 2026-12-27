// Hp2BaseMod 2021, By OneSuchKeeper

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Hp2BaseMod.Save;

/// <summary>
/// This splits mod data from default data. The goal is to keep as much valid data in the default save file as
/// possible so the player keeps their progress even when uninstalling mods
/// </summary>
[Serializable]
public class ModSaveData
{
    private static readonly int DEFAULT_FILE_COUNT = 4;

    public List<RelativeId> UnlockedCodes;
    public List<SaveFile> AdditionalFiles;
    public List<ModSaveFile> ModFiles = new();

    public ModSaveFile GetCurrentFile()
    {
        while (ModFiles.Count < Game.Persistence.loadedFileIndex + 1)
        {
            ModFiles.Add(new());
        }

        return ModFiles[Game.Persistence.loadedFileIndex];
    }

    public ModSaveFile GetFile(int index)
    {
        while (ModFiles.Count < index + 1)
        {
            ModFiles.Add(new());
        }

        return ModFiles[index];
    }

    [Obsolete("Here for legacy saves, use ModSaveMeta.SourceGUID_Id instead")]
    public Dictionary<string, int> SourceGUID_Id = new Dictionary<string, int>();
    public Dictionary<int, string> SourceSaves = new Dictionary<int, string>();

    /// <summary>
    /// Removes modded data from the saveData and updates this with it
    /// </summary>
    /// <param name="saveData"></param>
    public void Strip(SaveData saveData)
        => Strip(saveData, Game.Persistence?.loadedFileIndex ?? -1);

    internal void Strip(SaveData saveData, int loadedFileIndex)
    {
        UnlockedCodes = null;
        AdditionalFiles = null;

        if (saveData == null) return;

        // codes
        if (saveData.unlockedCodes != null)
        {
            UnlockedCodes = new List<RelativeId>();
            var defaultCodes = new List<int>();

            foreach (var code in saveData.unlockedCodes)
            {
                if (DefaultData.IsDefaultCode(code))
                {
                    defaultCodes.Add(code);
                }
                else if (ModInterface.Data.TryGetDataId(GameDataType.Code, code, out var relativeId))
                {
                    UnlockedCodes.Add(relativeId);
                }
            }

            saveData.unlockedCodes = defaultCodes;
        }

        //save files
        if (saveData.files != null)
        {
            SaveUtility.MatchListLength(saveData.files, ModFiles);

            int i = 0;
            foreach (var (file, mod) in saveData.files.Zip(ModFiles, (x, y) => (x, y)))
            {
                mod.Strip(file, i++ == loadedFileIndex);
            }

            AdditionalFiles = saveData.files.Skip(DEFAULT_FILE_COUNT).ToList();
            saveData.files = saveData.files.Take(DEFAULT_FILE_COUNT).ToList();
        }
    }

    /// <inheritdoc/>
    public void SetData(SaveData saveData)
    {
        var steps = SetDataSteps(saveData, null, 0);
        while (steps.MoveNext())
        {
        }
    }

    internal IEnumerator SetDataSteps(SaveData saveData, Stopwatch frameTimer, int frameBudgetMs)
    {
        if (saveData == null) throw new ArgumentNullException(nameof(saveData));

        if (UnlockedCodes != null)
        {
            saveData.unlockedCodes ??= new();

            foreach (var code in UnlockedCodes)
            {
                if (ModInterface.Data.TryGetRuntimeDataId(GameDataType.Code, code, out var runtimeId))
                {
                    saveData.unlockedCodes.Add(runtimeId);
                }
            }
        }

        if (AdditionalFiles != null)
        {
            saveData.files ??= new();

            SaveUtility.MatchListLength(DEFAULT_FILE_COUNT, saveData.files);

            saveData.files.AddRange(AdditionalFiles);
        }

        ModFiles ??= new();

        if (saveData.files != null)
        {
            for (var i = 0; i < saveData.files.Count; i++)
            {
                ModInterface.SaveManager.ProcessLoaded(i, this, saveData.files[i]);
                if (frameTimer != null && frameTimer.ElapsedMilliseconds >= frameBudgetMs)
                {
                    frameTimer.Reset();
                    frameTimer.Start();
                    yield return null;
                }
            }
        }
    }
}
