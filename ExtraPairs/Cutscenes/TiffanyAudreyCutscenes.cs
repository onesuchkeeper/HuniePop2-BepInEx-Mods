using System.Collections.Generic;
using HarmonyLib;
using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs.Cutscenes;

/// <summary>
/// Runtime cutscene hooks for Tiffany x Audrey (cutscene data itself is loaded from JSON).
/// </summary>
[HarmonyPatch]
internal static class TiffanyAudreyCutscenes
{
    /// <summary>
    /// Strips leading doll-move steps from Sim.Meeting for Tiffany x Audrey so the screen starts empty,
    /// allowing Tiffany to enter, speak, and then Audrey to enter.
    /// </summary>
    [HarmonyPatch(typeof(CutsceneManager), nameof(CutsceneManager.StartCutscene))]
    [HarmonyPrefix]
    private static void StartCutscene_Prefix(CutsceneManager __instance, ref CutsceneDefinition cutsceneDef)
    {
        if (__instance.isCutscenePlaying || cutsceneDef == null)
        {
            return;
        }

        var locationManager = Game.Session?.Location;
        if (locationManager == null || cutsceneDef != locationManager.cutsceneMeeting)
        {
            return;
        }

        var currentPair = locationManager.currentGirlPair;
        if (currentPair == null)
        {
            return;
        }

        var tiffanyAudreyRuntimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.GirlPair, Ids.Pairs.TiffanyAudrey);
        if (currentPair.id != tiffanyAudreyRuntimeId)
        {
            return;
        }

        // Ensure both dolls start offscreen before Sim.Meeting branches into TiffanyAudreyIntro.
        var canvas = Game.Session?.gameCanvas;
        if (canvas != null)
        {
            if (canvas.dollLeft != null)
            {
                canvas.dollLeft.slideLayer.anchoredPosition = canvas.dollLeft.GetPositionByType(DollPositionType.HIDDEN);
            }
            if (canvas.dollRight != null)
            {
                canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(DollPositionType.HIDDEN);
            }
        }

        var subCutsceneIndex = cutsceneDef.steps.FindIndex(s => s.stepType == CutsceneStepType.SUB_CUTSCENE);
        if (subCutsceneIndex <= 0)
        {
            return;
        }

        var filteredSteps = new List<CutsceneStepSubDefinition>(cutsceneDef.steps.Count);
        for (var i = 0; i < cutsceneDef.steps.Count; i++)
        {
            var step = cutsceneDef.steps[i];
            if (i < subCutsceneIndex && (step.stepType == CutsceneStepType.DOLL_MOVE || step.stepType == CutsceneStepType.NOTHING))
            {
                continue;
            }

            filteredSteps.Add(step);
        }

        var transient = ScriptableObject.CreateInstance<CutsceneDefinition>();
        transient.cleanUpType = cutsceneDef.cleanUpType;
        transient.steps = filteredSteps;
        cutsceneDef = transient;
    }
}
