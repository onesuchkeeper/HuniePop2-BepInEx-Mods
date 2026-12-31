using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using UnityEngine;

namespace RogueDate.Systems;

/// <summary>
/// Plays a real HuniePop 2 Her Question or shared Favorite Question through the dolls
/// and DialogOptions window, awarding +1 token stat level for the talked-to girl's favorite
/// affection type and firing an affection energy particle toward her doll on success.
/// </summary>
internal static class RogueQuestionHelper
{
    private static readonly FieldInfo F_DYNAMIC_END_POS = AccessTools.Field(typeof(EnergyTrailBehavior), "_dynamicEndPosition");
    private static readonly FieldInfo F_END_OFFSET = AccessTools.Field(typeof(EnergyTrailBehavior), "_endPositionOffset");

    public static bool HasFavoritesInCommon(GirlDefinition left, GirlDefinition right)
        => Hp2BaseMod.Utility.GirlQuestionUtility.HasFavoritesInCommon(left, right);

    public static List<(RelativeId QuestionId, RelativeId AnswerId)> GetSharedFavoriteQuestionIds(GirlDefinition left, GirlDefinition right)
        => Hp2BaseMod.Utility.GirlQuestionUtility.GetSharedFavoriteQuestionIds(left, right);

    public static RelativeId AffectionTypeToRelativeId(PuzzleAffectionType type)
        => RogueTokenResourceHelper.AffectionTypeToRelativeId(type);

    public static void PlayTalkQuestion(
        RogueRunState run,
        bool isRightGirl,
        GirlDefinition leftDef,
        GirlDefinition rightDef,
        Action<bool> onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var talk = Game.Session?.Talk;
        var dialog = Game.Session?.Dialog;
        if (canvas == null || talk == null || dialog == null)
        {
            onComplete?.Invoke(false);
            return;
        }

        var targetDoll = isRightGirl ? canvas.dollRight : canvas.dollLeft;
        var oppositeDoll = isRightGirl ? canvas.dollLeft : canvas.dollRight;
        var targetDef = isRightGirl ? rightDef : leftDef;
        var oppositeDef = isRightGirl ? leftDef : rightDef;

        var sharedFavs = GetSharedFavoriteQuestionIds(leftDef, rightDef);
        var hasHerQuestions = targetDef?.herQuestions != null
            && targetDef.herQuestions.Count > 0
            && talk.dtHerQuestion != null
            && talk.dtHerQuestionIntro != null;
        var favQuestions = Game.Data?.Questions?.GetAll();
        var hasFavQuestions = sharedFavs.Count > 0
            && favQuestions != null
            && favQuestions.Count >= 3
            && talk.dtFavQuestionIntro != null;

        if (!hasHerQuestions && !hasFavQuestions)
        {
            onComplete?.Invoke(false);
            return;
        }

        var rng = run?.CreateStepRng() ?? new System.Random();
        var useHerQuestion = hasHerQuestions && (!hasFavQuestions || rng.Next(2) == 0);

        if (useHerQuestion)
        {
            PlayHerQuestion(run, targetDoll, oppositeDoll, targetDef, talk, dialog, rng, onComplete);
        }
        else
        {
            PlayFavoriteQuestion(run, targetDoll, oppositeDoll, targetDef, oppositeDef, sharedFavs, favQuestions, talk, dialog, rng, onComplete);
        }
    }

    private static void PlayHerQuestion(
        RogueRunState run,
        UiDoll targetDoll,
        UiDoll oppositeDoll,
        GirlDefinition targetDef,
        TalkManager talk,
        DialogManager dialog,
        System.Random rng,
        Action<bool> onComplete)
    {
        oppositeDoll?.SetFocus(false, 0.5f);

        var qIdx = rng.Next(targetDef.herQuestions.Count);
        var herQuestion = targetDef.herQuestions[qIdx];

        void ShowQuestion()
        {
            void OnQuestionDone(UiDoll _)
            {
                targetDoll.DialogLineCompleteEvent -= OnQuestionDone;

                var options = new List<string>();
                var playerGender = Game.Persistence?.playerFile?.settingGender ?? SettingGender.MALE;
                for (var i = 0; i < herQuestion.answers.Count; i++)
                {
                    var ans = herQuestion.answers[i];
                    options.Add(ans.hasAlt && playerGender == SettingGender.FEMALE ? ans.answerTextAlt : ans.answerText);
                }

                void OnAnswerPicked()
                {
                    dialog.DialogOptionSelectedEvent -= OnAnswerPicked;
                    targetDoll.isDialogBoxLocked = false;

                    var selected = dialog.selectedDialogOptionIndex;
                    var correct = selected <= 0;
                    var favId = AffectionTypeToRelativeId(targetDef.favoriteAffectionType);
                    RogueRunManager.ApplyTalk(run, favId, correct);

                    if (correct)
                    {
                        SpawnFavoriteEnergyParticle(run, targetDoll, targetDef.favoriteAffectionType);
                        PlayTriggerWithFallback(
                            targetDoll,
                            talk.dtHerQuestionGoodResponse,
                            targetDef == talk.telepathGirlDefinition ? -1 : qIdx,
                            () =>
                            {
                                oppositeDoll?.SetFocus(true, 0.5f);
                                onComplete?.Invoke(true);
                            });
                    }
                    else
                    {
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Manager.Ui.sfxReject, targetDoll.pauseDefinition);
                        var badIdx = selected >= 0 && selected < herQuestion.answers.Count
                            ? herQuestion.answers[selected].responseIndex
                            : -1;
                        PlayTriggerWithFallback(
                            targetDoll,
                            talk.dtHerQuestionBadResponse,
                            targetDef == talk.telepathGirlDefinition ? -1 : badIdx,
                            () =>
                            {
                                oppositeDoll?.SetFocus(true, 0.5f);
                                onComplete?.Invoke(false);
                            });
                    }
                }

                dialog.DialogOptionSelectedEvent += OnAnswerPicked;
                dialog.ShowDialogOptions(options, true, true);
            }

            targetDoll.DialogLineCompleteEvent += OnQuestionDone;
            targetDoll.isDialogBoxLocked = true;
            if (!TryReadTrigger(targetDoll, talk.dtHerQuestion, qIdx))
            {
                OnQuestionDone(targetDoll);
            }
        }

        void OnIntroDone(UiDoll _)
        {
            targetDoll.DialogLineCompleteEvent -= OnIntroDone;
            ShowQuestion();
        }

        targetDoll.DialogLineCompleteEvent += OnIntroDone;
        if (!TryReadTrigger(targetDoll, talk.dtHerQuestionIntro, -1))
        {
            targetDoll.DialogLineCompleteEvent -= OnIntroDone;
            ShowQuestion();
        }
    }

    private static bool HasValidFavResponseLine(TalkManager talk, RelativeId girlId, RelativeId questionId, out int lineIndex)
    {
        lineIndex = -1;
        if (talk?.dtFavQuestionResponse == null || ModInterface.Data == null) return false;
        if (!ExpandedQuestionDefinition.DialogTriggerIndexes.TryGetIndex(questionId, out lineIndex)) return false;

        if (!talk.dtFavQuestionResponse.GetExpansion().TryGetLineSet(talk.dtFavQuestionResponse, girlId, out var lineSet)
            || lineSet?.dialogLines == null
            || lineIndex < 0
            || lineIndex >= lineSet.dialogLines.Count
            || lineSet.dialogLines[lineIndex] == null)
        {
            return false;
        }

        return true;
    }

    private static void PlayFavoriteQuestion(
        RogueRunState run,
        UiDoll targetDoll,
        UiDoll oppositeDoll,
        GirlDefinition targetDef,
        GirlDefinition oppositeDef,
        List<(RelativeId QuestionId, RelativeId AnswerId)> sharedFavs,
        List<QuestionDefinition> favQuestions,
        TalkManager talk,
        DialogManager dialog,
        System.Random rng,
        Action<bool> onComplete)
    {
        var targetGirlId = targetDef.ModId();
        var targetFavs = targetDef.GetExpansion()?.FavQuestionIdToAnswerId;

        var validShared = new List<(RelativeId QuestionId, RelativeId AnswerId, QuestionDefinition Def)>();
        var sharedDict = new Dictionary<RelativeId, RelativeId>();
        for (var i = 0; i < sharedFavs.Count; i++)
        {
            var entry = sharedFavs[i];
            sharedDict[entry.QuestionId] = entry.AnswerId;
            var def = ModInterface.GameData?.GetQuestion(entry.QuestionId);
            if (def != null && HasValidFavResponseLine(talk, targetGirlId, entry.QuestionId, out _))
            {
                validShared.Add((entry.QuestionId, entry.AnswerId, def));
            }
        }

        if (validShared.Count == 0 || targetFavs == null)
        {
            PlayHerQuestion(run, targetDoll, oppositeDoll, targetDef, talk, dialog, rng, onComplete);
            return;
        }

        var chosen = validShared[rng.Next(validShared.Count)];
        var chosenDef = chosen.Def;

        // Only pick decoys that targetDef actually knows and has a valid dtFavQuestionResponse line for
        var decoys = new List<QuestionDefinition>();
        foreach (var qId in targetFavs.Keys)
        {
            if (sharedDict.ContainsKey(qId)) continue;
            var q = ModInterface.GameData?.GetQuestion(qId);
            if (q != null && HasValidFavResponseLine(talk, targetGirlId, qId, out _))
            {
                decoys.Add(q);
            }
        }

        var optionInfos = new List<DialogOptionInfo>();
        for (var d = 0; d < 2 && decoys.Count > 0; d++)
        {
            var pick = rng.Next(decoys.Count);
            var q = decoys[pick];
            decoys.RemoveAt(pick);
            optionInfos.Add(new DialogOptionInfo(q.questionText, q.id));
        }
        optionInfos.Add(new DialogOptionInfo(chosenDef.questionText, chosenDef.id));

        void OnIntroDone(UiDoll _)
        {
            targetDoll.DialogLineCompleteEvent -= OnIntroDone;

            void OnOptionSelected()
            {
                dialog.DialogOptionSelectedEvent -= OnOptionSelected;
                targetDoll.isDialogBoxLocked = false;

                var pickedRuntimeQId = dialog.selectedDialogOptionIndex;
                var pickedQuestionId = RelativeId.Default;
                var hasId = ModInterface.Data != null
                    && ModInterface.Data.TryGetDataId(GameDataType.Question, pickedRuntimeQId, out pickedQuestionId);
                var pickedQ = hasId ? ModInterface.GameData?.GetQuestion(pickedQuestionId) : null;
                var correct = hasId && sharedDict.ContainsKey(pickedQuestionId);
                var favId = AffectionTypeToRelativeId(targetDef.favoriteAffectionType);
                RogueRunManager.ApplyTalk(run, favId, correct);

                if (correct)
                {
                    SpawnFavoriteEnergyParticle(run, targetDoll, targetDef.favoriteAffectionType);
                }
                else
                {
                    Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Manager.Ui.sfxReject, targetDoll.pauseDefinition);
                }

                var responseLineIndex = -1;
                if (hasId)
                {
                    HasValidFavResponseLine(talk, targetGirlId, pickedQuestionId, out responseLineIndex);
                }

                ModInterface.Log.Message(
                    $"RogueDate: FavQuestion selected runtimeId={pickedRuntimeQId}, relId={pickedQuestionId}, " +
                    $"name={(pickedQ != null ? pickedQ.questionName : "null")}, lineIndex={responseLineIndex}, correct={correct}");

                PlayTriggerWithFallback(targetDoll, talk.dtFavQuestionResponse, responseLineIndex, () =>
                {
                    if (correct && oppositeDoll != null && talk.dtFavQuestionAgreement != null && pickedQ != null)
                    {
                        var answerLookup = pickedQ.GetExpansion()?.AnswerLookup;
                        var oppId = oppositeDef != null ? oppositeDef.ModId() : RelativeId.Default;
                        if (answerLookup != null
                            && sharedDict.TryGetValue(pickedQuestionId, out var ansId)
                            && answerLookup.TryGetIndex(ansId, out var respIdx)
                            && talk.dtFavQuestionAgreement.GetExpansion().TryGetLineSet(talk.dtFavQuestionAgreement, oppId, out var agreeSet)
                            && agreeSet?.dialogLines != null
                            && agreeSet.dialogLines.Count > 0)
                        {
                            var safeAgreeIdx = (respIdx >= 0 && respIdx < agreeSet.dialogLines.Count && agreeSet.dialogLines[respIdx] != null)
                                ? respIdx
                                : 0;
                            PlayTriggerWithFallback(oppositeDoll, talk.dtFavQuestionAgreement, safeAgreeIdx, () => onComplete?.Invoke(true));
                            return;
                        }
                    }

                    onComplete?.Invoke(correct);
                });
            }

            dialog.DialogOptionSelectedEvent += OnOptionSelected;
            dialog.ShowDialogOptions(optionInfos, true, true);
        }

        targetDoll.DialogLineCompleteEvent += OnIntroDone;
        targetDoll.isDialogBoxLocked = true;
        if (!TryReadTrigger(targetDoll, talk.dtFavQuestionIntro, -1))
        {
            targetDoll.DialogLineCompleteEvent -= OnIntroDone;
            OnIntroDone(targetDoll);
        }
    }

    private static void SpawnFavoriteEnergyParticle(RogueRunState run, UiDoll targetDoll, PuzzleAffectionType affectionType)
    {
        if (targetDoll == null) return;

        var tokenDef = Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.AFFECTION, affectionType);
        var prefab = Game.Session?.Talk?.energyTrailPrefab ?? Game.Session?.Puzzle?.puzzleGrid?.energyTrailPrefab;
        if (tokenDef?.energyDefinition == null || prefab == null) return;

        var trail = UnityEngine.Object.Instantiate(prefab);
        trail.effectsContainerIndex = 1;
        F_DYNAMIC_END_POS?.SetValue(trail, true);
        F_END_OFFSET?.SetValue(trail, Vector3.zero);

        var targetGirlId = targetDoll.girlDefinition != null ? targetDoll.girlDefinition.ModId() : RelativeId.Default;
        var favId = AffectionTypeToRelativeId(affectionType);
        var gain = RogueRunManager.GetTokenStatGain(run, StatGainSources.Talk, favId, targetGirlId, 1);
        var startPos = new Vector3(Screen.width * 0.5f, Screen.height * 0.42f, 0f);
        var traitName = RogueShopGenerator.GetTokenDisplayName(favId);
        trail.Init(EnergyTrailFormat.FULL, tokenDef.energyDefinition, startPos, targetDoll, $"+{gain} {traitName}");

        if (Game.Session?.Talk?.sfxTalkReward != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Session.Talk.sfxTalkReward, targetDoll.pauseDefinition);
        }
        if (Game.Session?.Gift?.sfxResourceFlourish != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Session.Gift.sfxResourceFlourish, targetDoll.pauseDefinition);
        }
    }

    /// <summary>
    /// Plays the tail dialog lines of a drafted baggage item's cutscene: every dialog step strictly
    /// after the last player choice step (<see cref="CutsceneStepType.DIALOG_OPTIONS"/>), playing only
    /// dialog lines/triggers and skipping all other cutscene steps.
    /// </summary>
    public static void PlayBaggageTailLines(UiDoll targetDoll, ItemDefinition baggageItemDef, Action onComplete)
    {
        if (RogueSaveManager.SaveData.SkipCutscenes)
        {
            onComplete?.Invoke();
            return;
        }

        var steps = baggageItemDef?.cutsceneDefinition?.steps;
        if (targetDoll == null || steps == null || steps.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        var lastChoiceIndex = -1;
        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i] != null && steps[i].stepType == CutsceneStepType.DIALOG_OPTIONS)
            {
                lastChoiceIndex = i;
            }
        }

        var dialogSteps = new List<CutsceneStepSubDefinition>();
        for (var i = lastChoiceIndex + 1; i < steps.Count; i++)
        {
            var step = steps[i];
            if (step == null || step.skipStep) continue;
            if (step.stepType == CutsceneStepType.DIALOG_LINE && step.dialogLine != null)
            {
                dialogSteps.Add(step);
            }
            else if (step.stepType == CutsceneStepType.DIALOG_TRIGGER && step.dialogTriggerDefinition != null)
            {
                dialogSteps.Add(step);
            }
        }

        if (dialogSteps.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        var idx = 0;
        void PlayNext()
        {
            if (idx >= dialogSteps.Count)
            {
                onComplete?.Invoke();
                return;
            }

            var step = dialogSteps[idx++];
            void OnDone(UiDoll _)
            {
                targetDoll.DialogLineCompleteEvent -= OnDone;
                PlayNext();
            }

            targetDoll.DialogLineCompleteEvent += OnDone;
            if (step.stepType == CutsceneStepType.DIALOG_LINE)
            {
                targetDoll.ReadDialogLine(step.dialogLine, DialogLineFormat.ACTIVE, -1);
            }
            else
            {
                targetDoll.ReadDialogTrigger(step.dialogTriggerDefinition, DialogLineFormat.ACTIVE, -1);
            }
        }

        PlayNext();
    }

    private static bool TryReadTrigger(UiDoll doll, DialogTriggerDefinition dt, int stepIndex)
    {
        if (doll?.girlDefinition == null || dt == null) return false;
        doll.ReadDialogTrigger(dt, DialogLineFormat.ACTIVE, stepIndex);
        return true;
    }

    private static void PlayTriggerWithFallback(UiDoll doll, DialogTriggerDefinition dt, int stepIndex, Action done)
    {
        if (doll == null || dt == null)
        {
            done?.Invoke();
            return;
        }

        void OnLineDone(UiDoll _)
        {
            doll.DialogLineCompleteEvent -= OnLineDone;
            done?.Invoke();
        }

        doll.DialogLineCompleteEvent += OnLineDone;
        doll.ReadDialogTrigger(dt, DialogLineFormat.ACTIVE, stepIndex);
    }
}
