// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using Hp2BaseMod.GameDataInfo;

namespace Hp2BaseMod;

/// <summary>
/// The rules every kind of puzzle starts from. The defaults are a date's, except where a kind has nothing to do (no doll styling, no
/// style unlocks); a kind overrides only what is unique to it. What a round ending does and where a finished puzzle leads
/// have no sensible default, so every kind has to say.
/// </summary>
public abstract class PuzzleStateBase(IGameStateLocation owner) : IFullPuzzleState
{
    public virtual bool? LockedAltGirlFocus => Setup?.LockedAltGirlFocus;

    protected PuzzleSetup Setup => (Owner as GameStatePuzzle)?.Setup;

    protected SettingDifficulty EffectiveDifficulty
        => Setup?.DifficultyOverride ?? Game.Persistence.playerFile.settingDifficulty;

    protected IGameStateLocation Owner { get; } = owner;
    private bool _disposed = false;
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;

        if (disposing)
        {
            Setup?.RestoreTemporaryOverrides();
        }

        //unmanaged
    }

    ///<inheritdoc/>
    public abstract void OnLocationArrived(LocationArriveArgs args);

    protected CutsceneDefinition ResolveSetupCutscene(PuzzleCutsceneSlot slot, CutsceneDefinition defaultCutscene)
        => Setup != null ? Setup.ResolveCutscene(slot, defaultCutscene) : defaultCutscene;

    protected bool HasExplicitCutsceneOverride(PuzzleCutsceneSlot slot)
        => Setup?.HasCutsceneOverride(slot) == true;

    ///<inheritdoc/>
    public virtual void OnArrivalCompleted(ArrivalCompletedArgs args)
    {
        if (HasExplicitCutsceneOverride(PuzzleCutsceneSlot.Intro))
        {
            args.ArrivalCutscene = ResolveSetupCutscene(PuzzleCutsceneSlot.Intro, Game.Session.Puzzle.cutsceneIntro);
            return;
        }

        if (args.ArrivalCutscene != null) return;

        args.ArrivalCutscene = Game.Session.Puzzle.cutsceneIntro;
    }

    ///<inheritdoc/>
    public virtual void OnLocationSettled(LocationSettledArgs args)
    {
        ModInterface.Log.Message("GameState.Puzzle: settled - starting puzzle");
        Game.Session.Puzzle.StartPuzzle();
    }

    // Nothing to style by default, keep what the base game loaded.
    public virtual bool TryResolveDollStyles(ResolveDollStylesArgs args) => true;

    ///<inheritdoc/>
    public virtual void OnDeactivated() { }

    ///<inheritdoc/>
    public virtual void OnPuzzleStarting()
    {
        ApplySetupDateGifts(Game.Session?.Puzzle?.puzzleStatus?.roundIndex ?? 0);
    }

    ///<inheritdoc/>
    public abstract void OnRoundOver(PuzzleRoundOverContext context);

    ///<inheritdoc/>
    public virtual void OnNextRound()
    {
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (status != null && !status.bonusRound)
        {
            ApplySetupDateGifts(status.roundIndex);
        }
    }

    ///<inheritdoc/>
    public virtual void OnPuzzleStateChanged() { }

    ///<inheritdoc/>
    public abstract void OnPuzzleEnded(bool succeeded);

    // The numbers of a normal date, indexed by difficulty (EASY, NORMAL, HARD).
    private static readonly int[] _initialMoves = [30, 25, 20];
    private static readonly int[] _maxMoves = [35, 30, 25];

    ///<inheritdoc/>
    public virtual int GetInitialMoves(SettingDifficulty difficulty)
        => _initialMoves[(int)(Setup?.DifficultyOverride ?? difficulty)];

    ///<inheritdoc/>
    public virtual int GetMaxMoves(SettingDifficulty difficulty)
        => ApplyMaxMovesSetup(_maxMoves[(int)(Setup?.DifficultyOverride ?? difficulty)]);

    protected int ApplyMaxMovesSetup(int baseMaxMoves)
        => Setup?.StartingMovesOverride is int startMoves
            ? Math.Max(baseMaxMoves, startMoves)
            : baseMaxMoves;

    protected void ApplySetupAfterStatusReset(int roundIndex = 0)
    {
        var setup = Setup;
        if (setup == null) return;

        var status = Game.Session.Puzzle.puzzleStatus;
        if (status == null || status.isEmpty) return;

        setup.ApplyTemporaryOverrides(Game.Persistence.playerFile, Game.Session.Location.currentGirlPair);

        if (roundIndex == 0 && setup.StartingMovesOverride.HasValue)
        {
            status.movesRemaining = Math.Max(0, setup.StartingMovesOverride.Value);
        }

        ApplySideSetup(status.girlStatusLeft, isRightSide: false, roundIndex);
        ApplySideSetup(status.girlStatusRight, isRightSide: true, roundIndex);
    }

    private void ApplySideSetup(PuzzleStatusGirl girlStatus, bool isRightSide, int roundIndex)
    {
        if (girlStatus == null) return;

        var setup = Setup;
        var charSetup = setup?.GetCharacterSetup(girlStatus.girlDefinition, isRightSide, roundIndex);

        if (charSetup != null)
        {
            if (charSetup.StartingStamina.HasValue)
            {
                girlStatus.stamina = charSetup.StartingStamina.Value;
            }

            if (charSetup.InitialPassion > 0)
            {
                girlStatus.passion = charSetup.InitialPassion;
            }

            if (charSetup.InitialSentiment > 0)
            {
                girlStatus.sentiment = charSetup.InitialSentiment;
            }
        }

        ApplyConfiguredAilments(girlStatus, charSetup, setup);
    }

    private void ApplyConfiguredAilments(PuzzleStatusGirl girlStatus, PuzzleCharacterSetup charSetup, PuzzleSetup setup)
    {
        var fileGirl = girlStatus.playerFileGirl;
        setup?.TrackFileGirlForRestore(fileGirl);

        girlStatus.ailments.Clear();

        var ailments = PuzzleSetup.ResolveAilmentDefinitions(
            girlStatus.girlDefinition,
            fileGirl?.learnedBaggage,
            fileGirl?.activeBaggageIndex ?? 0,
            charSetup,
            EffectiveDifficulty);

        foreach (var ailmentDef in ailments)
        {
            if (ailmentDef != null)
            {
                girlStatus.ailments.Add(new Ailment(ailmentDef));
            }
        }

        if (!(setup?.SandboxMode ?? false)
            && (charSetup?.BaggageMode ?? PuzzleBaggageMode.Default) == PuzzleBaggageMode.Default
            && fileGirl != null)
        {
            fileGirl.activeBaggageIndex = fileGirl.learnedBaggage.Count > 0
                ? UnityEngine.Random.Range(0, fileGirl.learnedBaggage.Count)
                : 0;
        }
    }

    protected void ApplySetupDateGifts(int roundIndex = 0)
    {
        var setup = Setup;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (setup == null || status == null || status.isEmpty) return;

        ApplySideDateGifts(status.girlStatusLeft, isRightSide: false, roundIndex);
        ApplySideDateGifts(status.girlStatusRight, isRightSide: true, roundIndex);
    }

    private void ApplySideDateGifts(PuzzleStatusGirl girlStatus, bool isRightSide, int roundIndex)
    {
        if (girlStatus == null) return;
        var charSetup = Setup?.GetCharacterSetup(girlStatus.girlDefinition, isRightSide, roundIndex);
        if (charSetup == null || !charSetup.OverrideInventoryItems) return;

        girlStatus.dateGifts.Clear();
        if (charSetup.InventoryItems == null) return;

        for (int i = 0; i < charSetup.InventoryItems.Count && i < PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT; i++)
        {
            var item = charSetup.InventoryItems[i];
            if (item != null)
            {
                girlStatus.dateGifts.Add(new PuzzleStatusDateGift(item));
            }
        }
    }

    protected bool ApplyConfiguredDollStyles(ResolveDollStylesArgs args, int roundIndex = 0)
    {
        var setup = Setup;
        if (setup == null) return false;

        var status = Game.Session.Puzzle.puzzleStatus;
        var leftGirl = status.girlStatusLeft?.girlDefinition;
        var rightGirl = status.girlStatusRight?.girlDefinition;
        var leftFile = status.girlStatusLeft?.playerFileGirl;
        var rightFile = status.girlStatusRight?.playerFileGirl;

        var leftSetup = setup.GetCharacterSetup(leftGirl, isRightSide: false, roundIndex);
        var rightSetup = setup.GetCharacterSetup(rightGirl, isRightSide: true, roundIndex);

        var leftMode = leftSetup?.StyleMode ?? PuzzleStyleMode.Auto;
        var rightMode = rightSetup?.StyleMode ?? PuzzleStyleMode.Auto;

        if (args.GirlPair != null
            && leftMode == PuzzleStyleMode.Auto
            && rightMode == PuzzleStyleMode.Auto
            && !setup.GetEffectiveRelationshipStatus(roundIndex).HasValue
            && !setup.ForceSexDate
            && !setup.ForceBonusRound)
        {
            return false;
        }

        var playerPair = args.GirlPair != null
            ? Game.Persistence.playerFile.GetPlayerFileGirlPair(args.GirlPair)
            : null;

        ApplySideDollStyle(leftGirl, leftFile, leftSetup, leftMode, isRightSide: false, args, playerPair, roundIndex, Game.Session.gameCanvas.dollLeft);
        ApplySideDollStyle(rightGirl, rightFile, rightSetup, rightMode, isRightSide: true, args, playerPair, roundIndex, Game.Session.gameCanvas.dollRight);

        return true;
    }

    private void ApplySideDollStyle(
        GirlDefinition girlDef,
        PlayerFileGirl fileGirl,
        PuzzleCharacterSetup charSetup,
        PuzzleStyleMode mode,
        bool isRightSide,
        ResolveDollStylesArgs args,
        PlayerFileGirlPair playerPair,
        int roundIndex,
        UiDoll doll)
    {
        if (girlDef == null || doll == null) return;

        var style = ResolveCharacterStyle(
            charSetup,
            isRightSide,
            girlDef,
            fileGirl,
            args.GirlPair,
            playerPair,
            args.Location,
            args.SidesFlipped,
            roundIndex,
            out var isCutsceneStyle);

        if (mode == PuzzleStyleMode.Auto)
        {
            style = Owner.ApplyStyleOverride(girlDef, args.Location, style, isCutsceneStyle);
        }

        Owner.ApplyStyleToDoll(style, doll, girlDef);
    }

    private GirlStyleInfo ResolveCharacterStyle(
        PuzzleCharacterSetup charSetup,
        bool isRightSide,
        GirlDefinition girlDef,
        PlayerFileGirl fileGirl,
        GirlPairDefinition pair,
        PlayerFileGirlPair playerPair,
        LocationDefinition location,
        bool sidesFlipped,
        int roundIndex,
        out bool isCutsceneStyle)
    {
        isCutsceneStyle = false;
        var mode = charSetup?.StyleMode ?? PuzzleStyleMode.Auto;

        switch (mode)
        {
            case PuzzleStyleMode.FileWardrobe:
                return fileGirl != null ? Owner.BuildStyleFromFile(fileGirl) : null;

            case PuzzleStyleMode.LocationDefault:
                return ResolveLocationStyleForGirl(girlDef, location);

            case PuzzleStyleMode.SexStyle:
                return ResolvePairSexStyle(pair, isRightSide, sidesFlipped) ?? new GirlStyleInfo(StyleId.Sexy);

            case PuzzleStyleMode.Custom:
                return new GirlStyleInfo
                {
                    OutfitId = charSetup?.CustomOutfitId,
                    HairstyleId = charSetup?.CustomHairstyleId
                };

            case PuzzleStyleMode.Auto:
            default:
                var effectiveRel = Setup?.GetEffectiveRelationshipStatus(roundIndex) ?? playerPair?.relationshipType;
                if (pair != null && effectiveRel == GirlPairRelationshipType.UNKNOWN)
                {
                    var (mLeft, mRight, cutsceneStyle) = Owner.ResolveMeetingStyles(pair, sidesFlipped);
                    isCutsceneStyle = cutsceneStyle;
                    return isRightSide ? mRight : mLeft;
                }

                var isScheduledSex = pair != null
                    && effectiveRel == GirlPairRelationshipType.ATTRACTED
                    && Game.Persistence.playerFile.daytimeElapsed % 4 == (int)pair.sexDaytime;

                if (isScheduledSex || (pair != null && (Setup?.ForceSexDate == true || Setup?.ForceBonusRound == true)))
                {
                    var sexStyle = ResolvePairSexStyle(pair, isRightSide, sidesFlipped);
                    if (sexStyle != null) return sexStyle;
                }

                if (fileGirl != null && fileGirl.stylesOnDates)
                {
                    return Owner.BuildStyleFromFile(fileGirl);
                }

                return ResolveLocationStyleForGirl(girlDef, location);
        }
    }

    private static GirlStyleInfo ResolvePairSexStyle(GirlPairDefinition pair, bool isRightSide, bool sidesFlipped)
    {
        var pairStyle = pair?.GetExpansion()?.PairStyle;
        if (pairStyle == null) return null;

        var style = isRightSide
            ? (sidesFlipped ? pairStyle.SexGirlOne : pairStyle.SexGirlTwo)
            : (sidesFlipped ? pairStyle.SexGirlTwo : pairStyle.SexGirlOne);

        if (style == null) return null;
        if (style.OutfitId == RelativeId.Default && style.HairstyleId == RelativeId.Default) return null;
        return style;
    }

    private static GirlStyleInfo ResolveLocationStyleForGirl(GirlDefinition girlDef, LocationDefinition location)
    {
        if (girlDef == null || location == null) return null;

        if (ModInterface.Data.TryGetDataId(GameDataType.Location, location.id, out var locationId))
        {
            var body = girlDef.GetExpansion()?.GetCurrentBody();
            if (body != null && body.LocationIdToOutfitId.TryGetValue(locationId, out var style))
            {
                return style;
            }
        }

        var defaultStyle = location.GetExpansion()?.DefaultStyle;
        return defaultStyle.HasValue ? new GirlStyleInfo(defaultStyle.Value) : null;
    }

    protected bool HandleSetupPuzzleEnded(bool succeeded)
    {
        var setup = Setup;
        if (setup == null) return false;

        setup.RestoreTemporaryOverrides();

        if (setup.OnPuzzleEnded != null)
        {
            setup.OnPuzzleEnded(succeeded);
            return true;
        }

        if (setup.ReturnLocation != null && (setup.ReturnStatePayload != null || setup.ReturnGirlPair != null))
        {
            var payload = setup.ReturnStatePayload ?? new GameStateSim.Payload(setup.ReturnGirlPair.ModId());
            Owner.QueueTransition(payload);
            Game.Session.Location.Depart(setup.ReturnLocation, setup.ReturnGirlPair, setup.ReturnSidesFlipped);
            return true;
        }

        return false;
    }

    ///<inheritdoc/>
    public virtual int MinMovesRemaining => 0;

    ///<inheritdoc/>
    public virtual bool ChecksStaminaFreezeOnStart => false;

    ///<inheritdoc/>
    public virtual bool PopulatesRandomAilments => false;

    ///<inheritdoc/>
    public abstract bool IsBonusRound(int roundIndex, int girlsRemaining);

    // The next two girls in line play, and leave the line.
    public virtual void TakeRoundGirls(List<GirlDefinition> girlList, GirlDefinition[] roundGirls)
    {
        for (int i = 0; i < roundGirls.Length; i++)
        {
            roundGirls[i] = girlList[0];
            girlList.RemoveAt(0);
        }
    }

    ///<inheritdoc/>
    public abstract void GetRoundGoal(int roundIndex, bool bonusRound, out int affectionGoal, out float bonusDrainDelay);

    ///<inheritdoc/>
    public abstract PuzzleStatusType ConditionDateType { get; }

    ///<inheritdoc/>
    public virtual bool MatchesTutorialCondition(bool requireScripted) => false;

    ///<inheritdoc/>
    public virtual bool FailsWhenOutOfMoves => true;

    ///<inheritdoc/>
    public virtual bool AllowsAction(PuzzleTutorialStepType action) => true;

    ///<inheritdoc/>
    public virtual bool AllowsTokenPickup(UiPuzzleSlot slot) => true;

    ///<inheritdoc/>
    public virtual bool SuppressesDollDialog => false;

    ///<inheritdoc/>
    public virtual bool TryGetHeaderLabel(out PuzzleHeaderLabel label)
    {
        label = default;
        return false;
    }

    /// <summary>
    /// Whether both girls are in the mood after the photo window closes. The tutorial only has the left one.
    /// </summary>
    protected virtual bool BothGirlsHornyAfterPhoto => true;

    ///<inheritdoc/>
    public virtual void OnPhotoWindowClosed()
    {
        var canvas = Game.Session.gameCanvas;
        canvas.dollLeft.StopDialogLine(true, false);
        canvas.dollRight.StopDialogLine(true, false);
        canvas.dollLeft.ClearMood();
        canvas.dollRight.ClearMood();
        canvas.dollLeft.ChangeExpression(GirlExpressionType.HORNY, false);
        if (BothGirlsHornyAfterPhoto)
        {
            canvas.dollRight.ChangeExpression(GirlExpressionType.HORNY, false);
        }

        canvas.header.Refresh(false);
    }

    ///<inheritdoc/>
    public virtual bool AllowsMove(UiPuzzleSlot from, UiPuzzleSlot to) => true;

    ///<inheritdoc/>
    public virtual bool AllowsGift => true;

    ///<inheritdoc/>
    public virtual bool AllowsForfeit => true;

    ///<inheritdoc/>
    public virtual bool CreatesReplacementTokens => true;

    ///<inheritdoc/>
    public virtual bool SwitchesFocusInBonusRound => true;

    ///<inheritdoc/>
    public virtual bool IsRepeatDate => false;

    ///<inheritdoc/>
    public virtual bool UnlocksStylesAfterRewards => false;

    ///<inheritdoc/>
    public virtual bool UnlocksStylesAfterRoundClear => false;

    ///<inheritdoc/>
    public virtual int GetPostRewardFruitCount(int baseFruitCount, out bool failed)
    {
        failed = false;
        return baseFruitCount;
    }

    ///<inheritdoc/>
    public virtual void GetPostRewardFruits(int rewardIndex, out ItemDefinition forFocused, out ItemDefinition forUnfocused)
    {
        // each girl's own fruit
        var status = Game.Session.Puzzle.puzzleStatus;
        forFocused = status.girlStatusFocused.girlDefinition.GetExpansion().GetRandomFruit();
        forUnfocused = status.girlStatusUnfocused.girlDefinition.GetExpansion().GetRandomFruit();
    }
}