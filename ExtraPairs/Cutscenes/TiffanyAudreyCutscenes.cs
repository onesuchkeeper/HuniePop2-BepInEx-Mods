using System.Collections.Generic;
using HarmonyLib;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;
using HpuGirls = HuniePopUltimate.Girls;

namespace ExtraPairs.Cutscenes;

/// <summary>
/// Registers the four relationship cutscenes for Tiffany x Audrey.
/// </summary>
[HarmonyPatch]
internal static class TiffanyAudreyCutscenes
{
    public static void RegisterDataMods(AssetLoader assets)
    {
        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(Ids.Cutscenes.TiffanyAudreyIntro, InsertStyle.replace)
        {
            CleanUpType = CutsceneCleanUpType.NONE,
            Steps = BuildIntroSteps(assets)
        });

        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(Ids.Cutscenes.TiffanyAudreyAttract, InsertStyle.replace)
        {
            CleanUpType = (CutsceneCleanUpType)(-1),
            Steps = BuildAttractSteps(assets)
        });

        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(Ids.Cutscenes.TiffanyAudreyPreSex, InsertStyle.replace)
        {
            CleanUpType = (CutsceneCleanUpType)(-1),
            Steps = BuildPreSexSteps(assets)
        });

        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(Ids.Cutscenes.TiffanyAudreyPostSex, InsertStyle.replace)
        {
            CleanUpType = (CutsceneCleanUpType)(-1),
            Steps = BuildPostSexSteps(assets)
        });
    }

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

    private static CutsceneStepInfo Say(RelativeId girlId, AssetLoader assets, string text, string audioName, GirlExpressionType expr, bool lockBox = false)
        => CutsceneStepUtility.MakeDialogLineInfo(assets.CreateDialogLine(text, audioName, expr), lockBox).TargetGirl(girlId);

    private static CutsceneDialogOptionInfo Option(string text, params IGameDefinitionInfo<CutsceneStepSubDefinition>[] steps)
        => new CutsceneDialogOptionInfo
        {
            DialogOptionText = text,
            Steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>(steps)
        };

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildIntroSteps(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        var a = HpuGirls.Audrey;

        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            // -Tiffany enters-
            CutsceneStepUtility.MakeDollMoveInfo(DollPositionType.OUTER, 0.7f, CutsceneStepProceedType.AUTOMATIC).TargetGirl(t),
            Say(t, assets, "Aw, sweet! Audrey, we're finally here!", "vo_ta_intro_tiffany_01", GirlExpressionType.EXCITED),

            // -Audrey enters-
            CutsceneStepUtility.MakeDollMoveInfo(DollPositionType.OUTER, 0.7f, CutsceneStepProceedType.AUTOMATIC).TargetGirl(a),
            Say(a, assets, "Holy. Shit. It is SO damn hot out.", "vo_ta_intro_audrey_01", GirlExpressionType.ANNOYED),
            Say(t, assets, "Come on, it’s not that bad. And I’m sure there’s AC at the hotel.", "vo_ta_intro_tiffany_02", GirlExpressionType.NEUTRAL),
            Say(t, assets, "Nikki’s flight got in first, so she’s probably checked us in already.", "vo_ta_intro_tiffany_03", GirlExpressionType.NEUTRAL),
            Say(a, assets, "Ugh, she’s probably holed up in there with the heat ON.", "vo_ta_intro_audrey_02", GirlExpressionType.ANNOYED),
            Say(a, assets, "Did you see that bitch brought like five hoodies with her? Five! I’m out here sweating my tits off and she– What the HELL are you doing here?", "vo_ta_intro_audrey_03", GirlExpressionType.ANNOYED, lockBox: true),

            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("Hey Tiffany, Audrey, long time no see!",
                    Say(a, assets, "Well, at least there’s one other person on this island who knows how to have a good time.", "vo_ta_intro_audrey_04a", GirlExpressionType.EXCITED)),
                Option("Tiffany! I like the new hat.",
                    Say(a, assets, "Hey asshole, I was talking to you!", "vo_ta_intro_audrey_04b", GirlExpressionType.ANNOYED)),
                Option("Tiffany, is this person bothering you? I can go get security",
                    Say(a, assets, "Hey, I’m not the one perving around an airport for no reason!", "vo_ta_intro_audrey_04c", GirlExpressionType.ANNOYED))
            }, shuffle: true),

            Say(a, assets, "And you know Tiffany how?", "vo_ta_intro_audrey_05", GirlExpressionType.INQUISITIVE),
            Say(t, assets, "Oh, we went on a couple dates a while back. It’s cool, Audrey, it was just a one time thing", "vo_ta_intro_tiffany_04", GirlExpressionType.SHY),

            // Silence focused on Audrey, expression becomes grumpier
            CutsceneStepUtility.MakeChangeExpressionInfo(GirlExpressionType.ANNOYED, 1f, CutsceneStepProceedType.INSTANT).TargetGirl(a),
            Say(a, assets, "…", "vo_ta_intro_audrey_06", GirlExpressionType.ANNOYED),

            Say(t, assets, "We’re here for the rave this weekend, but we should all totally hang out sometime since you’re here!", "vo_ta_intro_tiffany_05", GirlExpressionType.EXCITED, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("At that club near Love Lei? Count me in!",
                    Say(t, assets, "That’s the one! I hear the music is awesome!", "vo_ta_intro_tiffany_06a", GirlExpressionType.EXCITED)),
                Option("Yeah, and we should go to this sick grotto I found too!",
                    Say(t, assets, "Really? I didn’t see that on the website. That sounds so cool!", "vo_ta_intro_tiffany_06b", GirlExpressionType.EXCITED)),
                Option("Me, and two lovely ladies? Golf. We need to play golf.",
                    Say(t, assets, "Oh, they have golf here? Uh, sure!", "vo_ta_intro_tiffany_06c", GirlExpressionType.CONFUSED))
            }, shuffle: true),

            Say(t, assets, "Wouldn’t that be so much fun, Audrey?", "vo_ta_intro_tiffany_07", GirlExpressionType.EXCITED),
            Say(a, assets, "Um, yeah, fine…", "vo_ta_intro_audrey_07", GirlExpressionType.DISAPPOINTED)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildAttractSteps(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        var a = HpuGirls.Audrey;

        var yuriLine = assets.CreateDialogLine(
            "I mean, It’s not like he was dating us at the same time or anything.",
            "vo_ta_attract_audrey_03_m",
            GirlExpressionType.SARCASTIC);
        yuriLine.Yuri = true;
        yuriLine.YuriDialogText = "I mean, It’s not like she was dating us at the same time or anything.";
        yuriLine.YuriAudioClipInfo = assets.TryCreateAudioClipInfo("vo_ta_attract_audrey_03_f");

        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(a, assets, "Not bad. Now I remember how you managed to get in my pants the first time.", "vo_ta_attract_audrey_01", GirlExpressionType.SARCASTIC),
            Say(t, assets, "Wait, what!? You and Audrey were… you two had-", "vo_ta_attract_tiffany_01", GirlExpressionType.CONFUSED),
            Say(a, assets, "Ree-lax, it was a one time thing.", "vo_ta_attract_audrey_02", GirlExpressionType.SARCASTIC),
            CutsceneStepUtility.MakeDialogLineInfo(yuriLine).TargetGirl(a)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildPreSexSteps(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        var a = HpuGirls.Audrey;

        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(t, assets, "Audrey, you look like you’re still pretty hot over there.", "vo_ta_presex_tiffany_01", GirlExpressionType.HORNY),
            Say(a, assets, "Fuck, I’m… god, just…", "vo_ta_presex_audrey_01", GirlExpressionType.EXHAUSTED),
            Say(t, assets, "Soaked? I think I can help out with that…", "vo_ta_presex_tiffany_02", GirlExpressionType.HORNY)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildPostSexSteps(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        var a = HpuGirls.Audrey;

        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(t, assets, "Aw, Audrey! You’re so cute like that…", "vo_ta_postsex_tiffany_01", GirlExpressionType.EXCITED),
            Say(a, assets, "Are you gay?! G-get off me!", "vo_ta_postsex_audrey_01", GirlExpressionType.SHY),
            Say(t, assets, "What? Like you’re not?", "vo_ta_postsex_tiffany_02", GirlExpressionType.EXCITED),
            Say(a, assets, "Shut up!", "vo_ta_postsex_audrey_02", GirlExpressionType.ANNOYED)
        };
    }
}
