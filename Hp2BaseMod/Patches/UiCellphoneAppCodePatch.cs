// Hp2BaseMod 2025, By OneSuchKeeper

using System.Reflection;
using HarmonyLib;
using UnityEngine.UI;

namespace Hp2BaseMod;

[HarmonyPatch(typeof(UiCellphoneAppCode))]
public static class UiCellphoneAppCodePatch
{
    private static readonly MethodInfo m_showCodeResult = AccessTools.Method(typeof(UiCellphoneAppCode), "ShowCodeResult");
    private static readonly FieldInfo f_currentFieldText = AccessTools.Field(typeof(UiCellphoneAppCode), "_currentFieldText");
    private static readonly FieldInfo f_inputField = AccessTools.Field(typeof(UiCellphoneAppCode), "inputField");

    /// <summary>
    /// Handles codes starting with '/' as commands. See <see cref="ICommand"/>
    /// </summary>
    [HarmonyPatch("OnSubmitButtonPressed")]
    [HarmonyPrefix]
    public static bool OnSubmitButtonPressed_Prefix(UiCellphoneAppCode __instance, out string __state)
    {
        if (!(f_inputField.GetValue(__instance) is InputField inputField))
        {
            __state = null;
            return true;
        }

        var input = inputField.text?.Trim();

        if (input != null && input.StartsWith("/"))
        {
            inputField.text = "";
            f_currentFieldText.SetValue(__instance, "");
            inputField.Select();
            __instance.Refresh();

            ModInterface.Log.Message($"Submitted code: \"{input}\" handled as command input");

            var success = ModInterface.TryExecuteCommandLine(input, out var result);

            ModInterface.Log.Message($"Command {(success ? "succeeded" : "failed")}: {result}");

            m_showCodeResult.Invoke(__instance, [result, !success]);

            __state = null;
            return false;
        }

        __state = input?.ToUpperInvariant();
        return true;
    }

    [HarmonyPatch("OnSubmitButtonPressed")]
    [HarmonyPostfix]
    public static void Postfix(UiCellphoneAppCode __instance, string __state)
    {
        if (__state == null)
        {
            return;
        }

        Game.Manager.Settings.unlockCodes.TryGetValue(StringUtils.MD5(__state), out var codeDefinition);

        ModInterface.Events.NotifyPostCodeSubmitted(codeDefinition);
    }
}
