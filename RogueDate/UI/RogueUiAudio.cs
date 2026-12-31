using Hp2BaseMod.Utility;

namespace RogueDate.UI;

/// <summary>
/// Rogue Date audio facade delegating to <see cref="UiAudioUtility"/>.
/// </summary>
internal static class RogueUiAudio
{
    public static void PlayButtonPress() => UiAudioUtility.PlayButtonPress();
    public static void PlayPhoneTab() => UiAudioUtility.PlayPhoneTab();
    public static void PlayPhoneOpen() => UiAudioUtility.PlayPhoneOpen();
    public static void PlayPhoneClose() => UiAudioUtility.PlayPhoneClose();
    public static void PlayPurchase() => UiAudioUtility.PlayPurchase();
    public static void PlayReject() => UiAudioUtility.PlayReject();
    public static void PlayBlocked() => UiAudioUtility.PlayBlocked();
    public static void PlayLocationSelect() => UiAudioUtility.PlayLocationSelect();
    public static void PlayBubbleOver() => UiAudioUtility.PlayBubbleOver();
    public static void PlayBubbleSelect() => UiAudioUtility.PlayBubbleSelect();
    public static void PlayFlourish() => UiAudioUtility.PlayFlourish();
    public static void PlayBaggageUnlock() => UiAudioUtility.PlayBaggageUnlock();
}
