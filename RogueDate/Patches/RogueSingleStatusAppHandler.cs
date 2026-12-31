using System.Collections;
using System.IO;
using BepInEx;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.States;
using SingleCore;
using UnityEngine;

namespace RogueDate.Patches;

/// <summary>
/// Rebuilds <see cref="UiCellphoneAppStatus"/> during Rogue Date solo dates using
/// <see cref="SingleDateStatusUiHelper"/> (shared with SingleDate mod), displaying
/// centered baggage, aligned sentiment roller, single-date level hearts, and the
/// animated girl charm (with zero base-game stamina clutter).
/// </summary>
[UiHandler(typeof(UiCellphoneAppStatus))]
internal sealed partial class RogueSingleStatusAppHandler : StatusAppUiHandler
{
    private static readonly string CharmCacheDir = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME, "images");

    internal static RogueSingleStatusAppHandler ActiveHandler { get; private set; }

    private UiCellphoneAppStatus _app;
    private Coroutine _routine;
    private SingleDateStatusUiHelper _helper;

    public override int Priority => 10;

    public override bool Claim(UiCellphoneAppStatus app)
        => ModInterface.GameState.CurrentState is GameStatePuzzle puzzle
            && (puzzle.Setup?.PuzzleTypeId == PuzzleStateIds.RogueSingle
                || puzzle.Setup?.PuzzleTypeId == PuzzleStateIds.RogueBoss);

    public override void PreStart(UiCellphoneAppStatus app)
    {
        ActiveHandler = this;
        _app = app;
        if (_app != null)
        {
            _routine = _app.StartCoroutine(ApplyDeferred());
        }
    }

    public override void Start(UiCellphoneAppStatus app)
    {
        ActiveHandler = this;
        _app = app;
        ApplySingleLayout();
    }

    public override void Destroy(UiCellphoneAppStatus app)
    {
        if (ReferenceEquals(ActiveHandler, this))
        {
            ActiveHandler = null;
        }
        if (_routine != null && _app != null)
        {
            _app.StopCoroutine(_routine);
        }
        _routine = null;
        RestoreIfApplied();
        _app = null;
    }

    private IEnumerator ApplyDeferred()
    {
        yield return null;
        ApplySingleLayout();
        _routine = null;
    }

    public void ApplySingleLayout()
    {
        if (_app == null || (_helper?.IsApplied ?? false)) return;
        if (ModInterface.GameState.CurrentState is not GameStatePuzzle puzzle)
        {
            return;
        }

        var puzzleTypeId = puzzle.Setup?.PuzzleTypeId;
        var puzzleState = PuzzleStateRogueBase.ActiveInstance;
        var activeOnRight = PuzzleStateRogueSingle.PendingTargetIsRight;
        if (puzzleTypeId == PuzzleStateIds.RogueBoss)
        {
            if (puzzleState is not { IsCurrentRoundSingle: true })
            {
                RestoreIfApplied();
                return;
            }
            activeOnRight = puzzleState.SingleTargetIsRight;
        }
        else if (puzzleTypeId != PuzzleStateIds.RogueSingle)
        {
            return;
        }

        SingleGirlCharmCache.EnsureArtCollectionLoaded(CharmCacheDir);

        var status = Game.Session?.Puzzle?.puzzleStatus;
        var activeGirlDef = activeOnRight
            ? (status?.girlStatusRight?.girlDefinition ?? puzzle.Setup?.SingleGirl)
            : (status?.girlStatusLeft?.girlDefinition ?? puzzle.Setup?.SingleGirl);

        if (activeGirlDef == null) return;

        var girlId = activeGirlDef.ModId();
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var girlState = run?.GetGirl(girlId);
        var level = girlState?.RelationshipLevel ?? 0;

        _helper = new SingleDateStatusUiHelper();
        _helper.Apply(
            _app,
            activeGirlOnRight: activeOnRight,
            girlId: girlId,
            relationshipLevel: level,
            maxRelationshipLevel: 3,
            isBonusRound: status?.bonusRound ?? false,
            hideStamina: true);
    }

    public void RestoreIfApplied()
    {
        _helper?.Restore();
        _helper = null;
    }
}
