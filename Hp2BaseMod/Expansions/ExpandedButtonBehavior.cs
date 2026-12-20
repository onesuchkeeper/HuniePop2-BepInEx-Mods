using System.Collections.Generic;
using HarmonyLib;
using UnityEngine.UI;

namespace Hp2BaseMod;

/// <summary>
/// Expansion wrapper for <see cref="ButtonBehavior"/> exposing transition state and lifecycle cleanup.
/// </summary>
[Expansion(typeof(ButtonBehavior))]
public partial class ExpandedButtonBehavior
{
    internal List<ButtonStateTransition> OverTransitionsInternal => _overTransitions;

    internal Image ImageInternal
    {
        get => _image;
        set => _image = value;
    }

    [HarmonyPatch(typeof(ButtonBehavior))]
    private static class Patch
    {
        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(ButtonBehavior __instance) => Destroy(__instance);
    }
}
