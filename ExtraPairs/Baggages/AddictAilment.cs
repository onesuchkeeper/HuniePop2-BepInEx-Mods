using Hp2BaseMod;
using UnityEngine;

namespace ExtraPairs.Baggages;

/// <summary>
/// Audrey Baggage 3: Addict - After matching a power token on Audrey, focus is locked to her, she no longer loses stamina,
/// she plays a dialog line after every match while locked, and she becomes upset if a match of 3 without a power token is made.
/// </summary>
internal sealed class AddictAilment : BaseBaggageAilment
{
    private bool _focusLocked;
    private bool _appliedWarningSuppressions;

    public AddictAilment(Ailment ailment) : base(ailment) { }

    protected override void OnEnable()
    {
        BaggageCoordinator.ResetMatchTracking();
        AilmentManager.PreMatchReward += OnPreMatchReward;
        AilmentManager.PostMatchReward += OnPostMatchReward;
        AilmentManager.PreMove += OnPreMove;
        AilmentManager.PostExhaust += OnPostExhaust;
        AilmentManager.PostMove += OnPostMove;
        AilmentManager.PuzzleEnded += OnPuzzleEnded;
    }

    protected override void OnDisable()
    {
        if (AilmentManager != null)
        {
            AilmentManager.PreMatchReward -= OnPreMatchReward;
            AilmentManager.PostMatchReward -= OnPostMatchReward;
            AilmentManager.PreMove -= OnPreMove;
            AilmentManager.PostExhaust -= OnPostExhaust;
            AilmentManager.PostMove -= OnPostMove;
            AilmentManager.PuzzleEnded -= OnPuzzleEnded;
        }

        SetFocusLocked(false);
        BaggageCoordinator.ResetMatchTracking();
    }

    private void OnPuzzleEnded(AilmentTriggerArgs.PuzzleEnded args)
    {
        SetFocusLocked(false);
        BaggageCoordinator.ResetMatchTracking();
    }

    private void OnPreMove(AilmentTriggerArgs.PreMove args)
    {
        if (!IsNormalDate || !_focusLocked || args?.Modifier == null)
        {
            return;
        }

        if (args.StatusGirl == OwnerGirl)
        {
            args.Modifier.blockStaminaCost = true;
        }
    }

    private void OnPostExhaust(AilmentTriggerArgs.PostExhaust args)
    {
        if (_focusLocked && (args?.StatusGirl == OwnerGirl || OwnerGirl.exhausted))
        {
            SetFocusLocked(false);
        }
    }

    private void OnPostMove(AilmentTriggerArgs.PostMove args)
    {
        if (_focusLocked && (OwnerGirl.exhausted || !IsNormalDate))
        {
            SetFocusLocked(false);
        }
    }

    private void OnPreMatchReward(AilmentTriggerArgs.PreMatchReward args)
    {
        if (!IsNormalDate || args?.Match == null)
        {
            return;
        }

        BaggageCoordinator.CapturePreMatch(args.Match, args.StatusGirl, args.ExcludedSlots);
    }

    private void OnPostMatchReward(AilmentTriggerArgs.PostMatchReward args)
    {
        if (!IsNormalDate)
        {
            SetFocusLocked(false);
            return;
        }

        var snapshot = BaggageCoordinator.GetCurrentMatchSnapshot();
        if (snapshot?.Match == null)
        {
            return;
        }

        var hasScoredPowerToken = BaggageCoordinator.HasAnyScoredPowerToken(snapshot);
        var activatedThisMatch = false;

        // Activate or refresh focus lock when a power token is scored on Audrey.
        if (snapshot.StatusGirl == OwnerGirl && !OwnerGirl.exhausted && hasScoredPowerToken)
        {
            if (!_focusLocked)
            {
                SetFocusLocked(true);
                activatedThisMatch = true;
            }
        }

        if (!_focusLocked)
        {
            return;
        }

        // If already exhausted by another effect, reset lock immediately.
        if (OwnerGirl.exhausted)
        {
            SetFocusLocked(false);
            return;
        }

        // While locked, a match of exactly 3 without any power token (including prevented ones) upsets Audrey.
        var resourceId = snapshot.Match.tokenDefinition?.GetExpansion().PuzzleResource?.Id;
        var isMatchOfThreeWithoutPowerToken = !activatedThisMatch
            && snapshot.Match.slots.Count == 3
            && !snapshot.HadAnyPowerToken
            && snapshot.PreventedPowerTokenCount == 0
            && resourceId != PuzzleResourceId.Broken;

        if (isMatchOfThreeWithoutPowerToken)
        {
            TriggerUpset();
            return;
        }

        BaggageCoordinator.ReadTrigger(OwnerGirl, Ids.DialogTriggers.AddictLockedMatch);
    }

    private void TriggerUpset()
    {
        SetFocusLocked(false);

        if (Plugin.HasSingleDate && SingleDateBridge.IsCurrentDateSingle())
        {
            SingleDateBridge.SimulateThreeBrokenHeartUpset(PuzzleStatus, OwnerGirl);
            return;
        }

        OwnerGirl.stamina -= OwnerGirl.stamina;
        OwnerGirl.GetExpansion().OnBrokenHeartMatched(3);
        Game.Session?.Puzzle?.puzzleStatus?.CheckChanges();
    }

    private void SetFocusLocked(bool locked)
    {
        if (locked == _focusLocked)
        {
            return;
        }

        _focusLocked = locked;

        if (Grid == null)
        {
            return;
        }

        if (locked)
        {
            Grid.SuppressFocusSwitch();

            if (!Plugin.HasSingleDate || !SingleDateBridge.IsCurrentDateSingle())
            {
                if (!Grid.SuppressStaminaWarning && !Grid.SuppressExhaustionWarning)
                {
                    _appliedWarningSuppressions = true;
                    Grid.SuppressStaminaWarning = true;
                    Grid.SuppressExhaustionWarning = true;
                }
            }
        }
        else
        {
            Grid.UnsuppressFocusSwitch();

            if (_appliedWarningSuppressions)
            {
                _appliedWarningSuppressions = false;
                Grid.SuppressStaminaWarning = false;
                Grid.SuppressExhaustionWarning = false;
            }
        }
    }
}
