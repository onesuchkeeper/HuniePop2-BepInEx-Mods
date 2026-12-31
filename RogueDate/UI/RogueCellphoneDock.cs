using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.Ui;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Bottom-anchored HuniePop 2 cellphone-style docked UI housing extensible tabs
/// (<see cref="IRoguePhoneTab"/>) such as Shop, Girls Roster, Girl Inspector, and Player Stats.
/// </summary>
internal sealed class RogueCellphoneDock : MonoBehaviour
{
    private RogueRunState _run;
    private RogueProfileData _profile;
    private RogueGirlCatalog _catalog;
    private Transform _dragRoot;
    private Func<RogueShopOffer, ItemDefinition> _resolveItemDef;
    private Func<RogueShopOffer, ItemDefinition, Sprite> _resolveOfferSprite;
    private Func<RelativeId, ItemDefinition> _tryGetItem;
    private Action _onCloseShop;
    private Action _onShopMutated;

    private CellphoneFrameShell _shell;
    private RectTransform _screenRoot;
    private readonly List<(RelativeId TabId, Button Button, Image Image)> _tabEntries = new();

    private RelativeId _activeTabId = PhoneTabs.Girls;
    private RelativeId _inspectedGirlId;
    private int _girlsPageIndex;
    private bool _isStandalone;
    private PauseDefinition _standalonePauseDef;
    private static RogueCellphoneDock _standaloneInstance;

    public bool IsOpen => _shell != null && _shell.IsOpen;
    public RelativeId ActiveTabId => _activeTabId;

    public static RogueCellphoneDock Create(
        Transform parent,
        Transform dragRoot,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        Func<RogueShopOffer, ItemDefinition> resolveItemDef,
        Func<RogueShopOffer, ItemDefinition, Sprite> resolveOfferSprite,
        Func<RelativeId, ItemDefinition> tryGetItem,
        Action onCloseShop,
        Action onShopMutated)
    {
        var shell = CellphoneFrameShell.Create(parent, "RogueDate_CellphoneDockHost");

        var dock = shell.gameObject.AddComponent<RogueCellphoneDock>();
        dock._shell = shell;
        dock._screenRoot = shell.ScreenRoot;
        dock._run = profile.ActiveRun;
        dock._profile = profile;
        dock._catalog = catalog;
        dock._dragRoot = dragRoot;
        dock._resolveItemDef = resolveItemDef;
        dock._resolveOfferSprite = resolveOfferSprite;
        dock._tryGetItem = tryGetItem;
        dock._onCloseShop = onCloseShop;
        dock._onShopMutated = onShopMutated;

        shell.OnScrimClicked = () =>
        {
            if (dock._run?.PhaseId != Phases.Shop && dock.IsOpen)
            {
                dock.Close();
            }
        };

        dock.BuildTabBar();
        return dock;
    }

    private void BuildTabBar()
    {
        var barTabs = RogueModInterface.PhoneTabs.All
            .Where(t => t.ShowInTabBar)
            .OrderBy(t => t.Order)
            .ToList();

        const float spacing = 200f;
        var startX = -((barTabs.Count - 1) * spacing) * 0.5f;
        for (var i = 0; i < barTabs.Count; i++)
        {
            var tab = barTabs[i];
            var btn = _shell.AddTabButton(
                $"Tab_{tab.Label}",
                tab.Label,
                tab.SpriteName,
                startX + i * spacing,
                () => SwitchTab(tab.Id),
                out var img);
            _tabEntries.Add((tab.Id, btn, img));
        }
    }

    public static void ShowStandaloneInspector(RelativeId girlId)
    {
        var profile = RogueSaveManager.CurrentProfile;
        var run = profile?.ActiveRun;
        var canvas = Game.Session?.gameCanvas;
        if (run == null || run.GetGirl(girlId) == null || canvas == null) return;

        var parent = canvas.windowContainerHigh ?? canvas.GetComponent<RectTransform>();
        if (parent == null) return;

        if (_standaloneInstance == null || _standaloneInstance.transform.parent != parent)
        {
            if (_standaloneInstance != null)
            {
                Destroy(_standaloneInstance.gameObject);
                _standaloneInstance = null;
            }

            var catalog = RogueGirlCatalog.FromGameData();
            _standaloneInstance = Create(
                parent,
                parent,
                profile,
                catalog,
                _ => null,
                (_, _) => null,
                TryGetItemStandalone,
                null,
                null);
            _standaloneInstance.name = "RogueDate_StandaloneInspectorHost";
            _standaloneInstance._isStandalone = true;
            _standaloneInstance._shell?.SetTabBarVisible(false);
        }
        else
        {
            _standaloneInstance._run = run;
            _standaloneInstance._profile = profile;
        }

        _standaloneInstance.OpenInspector(girlId);
    }

    private static ItemDefinition TryGetItemStandalone(RelativeId id)
    {
        if (id == RelativeId.Default || id.LocalId < 0) return null;
        if (ModInterface.Data == null || !ModInterface.Data.TryGetRuntimeDataId(GameDataType.Item, id, out _))
        {
            return null;
        }
        return ModInterface.GameData?.GetItem(id);
    }

    private void Update()
    {
        if (_isStandalone && IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    private void AcquireStandalonePause()
    {
        if (!_isStandalone || _standalonePauseDef != null) return;
        var pauseDef = Game.Session?.Puzzle?.puzzleGrid?.pauseDefinition;
        if (pauseDef != null && Game.Manager?.Time != null && !Game.Manager.Time.IsPaused(pauseDef))
        {
            _standalonePauseDef = Game.Manager.Time.Pause(pauseDef);
        }
    }

    private void ReleaseStandalonePause()
    {
        if (_standalonePauseDef == null) return;
        var pauseDef = _standalonePauseDef;
        _standalonePauseDef = null;
        Game.Manager?.Time?.Unpause(pauseDef);
    }

    private float GetTargetPhoneX()
    {
        if (!_isStandalone && _run != null &&
            (_run.PhaseId == Phases.LocationSelect || _run.PhaseId == Phases.BossGauntlet))
        {
            // Match HP2 MainScene open phone left alignment (-360 from center on 1920x1080)
            return -360f;
        }
        return 0f;
    }

    public void OpenShop()
    {
        EnsureDefaultInspectedGirl();
        Open(PhoneTabs.Shop);
    }

    public void OpenGirls()
    {
        EnsureDefaultInspectedGirl();
        Open(PhoneTabs.Girls);
    }

    public void OpenInspector(RelativeId girlId)
    {
        _inspectedGirlId = girlId;
        Open(PhoneTabs.Inspector);
    }

    public void OpenStats()
    {
        EnsureDefaultInspectedGirl();
        Open(PhoneTabs.Stats);
    }

    public void RefreshIfOpen()
    {
        if (IsOpen)
        {
            BuildActiveTabContent();
        }
    }

    public void Open(RelativeId tabId)
    {
        _activeTabId = tabId;
        gameObject.SetActive(true);
        BuildActiveTabContent();

        if (!IsOpen)
        {
            AcquireStandalonePause();
        }

        var targetX = GetTargetPhoneX();
        var scrimAlpha = (!_isStandalone && _run?.PhaseId == Phases.Shop) ? 0.15f : 0.65f;
        var scrimBlocksRaycasts = _isStandalone || _run?.PhaseId != Phases.Shop;
        _shell.Open(targetX, scrimAlpha, scrimBlocksRaycasts);
    }

    public void Close()
    {
        CloseWithCallback(null);
    }

    public void CloseWithCallback(Action onClosed)
    {
        if (!IsOpen)
        {
            ReleaseStandalonePause();
            onClosed?.Invoke();
            return;
        }

        RogueDragDropContext.HideAllTooltips();
        _shell.Close(() =>
        {
            ReleaseStandalonePause();
            onClosed?.Invoke();
        });
    }

    public void SwitchTab(RelativeId tabId)
    {
        _activeTabId = tabId;
        _shell?.Flash(0.50f, 0.14f);
        BuildActiveTabContent();
    }

    private void EnsureDefaultInspectedGirl()
    {
        if (_inspectedGirlId != RelativeId.Default && _run?.GetGirl(_inspectedGirlId) != null) return;
        var offer = _run?.SelectedOffer;
        if (offer != null)
        {
            _inspectedGirlId = offer.LeftGirlId;
            return;
        }
        var first = _run?.Girls?.FirstOrDefault(g => !g.Removed) ?? _run?.Girls?.FirstOrDefault();
        if (first != null) _inspectedGirlId = first.GirlId;
    }

    private void UpdateTabStates()
    {
        for (var i = 0; i < _tabEntries.Count; i++)
        {
            var entry = _tabEntries[i];
            if (entry.Button != null)
            {
                entry.Button.interactable = true;
            }
            if (entry.Image != null)
            {
                var isSelected = entry.TabId == _activeTabId;
                entry.Image.color = isSelected
                    ? Color.white
                    : new Color(0.76f, 0.80f, 0.88f, 0.88f);
            }
        }
    }

    private void BuildActiveTabContent()
    {
        RogueDragDropContext.HideAllTooltips();
        UpdateTabStates();

        for (var i = _screenRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(_screenRoot.GetChild(i).gameObject);
        }

        if (_run == null) return;

        var tab = RogueModInterface.PhoneTabs.Get(_activeTabId);
        if (tab != null)
        {
            var context = new RoguePhoneTabContext(
                _run,
                _profile,
                _catalog,
                _screenRoot,
                _inspectedGirlId,
                _isStandalone,
                this);
            tab.BuildContent(context);
        }
    }

    internal void BuildShopTab()
    {
        var storeBg = RogueUiSprites.GetStoreBackground();
        if (storeBg != null)
        {
            AddBg(_screenRoot, "StoreBg", storeBg);
        }

        var shopActive = _run?.PhaseId == Phases.Shop;
        var lockNote = _run?.PhaseId == Phases.DateChoice
            ? "Shopping closed for Date Choice"
            : _run?.PhaseId == Phases.BossGauntlet
            ? "Shopping unavailable in Gauntlet"
            : "Browse Only - Take an Action (Rest / Rap / Talk) first";

        // Top-right: Clock icon (Reserve Moves icon) + "Restocks in n date(s)"
        var restockGo = new GameObject("RestockRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        restockGo.layer = gameObject.layer;
        var restockRt = restockGo.GetComponent<RectTransform>();
        restockRt.SetParent(_screenRoot, false);
        SetRect(_screenRoot, restockGo, 0.58f, 0.865f, 0.975f, 0.975f);
        var restockLayout = restockGo.GetComponent<HorizontalLayoutGroup>();
        restockLayout.childAlignment = TextAnchor.MiddleRight;
        restockLayout.spacing = 8f;
        restockLayout.childControlWidth = true;
        restockLayout.childControlHeight = true;
        restockLayout.childForceExpandWidth = false;
        restockLayout.childForceExpandHeight = false;

        var clockSprite = RogueUiSprites.GetHeaderReserve();
        if (clockSprite != null)
        {
            var ciGo = new GameObject("RestockClockIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            ciGo.layer = gameObject.layer;
            ciGo.GetComponent<RectTransform>().SetParent(restockRt, false);
            var ciImg = ciGo.GetComponent<Image>();
            ciImg.sprite = clockSprite;
            ciImg.useSpriteMesh = true;
            ciImg.preserveAspect = true;
            ciImg.SetNativeSize();
            ciImg.raycastTarget = false;
            var ciLe = ciGo.GetComponent<LayoutElement>();
            ciLe.preferredWidth = clockSprite.rect.width;
            ciLe.preferredHeight = clockSprite.rect.height;
        }

        var datesCount = _run.Shop.DatesUntilRestock;
        var restockLbl = RogueUiFactory.CreateTmpText(
            "RestockText",
            restockRt,
            $"Restocks in {datesCount} {(datesCount == 1 ? "date" : "dates")}",
            17f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.MidlineRight,
            "exo_bold",
            "exo_bold_phone");
        restockLbl.enableWordWrapping = false;
        var rlFitter = restockLbl.gameObject.AddComponent<ContentSizeFitter>();
        rlFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        rlFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var discountPct = _run.GetShopDiscountPercent();
        if (!shopActive || discountPct > 0)
        {
            var statusParts = new List<string>();
            if (discountPct > 0)
            {
                statusParts.Add($"<color=#66FFAA>{discountPct}% Off!</color>");
            }
            if (!shopActive)
            {
                statusParts.Add($"<color=#FF8866>SHOP LOCKED</color> — <color=#FFD099>{lockNote}</color>");
            }
            var statusLbl = RogueUiFactory.CreateTmpText(
                "ShopStatusLbl",
                _screenRoot,
                string.Join("  ", statusParts),
                13.5f,
                RogueUiFactory.TextLightColor,
                TextAlignmentOptions.MidlineRight,
                "exo_demibold",
                "exo_demibold_phone");
            SetRect(_screenRoot, statusLbl.gameObject, 0.58f, 0.72f, 0.975f, 0.86f);
        }

        // 4 Currency Section Panels in 1 horizontal row, each 2x3 slots (no titles or icons)
        var slotNormal = RogueUiSprites.GetPhoneItemSlot();
        var slotOver = RogueUiSprites.GetPhoneItemSlotOver();
        var sectionBgSprite = RogueUiSprites.GetStoreSectionBg();
        var currencies = RogueBalanceConfig.AllTokenAffectionIds;

        const float rowLeft = 0.020f;
        const float rowRight = 0.980f;
        const float secGap = 0.014f;
        var secWidth = (rowRight - rowLeft - secGap * (currencies.Count - 1)) / currencies.Count;

        for (var q = 0; q < currencies.Count; q++)
        {
            var currencyId = currencies[q];
            var (affType, priceColor) = ResolveShopCurrencyStyle(currencyId);
            var offers = _run.Shop.Stock.Where(o => o.CurrencyId == currencyId).ToList();

            var x0 = rowLeft + q * (secWidth + secGap);
            var x1 = x0 + secWidth;
            const float y0 = 0.025f;
            const float y1 = 0.695f;

            var secGo = new GameObject($"ShopSection_{affType}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            secGo.layer = gameObject.layer;
            var secRt = secGo.GetComponent<RectTransform>();
            secRt.SetParent(_screenRoot, false);
            SetRect(_screenRoot, secGo, x0, y0, x1, y1);

            var secImg = secGo.GetComponent<Image>();
            if (sectionBgSprite != null)
            {
                secImg.sprite = sectionBgSprite;
                secImg.type = Image.Type.Sliced;
                secImg.color = shopActive ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.75f, 0.78f, 0.85f, 0.75f);
            }
            else
            {
                secImg.color = shopActive ? RogueUiFactory.CardBgColor : new Color(0.08f, 0.11f, 0.18f, 0.65f);
            }
            secImg.raycastTarget = false;

            const int secCols = 2;
            var secRows = Mathf.Max(3, Mathf.CeilToInt(offers.Count / (float)secCols));
            var slotSize = secRows <= 3 ? 88f : 72f;

            const float padX = 0.08f;
            const float padY = 0.05f;
            var stepX = (1f - padX * 2f) / secCols;
            var stepY = (1f - padY * 2f) / secRows;

            for (var s = 0; s < offers.Count; s++)
            {
                var shopOffer = offers[s];
                var col = s % secCols;
                var row = s / secCols;
                var cx = padX + (col + 0.5f) * stepX;
                var cy = 1f - padY - (row + 0.5f) * stepY;

                var price = shopOffer.GetEffectivePrice(discountPct);
                var canAfford = !shopOffer.Sold && _run.GetCurrency(shopOffer.CurrencyId) >= price;

                var slotGo = new GameObject($"ShopSlot_{affType}_{s}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                slotGo.layer = gameObject.layer;
                var sr = slotGo.GetComponent<RectTransform>();
                sr.SetParent(secRt, false);
                sr.anchorMin = new Vector2(cx, cy);
                sr.anchorMax = new Vector2(cx, cy);
                sr.pivot = new Vector2(0.5f, 0.5f);
                sr.anchoredPosition = Vector2.zero;
                sr.sizeDelta = new Vector2(slotSize, slotSize);

                var slotBgImg = slotGo.GetComponent<Image>();
                slotBgImg.sprite = slotNormal;
                slotBgImg.type = Image.Type.Simple;
                slotBgImg.useSpriteMesh = true;
                slotBgImg.preserveAspect = true;

                // Sold offers are completely cleared like HP2 UiAppStoreSlot (dim empty frame, no icon/price/tooltip)
                if (shopOffer.Sold)
                {
                    slotBgImg.color = new Color(1f, 1f, 1f, 0.45f);
                    slotBgImg.raycastTarget = false;
                    continue;
                }

                slotBgImg.color = !shopActive
                    ? new Color(0.48f, 0.52f, 0.60f, 0.58f)
                    : canAfford
                    ? Color.white
                    : new Color(0.66f, 0.68f, 0.75f, 0.80f);

                var itemDef = _resolveItemDef(shopOffer);
                var sprite = _resolveOfferSprite(shopOffer, itemDef);
                if (sprite != null)
                {
                    var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    iconGo.layer = gameObject.layer;
                    var ir = iconGo.GetComponent<RectTransform>();
                    ir.SetParent(sr, false);
                    ir.anchorMin = new Vector2(0.5f, 0.5f);
                    ir.anchorMax = new Vector2(0.5f, 0.5f);
                    ir.pivot = new Vector2(0.5f, 0.5f);
                    ir.anchoredPosition = Vector2.zero;
                    var img = iconGo.GetComponent<Image>();
                    img.sprite = sprite;
                    img.useSpriteMesh = true;
                    img.preserveAspect = true;
                    img.SetNativeSize();
                    img.color = !shopActive
                        ? new Color(0.55f, 0.58f, 0.64f, 0.45f)
                        : canAfford
                        ? Color.white
                        : new Color(0.70f, 0.70f, 0.75f, 0.62f);
                    img.raycastTarget = false;
                }
                else
                {
                    var fb = RogueUiFactory.CreateTmpText("Name", sr, shopOffer.DisplayName, 11f, RogueUiFactory.TextLightColor, TextAlignmentOptions.Center, "exo_demibold", "exo_demibold_phone");
                    fb.color = !shopActive ? new Color(0.7f, 0.7f, 0.75f, 0.45f) : Color.white;
                    SetRect(sr, fb.gameObject, 0.06f, 0.10f, 0.94f, 0.90f);
                }

                // Lower-right text-only cost matching HP2 UiAppStoreSlot countLabelPro
                var alphaMult = !shopActive ? 0.50f : (canAfford ? 1f : 0.78f);
                var numColor = !canAfford && shopActive
                    ? new Color(1f, 0.42f, 0.42f, alphaMult)
                    : new Color(priceColor.r, priceColor.g, priceColor.b, alphaMult);

                var priceLbl = RogueUiFactory.CreateTmpText(
                    "CountLabel",
                    sr,
                    $"{price}",
                    slotSize >= 80f ? 26f : 22f,
                    numColor,
                    TextAlignmentOptions.BottomRight,
                    "exo_bold",
                    "exo_bold_phone");
                priceLbl.raycastTarget = false;
                var plr = priceLbl.rectTransform;
                plr.anchorMin = new Vector2(1f, 0f);
                plr.anchorMax = new Vector2(1f, 0f);
                plr.pivot = new Vector2(1f, 0f);
                plr.anchoredPosition = new Vector2(2f, -6f);
                plr.sizeDelta = new Vector2(slotSize * 0.75f, 30f);

                var beh = slotGo.AddComponent<RogueShopSlotBehavior>();
                beh.CanvasRoot = _dragRoot;
                beh.Offer = shopOffer;
                beh.ItemDef = itemDef;
                beh.IconSprite = sprite;
                beh.NormalSlotSprite = slotNormal;
                beh.OverSlotSprite = slotOver;
                beh.BackgroundImage = slotBgImg;
                beh.CanAfford = canAfford;
                beh.CanPurchase = shopActive;
                beh.EffectivePrice = price;
                beh.TooltipDirection = (q == 0 && GetTargetPhoneX() < -100f)
                    ? CardinalDirection.EAST
                    : CardinalDirection.NORTH;
            }
        }

        // Top-left: Compact Girl Removal card shrunk to the left with 2x portrait bottom-anchored to card bottom
        BuildRemovalCard(_screenRoot, shopActive);
    }

    private static (PuzzleAffectionType Type, Color Color) ResolveShopCurrencyStyle(RelativeId currencyId)
    {
        if (currencyId == PuzzleAffectionId.Flirtation) return (PuzzleAffectionType.FLIRTATION, RogueUiFactory.Hp2FlirtText);
        if (currencyId == PuzzleAffectionId.Romance) return (PuzzleAffectionType.ROMANCE, RogueUiFactory.Hp2RomanceText);
        if (currencyId == PuzzleAffectionId.Sexuality) return (PuzzleAffectionType.SEXUALITY, RogueUiFactory.Hp2SexualityText);
        return (PuzzleAffectionType.TALENT, RogueUiFactory.Hp2TalentText);
    }

    private void BuildRemovalCard(Transform parent, bool shopActive)
    {
        if (!_run.Shop.RemovalCandidateGirlId.HasValue) return;

        var remId = _run.Shop.RemovalCandidateGirlId.Value;
        var remDef = ModInterface.GameData?.GetGirl(remId);
        var remName = _catalog.GetGirl(remId)?.Name ?? "Girl";
        var remPrice = RogueBalanceConfig.ApplyDiscount(_run.Shop.RemovalBasePrice, _run.GetShopDiscountPercent());
        var remCurr = RogueShopGenerator.GetTokenDisplayName(_run.Shop.RemovalCurrencyId);
        var guardErr = string.Empty;
        var canRem = shopActive
            && !_run.Shop.RemovalPurchased
            && _run.GetCurrency(_run.Shop.RemovalCurrencyId) >= remPrice
            && RogueWinnabilityGuard.CanRemoveGirl(_run, _catalog, remId, out guardErr);

        // Panel shrunk to the left; oversized portrait bottom sits flush on panel bottom and rises out the top/left
        var card = RogueUiFactory.CreateCardPanel(
            "RemovalCard",
            parent,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            shopActive ? RogueUiFactory.CardBgColor : new Color(0.08f, 0.11f, 0.18f, 0.65f));
        SetRect(parent, card, 0.035f, 0.725f, 0.565f, 0.865f);

        var remLabel = _run.Shop.RemovalPurchased
            ? $"{remName} removed"
            : !shopActive
            ? $"Remove {remName} ({remPrice} {remCurr}) — Locked"
            : $"Remove {remName} ({remPrice} {remCurr})";
        var remBtn = RogueUiFactory.CreateButton("RemoveOfferBtn", card.transform, remLabel, 14, () =>
        {
            if (RogueRunManager.PurchaseShopRemoval(_run, _catalog, out _))
            {
                RogueUiAudio.PlayPurchase();
            }
            else
            {
                RogueUiAudio.PlayReject();
            }
            _onShopMutated?.Invoke();
            BuildActiveTabContent();
        }, canRem);
        SetRect(card.transform, remBtn.gameObject, 0.25f, 0.14f, 0.96f, 0.86f);
        if (!canRem)
        {
            var disabledMsg = !shopActive
                ? "Shop is view-only right now. Take an Action (Rest / Rap / Talk) first."
                : guardErr;
            if (!string.IsNullOrEmpty(disabledMsg))
            {
                var tt = remBtn.gameObject.AddComponent<RogueHoverTooltipBehavior>();
                tt.SimpleText = disabledMsg;
                tt.Direction = CardinalDirection.NORTH;
            }
        }

        // Oversized (2x) clickable cellphone portrait anchored to bottom edge of RemovalCard
        var portraitSprite = remDef != null ? (remDef.GetPortrait(false) ?? remDef.GetHead(false)) : null;
        if (portraitSprite != null)
        {
            var btnGo = new GameObject("RemovalPortraitBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGo.layer = gameObject.layer;
            var pr = btnGo.GetComponent<RectTransform>();
            pr.SetParent(card.transform, false);
            pr.anchorMin = new Vector2(0f, 0f);
            pr.anchorMax = new Vector2(0f, 0f);
            pr.pivot = new Vector2(0f, 0f);
            pr.anchoredPosition = new Vector2(-14f, 0f);
            pr.sizeDelta = new Vector2(150f, 150f);

            var img = btnGo.GetComponent<Image>();
            img.sprite = portraitSprite;
            img.useSpriteMesh = true;
            img.preserveAspect = true;
            img.color = _run.Shop.RemovalPurchased
                ? new Color(1f, 1f, 1f, 0.35f)
                : !shopActive
                ? new Color(0.7f, 0.7f, 0.75f, 0.55f)
                : Color.white;
            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                RogueUiAudio.PlayPhoneTab();
                _inspectedGirlId = remId;
                SwitchTab(PhoneTabs.Inspector);
            });

            var tt = btnGo.AddComponent<RogueHoverTooltipBehavior>();
            tt.SimpleText = $"Inspect {remName}\nClick to view profile";
            tt.Direction = CardinalDirection.EAST;
        }
    }

    internal void BuildGirlsTab()
    {
        var girls = _run.Girls;
        const int cols = 6;
        const int rowsPerPage = 2;
        const int perPage = cols * rowsPerPage;
        var totalPages = Mathf.Max(1, Mathf.CeilToInt(girls.Count / (float)perPage));
        _girlsPageIndex = Mathf.Clamp(_girlsPageIndex, 0, totalPages - 1);

        var title = RogueUiFactory.CreateTmpText(
            "GirlsHeader",
            _screenRoot,
            totalPages > 1
                ? $"Run Roster ({_run.ActiveGirlCount}/{girls.Count} Active) — Page {_girlsPageIndex + 1}/{totalPages}"
                : $"Run Roster ({_run.ActiveGirlCount}/{girls.Count} Active) — Click any girl to inspect",
            17f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        SetRect(_screenRoot, title.gameObject, 0.14f, 0.915f, 0.86f, 0.985f);

        if (totalPages > 1)
        {
            var prevBtn = RogueUiFactory.CreateButton("GirlsPrevBtn", _screenRoot, "<", 15, () =>
            {
                _girlsPageIndex = (_girlsPageIndex - 1 + totalPages) % totalPages;
                BuildActiveTabContent();
            });
            SetRect(_screenRoot, prevBtn.gameObject, 0.03f, 0.92f, 0.12f, 0.985f);

            var nextBtn = RogueUiFactory.CreateButton("GirlsNextBtn", _screenRoot, ">", 15, () =>
            {
                _girlsPageIndex = (_girlsPageIndex + 1) % totalPages;
                BuildActiveTabContent();
            });
            SetRect(_screenRoot, nextBtn.gameObject, 0.88f, 0.92f, 0.97f, 0.985f);
        }

        var slotNormal = RogueUiSprites.GetGirlsSlot();
        var slotOver = RogueUiSprites.GetGirlsSlotOver();
        var barNormal = RogueUiSprites.GetGirlsBar();
        var barOver = RogueUiSprites.GetGirlsBarOver();

        const float left = 0.03f;
        const float right = 0.97f;
        const float top = 0.90f;
        const float bottom = 0.03f;
        var w = (right - left) / cols;
        var h = (top - bottom) / rowsPerPage;

        var startIdx = _girlsPageIndex * perPage;
        for (var i = 0; i < perPage && (startIdx + i) < girls.Count; i++)
        {
            var gs = girls[startIdx + i];
            var col = i % cols;
            var row = i / cols;

            var girlDef = ModInterface.GameData?.GetGirl(gs.GirlId);
            var meta = _catalog.GetGirl(gs.GirlId);
            var removed = gs.Removed;

            // Root clickable card (154 x 240, matching HP2 AppGirls 150x250 slot proportions, zero corner badges)
            var cardGo = new GameObject($"GirlSlot_{gs.GirlId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardGo.layer = gameObject.layer;
            cardGo.GetComponent<RectTransform>().SetParent(_screenRoot, false);
            SetRect(_screenRoot, cardGo, left + col * w + 0.005f, top - (row + 1) * h + 0.008f, left + (col + 1) * w - 0.005f, top - row * h - 0.008f);

            var bgImg = cardGo.GetComponent<Image>();
            bgImg.sprite = slotNormal;
            bgImg.type = slotNormal != null && slotNormal.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = slotNormal != null
                ? (removed ? new Color(0.45f, 0.45f, 0.52f, 0.78f) : Color.white)
                : (removed ? new Color(0.10f, 0.12f, 0.16f, 0.72f) : RogueUiFactory.CardBgColor);

            // Full-size portrait scaled uniformly across all characters (no per-container shrink/masking; may escape bounds)
            var portrait = girlDef != null ? (girlDef.GetPortrait(false) ?? girlDef.GetHead(true)) : null;
            if (portrait != null)
            {
                var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                pGo.layer = gameObject.layer;
                var pRt = pGo.GetComponent<RectTransform>();
                pRt.SetParent(cardGo.transform, false);
                pRt.anchorMin = new Vector2(0.5f, 0.20f);
                pRt.anchorMax = new Vector2(0.5f, 0.20f);
                pRt.pivot = new Vector2(0.5f, 0f);
                pRt.anchoredPosition = Vector2.zero;
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = portrait;
                pImg.useSpriteMesh = true;
                pImg.preserveAspect = true;
                pImg.SetNativeSize();
                pRt.localScale = new Vector3(0.84f, 0.84f, 1f);
                pImg.color = removed ? new Color(0.42f, 0.42f, 0.46f, 0.60f) : Color.white;
                pImg.raycastTarget = false;
            }

            // Bottom name + level bar matching AppGirls ui_app_girls_bar
            var barGo = new GameObject("NameBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barGo.layer = gameObject.layer;
            barGo.GetComponent<RectTransform>().SetParent(cardGo.transform, false);
            SetRect(cardGo.transform, barGo, 0.02f, 0.02f, 0.98f, 0.24f);
            var barImg = barGo.GetComponent<Image>();
            barImg.sprite = barNormal;
            barImg.type = barNormal != null && barNormal.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            barImg.color = barNormal != null
                ? (removed ? new Color(0.48f, 0.48f, 0.55f, 0.85f) : Color.white)
                : new Color(0.06f, 0.10f, 0.18f, 0.92f);
            barImg.raycastTarget = false;

            var statusTag = removed ? "<color=#FF8888>REMOVED</color>" : $"<color=#FFE077>Lv {gs.RelationshipLevel}</color>";
            var lbl = RogueUiFactory.CreateTmpText(
                "Name",
                barGo.transform,
                $"{meta?.Name ?? gs.GirlId.ToString()}\n<size=11>{statusTag}</size>",
                14f,
                removed ? new Color(0.68f, 0.70f, 0.76f, 0.95f) : Color.white,
                TextAlignmentOptions.Center,
                "exo_demibold",
                "exo_demibold_phone");
            lbl.raycastTarget = false;
            SetRect(barGo.transform, lbl.gameObject, 0.04f, 0.04f, 0.96f, 0.96f);

            var girlId = gs.GirlId;
            var btn = cardGo.GetComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(() =>
            {
                RogueUiAudio.PlayPhoneTab();
                _inspectedGirlId = girlId;
                SwitchTab(PhoneTabs.Inspector);
            });

            var hover = cardGo.AddComponent<RogueGirlSlotHoverBehavior>();
            hover.SlotImg = bgImg;
            hover.SlotNormal = slotNormal;
            hover.SlotOver = slotOver;
            hover.BarImg = barImg;
            hover.BarNormal = barNormal;
            hover.BarOver = barOver;
        }
    }

    internal void BuildInspectorTab()
    {
        // Uses the Girls tab screen background (no ui_app_profile_background or vertical divider line),
        // with card panels re-framing every section cleanly.
        var state = _run.GetGirl(_inspectedGirlId);
        var meta = _catalog.GetGirl(_inspectedGirlId);
        var girlDef = ModInterface.GameData?.GetGirl(_inspectedGirlId);
        if (state == null || meta == null)
        {
            var empty = RogueUiFactory.CreateTmpText("Empty", _screenRoot, "Select a girl from the Girls tab to inspect.", 19f, RogueUiFactory.TextMutedColor, TextAlignmentOptions.Center, "exo_demibold", "exo_demibold_phone");
            SetRect(_screenRoot, empty.gameObject, 0.1f, 0.2f, 0.9f, 0.8f);
            return;
        }

        // Top-Left Card: Head + Identity + Status + Glued Link
        var identityCard = RogueUiFactory.CreateCardPanel("IdentityCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, identityCard, 0.025f, 0.72f, 0.485f, 0.965f);

        if (girlDef != null)
        {
            var headSprite = girlDef.GetHead(false) ?? girlDef.GetHead(true);
            if (headSprite != null)
            {
                var headGo = new GameObject("GirlHead", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                headGo.layer = gameObject.layer;
                var hr = headGo.GetComponent<RectTransform>();
                hr.SetParent(identityCard.transform, false);
                hr.anchorMin = new Vector2(0.15f, 0.50f);
                hr.anchorMax = new Vector2(0.15f, 0.50f);
                hr.pivot = new Vector2(0.5f, 0.5f);
                hr.anchoredPosition = Vector2.zero;
                var hi = headGo.GetComponent<Image>();
                hi.sprite = headSprite;
                hi.useSpriteMesh = true;
                hi.preserveAspect = true;
                hi.SetNativeSize();
                hi.color = state.Removed ? new Color(0.55f, 0.55f, 0.6f, 0.75f) : Color.white;
                var tt = headGo.AddComponent<RogueHoverTooltipBehavior>();
                tt.SimpleText = $"{meta.Name} • Age {girlDef.girlAge}\nLv {state.RelationshipLevel} • Dated {state.TimesDated}x{(state.Removed ? "\n(Removed from pool)" : string.Empty)}";
                tt.Direction = CardinalDirection.NORTH;
            }
        }

        var gluedText = string.Empty;
        if (state.GluedPartnerId.HasValue)
        {
            var partnerName = _catalog.GetGirl(state.GluedPartnerId.Value)?.Name ?? state.GluedPartnerId.Value.ToString();
            gluedText = $"\n<color=#FF88DD>Glued to {partnerName}</color>";
        }

        var nameHeader = RogueUiFactory.CreateTmpText(
            "ProfileHeader",
            identityCard.transform,
            $"<b>{meta.Name}</b>  <size=14>({(state.Removed ? "<color=#FF7777>REMOVED</color>" : "<color=#77FFBB>ACTIVE</color>")})</size>\n" +
            $"Lv {state.RelationshipLevel}  •  Dated {state.TimesDated}x  •  Age {girlDef?.girlAge ?? 0}{gluedText}",
            17f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.MidlineLeft,
            "exo_demibold",
            "exo_demibold_phone");
        SetRect(identityCard.transform, nameHeader.gameObject, 0.29f, 0.08f, 0.97f, 0.92f);

        // Mid-Left Card: Favorite & Least Favorite + Smoothie Run Multipliers
        var prefsCard = RogueUiFactory.CreateCardPanel("PrefsCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, prefsCard, 0.025f, 0.455f, 0.485f, 0.70f);

        var favBg = RogueUiSprites.GetProfileFavBg();
        BuildProfileFavBadge(prefsCard.transform, "FavMost", meta.FavoriteTokenId, isMost: true, favBg, 0.03f, 0.36f, 0.485f, 0.92f);
        BuildProfileFavBadge(prefsCard.transform, "FavLeast", meta.LeastFavoriteTokenId, isMost: false, favBg, 0.515f, 0.36f, 0.97f, 0.92f);

        var multInfo = RogueUiFactory.CreateTmpText(
            "MultInfo",
            prefsCard.transform,
            $"Run Stat Upgrades — <color=#66FFAA>{RogueShopGenerator.GetTokenDisplayName(meta.FavoriteTokenId)} Lv {_run.GetTokenStatLevel(meta.FavoriteTokenId)}</color>  |  <color=#FF8888>{RogueShopGenerator.GetTokenDisplayName(meta.LeastFavoriteTokenId)} Lv {_run.GetTokenStatLevel(meta.LeastFavoriteTokenId)}</color>",
            13f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.Center,
            "exo_demibold",
            "exo_demibold_phone");
        SetRect(prefsCard.transform, multInfo.gameObject, 0.03f, 0.05f, 0.97f, 0.32f);

        // Bottom-Left Card: Baggage (3) + Gifts (4)
        var itemsCard = RogueUiFactory.CreateCardPanel("ItemsCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, itemsCard, 0.025f, 0.035f, 0.485f, 0.435f);

        var bagLabel = RogueUiFactory.CreateTmpText("BagLbl", itemsCard.transform, "Baggage (3)", 14f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.MidlineLeft, "exo_bold", "exo_bold_phone");
        SetRect(itemsCard.transform, bagLabel.gameObject, 0.04f, 0.80f, 0.96f, 0.95f);

        var smallSlotSprite = RogueUiSprites.GetPhoneItemSlotSmall() ?? RogueUiSprites.GetPhoneItemSlot();
        for (var i = 0; i < RogueBalanceConfig.BAGGAGE_POOL_SIZE; i++)
        {
            var bagId = i < state.BaggagePool.Count ? state.BaggagePool[i] : RelativeId.Default;
            var bagDef = _tryGetItem(bagId);
            var unlocked = bagId != RelativeId.Default && state.UnlockedBaggage.Contains(bagId);
            var x0 = 0.04f + i * 0.19f;
            var slot = CreateInspectorSlot(itemsCard.transform, $"BagSlot_{i}", smallSlotSprite, bagDef?.itemSprite, unlocked,
                unlocked ? new Color(1f, 0.85f, 0.92f, 1f) : new Color(0.5f, 0.5f, 0.55f, 0.55f),
                x0, 0.47f, x0 + 0.165f, 0.78f);

            var tt = slot.AddComponent<RogueHoverTooltipBehavior>();
            tt.ItemDef = bagDef;
            tt.SimpleText = bagDef == null ? "Locked Baggage\n(Unlock via Rap)" : null;
            tt.Direction = (GetTargetPhoneX() < -100f && i == 0)
                ? CardinalDirection.EAST
                : CardinalDirection.NORTH;
        }

        var giftLabel = RogueUiFactory.CreateTmpText("GiftLbl", itemsCard.transform, $"Gift & Passive Slots ({state.HeldItems.Count}/{state.UnlockedSlots})", 14f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.MidlineLeft, "exo_bold", "exo_bold_phone");
        SetRect(itemsCard.transform, giftLabel.gameObject, 0.04f, 0.33f, 0.96f, 0.46f);

        var slotSprite = RogueUiSprites.GetPhoneItemSlot();
        for (var i = 0; i < RogueBalanceConfig.MAX_UNLOCKED_SLOTS; i++)
        {
            var isUnlocked = i < state.UnlockedSlots;
            var hasItem = isUnlocked && i < state.HeldItems.Count;
            var itemDef = hasItem ? _tryGetItem(state.HeldItems[i]) : null;
            var x0 = 0.04f + i * 0.235f;
            var slot = CreateInspectorSlot(itemsCard.transform, $"GiftSlot_{i}", slotSprite, itemDef?.itemSprite, isUnlocked,
                isUnlocked ? Color.white : new Color(0.45f, 0.45f, 0.5f, 0.5f),
                x0, 0.04f, x0 + 0.205f, 0.33f);

            var tt = slot.AddComponent<RogueHoverTooltipBehavior>();
            tt.ItemDef = itemDef;
            tt.SimpleText = !isUnlocked ? "Locked Slot\n(Unlock via Rap)" : (hasItem ? null : "Empty Gift Slot");
            tt.Direction = (GetTargetPhoneX() < -100f && i == 0)
                ? CardinalDirection.EAST
                : CardinalDirection.NORTH;
        }

        // Right Card: Compatible Partners
        var pairsCard = RogueUiFactory.CreateCardPanel("PairsCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, pairsCard, 0.505f, 0.035f, 0.975f, 0.965f);

        var pairsHdr = RogueUiFactory.CreateTmpText("PairsHdr", pairsCard.transform, "Compatible Partners", 16f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.MidlineLeft, "exo_bold", "exo_bold_phone");
        SetRect(pairsCard.transform, pairsHdr.gameObject, 0.04f, 0.88f, _isStandalone ? 0.66f : 0.96f, 0.97f);

        if (_isStandalone)
        {
            var backBtn = RogueUiFactory.CreateButton(
                "InspectorBackBtn",
                pairsCard.transform,
                "Close",
                14,
                Close);
            SetRect(pairsCard.transform, backBtn.gameObject, 0.67f, 0.885f, 0.96f, 0.965f);
        }

        var pairBgSprite = RogueUiSprites.GetPairsBg();
        var wingsIcon = RogueUiSprites.GetHeaderWings();
        var partners = meta.CompatiblePartners.ToList();
        const int pCols = 2;
        for (var i = 0; i < partners.Count && i < 10; i++)
        {
            var pId = partners[i];
            var pMeta = _catalog.GetGirl(pId);
            var pState = _run.GetGirl(pId);
            var pDef = ModInterface.GameData?.GetGirl(pId);
            var winged = _run.HasWingsForPair(_inspectedGirlId, pId);
            var pRemoved = pState == null || pState.Removed;

            var col = i % pCols;
            var row = i / pCols;
            var x0 = 0.04f + col * 0.47f;
            var y1 = 0.86f - row * 0.162f;

            var pGo = new GameObject($"Partner_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            pGo.layer = gameObject.layer;
            pGo.GetComponent<RectTransform>().SetParent(pairsCard.transform, false);
            SetRect(pairsCard.transform, pGo, x0, y1 - 0.145f, x0 + 0.45f, y1);

            var pImg = pGo.GetComponent<Image>();
            if (pairBgSprite != null)
            {
                pImg.sprite = pairBgSprite;
                pImg.type = pairBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                pImg.color = pRemoved ? new Color(0.55f, 0.55f, 0.60f, 0.65f) : Color.white;
            }
            else
            {
                pImg.color = pRemoved ? RogueUiFactory.BtnDisabledColor : RogueUiFactory.BtnNormalColor;
            }

            if (pDef?.GetHead(true) != null)
            {
                var hGo = new GameObject("Head", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                hGo.layer = gameObject.layer;
                var hr = hGo.GetComponent<RectTransform>();
                hr.SetParent(pGo.transform, false);
                hr.anchorMin = new Vector2(0.16f, 0.50f);
                hr.anchorMax = new Vector2(0.16f, 0.50f);
                hr.pivot = new Vector2(0.5f, 0.5f);
                hr.anchoredPosition = Vector2.zero;
                var hImg = hGo.GetComponent<Image>();
                hImg.sprite = pDef.GetHead(true);
                hImg.useSpriteMesh = true;
                hImg.preserveAspect = true;
                hImg.SetNativeSize();
                hImg.color = pRemoved ? new Color(0.5f, 0.5f, 0.5f, 0.55f) : Color.white;
                hImg.raycastTarget = false;
            }

            var statusStr = winged ? "<color=#FFE066>★ Wings</color>" : (pRemoved ? "<color=#FF8888>Removed</color>" : $"Lv {pState.RelationshipLevel}");
            var pTxt = RogueUiFactory.CreateTmpText(
                "Label",
                pGo.transform,
                $"{pMeta?.Name ?? pId.ToString()}\n<size=12>{statusStr}</size>",
                14f,
                Color.white,
                TextAlignmentOptions.MidlineLeft,
                "exo_demibold",
                "exo_demibold_phone");
            pTxt.raycastTarget = false;
            SetRect(pGo.transform, pTxt.gameObject, 0.30f, 0.06f, 0.80f, 0.94f);

            if (winged && wingsIcon != null)
            {
                var wGo = new GameObject("WingsIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                wGo.layer = gameObject.layer;
                var wr = wGo.GetComponent<RectTransform>();
                wr.SetParent(pGo.transform, false);
                wr.anchorMin = new Vector2(0.88f, 0.50f);
                wr.anchorMax = new Vector2(0.88f, 0.50f);
                wr.pivot = new Vector2(0.5f, 0.5f);
                wr.anchoredPosition = Vector2.zero;
                var wi = wGo.GetComponent<Image>();
                wi.sprite = wingsIcon;
                wi.useSpriteMesh = true;
                wi.preserveAspect = true;
                wi.SetNativeSize();
                wi.raycastTarget = false;
            }

            var btn = pGo.GetComponent<Button>();
            btn.targetGraphic = pImg;
            btn.onClick.AddListener(() =>
            {
                RogueUiAudio.PlayPhoneTab();
                _inspectedGirlId = pId;
                BuildActiveTabContent();
            });
        }
    }

    internal void BuildStatsTab()
    {
        var title = RogueUiFactory.CreateTmpText(
            "StatsTitle",
            _screenRoot,
            "Simulation Stats & Winged Pairs",
            20f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        SetRect(_screenRoot, title.gameObject, 0.05f, 0.88f, 0.95f, 0.97f);

        // Top-Left Card: Run Progress + Next-Date Modifier Totals (no food buff icons)
        var startMoves = RogueBalanceConfig.GetStartingInDateMoves(_run);
        var goalArgs = RogueBalanceConfig.CalculateDateGoal(_run, RogueModInterface.DateTypes.Get(DateTypes.Double));
        var projGoal = goalArgs.ComputeFinalGoal();

        var summaryCard = RogueUiFactory.CreateCardPanel("RunSummaryCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, summaryCard, 0.03f, 0.48f, 0.49f, 0.87f);

        var passionNote = _run.NextDateModifiers.StartingPassion > 0
            ? $"  (<color=#FF88BB>+{_run.NextDateModifiers.StartingPassion} Spark Fizz</color>)"
            : string.Empty;
        var sentNote = _run.NextDateModifiers.StartingSentiment > 0
            ? $"  (<color=#66FFAA>+{_run.NextDateModifiers.StartingSentiment} Spark Fizz</color>)"
            : string.Empty;
        var movesNote = _run.NextDateModifiers.BonusInDateMoves > 0
            ? $" (<color=#66FFAA>+{_run.NextDateModifiers.BonusInDateMoves} Energy Gel</color>)"
            : string.Empty;
        var goalNote = goalArgs.ModifierLabels.Count > 0
            ? $" (<color=#66FFAA>{string.Join(", ", goalArgs.ModifierLabels)}</color>)"
            : string.Empty;

        var summaryText = RogueUiFactory.CreateTmpText(
            "SummaryText",
            summaryCard.transform,
            $"<b>Round:</b> {_run.RoundNumber}   •   <b>Dates:</b> {_run.CompletedDates}\n" +
            $"<b>Wings:</b> {_run.WingedPairs.Count} / {_run.RequiredWings}   •   <b>Pool:</b> {_run.ActiveGirlCount}/{_run.Girls.Count}\n" +
            $"<b>Reserve Moves:</b> {_run.ReserveMoves}   •   <b>Runs Won:</b> {_profile.RunsCompleted}\n" +
            $"<b>Next Moves:</b> {startMoves}{movesNote}\n" +
            $"<b>Next Est. Goal:</b> {projGoal}{goalNote}\n" +
            $"<b>Start Passion/Sent:</b> {_run.NextDateModifiers.StartingPassion}/{_run.NextDateModifiers.StartingSentiment}" +
            (passionNote.Length > 0 || sentNote.Length > 0 ? " <color=#66FFAA>(Spark Fizz)</color>" : string.Empty),
            14f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.MidlineLeft,
            "exo_demibold",
            "exo_demibold_phone");
        SetRect(summaryCard.transform, summaryText.gameObject, 0.05f, 0.05f, 0.95f, 0.95f);

        // Top-Right Card: Currencies, Smoothie Levels & Active Pool Earner Counts
        var currCard = RogueUiFactory.CreateCardPanel("CurrCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, currCard, 0.51f, 0.48f, 0.97f, 0.87f);

        PuzzleAffectionType[] affTypes =
        {
            PuzzleAffectionType.TALENT,
            PuzzleAffectionType.FLIRTATION,
            PuzzleAffectionType.ROMANCE,
            PuzzleAffectionType.SEXUALITY
        };
        RelativeId[] affIds =
        {
            PuzzleAffectionId.Talent,
            PuzzleAffectionId.Flirtation,
            PuzzleAffectionId.Romance,
            PuzzleAffectionId.Sexuality
        };

        var activeGirls = _run.GetActiveGirls().ToList();
        for (var i = 0; i < 4; i++)
        {
            var y1 = 0.92f - i * 0.22f;
            var y0 = y1 - 0.19f;
            var plate = RogueUiSprites.GetPairStatPlate(affTypes[i]);
            if (plate != null)
            {
                var pGo = new GameObject($"Plate_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                pGo.layer = gameObject.layer;
                pGo.GetComponent<RectTransform>().SetParent(currCard.transform, false);
                SetRect(currCard.transform, pGo, 0.03f, y0, 0.97f, y1);
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = plate;
                pImg.type = plate.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                pImg.color = new Color(1f, 1f, 1f, 0.88f);
                pImg.raycastTarget = false;
            }

            var sp = RogueUiSprites.GetPairStatIcon(affTypes[i]) ?? RogueUiSprites.GetProfileToken(affTypes[i]) ?? RogueUiSprites.GetHeaderAffection(affTypes[i]);
            if (sp != null)
            {
                var iGo = new GameObject($"Tok_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iGo.layer = gameObject.layer;
                var ir = iGo.GetComponent<RectTransform>();
                ir.SetParent(currCard.transform, false);
                var cy = (y0 + y1) * 0.5f;
                ir.anchorMin = new Vector2(0.10f, cy);
                ir.anchorMax = new Vector2(0.10f, cy);
                ir.pivot = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = Vector2.zero;
                var img = iGo.GetComponent<Image>();
                img.sprite = sp;
                img.useSpriteMesh = true;
                img.preserveAspect = true;
                img.SetNativeSize();
            }

            var tName = RogueShopGenerator.GetTokenDisplayName(affIds[i]);
            var curr = _run.GetCurrency(affIds[i]);
            var lv = _run.GetTokenStatLevel(affIds[i]);
            var earners = 0;
            for (var g = 0; g < activeGirls.Count; g++)
            {
                var m = _catalog.GetGirl(activeGirls[g].GirlId);
                if (m != null && m.FavoriteTokenId == affIds[i]) earners++;
            }

            var txt = RogueUiFactory.CreateTmpText(
                $"TokTxt_{i}",
                currCard.transform,
                $"<b>{tName}:</b> {curr}  •  Lv {lv} (+{lv * 12}%)  •  {earners} earners",
                14f,
                RogueUiFactory.TextLightColor,
                TextAlignmentOptions.MidlineLeft,
                "exo_demibold",
                "exo_demibold_phone");
            SetRect(currCard.transform, txt.gameObject, 0.17f, y0, 0.95f, y1);
        }

        // Bottom-Left Card: Winged Pairs Earned
        var wingsCard = RogueUiFactory.CreateCardPanel("WingedPairsCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, wingsCard, 0.03f, 0.04f, 0.56f, 0.45f);

        var wingsHdr = RogueUiFactory.CreateTmpText("WingsHdr", wingsCard.transform, $"Winged Pairs ({_run.WingedPairs.Count}/{_run.RequiredWings})", 15f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.MidlineLeft, "exo_bold", "exo_bold_phone");
        SetRect(wingsCard.transform, wingsHdr.gameObject, 0.04f, 0.80f, 0.96f, 0.95f);

        if (_run.WingedPairs.Count == 0)
        {
            var noneTxt = RogueUiFactory.CreateTmpText("NoneWings", wingsCard.transform, "No pairs winged yet.\nEarn wings by winning Double Dates with Compatible pairs!", 14f, RogueUiFactory.TextMutedColor, TextAlignmentOptions.Center, "exo_demibold", "exo_demibold_phone");
            SetRect(wingsCard.transform, noneTxt.gameObject, 0.06f, 0.10f, 0.94f, 0.78f);
        }
        else
        {
            var pairBg = RogueUiSprites.GetPairsBg();
            for (var i = 0; i < _run.WingedPairs.Count && i < 6; i++)
            {
                var wp = _run.WingedPairs[i];
                var col = i % 2;
                var row = i / 2;
                var x0 = 0.03f + col * 0.48f;
                var y1 = 0.78f - row * 0.25f;

                var itemGo = new GameObject($"WingPair_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                itemGo.layer = gameObject.layer;
                itemGo.GetComponent<RectTransform>().SetParent(wingsCard.transform, false);
                SetRect(wingsCard.transform, itemGo, x0, y1 - 0.22f, x0 + 0.46f, y1);
                var bg = itemGo.GetComponent<Image>();
                if (pairBg != null)
                {
                    bg.sprite = pairBg;
                    bg.type = pairBg.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    bg.color = Color.white;
                }
                else
                {
                    bg.color = new Color(0.18f, 0.22f, 0.36f, 0.92f);
                }

                var lDef = ModInterface.GameData?.GetGirl(wp.GirlA);
                var rDef = ModInterface.GameData?.GetGirl(wp.GirlB);
                if (lDef?.GetHead(true) != null)
                {
                    var lh = new GameObject("LHead", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    lh.layer = gameObject.layer;
                    lh.GetComponent<RectTransform>().SetParent(itemGo.transform, false);
                    SetRect(itemGo.transform, lh, 0.03f, 0.10f, 0.22f, 0.90f);
                    var li = lh.GetComponent<Image>();
                    li.sprite = lDef.GetHead(true);
                    li.preserveAspect = true;
                }
                if (rDef?.GetHead(true) != null)
                {
                    var rh = new GameObject("RHead", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    rh.layer = gameObject.layer;
                    rh.GetComponent<RectTransform>().SetParent(itemGo.transform, false);
                    SetRect(itemGo.transform, rh, 0.78f, 0.10f, 0.97f, 0.90f);
                    var ri = rh.GetComponent<Image>();
                    ri.sprite = rDef.GetHead(true);
                    ri.preserveAspect = true;
                }

                var lName = _catalog.GetGirl(wp.GirlA)?.Name ?? wp.GirlA.ToString();
                var rName = _catalog.GetGirl(wp.GirlB)?.Name ?? wp.GirlB.ToString();
                var pt = RogueUiFactory.CreateTmpText("Names", itemGo.transform, $"{lName} & {rName}", 12f, Color.white, TextAlignmentOptions.Center, "exo_demibold", "exo_demibold_phone");
                SetRect(itemGo.transform, pt.gameObject, 0.22f, 0.06f, 0.78f, 0.94f);
            }
        }

        // Bottom-Right Card: Active Relics & Challenges
        var modCard = RogueUiFactory.CreateCardPanel("ModCard", _screenRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, RogueUiFactory.CardBgColor);
        SetRect(_screenRoot, modCard, 0.58f, 0.04f, 0.97f, 0.45f);

        var modHdr = RogueUiFactory.CreateTmpText("ModHdr", modCard.transform, "Active Relics & Challenges", 15f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.MidlineLeft, "exo_bold", "exo_bold_phone");
        SetRect(modCard.transform, modHdr.gameObject, 0.05f, 0.80f, 0.95f, 0.95f);

        var modLines = new List<string>();
        if (_run.Relics != null && _run.Relics.Count > 0)
        {
            for (var i = 0; i < _run.Relics.Count; i++)
            {
                var rel = RogueModInterface.Relics.Get(_run.Relics[i]);
                if (rel != null)
                {
                    modLines.Add($"<color=#FFD659>[{rel.Name}]</color> {rel.Description}");
                }
            }
        }
        if (_run.ActiveChallenges != null && _run.ActiveChallenges.Count > 0)
        {
            var sorted = _run.ActiveChallenges
                .Select(c => RogueModInterface.Challenges.Get(c))
                .Where(c => c != null)
                .OrderBy(c => c.Order)
                .Select(c => c.Description);
            modLines.AddRange(sorted);
        }
        var chBody = modLines.Count > 0
            ? string.Join("\n", modLines)
            : "None active (Standard Rogue Date rules).";

        var modText = RogueUiFactory.CreateTmpText(
            "ModText",
            modCard.transform,
            chBody,
            13f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.TopLeft,
            "exo_demibold",
            "exo_demibold_phone");
        SetRect(modCard.transform, modText.gameObject, 0.05f, 0.06f, 0.95f, 0.78f);
    }

    private void BuildProfileFavBadge(Transform parent, string name, RelativeId tokenId, bool isMost, Sprite favBg, float x0, float y0, float x1, float y1)
    {
        var box = RogueUiFactory.CreateCardPanel(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.white);
        if (favBg != null)
        {
            var bi = box.GetComponent<Image>();
            bi.sprite = favBg;
            bi.type = favBg.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bi.color = Color.white;
        }
        SetRect(parent, box, x0, y0, x1, y1);

        var affType = tokenId == PuzzleAffectionId.Flirtation ? PuzzleAffectionType.FLIRTATION
            : tokenId == PuzzleAffectionId.Romance ? PuzzleAffectionType.ROMANCE
            : tokenId == PuzzleAffectionId.Sexuality ? PuzzleAffectionType.SEXUALITY
            : PuzzleAffectionType.TALENT;

        var badgeSp = isMost ? RogueUiSprites.GetProfileFavMost() : RogueUiSprites.GetProfileFavLeast();
        if (badgeSp != null)
        {
            var bGo = new GameObject("Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bGo.layer = gameObject.layer;
            bGo.GetComponent<RectTransform>().SetParent(box.transform, false);
            SetRect(box.transform, bGo, 0.04f, 0.14f, 0.24f, 0.86f);
            var img = bGo.GetComponent<Image>();
            img.sprite = badgeSp;
            img.preserveAspect = true;
        }

        var tokSp = RogueUiSprites.GetProfileToken(affType);
        if (tokSp != null)
        {
            var tGo = new GameObject("Tok", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            tGo.layer = gameObject.layer;
            tGo.GetComponent<RectTransform>().SetParent(box.transform, false);
            SetRect(box.transform, tGo, 0.24f, 0.16f, 0.44f, 0.84f);
            var img = tGo.GetComponent<Image>();
            img.sprite = tokSp;
            img.preserveAspect = true;
        }

        var txt = RogueUiFactory.CreateTmpText(
            "Lbl",
            box.transform,
            $"{(isMost ? "Loves" : "Hates")}\n<b>{RogueShopGenerator.GetTokenDisplayName(tokenId)}</b>",
            13f,
            isMost ? new Color(0.55f, 1f, 0.72f, 1f) : new Color(1f, 0.60f, 0.60f, 1f),
            TextAlignmentOptions.MidlineLeft,
            "exo_demibold",
            "exo_demibold_phone");
        SetRect(box.transform, txt.gameObject, 0.47f, 0.06f, 0.96f, 0.94f);
    }

    private GameObject CreateInspectorSlot(Transform parent, string name, Sprite slotSprite, Sprite itemSprite, bool active, Color bgColor, float x0, float y0, float x1, float y1)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        go.GetComponent<RectTransform>().SetParent(parent, false);
        SetRect(parent, go, x0, y0, x1, y1);

        var bg = go.GetComponent<Image>();
        bg.sprite = slotSprite;
        bg.useSpriteMesh = true;
        bg.preserveAspect = true;
        bg.color = bgColor;

        if (itemSprite != null)
        {
            var iGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iGo.layer = gameObject.layer;
            var ir = iGo.GetComponent<RectTransform>();
            ir.SetParent(go.transform, false);
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            var img = iGo.GetComponent<Image>();
            img.sprite = itemSprite;
            img.useSpriteMesh = true;
            img.preserveAspect = true;
            img.SetNativeSize();
            img.color = active ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.45f);
            img.raycastTarget = false;
        }
        return go;
    }

    private void AddBg(Transform parent, string name, Sprite sp)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        var r = go.GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.raycastTarget = false;
    }

    private static void SetRect(Transform parent, GameObject go, float x0, float y0, float x1, float y1)
    {
        var r = go.GetComponent<RectTransform>();
        if (r.parent != parent) r.SetParent(parent, false);
        r.anchorMin = new Vector2(x0, y0);
        r.anchorMax = new Vector2(x1, y1);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        ReleaseStandalonePause();
        if (_standaloneInstance == this)
        {
            _standaloneInstance = null;
        }
    }
}

internal sealed class RogueGirlSlotHoverBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image SlotImg;
    public Sprite SlotNormal;
    public Sprite SlotOver;
    public Image BarImg;
    public Sprite BarNormal;
    public Sprite BarOver;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SlotImg != null && SlotOver != null) SlotImg.sprite = SlotOver;
        if (BarImg != null && BarOver != null) BarImg.sprite = BarOver;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (SlotImg != null && SlotNormal != null) SlotImg.sprite = SlotNormal;
        if (BarImg != null && BarNormal != null) BarImg.sprite = BarNormal;
    }
}
