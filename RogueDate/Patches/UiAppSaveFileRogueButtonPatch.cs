using Hp2BaseMod;
using Hp2BaseMod.Ui;
using RogueDate.Data;
using RogueDate.States;
using RogueDate.Systems;
using UnityEngine;

namespace RogueDate.Patches;

/// <summary>
/// Manages the per-profile Rogue Date launch button adjacent to the Continue button on each
/// unlocked save file card in the title Continue/Load app, and ensures normal Continue always
/// loads normal gameplay at the Hub while the adjacent Rogue Date button jumps straight into
/// the active run or starts a new run on that save file.
/// </summary>
internal static class UiAppSaveFileRogueButtonPatch
{
    private const string BUTTON_NAME = "RogueDate_ProfileButton";

    private static int _pendingSlotIndex = -1;
    private static bool _pendingStartNewRun;

    public static void Initialize()
    {
        ModInterface.Events.ResolveStatePayload += On_ResolveStatePayload;
    }

    public static void Shutdown()
    {
        ModInterface.Events.ResolveStatePayload -= On_ResolveStatePayload;
        _pendingSlotIndex = -1;
        _pendingStartNewRun = false;
    }

    private static void On_ResolveStatePayload(ModEvents.ResolveStatePayloadArgs args)
    {
        if (args == null) return;

        // Only intercept transitions originating from the Title screen!
        // Transitions inside an active session (e.g. The Holodeck -> GameStateRogueRound) must proceed untouched.
        if (ModInterface.GameState.CurrentState is not GameStateTitle)
        {
            return;
        }

        // Normal Continue clicked (not our Rogue Date profile button): never load into GameStateRogueRound.
        if (_pendingSlotIndex < 0)
        {
            if (args.Payload is GameStateRogueRound.Payload)
            {
                args.Payload = new GameStateHub.Payload();
            }
            return;
        }

        if (Game.Session == null || Game.Persistence == null) return;
        if (Game.Persistence.loadedFileIndex != _pendingSlotIndex) return;

        var startNew = _pendingStartNewRun;
        _pendingSlotIndex = -1;
        _pendingStartNewRun = false;

        var profile = RogueSaveManager.CurrentProfile;
        if (startNew)
        {
            // "NEW ROGUE" takes the player into The Holodeck with the New Run setup modal open.
            GameStateHolodeck.PendingOpenStartRunModal = true;
            args.Payload = new GameStateHolodeck.Payload();
            return;
        }

        if (profile.ActiveRun == null)
        {
            var catalog = RogueGirlCatalog.FromGameData();
            RogueRunManager.StartNewRun(profile, catalog);
        }

        args.Payload = new GameStateRogueRound.Payload();
    }

    public static void RefreshSlotButton(UiAppSaveFile slot)
    {
        if (slot == null) return;

        var isContinueScreen = HasParentComponent<UiCellphoneAppContinue>(slot.transform);
        var playerFile = slot.playerFile;
        var slotIndex = slot.saveFileIndex;
        if (slotIndex < 0 && playerFile != null && Game.Persistence?.playerData?.files != null)
        {
            slotIndex = Game.Persistence.playerData.files.IndexOf(playerFile);
        }

        if (!isContinueScreen
            || playerFile == null
            || !playerFile.started
            || slot.eraseMode
            || slot.confirmMode
            || slotIndex < 0)
        {
            SaveFileSlotButtonHelper.AttachOrUpdateSecondaryButton(slot, BUTTON_NAME, string.Empty, visible: false, onPressed: null);
            return;
        }

        var profile = RogueSaveManager.SaveData.GetOrCreateProfile(slotIndex);
        var isUnlocked = profile.IntroCutsceneSeen
            || profile.ActiveRun != null
            || Plugin.UnlockBeforePostGame.Value;

        if (!isUnlocked)
        {
            SaveFileSlotButtonHelper.AttachOrUpdateSecondaryButton(slot, BUTTON_NAME, string.Empty, visible: false, onPressed: null);
            return;
        }

        var hasActiveRun = profile.ActiveRun != null;
        var labelText = hasActiveRun ? "ROGUE" : "NEW ROGUE";
        SaveFileSlotButtonHelper.AttachOrUpdateSecondaryButton(
            slot,
            BUTTON_NAME,
            labelText,
            visible: true,
            () => LaunchFromProfile(slot, slotIndex, !hasActiveRun));
    }

    private static void LaunchFromProfile(UiAppSaveFile slot, int slotIndex, bool startNewRun)
    {
        var titleCanvas = UnityEngine.Object.FindObjectOfType<UiTitleCanvas>();
        if (titleCanvas == null || titleCanvas.canvasLocked) return;
        if (slot?.playerFile == null || !slot.playerFile.started) return;

        _pendingSlotIndex = slotIndex;
        _pendingStartNewRun = startNewRun;

        titleCanvas.LoadGame(slotIndex);
    }

    private static bool HasParentComponent<T>(Transform start) where T : Component
    {
        for (var cur = start; cur != null; cur = cur.parent)
        {
            if (cur.GetComponent<T>() != null) return true;
        }
        return false;
    }
}
