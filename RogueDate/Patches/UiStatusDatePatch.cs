using System.Reflection;
using HarmonyLib;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.States;
using RogueDate.UI;

namespace RogueDate.Patches;

/// <summary>
/// Intercepts clicking status portraits on dates during a Rogue Date puzzle run
/// to open the Rogue Girl Inspector instead of the locked base-game cellphone app.
/// </summary>
[HarmonyPatch(typeof(UiStatusPortrait), "OnButtonPressed")]
internal static class UiStatusDatePatch
{
    private static readonly FieldInfo F_GIRL_DEFINITION =
        AccessTools.Field(typeof(UiStatusPortrait), "_girlDefinition");

    private static bool Prefix(UiStatusPortrait __instance)
    {
        if (!(ModInterface.GameState.CurrentState is PuzzleStateRogueBase))
        {
            return true;
        }

        if (!Game.Manager.CanPause())
        {
            return false;
        }

        var pauseDef = Game.Session?.gameCanvas?.cellphone?.pauseBehavior?.pauseDefinition;
        var girlDef = F_GIRL_DEFINITION?.GetValue(__instance) as GirlDefinition;
        if (girlDef != null && !girlDef.specialCharacter)
        {
            var girlId = girlDef.ModId();
            var run = RogueSaveManager.CurrentProfile?.ActiveRun;
            if (run != null && run.GetGirl(girlId) != null)
            {
                if (__instance.sfxPressed != null && pauseDef != null)
                {
                    Game.Manager.Audio.Play(AudioCategory.SOUND, __instance.sfxPressed, pauseDef);
                }
                RogueCellphoneDock.ShowStandaloneInspector(girlId);
                return false;
            }
        }

        if (__instance.sfxBlocked != null && pauseDef != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, __instance.sfxBlocked, pauseDef);
        }
        return false;
    }
}
