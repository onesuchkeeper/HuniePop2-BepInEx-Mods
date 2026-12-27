using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using HarmonyLib;
using Hp2BaseMod.Extension;
using UnityEngine;

namespace Hp2BaseMod;

/// <summary>
/// Allows for additional non-stop date locations
/// by overriding the HubStep where the are handled
/// </summary>
[Expansion(typeof(HubManager))]
public partial class ExpandedHubManager
{
    [HarmonyPatch(typeof(HubManager))]
    private static class Patch
    {
        [HarmonyPatch("HubStep")]
        [HarmonyPrefix]
        public static bool HubStep_Prefix(HubManager __instance)
            => ExpandedHubManager.Get(__instance).HubStep_Prefix();

        [HarmonyPatch(typeof(HubManager), nameof(HubManager.PrepHub))]
        [HarmonyPrefix]
        public static bool PrepHub_Prefix(HubManager __instance)
            => ExpandedHubManager.Get(__instance).PrepHub_Prefix();

        [HarmonyPatch(typeof(HubManager), nameof(HubManager.StartHub))]
        [HarmonyPrefix]
        public static void StartHub_Prefix(HubManager __instance)
            => ExpandedHubManager.Get(__instance).StartHub_Prefix();

        [HarmonyPatch(nameof(HubManager.CanPause))]
        [HarmonyPrefix]
        private static bool CanPause_Prefix(HubManager __instance, out bool __result)
            => ExpandedHubManager.Get(__instance).CanPause_Prefix(out __result);

        [HarmonyPatch("OnDestroy")]
        [HarmonyPrefix]
        private static void OnDestroy_Prefix(HubManager __instance)
            => ExpandedHubManager.Get(__instance).CleanupCustomOptionState();
    }

    /// <summary>
    /// Raised when the Hub pipeline determines the next GameState to transition into upon departure.
    /// </summary>
    public event Action<IGameStatePayload> StateDeparting;

    /// <summary>
    /// Raised during <see cref="HubManager.PrepHub"/> so the active state can opt in to showing the hub menu.
    /// </summary>
    public event Action<PrepHubArgs> PrePrepHub;

    /// <summary>
    /// Raised during <see cref="HubManager.CanPause"/> so the active state can restrict pausing.
    /// </summary>
    public event Action<CanPauseArgs> QueryCanPause;

    /// <summary>
    /// Whether the hub menu was marked visible by the most recent <see cref="HubManager.PrepHub"/> call.
    /// </summary>
    public bool IsHubMenuVisible { get; private set; }

    private const HubStepType CustomOptionStepType = (HubStepType)100;
    private const int CustomOptionBaseIndex = 1000;

    private LocationDefinition[] _nonStopLocs;
    private List<HubOptionRegistration> _customOptions;
    private HubOptionRegistration _activeCustomOption;
    private HubOptionContext _activeCustomContext;
    private bool _waitingCustomOptionsHide;
    private bool _waitingCustomDialogHide;

    // Temporary tracing of the hub steps this class intercepts. Set to false once the hub flows are verified.
    private const bool DebugHubSteps = true;

    private bool CanPause_Prefix(out bool __result)
    {
        var args = new CanPauseArgs();
        QueryCanPause?.Invoke(args);
        __result = args.CanPause;
        return false;
    }

    /// <summary>
    /// Replaces the base game's PrepHub, which showed the hub's menu when the location was the hub's.
    /// States opt in via <see cref="PrePrepHub"/>.
    /// </summary>
    private bool PrepHub_Prefix()
    {
        var args = new PrepHubArgs();
        PrePrepHub?.Invoke(args);
        IsHubMenuVisible = args.ShowHubMenu;

        _core.hubMenuContainer.alpha = args.ShowHubMenu ? 1f : 0f;
        _core.hubMenuContainer.blocksRaycasts = args.ShowHubMenu;

        Game.Manager.Time.KillTween(_hubMenuTweener, false, true);
        _hubMenuShowing = false;
        _core.hubMenuCanvasGroup.alpha = 0.32f;
        _core.hubMenuCanvasGroup.blocksRaycasts = false;

        return false;
    }

    private bool HubStep_Prefix()
    {
        if (_hubBailed) return true;

        // HubManager.HubStep() does `_hubStepIndex++` as its first statement and its switch uses the incremented value.
        // A prefix runs before that increment, so the step the base is about to run is the current index + 1.
        // (Comparing the un-incremented index intercepted the wrong step: the boss date departed without StateDeparting,
        // and the non-stop options were rebuilt after the player had already chosen one.)
        var nextHubStepIndex = _hubStepIndex + 1;
        var stepType = _hubStepType;

        if (DebugHubSteps && (stepType == HubStepType.WINGS || stepType == HubStepType.NONSTOP))
        {
            ModInterface.Log.Message($"[HubDbg] HubStep {stepType} step {nextHubStepIndex}");
        }

        if (stepType == HubStepType.ROOT)
        {
            if (nextHubStepIndex == 0)
            {
                var popArgs = new PopulateHubOptionsArgs();
                ModInterface.Events.NotifyPopulateHubOptions(popArgs);
                _customOptions = popArgs.Options.Count > 0
                    ? popArgs.Options.OrderBy(x => x.Order).ToList()
                    : null;

                if (_customOptions != null && _customOptions.Count > 0)
                {
                    _hubStepIndex = nextHubStepIndex;
                    Game.Manager.Time.KillTween(_hubSequence, true, true);
                    _hubSequence = DOTween.Sequence();

                    var list = BuildRootDialogOptions(_customOptions);
                    Game.Session.Dialog.ShowDialogOptions(list, false, false);
                    Game.Session.Dialog.DialogOptionSelectedEvent += OnDialogSelected_Hook;
                    return false;
                }
            }
            else if (nextHubStepIndex == 1 && _customOptions != null)
            {
                int selected = Game.Session.Dialog.selectedDialogOptionIndex;
                if (selected >= CustomOptionBaseIndex)
                {
                    int customIdx = selected - CustomOptionBaseIndex;
                    if (customIdx >= 0 && customIdx < _customOptions.Count)
                    {
                        _hubStepIndex = nextHubStepIndex;
                        _activeCustomOption = _customOptions[customIdx];
                        m_ChangeStepType.Invoke(_core, [CustomOptionStepType]);
                        return false;
                    }
                }
            }
        }

        if (stepType == CustomOptionStepType)
        {
            HandleCustomOptionStep(nextHubStepIndex);
            return false;
        }

        if (stepType == HubStepType.WINGS && nextHubStepIndex == 2)
        {
            _hubStepIndex = nextHubStepIndex;
            Game.Manager.Time.KillTween(_hubSequence, true, true);
            _hubSequence = DOTween.Sequence();

            if (Game.Persistence.playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_VOLCANO)
            {
                Game.Persistence.playerFile.PushDaytimeTo(ClockDaytimeType.NIGHT);

                // Outer space with the boss pair is the boss DATE (a date location, so the Puzzle state), also when repeating it.
                // The volcano is the story scene that leads up to it: a special location, so the Special state. Its bundles send
                // the player on to outer space, which changes to the Puzzle state on that arrival.
                var isBossDate =  Game.Persistence.playerFile.storyProgress >= 10;
                var targetLoc = isBossDate ? _core.spaceLocationDefinition : _core.volcanoLocationDefinition;
                var targetPair = isBossDate ? Game.Session.Puzzle.bossGirlPairDefinition : null;

                StateDeparting?.Invoke(isBossDate ? new GameStatePuzzle.Payload(PuzzleStateId.Boss) : new GameStateSpecial.Payload());

                Game.Session.Location.Depart(targetLoc, targetPair);
            }
            else
            {
                m_ChangeStepType.Invoke(_core, [HubStepType.ROOT]);
            }

            return false;
        }

        // 2. Handle Non-Stop Date Steps
        if (stepType == HubStepType.NONSTOP && (nextHubStepIndex == 1 || nextHubStepIndex == 4))
        {
            _hubStepIndex = nextHubStepIndex;
            Game.Manager.Time.KillTween(_hubSequence, true, true);
            _hubSequence = DOTween.Sequence();

            switch (nextHubStepIndex)
            {
                case 1:
                    var time = (ClockDaytimeType)(Game.Persistence.playerFile.daytimeElapsed % 4);

                    var locs = Game.Data.Locations.GetAll()
                        .Where(x =>
                        {
                            var expansion = x.GetExpansion();
                            return expansion.AllowNonStop
                                && (Game.Persistence.playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING || !expansion.PostBoss)
                                && (expansion.DateTimes?.Contains(time) ?? true);
                        });

                    var locPool = locs.ToList();

                    _nonStopLocs = [
                        locPool.PopRandom(),
                        locPool.PopRandom(),
                        locPool.PopRandom(),
                    ];

                    int i = 0;
                    Game.Session.Dialog.ShowDialogOptions(_nonStopLocs.Select(x => new DialogOptionInfo(x.nonStopOptionText, i++)).Append(new DialogOptionInfo(_core.optionNonStop, 3)).ToList(), false, false);
                    Game.Session.Dialog.DialogOptionSelectedEvent += OnDialogSelected_Hook;
                    break;

                case 4:
                    if (Game.Session.Dialog.selectedDialogOptionIndex < 3)
                    {
                        // Communicate GameStateId.Puzzle for non-stop date departures
                        StateDeparting?.Invoke(new GameStatePuzzle.Payload(PuzzleStateId.Nonstop));

                        Game.Session.Location.Depart(_nonStopLocs[Game.Session.Dialog.selectedDialogOptionIndex], null, false);
                    }
                    else
                    {
                        m_ChangeStepType.Invoke(_core, [HubStepType.ROOT]);
                    }
                    break;
            }

            return false;
        }

        return true;
    }

    private void StartHub_Prefix()
    {
        CleanupCustomOptionState();
    }

    private void OnDialogSelected_Hook()
    {
        Game.Session.Dialog.DialogOptionSelectedEvent -= OnDialogSelected_Hook;
        m_OnDialogSelected.Invoke(_core, null);
    }

    private List<DialogOptionInfo> BuildRootDialogOptions(List<HubOptionRegistration> customOptions)
    {
        var list = new List<DialogOptionInfo>
        {
            new(_core.optionRootSleep[UnityEngine.Random.Range(0, _core.optionRootSleep.Count)], 0)
        };

        if (Game.Persistence.playerFile.storyProgress > 11)
        {
            list.Add(new DialogOptionInfo(_core.optionRootNymphojinn[UnityEngine.Random.Range(0, _core.optionRootNymphojinn.Count)], 1));
        }
        else if (Game.Persistence.playerFile.storyProgress > 7)
        {
            list.Add(new DialogOptionInfo(_core.optionRootNymphojinnReady, 1));
        }
        else
        {
            list.Add(new DialogOptionInfo(_core.optionRootWings[UnityEngine.Random.Range(0, _core.optionRootWings.Count)], 1));
        }

        if (Game.Persistence.playerFile.storyProgress >= 14)
        {
            list.Add(new DialogOptionInfo(_core.optionRootGauntlet[UnityEngine.Random.Range(0, _core.optionRootGauntlet.Count)], 2));
        }

        list.Add(new DialogOptionInfo(_core.optionRootWardrobe[UnityEngine.Random.Range(0, _core.optionRootWardrobe.Count)], 3));
        list.Add(new DialogOptionInfo(_core.optionRootAlbum[UnityEngine.Random.Range(0, _core.optionRootAlbum.Count)], 4));

        for (int i = 0; i < customOptions.Count; i++)
        {
            list.Add(new DialogOptionInfo(customOptions[i].Label, CustomOptionBaseIndex + i));
        }

        return list;
    }

    private void HandleCustomOptionStep(int nextHubStepIndex)
    {
        _hubStepIndex = nextHubStepIndex;
        Game.Manager.Time.KillTween(_hubSequence, true, true);
        _hubSequence = DOTween.Sequence();

        var option = _activeCustomOption;
        if (option == null)
        {
            m_ChangeStepType.Invoke(_core, [HubStepType.ROOT]);
            return;
        }

        switch (nextHubStepIndex)
        {
            case 0:
                _waitingCustomOptionsHide = true;
                Game.Manager.Windows.WindowHiddenEvent += OnCustomOptionsWindowHidden;

                if (option.DialogTrigger != null && Game.Session?.gameCanvas?.dollRight != null)
                {
                    _waitingCustomDialogHide = true;
                    Game.Session.gameCanvas.dollRight.DialogBoxHiddenEvent += OnCustomDialogBoxHidden;
                    Game.Session.gameCanvas.dollRight.ReadDialogTrigger(option.DialogTrigger, DialogLineFormat.ACTIVE, -1);
                }
                else
                {
                    _waitingCustomDialogHide = false;
                    Game.Session?.gameCanvas?.dollRight?.HideDialogBox(true);
                }
                break;

            case 1:
                if (option.HideHubStageOnOpen)
                {
                    BuildStageSlideOutSequence(_hubSequence);
                }
                else
                {
                    // Zero-duration marker to advance immediately into opening the menu
                    OpenCustomOptionMenu(option);
                    return;
                }
                break;

            case 2:
                OpenCustomOptionMenu(option);
                return;

            case 3:
                _activeCustomOption = null;
                _activeCustomContext = null;
                m_ChangeStepType.Invoke(_core, [HubStepType.ROOT]);
                return;
        }

        if (_hubSequence.Duration(true) > 0f)
        {
            _hubSequence.OnComplete(OnCustomSequenceComplete);
            Game.Manager.Time.Play(_hubSequence, _core.pauseDefinition, 0f);
        }
    }

    private void OpenCustomOptionMenu(HubOptionRegistration option)
    {
        _activeCustomContext = new HubOptionContext(this, option.HideHubStageOnOpen, option.PlayValedictionOnDepart);
        option.OnSelected?.Invoke(_activeCustomContext);
    }

    internal void CompleteCustomOption(HubOptionContext context, bool hideStage)
    {
        if (context == null || !ReferenceEquals(context, _activeCustomContext) || !context.TryMarkFinished())
        {
            return;
        }

        _activeCustomOption = null;
        _activeCustomContext = null;

        if (_hubBailed)
        {
            return;
        }

        Game.Manager.Time.KillTween(_hubSequence, true, true);
        _hubSequence = DOTween.Sequence();

        if (hideStage)
        {
            BuildStageSlideInSequence(_hubSequence);
            _hubSequence.OnComplete(OnCustomSequenceComplete);
            Game.Manager.Time.Play(_hubSequence, _core.pauseDefinition, 0f);
        }
        else
        {
            m_ChangeStepType.Invoke(_core, [HubStepType.ROOT]);
        }
    }

    /// <summary>
    /// Leaves the Hub immediately for another location and GameState.
    /// </summary>
    public void DepartToState(
        IGameStatePayload payload,
        LocationDefinition location,
        GirlPairDefinition girlPair = null,
        bool sidesFlipped = false)
        => DepartToState(payload, location, girlPair, sidesFlipped, playValediction: false);

    /// <summary>
    /// Leaves the Hub immediately for another location and GameState, optionally playing the Hub doll's valediction line.
    /// </summary>
    public void DepartToState(
        IGameStatePayload payload,
        LocationDefinition location,
        GirlPairDefinition girlPair,
        bool sidesFlipped,
        bool playValediction)
    {
        CleanupCustomOptionState();
        _hubBailed = true;
        Game.Manager.Time.KillTween(_hubSequence, false, true);
        if (playValediction)
        {
            _hubStepType = HubStepType.ROOT;
        }
        if (payload != null)
        {
            StateDeparting?.Invoke(payload);
        }

        Game.Session.Location.Depart(location, girlPair, sidesFlipped);
    }

    internal void DepartFromCustomOption(
        HubOptionContext context,
        IGameStatePayload payload,
        LocationDefinition location,
        GirlPairDefinition girlPair,
        bool sidesFlipped,
        bool playValediction = false)
    {
        if (context == null || !context.TryMarkFinished())
        {
            return;
        }

        DepartToState(payload, location, girlPair, sidesFlipped, playValediction);
    }

    private void BuildStageSlideOutSequence(Sequence seq)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        const float duration = 0.65f;
        if (canvas.dollRight != null)
        {
            seq.Insert(0f, canvas.dollRight.slideLayer
                .DOAnchorPos(canvas.dollRight.GetPositionByType(DollPositionType.HIDDEN), duration, false)
                .SetEase(Ease.InOutCubic));
        }

        if (canvas.header != null)
        {
            seq.Insert(0.1f, canvas.header.rectTransform
                .DOAnchorPosY(canvas.header.yValues.x, duration, false)
                .SetEase(Ease.InOutCubic));
        }

        if (canvas.bgLocations != null && canvas.bgLocations.currentBg.art != null)
        {
            seq.Insert(0.1f, canvas.bgLocations.currentBg.art.rectTransform
                .DOAnchorPosY(0f, duration, false)
                .SetEase(Ease.InOutCubic));
        }

        if (canvas.frameBottom != null)
        {
            seq.Insert(0.1f, canvas.frameBottom.rectTransform
                .DOAnchorPosY(canvas.frameBottom.hiddenPosY, duration, false)
                .SetEase(Ease.InOutCubic));
        }
    }

    private void BuildStageSlideInSequence(Sequence seq)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null) return;

        const float duration = 0.65f;
        if (canvas.dollRight != null)
        {
            seq.Insert(0.15f, canvas.dollRight.slideLayer
                .DOAnchorPos(canvas.dollRight.GetPositionByType(DollPositionType.INNER), duration, false)
                .SetEase(Ease.InOutCubic));
        }

        if (canvas.header != null)
        {
            seq.Insert(0f, canvas.header.rectTransform
                .DOAnchorPosY(canvas.header.yValues.y, duration, false)
                .SetEase(Ease.InOutCubic));
        }

        if (canvas.bgLocations != null
            && canvas.bgLocations.currentBg.art != null
            && Game.Session?.Location?.currentLocation != null)
        {
            seq.Insert(0f, canvas.bgLocations.currentBg.art.rectTransform
                .DOAnchorPosY(Game.Session.Location.currentLocation.bgYOffset, duration, false)
                .SetEase(Ease.InOutCubic));
        }

        if (canvas.frameBottom != null)
        {
            seq.Insert(0f, canvas.frameBottom.rectTransform
                .DOAnchorPosY(canvas.frameBottom.origPosition.y, duration, false)
                .SetEase(Ease.InOutCubic));
        }
    }

    private void OnCustomOptionsWindowHidden()
    {
        if (Game.Manager?.Windows != null)
        {
            Game.Manager.Windows.WindowHiddenEvent -= OnCustomOptionsWindowHidden;
        }
        _waitingCustomOptionsHide = false;
        TryAdvanceCustomOptionStart();
    }

    private void OnCustomDialogBoxHidden(UiDoll doll)
    {
        if (doll != null)
        {
            doll.DialogBoxHiddenEvent -= OnCustomDialogBoxHidden;
        }
        _waitingCustomDialogHide = false;
        TryAdvanceCustomOptionStart();
    }

    private void TryAdvanceCustomOptionStart()
    {
        if (_hubBailed || _waitingCustomOptionsHide || _waitingCustomDialogHide) return;
        m_HubStep.Invoke(_core, null);
    }

    private void OnCustomSequenceComplete()
    {
        if (_hubBailed) return;
        m_HubStep.Invoke(_core, null);
    }

    private void CleanupCustomOptionState()
    {
        _activeCustomOption = null;
        _activeCustomContext = null;
        _waitingCustomOptionsHide = false;
        _waitingCustomDialogHide = false;

        if (Game.Manager?.Windows != null)
        {
            Game.Manager.Windows.WindowHiddenEvent -= OnCustomOptionsWindowHidden;
        }
        if (Game.Session?.gameCanvas?.dollRight != null)
        {
            Game.Session.gameCanvas.dollRight.DialogBoxHiddenEvent -= OnCustomDialogBoxHidden;
        }
        if (Game.Session?.Dialog != null)
        {
            Game.Session.Dialog.DialogOptionSelectedEvent -= OnDialogSelected_Hook;
        }
    }
}