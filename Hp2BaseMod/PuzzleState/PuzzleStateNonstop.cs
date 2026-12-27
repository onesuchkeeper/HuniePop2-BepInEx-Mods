// Hp2BaseMod 2026, By OneSuchKeeper


using System.Collections.Generic;
using UnityEngine;

namespace Hp2BaseMod;

/// <summary>
/// The non-stop date (the hub's non-stop option): no girl pair, a status made of the whole pool of regular girls. Each round takes two
/// of them from the first half of the list and moves them to the back, so unlike the boss date the pool needs no particular size.
/// </summary>
public sealed class PuzzleStateNonstop(IGameStateLocation owner) : PuzzleStateBase(owner)
{
    public class Factory : IPuzzleStateFactory
    {
        public IFullPuzzleState Create(IGameStateLocation gameState) => new PuzzleStateNonstop(gameState);
    }

    // Reset only builds a NONSTOP status for more than 2 girls.
    private const int MinimumGirls = 3;

    public override void OnLocationArrived(LocationArriveArgs args)
    {
        if (Setup?.GirlPool != null && Setup.GirlPool.Count > 0)
        {
            var pool = new List<GirlDefinition>(Setup.GirlPool.Count);
            foreach (var girl in Setup.GirlPool)
            {
                if (girl != null && !pool.Contains(girl))
                {
                    pool.Add(girl);
                }
            }

            if (pool.Count >= 2)
            {
                ListUtils.ShuffleList(pool);
                Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(pool);
                ApplySetupAfterStatusReset(roundIndex: 0);
                ModInterface.Log.Message($"Non-stop (custom pool): {pool.Count} girls configured");
                return;
            }
        }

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
                ModInterface.Log.Message($"Non-stop (custom): {Setup.Pairs.Count} pair(s) configured");
                return;
            }
        }

        var girls = PuzzleGirlPool.GetMetRegularGirls();
        PuzzleGirlPool.PadToAtLeast(girls, MinimumGirls, "Non-stop");
        ListUtils.ShuffleList(girls);

        Game.Session.Puzzle.puzzleStatus.GetExpansion().Reset(girls);
        if (Setup != null)
        {
            ApplySetupAfterStatusReset(roundIndex: 0);
        }
        else
        {
            Game.Session.Puzzle.puzzleStatus.PopulateAilments();
        }

        ModInterface.Log.Message($"Non-stop: {girls.Count} girls in the pool");
    }

    public override void OnLocationSettled(LocationSettledArgs args)
    {
        ModInterface.Log.Message("GameState.Puzzle (non-stop): starting puzzle");
        Game.Session.Puzzle.StartPuzzle();
    }

    public override bool TryResolveDollStyles(ResolveDollStylesArgs args)
    {
        var roundIdx = Game.Session?.Puzzle?.puzzleStatus?.roundIndex ?? 0;
        return ApplyConfiguredDollStyles(args, roundIdx) || base.TryResolveDollStyles(args);
    }

    public override void OnNextRound()
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (Setup != null && status != null && !status.bonusRound)
        {
            ApplySetupAfterStatusReset(status.roundIndex);
        }

        base.OnNextRound();
    }

    // ---- rules of the status ----

    private static readonly int[] _initialMoves = [12, 10, 8];

    public override int GetInitialMoves(SettingDifficulty difficulty)
        => _initialMoves[(int)(Setup?.DifficultyOverride ?? difficulty)];

    // Moves do not cap: the rounds are long.
    public override int GetMaxMoves(SettingDifficulty difficulty)
        => ApplyMaxMovesSetup(999);

    public override bool PopulatesRandomAilments => true;

    // There is no bonus round, only more rounds.
    public override bool IsBonusRound(int roundIndex, int girlsRemaining) => false;

    public override PuzzleStatusType ConditionDateType => PuzzleStatusType.NONSTOP;

    // Two girls come from the first half of the pool, and go to the back of it.
    // When custom pairs were supplied, keep each pair intact and cycle in order.
    public override void TakeRoundGirls(List<GirlDefinition> girlList, GirlDefinition[] roundGirls)
    {
        if (Setup?.Pairs != null && Setup.Pairs.Count > 0 && girlList.Count >= 2)
        {
            for (int i = 0; i < roundGirls.Length; i++)
            {
                roundGirls[i] = girlList[0];
                girlList.Add(girlList[0]);
                girlList.RemoveAt(0);
            }
            return;
        }

        for (int i = 0; i < roundGirls.Length; i++)
        {
            int index = Random.Range(0, Mathf.RoundToInt(girlList.Count * 0.5f));
            roundGirls[i] = girlList[index];
            girlList.Add(girlList[index]);
            girlList.RemoveAt(index);
        }
    }

    // Each round asks for 250 more than the last.
    public override void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay)
    {
        affectionGoal = Setup?.AffectionGoalOverride is int customGoal
            ? System.Math.Max(1, customGoal)
            : 250 + 250 * roundIndex;
        bonusDrainDelay = -1f;
    }

    public override bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
    {
        label = new PuzzleHeaderLabel(PuzzleHeaderIcon.Round, "ROUND #" + (Game.Session.Puzzle.puzzleStatus.roundIndex + 1));
        return true;
    }

    // Each cleared round unlocks the styles the girls wore.
    public override bool UnlocksStylesAfterRoundClear => !(Setup?.SandboxMode ?? false);

    // ---- puzzle lifecycle ----

    // Winning a round starts the next one, with no end in sight. Losing ends it, and the rounds played are the player's record.
    public override void OnRoundOver(PuzzleRoundOverContext context)
    {
        var puzzle = Game.Session.Puzzle;
        var status = puzzle.puzzleStatus;

        if (context.RoundSucceeded)
        {
            context.RoundOverCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.NonstopSuccess, puzzle.cutsceneSuccessNonstop);
            context.NewRoundCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.NonstopNewRound, puzzle.cutsceneNewroundNonstop);
            context.GameOver = false;
            return;
        }

        if (HasExplicitCutsceneOverride(PuzzleCutsceneSlot.Failure))
        {
            context.RoundOverCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Failure, context.RoundOverCutscene);
        }
        else if (status.roundIndex > 0)
        {
            context.RoundOverCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Success, puzzle.cutsceneSuccess);
        }

        var playerFile = Game.Persistence.playerFile;
        if (!(Setup?.SandboxMode ?? false) && status.roundIndex > playerFile.nonstopDateCount)
        {
            playerFile.nonstopDateCount = status.roundIndex;
            if (playerFile.nonstopDateCount >= 8)
            {
                Game.Manager.Platform.UnlockAchievement("non_stop_novice", true);
                if (playerFile.nonstopDateCount >= 16)
                {
                    Game.Manager.Platform.UnlockAchievement("non_stop_ninja", true);
                }
            }
        }
    }

    // A finished non-stop date always goes back to the hub unless a custom setup specifies otherwise.
    public override void OnPuzzleEnded(bool succeeded)
    {
        if (HandleSetupPuzzleEnded(succeeded)) return;

        Owner.QueueTransition(new GameStateHub.Payload());
        Game.Session.Location.Depart(Game.Session.Hub.hubLocationDefinition, null, false);
    }

    // ---- rewards after the puzzle ----

    // The pool pays out by how many rounds were played.
    public override int GetPostRewardFruitCount(int baseFruitCount, out bool failed)
    {
        failed = false;
        if (Setup?.SandboxMode == true) return 0;

        var fruitCount = 0;
        var perRound = 2;
        for (var i = 0; i < Game.Session.Puzzle.puzzleStatus.roundIndex; i++)
        {
            if (i % 2 == 0 && i > 0)
            {
                perRound += 2;
            }

            fruitCount += perRound;
        }

        return fruitCount * 2;
    }

    // Any fruit, one at a time, alternating between the focused girl and the other.
    public override void GetPostRewardFruits(int rewardIndex, out ItemDefinition forFocused, out ItemDefinition forUnfocused)
    {
        var fruit = ModInterface.GameData.GetRandomFruit();

        forFocused = rewardIndex % 2 == 0 ? fruit : null;
        forUnfocused = rewardIndex % 2 == 0 ? null : fruit;
    }
}