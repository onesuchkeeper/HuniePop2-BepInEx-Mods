using System;
using System.Collections.Generic;
using Hp2BaseMod.Ui;
using UnityEngine;

namespace RogueDate.UI;

/// <summary>
/// RogueDate factory adapter creating <see cref="ActionBubbleButton"/> instances styled with
/// <see cref="RogueBubbleVisual"/> and drag-aware hover tooltips.
/// </summary>
internal static class RogueActionBubbleButton
{
    public static ActionBubbleButton Create(
        Transform parent,
        string name,
        RogueBubbleVisual visual,
        string label,
        Vector2 centerPos,
        float diameter,
        bool interactable,
        string tooltipText,
        Action onClick,
        float popInDelay = 0f,
        List<ActionBubbleButton> siblingList = null)
        => ActionBubbleButton.Create(
            parent,
            name,
            (visual ?? RogueBubbleVisual.Date).ToActionBubbleStyle(),
            label,
            centerPos,
            diameter,
            interactable,
            tooltipText,
            onClick,
            popInDelay,
            siblingList,
            () => RogueDragDropContext.IsDragging);

    public static void PlayGroupExitAndInvoke(
        List<ActionBubbleButton> group,
        ActionBubbleButton selected,
        Action onComplete)
        => ActionBubbleButton.PlayGroupExitAndInvoke(group, selected, onComplete);
}
