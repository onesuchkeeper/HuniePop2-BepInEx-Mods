using System.Runtime.CompilerServices;
using UnityEngine;

namespace Hp2BaseMod.Utility;

/// <summary>
/// Semantic helpers for playing HuniePop 2's built-in UI and cellphone sound effects.
/// </summary>
public static class UiAudioUtility
{
    /// <summary>
    /// Plays the standard phone button press sound effect.
    /// </summary>
    public static void PlayButtonPress()
    {
        if (!TryPlayNamedClip("sfx_phone_button_pressed", 0.55f))
        {
            PlayPhoneTab();
        }
    }

    /// <summary>
    /// Plays the phone app tab switch sound effect.
    /// </summary>
    public static void PlayPhoneTab()
    {
        if (!TryPlayNamedClip("sfx_phone_app_button_pressed", 0.55f))
        {
            PlayKlip(Game.Manager?.Ui?.sfxCellphoneNotification);
        }
    }

    /// <summary>
    /// Plays the cellphone open sound effect.
    /// </summary>
    public static void PlayPhoneOpen()
    {
        if (Game.Manager?.Ui?.sfxCellphoneOpen != null)
        {
            PlayKlip(Game.Manager.Ui.sfxCellphoneOpen);
            return;
        }

        TryPlayNamedClip("sfx_phone_open", 0.25f);
    }

    /// <summary>
    /// Plays the cellphone close sound effect.
    /// </summary>
    public static void PlayPhoneClose()
    {
        if (Game.Manager?.Ui?.sfxCellphoneClose != null)
        {
            PlayKlip(Game.Manager.Ui.sfxCellphoneClose);
            return;
        }

        TryPlayNamedClip("sfx_phone_close", 0.2f);
    }

    /// <summary>
    /// Plays the store purchase sound effect.
    /// </summary>
    public static void PlayPurchase()
    {
        if (!TryPlayNamedClip("sfx_phone_store_purchase", 0.65f))
        {
            PlayKlip(Game.Session?.Gift?.sfxResourceFlourish);
        }
    }

    /// <summary>
    /// Plays the rejection sound effect.
    /// </summary>
    public static void PlayReject()
    {
        if (Game.Manager?.Ui?.sfxReject != null)
        {
            PlayKlip(Game.Manager.Ui.sfxReject);
            return;
        }

        TryPlayNamedClip("sfx_reject", 0.64f);
    }

    /// <summary>
    /// Plays the blocked-action phone sound effect, falling back to <see cref="PlayReject"/>.
    /// </summary>
    public static void PlayBlocked()
    {
        if (!TryPlayNamedClip("sfx_phone_blocked", 0.6f))
        {
            PlayReject();
        }
    }

    /// <summary>
    /// Plays the finder location selection sound effect.
    /// </summary>
    public static void PlayLocationSelect()
    {
        var finder = Game.Session?.gameCanvas?.cellphone?.GetComponentInChildren<UiCellphoneAppFinder>(true);
        if (finder?.sfxLocationSelect != null)
        {
            PlayKlip(finder.sfxLocationSelect);
            return;
        }

        PlayBubbleSelect();
    }

    /// <summary>
    /// Plays the action bubble hover sound effect with randomized pitch.
    /// </summary>
    public static void PlayBubbleOver()
    {
        if (Game.Manager?.Audio == null) return;

        var win = Game.Session?.Location?.actionBubblesWindow as UiWindowActionBubbles;
        AudioLink link = null;
        if (win?.sfxBubbleOver != null)
        {
            link = Game.Manager.Audio.Play(AudioCategory.SOUND, win.sfxBubbleOver, null);
        }
        else
        {
            var clip = FindClip("sfx_action_bubble_over");
            if (clip != null)
            {
                link = Game.Manager.Audio.Play(AudioCategory.SOUND, clip, null, 0.55f);
            }
        }

        if (link?.audioSource != null)
        {
            ApplyRandomPitch(link);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ApplyRandomPitch(AudioLink link)
    {
        link.audioSource.pitch = UnityEngine.Random.Range(1f, 2f);
    }

    /// <summary>
    /// Plays the action bubble selection sound effect.
    /// </summary>
    public static void PlayBubbleSelect()
    {
        var win = Game.Session?.Location?.actionBubblesWindow as UiWindowActionBubbles;
        if (win?.sfxBubbleSelect != null)
        {
            PlayKlip(win.sfxBubbleSelect);
            return;
        }

        TryPlayNamedClip("sfx_action_bubble_select", 0.6f);
    }

    /// <summary>
    /// Plays the resource flourish sound effect.
    /// </summary>
    public static void PlayFlourish()
    {
        if (Game.Session?.Gift?.sfxResourceFlourish != null)
        {
            PlayKlip(Game.Session.Gift.sfxResourceFlourish);
            return;
        }

        TryPlayNamedClip("sfx_resource_flourish", 0.6f);
    }

    /// <summary>
    /// Plays the baggage unlock notification sound effect.
    /// </summary>
    public static void PlayBaggageUnlock()
    {
        if (TryPlayNamedClip("sfx_baggage_notification", 0.65f))
        {
            return;
        }

        if (Game.Session?.Talk?.sfxTalkReward != null)
        {
            PlayKlip(Game.Session.Talk.sfxTalkReward);
            return;
        }

        PlayKlip(Game.Manager?.Ui?.sfxCellphoneNotification);
    }

    private static void PlayKlip(AudioKlip klip)
    {
        if (klip != null && Game.Manager?.Audio != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, klip, null);
        }
    }

    private static bool TryPlayNamedClip(string clipName, float volume)
    {
        if (Game.Manager?.Audio == null) return false;

        var clip = FindClip(clipName);
        if (clip == null) return false;

        Game.Manager.Audio.Play(AudioCategory.SOUND, clip, null, volume);
        return true;
    }

    private static AudioClip FindClip(string clipName)
        => ModInterface.Assets.TryFindLoadedAsset<AudioClip>(clipName);
}
