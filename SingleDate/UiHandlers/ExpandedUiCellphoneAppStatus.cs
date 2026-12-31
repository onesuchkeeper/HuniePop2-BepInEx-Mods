using System.Collections;
using Hp2BaseMod;
using SingleCore;
using UnityEngine;

namespace SingleDate;

/// <summary>
/// Rebuilds the cellphone's status app for a single date using <see cref="SingleDateStatusUiHelper"/>
/// shared with RogueDate. Nothing changes on double dates.
/// </summary>
[UiHandler(typeof(UiCellphoneAppStatus))]
internal partial class UiCellphoneAppStatusUiHandler : StatusAppUiHandler
{
    private enum HandlerState
    {
        None,
        Running,
        Applied,
        Destroyed
    }

    private HandlerState _state = HandlerState.None;
    private Coroutine _routine;
    private SingleDateStatusUiHelper _helper;

    public override int Priority => 10;

    public override bool Claim(UiCellphoneAppStatus app) => State.IsSingleDate;

    public override void PreStart(UiCellphoneAppStatus app)
    {
        if (_state != HandlerState.None || _core == null) return;

        _state = HandlerState.Running;
        _routine = _core.StartCoroutine(Pipeline());
    }

    public override void Destroy(UiCellphoneAppStatus app)
    {
        if (_state == HandlerState.Destroyed) return;

        _state = HandlerState.Destroyed;
        if (_routine != null)
        {
            _core?.StopCoroutine(_routine);
            _routine = null;
        }

        _helper?.Restore();
        _helper = null;
    }

    private IEnumerator Pipeline()
    {
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        yield return null;

        if (_state != HandlerState.Running) yield break;

        _state = HandlerState.Applied;
        Apply();
    }

    private void Apply()
    {
        if (!State.IsSingleDate || _core == null) return;
        ModInterface.Log.Message("Using single date UiCellphoneAppStatus");

        var girlDef = Game.Session?.Puzzle?.puzzleStatus?.girlStatusRight?.girlDefinition;
        if (girlDef == null) return;

        var girlId = ModInterface.Data.GetDataId(GameDataType.Girl, girlDef.id);
        var saveGirl = State.SaveFile.GetGirl(girlId);
        var level = saveGirl?.RelationshipLevel ?? 0;
        var maxLevel = Plugin.MaxSingleGirlRelationshipLevel.Value;
        var isBonusRound = Game.Session?.Puzzle?.puzzleStatus?.bonusRound ?? false;
        var hideStamina = ModInterface.GameState.CurrentState.Id == GameStateId.Puzzle;

        _helper = new SingleDateStatusUiHelper();
        _helper.Apply(
            _core,
            activeGirlOnRight: true,
            girlId: girlId,
            relationshipLevel: level,
            maxRelationshipLevel: maxLevel,
            isBonusRound: isBonusRound,
            hideStamina: hideStamina,
            charmSpriteOverride: UiPrefabs.GetCharmSprite(girlId));
    }
}
