using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine;

namespace SingleDate;

/// <summary>Changes the hover behavior of the action bubbles (talk/date) for single dates.</summary>
[UiHandler(typeof(UiWindowActionBubbles))]
internal sealed partial class UiWindowActionBubblesHandler : ActionBubblesUiHandler
{
    public override bool Claim(UiWindowActionBubbles window) => State.IsSingleDate;

    /// <summary>
    /// Replaces hovering the talk and date bubbles on single dates. Talk shows the stamina hint (stamina is still what
    /// limits how much the player can talk at a sim location). Date doesn't show the usual hint, since it doesn't apply
    /// to single dates, but shows "No Stamina!" if the girl can't go on a date.
    /// </summary>
    public override void ActionBubbleEnter(ActionBubbleEventArgs args)
    {
        var actionBubble = args.ActionBubble;
        var window = args.Instance;

        if (State.IsSingleDate
            && (actionBubble.actionBubbleType == ActionBubbleType.DATE || actionBubble.actionBubbleType == ActionBubbleType.TALK))
        {
            window.SetHighlightedBubble(actionBubble);

            if (actionBubble.actionBubbleType == ActionBubbleType.TALK)
            {
                Game.Session.Talk.ShowStaminaHint(2, 2);
            }
            else if (actionBubble.actionBubbleType == ActionBubbleType.DATE)
            {
                var statusGirl = Game.Session.Puzzle.puzzleStatus.GetStatusGirl(true);
                if (statusGirl != null && statusGirl.stamina < 1)
                {
                    var tooltip = window.GetTooltip();
                    tooltip.Populate("No Stamina!", 1, 1f, 1920f);
                    tooltip.Show(Vector2.up * 50f);
                }
            }

            // Hover sound at a random pitch.
            Game.Manager.Audio.Play(AudioCategory.SOUND, window.sfxBubbleOver, null).audioSource.pitch = Random.Range(1f, 2f);

            args.Cancel = true;
        }
    }

    /// <summary>Hides the "No Stamina!" tooltip when the date bubble is left.</summary>
    public override void ActionBubbleExit(UiWindowActionBubbles window, UiActionBubble actionBubble)
    {
        if (actionBubble.actionBubbleType == ActionBubbleType.DATE)
        {
            window.GetTooltip()?.Hide();
        }
    }
}
