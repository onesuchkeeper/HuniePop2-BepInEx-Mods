using System;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.Ui;
using RogueDate.Data;
using RogueDate.Modding;
using RogueDate.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Shared pointer drag-and-drop, HP2 doll drop outline, and HP2 tooltip helpers for the Rogue Date shop,
/// edge slots, location icons, and action bubbles. Ensures tooltips never overlap hovered sprites/icons.
/// </summary>
internal static class RogueDragDropContext
{
    private static UiDoll _highlightedDoll;

    public static RogueShopOffer DraggedOffer { get; private set; }
    public static bool DraggingFromInventory { get; private set; }
    public static bool DragSourceIsRight { get; private set; }
    public static int DragSourceSlotIndex { get; private set; } = -1;
    public static string DragSourceItemName { get; private set; }

    private static GameObject _ghostGo;
    private static RectTransform _ghostRect;

    public static bool IsDragging => DraggedOffer != null || DraggingFromInventory;

    public static void BeginOfferDrag(Transform canvasRoot, RogueShopOffer offer, Sprite sprite, Vector2 screenPos)
    {
        HideAllTooltips();
        EndDrag();
        DraggedOffer = offer;
        RogueUiAudio.PlayButtonPress();
        CreateGhost(canvasRoot, sprite, screenPos);
    }

    public static void BeginInventoryDrag(Transform canvasRoot, bool isRight, int slotIndex, string itemName, Sprite sprite, Vector2 screenPos)
    {
        HideAllTooltips();
        EndDrag();
        DraggingFromInventory = true;
        DragSourceIsRight = isRight;
        DragSourceSlotIndex = slotIndex;
        DragSourceItemName = itemName;
        RogueUiAudio.PlayButtonPress();
        CreateGhost(canvasRoot, sprite, screenPos);
    }

    public static void UpdatePosition(Vector2 screenPos)
    {
        if (_ghostRect != null)
        {
            _ghostRect.position = screenPos;
        }
    }

    public static void EndDrag()
    {
        HideDollDropFeedback();
        DraggedOffer = null;
        DraggingFromInventory = false;
        DragSourceSlotIndex = -1;
        DragSourceItemName = null;
        if (_ghostGo != null)
        {
            UnityEngine.Object.Destroy(_ghostGo);
            _ghostGo = null;
            _ghostRect = null;
        }
    }

    public static void ShowDollDropFeedback(bool isRightGirl, string tooltipMessage, bool isValid)
    {
        var doll = Game.Session?.gameCanvas?.GetDoll(isRightGirl);
        if (_highlightedDoll != null && _highlightedDoll != doll)
        {
            _highlightedDoll.GetExpansion().HideDollOutline(0.1f);
            _highlightedDoll = null;
        }

        if (doll != null)
        {
            _highlightedDoll = doll;
            doll.GetExpansion().ShowDollOutline(isValid ? 0 : 1);

            var tooltip = Game.Manager?.Ui?.GetTooltip<UiTooltipSimple>(TooltipType.SIMPLE);
            if (tooltip != null && !string.IsNullOrEmpty(tooltipMessage))
            {
                if (tooltip.textLabel != null) tooltip.textLabel.richText = true;
                tooltip.Populate(UiTooltipUtility.FormatSuperTextTooltip(tooltipMessage), isValid ? 0 : 1, 1f, 1920f);
                tooltip.Show(Vector3.down * 80f, false);
            }
        }
    }

    public static void HideDollDropFeedback(bool hideTooltip = true)
    {
        if (_highlightedDoll != null)
        {
            _highlightedDoll.GetExpansion().HideDollOutline(0.1f);
            _highlightedDoll = null;
        }
        if (hideTooltip)
        {
            Game.Manager?.Ui?.GetTooltip<UiTooltipSimple>(TooltipType.SIMPLE)?.Hide(false);
        }
    }

    public static void ShowItemTooltip(Transform anchor, ItemDefinition itemDef, string costLine = null, Color? costColor = null, CardinalDirection dir = CardinalDirection.NORTH)
        => UiTooltipUtility.ShowItemTooltipAtAnchor(anchor, itemDef, costLine, costColor, dir, resolveInward: true);

    internal static CardinalDirection ResolveInwardDirection(Transform anchor, CardinalDirection preferredDir)
        => UiTooltipUtility.ResolveInwardDirection(anchor, preferredDir);

    public static void ShowSimpleTooltip(Transform anchor, string text, CardinalDirection dir = CardinalDirection.NORTH)
        => UiTooltipUtility.ShowClampedSimpleTooltip(anchor, text, dir, styleIndex: 0);

    public static void HideAllTooltips()
        => UiTooltipUtility.HideAllTooltips();

    private static void CreateGhost(Transform canvasRoot, Sprite sprite, Vector2 screenPos)
    {
        if (canvasRoot == null || sprite == null) return;

        _ghostGo = new GameObject("RogueDate_DragGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _ghostGo.layer = canvasRoot.gameObject.layer;
        _ghostRect = _ghostGo.GetComponent<RectTransform>();
        _ghostRect.SetParent(canvasRoot, false);
        _ghostRect.sizeDelta = new Vector2(64f, 64f);
        _ghostRect.position = screenPos;
        _ghostRect.SetAsLastSibling();

        var img = _ghostGo.GetComponent<Image>();
        img.sprite = sprite;
        img.useSpriteMesh = true;
        img.preserveAspect = true;
        img.SetNativeSize();
        img.raycastTarget = false;
    }
}

/// <summary>
/// Draggable shop item slot: every offer in the shop uses authentic HP2 UiTooltipItem and drags to a girl.
/// </summary>
internal sealed class RogueShopSlotBehavior : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    public Transform CanvasRoot;
    public RogueShopOffer Offer;
    public ItemDefinition ItemDef;
    public Sprite IconSprite;
    public Sprite NormalSlotSprite;
    public Sprite OverSlotSprite;
    public Image BackgroundImage;
    public bool CanAfford;
    public bool CanPurchase = true;
    public int EffectivePrice;
    public CardinalDirection TooltipDirection = CardinalDirection.NORTH;

    private bool _dragging;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Offer == null || Offer.Sold || !CanAfford || !CanPurchase)
        {
            RogueUiAudio.PlayBlocked();
            return;
        }
        _dragging = true;
        RogueDragDropContext.BeginOfferDrag(CanvasRoot, Offer, IconSprite, eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_dragging) return;
        RogueDragDropContext.UpdatePosition(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_dragging) return;
        _dragging = false;
        RogueDragDropContext.EndDrag();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Offer == null || Offer.Sold) return;

        if (BackgroundImage != null && OverSlotSprite != null && CanPurchase)
        {
            BackgroundImage.sprite = OverSlotSprite;
        }
        transform.localScale = new Vector3(1.05f, 1.05f, 1f);

        if (RogueDragDropContext.IsDragging) return;

        var curr = RogueShopGenerator.GetTokenDisplayName(Offer.CurrencyId);
        var costText = $"Cost: {EffectivePrice} {curr}";
        var costCol = !CanPurchase || !CanAfford
            ? new Color(1f, 0.45f, 0.45f, 1f)
            : RogueUiFactory.ShopBlueColor;

        var dir = RogueDragDropContext.ResolveInwardDirection(transform, TooltipDirection);
        if (ItemDef != null)
        {
            RogueDragDropContext.ShowItemTooltip(transform, ItemDef, costText, costCol, dir);
        }
        else
        {
            RogueDragDropContext.ShowSimpleTooltip(transform, $"{Offer.DisplayName}\n{Offer.Description}\n{costText}", dir);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = Vector3.one;
        if (BackgroundImage != null && NormalSlotSprite != null)
        {
            BackgroundImage.sprite = NormalSlotSprite;
        }
        RogueDragDropContext.HideAllTooltips();
    }
}

/// <summary>
/// Edge inventory slot matching puzzle grid date gift slots; handles drop-to-buy/replace and cross-girl swap.
/// </summary>
internal sealed class RogueInventorySlotBehavior : MonoBehaviour,
    IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    public Transform CanvasRoot;
    public bool IsRightGirl;
    public int SlotIndex;
    public bool IsUnlocked;
    public bool HasItem;
    public bool AllowDragDrop = true;
    public ItemDefinition ItemDef;
    public Sprite ItemSprite;
    public Sprite NormalSlotSprite;
    public Sprite OverSlotSprite;
    public Image BackgroundImage;
    public string LockedOrEmptyText;
    public Func<RogueShopOffer, bool, int?, (bool Valid, string Tooltip)> ValidateShopDrop;
    public Func<bool, int, (bool Valid, string Tooltip)> ValidateSwapDrop;
    public Action<RogueShopOffer, bool, int?> OnDropShopOffer;
    public Action<bool, int, bool, int> OnSwapSlots;

    private bool _dragging;

    public void OnDrop(PointerEventData eventData)
    {
        RogueDragDropContext.HideDollDropFeedback();
        if (!AllowDragDrop) return;

        if (RogueDragDropContext.DraggedOffer != null)
        {
            var offer = RogueDragDropContext.DraggedOffer;
            var isGift = RequiresUnlockedGiftSlot(offer.HandlerId);
            if (isGift && !IsUnlocked)
            {
                RogueUiAudio.PlayBlocked();
                return;
            }

            RogueDragDropContext.EndDrag();
            OnDropShopOffer?.Invoke(offer, IsRightGirl, isGift ? SlotIndex : null);
            return;
        }

        if (RogueDragDropContext.DraggingFromInventory && IsUnlocked)
        {
            var srcRight = RogueDragDropContext.DragSourceIsRight;
            var srcSlot = RogueDragDropContext.DragSourceSlotIndex;
            RogueDragDropContext.EndDrag();
            if (srcRight != IsRightGirl || srcSlot != SlotIndex)
            {
                OnSwapSlots?.Invoke(srcRight, srcSlot, IsRightGirl, SlotIndex);
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!AllowDragDrop || !IsUnlocked || !HasItem || ItemSprite == null) return;
        _dragging = true;
        RogueDragDropContext.BeginInventoryDrag(CanvasRoot, IsRightGirl, SlotIndex, ItemDef?.itemName, ItemSprite, eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_dragging) return;
        RogueDragDropContext.UpdatePosition(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_dragging) return;
        _dragging = false;
        RogueDragDropContext.EndDrag();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (BackgroundImage != null && OverSlotSprite != null && IsUnlocked)
        {
            BackgroundImage.sprite = OverSlotSprite;
        }

        if (RogueDragDropContext.DraggedOffer != null)
        {
            var offer = RogueDragDropContext.DraggedOffer;
            var isGift = RequiresUnlockedGiftSlot(offer.HandlerId);
            var passSlot = isGift ? SlotIndex : (int?)null;
            var eval = ValidateShopDrop != null
                ? ValidateShopDrop(offer, IsRightGirl, passSlot)
                : (Valid: true, Tooltip: $"Give {offer.DisplayName}?");
            RogueDragDropContext.ShowDollDropFeedback(IsRightGirl, eval.Tooltip, eval.Valid);
            return;
        }

        if (RogueDragDropContext.DraggingFromInventory)
        {
            if (IsUnlocked && (RogueDragDropContext.DragSourceIsRight != IsRightGirl || RogueDragDropContext.DragSourceSlotIndex != SlotIndex))
            {
                var eval = ValidateSwapDrop != null
                    ? ValidateSwapDrop(IsRightGirl, SlotIndex)
                    : (Valid: true, Tooltip: "Move gift here?");
                RogueDragDropContext.ShowDollDropFeedback(IsRightGirl, eval.Tooltip, eval.Valid);
            }
            return;
        }

        var dir = IsRightGirl ? CardinalDirection.WEST : CardinalDirection.EAST;
        if (ItemDef != null)
        {
            RogueDragDropContext.ShowItemTooltip(transform, ItemDef, null, null, dir);
        }
        else if (!string.IsNullOrEmpty(LockedOrEmptyText))
        {
            RogueDragDropContext.ShowSimpleTooltip(transform, LockedOrEmptyText, dir);
        }
    }

    private static bool RequiresUnlockedGiftSlot(RelativeId handlerId)
        => RogueModInterface.ShopOfferHandlers.Get(handlerId)?.RequiresUnlockedGiftSlot == true;

    public void OnPointerExit(PointerEventData eventData)
    {
        if (BackgroundImage != null && NormalSlotSprite != null)
        {
            BackgroundImage.sprite = NormalSlotSprite;
        }
        RogueDragDropContext.HideDollDropFeedback();
        RogueDragDropContext.HideAllTooltips();
    }
}

/// <summary>
/// Full-side girl drop target behind/flanking the cellphone dock so Smoothies, Moves, and Foods can
/// be dropped onto either girl on screen with base-game UiDoll outline and tooltip feedback.
/// </summary>
internal sealed class RogueGirlDropZoneBehavior : MonoBehaviour,
    IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    public bool IsRightGirl;
    public Func<RogueShopOffer, bool, int?, (bool Valid, string Tooltip)> ValidateShopDrop;
    public Action<RogueShopOffer, bool, int?> OnDropShopOffer;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (RogueDragDropContext.DraggedOffer == null) return;
        var offer = RogueDragDropContext.DraggedOffer;
        var eval = ValidateShopDrop != null
            ? ValidateShopDrop(offer, IsRightGirl, null)
            : (Valid: true, Tooltip: $"Give {offer.DisplayName}?");
        RogueDragDropContext.ShowDollDropFeedback(IsRightGirl, eval.Tooltip, eval.Valid);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RogueDragDropContext.HideDollDropFeedback();
    }

    public void OnDrop(PointerEventData eventData)
    {
        RogueDragDropContext.HideDollDropFeedback();
        if (RogueDragDropContext.DraggedOffer == null) return;
        var offer = RogueDragDropContext.DraggedOffer;
        RogueDragDropContext.EndDrag();
        OnDropShopOffer?.Invoke(offer, IsRightGirl, null);
    }
}

/// <summary>
/// Simple hover tooltip attachment for non-item UI controls (relationship badge, head icons, action bubbles, etc.)
/// using base-game UiTooltipSimple positioned cleanly outside the hovered element.
/// </summary>
internal sealed class RogueHoverTooltipBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public ItemDefinition ItemDef;
    public string SimpleText;
    public CardinalDirection Direction = CardinalDirection.NORTH;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (RogueDragDropContext.IsDragging) return;
        if (ItemDef != null)
        {
            RogueDragDropContext.ShowItemTooltip(transform, ItemDef, null, null, Direction);
        }
        else if (!string.IsNullOrEmpty(SimpleText))
        {
            RogueDragDropContext.ShowSimpleTooltip(transform, SimpleText, Direction);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RogueDragDropContext.HideAllTooltips();
    }

    private void OnDisable()
    {
        RogueDragDropContext.HideAllTooltips();
    }

    private void OnDestroy()
    {
        RogueDragDropContext.HideAllTooltips();
    }
}
