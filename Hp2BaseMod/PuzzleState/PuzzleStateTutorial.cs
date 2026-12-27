// Hp2BaseMod 2026, By OneSuchKeeper

using System.Collections.Generic;
using System.Linq;

namespace Hp2BaseMod;

/// <summary>
/// The tutorial date, played at the tutorial location (the date the old <c>PuzzleStatus.IsTutorial</c> was about). It is set up and styled like a
/// normal date, but it is scripted: it cannot fail, the player's moves and gifts are limited to what the current tutorial step expects,
/// and it pays out a fixed round of seeds. This is the only place that knows what a tutorial is.
/// </summary>
public sealed class PuzzleStateTutorial(IGameStateLocation owner) : PuzzleStateNormal(owner)
{
    public new class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new PuzzleStateTutorial(gameState);
    }

    private static readonly RelativeId[] REWARD_AFFECTIONS =
    [
        PuzzleAffectionId.Talent,
        PuzzleAffectionId.Flirtation,
        PuzzleAffectionId.Romance,
        PuzzleAffectionId.Sexuality,
    ];

    private int _rewardAffectionIndex;
    private bool _hasSavedTutorialProgress;
    private int _savedTutorialProgress;
    private bool _hasSavedGridDimensions;
    private int _savedGridCols;
    private int _savedGridRows;
    private int? _savedGridColsOverride;
    private int? _savedGridRowsOverride;

    // The scripted layout of the grid, one column per row of the string. 0 is an empty slot.
    private const string PRELOADED_TOKENS = "9,7,1,2,5,2,6,4,1,1,9|8,6,8,4,1,8,8,8,8,3,8,6,3,6,2|5,4,7,4,8,7,1|2,1,5,7,2,5,8,9|3,6,3,7,9,2,5,4,3,5|5,3,5,4,1,6,2,9,3,4|9,6,3,1,8,5,1,7|6,1,4,2,4,5,7,2,3,6|4,9,8,6,9,9,3,9,8,1,2";

    // The player can skip a vanilla story tutorial. Explicit PuzzleSetup launches always play the tutorial script.
    private bool Skipped => Setup == null && Game.Persistence.playerFile.GetFlagValue(Flags.SKIP_TUTORIAL) > 0;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            RestoreTutorialStateIfNeeded();
        }
        base.Dispose(disposing);
    }

    public override void OnLocationArrived(LocationArriveArgs args)
    {
        ApplyDefaultTutorialGridDimensions();

        // Tutorial scripts require Lola (left) and Kyu (right) on the default 9x7 grid.
        var left = ModInterface.GameData.GetGirl(GirlId.Lola);
        var right = ModInterface.GameData.GetGirl(GirlId.Kyu);

        if (left == null || right == null)
        {
            var tutorialPair = ModInterface.GameData.GetGirlPair(new RelativeId(-1, 25)) ?? args.girlPairDef;
            if (tutorialPair != null)
            {
                Owner.ResolveGirlDefinitions(tutorialPair, tutorialPair.introSidesFlipped, out var pairLeft, out var pairRight);
                left ??= pairLeft;
                right ??= pairRight;
            }
        }

        Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(left, right);
        if (Setup != null)
        {
            ApplySetupAfterStatusReset(roundIndex: 0);
        }
        else
        {
            Game.Session.Puzzle.puzzleStatus.PopulateAilments();
        }
    }

    public override bool TryResolveDollStyles(ResolveDollStylesArgs args)
    {
        if (ApplyConfiguredDollStyles(args, 0))
        {
            return true;
        }

        return base.TryResolveDollStyles(args);
    }

    public override void OnArrivalCompleted(ArrivalCompletedArgs args)
    {
        if (HasExplicitCutsceneOverride(PuzzleCutsceneSlot.Intro))
        {
            args.ArrivalCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Intro, Game.Session.Puzzle.cutsceneTutorialIntro);
            return;
        }

        if (args.ArrivalCutscene != null) return;

        args.ArrivalCutscene = Game.Session.Puzzle.cutsceneTutorialIntro;
    }

    // ---- puzzle lifecycle ----

    // The scripted token layout has to be in place before the grid creates its first tokens.
    public override void OnPuzzleStarting()
    {
        ApplyDefaultTutorialGridDimensions();
        base.OnPuzzleStarting();

        if (Skipped) return;

        if (Setup?.SandboxMode == true && !_hasSavedTutorialProgress)
        {
            _savedTutorialProgress = Game.Persistence.playerFile.GetFlagValue(Flags.TUTORIAL_PROGRESS);
            _hasSavedTutorialProgress = true;
        }

        Game.Persistence.playerFile.SetFlagValue(Flags.TUTORIAL_PROGRESS, 0);

        var preloadedTokens = Game.Session.Puzzle.puzzleGrid.preloadedTokens;
        var columns = PRELOADED_TOKENS.Split('|');
        for (int i = 0; i < columns.Length; i++)
        {
            preloadedTokens.Add(new List<TokenDefinition>());
            foreach (var entry in columns[i].Split(','))
            {
                int tokenId = StringUtils.ParseIntValue(entry);
                preloadedTokens[i].Add(tokenId > 0 ? Game.Data.Tokens.Get(tokenId) : null);
            }
        }
    }

    // The tutorial's script starts once the grid first settles.
    public override void OnPuzzleStateChanged()
    {
        if (Skipped) return;

        if (Game.Persistence.playerFile.GetFlagValue(Flags.TUTORIAL_PROGRESS) == 0
            && Game.Session.Puzzle.puzzleGrid.state == PuzzleGameState.WAITING)
        {
            Game.Persistence.playerFile.SetFlagValue(Flags.TUTORIAL_PROGRESS, 1);
            var cutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.TutorialDate, Game.Session.Puzzle.cutsceneTutorialDate);
            if (cutscene != null)
            {
                Game.Session.Cutscenes.StartCutscene(cutscene, null);
            }
        }
    }

    // The bonus round of the tutorial is played by the left girl alone. Picking by stamina would be a coin flip, both girls start it with the
    // same stamina, and the focused girl is the one the puzzle's dialog comes from.
    public override void OnNextRound()
    {
        if (Game.Session.Puzzle.puzzleStatus.bonusRound)
        {
            Game.Session.Puzzle.puzzleStatus.SetGirlFocus(false);
        }
    }

    // Round 0 of the tutorial always progresses into its sex/bonus round, even on saves where Lola & Kyu are already Lovers.
    public override void OnRoundOver(PuzzleRoundOverContext context)
    {
        var status = Game.Session.Puzzle.puzzleStatus;
        var puzzle = Game.Session.Puzzle;
        var pair = Game.Session.Location.currentGirlPair;
        var pairExp = pair?.GetExpansion();

        if (!context.RoundSucceeded || status.bonusRound)
        {
            base.OnRoundOver(context);
            return;
        }

        if (Setup?.SandboxMode == true)
        {
            context.GameOver = false;
            context.RoundOverCutscene = ResolveSetupCutscene(
                PuzzleCutsceneSlot.AttractedSuccess,
                ModInterface.GameData.GetCutscene(pairExp?.CutsceneNormalAttractedSuccessId ?? RelativeId.Default)
                    ?? puzzle.cutsceneSuccessAttracted);
            context.NewRoundCutscene = ResolveSetupCutscene(
                PuzzleCutsceneSlot.BonusNewRound,
                ModInterface.GameData.GetCutscene(pairExp?.CutsceneNormalBonusNewRoundId ?? RelativeId.Default)
                    ?? puzzle.cutsceneNewroundBonus);
            return;
        }

        base.OnRoundOver(context);
        if (context.GameOver)
        {
            context.GameOver = false;
            context.RoundOverCutscene = ResolveSetupCutscene(
                PuzzleCutsceneSlot.AttractedSuccess,
                ModInterface.GameData.GetCutscene(pairExp?.CutsceneNormalAttractedSuccessId ?? RelativeId.Default)
                    ?? puzzle.cutsceneSuccessAttracted);
            context.NewRoundCutscene = ResolveSetupCutscene(
                PuzzleCutsceneSlot.BonusNewRound,
                ModInterface.GameData.GetCutscene(pairExp?.CutsceneNormalBonusNewRoundId ?? RelativeId.Default)
                    ?? puzzle.cutsceneNewroundBonus);
        }
    }

    // The tutorial goes on to the post tutorial location unless a custom setup handles completion.
    public override void OnPuzzleEnded(bool succeeded)
    {
        RestoreTutorialStateIfNeeded();
        if (HandleSetupPuzzleEnded(succeeded)) return;

        Owner.QueueTransition(new GameStateSpecial.Payload());
        Game.Session.Location.Depart(Game.Session.Puzzle.postTutorialLocationDefinition, null, false);
    }

    private void ApplyDefaultTutorialGridDimensions()
    {
        if (ModInterface.State != null)
        {
            if (!_hasSavedGridDimensions)
            {
                _savedGridCols = ModInterface.State.PuzzleGridCols;
                _savedGridRows = ModInterface.State.PuzzleGridRows;
                _savedGridColsOverride = ModInterface.State.PuzzleGridColsOverride;
                _savedGridRowsOverride = ModInterface.State.PuzzleGridRowsOverride;
                _hasSavedGridDimensions = true;
            }

            ModInterface.State.PuzzleGridCols = PuzzleManager.GRID_COLS;
            ModInterface.State.PuzzleGridRows = PuzzleManager.GRID_ROWS;
            ModInterface.State.PuzzleGridColsOverride = null;
            ModInterface.State.PuzzleGridRowsOverride = null;
        }

        if (Game.Session?.Puzzle?.puzzleGrid != null)
        {
            ExpandedUiPuzzleGrid.Get().SetDimensions(PuzzleManager.GRID_COLS, PuzzleManager.GRID_ROWS);
        }
    }

    private void RestoreTutorialStateIfNeeded()
    {
        if (_hasSavedGridDimensions)
        {
            _hasSavedGridDimensions = false;
            if (ModInterface.State != null)
            {
                ModInterface.State.PuzzleGridCols = _savedGridCols;
                ModInterface.State.PuzzleGridRows = _savedGridRows;
                ModInterface.State.PuzzleGridColsOverride = _savedGridColsOverride;
                ModInterface.State.PuzzleGridRowsOverride = _savedGridRowsOverride;
            }
        }

        if (!_hasSavedTutorialProgress) return;
        _hasSavedTutorialProgress = false;
        Game.Persistence?.playerFile?.SetFlagValue(Flags.TUTORIAL_PROGRESS, _savedTutorialProgress);
    }

    // ---- rules of play ----

    public override bool FailsWhenOutOfMoves => false;

    // a scripted puzzle has nothing to give up on
    public override bool AllowsForfeit => false;

    public override bool IsRepeatDate => false;

    // ---- the tutorial's script ----
    // What the player may do is whatever the current step of the script asks for. A player who skipped the tutorial may do anything.

    public override bool MatchesTutorialCondition(bool requireScripted) => !requireScripted || !Skipped;

    public override bool AllowsAction(PuzzleTutorialStepType action)
    {
        if (Skipped) return true;

        var step = Game.Session.Puzzle.GetTutorialStep();
        return (step.stepType == PuzzleTutorialStepType.NONE && step.alt) || step.stepType == action;
    }

    public override bool AllowsMove(UiPuzzleSlot from, UiPuzzleSlot to)
    {
        if (Skipped) return true;
        if (from == null || to == null) return false;

        var step = Game.Session.Puzzle.GetTutorialStep();
        if (step.stepType == PuzzleTutorialStepType.NONE) return step.alt;

        return step.stepType == PuzzleTutorialStepType.MATCH
            && step.fromKey == from.key
            && step.toKey.Split('|').Contains(to.key);
    }

    public override bool AllowsTokenPickup(UiPuzzleSlot slot)
    {
        if (!AllowsAction(PuzzleTutorialStepType.MATCH)) return false;
        if (Skipped) return true;

        var step = Game.Session.Puzzle.GetTutorialStep();
        return step.stepType != PuzzleTutorialStepType.MATCH || step.fromKey == slot.key;
    }

    // While the tutorial's cutscenes play, the girls stay quiet (outside of its bonus round).
    public override bool SuppressesDollDialog
        => !Skipped
        && Game.Session.Cutscenes.isCutscenePlaying
        && !Game.Session.Puzzle.puzzleStatus.bonusRound;

    public override bool AllowsGift => AllowsAction(PuzzleTutorialStepType.GIFT);

    // ---- rules of the status ----

    public override bool ChecksStaminaFreezeOnStart => false;

    // The tutorial date can never run out of moves.
    public override int MinMovesRemaining => 1;

    public override void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
    {
        affectionGoal = bonusRound ? 400 : 200;
        bonusDrainDelay = bonusRound ? 0.1f : -1f;
    }

    // The tutorial is never numbered.
    public override bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
    {
        label = default;
        return false;
    }

    // Only the left girl is in the mood after a photo.
    protected override bool BothGirlsHornyAfterPhoto => false;

    public override bool CreatesReplacementTokens => false;

    public override bool SwitchesFocusInBonusRound => false;

    // ---- rewards after the puzzle ----

    // The tutorial never unlocks styles and never pays a failure reward.
    public override bool UnlocksStylesAfterRewards => false;

    public override int GetPostRewardFruitCount(int baseFruitCount, out bool failed)
    {
        _rewardAffectionIndex = 0;
        failed = false;
        return baseFruitCount;
    }

    // The seeds cycle through the four affections, two per reward.
    public override void GetPostRewardFruits(int rewardIndex, out ItemDefinition forFocused, out ItemDefinition forUnfocused)
    {
        forFocused = ModInterface.GameData.GetAffection(REWARD_AFFECTIONS[_rewardAffectionIndex++ % REWARD_AFFECTIONS.Length]).GetRandomFruitItem();
        forUnfocused = ModInterface.GameData.GetAffection(REWARD_AFFECTIONS[_rewardAffectionIndex++ % REWARD_AFFECTIONS.Length]).GetRandomFruitItem();
    }
}