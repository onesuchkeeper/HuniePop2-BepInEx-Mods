using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hp2BaseMod.Extension;

namespace Hp2BaseMod;

[Expansion(typeof(TalkManager))]
public partial class ExpandedTalkManager
{
    private ITalkTopicHandler _activeTopicHandler;
    private TalkTopicContext _activeTopicContext;

    /// <summary>
    /// Advances the active talk sequence by one step. Intended for <see cref="ITalkTopicHandler"/> callbacks.
    /// </summary>
    public void AdvanceTalkStep() => TalkStep();

    /// <summary>
    /// Ends the active talk sequence and clears any active <see cref="ITalkTopicHandler"/>.
    /// </summary>
    public void EndTalk()
    {
        _activeTopicHandler = null;
        _activeTopicContext = null;
        TalkEnd();
    }

    [HarmonyPatch(typeof(TalkManager))]
    private static class Patch
    {
        [HarmonyPatch("TalkStep")]
        [HarmonyPrefix]
        private static bool TalkStep(TalkManager __instance)
            => ExpandedTalkManager.Get(__instance).TalkStep_Prefix();

        [HarmonyPatch(nameof(TalkManager.TalkWith))]
        [HarmonyPrefix]
        private static bool TalkWith(TalkManager __instance, int dollIndex)
        {
            ModInterface.Events.NotifyPreTalkWith(__instance, dollIndex);
            return ExpandedTalkManager.Get(__instance).TalkWith_Prefix(dollIndex);
        }

        [HarmonyPatch(nameof(TalkManager.TalkWith))]
        [HarmonyPostfix]
        private static void TalkWith_Postfix(TalkManager __instance, int dollIndex)
            => ModInterface.Events.NotifyPostTalkWith(__instance, dollIndex);

        [HarmonyPatch("ReceiveFruitFromGirl")]
        [HarmonyPrefix]
        private static bool ReceiveFruitFromGirl(TalkManager __instance, UiDoll fruitDoll, bool silent)
            => ExpandedTalkManager.Get(__instance).ReceiveFruitFromGirl_Prefix(fruitDoll, silent);
    }

    private bool ReceiveFruitFromGirl_Prefix(UiDoll fruitDoll, bool silent)
    {
        var randomFruit = fruitDoll.girlDefinition.GetExpansion().GetRandomFruit();

        if (randomFruit == null)
        {
            ModInterface.Log.Error("FRUIT WAS NULL");
            return false;
        }

        var affection = randomFruit.GetExpansion().Affection;
        if (affection == null)
        {
            ModInterface.Log.Error("AFFECTION WAS NULL");
            return false;
        }

        Game.Persistence.playerFile.AddFruitCount(affection.FruitId, 1);

        UnityEngine.Object.Instantiate(_core.energyTrailPrefab).Init(EnergyTrailFormat.START_AND_END, randomFruit.energyDefinition, randomFruit, fruitDoll, "+1 " + StringUtils.Titleize(affection.Name) + " Seed");
        if (!silent)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Session.Gift.sfxFruitReward, fruitDoll.pauseDefinition).audioSource.pitch = 1.2f;
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Session.Gift.sfxFruitPop, fruitDoll.pauseDefinition).audioSource.pitch = UnityEngine.Random.Range(0.75f, 1.5f);
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Session.Gift.sfxResourceFlourish, fruitDoll.pauseDefinition);
        }
        return false;
    }

    private bool TalkWith_Prefix(int dollIndex)
    {
        if (Game.Session.Location.currentGirlPair == null) return false;

        _girlPair = Game.Session.Location.currentGirlPair;
        _fileGirlPair = Game.Persistence.playerFile.GetPlayerFileGirlPair(Game.Session.Location.currentGirlPair);
        var altGirl = dollIndex > 0;
        _altGirl = altGirl;
        var statusGirl = Game.Session.Puzzle.puzzleStatus.GetStatusGirl(altGirl);
        _statusGirl = statusGirl;
        _oppositeStatusGirl = Game.Session.Puzzle.puzzleStatus.GetStatusGirl(!altGirl);
        var targetDoll = Game.Session.gameCanvas.GetDoll(altGirl);
        _targetDoll = targetDoll;
        _oppositeDoll = Game.Session.gameCanvas.GetDoll(!altGirl);
        var targetDef = targetDoll.girlDefinition;
        var targetDefExp = targetDef.GetExpansion();
        var fileGirl = Game.Persistence.playerFile.GetPlayerFileGirl(targetDef);
        _fileGirl = fileGirl;
        _oppositeFileGirl = Game.Persistence.playerFile.GetPlayerFileGirl(_oppositeDoll.girlDefinition);
        Game.Session.Puzzle.puzzleStatus.SetGirlFocus(altGirl);

        if (statusGirl.stamina < 2)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Manager.Ui.sfxReject, targetDoll.pauseDefinition);
            if (Game.Manager.Windows.IsWindowActive(null, true, false))
            {
                Game.Manager.Windows.ShowWindow(Game.Session.Location.actionBubblesWindow, true);
                Game.Manager.Windows.HideWindow();
            }
            return false;
        }

        _activeTopicHandler = (targetDefExp.TalkHandler as ITalkTopicSelector)?.SelectTopic(fileGirl);
        if (_activeTopicHandler != null)
        {
            _activeTopicContext = new TalkTopicContext(
                _core,
                this,
                _girlPair,
                _fileGirlPair,
                statusGirl,
                _oppositeStatusGirl,
                targetDoll,
                _oppositeDoll,
                fileGirl,
                _oppositeFileGirl,
                altGirl);
            _talkType = TalkWithType.FAVORITE_QUESTION;
        }
        else
        {
            _activeTopicContext = null;
            _talkType = targetDefExp.TalkHandler.SelectTalkType(fileGirl);
        }

        _isTalking = true;
        _talkStepIndex = -1;
        var grantsPoints = _activeTopicHandler != null
            ? _activeTopicHandler.GrantsRelationshipPoints
            : _talkType != TalkWithType.BAGGAGE_CONVO;
        if (grantsPoints)
        {
            Game.Persistence.playerFile.relationshipPoints += 2;
            statusGirl.playerFileGirl.relationshipPoints += 2;
        }

        var puzzleStatusExp = Game.Session.Puzzle.puzzleStatus.GetExpansion();

        puzzleStatusExp.AddResourceValue(PuzzleResourceId.Stamina, -2, altGirl);
        if (Game.Session.Puzzle.puzzleStatus.movesRemaining < Game.Session.Puzzle.puzzleStatus.maxMovesRemaining)
        {
            puzzleStatusExp.AddResourceValue(PuzzleResourceId.Moves, 1, altGirl);
            var movesResource = Game.Data.Tokens.GetByResourceType(PuzzleResourceType.MOVES);

            var splashText = movesResource.GetExpansion().PuzzleResource.GetLabelText(1).splashText;

            UnityEngine.Object.Instantiate(_core.energyTrailPrefab).Init(EnergyTrailFormat.START_AND_END, movesResource.energyDefinition, null, targetDoll, splashText);
            Game.Manager.Audio.Play(AudioCategory.SOUND, _core.sfxTalkReward, targetDoll.pauseDefinition);
        }

        Game.Session.Puzzle.puzzleStatus.CheckChanges();
        Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Session.Gift.sfxResourceFlourish, targetDoll.pauseDefinition);

        if (Game.Manager.Windows.IsWindowActive(null, true, false))
        {
            Game.Manager.Windows.HideWindow();
        }

        _activeTopicHandler?.Start(_activeTopicContext);
        TalkStep();
        return false;
    }

    private bool TalkStep_Prefix()
    {
        var nextIndex = _talkStepIndex + 1;
        if (_activeTopicHandler != null)
        {
            _talkStepIndex = nextIndex;
            if (!_activeTopicHandler.TryAdvanceStep(_activeTopicContext, nextIndex))
            {
                EndTalk();
            }
            return false;
        }
        switch (_talkType)
        {
            case TalkWithType.FAVORITE_QUESTION:
                ModInterface.Log.Message($"FAVORITE_QUESTION {nextIndex}");
                switch (nextIndex)
                {
                    case 1:
                        _talkStepIndex = nextIndex;
                        FavoriteQuestionShowOptions();
                        return false;
                    case 2:
                        _talkStepIndex = nextIndex;
                        FavoriteQuestionHandleSelection();
                        return false;
                    case 3:
                        _talkStepIndex = nextIndex;
                        FavoriteQuestionResponse();
                        return false;
                }
                break;
            case TalkWithType.BAGGAGE_CONVO:
                switch (nextIndex)
                {
                    case 0:
                        _talkStepIndex = nextIndex;
                        BaggageConvoStart();
                        return false;
                    case 1:
                        _talkStepIndex = nextIndex;
                        BaggageConvoCleanup();
                        return false;
                }
                break;
        }

        return true;
    }

    private void BaggageConvoStart()
    {
        _oppositeDoll.SetFocus(false, 0.5f);
        var itemDefinition = _statusGirl.girlDefinition.GetExpansion().TalkHandler.GetBaggageItem(_statusGirl.playerFileGirl);
        if (itemDefinition != null)
        {
            _statusGirl.playerFileGirl.LearnBaggage(itemDefinition);

            // [FIX] Subscribe to CutsceneCompleteEvent before starting cutscene.
            // When a baggage cutscene has 0 steps (or completes synchronously in 0 frames),
            // StartCutscene fires CutsceneCompleteEvent IMMEDIATELY inside the StartCutscene call stack.
            // OnCutsceneComplete_Hook will handle deferring TalkStep until window animations conclude.
            Game.Session.Cutscenes.CutsceneCompleteEvent += OnCutsceneComplete_Hook;
            Game.Session.Cutscenes.StartCutscene(_core.baggageWrapCutsceneDef, itemDefinition.cutsceneDefinition);
            return;
        }

        TalkStep();
    }

    private void BaggageConvoCleanup()
    {
        _oppositeDoll.SetFocus(true, 0.5f);

        // [FIX] Prevent WindowManager re-entrancy / desync.
        // If actionBubblesWindow is currently in the middle of hiding from TalkWith(),
        // calling TalkEnd() immediately would trigger WindowManager.ShowWindow(actionBubblesWindow, true),
        // adding actionBubblesWindow to _windowQueue while it is still assigned to _currentWindow.
        // This causes actionBubblesWindow to re-open automatically on hide completion and corrupts window state.
        // By waiting for WindowHiddenEvent, we ensure actionBubblesWindow finishes hiding before TalkEnd re-opens it.
        // Only wait when that window is actually mid-hide. A window that is showing or fully shown must NOT
        // delay us (the base game continues immediately and ShowWindow(..., true) simply queues).
        if (IsWindowHiding(Game.Session.Location.actionBubblesWindow))
        {
            ModInterface.Log.Message("[TalkDbg] BaggageConvoCleanup: actionBubblesWindow is hiding, deferring TalkEnd");
            WindowManager.WindowManagerDelegate onWindowHidden = null;
            onWindowHidden = () =>
            {
                Game.Manager.Windows.WindowHiddenEvent -= onWindowHidden;
                TalkEnd();
            };
            Game.Manager.Windows.WindowHiddenEvent += onWindowHidden;
        }
        else
        {
            TalkEnd();
        }
    }

    /// <summary>
    /// The opposite girl's answer to a favorite question. A single date has one real girl, the other side is a girl with no data
    /// (Nobody) whose doll has no girl loaded, so the girl is read from the puzzle status, which is built from the pair. That girl has
    /// no answers, so she neither reacts nor gives a seed.
    /// </summary>
    private bool TryGetOppositeFavAnswer(RelativeId questionId, out RelativeId answerId)
    {
        answerId = default;

        var oppositeDef = _oppositeStatusGirl?.girlDefinition ?? _oppositeDoll.girlDefinition;
        if (oppositeDef == null) return false;

        var favAnswers = oppositeDef.GetExpansion().FavQuestionIdToAnswerId;
        return favAnswers != null && favAnswers.TryGetValue(questionId, out answerId);
    }

    private void FavoriteQuestionResponse()
    {
        var girl = _fileGirl.girlDefinition;
        var oppositeDoll = _oppositeDoll;
        var selectedQuestionId = ModInterface.Data.GetDataId(GameDataType.Question, Game.Session.Dialog.selectedDialogOptionIndex);
        var selectedQuestion = ModInterface.GameData.GetQuestion(selectedQuestionId);

        var args = new TalkFavQuestionResponseArgs()
        {
            OtherGirlResponds = TryGetOppositeFavAnswer(selectedQuestionId, out var oppositeAnswer)
                && oppositeAnswer == girl.GetExpansion().FavQuestionIdToAnswerId[selectedQuestionId]
        };

        ModInterface.Events.NotifyFavQuestionResponse(args);

        if (args.OtherGirlResponds)
        {
            _oppositeFileGirl.LearnFavAnswer(selectedQuestion);
            _fileGirlPair.LearnFavAnswer(selectedQuestion);
            m_ReceiveFruitFromGirl.Invoke(_core, [oppositeDoll, false]);
            oppositeDoll.DialogLineCompleteEvent += OnDialogLineComplete_Hook;
            oppositeDoll.ReadDialogTrigger(_core.dtFavQuestionAgreement, DialogLineFormat.ACTIVE, selectedQuestion.GetExpansion().AnswerLookup[oppositeAnswer]);
        }
        else
        {
            TalkStep();
        }
    }

    private void FavoriteQuestionHandleSelection()
    {
        var fileGirl = _fileGirl;
        var targetDoll = _targetDoll;
        var girl = fileGirl.girlDefinition;
        var girlId = ModInterface.Data.GetDataId(GameDataType.Girl, girl.id);

        var selectedQuestionId = ModInterface.Data.GetDataId(GameDataType.Question, Game.Session.Dialog.selectedDialogOptionIndex);
        var selectedQuestion = ModInterface.GameData.GetQuestion(selectedQuestionId);

        _questionPool.Clear();

        fileGirl.LearnFavAnswer(selectedQuestion);

        if (TryGetOppositeFavAnswer(selectedQuestionId, out var oppositeAnswer)
            && oppositeAnswer == girl.GetExpansion().FavQuestionIdToAnswerId[selectedQuestionId])
        {
            m_ReceiveFruitFromGirl.Invoke(_core, [targetDoll, false]);
        }
        else
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Manager.Ui.sfxReject, targetDoll.pauseDefinition);
        }

        if (!_core.dtFavQuestionResponse.GetExpansion().TryGetLineSet(_core.dtFavQuestionResponse, girlId, out var lineSet))
        {
            ModInterface.Log.Error($"Failed to find favorite question response DT set for girl {girlId}");
            m_OnDialogLineComplete.Invoke(_core, [targetDoll]);
            return;
        }

        var girlIndex = ExpandedGirlDefinition.DialogTriggerIndexes[ModInterface.Data.GetDataId(GameDataType.Girl, fileGirl.girlDefinition.id)];
        var lineIndex = ExpandedQuestionDefinition.DialogTriggerIndexes[ModInterface.Data.GetDataId(GameDataType.Question, selectedQuestion.id)];

        targetDoll.DialogLineCompleteEvent += OnDialogLineComplete_Hook;
        targetDoll.ReadDialogTrigger(_core.dtFavQuestionResponse, DialogLineFormat.ACTIVE, lineIndex);
    }

    private void FavoriteQuestionShowOptions()
    {
        ModInterface.Log.Message();
        var fileGirl = f_fileGirl.GetValue<PlayerFileGirl>(_core);
        var girl = fileGirl.girlDefinition;
        var girlId = ModInterface.Data.GetDataId(GameDataType.Girl, girl.id);
        ModInterface.Log.Message($"Target girl: {girl.girlName}");

        var questionPool = f_questionPool.GetValue<List<QuestionDefinition>>(_core);
        var targetGirlQuestions = girl.GetExpansion().FavQuestionIdToAnswerId.Keys.Select(ModInterface.GameData.GetQuestion);
        questionPool.Clear();
        questionPool.AddRange(targetGirlQuestions);

        var girlPair = f_girlPair.GetValue<GirlPairDefinition>(_core);
        var pairGirls = girlPair.GetExpansion().GetGirls();

        var commonQuestions = new HashSet<int>();
        if (pairGirls.Count >= 2)
        {
            var firstFavs = pairGirls[0].GetExpansion().FavQuestionIdToAnswerId;
            foreach (var entry in firstFavs)
            {
                var allAgree = true;
                for (var i = 1; i < pairGirls.Count; i++)
                {
                    var otherFavs = pairGirls[i].GetExpansion().FavQuestionIdToAnswerId;
                    if (!otherFavs.TryGetValue(entry.Key, out var value) || value != entry.Value)
                    {
                        allAgree = false;
                        break;
                    }
                }

                if (allAgree)
                {
                    commonQuestions.Add(ModInterface.Data.GetRuntimeDataId(GameDataType.Question, entry.Key));
                }
            }
        }
        ModInterface.Log.Message("common questions: " + string.Join(", ", commonQuestions));
        questionPool.RemoveAll(x => commonQuestions.Contains(x.id));

        // remove questions from non-special chars that don't have answers
        void RemoveInvalidAnswers(GirlDefinition def)
        {
            if (def == null || def.specialCharacter) return;

            var favQuestionIdToAnswerId = def.GetExpansion().FavQuestionIdToAnswerId;

            questionPool.RemoveAll(x =>
            {
                var questionId = ModInterface.Data.GetDataId(GameDataType.Question, x.id);
                return !favQuestionIdToAnswerId.ContainsKey(questionId);
            });
        }

        foreach (var pairGirl in pairGirls)
        {
            RemoveInvalidAnswers(pairGirl);
        }

        // if there aren't enough valid questions ask a 
        if (questionPool.Count < ModInterface.State.FavQuestionOptionCount)
        {
            questionPool.Clear();
            questionPool.AddRange(targetGirlQuestions);
            ModInterface.Log.Message($"Target girl questions: {string.Join(", ", targetGirlQuestions.Select(x => x.questionName))}");
        }

        questionPool.Shuffle();
        ModInterface.Log.Message("final question pool: " + string.Join(", ", questionPool.Select(x => x.id)));

        if (!commonQuestions.Any())
        {
            // if the pair doesn't have common questions, just take random ones
            if (questionPool.Count > ModInterface.State.FavQuestionOptionCount)
            {
                questionPool.RemoveRange(0, questionPool.Count - ModInterface.State.FavQuestionOptionCount);
            }
        }
        else if (questionPool.Count > ModInterface.State.FavQuestionOptionCount)
        {
            // prune recent questions to ensure choice count
            var fileGirlPair = f_fileGirlPair.GetValue<PlayerFileGirlPair>(_core);
            var delta = questionPool.Count - fileGirlPair.recentFavQuestions.Count - ModInterface.State.FavQuestionOptionCount;

            if (delta < 0)
            {
                fileGirlPair.recentFavQuestions.RemoveRange(0, fileGirlPair.recentFavQuestions.Count + delta);
            }

            // remove recent questions
            if (fileGirlPair.recentFavQuestions.Any())
            {
                questionPool.RemoveAll(x => fileGirlPair.recentFavQuestions.Contains(x.id));
            }

            // see if we can add a guaranteed common answer
            var validCommons = commonQuestions.Except(fileGirlPair.recentFavQuestions).ToArray();
            if (validCommons.Any())
            {
                questionPool.RemoveRange(0, questionPool.Count - (ModInterface.State.FavQuestionOptionCount - 1));
                var randomQuestion = ModInterface.GameData.GetQuestion(validCommons.GetRandom());
                questionPool.Add(randomQuestion);
                fileGirlPair.AddRecentFavQuestion(randomQuestion.id);
            }
            else
            {
                questionPool.RemoveRange(0, questionPool.Count - ModInterface.State.FavQuestionOptionCount);
            }
        }

        var options = questionPool.Select(x => new DialogOptionInfo(x.questionText, x.id)).ToList();

        Game.Session.Dialog.DialogOptionSelectedEvent += OnDialogOptionSelected_Hook;
        ModInterface.Log.Message("final option count: " + options.Count);

        if (options.Any())
        {
            Game.Session.Dialog.ShowDialogOptions(options, true, true);
        }
        else
        {
            ModInterface.Log.Warning("No question options. Skipping to step 4");
            _talkStepIndex = 3;
            TalkStep();
        }
    }

    private void OnDialogOptionSelected_Hook()
    {
        Game.Session.Dialog.DialogOptionSelectedEvent -= OnDialogOptionSelected_Hook;
        TalkStep();
    }

    private void OnDialogLineComplete_Hook(UiDoll doll)
    {
        doll.DialogLineCompleteEvent -= OnDialogLineComplete_Hook;
        TalkStep();
    }

    // [FIX] Guard cutscene completion hook against WindowManager animation desync.
    // When a cutscene finishes (synchronously or asynchronously), check if a window hide animation is in progress.
    // If so, wait for WindowHiddenEvent to fire before triggering TalkStep(), ensuring actionBubblesWindow is fully hidden.
    private void OnCutsceneComplete_Hook()
    {
        Game.Session.Cutscenes.CutsceneCompleteEvent -= OnCutsceneComplete_Hook;

        // Only wait when actionBubblesWindow is actually mid-hide (see IsWindowHiding).
        if (IsWindowHiding(Game.Session.Location.actionBubblesWindow))
        {
            ModInterface.Log.Message("[TalkDbg] OnCutsceneComplete_Hook: actionBubblesWindow is hiding, deferring TalkStep");
            WindowManager.WindowManagerDelegate onWindowHidden = null;
            onWindowHidden = () =>
            {
                Game.Manager.Windows.WindowHiddenEvent -= onWindowHidden;
                TalkStep();
            };
            Game.Manager.Windows.WindowHiddenEvent += onWindowHidden;
        }
        else
        {
            TalkStep();
        }
    }

    /// <summary>
    /// True only while the given window (or, with null, any window) is in its hide animation.
    /// IsWindowActive(null, true, true) means "a window exists in ANY state" and IsWindowActive(null, true, false)
    /// means "a window exists and is not hiding", so "exists but is not 'exists and not hiding'" is "is hiding".
    /// A window that is showing or fully shown returns false.
    /// </summary>
    private static bool IsWindowHiding(UiWindow window = null)
        => Game.Manager.Windows.IsWindowActive(window, true, true)
           && !Game.Manager.Windows.IsWindowActive(window, true, false);
}