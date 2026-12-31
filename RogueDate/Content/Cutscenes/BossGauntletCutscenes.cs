using System;
using System.Collections.Generic;
using System.Reflection;
using DG.Tweening;
using HarmonyLib;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.ModGameData;
using Hp2BaseMod.Utility;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.States;
using UnityEngine;

namespace RogueDate.Content.Cutscenes;

/// <summary>
/// Builds and registers Boss Gauntlet cutscenes by adapting HuniePop 2's live base-game
/// boss and bonus-round <see cref="CutsceneDefinition"/> assets (<c>Date.IntroNymphojinnRepeat</c>,
/// <c>cutsceneSuccessBoss</c>, <c>cutsceneNewroundBoss</c>, <c>cutsceneNewroundBossBonus</c>,
/// <c>cutsceneSuccessBossBonus</c>/<c>cutsceneSuccessBonus</c>, and <c>cutsceneFailure</c>).
/// Preserves native banner text (<c>BannerTextBonusRound</c>, <c>BannerTextRoundClear</c>,
/// <c>BannerTextSuccess</c>, <c>BannerTextFailure</c>), sub-cutscenes, SFX, screen shakes,
/// and photo reveals while keeping the vanilla header hidden, avoiding story-save mutations,
/// and flickering holographic Nymphojinn in and out.
/// </summary>
internal static class BossGauntletCutscenes
{
    private static readonly FieldInfo F_BANNER_TEXT = AccessTools.Field(typeof(CutsceneManager), "_bannerText");
    private static readonly MethodInfo M_MEMBERWISE_CLONE = AccessTools.Method(typeof(object), "MemberwiseClone");

    internal static bool PendingCloseGridOnRoundSuccess { get; set; }
    internal static bool PendingClosePhoneOnRoundSuccess { get; set; }

    public static void Register()
    {
        RegisterCutscene(Ids.Cutscenes.RogueBossIntro, "RogueDate_BossIntro", RunIntroFallback);
        RegisterCutscene(Ids.Cutscenes.RogueBossSuccess, "RogueDate_BossSuccess", RunRoundSuccessFallback);
        RegisterCutscene(Ids.Cutscenes.RogueBossNewRound, "RogueDate_BossNewRound", RunNewRoundFallback);
        RegisterCutscene(Ids.Cutscenes.RogueBossBonusNewRound, "RogueDate_BossBonusNewRound", RunBonusNewRoundFallback);
        RegisterCutscene(Ids.Cutscenes.RogueBossBonusSuccess, "RogueDate_BossBonusSuccess", RunBonusSuccessFallback);
        RegisterCutscene(Ids.Cutscenes.RogueBossFailure, "RogueDate_BossFailure", RunFailureFallback);
        RegisterCutscene(Ids.Cutscenes.RogueSilentSkip, "RogueDate_SilentSkip", RunSilentSkipSequence);
    }

    public static CutsceneDefinition BuildIntroCutscene()
    {
        var source = FindIntroSource();
        if (source == null || source.steps == null || source.steps.Count == 0)
        {
            return ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossIntro);
        }

        var skipDialog = RogueSaveManager.SaveData.SkipCutscenes;
        var outDef = ScriptableObject.CreateInstance<CutsceneDefinition>();
        outDef.name = "RogueDate_AdaptedBossIntro";
        outDef.cleanUpType = CutsceneCleanUpType.NONE;
        outDef.steps = new List<CutsceneStepSubDefinition>();

        if (skipDialog)
        {
            outDef.steps.Add(new FunctionalCutsceneStep(done =>
            {
                var canvas = Game.Session?.gameCanvas;
                DetachAndUnloadDolls(canvas);
                Game.Session?.Location?.ResetDolls(false);
                PrepareDollsHiddenOrZero(canvas, DollPositionType.OUTER);
                RevealDollsSmart(canvas, DollPositionType.OUTER, 0.55f, Ease.OutCubic, done);
            }));
            return outDef;
        }

        outDef.steps.Add(new FunctionalCutsceneStep(done =>
        {
            DetachAndUnloadDolls(Game.Session?.gameCanvas);
            done?.Invoke();
        }));

        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        var revealed = false;
        var dismissed = false;
        var loadedRegularPair = false;

        AdaptStepList(
            source.steps,
            outDef.steps,
            skipDialog: false,
            isBonusContext: false,
            isBossIntro: true,
            bossPair: bossPair,
            hasShowWindow: out _,
            hasBannerText: out _,
            revealedBoss: ref revealed,
            dismissedBoss: ref dismissed,
            loadedRegularPair: ref loadedRegularPair);

        if (!loadedRegularPair)
        {
            if (!dismissed)
            {
                outDef.steps.Add(new FunctionalCutsceneStep(done =>
                    DismissBossDolls(Game.Session?.gameCanvas, unloadAfter: true, done)));
            }
            outDef.steps.Add(new FunctionalCutsceneStep(done =>
            {
                var canvas = Game.Session?.gameCanvas;
                Game.Session?.Location?.ResetDolls(false);
                PrepareDollsHiddenOrZero(canvas, DollPositionType.OUTER);
                done?.Invoke();
            }));
        }

        AppendBannerCleanupStep(outDef.steps);
        return outDef;
    }

    public static CutsceneDefinition BuildRoundSuccessCutscene(bool closeGrid = false, bool closePhone = false)
    {
        var source = Game.Session?.Puzzle?.cutsceneSuccessBoss;
        if (source == null || source.steps == null || source.steps.Count == 0)
        {
            PendingCloseGridOnRoundSuccess = closeGrid;
            PendingClosePhoneOnRoundSuccess = closePhone;
            return ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossSuccess);
        }

        PendingCloseGridOnRoundSuccess = false;
        PendingClosePhoneOnRoundSuccess = false;
        var skipDialog = RogueSaveManager.SaveData.SkipCutscenes;
        var outDef = ScriptableObject.CreateInstance<CutsceneDefinition>();
        outDef.name = "RogueDate_AdaptedBossSuccess";
        outDef.cleanUpType = CutsceneCleanUpType.NONE;
        outDef.steps = new List<CutsceneStepSubDefinition>();

        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        var revealed = false;
        var dismissed = false;
        var loadedRegular = false;

        AdaptStepList(
            source.steps,
            outDef.steps,
            skipDialog: skipDialog,
            isBonusContext: false,
            isBossIntro: false,
            bossPair: bossPair,
            hasShowWindow: out _,
            hasBannerText: out var hasBanner,
            revealedBoss: ref revealed,
            dismissedBoss: ref dismissed,
            loadedRegularPair: ref loadedRegular,
            keepGridOpen: !closeGrid);

        if (!hasBanner)
        {
            PrependBannerStep(outDef.steps, "BannerTextRoundClear");
        }

        if (closeGrid)
        {
            outDef.steps.Add(new FunctionalCutsceneStep(done =>
            {
                if (IsGridOrPhoneOpen(closePhone))
                {
                    FadePuzzleGrid(show: false, isBonusRound: false, 0.38f, done, hidePhone: closePhone);
                }
                else
                {
                    done?.Invoke();
                }
            }));
        }

        AppendBannerCleanupStep(outDef.steps);
        return outDef;
    }

    public static CutsceneDefinition BuildNewRoundCutscene()
    {
        var source = Game.Session?.Puzzle?.cutsceneNewroundBoss;
        if (source == null || source.steps == null || source.steps.Count == 0)
        {
            return ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossNewRound);
        }

        var skipDialog = RogueSaveManager.SaveData.SkipCutscenes;
        var outDef = ScriptableObject.CreateInstance<CutsceneDefinition>();
        outDef.name = "RogueDate_AdaptedBossNewRound";
        outDef.cleanUpType = CutsceneCleanUpType.NONE;
        outDef.steps = new List<CutsceneStepSubDefinition>();

        outDef.steps.Add(new FunctionalCutsceneStep(done =>
        {
            PuzzleStateRogueBoss.ActiveBossInstance?.RefreshPhoneAndHudForNewRound();
            if (RogueSaveManager.SaveData.HologramAllGirls)
            {
                PrepareDollsHiddenOrZero(Game.Session?.gameCanvas, DollPositionType.OUTER);
            }
            done?.Invoke();
        }));

        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        var revealed = false;
        var dismissed = false;
        var loadedRegular = false;

        AdaptStepList(
            source.steps,
            outDef.steps,
            skipDialog: skipDialog,
            isBonusContext: false,
            isBossIntro: false,
            bossPair: bossPair,
            hasShowWindow: out _,
            hasBannerText: out _,
            revealedBoss: ref revealed,
            dismissedBoss: ref dismissed,
            loadedRegularPair: ref loadedRegular);

        outDef.steps.Add(new FunctionalCutsceneStep(done =>
        {
            var canvas = Game.Session?.gameCanvas;
            var grid = Game.Session?.Puzzle?.puzzleGrid;
            var needsDollReveal = NeedsDollReveal(canvas?.dollLeft) || NeedsDollReveal(canvas?.dollRight);
            var needsPhoneShow = canvas?.cellphone?.rectTransform != null
                && canvas.cellphone.rectTransform.anchoredPosition.y < canvas.cellphone.yValues.y - 5f;
            var needsGridShow = needsPhoneShow || (grid != null && (
                !grid.gameObject.activeSelf
                || grid.canvasGroup == null
                || grid.canvasGroup.alpha < 0.99f
                || grid.rectTransform.localScale.x < 0.99f));

            void ShowGridIfNeeded()
            {
                if (needsGridShow)
                {
                    FadePuzzleGrid(show: true, isBonusRound: false, 0.40f, done);
                }
                else
                {
                    done?.Invoke();
                }
            }

            if (needsDollReveal)
            {
                RevealDollsSmart(canvas, DollPositionType.OUTER, 0.45f, Ease.OutCubic, ShowGridIfNeeded);
            }
            else
            {
                ShowGridIfNeeded();
            }
        }));

        AppendBannerCleanupStep(outDef.steps);
        return outDef;
    }

    private static bool NeedsDollReveal(UiDoll doll)
    {
        if (doll?.slideLayer == null || doll.girlDefinition == null) return false;
        var holo = HologramDollController.GetActive(doll);
        if (holo != null && holo.Power <= 0.001f) return true;
        var hiddenX = doll.GetPositionByType(DollPositionType.HIDDEN).x;
        return Mathf.Abs(doll.slideLayer.anchoredPosition.x - hiddenX) < 120f;
    }

    public static CutsceneDefinition BuildBonusNewRoundCutscene()
    {
        var source = Game.Session?.Puzzle?.cutsceneNewroundBossBonus;
        if (source == null || source.steps == null || source.steps.Count == 0)
        {
            return ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossBonusNewRound);
        }

        var skipDialog = RogueSaveManager.SaveData.SkipCutscenes;
        var outDef = ScriptableObject.CreateInstance<CutsceneDefinition>();
        outDef.name = "RogueDate_AdaptedBossBonusNewRound";
        outDef.cleanUpType = CutsceneCleanUpType.NONE;
        outDef.steps = new List<CutsceneStepSubDefinition>();

        outDef.steps.Add(new FunctionalCutsceneStep(done =>
        {
            var canvas = Game.Session?.gameCanvas;
            var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
            PuzzleStateRogueBoss.ActiveBossInstance?.RefreshPhoneAndHudForNewRound();
            if (canvas?.dollLeft != null && canvas.dollRight != null && bossPair?.girlDefinitionOne != null && bossPair.girlDefinitionTwo != null)
            {
                if (canvas.dollLeft.girlDefinition != bossPair.girlDefinitionOne || canvas.dollRight.girlDefinition != bossPair.girlDefinitionTwo)
                {
                    Game.Session?.Location?.ResetDolls(false);
                }
                PrepareBossHologramsForFlicker(canvas.dollLeft, canvas.dollRight);
            }
            done?.Invoke();
        }));

        var bossPairDef = Game.Session?.Puzzle?.bossGirlPairDefinition;
        var revealed = false;
        var dismissed = false;
        var loadedRegular = false;

        AdaptStepList(
            source.steps,
            outDef.steps,
            skipDialog: skipDialog,
            isBonusContext: true,
            isBossIntro: false,
            bossPair: bossPairDef,
            hasShowWindow: out _,
            hasBannerText: out var hasBanner,
            revealedBoss: ref revealed,
            dismissedBoss: ref dismissed,
            loadedRegularPair: ref loadedRegular);

        if (!hasBanner)
        {
            // Insert right after our initial setup step so "BONUS ROUND!" stamps in visibly
            PrependBannerStep(outDef.steps, "BannerTextBonusRound", insertIndex: 1);
        }

        if (!revealed)
        {
            var insertAt = Math.Min(outDef.steps.Count, hasBanner ? 2 : 3);
            outDef.steps.Insert(insertAt, new FunctionalCutsceneStep(done =>
            {
                var canvas = Game.Session?.gameCanvas;
                if (canvas?.dollLeft != null && canvas.dollRight != null)
                {
                    var ready = PrepareBossHologramsForFlicker(canvas.dollLeft, canvas.dollRight);
                    RevealBossDolls(canvas, ready, done);
                }
                else
                {
                    done?.Invoke();
                }
            }));
        }

        // Ensure grid is visible with dateGifts hidden for the bonus round
        outDef.steps.Add(new FunctionalCutsceneStep(done =>
        {
            var grid = Game.Session?.Puzzle?.puzzleGrid;
            if (grid != null && (grid.canvasGroup == null || grid.canvasGroup.alpha < 0.99f))
            {
                FadePuzzleGrid(show: true, isBonusRound: true, 0.35f, done);
            }
            else
            {
                if (grid?.dateGiftsContainer?.canvasGroup != null)
                {
                    grid.dateGiftsContainer.canvasGroup.alpha = 0f;
                }
                done?.Invoke();
            }
        }));

        AppendBannerCleanupStep(outDef.steps);
        return outDef;
    }

    public static CutsceneDefinition BuildBonusSuccessCutscene()
    {
        var puzzle = Game.Session?.Puzzle;
        var source = puzzle?.cutsceneSuccessBossBonus ?? puzzle?.cutsceneSuccessBonus;
        if (source == null || source.steps == null || source.steps.Count == 0)
        {
            return ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossBonusSuccess);
        }

        var skipDialog = RogueSaveManager.SaveData.SkipCutscenes;
        var outDef = ScriptableObject.CreateInstance<CutsceneDefinition>();
        outDef.name = "RogueDate_AdaptedBossBonusSuccess";
        outDef.cleanUpType = CutsceneCleanUpType.NONE;
        outDef.steps = new List<CutsceneStepSubDefinition>();

        var bossPair = puzzle?.bossGirlPairDefinition;
        var revealed = true;
        var dismissed = false;
        var loadedRegular = false;

        AdaptStepList(
            source.steps,
            outDef.steps,
            skipDialog: skipDialog,
            isBonusContext: true,
            isBossIntro: false,
            bossPair: bossPair,
            hasShowWindow: out var hasShowWindow,
            hasBannerText: out var hasBanner,
            revealedBoss: ref revealed,
            dismissedBoss: ref dismissed,
            loadedRegularPair: ref loadedRegular,
            keepGridOpen: true);

        if (!hasBanner)
        {
            PrependBannerStep(outDef.steps, "BannerTextSuccess");
        }

        if (!hasShowWindow)
        {
            outDef.steps.Add(new FunctionalCutsceneStep(done => ShowBossPhotosWindow(done)));
        }

        if (!dismissed)
        {
            outDef.steps.Add(new FunctionalCutsceneStep(done =>
                DismissBossDolls(Game.Session?.gameCanvas, unloadAfter: true, done)));
        }

        AppendBannerCleanupStep(outDef.steps);
        return outDef;
    }

    public static CutsceneDefinition BuildFailureCutscene()
    {
        var source = Game.Session?.Puzzle?.cutsceneFailure;
        if (source == null || source.steps == null || source.steps.Count == 0)
        {
            return ModInterface.GameData.GetCutscene(Ids.Cutscenes.RogueBossFailure);
        }

        var isBonus = Game.Session?.Puzzle?.puzzleStatus?.bonusRound == true;
        var skipDialog = RogueSaveManager.SaveData.SkipCutscenes;
        var outDef = ScriptableObject.CreateInstance<CutsceneDefinition>();
        outDef.name = "RogueDate_AdaptedBossFailure";
        outDef.cleanUpType = CutsceneCleanUpType.NONE;
        outDef.steps = new List<CutsceneStepSubDefinition>();

        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        var revealed = isBonus;
        var dismissed = false;
        var loadedRegular = false;

        AdaptStepList(
            source.steps,
            outDef.steps,
            skipDialog: skipDialog,
            isBonusContext: isBonus,
            isBossIntro: false,
            bossPair: bossPair,
            hasShowWindow: out _,
            hasBannerText: out var hasBanner,
            revealedBoss: ref revealed,
            dismissedBoss: ref dismissed,
            loadedRegularPair: ref loadedRegular);

        if (!hasBanner)
        {
            PrependBannerStep(outDef.steps, "BannerTextFailure");
        }

        if (isBonus && !dismissed)
        {
            outDef.steps.Add(new FunctionalCutsceneStep(done =>
                DismissBossDolls(Game.Session?.gameCanvas, unloadAfter: true, done)));
        }

        AppendBannerCleanupStep(outDef.steps);
        return outDef;
    }

    private static CutsceneDefinition FindIntroSource()
    {
        var all = Game.Data?.Cutscenes?.GetAll();
        if (all != null)
        {
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, "Date.IntroNymphojinnRepeat", StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
        }
        return null;
    }

    private static void AdaptStepList(
        List<CutsceneStepSubDefinition> sourceSteps,
        List<CutsceneStepSubDefinition> destSteps,
        bool skipDialog,
        bool isBonusContext,
        bool isBossIntro,
        GirlPairDefinition bossPair,
        out bool hasShowWindow,
        out bool hasBannerText,
        ref bool revealedBoss,
        ref bool dismissedBoss,
        ref bool loadedRegularPair,
        bool keepGridOpen = false)
    {
        hasShowWindow = false;
        hasBannerText = false;
        if (sourceSteps == null) return;

        for (var i = 0; i < sourceSteps.Count; i++)
        {
            var src = sourceSteps[i];
            if (src == null || src.skipStep) continue;

            // Never let vanilla boss cutscenes mutate vanilla Story Progress or flags
            if (src.stepType == CutsceneStepType.GAME_ACTION)
            {
                continue;
            }

            // After the Nymphojinn leave in the boss intro, drop dead wait steps and duplicate
            // PUZZLE_GRID / TOGGLE_PHONE animations so OnLocationSettled opens everything cleanly once.
            if (isBossIntro && dismissedBoss)
            {
                if (src.stepType == CutsceneStepType.NOTHING
                    || src.stepType == CutsceneStepType.TOGGLE_PHONE
                    || src.stepType == CutsceneStepType.PUZZLE_GRID)
                {
                    continue;
                }
            }

            // Never let vanilla boss cutscenes restore the hidden vanilla top AppHeader
            if (src.stepType == CutsceneStepType.TOGGLE_PHONE)
            {
                if (src.intValue > 0) continue;
                var phoneStep = CloneStep(src);
                phoneStep.intValue = -1;
                destSteps.Add(phoneStep);
                continue;
            }

            // Keep PuzzleGrid blur/raycast state consistent with RogueDate overlays on bonus round;
            // for regular rounds, let HP2's native PUZZLE_GRID step run natively.
            if (src.stepType == CutsceneStepType.PUZZLE_GRID)
            {
                if (isBonusContext)
                {
                    var showGrid = src.boolValue;
                    if (keepGridOpen && !showGrid)
                    {
                        continue;
                    }
                    destSteps.Add(new FunctionalCutsceneStep(done => FadePuzzleGrid(showGrid, isBonusRound: true, 0.45f, done)));
                }
                else
                {
                    destSteps.Add(CloneStep(src));
                }
                continue;
            }

            if (src.stepType == CutsceneStepType.LOAD_GIRL)
            {
                if (IsBossGirl(src.girlDefinition, bossPair))
                {
                    destSteps.Add(CloneStep(src));
                    var isMoxie = bossPair != null ? src.girlDefinition == bossPair.girlDefinitionOne : src.girlDefinition?.ModId() == GirlId.Moxie;
                    var isJewn = bossPair != null ? src.girlDefinition == bossPair.girlDefinitionTwo : src.girlDefinition?.ModId() == GirlId.Jewn;
                    destSteps.Add(new FunctionalCutsceneStep(done =>
                    {
                        var canvas = Game.Session?.gameCanvas;
                        var boss = PuzzleStateRogueBoss.ActiveBossInstance;
                        if (canvas != null)
                        {
                            if (isMoxie && canvas.dollLeft != null)
                            {
                                var h = boss?.EnsureBossHologram(canvas.dollLeft, false, 0f)
                                    ?? HologramDollController.Attach(canvas.dollLeft, Plugin.HologramMaterial, Plugin.HologramShader);
                                h?.SetPowerImmediate(0f);
                                if (canvas.dollLeft.slideLayer != null)
                                    canvas.dollLeft.slideLayer.anchoredPosition = canvas.dollLeft.GetPositionByType(DollPositionType.OUTER);
                            }
                            if (isJewn && canvas.dollRight != null)
                            {
                                var h = boss?.EnsureBossHologram(canvas.dollRight, true, 0f)
                                    ?? HologramDollController.Attach(canvas.dollRight, Plugin.HologramMaterial, Plugin.HologramShader);
                                h?.SetPowerImmediate(0f);
                                if (canvas.dollRight.slideLayer != null)
                                    canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(DollPositionType.OUTER);
                            }
                        }
                        done?.Invoke();
                    }));
                }
                else if (isBossIntro && src.girlDefinition == null)
                {
                    // Unloading Nymphojinn at end of intro -> flicker out once if not already dismissed
                    if (!dismissedBoss)
                    {
                        dismissedBoss = true;
                        destSteps.Add(new FunctionalCutsceneStep(done =>
                            DismissBossDolls(Game.Session?.gameCanvas, unloadAfter: true, done)));
                    }
                }
                else
                {
                    destSteps.Add(CloneStep(src));
                }
                continue;
            }

            if (src.stepType == CutsceneStepType.RESET_DOLLS)
            {
                if (isBossIntro)
                {
                    loadedRegularPair = true;
                    if (!dismissedBoss)
                    {
                        dismissedBoss = true;
                        destSteps.Add(new FunctionalCutsceneStep(done =>
                            DismissBossDolls(Game.Session?.gameCanvas, unloadAfter: true, done)));
                    }
                    var revealNow = HasDialogStepsAfter(sourceSteps, i);
                    destSteps.Add(new FunctionalCutsceneStep(done =>
                    {
                        var canvas = Game.Session?.gameCanvas;
                        Game.Session?.Location?.ResetDolls(false);
                        PrepareDollsHiddenOrZero(canvas, DollPositionType.OUTER);
                        if (revealNow)
                        {
                            RevealDollsSmart(canvas, DollPositionType.OUTER, 0.55f, Ease.OutCubic, done);
                        }
                        else
                        {
                            done?.Invoke();
                        }
                    }));
                }
                else
                {
                    destSteps.Add(CloneStep(src));
                }
                continue;
            }

            if (src.stepType == CutsceneStepType.DOLL_MOVE)
            {
                var targetsBoss = isBonusContext || isBossIntro || IsBossGirl(src.targetGirlDefinition, bossPair);
                if (targetsBoss && (src.dollPositionType == DollPositionType.OUTER || src.dollPositionType == DollPositionType.INNER))
                {
                    if (!revealedBoss)
                    {
                        revealedBoss = true;
                        destSteps.Add(new FunctionalCutsceneStep(done =>
                        {
                            var canvas = Game.Session?.gameCanvas;
                            if (canvas?.dollLeft != null && canvas.dollRight != null)
                            {
                                var ready = PrepareBossHologramsForFlicker(canvas.dollLeft, canvas.dollRight);
                                RevealBossDolls(canvas, ready, done);
                            }
                            else
                            {
                                done?.Invoke();
                            }
                        }));
                    }
                    continue;
                }
                if (targetsBoss && src.dollPositionType == DollPositionType.HIDDEN)
                {
                    if (!dismissedBoss)
                    {
                        dismissedBoss = true;
                        destSteps.Add(new FunctionalCutsceneStep(done =>
                            DismissBossDolls(Game.Session?.gameCanvas, unloadAfter: true, done)));
                    }
                    continue;
                }

                if (RogueSaveManager.SaveData.HologramAllGirls)
                {
                    var targetOrient = src.targetDollOrientation;
                    var targetGirl = src.targetGirlDefinition;
                    var targetType = src.dollTargetType;
                    var targetAlt = src.targetAlt;
                    var targetPos = src.dollPositionType;
                    var moveDuration = src.floatValue > 0f ? src.floatValue : 0.45f;
                    var moveEase = src.easeType != Ease.Unset ? src.easeType : Ease.InOutCubic;
                    destSteps.Add(new FunctionalCutsceneStep(done =>
                    {
                        var canvas = Game.Session?.gameCanvas;
                        var doll = ResolveTargetDollForMove(canvas, targetType, targetGirl, targetOrient, targetAlt);
                        var holo = doll != null ? HologramDollController.GetActive(doll) : null;
                        if (holo == null || doll?.slideLayer == null)
                        {
                            if (doll?.slideLayer != null)
                            {
                                doll.slideLayer.DOKill(false);
                                var tw = doll.slideLayer.DOAnchorPos(doll.GetPositionByType(targetPos), moveDuration, false).SetEase(moveEase);
                                tw.OnComplete(() => done?.Invoke());
                                tw.Play();
                            }
                            else
                            {
                                done?.Invoke();
                            }
                            return;
                        }

                        var seq = DOTween.Sequence();
                        if (targetPos == DollPositionType.HIDDEN)
                        {
                            if (Plugin.HologramCloseSfxClip != null)
                            {
                                Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, doll.pauseDefinition, 1f);
                            }
                            holo.AddFlickerOutTweens(seq, 0f);
                        }
                        else
                        {
                            doll.slideLayer.DOKill(false);
                            doll.slideLayer.anchoredPosition = doll.GetPositionByType(targetPos);
                            if (Plugin.HologramOpenSfxClip != null)
                            {
                                Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, doll.pauseDefinition, 1f);
                            }
                            holo.AddFlickerInTweens(seq, 0f);
                        }
                        seq.OnComplete(() => done?.Invoke());
                        seq.Play();
                    }));
                    continue;
                }

                destSteps.Add(CloneStep(src));
                continue;
            }

            if (src.stepType == CutsceneStepType.DIALOG_LINE
                || src.stepType == CutsceneStepType.DIALOG_TRIGGER
                || src.stepType == CutsceneStepType.DOUBLE_TRIGGER)
            {
                if (skipDialog) continue;
                destSteps.Add(CloneStep(src));
                continue;
            }

            if (src.stepType == CutsceneStepType.SUB_CUTSCENE)
            {
                if (skipDialog) continue;

                var resolvedSub = ResolveSubCutscene(src, bossPair);
                if (resolvedSub != null && resolvedSub.steps != null && resolvedSub.steps.Count > 0)
                {
                    var clonedSub = ScriptableObject.CreateInstance<CutsceneDefinition>();
                    clonedSub.name = $"{resolvedSub.name}_RogueAdapted";
                    clonedSub.cleanUpType = CutsceneCleanUpType.NONE;
                    clonedSub.steps = new List<CutsceneStepSubDefinition>();
                    AdaptStepList(
                        resolvedSub.steps,
                        clonedSub.steps,
                        skipDialog: false,
                        isBonusContext: isBonusContext,
                        isBossIntro: isBossIntro,
                        bossPair: bossPair,
                        hasShowWindow: out var subWin,
                        hasBannerText: out var subBanner,
                        revealedBoss: ref revealedBoss,
                        dismissedBoss: ref dismissedBoss,
                        loadedRegularPair: ref loadedRegularPair,
                        keepGridOpen: keepGridOpen);
                    if (subWin) hasShowWindow = true;
                    if (subBanner) hasBannerText = true;

                    var subStep = CloneStep(src);
                    subStep.subCutsceneType = CutsceneStepSubCutsceneType.STRAIGHT;
                    subStep.subCutsceneDefinition = clonedSub;
                    destSteps.Add(subStep);
                }
                else
                {
                    destSteps.Add(CloneStep(src));
                }
                continue;
            }

            if (src.stepType == CutsceneStepType.BRANCH && src.branches != null && src.branches.Count > 0)
            {
                var branchStep = CloneStep(src);
                branchStep.branches = new List<CutsceneBranchSubDefinition>(src.branches.Count);
                for (var b = 0; b < src.branches.Count; b++)
                {
                    var origBranch = src.branches[b];
                    if (origBranch == null) continue;
                    var clonedBranch = new CutsceneBranchSubDefinition
                    {
                        conditions = origBranch.conditions,
                        steps = new List<CutsceneStepSubDefinition>(),
                        cutsceneDefinition = null
                    };
                    var branchSourceSteps = origBranch.cutsceneDefinition != null
                        ? origBranch.cutsceneDefinition.steps
                        : origBranch.steps;
                    if (branchSourceSteps != null && branchSourceSteps.Count > 0)
                    {
                        AdaptStepList(
                            branchSourceSteps,
                            clonedBranch.steps,
                            skipDialog: skipDialog,
                            isBonusContext: isBonusContext,
                            isBossIntro: isBossIntro,
                            bossPair: bossPair,
                            hasShowWindow: out var branchWin,
                            hasBannerText: out var branchBanner,
                            revealedBoss: ref revealedBoss,
                            dismissedBoss: ref dismissedBoss,
                            loadedRegularPair: ref loadedRegularPair,
                            keepGridOpen: keepGridOpen);
                        if (branchWin) hasShowWindow = true;
                        if (branchBanner) hasBannerText = true;
                    }
                    branchStep.branches.Add(clonedBranch);
                }
                destSteps.Add(branchStep);
                continue;
            }

            if (src.stepType == CutsceneStepType.BANNER_TEXT)
            {
                if (src.boolValue) hasBannerText = true;
                destSteps.Add(CloneStep(src));
                continue;
            }

            if (src.stepType == CutsceneStepType.SHOW_WINDOW)
            {
                hasShowWindow = true;
                destSteps.Add(CloneStep(src));
                continue;
            }

            // Skip vanilla post-reward fruit giver on Boss Gauntlet (RogueRunManager gives final clear rewards cleanly)
            if (src.stepType == CutsceneStepType.SPECIAL_STEP && src.specialStepPrefab is CutsceneStepSpecialPostRewards)
            {
                continue;
            }

            var clonedTail = CloneStep(src);
            if (isBossIntro && dismissedBoss && clonedTail.proceedType == CutsceneStepProceedType.WAIT)
            {
                clonedTail.proceedType = CutsceneStepProceedType.AUTOMATIC;
                clonedTail.proceedFloat = 0f;
            }
            destSteps.Add(clonedTail);
        }
    }

    private static CutsceneDefinition ResolveSubCutscene(CutsceneStepSubDefinition step, GirlPairDefinition bossPair)
    {
        var pair = Game.Session?.Location?.currentGirlPair ?? bossPair;
        return step.subCutsceneType switch
        {
            CutsceneStepSubCutsceneType.STRAIGHT => step.subCutsceneDefinition,
            CutsceneStepSubCutsceneType.GIRL_PAIR => pair != null && pair.relationshipCutsceneDefinitions?.Count > 0
                ? pair.relationshipCutsceneDefinitions[Mathf.Clamp((int)step.girlPairRelationshipType, 0, pair.relationshipCutsceneDefinitions.Count - 1)]
                : null,
            CutsceneStepSubCutsceneType.GIRL_PAIR_ROUND => pair != null && pair.relationshipCutsceneDefinitions?.Count > 0
                ? pair.relationshipCutsceneDefinitions[Mathf.Clamp(Game.Session?.Puzzle?.puzzleStatus?.roundIndex ?? 0, 0, pair.relationshipCutsceneDefinitions.Count - 1)]
                : null,
            _ => null
        };
    }

    private static bool HasDialogStepsAfter(List<CutsceneStepSubDefinition> steps, int index)
    {
        if (steps == null) return false;
        for (var j = index + 1; j < steps.Count; j++)
        {
            var s = steps[j];
            if (s == null || s.skipStep) continue;
            if (s.stepType == CutsceneStepType.DIALOG_LINE
                || s.stepType == CutsceneStepType.DIALOG_TRIGGER
                || s.stepType == CutsceneStepType.DOUBLE_TRIGGER
                || s.stepType == CutsceneStepType.SUB_CUTSCENE)
            {
                return true;
            }
        }
        return false;
    }

    private static CutsceneStepSubDefinition CloneStep(CutsceneStepSubDefinition src)
        => (CutsceneStepSubDefinition)M_MEMBERWISE_CLONE.Invoke(src, null);

    private static void PrependBannerStep(List<CutsceneStepSubDefinition> steps, string bannerPrefabName, int insertIndex = 0)
    {
        var banner = ModInterface.Assets?.GetInternalAsset<BannerTextBehavior>(bannerPrefabName)
            ?? Array.Find(Resources.FindObjectsOfTypeAll<BannerTextBehavior>(), b => b != null && b.name == bannerPrefabName);
        if (banner == null) return;
        var idx = Mathf.Clamp(insertIndex, 0, steps.Count);
        steps.Insert(idx, CutsceneStepUtility.MakeBannerText(banner, 1));
        if (!banner.autoHide)
        {
            steps.Insert(Math.Min(idx + 1, steps.Count), CutsceneStepUtility.MakeBannerTextHide());
        }
    }

    private static void AppendBannerCleanupStep(List<CutsceneStepSubDefinition> steps)
    {
        steps.Add(new FunctionalCutsceneStep(done =>
        {
            var mgr = Game.Session?.Cutscenes;
            if (mgr != null && F_BANNER_TEXT != null)
            {
                var bt = F_BANNER_TEXT.GetValue(mgr) as BannerTextBehavior;
                if (bt != null)
                {
                    UnityEngine.Object.Destroy(bt.gameObject);
                    F_BANNER_TEXT.SetValue(mgr, null);
                }
            }
            done?.Invoke();
        }));
    }

    private static bool IsBossGirl(GirlDefinition def, GirlPairDefinition bossPair)
    {
        if (def == null) return false;
        var id = def.ModId();
        if (id == GirlId.Moxie || id == GirlId.Jewn) return true;
        return bossPair != null && (def == bossPair.girlDefinitionOne || def == bossPair.girlDefinitionTwo);
    }

    private static void RunSilentSkipSequence(Action onComplete)
    {
        var grid = Game.Session?.Puzzle?.puzzleGrid;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status?.bonusRound == true && grid?.dateGiftsContainer?.canvasGroup != null)
        {
            grid.dateGiftsContainer.canvasGroup.alpha = 0f;
        }
        onComplete?.Invoke();
    }

    private static void RegisterCutscene(RelativeId id, string name, Action<Action> handler)
    {
        var steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            new FunctionalCutsceneStepInfo(() => new FunctionalCutsceneStep(handler))
        };

        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(id, InsertStyle.replace)
        {
            Name = name,
            CleanUpType = CutsceneCleanUpType.NONE,
            Steps = steps
        });
    }

    private sealed class FunctionalCutsceneStepInfo : IGameDefinitionInfo<CutsceneStepSubDefinition>
    {
        private readonly Func<CutsceneStepSubDefinition> _factory;
        public FunctionalCutsceneStepInfo(Func<CutsceneStepSubDefinition> factory) => _factory = factory;

        public void SetData(ref CutsceneStepSubDefinition def, GameDefinitionProvider provider, AssetProvider assets, InsertStyle insertStyle)
        {
            def = _factory();
        }

        public void RequestInternals(AssetProvider assets) { }
    }

    private static void RunIntroFallback(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        if (RogueSaveManager.SaveData.SkipCutscenes
            || canvas?.dollLeft == null
            || canvas.dollRight == null
            || bossPair?.girlDefinitionOne == null
            || bossPair.girlDefinitionTwo == null)
        {
            DetachAndUnloadDolls(canvas);
            Game.Session?.Location?.ResetDolls(false);
            PrepareDollsHiddenOrZero(canvas, DollPositionType.OUTER);
            RevealDollsSmart(canvas, DollPositionType.OUTER, 0.55f, Ease.OutCubic, onComplete);
            return;
        }

        var dollLeft = canvas.dollLeft;
        var dollRight = canvas.dollRight;
        DetachAndUnloadDolls(canvas);
        dollLeft.LoadGirl(bossPair.girlDefinitionOne, -1, -1, -1, null);
        dollRight.LoadGirl(bossPair.girlDefinitionTwo, -1, -1, -1, null);
        var holoReady = PrepareBossHologramsForFlicker(dollLeft, dollRight);

        DelayedCall(0.20f, () =>
        {
            RevealBossDolls(canvas, holoReady, () =>
            {
                Say(dollLeft, "Back inside Outer Space again? Don't tell us you missed getting dominated by real goddesses.", GirlExpressionType.SARCASTIC, () =>
                {
                    Say(dollRight, "Three pairs of your favorites first—then let's see if you can even survive the Nymphojinn!", GirlExpressionType.EXCITED, () =>
                    {
                        DismissBossDolls(canvas, unloadAfter: true, () =>
                        {
                            Game.Session?.Location?.ResetDolls(false);
                            PrepareDollsHiddenOrZero(canvas, DollPositionType.OUTER);
                            RevealDollsSmart(canvas, DollPositionType.OUTER, 0.55f, Ease.OutCubic, onComplete);
                        });
                    });
                });
            });
        });
    }

    private static void RunRoundSuccessFallback(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        var closeGrid = PendingCloseGridOnRoundSuccess;
        var closePhone = PendingClosePhoneOnRoundSuccess;
        PendingCloseGridOnRoundSuccess = false;
        PendingClosePhoneOnRoundSuccess = false;

        if (canvas == null)
        {
            onComplete?.Invoke();
            return;
        }

        void ProceedAfterGrid()
        {
            SetHappyExpressions(canvas);
            var speaker = GetFocusedDoll(canvas, status);

            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                SlideDolls(canvas, DollPositionType.HIDDEN, 0.35f, Ease.InCubic, onComplete);
                return;
            }

            PlayTriggerOrFallback(
                speaker,
                Game.Session?.Location?.dtDateSuccess,
                GirlExpressionType.EXCITED,
                null,
                () => SlideDolls(canvas, DollPositionType.HIDDEN, 0.45f, Ease.InCubic, onComplete));
        }

        if (closeGrid)
        {
            FadePuzzleGrid(show: false, isBonusRound: false, 0.38f, ProceedAfterGrid, hidePhone: closePhone);
        }
        else
        {
            ProceedAfterGrid();
        }
    }

    private static void RunNewRoundFallback(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        PuzzleStateRogueBoss.ActiveBossInstance?.RefreshPhoneAndHudForNewRound();

        if (canvas == null)
        {
            onComplete?.Invoke();
            return;
        }

        void FinishWithGrid()
        {
            var grid = Game.Session?.Puzzle?.puzzleGrid;
            var needsPhoneShow = canvas.cellphone?.rectTransform != null
                && canvas.cellphone.rectTransform.anchoredPosition.y < canvas.cellphone.yValues.y - 5f;
            var needsGridShow = needsPhoneShow || (grid != null && (
                !grid.gameObject.activeSelf
                || grid.canvasGroup == null
                || grid.canvasGroup.alpha < 0.99f
                || grid.rectTransform.localScale.x < 0.99f));
            if (needsGridShow)
            {
                FadePuzzleGrid(show: true, isBonusRound: false, 0.40f, onComplete);
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        PrepareDollsHiddenOrZero(canvas, DollPositionType.OUTER);
        RevealDollsSmart(canvas, DollPositionType.OUTER, 0.55f, Ease.OutCubic, () =>
        {
            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                FinishWithGrid();
                return;
            }

            var speaker = GetFocusedDoll(canvas, status);
            PlayTriggerOrFallback(
                speaker,
                Game.Session?.Location?.dtDateGreeting,
                GirlExpressionType.EXCITED,
                null,
                FinishWithGrid);
        });
    }

    private static void RunBonusNewRoundFallback(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var bossPair = Game.Session?.Puzzle?.bossGirlPairDefinition;
        PuzzleStateRogueBoss.ActiveBossInstance?.RefreshPhoneAndHudForNewRound();

        if (canvas?.dollLeft == null || canvas.dollRight == null || bossPair?.girlDefinitionOne == null || bossPair.girlDefinitionTwo == null)
        {
            FadePuzzleGrid(show: true, isBonusRound: true, 0.45f, onComplete);
            return;
        }

        var dollLeft = canvas.dollLeft;
        var dollRight = canvas.dollRight;
        if (dollLeft.girlDefinition != bossPair.girlDefinitionOne || dollRight.girlDefinition != bossPair.girlDefinitionTwo)
        {
            Game.Session?.Location?.ResetDolls(false);
        }

        var holoReady = PrepareBossHologramsForFlicker(dollLeft, dollRight);

        RevealBossDolls(canvas, holoReady, () =>
        {
            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                FadePuzzleGrid(show: true, isBonusRound: true, 0.35f, onComplete);
                return;
            }

            Say(dollLeft, "Alright, enough warm-ups. Now you've got our full attention!", GirlExpressionType.HORNY, () =>
            {
                Say(dollRight, "Don't hold back now — make the Nymphojinn cum!", GirlExpressionType.EXCITED, () =>
                {
                    FadePuzzleGrid(show: true, isBonusRound: true, 0.45f, onComplete);
                });
            });
        });
    }

    private static void RunBonusSuccessFallback(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas?.dollLeft == null || canvas.dollRight == null)
        {
            onComplete?.Invoke();
            return;
        }

        var dollLeft = canvas.dollLeft;
        var dollRight = canvas.dollRight;
        dollLeft.ChangeExpression(GirlExpressionType.SHY, true);
        dollRight.ChangeExpression(GirlExpressionType.SHY, true);

        FadePuzzleGrid(show: false, isBonusRound: true, 0.42f, () =>
        {
            void FinishWithPhotos() => ShowBossPhotosWindow(() => DismissBossDolls(canvas, unloadAfter: true, onComplete));

            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                FinishWithPhotos();
                return;
            }

            var climaxTriggers = Game.Session?.Puzzle?.dtSexMoans;
            var climaxTrigger = climaxTriggers != null && climaxTriggers.Length > 0
                ? climaxTriggers[climaxTriggers.Length - 1]
                : null;

            PlayTriggerOrFallback(
                dollLeft,
                climaxTrigger,
                GirlExpressionType.HORNY,
                "Nnhhh—! Wait, beating our simulation isn't supposed to feel that good!",
                () => PlayTriggerOrFallback(
                    dollRight,
                    climaxTrigger,
                    GirlExpressionType.SHY,
                    "Ughh... fine! You win this round, mortal!",
                    FinishWithPhotos));
        });
    }

    private static void ShowBossPhotosWindow(Action onClosed)
    {
        var windows = Game.Manager?.Windows;
        var photosPrefab = Game.Session?.Hub?.photosWindowPrefab;
        var currentPair = Game.Session?.Location?.currentGirlPair ?? Game.Session?.Puzzle?.bossGirlPairDefinition;
        if (windows == null || photosPrefab == null || currentPair?.photoDefinition == null)
        {
            onClosed?.Invoke();
            return;
        }

        void OnWindowHidden()
        {
            windows.WindowHiddenEvent -= OnWindowHidden;
            onClosed?.Invoke();
        }

        windows.WindowHiddenEvent -= OnWindowHidden;
        windows.WindowHiddenEvent += OnWindowHidden;
        windows.ShowWindow(photosPrefab);
    }

    private static void RunFailureFallback(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (canvas == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (canvas.dollLeft?.girlDefinition != null)
        {
            canvas.dollLeft.ChangeExpression(GirlExpressionType.UPSET, false);
        }
        if (canvas.dollRight?.girlDefinition != null)
        {
            canvas.dollRight.ChangeExpression(GirlExpressionType.UPSET, false);
        }

        FadePuzzleGrid(show: false, isBonusRound: status?.bonusRound == true, 0.42f, () =>
        {
            if (status?.bonusRound == true)
            {
                if (RogueSaveManager.SaveData.SkipCutscenes)
                {
                    DismissBossDolls(canvas, unloadAfter: true, onComplete);
                    return;
                }

                Say(canvas.dollLeft, "Looks like you couldn't handle the real Nymphojinn after all!", GirlExpressionType.SARCASTIC, () =>
                    DismissBossDolls(canvas, unloadAfter: true, onComplete));
                return;
            }

            if (RogueSaveManager.SaveData.SkipCutscenes)
            {
                SlideDolls(canvas, DollPositionType.HIDDEN, 0.35f, Ease.InCubic, onComplete);
                return;
            }

            var speaker = GetFocusedDoll(canvas, status);
            PlayTriggerOrFallback(
                speaker,
                Game.Session?.Location?.dtDateFailure,
                GirlExpressionType.UPSET,
                null,
                () => SlideDolls(canvas, DollPositionType.HIDDEN, 0.45f, Ease.InCubic, onComplete));
        });
    }

    private static bool PrepareBossHologramsForFlicker(UiDoll dollLeft, UiDoll dollRight)
    {
        var boss = PuzzleStateRogueBoss.ActiveBossInstance;
        var holoLeft = boss?.EnsureBossHologram(dollLeft, isRight: false, initialPower: 0f)
            ?? HologramDollController.Attach(dollLeft, Plugin.HologramMaterial, Plugin.HologramShader);
        var holoRight = boss?.EnsureBossHologram(dollRight, isRight: true, initialPower: 0f)
            ?? HologramDollController.Attach(dollRight, Plugin.HologramMaterial, Plugin.HologramShader);

        holoLeft?.SetPowerImmediate(0f);
        holoRight?.SetPowerImmediate(0f);

        if (holoLeft != null && holoRight != null)
        {
            if (dollLeft.slideLayer != null)
            {
                dollLeft.slideLayer.DOKill(false);
                dollLeft.slideLayer.anchoredPosition = dollLeft.GetPositionByType(DollPositionType.OUTER);
            }
            if (dollRight.slideLayer != null)
            {
                dollRight.slideLayer.DOKill(false);
                dollRight.slideLayer.anchoredPosition = dollRight.GetPositionByType(DollPositionType.OUTER);
            }
            return true;
        }

        SetDollsImmediatePosition(Game.Session?.gameCanvas, DollPositionType.HIDDEN);
        return false;
    }

    private static void RevealBossDolls(UiGameCanvas canvas, bool useHologramFlicker, Action onComplete)
    {
        if (!useHologramFlicker)
        {
            SlideDolls(canvas, DollPositionType.OUTER, 0.55f, Ease.OutCubic, onComplete);
            return;
        }

        var boss = PuzzleStateRogueBoss.ActiveBossInstance;
        var holoLeft = boss?.GetBossHologram(isRight: false) ?? HologramDollController.GetActive(canvas.dollLeft);
        var holoRight = boss?.GetBossHologram(isRight: true) ?? HologramDollController.GetActive(canvas.dollRight);

        if (Plugin.HologramOpenSfxClip != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, canvas.dollLeft.pauseDefinition, 1f);
        }

        var seq = DOTween.Sequence();
        holoLeft?.AddFlickerInTweens(seq, 0f);
        holoRight?.AddFlickerInTweens(seq, 0.08f);
        seq.OnComplete(() => onComplete?.Invoke());
        seq.Play();
    }

    private static void DismissBossDolls(UiGameCanvas canvas, bool unloadAfter, Action onComplete)
    {
        if (canvas == null)
        {
            onComplete?.Invoke();
            return;
        }

        var boss = PuzzleStateRogueBoss.ActiveBossInstance;
        var holoLeft = boss?.GetBossHologram(isRight: false) ?? HologramDollController.GetActive(canvas.dollLeft);
        var holoRight = boss?.GetBossHologram(isRight: true) ?? HologramDollController.GetActive(canvas.dollRight);

        if (holoLeft == null && holoRight == null)
        {
            SlideDolls(canvas, DollPositionType.HIDDEN, 0.45f, Ease.InCubic, () =>
            {
                if (unloadAfter) DetachAndUnloadDolls(canvas);
                onComplete?.Invoke();
            });
            return;
        }

        if (Plugin.HologramCloseSfxClip != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, canvas.dollLeft.pauseDefinition, 1f);
        }

        var seq = DOTween.Sequence();
        holoLeft?.AddFlickerOutTweens(seq, 0f);
        holoRight?.AddFlickerOutTweens(seq, 0.05f);
        seq.OnComplete(() =>
        {
            if (unloadAfter)
            {
                DetachAndUnloadDolls(canvas);
            }
            else
            {
                boss?.ReleaseBossHolograms();
            }
            onComplete?.Invoke();
        });
        seq.Play();
    }

    private static void DetachAndUnloadDolls(UiGameCanvas canvas)
    {
        PuzzleStateRogueBoss.ActiveBossInstance?.ReleaseBossHolograms();
        if (canvas?.dollLeft != null)
        {
            canvas.dollLeft.UnloadGirl();
            if (canvas.dollLeft.slideLayer != null)
            {
                canvas.dollLeft.slideLayer.DOKill(false);
                canvas.dollLeft.slideLayer.anchoredPosition = canvas.dollLeft.GetPositionByType(DollPositionType.HIDDEN);
            }
        }
        if (canvas?.dollRight != null)
        {
            canvas.dollRight.UnloadGirl();
            if (canvas.dollRight.slideLayer != null)
            {
                canvas.dollRight.slideLayer.DOKill(false);
                canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(DollPositionType.HIDDEN);
            }
        }
    }

    private static void SetDollsImmediatePosition(UiGameCanvas canvas, DollPositionType posType)
    {
        if (canvas?.dollLeft?.slideLayer != null)
        {
            canvas.dollLeft.slideLayer.DOKill(false);
            canvas.dollLeft.slideLayer.anchoredPosition = canvas.dollLeft.GetPositionByType(posType);
        }
        if (canvas?.dollRight?.slideLayer != null)
        {
            canvas.dollRight.slideLayer.DOKill(false);
            canvas.dollRight.slideLayer.anchoredPosition = canvas.dollRight.GetPositionByType(posType);
        }
    }

    private static UiDoll ResolveTargetDollForMove(
        UiGameCanvas canvas,
        CutsceneStepDollTargetType targetType,
        GirlDefinition targetGirl,
        DollOrientationType targetOrient,
        bool targetAlt)
    {
        if (canvas == null) return null;
        UiDoll doll = null;
        switch (targetType)
        {
            case CutsceneStepDollTargetType.GIRL_DEFINITION:
                doll = canvas.GetDoll(targetGirl);
                if (targetAlt && doll != null && doll.orientation != DollOrientationType.MIDDLE)
                {
                    doll = canvas.GetDoll(doll.mirrored);
                }
                break;
            case CutsceneStepDollTargetType.ORIENTATION_TYPE:
                doll = canvas.GetDoll(targetOrient);
                break;
            case CutsceneStepDollTargetType.FOCUSED:
                var focused = Game.Session?.Puzzle?.puzzleStatus?.altGirlFocused ?? false;
                doll = canvas.GetDoll(targetAlt ? !focused : focused);
                break;
            default:
                doll = canvas.dollLeft?.girlDefinition != null ? canvas.dollLeft : canvas.dollRight;
                break;
        }
        return doll;
    }

    private static void PrepareDollsHiddenOrZero(UiGameCanvas canvas, DollPositionType visiblePos)
    {
        PrepareSingleDollHiddenOrZero(canvas?.dollLeft, visiblePos);
        PrepareSingleDollHiddenOrZero(canvas?.dollRight, visiblePos);
    }

    private static void PrepareSingleDollHiddenOrZero(UiDoll doll, DollPositionType visiblePos)
    {
        if (doll?.slideLayer == null) return;
        doll.slideLayer.DOKill(false);
        var holo = HologramDollController.GetActive(doll);
        if (holo != null)
        {
            doll.slideLayer.anchoredPosition = doll.GetPositionByType(visiblePos);
            holo.SetPowerImmediate(0f);
        }
        else
        {
            doll.slideLayer.anchoredPosition = doll.GetPositionByType(DollPositionType.HIDDEN);
        }
    }

    private static void RevealDollsSmart(UiGameCanvas canvas, DollPositionType targetPos, float duration, Ease ease, Action onComplete)
        => SlideDolls(canvas, targetPos, duration, ease, onComplete);

    private static void SlideDolls(UiGameCanvas canvas, DollPositionType targetPos, float duration, Ease ease, Action onComplete)
    {
        if (canvas?.dollLeft?.slideLayer == null || canvas.dollRight?.slideLayer == null)
        {
            onComplete?.Invoke();
            return;
        }

        canvas.dollLeft.slideLayer.DOKill(false);
        canvas.dollRight.slideLayer.DOKill(false);

        var holoLeft = HologramDollController.GetActive(canvas.dollLeft);
        var holoRight = HologramDollController.GetActive(canvas.dollRight);

        var seq = DOTween.Sequence();
        var playedOpenSfx = false;
        var playedCloseSfx = false;

        void AnimateSide(UiDoll doll, HologramDollController holo, float delay)
        {
            if (doll?.slideLayer == null) return;
            if (holo == null)
            {
                seq.Insert(0f, doll.slideLayer.DOAnchorPos(doll.GetPositionByType(targetPos), duration, false).SetEase(ease));
                return;
            }

            if (targetPos == DollPositionType.HIDDEN)
            {
                if (!playedCloseSfx && Plugin.HologramCloseSfxClip != null)
                {
                    playedCloseSfx = true;
                    seq.InsertCallback(0f, () =>
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, doll.pauseDefinition, 1f));
                }
                holo.AddFlickerOutTweens(seq, delay);
            }
            else
            {
                doll.slideLayer.anchoredPosition = doll.GetPositionByType(targetPos);
                if (!playedOpenSfx && Plugin.HologramOpenSfxClip != null)
                {
                    playedOpenSfx = true;
                    seq.InsertCallback(0f, () =>
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, doll.pauseDefinition, 1f));
                }
                holo.AddFlickerInTweens(seq, delay);
            }
        }

        AnimateSide(canvas.dollLeft, holoLeft, 0f);
        AnimateSide(canvas.dollRight, holoRight, holoLeft != null ? 0.06f : 0f);

        seq.OnComplete(() => onComplete?.Invoke());
        seq.Play();
    }

    private static bool IsGridOrPhoneOpen(bool checkPhone)
    {
        var grid = Game.Session?.Puzzle?.puzzleGrid;
        if (grid != null && grid.gameObject.activeSelf && grid.canvasGroup != null && grid.canvasGroup.alpha > 0.01f)
        {
            return true;
        }

        if (!checkPhone) return false;
        var phone = Game.Session?.gameCanvas?.cellphone;
        return phone?.rectTransform != null && phone.rectTransform.anchoredPosition.y > phone.yValues.x + 5f;
    }

    private static void FadePuzzleGrid(bool show, bool isBonusRound, float duration, Action onComplete, bool hidePhone = false)
    {
        var grid = Game.Session?.Puzzle?.puzzleGrid;
        if (grid?.rectTransform == null || grid.canvasGroup == null)
        {
            onComplete?.Invoke();
            return;
        }

        grid.rectTransform.DOKill(false);
        grid.canvasGroup.DOKill(false);
        grid.dateGiftsContainer?.canvasGroup?.DOKill(false);

        if (show)
        {
            grid.gameObject.SetActive(true);
            grid.backgroundBlur?.Enable();
            if (grid.containerCanvasGroup != null)
            {
                grid.containerCanvasGroup.blocksRaycasts = true;
            }
            grid.canvasGroup.blocksRaycasts = true;
        }
        else
        {
            grid.backgroundBlur?.Disable();
            grid.canvasGroup.blocksRaycasts = false;
        }

        var seq = DOTween.Sequence();
        seq.Insert(0f, grid.rectTransform.DOScale(Vector3.one * (show ? 1f : 0.8f), duration).SetEase(show ? Ease.OutBack : Ease.InBack));
        seq.Insert(0f, grid.canvasGroup.DOFade(show ? 1f : 0f, duration).SetEase(Ease.Linear));

        var phone = Game.Session?.gameCanvas?.cellphone;
        if (phone?.rectTransform != null)
        {
            if (show && phone.rectTransform.anchoredPosition.y < phone.yValues.y - 5f)
            {
                phone.rectTransform.DOKill(false);
                seq.Insert(0f, phone.rectTransform.DOAnchorPosY(phone.yValues.y, duration, false).SetEase(Ease.OutCubic));
            }
            else if (!show && hidePhone && phone.rectTransform.anchoredPosition.y > phone.yValues.x + 5f)
            {
                phone.rectTransform.DOKill(false);
                seq.Insert(0f, phone.rectTransform.DOAnchorPosY(phone.yValues.x, duration, false).SetEase(Ease.InCubic));
            }
        }

        if (grid.dateGiftsContainer?.canvasGroup != null)
        {
            var giftAlpha = show && !isBonusRound ? 1f : 0f;
            var at = show ? duration : 0f;
            seq.Insert(at, grid.dateGiftsContainer.canvasGroup.DOFade(giftAlpha, 0f).SetEase(Ease.Linear));
        }

        seq.OnComplete(() =>
        {
            if (grid.rectTransform != null)
            {
                grid.rectTransform.localScale = Vector3.one * (show ? 1f : 0.8f);
            }
            if (grid.canvasGroup != null)
            {
                grid.canvasGroup.alpha = show ? 1f : 0f;
                grid.canvasGroup.blocksRaycasts = show;
            }
            if (grid.dateGiftsContainer?.canvasGroup != null)
            {
                grid.dateGiftsContainer.canvasGroup.alpha = show && !isBonusRound ? 1f : 0f;
            }
            onComplete?.Invoke();
        });
        seq.Play();
    }

    private static void SetHappyExpressions(UiGameCanvas canvas)
    {
        if (canvas?.dollLeft?.girlDefinition != null)
        {
            canvas.dollLeft.ChangeExpression(GirlExpressionType.EXCITED, false);
        }
        if (canvas?.dollRight?.girlDefinition != null)
        {
            canvas.dollRight.ChangeExpression(GirlExpressionType.EXCITED, false);
        }
    }

    private static UiDoll GetFocusedDoll(UiGameCanvas canvas, PuzzleStatus status)
    {
        if (canvas == null) return null;
        if (status != null)
        {
            var focused = canvas.GetDoll(status.altGirlFocused);
            if (focused?.girlDefinition != null) return focused;
        }
        if (canvas.dollLeft?.girlDefinition != null) return canvas.dollLeft;
        return canvas.dollRight;
    }

    private static void PlayTriggerOrFallback(
        UiDoll doll,
        DialogTriggerDefinition trigger,
        GirlExpressionType fallbackExpr,
        string fallbackText,
        Action onDone)
    {
        if (doll?.girlDefinition == null)
        {
            onDone?.Invoke();
            return;
        }

        var lookupGirl = doll.soulGirlDefinition != null ? doll.soulGirlDefinition : doll.girlDefinition;
        var tabIdx = (int)lookupGirl.dialogTriggerTab;
        var hasLines = trigger != null
            && tabIdx >= 0
            && tabIdx < trigger.dialogLineSets.Count
            && trigger.GetLineSetByGirl(lookupGirl)?.dialogLines?.Count > 0;

        if (hasLines)
        {
            void Handler(UiDoll d)
            {
                doll.DialogBoxHiddenEvent -= Handler;
                onDone?.Invoke();
            }

            doll.DialogBoxHiddenEvent += Handler;
            doll.ReadDialogTrigger(trigger, DialogLineFormat.ACTIVE, -1);
            return;
        }

        if (!string.IsNullOrEmpty(fallbackText))
        {
            Say(doll, fallbackText, fallbackExpr, onDone);
            return;
        }

        doll.ChangeExpression(fallbackExpr, false);
        DelayedCall(0.55f, onDone);
    }

    private static void DelayedCall(float seconds, Action callback)
    {
        var seq = DOTween.Sequence();
        seq.AppendInterval(seconds);
        seq.OnComplete(() => callback?.Invoke());
        seq.Play();
    }

    private static void Say(UiDoll doll, string line, GirlExpressionType expression, Action onDone)
    {
        if (doll?.girlDefinition == null)
        {
            onDone?.Invoke();
            return;
        }

        doll.ChangeExpression(expression, false);
        void Handler(UiDoll d)
        {
            doll.DialogBoxHiddenEvent -= Handler;
            onDone?.Invoke();
        }

        doll.DialogBoxHiddenEvent += Handler;
        doll.ReadDialogLine(new DialogLine { dialogText = line, yuri = false }, DialogLineFormat.ACTIVE, -1);
    }
}
