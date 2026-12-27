// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;

namespace Hp2BaseMod;

/// <summary>
/// The boss date (the boss pair, Moxie and Jewn in the base game). The puzzle is a series of rounds played by pairs of regular girls,
/// ending with the boss pair.
/// </summary>
public sealed class PuzzleStateBoss(IGameStateLocation owner) : PuzzleStateBase(owner)
{
    public class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new PuzzleStateBoss(gameState);
    }

    // the base game's cap on regular girls (4 rounds of 2) before the boss round
    private const int MaxRegularGirls = 8;

    public override void OnLocationArrived(LocationArriveArgs args)
    {
        if (Setup?.Pairs != null && Setup.Pairs.Count > 0)
        {
            var customGirls = new List<GirlDefinition>(Setup.Pairs.Count * 2);
            foreach (var entry in Setup.Pairs)
            {
                if (entry == null) continue;
                entry.ResolveGirls(out var left, out var right);
                if (left != null && right != null)
                {
                    customGirls.Add(left);
                    customGirls.Add(right);
                }
            }

            if (customGirls.Count >= 2)
            {
                Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(customGirls);
                ApplySetupAfterStatusReset(roundIndex: 0);
                ModInterface.Log.Message($"Boss date (custom): {Setup.Pairs.Count} pair(s) configured");
                return;
            }
        }

        var bossPair = args.girlPairDef;
        var girls = PuzzleGirlPool.GetMetRegularGirls();
        ListUtils.ShuffleList(girls);

        // Rounds take girls two at a time and the boss pair must be the final round, so the regular girls have to come in pairs.
        var regularCount = Math.Min(girls.Count, MaxRegularGirls);
        regularCount -= regularCount % 2;
        girls.RemoveRange(regularCount, girls.Count - regularCount);

        // Reset only builds a BOSS status for more than 2 girls, so there must be at least 2 regular girls besides the boss pair.
        PuzzleGirlPool.PadToAtLeast(girls, 2, "Boss date");

        girls.Add(bossPair.girlDefinitionOne);
        girls.Add(bossPair.girlDefinitionTwo);

        Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(girls);
        if (Setup != null)
        {
            ApplySetupAfterStatusReset(roundIndex: 0);
        }
        else
        {
            Game.Session.Puzzle.puzzleStatus.PopulateAilments();
        }

        ModInterface.Log.Message($"Boss date: {girls.Count - 2} regular girls + the boss pair");
    }

    public override void OnArrivalCompleted(ArrivalCompletedArgs args)
    {
        if (HasExplicitCutsceneOverride(PuzzleCutsceneSlot.Intro))
        {
            args.ArrivalCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Intro, Game.Session.Puzzle.cutsceneIntro);
            return;
        }

        // The boss intro cutscenes are normally queued by the location's arrive bundles. The generic date intro is the base game's fallback.
        if (args.ArrivalCutscene != null)
        {
            ModInterface.Log.Message("Boss date: arrival cutscene was queued by a bundle");
            return;
        }

        ModInterface.Log.Message("Boss date: no arrival cutscene was queued, using the generic date intro");
        args.ArrivalCutscene = Game.Session.Puzzle.cutsceneIntro;
    }

    public override void OnLocationSettled(LocationSettledArgs args)
    {
        ModInterface.Log.Message("GameState.Puzzle (boss): starting puzzle");
        Game.Session.Puzzle.StartPuzzle();
    }

    // The dolls of a boss date hold the status girls with the boss pair as their soul girls. The generic pair based styling would apply
    // the boss pair's styles to the wrong girls, so keep what the base game loaded.
    public override bool TryResolveDollStyles(ResolveDollStylesArgs args)
    {
        var roundIdx = Game.Session?.Puzzle?.puzzleStatus?.roundIndex ?? 0;
        return ApplyConfiguredDollStyles(args, roundIdx) || true;
    }

    // ---- rules of the status ----

    // Three times the moves of a date: the pairs play one after the other on a single supply.
    private static readonly int[] _initialMoves = [120, 100, 80];
    private static readonly int[] _maxMoves = [140, 120, 100];

    public override int GetInitialMoves(SettingDifficulty difficulty)
        => _initialMoves[(int)(Setup?.DifficultyOverride ?? difficulty)];

    public override int GetMaxMoves(SettingDifficulty difficulty)
        => ApplyMaxMovesSetup(_maxMoves[(int)(Setup?.DifficultyOverride ?? difficulty)]);

    public override bool PopulatesRandomAilments => true;

    // The last pair, the boss pair, plays the bonus round.
    public override bool IsBonusRound(int roundIndex, int girlsRemaining)
        => Setup?.ForceBonusRound == true || girlsRemaining <= 2;

    public override PuzzleStatusType ConditionDateType => PuzzleStatusType.BOSS;

    public override void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
    {
        if (Setup?.AffectionGoalOverride is int customGoal && !bonusRound)
        {
            affectionGoal = Math.Max(1, customGoal);
            bonusDrainDelay = -1f;
            return;
        }

        affectionGoal = bonusRound ? 1000 : 5000;
        bonusDrainDelay = bonusRound ? 0.04f : -1f;
    }

    public override bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
    {
        var status = Game.Session.Puzzle.puzzleStatus;
        var totalRegularRounds = Setup?.Pairs != null && Setup.Pairs.Count > 1
            ? Setup.Pairs.Count - 1
            : 4;
        label = new PuzzleHeaderLabel(
            PuzzleHeaderIcon.Daytime,
            status.bonusRound ? "BONUS" : $"ROUND {status.roundIndex + 1}/{totalRegularRounds}");
        return true;
    }

    // ---- puzzle lifecycle ----

    public override void OnRoundOver(PuzzleRoundOverContext context)
    {
        var playerFile = Game.Persistence.playerFile;
        var status = Game.Session.Puzzle.puzzleStatus;
        var sandbox = Setup?.SandboxMode == true;

        if (context.RoundSucceeded)
        {
            if (status.bonusRound)
            {
                // the boss pair's own round: beating it ends the puzzle and saves the story
                context.RoundOverCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.BossBonusSuccess, Game.Session.Puzzle.cutsceneSuccessBonus);
                if (!sandbox)
                {
                    if (playerFile.storyProgress <= PlayerFile.STORY_PROGRESS_NYMPHOJINN_FUCKED)
                    {
                        playerFile.storyProgress = PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING;
                    }

                    if (playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING)
                    {
                        Game.Manager.Platform.UnlockAchievement("savior", true);
                        if (playerFile.settingDifficulty == SettingDifficulty.HARD)
                        {
                            Game.Manager.Platform.UnlockAchievement("super_savior", true);
                        }
                    }
                }
            }
            else
            {
                // another round follows; the last pair in the list is the boss pair, which plays the bonus round
                context.RoundOverCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.BossSuccess, Game.Session.Puzzle.cutsceneSuccessBoss);
                context.NewRoundCutscene = status.girlListCount <= 2
                    ? ResolveSetupCutscene(PuzzleCutsceneSlot.BossBonusNewRound, Game.Session.Puzzle.cutsceneNewroundBossBonus)
                    : ResolveSetupCutscene(PuzzleCutsceneSlot.BossNewRound, Game.Session.Puzzle.cutsceneNewroundBoss);
                context.GameOver = false;
            }
        }
        else
        {
            if (HasExplicitCutsceneOverride(PuzzleCutsceneSlot.Failure))
            {
                context.RoundOverCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Failure, context.RoundOverCutscene);
            }

            if (!sandbox && playerFile.storyProgress < PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING && playerFile.GetFlagValue(Flags.NYMPHOJINN_FAILURE) < 0)
            {
                playerFile.SetFlagValue(Flags.NYMPHOJINN_FAILURE, 0);
            }
        }
    }

    // Every round of a boss date, the bonus round included, is played by a new pair of dolls.
    public override void OnNextRound()
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (Setup != null && status != null && !status.bonusRound)
        {
            ApplySetupAfterStatusReset(status.roundIndex);
        }

        base.OnNextRound();

        if (Game.Session.Puzzle.puzzleStatus.bonusRound)
        {
            Game.Session.Location.ResetDolls(false);
        }
    }

    public override int GetPostRewardFruitCount(int baseFruitCount, out bool failed)
    {
        if (Setup?.SandboxMode == true)
        {
            failed = false;
            return 0;
        }

        return base.GetPostRewardFruitCount(baseFruitCount, out failed);
    }

    // A win at the end of the story goes to the post boss location, anything else back to the hub.
    public override void OnPuzzleEnded(bool succeeded)
    {
        if (HandleSetupPuzzleEnded(succeeded)) return;
        var playerFile = Game.Persistence.playerFile;
        var toPostBoss = succeeded
            && (playerFile.storyProgress == PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING || playerFile.GetFlagValue(Flags.KYU_HOLE_SELECTION) < 0);

        if (toPostBoss)
        {
            Owner.QueueTransition(new GameStateSpecial.Payload());
            Game.Session.Location.Depart(Game.Session.Puzzle.postBossLocationDefinition, null, false);
        }
        else
        {
            Owner.QueueTransition(new GameStateHub.Payload());
            Game.Session.Location.Depart(Game.Session.Hub.hubLocationDefinition, null, false);
        }
    }
}