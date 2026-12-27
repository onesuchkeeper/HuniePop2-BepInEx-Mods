// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using UnityEngine;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Provides access to active game and persistence singletons for commands,
/// with internal testing hooks so commands can be unit-tested without Unity runtime initialization.
/// </summary>
internal static class CommandContext
{
    private static readonly System.Random RANDOM = new System.Random();

    internal static Func<PlayerFile> PlayerFileProvider { get; set; }
    internal static Func<PlayerData> PlayerDataProvider { get; set; }
    internal static Func<GameSession> SessionProvider { get; set; }
    internal static Func<PlatformManager> PlatformProvider { get; set; }
    internal static Action SaveGameAction { get; set; }
    internal static Action<string, string> InfoPopupAction { get; set; }
    internal static Action<string, string> WarningPopupAction { get; set; }
    internal static Action<string, string> ErrorPopupAction { get; set; }
    internal static Action<AudioClip, float> PlayVoiceAction { get; set; }
    internal static Func<int, int> RandomIntProvider { get; set; }

    internal static void ResetForTesting()
    {
        PlayerFileProvider = null;
        PlayerDataProvider = null;
        SessionProvider = null;
        PlatformProvider = null;
        SaveGameAction = null;
        InfoPopupAction = null;
        WarningPopupAction = null;
        ErrorPopupAction = null;
        PlayVoiceAction = null;
        RandomIntProvider = null;
    }

    internal static bool TryGetPlayerFile(out PlayerFile playerFile, out string error)
    {
        playerFile = PlayerFileProvider != null
            ? PlayerFileProvider()
            : Game.Persistence?.playerFile;

        if (playerFile == null)
        {
            error = "No active player save file is loaded.";
            return false;
        }

        error = null;
        return true;
    }

    internal static bool TryGetPlayerData(out PlayerData playerData, out string error)
    {
        playerData = PlayerDataProvider != null
            ? PlayerDataProvider()
            : Game.Persistence?.playerData;

        if (playerData == null)
        {
            error = "Player data is not initialized.";
            return false;
        }

        error = null;
        return true;
    }

    internal static bool TryGetSession(out GameSession session, out string error)
    {
        session = SessionProvider != null
            ? SessionProvider()
            : Game.Session;

        if (session == null)
        {
            error = "No active game session is running.";
            return false;
        }

        error = null;
        return true;
    }

    internal static bool TryGetGameData(out GameDefinitionProvider gameData, out string error)
    {
        gameData = ModInterface.GameData;
        if (gameData == null)
        {
            error = "Game data is not loaded yet (available after PostDataMods).";
            return false;
        }

        error = null;
        return true;
    }

    internal static PlatformManager GetPlatform()
    {
        return PlatformProvider != null
            ? PlatformProvider()
            : Game.Manager?.Platform;
    }

    internal static void SaveGame()
    {
        if (SaveGameAction != null)
        {
            SaveGameAction();
            return;
        }

        Game.Persistence.Apply(true);
        Game.Persistence.SaveGame();
    }

    internal static void ShowInfoPopup(string message, string title = "INFORMATION")
    {
        if (InfoPopupAction != null)
        {
            InfoPopupAction(message, title);
            return;
        }

        InfoPopup.Show(message, title);
    }

    internal static void ShowWarningPopup(string message, string title = "WARNING")
    {
        if (WarningPopupAction != null)
        {
            WarningPopupAction(message, title);
            return;
        }

        WarningPopup.Show(message, title);
    }

    internal static void ShowErrorPopup(string message, string title = "ERROR")
    {
        if (ErrorPopupAction != null)
        {
            ErrorPopupAction(message, title);
            return;
        }

        ErrorPopup.Show(message, title);
    }

    internal static bool TryPlayVoice(AudioClip clip, float volume, out string error)
    {
        if (clip == null)
        {
            error = "Audio clip is null.";
            return false;
        }

        if (PlayVoiceAction != null)
        {
            PlayVoiceAction(clip, volume);
            error = null;
            return true;
        }

        var audioManager = Game.Manager?.Audio;
        if (audioManager == null)
        {
            error = "Audio manager is not initialized.";
            return false;
        }

        audioManager.Play(AudioCategory.VOICE, clip, null, volume);
        error = null;
        return true;
    }

    internal static int NextRandomInt(int maxExclusive)
    {
        if (maxExclusive <= 1)
        {
            return 0;
        }

        return RandomIntProvider != null
            ? RandomIntProvider(maxExclusive)
            : RANDOM.Next(maxExclusive);
    }
}
