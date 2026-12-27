using HarmonyLib;

namespace Hp2BaseMod;

/// <summary>
/// Polymorphic handler for custom <see cref="UiActionBubble"/> behaviors, replacing closed
/// <see cref="ActionBubbleType"/> enum dispatch.
/// </summary>
public interface IActionBubbleHandler
{
    /// <summary>
    /// Called when the pointer enters the action bubble. Return <see langword="false"/> to suppress vanilla handling.
    /// </summary>
    bool OnEnter(UiWindowActionBubbles window, UiActionBubble actionBubble);

    /// <summary>
    /// Called when the pointer exits the action bubble.
    /// </summary>
    void OnExit(UiWindowActionBubbles window, UiActionBubble actionBubble);

    /// <summary>
    /// Called when the action bubble is pressed. Return <see langword="false"/> to suppress vanilla handling.
    /// </summary>
    bool OnPressed(UiWindowActionBubbles window, UiActionBubble actionBubble);
}

/// <summary>
/// Expansion for <see cref="UiActionBubble"/> allowing mods to bind a custom <see cref="IActionBubbleHandler"/>.
/// </summary>
[Expansion(typeof(UiActionBubble))]
public partial class ExpandedUiActionBubble
{
    [HarmonyPatch(typeof(UiActionBubble))]
    private static class Patch
    {
        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy(UiActionBubble __instance)
            => ExpandedUiActionBubble.Destroy(__instance);
    }

    /// <summary>
    /// Optional custom handler governing enter, exit, and press behavior for this bubble.
    /// </summary>
    public IActionBubbleHandler Handler { get; set; }
}
