// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hp2BaseMod.Commands;

/// <summary>
/// Travels to a location, optionally bringing a specific girl pair and advancing daytime.
/// </summary>
public class TravelCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "travel";

    /// <inheritdoc/>
    public string Help => "Usage: /travel <location> [girlPair] [flipped] [daytimeDelta]. Departs to a location.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 1 || inputs.Length > 4)
        {
            result = "Expected 1 to 4 arguments: <location> [girlPair] [flipped] [daytimeDelta]";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        if (session.Location == null)
        {
            result = "Location manager is not active.";
            return false;
        }

        if (!CommandLookup.TryFindLocation(inputs[0], out var location, out result))
        {
            return false;
        }

        GirlPairDefinition pair = null;
        if (inputs.Length >= 2 && !string.Equals(inputs[1], "NONE", StringComparison.OrdinalIgnoreCase) && inputs[1] != "-")
        {
            if (!CommandLookup.TryFindGirlPair(inputs[1], out pair, out result))
            {
                return false;
            }
        }

        var flipped = false;
        if (inputs.Length >= 3 && !CommandLookup.TryParseBool(inputs[2], out flipped))
        {
            result = $"Invalid boolean '{inputs[2]}'.";
            return false;
        }

        if (inputs.Length == 4)
        {
            if (!int.TryParse(inputs[3], out var delta))
            {
                result = $"Invalid daytimeDelta '{inputs[3]}'.";
                return false;
            }

            if (CommandContext.TryGetPlayerFile(out var playerFile, out _))
            {
                playerFile.daytimeElapsed = Mathf.Max(0, playerFile.daytimeElapsed + delta);
            }
        }

        session.Location.Depart(location, pair, flipped);
        result = pair != null
            ? $"Traveling to '{location.locationName}' with pair '{CommandLookup.SafeObjectName(pair) ?? pair.id.ToString()}'."
            : $"Traveling to '{location.locationName}'.";
        return true;
    }
}

/// <summary>
/// Repopulates finder slots on the active player file.
/// </summary>
public class RestockFinderCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "restock_finder";

    /// <inheritdoc/>
    public string Help => "Usage: /restock_finder. Repopulates all finder location slots.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 0)
        {
            result = "Expected 0 arguments.";
            return false;
        }

        if (!CommandContext.TryGetPlayerFile(out var playerFile, out result))
        {
            return false;
        }

        playerFile.PopulateFinderSlots();
        CommandLookup.RefreshGameUi();
        result = "Finder slots repopulated.";
        return true;
    }
}

/// <summary>
/// Plays a cutscene by ID or asset name.
/// </summary>
public class PlayCutsceneCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "play_cutscene";

    /// <inheritdoc/>
    public string Help => "Usage: /play_cutscene <cutscene>. Starts a cutscene immediately (or queues it if traveling).";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 1)
        {
            result = "Expected 1 argument: <cutscene>";
            return false;
        }

        if (!CommandContext.TryGetSession(out var session, out result))
        {
            return false;
        }

        if (!CommandLookup.TryFindCutscene(inputs[0], out var cutscene, out result))
        {
            return false;
        }

        var cutsceneName = CommandLookup.SafeObjectName(cutscene) ?? cutscene.id.ToString();
        if (session.Location != null && session.Location.isLocked)
        {
            session.Location.arrivalCutscene = cutscene;
            result = $"Queued arrival cutscene '{cutsceneName}'.";
            return true;
        }

        if (session.Cutscenes == null)
        {
            result = "Cutscene manager is not active.";
            return false;
        }

        if (session.Cutscenes.isCutscenePlaying)
        {
            result = "Another cutscene is already playing.";
            return false;
        }

        session.Cutscenes.StartCutscene(cutscene);
        result = $"Started cutscene '{cutsceneName}'.";
        return true;
    }
}

/// <summary>
/// Makes an active doll speak custom dialog text in her speech bubble.
/// </summary>
public class SayCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "say";

    /// <inheritdoc/>
    public string Help => "Usage: /say <doll> <message...>. Displays a custom dialog line on an active doll.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2)
        {
            result = "Expected at least 2 arguments: <doll> <message...>";
            return false;
        }

        if (!CommandLookup.TryFindDoll(inputs[0], out var doll, out result))
        {
            return false;
        }

        if (doll.girlDefinition == null)
        {
            result = "Target doll has no girl loaded.";
            return false;
        }

        var message = string.Join(" ", inputs.Skip(1));
        var line = new DialogLine
        {
            dialogText = message,
            yuri = false
        };

        doll.ReadDialogLine(line, DialogLineFormat.ACTIVE);
        result = $"{doll.girlDefinition.girlName} says: \"{message}\"";
        return true;
    }
}

/// <summary>
/// Plays a <see cref="DialogTriggerDefinition"/> on an active doll.
/// </summary>
public class DialogTriggerCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "dialog_trigger";

    /// <inheritdoc/>
    public string Help => "Usage: /dialog_trigger <doll> <dialogTrigger> [lineIndex]. Triggers a dialog line on a doll.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 2 || inputs.Length > 3)
        {
            result = "Expected 2 or 3 arguments: <doll> <dialogTrigger> [lineIndex]";
            return false;
        }

        if (!CommandLookup.TryFindDoll(inputs[0], out var doll, out result))
        {
            return false;
        }

        if (doll.girlDefinition == null)
        {
            result = "Target doll has no girl loaded.";
            return false;
        }

        if (!CommandLookup.TryFindDialogTrigger(inputs[1], out var dialogTrigger, out result))
        {
            return false;
        }

        var lineIndex = -1;
        if (inputs.Length == 3 && !int.TryParse(inputs[2], out lineIndex))
        {
            result = $"Invalid lineIndex '{inputs[2]}'.";
            return false;
        }

        doll.ReadDialogTrigger(dialogTrigger, DialogLineFormat.ACTIVE, lineIndex);
        result = $"Triggered '{CommandLookup.SafeObjectName(dialogTrigger) ?? dialogTrigger.id.ToString()}' on {doll.girlDefinition.girlName}.";
        return true;
    }
}

/// <summary>
/// Displays a notification banner on an active doll's notification box.
/// </summary>
public class NotifyCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "notify";

    /// <inheritdoc/>
    public string Help => "Usage: /notify <doll> <durationSeconds> <message...>. Shows a notification box on a doll.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length < 3)
        {
            result = "Expected at least 3 arguments: <doll> <durationSeconds> <message...>";
            return false;
        }

        if (!CommandLookup.TryFindDoll(inputs[0], out var doll, out result))
        {
            return false;
        }

        if (doll.notificationBox == null)
        {
            result = "Target doll has no notification box.";
            return false;
        }

        if (!float.TryParse(inputs[1], out var duration) || duration <= 0f)
        {
            result = $"Invalid duration '{inputs[1]}'. Expected a positive number.";
            return false;
        }

        var message = string.Join(" ", inputs.Skip(2));
        doll.notificationBox.Show(message, duration, false);
        result = $"Displayed notification \"{message}\" for {duration:0.##}s.";
        return true;
    }
}

/// <summary>
/// Sets audio volume for music, sound, or voice channels.
/// </summary>
public class SetVolumeCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "set_volume";

    /// <inheritdoc/>
    public string Help => "Usage: /set_volume <music|sound|voice> <0..10>. Sets audio volume in player settings.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length != 2)
        {
            result = "Expected 2 arguments: <music|sound|voice> <0..10>";
            return false;
        }

        if (!CommandContext.TryGetPlayerData(out var playerData, out result))
        {
            return false;
        }

        if (!int.TryParse(inputs[1], out var volume))
        {
            result = $"Invalid volume '{inputs[1]}'.";
            return false;
        }

        var clamped = Mathf.Clamp(volume, 0, 10);
        switch (inputs[0].Trim().ToUpperInvariant())
        {
            case "MUSIC":
                playerData.musicVol = clamped;
                break;
            case "SOUND":
            case "SFX":
                playerData.soundVol = clamped;
                break;
            case "VOICE":
                playerData.voiceVol = clamped;
                break;
            default:
                result = $"Unknown audio channel '{inputs[0]}'. Use music, sound, or voice.";
                return false;
        }

        Game.Manager?.Audio?.Refresh();
        result = $"Set {inputs[0].ToLowerInvariant()} volume to {clamped}.";
        return true;
    }
}

/// <summary>
/// Displays an information popup dialog window.
/// </summary>
public class InfoPopupCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "info_popup";

    /// <inheritdoc/>
    public string Help => "Usage: /info_popup <message...>. Displays an information popup window.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length == 0)
        {
            result = "Expected a message to display.";
            return false;
        }

        var message = string.Join(" ", inputs);
        CommandContext.ShowInfoPopup(message, "INFORMATION");
        result = $"Displayed info popup: \"{message}\"";
        return true;
    }
}

/// <summary>
/// Displays a warning popup dialog window.
/// </summary>
public class WarningPopupCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "warning_popup";

    /// <inheritdoc/>
    public string Help => "Usage: /warning_popup <message...>. Displays a warning popup window.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length == 0)
        {
            result = "Expected a message to display.";
            return false;
        }

        var message = string.Join(" ", inputs);
        CommandContext.ShowWarningPopup(message, "WARNING");
        result = $"Displayed warning popup: \"{message}\"";
        return true;
    }
}

/// <summary>
/// Displays an error popup dialog window.
/// </summary>
public class ErrorPopupCommand : ICommand
{
    /// <inheritdoc/>
    public string Name => "error_popup";

    /// <inheritdoc/>
    public string Help => "Usage: /error_popup <message...>. Displays an error popup window.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs == null || inputs.Length == 0)
        {
            result = "Expected a message to display.";
            return false;
        }

        var message = string.Join(" ", inputs);
        CommandContext.ShowErrorPopup(message, "ERROR");
        result = $"Displayed error popup: \"{message}\"";
        return true;
    }
}

/// <summary>
/// Plays a random greeting voiceline from a random girl (or a specified girl).
/// Works even on the title screen without an active game session or doll.
/// </summary>
public class PlayGreetingCommand : ICommand
{
    private static readonly RelativeId[] GREETING_TRIGGER_IDS =
    {
        DialogTriggerId.GreetingMorning,
        DialogTriggerId.GreetingAfternoon,
        DialogTriggerId.GreetingEvening,
        DialogTriggerId.GreetingNight,
        DialogTriggerId.DateGreeting,
        DialogTriggerId.HubGreeting,
    };

    /// <inheritdoc/>
    public string Name => "play_greeting";

    /// <inheritdoc/>
    public string Help => "Usage: /play_greeting [girl]. Plays a random greeting voiceline from a random girl.";

    /// <inheritdoc/>
    public bool Invoke(string[] inputs, out string result)
    {
        if (inputs != null && inputs.Length > 1)
        {
            result = "Expected 0 or 1 arguments: [girl]";
            return false;
        }

        if (!CommandContext.TryGetGameData(out var gameData, out result))
        {
            return false;
        }

        var candidates = new List<(RelativeId Id, GirlDefinition Girl)>();
        if (inputs != null && inputs.Length == 1)
        {
            if (!CommandLookup.TryFindGirl(inputs[0], out var targetGirl, out result))
            {
                return false;
            }

            if (ModInterface.Data.TryGetDataId(GameDataType.Girl, targetGirl.id, out var targetId))
            {
                candidates.Add((targetId, targetGirl));
            }
            else
            {
                candidates.Add((new RelativeId(-1, targetGirl.id), targetGirl));
            }
        }
        else
        {
            foreach (var girlId in ModInterface.Data.GetIds(GameDataType.Girl))
            {
                var girl = gameData.GetGirl(girlId);
                if (girl != null)
                {
                    candidates.Add((girlId, girl));
                }
            }
        }

        var greetingTriggers = new List<DialogTriggerDefinition>(GREETING_TRIGGER_IDS.Length);
        for (var i = 0; i < GREETING_TRIGGER_IDS.Length; i++)
        {
            if (ModInterface.Data.TryGetRuntimeDataId(GameDataType.DialogTrigger, GREETING_TRIGGER_IDS[i], out var triggerRuntimeId)
                && gameData.GetDefinition(GameDataType.DialogTrigger, triggerRuntimeId) is DialogTriggerDefinition trigger
                && trigger.dialogLineSets != null)
            {
                greetingTriggers.Add(trigger);
            }
        }

        var isFemale = CommandContext.TryGetPlayerFile(out var playerFile, out _)
            && playerFile.settingGender == SettingGender.FEMALE;

        var eligible = new List<(GirlDefinition Girl, List<AudioClip> Clips)>();
        for (var i = 0; i < candidates.Count; i++)
        {
            var (girlId, girl) = candidates[i];
            if (!ExpandedGirlDefinition.DialogTriggerIndexes.TryGetIndex(girlId, out var slotIndex))
            {
                slotIndex = (int)girl.dialogTriggerTab;
            }

            if (slotIndex <= 0)
            {
                continue;
            }

            var clips = new List<AudioClip>();
            for (var t = 0; t < greetingTriggers.Count; t++)
            {
                var lineSets = greetingTriggers[t].dialogLineSets;
                if (slotIndex >= lineSets.Count)
                {
                    continue;
                }

                var lines = lineSets[slotIndex]?.dialogLines;
                if (lines == null)
                {
                    continue;
                }

                for (var l = 0; l < lines.Count; l++)
                {
                    var line = lines[l];
                    if (line == null)
                    {
                        continue;
                    }

                    var clip = (line.yuri && isFemale && line.yuriAudioClip != null)
                        ? line.yuriAudioClip
                        : (line.audioClip ?? line.yuriAudioClip);

                    if (clip != null && !clips.Contains(clip))
                    {
                        clips.Add(clip);
                    }
                }
            }

            if (clips.Count > 0)
            {
                eligible.Add((girl, clips));
            }
        }

        if (eligible.Count == 0)
        {
            result = "No greeting voicelines are available.";
            return false;
        }

        var chosen = eligible[CommandContext.NextRandomInt(eligible.Count)];
        var chosenClip = chosen.Clips[CommandContext.NextRandomInt(chosen.Clips.Count)];
        var volume = chosen.Girl.voiceVolume > 0f ? chosen.Girl.voiceVolume : 1f;

        if (!CommandContext.TryPlayVoice(chosenClip, volume, out result))
        {
            return false;
        }

        result = $"Played greeting voiceline for {chosen.Girl.girlName}.";
        return true;
    }
}
