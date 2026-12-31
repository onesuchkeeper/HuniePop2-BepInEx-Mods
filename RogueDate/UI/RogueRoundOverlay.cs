using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using HarmonyLib;
using Hp2BaseMod;
using Hp2BaseMod.Ui;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Rogue Date UI overlay replacing the vanilla cellphone UI during runs:
/// - Floating HP2-styled Top HUD capsules (Round/Pool, next In-Date MOVES, RESERVE, Est. GOAL, Wings, 4 Fruits, Settings)
/// - Centered Active Challenges badge strip below the Top HUD
/// - Persistent HP2-styled bottom Cellphone Dock (Shop, Girls Roster, Girl Inspector, Stats)
/// - Modded Location Select cards with bottom location-name buttons
/// - Persistent edge baggage & gift strips during Actions, Shop, and Date Choice
/// - Actions & Date Choice rendered as dynamically tinted HP2 Action Bubbles
/// </summary>
internal sealed class RogueRoundOverlay : MonoBehaviour
{
    private static readonly FieldInfo F_DYN_END = AccessTools.Field(typeof(EnergyTrailBehavior), "_dynamicEndPosition");
    private static readonly FieldInfo F_END_OFF = AccessTools.Field(typeof(EnergyTrailBehavior), "_endPositionOffset");

    private RogueRunState _run;
    private RogueProfileData _profile;
    private RogueGirlCatalog _catalog;
    private Action<int> _onTravelToLocation;
    private Action<IRogueDateType, RogueDateChoiceOption> _onLaunchDateInPlace;
    private Action<RogueGauntletMatchups> _onLaunchBoss;
    private Action _onFinishSoloRemovalToHolodeck;
    private Action _onExitToHolodeck;

    private RectTransform _topBarRoot;
    private Vector2 _topBarShownPos;
    private bool _topBarAnimatedIn;
    private RectTransform _hubButtonsRoot;
    private bool? _hubButtonsWasLeft;
    private RectTransform _edgeStripsRoot;
    private RectTransform _contentRoot;
    private RogueCellphoneDock _dock;

    private TextMeshProUGUI _roundPoolText;
    private TextMeshProUGUI _inDateMovesHudText;
    private TextMeshProUGUI _reserveHudText;
    private TextMeshProUGUI _goalHudText;
    private TextMeshProUGUI _wingsHudText;
    private TextMeshProUGUI _talHudText;
    private TextMeshProUGUI _flrHudText;
    private TextMeshProUGUI _romHudText;
    private TextMeshProUGUI _sexHudText;

    // Transient UI state
    private bool _isPlayingTalkCutscene;
    private bool _isClosingTransition;
    private bool _edgeStripsShownForOffer;
    private int _bossPageIndex;
    private readonly List<RectTransform> _locationSlotCards = new();

    public static RogueRoundOverlay Create(
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        Action<int> onTravelToLocation,
        Action<IRogueDateType, RogueDateChoiceOption> onLaunchDateInPlace,
        Action<RogueGauntletMatchups> onLaunchBoss,
        Action onFinishSoloRemovalToHolodeck,
        Action onExitToHolodeck)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null || canvas.windowContainerLow == null) return null;

        var parent = canvas.GetComponent<RectTransform>() ?? canvas.windowContainerLow.parent;
        var rootGo = new GameObject("RogueDate_RoundOverlay", typeof(RectTransform), typeof(CanvasGroup));
        rootGo.layer = canvas.windowContainerLow.gameObject.layer;

        var rect = rootGo.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        if (canvas.effectsContainerHigh != null && canvas.effectsContainerHigh.transform.parent == parent)
        {
            rect.SetSiblingIndex(canvas.effectsContainerHigh.transform.GetSiblingIndex());
        }
        else if (canvas.headerContainer != null && canvas.headerContainer.parent == parent)
        {
            rect.SetSiblingIndex(canvas.headerContainer.GetSiblingIndex());
        }
        else if (canvas.windowContainerLow.parent == parent)
        {
            rect.SetSiblingIndex(canvas.windowContainerLow.GetSiblingIndex() + 1);
        }
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        var overlay = rootGo.AddComponent<RogueRoundOverlay>();
        overlay.Initialize(
            profile,
            catalog,
            onTravelToLocation,
            onLaunchDateInPlace,
            onLaunchBoss,
            onFinishSoloRemovalToHolodeck,
            onExitToHolodeck);
        return overlay;
    }

    private void Initialize(
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        Action<int> onTravelToLocation,
        Action<IRogueDateType, RogueDateChoiceOption> onLaunchDateInPlace,
        Action<RogueGauntletMatchups> onLaunchBoss,
        Action onFinishSoloRemovalToHolodeck,
        Action onExitToHolodeck)
    {
        _profile = profile;
        _run = profile.ActiveRun;
        _catalog = catalog;
        _onTravelToLocation = onTravelToLocation;
        _onLaunchDateInPlace = onLaunchDateInPlace;
        _onLaunchBoss = onLaunchBoss;
        _onFinishSoloRemovalToHolodeck = onFinishSoloRemovalToHolodeck;
        _onExitToHolodeck = onExitToHolodeck;

        var bodyGo = new GameObject("ContentRoot", typeof(RectTransform), typeof(CanvasGroup));
        bodyGo.layer = gameObject.layer;
        _contentRoot = bodyGo.GetComponent<RectTransform>();
        _contentRoot.SetParent(transform, false);
        _contentRoot.anchorMin = Vector2.zero;
        _contentRoot.anchorMax = Vector2.one;
        _contentRoot.offsetMin = new Vector2(18f, 16f);
        _contentRoot.offsetMax = new Vector2(-18f, -84f);

        BuildHubPhoneButtonsBar();

        _dock = RogueCellphoneDock.Create(
            transform,
            transform,
            _profile,
            _catalog,
            ResolveShopItemDef,
            ResolveOfferSprite,
            TryGetItemSafe,
            HandleCloseShopToDateChoice,
            HandleShopOrInspectorMutated);

        // Edge strips sit ABOVE ContentRoot (side drop zones) and CellphoneDock so hover tooltips always trigger cleanly
        var edgeGo = new GameObject("EdgeStripsRoot", typeof(RectTransform));
        edgeGo.layer = gameObject.layer;
        _edgeStripsRoot = edgeGo.GetComponent<RectTransform>();
        _edgeStripsRoot.SetParent(transform, false);
        _edgeStripsRoot.anchorMin = Vector2.zero;
        _edgeStripsRoot.anchorMax = Vector2.one;
        _edgeStripsRoot.offsetMin = Vector2.zero;
        _edgeStripsRoot.offsetMax = new Vector2(0f, -74f);

        BuildTopHud();
    }

    private void BuildTopHud()
    {
        var bar = new GameObject("TopHudBar", typeof(RectTransform));
        bar.layer = gameObject.layer;
        _topBarRoot = bar.GetComponent<RectTransform>();
        _topBarRoot.SetParent(transform, false);
        _topBarRoot.anchorMin = new Vector2(0.5f, 1f);
        _topBarRoot.anchorMax = new Vector2(0.5f, 1f);
        _topBarRoot.pivot = new Vector2(0.5f, 1f);
        _topBarRoot.anchoredPosition = new Vector2(0f, -8f);
        _topBarRoot.sizeDelta = new Vector2(1580f, 54f);
        _topBarShownPos = _topBarRoot.anchoredPosition;

        _roundPoolText = BuildHudSlotCapsule(bar.transform, "RoundPool", RogueUiSprites.GetHeaderRound(), -672f, 200f, RogueUiFactory.Hp2CyanText, "exo_demibold", "exo_demibold_phone", 21f, "Current Round & Active Girls in Pool");
        _inDateMovesHudText = BuildHudSlotCapsule(bar.transform, "Moves", RogueUiSprites.GetHeaderMoves(), -485f, 154f, new Color(1f, 0.94f, 0.55f, 1f), "exo_demibold", "exo_demibold_phone", 22f, "Starting In-Date Moves for next date (includes Energy Gel bonus)");
        _reserveHudText = BuildHudSlotCapsule(bar.transform, "Reserve", RogueUiSprites.GetHeaderReserve(), -315f, 166f, new Color(0.45f, 1f, 0.85f, 1f), "exo_demibold", "exo_demibold_phone", 22f, "Shared Reserve Moves across all dates");
        _goalHudText = BuildHudSlotCapsule(bar.transform, "Goal", RogueUiSprites.GetHeaderGoal(), -142f, 160f, RogueUiFactory.AccentGoldColor, "exo_demibold", "exo_demibold_phone", 21f, "Projected Next Date Affection Goal (includes Escalation & Holo-Mint)");
        _wingsHudText = BuildHudSlotCapsule(bar.transform, "Wings", RogueUiSprites.GetHeaderWings(), 8f, 120f, RogueUiFactory.Hp2WingsText, "exo_demibold", "exo_demibold_wings", 24f, "Winged Pairs Earned / Required");
        _talHudText = BuildHudSlotCapsule(bar.transform, "Tal", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.TALENT), 138f, 122f, RogueUiFactory.Hp2TalentText, "exo_demibold", "exo_demibold_fruit_talent", 24f);
        _flrHudText = BuildHudSlotCapsule(bar.transform, "Flr", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.FLIRTATION), 266f, 122f, RogueUiFactory.Hp2FlirtText, "exo_demibold", "exo_demibold_fruit_flirtation", 24f);
        _romHudText = BuildHudSlotCapsule(bar.transform, "Rom", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.ROMANCE), 394f, 122f, RogueUiFactory.Hp2RomanceText, "exo_demibold", "exo_demibold_fruit_romance", 24f);
        _sexHudText = BuildHudSlotCapsule(bar.transform, "Sex", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.SEXUALITY), 522f, 122f, RogueUiFactory.Hp2SexualityText, "exo_demibold", "exo_demibold_fruit_sexuality", 24f);

        var settingsBtn = RogueUiFactory.CreateButton(
            "SettingsBtn",
            bar.transform,
            "Settings",
            15,
            ToggleSettingsModal);
        var sr = settingsBtn.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.5f, 0.5f);
        sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.pivot = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(672f, 0f);
        sr.sizeDelta = new Vector2(146f, 44f);

        PuzzleMovePoolHud.BuildActiveChallengesStrip(bar.transform, _run);
    }

    private void BuildHubPhoneButtonsBar()
    {
        var barGo = new GameObject("HubPhoneButtonsBar", typeof(RectTransform), typeof(CanvasGroup));
        barGo.layer = gameObject.layer;
        _hubButtonsRoot = barGo.GetComponent<RectTransform>();
        _hubButtonsRoot.SetParent(transform, false);
        _hubButtonsRoot.sizeDelta = new Vector2(542f, 176f);
    }

    private void RefreshHubPhoneButtonsBar()
    {
        if (_hubButtonsRoot == null) return;

        for (var i = _hubButtonsRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(_hubButtonsRoot.GetChild(i).gameObject);
        }

        if (_run == null || _isClosingTransition || _isPlayingTalkCutscene)
        {
            _hubButtonsRoot.gameObject.SetActive(false);
            _hubButtonsWasLeft = null;
            return;
        }

        var atHolodeck = RogueModInterface.Phases.Get(_run.PhaseId)?.IsHolodeckPhase == true;
        _hubButtonsRoot.gameObject.SetActive(true);

        if (atHolodeck)
        {
            _hubButtonsRoot.anchorMin = Vector2.zero;
            _hubButtonsRoot.anchorMax = Vector2.zero;
            _hubButtonsRoot.pivot = Vector2.zero;
            _hubButtonsRoot.anchoredPosition = new Vector2(24f, 18f);
        }
        else
        {
            _hubButtonsRoot.anchorMin = new Vector2(0.5f, 0f);
            _hubButtonsRoot.anchorMax = new Vector2(0.5f, 0f);
            _hubButtonsRoot.pivot = new Vector2(0.5f, 0f);
            _hubButtonsRoot.anchoredPosition = new Vector2(0f, 18f);
        }

        var targetPos = _hubButtonsRoot.anchoredPosition;
        if (_hubButtonsWasLeft != atHolodeck)
        {
            _hubButtonsWasLeft = atHolodeck;
            RogueUiAnimations.RiseFromBottom(_hubButtonsRoot, targetPos, 110f, 0.34f);
        }
        else
        {
            _hubButtonsRoot.anchoredPosition = targetPos;
        }

        CreateHubPhoneButton(0f, "store", "STORE", PhoneTabs.Shop);
        CreateHubPhoneButton(182f, "girls", "GIRLS", PhoneTabs.Girls);
        CreateHubPhoneButton(364f, "stats", "STATS", PhoneTabs.Stats);
    }

    private void CreateHubPhoneButton(float xPos, string spriteKey, string fallbackLabel, RelativeId targetTabId)
    {
        var hubSprite = spriteKey == "stats"
            ? RogueUiSprites.GetHubStatsButton()
            : RogueUiSprites.GetHubPhoneButton(spriteKey);

        // Outer hit target (178 x 176) matching MainScene HubButtonStore / HubButtonGirls
        var go = new GameObject($"HubPhoneBtn_{spriteKey}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(_hubButtonsRoot, false);
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(178f, 176f);
        rect.anchoredPosition = new Vector2(xPos + 89f, 0f);

        var hitImg = go.GetComponent<Image>();
        hitImg.color = Color.clear;

        // InnerButton matches MainScene InnerButton (alpha 0.6 normal -> 1.0 & scale 1.05 on hover)
        var innerGo = new GameObject("InnerButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        innerGo.layer = gameObject.layer;
        var innerRt = innerGo.GetComponent<RectTransform>();
        innerRt.SetParent(rect, false);
        innerRt.anchorMin = new Vector2(0.5f, 0.5f);
        innerRt.anchorMax = new Vector2(0.5f, 0.5f);
        innerRt.pivot = new Vector2(0.5f, 0.5f);
        innerRt.sizeDelta = new Vector2(178f, 176f);
        innerRt.anchoredPosition = Vector2.zero;

        var innerCg = innerGo.GetComponent<CanvasGroup>();
        innerCg.alpha = 0.6f;
        innerCg.blocksRaycasts = false;

        var innerImg = innerGo.GetComponent<Image>();
        innerImg.raycastTarget = false;
        if (hubSprite != null)
        {
            innerImg.sprite = hubSprite;
            innerImg.SetNativeSize();
            innerImg.color = Color.white;
        }
        else
        {
            innerImg.color = RogueUiFactory.BtnNormalColor;
            var lbl = RogueUiFactory.CreateTmpText("Lbl", innerRt, fallbackLabel, 20f, Color.white, TextAlignmentOptions.Center, "exo_bold", "exo_bold_phone");
            lbl.raycastTarget = false;
        }

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = hitImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            if (_dock == null) return;
            if (targetTabId == PhoneTabs.Shop) _dock.OpenShop();
            else if (targetTabId == PhoneTabs.Girls) _dock.OpenGirls();
            else if (targetTabId == PhoneTabs.Stats) _dock.OpenStats();
            else _dock.Open(targetTabId);
        });

        var hubHover = go.AddComponent<RogueHubButtonBehavior>();
        hubHover.InnerRect = innerRt;
        hubHover.InnerCanvasGroup = innerCg;
        hubHover.Button = btn;
    }

    private TextMeshProUGUI BuildHudSlotCapsule(
        Transform parent,
        string key,
        Sprite iconSprite,
        float xPos,
        float width,
        Color textColor,
        string fontName,
        string matName,
        float fontSize,
        string tooltip = null)
    {
        var slotSprite = RogueUiSprites.GetHeaderSlot();
        var go = new GameObject($"{key}_Slot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(xPos, 0f);
        rt.sizeDelta = new Vector2(width, 46f);

        var bg = go.GetComponent<Image>();
        if (slotSprite != null)
        {
            bg.sprite = slotSprite;
            bg.type = slotSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = Color.white;
        }
        else
        {
            bg.color = RogueUiFactory.PanelBgColor;
        }

        if (iconSprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.layer = gameObject.layer;
            var ir = iconGo.GetComponent<RectTransform>();
            ir.SetParent(rt, false);
            ir.anchorMin = new Vector2(0f, 0.5f);
            ir.anchorMax = new Vector2(0f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = new Vector2(22f, 0f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.useSpriteMesh = true;
            iconImg.preserveAspect = true;
            iconImg.SetNativeSize();
            iconImg.raycastTarget = false;
        }

        var txt = RogueUiFactory.CreateTmpText($"{key}_Val", rt, "0", fontSize, textColor, TextAlignmentOptions.MidlineRight, fontName, matName);
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.offsetMin = new Vector2(iconSprite != null ? 46f : 10f, 0f);
        txt.rectTransform.offsetMax = new Vector2(-12f, 0f);

        if (!string.IsNullOrEmpty(tooltip))
        {
            bg.raycastTarget = true;
            AttachSimpleTooltip(go, tooltip, CardinalDirection.SOUTH);
        }
        else
        {
            bg.raycastTarget = false;
        }

        return txt;
    }

    private void Update()
    {
        if (_isPlayingTalkCutscene || _isClosingTransition || RogueDragDropContext.IsDragging) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (RogueSettingsModal.ActiveInstance != null)
            {
                RogueSettingsModal.ActiveInstance.CloseAnimated();
            }
            else if (_dock != null && _dock.IsOpen && _run?.PhaseId != Phases.Shop)
            {
                _dock.Close();
            }
            else
            {
                RogueSettingsModal.Show(transform, _onExitToHolodeck, canExitToHolodeck: true);
            }
        }
    }

    private void TogglePhoneDock()
    {
        if (_dock == null) return;
        if (_dock.IsOpen)
        {
            if (_run?.PhaseId == Phases.Shop)
            {
                RogueUiAudio.PlayPhoneTab();
                _dock.OpenShop();
            }
            else
            {
                _dock.Close();
            }
            return;
        }

        if (_run?.PhaseId == Phases.Shop)
        {
            _dock.OpenShop();
        }
        else
        {
            _dock.OpenGirls();
        }
    }

    private void ToggleSettingsModal()
    {
        if (RogueSettingsModal.ActiveInstance != null)
        {
            RogueSettingsModal.ActiveInstance.CloseAnimated();
            return;
        }
        RogueSettingsModal.Show(transform, _onExitToHolodeck, canExitToHolodeck: true);
    }

    private void OpenInspectorForGirl(RelativeId girlId)
    {
        if (_dock == null) return;
        _dock.OpenInspector(girlId);
    }

    public void HideAllForTransition()
    {
        RogueDragDropContext.HideAllTooltips();
        RogueDragDropContext.EndDrag();
        ClearContent();
        SlideOutAndClearEdgeStrips();
        _edgeStripsShownForOffer = false;
        if (_dock != null && _dock.IsOpen)
        {
            _dock.Close();
        }
        if (_hubButtonsRoot != null)
        {
            _hubButtonsRoot.gameObject.SetActive(false);
            _hubButtonsWasLeft = null;
        }
        _topBarAnimatedIn = false;
        RogueUiAnimations.SlideToTop(_topBarRoot, _topBarShownPos, 120f, 0.30f);
    }

    public void BeginSlideOutAndSelfDestroy()
    {
        var cg = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        HideAllForTransition();

        var tw = DOVirtual.DelayedCall(0.32f, () =>
        {
            if (this != null && gameObject != null)
            {
                Destroy(gameObject);
            }
        }).SetTarget(gameObject);
        tw.Play();
    }

    public void RefreshView()
    {
        _isClosingTransition = false;
        var rootCg = _contentRoot?.GetComponent<CanvasGroup>();
        if (rootCg != null)
        {
            rootCg.blocksRaycasts = true;
        }

        RogueDragDropContext.HideAllTooltips();
        RogueDragDropContext.EndDrag();
        if (_topBarRoot != null)
        {
            _topBarRoot.gameObject.SetActive(true);
            if (!_topBarAnimatedIn)
            {
                _topBarAnimatedIn = true;
                RogueUiAnimations.SlideFromTop(_topBarRoot, _topBarShownPos, 120f, 0.40f);
            }
            else
            {
                _topBarRoot.anchoredPosition = _topBarShownPos;
            }
        }

        if (_run == null)
        {
            ClearContent();
            ClearEdgeStrips();
            ShowRunEndedSummary(victory: false, "Run ended.");
            return;
        }

        UpdateTopHud();
        ClearContent();
        RefreshHubPhoneButtonsBar();

        var phase = RogueModInterface.Phases.Get(_run.PhaseId);
        if (phase == null)
        {
            _run.PhaseId = Phases.LocationSelect;
            phase = RogueModInterface.Phases.Get(Phases.LocationSelect);
        }

        var showEdges = phase?.ShowLocationEdgeStrips == true;
        if (showEdges)
        {
            RefreshEdgeStrips(!_edgeStripsShownForOffer);
            _edgeStripsShownForOffer = true;
        }
        else
        {
            if (_edgeStripsShownForOffer)
            {
                SlideOutAndClearEdgeStrips();
            }
            else
            {
                ClearEdgeStrips();
            }
            if (phase?.IsHolodeckPhase == true)
            {
                _edgeStripsShownForOffer = false;
            }
        }

        if (_isPlayingTalkCutscene)
        {
            return;
        }

        phase?.BuildView(new RoguePhaseViewContext(_run, _profile, _catalog, _contentRoot, this));
    }

    private void UpdateTopHud()
    {
        if (_run == null) return;

        if (_roundPoolText != null)
        {
            _roundPoolText.text = $"R{_run.RoundNumber} ({_run.ActiveGirlCount})";
        }

        if (_inDateMovesHudText != null)
        {
            var startMoves = RogueBalanceConfig.GetStartingInDateMoves(_run);
            var hasBonus = startMoves > RogueBalanceConfig.STARTING_IN_DATE_MOVES;
            _inDateMovesHudText.text = hasBonus
                ? $"<color=#66FFAA>{startMoves}</color>"
                : $"{startMoves}";
        }

        if (_reserveHudText != null)
        {
            _reserveHudText.text = $"{_run.ReserveMoves}";
        }

        if (_goalHudText != null)
        {
            var goalArgs = RogueBalanceConfig.CalculateDateGoal(
                _run,
                RogueModInterface.DateTypes.Get(DateTypes.Double));
            var nextGoal = goalArgs.ComputeFinalGoal();
            _goalHudText.text = goalArgs.ModifierLabels.Count > 0
                ? $"<color=#66FFAA>{nextGoal}</color>"
                : $"{nextGoal}";
        }

        if (_wingsHudText != null) _wingsHudText.text = $"{_run.WingedPairs.Count}/{_run.RequiredWings}";
        if (_talHudText != null) _talHudText.text = $"{_run.GetCurrency(PuzzleAffectionId.Talent)}";
        if (_flrHudText != null) _flrHudText.text = $"{_run.GetCurrency(PuzzleAffectionId.Flirtation)}";
        if (_romHudText != null) _romHudText.text = $"{_run.GetCurrency(PuzzleAffectionId.Romance)}";
        if (_sexHudText != null) _sexHudText.text = $"{_run.GetCurrency(PuzzleAffectionId.Sexuality)}";

        if (_topBarRoot != null)
        {
            PuzzleMovePoolHud.BuildActiveChallengesStrip(_topBarRoot, _run);
        }
    }

    private void ClearContent()
    {
        RogueDragDropContext.HideAllTooltips();
        _locationSlotCards.Clear();
        RogueUiAnimations.KillSubtreeTweens(_contentRoot);
        for (var i = _contentRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(_contentRoot.GetChild(i).gameObject);
        }
    }

    private void SlideOutAndClearEdgeStrips()
    {
        if (_edgeStripsRoot == null) return;
        for (var i = _edgeStripsRoot.childCount - 1; i >= 0; i--)
        {
            var child = _edgeStripsRoot.GetChild(i) as RectTransform;
            if (child == null) continue;
            var isRight = child.name.StartsWith("Right", StringComparison.Ordinal);
            var targetX = child.anchoredPosition.x + (isRight ? 160f : -160f);
            var go = child.gameObject;
            var tw = child.DOAnchorPosX(targetX, 0.28f, false)
                .SetEase(Ease.InCubic)
                .SetTarget(child)
                .OnComplete(() =>
                {
                    if (go != null) Destroy(go);
                });
            tw.Play();
            RogueUiAnimations.Track(go, tw);
        }
    }

    private void ClearEdgeStrips()
    {
        if (_edgeStripsRoot == null) return;
        RogueUiAnimations.KillSubtreeTweens(_edgeStripsRoot);
        for (var i = _edgeStripsRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(_edgeStripsRoot.GetChild(i).gameObject);
        }
    }

    private void OnDestroy()
    {
        RogueDragDropContext.HideAllTooltips();
        RogueDragDropContext.EndDrag();
        RogueUiAnimations.KillSubtreeTweens(_contentRoot);
        RogueUiAnimations.KillSubtreeTweens(_edgeStripsRoot);
        RogueUiAnimations.KillSubtreeTweens(_topBarRoot);
    }

    internal void BuildLocationSelectView()
    {
        _locationSlotCards.Clear();

        var bossCard = BuildMtNymphojaroCard();
        var bossRect = bossCard.GetComponent<RectTransform>();
        _locationSlotCards.Add(bossRect);
        RogueUiAnimations.PopIn(bossRect, 0f);

        // Center Location Slots on the left-shifted puzzle grid position (-360) so holographic Celeste remains clear on the right
        Vector2[] arcCenters =
        {
            new(-680f, -25f + 130f),
            new(-360f, -245f + 130f),
            new(-40f, -25f + 130f)
        };

        for (var i = 0; i < _run.CurrentOffers.Count && i < arcCenters.Length; i++)
        {
            var card = BuildFinderStyleLocationCard(_run.CurrentOffers[i], i, arcCenters[i]);
            var cardRect = card.GetComponent<RectTransform>();
            _locationSlotCards.Add(cardRect);
            RogueUiAnimations.PopIn(cardRect, 0.055f * (i + 1));
        }
    }//832/2 416 is the center

    private void AnimateLocationSlotsClose(bool slideTopBarToo, Action onComplete)
    {
        if (_isClosingTransition) return;
        _isClosingTransition = true;
        RogueDragDropContext.HideAllTooltips();

        var rootCg = _contentRoot?.GetComponent<CanvasGroup>();
        if (rootCg != null)
        {
            rootCg.blocksRaycasts = false;
        }

        if (slideTopBarToo)
        {
            _topBarAnimatedIn = false;
            RogueUiAnimations.SlideToTop(_topBarRoot, _topBarShownPos);
        }

        if (_locationSlotCards.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        var lastIdx = _locationSlotCards.Count - 1;
        for (var i = 0; i < _locationSlotCards.Count; i++)
        {
            var cardRect = _locationSlotCards[i];
            var delay = 0.035f * i;
            if (i == lastIdx)
            {
                RogueUiAnimations.PopOut(cardRect, delay, 0.22f, onComplete);
            }
            else
            {
                RogueUiAnimations.PopOut(cardRect, delay, 0.22f);
            }
        }
    }

    private GameObject BuildMtNymphojaroCard()
    {
        var unlocked = _run.CanChallengeBoss;
        var center = new Vector2(-360f, 200f + 130f);
        var half = new Vector2(220f, 106f);
        var card = RogueUiFactory.CreateCardPanel(
            "MtNymphojaroCard",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            center - half,
            center + half,
            unlocked ? new Color(0.28f, 0.10f, 0.26f, 0.96f) : new Color(0.10f, 0.12f, 0.18f, 0.92f));

        var moxieDef = ModInterface.GameData?.GetGirl(GirlId.Moxie);
        var jewnDef = ModInterface.GameData?.GetGirl(GirlId.Jewn);
        if (moxieDef != null)
        {
            var head = moxieDef.GetHead(false) ?? moxieDef.GetHead(true);
            if (head != null)
            {
                var h = AddSpriteImage("MoxieHead", card.transform, head, new Vector2(0.24f, 0.57f), new Vector2(0.24f, 0.57f));
                h.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                h.rectTransform.anchoredPosition = Vector2.zero;
                h.SetNativeSize();
            }
        }
        if (jewnDef != null)
        {
            var head = jewnDef.GetHead(false) ?? jewnDef.GetHead(true);
            if (head != null)
            {
                var h = AddSpriteImage("JewnHead", card.transform, head, new Vector2(0.76f, 0.57f), new Vector2(0.76f, 0.57f));
                h.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                h.rectTransform.anchoredPosition = Vector2.zero;
                h.SetNativeSize();
            }
        }

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            card.transform,
            "Mt. Nymphojaro",
            22f,
            unlocked ? RogueUiFactory.AccentGoldColor : RogueUiFactory.TextMutedColor,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        PositionRect(title.gameObject, 0.05f, 0.79f, 0.95f, 0.97f);

        var hasWings = _run.WingedPairs.Count >= _run.RequiredWings;
        var bossLabel = unlocked
            ? (_run.HasOddBossOpening
                ? $"Mt. Nymphojaro (1 Solo + {_run.RequiredGauntletPairs} Pairs)"
                : $"Mt. Nymphojaro ({_run.RequiredGauntletPairs} Pairs)")
            : !hasWings
            ? $"LOCKED - {_run.WingedPairs.Count}/{_run.RequiredWings} Wings"
            : $"LOCKED - Need {RogueBalanceConfig.MIN_GIRL_POOL_SIZE}+ Girls";

        var actionBtn = RogueUiFactory.CreateButton(
            "BossChallengeBtn",
            card.transform,
            bossLabel,
            15,
            () => AnimateLocationSlotsClose(slideTopBarToo: false, () =>
            {
                _run.PhaseId = Phases.BossGauntlet;
                RefreshView();
            }),
            unlocked,
            unlocked ? new Color(0.58f, 0.16f, 0.36f, 0.98f) : RogueUiFactory.BtnDisabledColor);
        PositionRect(actionBtn.gameObject, 0.08f, 0.06f, 0.92f, 0.33f);
        return card;
    }

    private GameObject BuildFinderStyleLocationCard(RogueLocationOffer offer, int offerIndex, Vector2 centerOffset)
    {
        const float halfW = 156f;
        const float halfH = 104f;

        var card = RogueUiFactory.CreateCardPanel(
            $"LocArcCard_{offerIndex}",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            centerOffset - new Vector2(halfW, halfH),
            centerOffset + new Vector2(halfW, halfH),
            RogueUiFactory.CardBgColor);

        var locDef = ModInterface.GameData?.GetLocation(offer.LocationId);
        var leftDef = ModInterface.GameData?.GetGirl(offer.LeftGirlId);
        var rightDef = ModInterface.GameData?.GetGirl(offer.RightGirlId);
        var leftMeta = _catalog.GetGirl(offer.LeftGirlId);
        var rightMeta = _catalog.GetGirl(offer.RightGirlId);
        var leftState = _run.GetGirl(offer.LeftGirlId);
        var rightState = _run.GetGirl(offer.RightGirlId);

        var headSlotSprite = RogueUiSprites.GetFinderHeadSlot();
        var headSlotOverSprite = RogueUiSprites.GetFinderHeadSlotOver();
        if (leftDef != null)
        {
            if (headSlotSprite != null)
            {
                var slotBg = AddSpriteImage("LeftHeadSlot", card.transform, headSlotSprite, new Vector2(0.20f, 0.66f), new Vector2(0.20f, 0.66f));
                slotBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                slotBg.rectTransform.anchoredPosition = Vector2.zero;
                slotBg.SetNativeSize();
                slotBg.raycastTarget = false;
            }
            var btn = AddClickableHeadButton("LeftHead", card.transform, leftDef.GetHead(false) ?? leftDef.GetHead(true), new Vector2(0.20f, 0.66f), new Vector2(0.20f, 0.66f),
                () => OpenInspectorForGirl(offer.LeftGirlId));
            var btnRt = btn.GetComponent<RectTransform>();
            btnRt.pivot = new Vector2(0.5f, 0.5f);
            btnRt.anchoredPosition = Vector2.zero;
            btn.GetComponent<Image>().SetNativeSize();
            AttachSimpleTooltip(btn.gameObject, $"{leftMeta?.Name} (Lv {leftState?.RelationshipLevel ?? 0})\nClick to inspect", CardinalDirection.NORTH);
        }

        var relSlotSprite = RogueUiSprites.GetFinderRelationshipSlot();
        if (relSlotSprite != null)
        {
            var relBg = AddSpriteImage("RelSlotBg", card.transform, relSlotSprite, new Vector2(0.50f, 0.66f), new Vector2(0.50f, 0.66f));
            relBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            relBg.rectTransform.anchoredPosition = Vector2.zero;
            relBg.SetNativeSize();
            relBg.raycastTarget = false;
        }

        var (relSprite, relLabel, relShouldPulse) = ResolvePairStatusVisual(offer, leftState, rightState);
        if (relSprite != null)
        {
            var relImg = AddSpriteImage("RelSymbol", card.transform, relSprite, new Vector2(0.50f, 0.66f), new Vector2(0.50f, 0.66f));
            relImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            relImg.rectTransform.anchoredPosition = Vector2.zero;
            relImg.SetNativeSize();
            relImg.raycastTarget = true;
            AttachSimpleTooltip(relImg.gameObject, $"Relationship Status:\n{relLabel}", CardinalDirection.NORTH);

            if (relShouldPulse)
            {
                relImg.rectTransform.localScale = Vector3.one;
                var pulseSeq = DOTween.Sequence().SetLoops(-1, LoopType.Restart).SetLink(relImg.gameObject);
                pulseSeq.Insert(0f, relImg.rectTransform.DOScale(1.15f, 0.2f).SetEase(Ease.InOutSine));
                pulseSeq.Insert(0.2f, relImg.rectTransform.DOScale(1f, 0.2f).SetEase(Ease.InOutSine));
                pulseSeq.Insert(0.4f, relImg.rectTransform.DOScale(1.15f, 0.2f).SetEase(Ease.InOutSine));
                pulseSeq.Insert(0.6f, relImg.rectTransform.DOScale(1f, 0.2f).SetEase(Ease.InOutSine));
                pulseSeq.AppendInterval(0.25f);
                pulseSeq.PrependInterval(0.25f);
                pulseSeq.Play();
                RogueUiAnimations.Track(relImg.gameObject, pulseSeq);
            }
        }
        else
        {
            var relText = RogueUiFactory.CreateTmpText("RelSymbolFallback", card.transform, relLabel, 11f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.Center, "exo_demibold", "exo_demibold_phone");
            PositionRect(relText.gameObject, 0.35f, 0.50f, 0.65f, 0.82f);
        }

        if (rightDef != null)
        {
            if (headSlotSprite != null)
            {
                var slotBg = AddSpriteImage("RightHeadSlot", card.transform, headSlotSprite, new Vector2(0.80f, 0.66f), new Vector2(0.80f, 0.66f));
                slotBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                slotBg.rectTransform.anchoredPosition = Vector2.zero;
                slotBg.SetNativeSize();
                slotBg.raycastTarget = false;
            }
            var btn = AddClickableHeadButton("RightHead", card.transform, rightDef.GetHead(false) ?? rightDef.GetHead(true), new Vector2(0.80f, 0.66f), new Vector2(0.80f, 0.66f),
                () => OpenInspectorForGirl(offer.RightGirlId));
            var btnRt = btn.GetComponent<RectTransform>();
            btnRt.pivot = new Vector2(0.5f, 0.5f);
            btnRt.anchoredPosition = Vector2.zero;
            btn.GetComponent<Image>().SetNativeSize();
            AttachSimpleTooltip(btn.gameObject, $"{rightMeta?.Name} (Lv {rightState?.RelationshipLevel ?? 0})\nClick to inspect", CardinalDirection.NORTH);
        }

        var leftInfo = RogueUiFactory.CreateTmpText(
            "LeftInfo",
            card.transform,
            $"{leftMeta?.Name} (Lv {leftState?.RelationshipLevel ?? 0})",
            13f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.Center,
            "exo_demibold",
            "exo_demibold_phone");
        PositionRect(leftInfo.gameObject, 0.03f, 0.28f, 0.49f, 0.42f);

        var rightInfo = RogueUiFactory.CreateTmpText(
            "RightInfo",
            card.transform,
            $"{rightMeta?.Name} (Lv {rightState?.RelationshipLevel ?? 0})",
            13f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.Center,
            "exo_demibold",
            "exo_demibold_phone");
        PositionRect(rightInfo.gameObject, 0.51f, 0.28f, 0.97f, 0.42f);

        var locName = locDef?.locationName ?? "Location";
        var goBtn = RogueUiFactory.CreateButton("GoHereBtn", card.transform, locName, 16, () =>
        {
            RogueUiAudio.PlayLocationSelect();
            AnimateLocationSlotsClose(slideTopBarToo: true, () =>
            {
                HideAllForTransition();
                _onTravelToLocation?.Invoke(offerIndex);
            });
        }, playClickSfx: false);
        PositionRect(goBtn.gameObject, 0.09f, 0.05f, 0.91f, 0.26f);
        return card;
    }

    internal void BuildRelicChoiceView()
    {
        var choices = _run.PendingRelicChoices;
        if (choices == null || choices.Count == 0)
        {
            _run.PhaseId = Phases.LocationSelect;
            BuildLocationSelectView();
            return;
        }

        // Centered around -360 so holographic Celeste stays clear on the right
        var panel = RogueUiFactory.CreatePanel(
            "RelicDraftPanel",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-790f, -210f),
            new Vector2(70f, 270f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            panel.transform,
            "<b>WINGS EARNED! CHOOSE 1 RELIC</b>\n<size=14><color=#B8D8F0>Permanent passive modifier for the rest of this simulation</color></size>",
            20f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        PositionRect(title.gameObject, 0.04f, 0.80f, 0.96f, 0.96f);

        var count = Math.Min(3, choices.Count);
        const float left = 0.03f;
        const float right = 0.97f;
        const float gap = 0.025f;
        var cardW = (right - left - gap * (count - 1)) / count;

        for (var i = 0; i < count; i++)
        {
            var relicId = choices[i];
            var relic = RogueModInterface.Relics.Get(relicId);
            if (relic == null) continue;

            var x0 = left + i * (cardW + gap);
            var x1 = x0 + cardW;
            var card = RogueUiFactory.CreateCardPanel(
                $"RelicCard_{i}",
                panel.transform,
                new Vector2(x0, 0.06f),
                new Vector2(x1, 0.77f),
                Vector2.zero,
                Vector2.zero,
                RogueUiFactory.CardBgColor);

            var badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgeGo.layer = gameObject.layer;
            badgeGo.GetComponent<RectTransform>().SetParent(card.transform, false);
            PositionRect(badgeGo, 0.32f, 0.74f, 0.68f, 0.93f);
            var bImg = badgeGo.GetComponent<Image>();
            bImg.sprite = RogueUiSprites.GetHeaderSlot();
            bImg.type = bImg.sprite != null && bImg.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            var rgba = relic.BadgeColorRgba;
            bImg.color = new Color(((rgba >> 24) & 0xFF) / 255f, ((rgba >> 16) & 0xFF) / 255f, ((rgba >> 8) & 0xFF) / 255f, 1f);

            var badgeLbl = RogueUiFactory.CreateTmpText("BadgeLbl", badgeGo.transform, relic.ShortBadge, 22f, Color.white, TextAlignmentOptions.Center, "exo_bold", "exo_bold_phone");
            PositionRect(badgeLbl.gameObject, 0f, 0f, 1f, 1f);

            var nameTxt = RogueUiFactory.CreateTmpText(
                "Name",
                card.transform,
                $"<b>{relic.Name}</b>\n<size=12><color=#88CCFF>{relic.Category}</color></size>",
                17f,
                RogueUiFactory.AccentGoldColor,
                TextAlignmentOptions.Center,
                "exo_bold",
                "exo_bold_phone");
            PositionRect(nameTxt.gameObject, 0.06f, 0.52f, 0.94f, 0.73f);

            var descTxt = RogueUiFactory.CreateTmpText(
                "Desc",
                card.transform,
                relic.Description,
                14f,
                RogueUiFactory.TextLightColor,
                TextAlignmentOptions.Center,
                "exo_demibold",
                "exo_demibold_phone");
            PositionRect(descTxt.gameObject, 0.08f, 0.22f, 0.92f, 0.51f);

            var capturedId = relicId;
            var pickBtn = RogueUiFactory.CreateButton(
                "PickBtn",
                card.transform,
                "Take Relic",
                15,
                () =>
                {
                    if (RogueRunManager.SelectRelic(_run, capturedId))
                    {
                        RogueUiAudio.PlayFlourish();
                        RefreshView();
                    }
                });
            PositionRect(pickBtn.gameObject, 0.14f, 0.04f, 0.86f, 0.19f);
        }

        RogueUiAnimations.RiseFromBottom(panel.GetComponent<RectTransform>(), new Vector2(-360f, 30f));
    }

    internal void BuildActionsView()
    {
        var offer = _run.SelectedOffer;
        if (offer == null)
        {
            _run.PhaseId = Phases.LocationSelect;
            BuildLocationSelectView();
            return;
        }

        var leftDef = ModInterface.GameData?.GetGirl(offer.LeftGirlId);
        var rightDef = ModInterface.GameData?.GetGirl(offer.RightGirlId);
        var leftMeta = _catalog.GetGirl(offer.LeftGirlId);
        var rightMeta = _catalog.GetGirl(offer.RightGirlId);

        var actionContext = new RogueActionContext(_run, _catalog, offer, leftDef, rightDef, leftMeta, rightMeta);
        var choices = RogueModInterface.Actions.All
            .OrderBy(a => a.Order)
            .SelectMany(a => a.GetChoices(actionContext))
            .Where(c => c != null)
            .ToList();

        var positions = ComputeBubbleLayout(choices.Count, topCenterY: 200f, bottomRowY: -45f, bottomSpreadX: 215f);
        var group = new List<ActionBubbleButton>(choices.Count);

        for (var i = 0; i < choices.Count; i++)
        {
            var choice = choices[i];
            ActionBubbleButton bubble = null;
            bubble = RogueActionBubbleButton.Create(
                _contentRoot,
                choice.Key ?? $"Act_{i}",
                choice.Visual,
                choice.Label,
                positions[i],
                225f,
                choice.IsAvailable,
                choice.Tooltip,
                () =>
                {
                    var bubblePos = bubble.transform.position;
                    RogueActionBubbleButton.PlayGroupExitAndInvoke(group, bubble, () =>
                    {
                        var execContext = new RogueActionExecuteContext(
                            _run,
                            _profile,
                            _catalog,
                            offer,
                            leftDef,
                            rightDef,
                            bubblePos,
                            OpenShopImmediately,
                            playing =>
                            {
                                _isPlayingTalkCutscene = playing;
                                if (playing) RefreshView();
                            },
                            SpawnRestMovesEnergyToHud);
                        choice.Execute?.Invoke(execContext);
                    });
                },
                0.06f * i,
                group);
        }
    }

    private static Vector2[] ComputeBubbleLayout(int count, float topCenterY, float bottomRowY, float bottomSpreadX)
    {
        if (count <= 0) return Array.Empty<Vector2>();
        if (count == 1) return new[] { new Vector2(0f, (topCenterY + bottomRowY) * 0.5f) };
        if (count == 2) return new[] { new Vector2(-bottomSpreadX, 40f), new Vector2(bottomSpreadX, 40f) };
        if (count == 3)
        {
            return new[]
            {
                new Vector2(0f, topCenterY),
                new Vector2(-bottomSpreadX, bottomRowY),
                new Vector2(bottomSpreadX, bottomRowY)
            };
        }

        var result = new Vector2[count];
        var centerY = (topCenterY + bottomRowY) * 0.5f;
        var radiusX = Math.Max(bottomSpreadX, 240f);
        var radiusY = Math.Max(Math.Abs(topCenterY - bottomRowY) * 0.65f, 150f);
        for (var i = 0; i < count; i++)
        {
            var angle = Mathf.PI * 0.5f - (2f * Mathf.PI * i / count);
            result[i] = new Vector2(Mathf.Cos(angle) * radiusX, centerY + Mathf.Sin(angle) * radiusY);
        }
        return result;
    }

    private void OpenShopImmediately()
    {
        RogueRunManager.ProceedToShop(_run, _profile, _catalog);
        RefreshView();
    }

    internal void BuildRapChoiceModal()
    {
        var offer = _run.SelectedOffer;
        if (offer == null)
        {
            _run.PhaseId = Phases.LocationSelect;
            BuildLocationSelectView();
            return;
        }

        if (!offer.RapLeftBaggageId.HasValue && !offer.RapRightBaggageId.HasValue)
        {
            _run.PhaseId = Phases.Actions;
            BuildActionsView();
            return;
        }

        var panel = RogueUiFactory.CreatePanel(
            "RapPanel",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-340f, -180f),
            new Vector2(340f, 180f),
            RogueUiFactory.PanelBgColor);

        var prompt = RogueUiFactory.CreateTmpText(
            "RapPrompt",
            panel.transform,
            "<b>Choose 1 Baggage to Unlock (+1 Gift Slot)</b>\n<size=13><color=#B8D8F0>Stack unwanted baggage onto a girl you plan to remove later!</color></size>",
            18f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        PositionRect(prompt.gameObject, 0.05f, 0.72f, 0.95f, 0.95f);

        var slotBgSprite = RogueUiSprites.GetPuzzleItemSlot();
        var slotOverSprite = RogueUiSprites.GetPuzzleItemSlotOver();

        BuildRapGirlOption(panel.transform, isRight: false, offer.LeftGirlId, offer.RapLeftBaggageId, -155f, slotBgSprite, slotOverSprite);
        BuildRapGirlOption(panel.transform, isRight: true, offer.RightGirlId, offer.RapRightBaggageId, 155f, slotBgSprite, slotOverSprite);

        RogueUiAnimations.RiseFromBottom(panel.GetComponent<RectTransform>(), Vector2.zero);
    }

    private void BuildRapGirlOption(
        Transform panelTransform,
        bool isRight,
        RelativeId girlId,
        RelativeId? baggageId,
        float centerX,
        Sprite slotBgSprite,
        Sprite slotOverSprite)
    {
        var girlName = _catalog.GetGirl(girlId)?.Name ?? "Girl";
        var girlDef = ModInterface.GameData?.GetGirl(girlId);
        var available = baggageId.HasValue;
        var bagDef = available ? TryGetItemSafe(baggageId.Value) : null;

        var headerTxt = RogueUiFactory.CreateTmpText(
            $"RapGirlHdr_{girlId}",
            panelTransform,
            $"<b>{girlName}</b>",
            17f,
            available ? RogueUiFactory.Hp2CyanText : RogueUiFactory.TextMutedColor,
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        var hrt = headerTxt.rectTransform;
        hrt.anchorMin = new Vector2(0.5f, 0.5f);
        hrt.anchorMax = new Vector2(0.5f, 0.5f);
        hrt.pivot = new Vector2(0.5f, 0.5f);
        hrt.anchoredPosition = new Vector2(centerX, 62f);
        hrt.sizeDelta = new Vector2(240f, 30f);

        var slotGo = new GameObject($"RapChoice_{(isRight ? "R" : "L")}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        slotGo.layer = gameObject.layer;
        var sr = slotGo.GetComponent<RectTransform>();
        sr.SetParent(panelTransform, false);
        sr.anchorMin = new Vector2(0.5f, 0.5f);
        sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.pivot = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(centerX, -6f);

        var slotBgImg = slotGo.GetComponent<Image>();
        slotBgImg.sprite = slotBgSprite;
        slotBgImg.type = Image.Type.Simple;
        slotBgImg.useSpriteMesh = true;
        slotBgImg.preserveAspect = true;
        if (slotBgSprite != null)
        {
            slotBgImg.SetNativeSize();
        }
        else
        {
            sr.sizeDelta = new Vector2(100f, 100f);
        }
        slotBgImg.color = available
            ? new Color(0.95f, 0.72f, 0.85f, 0.96f)
            : new Color(0.35f, 0.38f, 0.45f, 0.55f);

        if (available && bagDef?.itemSprite != null)
        {
            var iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.layer = gameObject.layer;
            var ir = iconGo.GetComponent<RectTransform>();
            ir.SetParent(sr, false);
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = bagDef.itemSprite;
            iconImg.useSpriteMesh = true;
            iconImg.preserveAspect = true;
            iconImg.SetNativeSize();
            iconImg.raycastTarget = false;
        }
        else if (!available && girlDef != null)
        {
            var head = girlDef.GetHead(true) ?? girlDef.GetHead(false);
            if (head != null)
            {
                var iconGo = new GameObject("MaxHead", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.layer = gameObject.layer;
                var ir = iconGo.GetComponent<RectTransform>();
                ir.SetParent(sr, false);
                ir.anchorMin = new Vector2(0.5f, 0.5f);
                ir.anchorMax = new Vector2(0.5f, 0.5f);
                ir.pivot = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = Vector2.zero;
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = head;
                iconImg.useSpriteMesh = true;
                iconImg.preserveAspect = true;
                iconImg.SetNativeSize();
                iconImg.color = new Color(0.55f, 0.55f, 0.62f, 0.55f);
                iconImg.raycastTarget = false;
            }
        }

        var nameTxt = RogueUiFactory.CreateTmpText(
            "Name",
            panelTransform,
            available ? (bagDef?.itemName ?? baggageId.Value.ToString()) : "All Baggage Unlocked",
            15f,
            available ? RogueUiFactory.AccentGoldColor : RogueUiFactory.TextMutedColor,
            TextAlignmentOptions.Top,
            "exo_bold",
            "exo_bold_phone");
        nameTxt.raycastTarget = false;
        var nrt = nameTxt.rectTransform;
        nrt.anchorMin = new Vector2(0.5f, 0.5f);
        nrt.anchorMax = new Vector2(0.5f, 0.5f);
        nrt.pivot = new Vector2(0.5f, 1f);
        nrt.anchoredPosition = new Vector2(centerX, -66f);
        nrt.sizeDelta = new Vector2(230f, 52f);

        var tt = slotGo.AddComponent<RogueHoverTooltipBehavior>();
        tt.ItemDef = bagDef;
        tt.SimpleText = available ? null : $"{girlName} has unlocked all baggage / gift slots.";
        tt.Direction = CardinalDirection.NORTH;

        var btn = slotGo.GetComponent<Button>();
        btn.targetGraphic = slotBgImg;
        btn.interactable = available;
        if (available && slotOverSprite != null)
        {
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState { highlightedSprite = slotOverSprite, pressedSprite = slotOverSprite };
        }
        if (available)
        {
            var chosenBagId = baggageId.Value;
            btn.onClick.AddListener(() =>
            {
                RogueUiAudio.PlayButtonPress();
                var unlockedInvIdx = Mathf.Clamp(
                    _run.GetGirl(girlId)?.UnlockedSlots ?? 1,
                    0,
                    RogueBalanceConfig.MAX_UNLOCKED_SLOTS - 1);
                RogueRunManager.ApplyRap(_run, girlId, chosenBagId);
                _isPlayingTalkCutscene = !RogueSaveManager.SaveData.SkipCutscenes;
                RefreshEdgeStrips(animate: false);
                UpdateTopHud();
                ClearContent();

                var canvas = Game.Session?.gameCanvas;
                var doll = isRight ? canvas?.dollRight : canvas?.dollLeft;
                SpawnBaggageUnlockFeedback(doll, isRight, unlockedInvIdx);

                RogueQuestionHelper.PlayBaggageTailLines(doll, bagDef, () =>
                {
                    _isPlayingTalkCutscene = false;
                    RefreshView();
                });
            });
        }
    }

    internal void BuildShopView()
    {
        var offer = _run.SelectedOffer;
        if (offer == null) return;

        // Invisible wide girl-side drop zones so Smoothies, Moves & Foods can be dropped onto either girl on screen
        BuildSideDropZone(isRight: false);
        BuildSideDropZone(isRight: true);

        _dock?.OpenShop();

        // Floating Continue Action Bubble centered above the Cellphone bezel, clickable from any tab
        var contGroup = new List<ActionBubbleButton>();
        ActionBubbleButton continueBubble = null;
        continueBubble = RogueActionBubbleButton.Create(
            _contentRoot,
            "ShopContinueBubble",
            RogueBubbleVisual.Continue,
            "Continue",
            new Vector2(0f, 295f),
            160f,
            true,
            "Finish Shopping & Choose Date",
            () => RogueActionBubbleButton.PlayGroupExitAndInvoke(contGroup, continueBubble, () =>
            {
                if (_dock != null && _dock.IsOpen)
                {
                    _dock.CloseWithCallback(HandleCloseShopToDateChoice);
                }
                else
                {
                    HandleCloseShopToDateChoice();
                }
            }),
            0.05f,
            contGroup);
    }

    private void HandleCloseShopToDateChoice()
    {
        if (_run?.PhaseId != Phases.Shop) return;
        RogueRunManager.ProceedFromShopToDateChoice(_run);
        RefreshView();
    }

    private void HandleShopOrInspectorMutated()
    {
        UpdateTopHud();
        RefreshEdgeStrips(animate: false);
    }

    private void RefreshEdgeStrips(bool animate)
    {
        var offer = _run?.SelectedOffer;
        if (offer == null || _edgeStripsRoot == null) return;

        ClearEdgeStrips();

        var leftDef = ModInterface.GameData?.GetGirl(offer.LeftGirlId);
        var rightDef = ModInterface.GameData?.GetGirl(offer.RightGirlId);
        var leftState = _run.GetGirl(offer.LeftGirlId);
        var rightState = _run.GetGirl(offer.RightGirlId);
        var leftName = _catalog.GetGirl(offer.LeftGirlId)?.Name ?? "Left";
        var rightName = _catalog.GetGirl(offer.RightGirlId)?.Name ?? "Right";

        BuildPuzzleStyleEdgeStrip(isRight: false, offer.LeftGirlId, leftDef, leftName, leftState, animate);
        BuildPuzzleStyleEdgeStrip(isRight: true, offer.RightGirlId, rightDef, rightName, rightState, animate);
    }

    private void BuildSideDropZone(bool isRight)
    {
        var zoneGo = new GameObject(isRight ? "DropZoneRightGirl" : "DropZoneLeftGirl", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        zoneGo.layer = gameObject.layer;
        var r = zoneGo.GetComponent<RectTransform>();
        r.SetParent(_contentRoot, false);
        r.anchorMin = new Vector2(isRight ? 0.72f : 0f, 0f);
        r.anchorMax = new Vector2(isRight ? 1f : 0.28f, 1f);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        var img = zoneGo.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;

        var dz = zoneGo.AddComponent<RogueGirlDropZoneBehavior>();
        dz.IsRightGirl = isRight;
        dz.ValidateShopDrop = ValidateShopDropFeedback;
        dz.OnDropShopOffer = HandleDropShopOfferOnGirl;
    }

    private (bool Valid, string Tooltip) ValidateShopDropFeedback(RogueShopOffer shopOffer, bool isRightGirl, int? slotIndex)
    {
        var offer = _run?.SelectedOffer;
        if (offer == null || shopOffer == null)
        {
            return (false, string.Empty);
        }

        var girlId = isRightGirl ? offer.RightGirlId : offer.LeftGirlId;
        var girlName = _catalog.GetGirl(girlId)?.Name ?? "Girl";
        var girlState = _run.GetGirl(girlId);
        var meta = _catalog.GetGirl(girlId);

        if (_run.PhaseId != Phases.Shop)
        {
            return (false, "Shop only accepts purchases during the Shop step.");
        }

        var price = shopOffer.GetEffectivePrice(_run.GetShopDiscountPercent());
        if (shopOffer.Sold)
        {
            return (false, $"{shopOffer.DisplayName} is sold out.");
        }
        if (_run.GetCurrency(shopOffer.CurrencyId) < price)
        {
            var curr = RogueShopGenerator.GetTokenDisplayName(shopOffer.CurrencyId);
            return (false, $"Not enough {curr} ({price} needed).");
        }

        var handler = RogueModInterface.ShopOfferHandlers.Get(shopOffer.HandlerId);
        if (handler != null)
        {
            return handler.ValidateDropFeedback(new RogueShopDropFeedbackContext(
                _run,
                _catalog,
                shopOffer,
                girlId,
                girlState,
                meta,
                girlName,
                slotIndex));
        }

        return (true, $"Give {girlName} {shopOffer.DisplayName}?");
    }

    private (bool Valid, string Tooltip) ValidateSwapDropFeedback(bool isRightGirl, int slotIndex)
    {
        var offer = _run?.SelectedOffer;
        if (offer == null) return (false, string.Empty);
        var girlId = isRightGirl ? offer.RightGirlId : offer.LeftGirlId;
        var girlName = _catalog.GetGirl(girlId)?.Name ?? "Girl";
        var itemName = RogueDragDropContext.DragSourceItemName ?? "gift";
        return (true, $"Move {itemName} to {girlName}?");
    }

    private void BuildPuzzleStyleEdgeStrip(
        bool isRight,
        RelativeId girlId,
        GirlDefinition girlDef,
        string girlName,
        RogueGirlState girlState,
        bool animate)
    {
        var stripGo = RogueUiFactory.CreatePanel(
            isRight ? "RightEdgeSlots" : "LeftEdgeSlots",
            _edgeStripsRoot,
            new Vector2(isRight ? 1f : 0f, 0.5f),
            new Vector2(isRight ? 1f : 0f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.PanelBgColor,
            RogueUiSprites.GetRogueStripBg());
        var stripRect = stripGo.GetComponent<RectTransform>();
        stripRect.pivot = new Vector2(isRight ? 1f : 0f, 0.5f);
        stripRect.sizeDelta = new Vector2(114f, 796f);
        stripRect.anchoredPosition = new Vector2(isRight ? -8f : 8f, -4f + 120f);

        var slotSprite = RogueUiSprites.GetPuzzleItemSlot();
        var dir = isRight ? CardinalDirection.WEST : CardinalDirection.EAST;

        if (girlDef != null)
        {
            var headBtn = AddClickableHeadButton("Head", stripRect, girlDef.GetHead(false) ?? girlDef.GetHead(true),
                Vector2.zero, Vector2.zero,
                () => OpenInspectorForGirl(girlId));
            var hr = headBtn.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0.5f, 1f);
            hr.anchorMax = new Vector2(0.5f, 1f);
            hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -10f);
            headBtn.GetComponent<Image>().SetNativeSize();
            var gluedNote = string.Empty;
            if (girlState?.GluedPartnerId.HasValue == true)
            {
                var partnerName = _catalog.GetGirl(girlState.GluedPartnerId.Value)?.Name ?? girlState.GluedPartnerId.Value.ToString();
                gluedNote = $"\nGlued to {partnerName}";
            }
            AttachSimpleTooltip(headBtn.gameObject, $"{girlName} (Lv {girlState?.RelationshipLevel ?? 0}){gluedNote}\nClick to inspect", dir);
        }

        var bagHdr = RogueUiFactory.CreateTmpText("BagHdr", stripRect, "<b>Baggage</b>", 13f, RogueUiFactory.TextMutedColor, TextAlignmentOptions.Top, "exo_bold", "exo_bold_phone");
        var bhr = bagHdr.rectTransform;
        bhr.anchorMin = new Vector2(0.5f, 1f);
        bhr.anchorMax = new Vector2(0.5f, 1f);
        bhr.pivot = new Vector2(0.5f, 1f);
        bhr.sizeDelta = new Vector2(104f, 18f);
        bhr.anchoredPosition = new Vector2(0f, -108f);

        for (var i = 0; i < RogueBalanceConfig.BAGGAGE_POOL_SIZE; i++)
        {
            var unlocked = girlState != null && i < girlState.UnlockedBaggage.Count;
            var bagDef = unlocked ? TryGetItemSafe(girlState.UnlockedBaggage[i]) : null;
            var slotGo = CreatePuzzleStyleSlot($"Bag_{i}", stripRect, slotSprite, 80f, new Vector2(0f, -128f - i * 86f),
                unlocked ? new Color(0.95f, 0.72f, 0.85f, 0.96f) : new Color(0.45f, 0.45f, 0.55f, 0.55f),
                bagDef?.itemSprite, unlocked ? 1f : 0.35f);

            var tt = slotGo.AddComponent<RogueHoverTooltipBehavior>();
            tt.ItemDef = bagDef;
            tt.SimpleText = unlocked ? null : "Locked Baggage\n(Unlock via Rap)";
            tt.Direction = dir;
        }

        var invHdr = RogueUiFactory.CreateTmpText("InvHdr", stripRect, "<b>Gifts</b>", 13f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.Top, "exo_bold", "exo_bold_phone");
        var ihr = invHdr.rectTransform;
        ihr.anchorMin = new Vector2(0.5f, 1f);
        ihr.anchorMax = new Vector2(0.5f, 1f);
        ihr.pivot = new Vector2(0.5f, 1f);
        ihr.sizeDelta = new Vector2(104f, 18f);
        ihr.anchoredPosition = new Vector2(0f, -396f);

        for (var i = 0; i < RogueBalanceConfig.MAX_UNLOCKED_SLOTS; i++)
        {
            var isUnlocked = girlState != null && i < girlState.UnlockedSlots;
            var hasItem = isUnlocked && i < girlState.HeldItems.Count;
            var itemDef = hasItem ? TryGetItemSafe(girlState.HeldItems[i]) : null;

            var slotGo = CreatePuzzleStyleSlot($"Inv_{i}", stripRect, slotSprite, 80f, new Vector2(0f, -418f - i * 88f),
                isUnlocked ? new Color(0.85f, 0.95f, 1f, 0.98f) : new Color(0.40f, 0.44f, 0.55f, 0.55f),
                itemDef?.itemSprite, isUnlocked ? 1f : 0.30f);

            var inv = slotGo.AddComponent<RogueInventorySlotBehavior>();
            inv.CanvasRoot = transform;
            inv.IsRightGirl = isRight;
            inv.SlotIndex = i;
            inv.IsUnlocked = isUnlocked;
            inv.HasItem = hasItem;
            inv.ItemDef = itemDef;
            inv.ItemSprite = itemDef?.itemSprite;
            inv.NormalSlotSprite = slotSprite;
            inv.OverSlotSprite = RogueUiSprites.GetPuzzleItemSlotOver();
            inv.BackgroundImage = slotGo.GetComponent<Image>();
            inv.LockedOrEmptyText = !isUnlocked ? "Locked Slot\n(Use Rap to unlock)" : "Empty Gift Slot\n(Drag shop gift here)";
            inv.ValidateShopDrop = ValidateShopDropFeedback;
            inv.ValidateSwapDrop = ValidateSwapDropFeedback;
            inv.OnDropShopOffer = HandleDropShopOfferOnGirl;
            inv.OnSwapSlots = HandleSwapGirlInventorySlots;
        }

        if (animate)
        {
            RogueUiAnimations.SlideFromSide(stripRect, stripRect.anchoredPosition, isRight ? 180f : -180f, 0.40f);
        }
    }

    private GameObject CreatePuzzleStyleSlot(string name, Transform parent, Sprite bgSprite, float size, Vector2 topCenterPos, Color bgColor, Sprite itemSprite, float alpha)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = topCenterPos;

        var bgImg = go.GetComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.type = Image.Type.Simple;
        bgImg.useSpriteMesh = true;
        bgImg.preserveAspect = true;
        if (bgSprite != null)
        {
            bgImg.SetNativeSize();
        }
        else
        {
            rect.sizeDelta = new Vector2(size, size);
        }
        bgImg.color = bgColor;
        bgImg.raycastTarget = true;

        if (bgSprite == null)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.55f, 0.72f, 1f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, 1.5f);
        }

        if (itemSprite != null)
        {
            var iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.layer = gameObject.layer;
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = itemSprite;
            iconImg.useSpriteMesh = true;
            iconImg.preserveAspect = true;
            iconImg.SetNativeSize();
            iconImg.color = new Color(1f, 1f, 1f, alpha);
            iconImg.raycastTarget = false;
        }

        return go;
    }

    private void HandleDropShopOfferOnGirl(RogueShopOffer shopOffer, bool isRightGirl, int? slotIndex)
    {
        var offer = _run.SelectedOffer;
        if (offer == null || shopOffer == null) return;

        var targetGirlId = isRightGirl ? offer.RightGirlId : offer.LeftGirlId;
        var targetState = _run.GetGirl(targetGirlId);
        int? replaceIdx = null;
        if (slotIndex.HasValue && targetState != null && slotIndex.Value < targetState.HeldItems.Count)
        {
            replaceIdx = slotIndex.Value;
        }

        if (RogueRunManager.PurchaseShopOffer(_run, _catalog, shopOffer.OfferId, targetGirlId, replaceIdx, out _))
        {
            RogueUiAudio.PlayPurchase();
            PlayShopPurchaseFeedback(shopOffer, isRightGirl, targetGirlId);
            UpdateTopHud();
            RefreshEdgeStrips(animate: false);
            _dock?.RefreshIfOpen();
        }
        else
        {
            RogueUiAudio.PlayReject();
            var handler = RogueModInterface.ShopOfferHandlers.Get(shopOffer.HandlerId);
            var doll = Game.Session?.gameCanvas?.GetDoll(isRightGirl);
            handler?.PlayRejectFeedback(new RogueShopFeedbackContext(
                _run,
                _catalog,
                shopOffer,
                isRightGirl,
                targetGirlId,
                doll,
                SpawnPurchaseEnergyParticle));
            _dock?.RefreshIfOpen();
        }
    }

    private void PlayShopPurchaseFeedback(RogueShopOffer shopOffer, bool isRightGirl, RelativeId targetGirlId)
    {
        var doll = Game.Session?.gameCanvas?.GetDoll(isRightGirl);
        if (doll == null) return;

        var handler = RogueModInterface.ShopOfferHandlers.Get(shopOffer.HandlerId);
        handler?.PlayPurchaseFeedback(new RogueShopFeedbackContext(
            _run,
            _catalog,
            shopOffer,
            isRightGirl,
            targetGirlId,
            doll,
            SpawnPurchaseEnergyParticle));
    }

    private void SpawnBaggageUnlockFeedback(UiDoll doll, bool isRightGirl, int unlockedInvSlotIndex)
    {
        RogueUiAudio.PlayBaggageUnlock();

        var prefab = Game.Session?.Talk?.energyTrailPrefab ?? Game.Session?.Puzzle?.puzzleGrid?.energyTrailPrefab;
        var staminaToken = Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.STAMINA);
        if (prefab == null || staminaToken?.energyDefinition == null) return;

        Canvas.ForceUpdateCanvases();
        var stripName = isRightGirl ? "RightEdgeSlots" : "LeftEdgeSlots";
        var slotTransform = _edgeStripsRoot?.Find($"{stripName}/Inv_{unlockedInvSlotIndex}");
        var spawnPos = slotTransform != null
            ? slotTransform.position
            : (doll != null ? doll.transform.position : new Vector3(isRightGirl ? Screen.width * 0.94f : Screen.width * 0.06f, Screen.height * 0.36f, 0f));

        var trail = UnityEngine.Object.Instantiate(prefab);
        trail.effectsContainerIndex = 1;
        trail.Init(EnergyTrailFormat.START, staminaToken.energyDefinition, spawnPos, doll, null, "Unlocked");
    }

    private void SpawnRestMovesEnergyToHud(Vector3 startPos, int restGain)
    {
        var prefab = Game.Session?.Talk?.energyTrailPrefab ?? Game.Session?.Puzzle?.puzzleGrid?.energyTrailPrefab;
        var movesToken = Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.MOVES);
        var energyDef = movesToken?.energyDefinition;
        if (prefab == null || energyDef == null || _reserveHudText == null) return;

        var effects = Game.Manager?.Ui?.GetEffectsContainer(1);
        if (effects == null) return;

        Canvas.ForceUpdateCanvases();
        var endPos = _reserveHudText.transform.position;

        var clone = UnityEngine.Object.Instantiate(prefab.gameObject);
        clone.name = "RogueRestMovesEnergyFlight";
        var origTrail = clone.GetComponent<EnergyTrailBehavior>();
        origTrail.enabled = false;
        var burstEmitter = origTrail.burstEmitter;
        var splishEmitter = origTrail.splishEmitter;
        var trailEmitter = origTrail.trailEmitter;
        var splashEmitter = origTrail.splashEmitter;
        var endSplashText = origTrail.endSplashText;
        Destroy(origTrail);

        var flight = clone.AddComponent<RogueUiEnergyFlight>();
        flight.Launch(
            effects,
            energyDef,
            startPos,
            endPos,
            $"+{restGain} Moves",
            burstEmitter,
            splishEmitter,
            trailEmitter,
            splashEmitter,
            endSplashText,
            () =>
            {
                RogueUiAudio.PlayFlourish();
                UpdateTopHud();
                if (_reserveHudText != null)
                {
                    DOTween.Kill(_reserveHudText.transform, false);
                    _reserveHudText.transform.localScale = Vector3.one;
                    var punch = _reserveHudText.transform.DOPunchScale(new Vector3(0.28f, 0.28f, 0f), 0.26f, 6, 0.5f);
                    punch.Play();
                    RogueUiAnimations.Track(_reserveHudText.gameObject, punch);
                }
            });
    }

    private sealed class RogueUiEnergyFlight : MonoBehaviour
    {
        private EnergyDefinition _energyDef;
        private UiEffectsContainer _effects;
        private Vector3 _startPos;
        private Vector3 _endPos;
        private Vector3 _startHandle;
        private Vector3 _endHandle;
        private string _splashText;
        private EmitterBehavior _trailEmitter;
        private EmitterBehavior _splashEmitter;
        private SplashTextBehavior _endSplashText;
        private Action _onArrive;
        private float _elapsed;
        private float _duration;
        private bool _launched;
        private bool _arrived;

        public void Launch(
            UiEffectsContainer effects,
            EnergyDefinition energyDef,
            Vector3 startPos,
            Vector3 endPos,
            string splashText,
            EmitterBehavior burstEmitter,
            EmitterBehavior splishEmitter,
            EmitterBehavior trailEmitter,
            EmitterBehavior splashEmitter,
            SplashTextBehavior endSplashText,
            Action onArrive)
        {
            _effects = effects;
            _energyDef = energyDef;
            _startPos = startPos;
            _endPos = endPos;
            _splashText = splashText;
            _trailEmitter = trailEmitter;
            _splashEmitter = splashEmitter;
            _endSplashText = endSplashText;
            _onArrive = onArrive;
            _duration = UnityEngine.Random.Range(0.45f, 0.65f);

            transform.SetParent(effects.particleContainer, false);

            var dir = _endPos - _startPos;
            var angleDeg = Mathf.Atan2(dir.y, dir.x) * 57.29578f;
            var sAngle = (angleDeg + (UnityEngine.Random.value <= 0.5f ? UnityEngine.Random.Range(25f, 55f) : -UnityEngine.Random.Range(25f, 55f))) * Mathf.Deg2Rad;
            _startHandle = Game.Manager.gameCamera.mainCamera.WorldToScreenPoint(new Vector3(Mathf.Cos(sAngle), Mathf.Sin(sAngle), 0f).normalized * UnityEngine.Random.Range(250f, 500f));
            var eAngle = (angleDeg + 180f + (UnityEngine.Random.value <= 0.5f ? UnityEngine.Random.Range(20f, 50f) : -UnityEngine.Random.Range(20f, 50f))) * Mathf.Deg2Rad;
            _endHandle = Game.Manager.gameCamera.mainCamera.WorldToScreenPoint(new Vector3(Mathf.Cos(eAngle), Mathf.Sin(eAngle), 0f).normalized * UnityEngine.Random.Range(180f, 420f));

            if (burstEmitter != null)
            {
                ListUtils.ReplaceList(burstEmitter.sprites, _energyDef.burstSprites);
                burstEmitter.transform.SetParent(_effects.particleContainer, false);
                burstEmitter.transform.position = _startPos;
                burstEmitter.Init(false);
            }
            if (splishEmitter != null)
            {
                ListUtils.ReplaceList(splishEmitter.sprites, _energyDef.splashSprites);
                splishEmitter.transform.SetParent(_effects.particleContainer, false);
                splishEmitter.transform.position = _startPos;
                splishEmitter.Init(false);
            }
            if (_trailEmitter != null)
            {
                ListUtils.ReplaceList(_trailEmitter.sprites, _energyDef.trailSprites);
                _trailEmitter.transform.SetParent(_effects.particleContainer, false);
                _trailEmitter.transform.position = _startPos;
                _trailEmitter.transform.eulerAngles = new Vector3(0f, 0f, angleDeg - 90f);
                _trailEmitter.Init(false);
            }

            _launched = true;
        }

        private void Update()
        {
            if (!_launched || _arrived) return;

            _elapsed += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(_elapsed / _duration);
            var easedT = t * t;
            if (t < 1f && _trailEmitter != null)
            {
                var pos = MathUtils.LerpCubicCurveBezierPoint(_startPos, _startPos + _startHandle, _endPos + _endHandle, _endPos, easedT);
                _trailEmitter.transform.position = pos;
                var delta = _endPos - pos;
                var angle = Mathf.Atan2(delta.y, delta.x) * 57.29578f;
                _trailEmitter.transform.eulerAngles = new Vector3(0f, 0f, angle - 90f);
                return;
            }

            _arrived = true;
            _trailEmitter?.Complete(false);
            if (_endSplashText != null && !string.IsNullOrEmpty(_splashText))
            {
                _endSplashText.transform.SetParent(_effects.textContainer, false);
                _endSplashText.Splash(_energyDef, _endPos, _splashText);
            }
            if (_splashEmitter != null)
            {
                ListUtils.ReplaceList(_splashEmitter.sprites, _energyDef.splashSprites);
                _splashEmitter.transform.SetParent(_effects.particleContainer, false);
                _splashEmitter.transform.position = _endPos;
                _splashEmitter.Init(false);
            }
            _onArrive?.Invoke();
            Destroy(gameObject, 1.5f);
        }
    }

    private static void SpawnPurchaseEnergyParticle(UiDoll doll, EnergyDefinition energyDef, string splashText)
    {
        var prefab = Game.Session?.Talk?.energyTrailPrefab ?? Game.Session?.Puzzle?.puzzleGrid?.energyTrailPrefab;
        if (doll == null || energyDef == null || prefab == null) return;

        var trail = UnityEngine.Object.Instantiate(prefab);
        trail.effectsContainerIndex = 1;
        F_DYN_END?.SetValue(trail, true);
        F_END_OFF?.SetValue(trail, Vector3.zero);
        trail.Init(EnergyTrailFormat.FULL, energyDef, Input.mousePosition, doll, splashText);
        RogueUiAudio.PlayFlourish();
    }

    private void HandleSwapGirlInventorySlots(bool srcIsRight, int srcSlot, bool dstIsRight, int dstSlot)
    {
        var offer = _run.SelectedOffer;
        if (offer == null) return;

        var srcId = srcIsRight ? offer.RightGirlId : offer.LeftGirlId;
        var dstId = dstIsRight ? offer.RightGirlId : offer.LeftGirlId;
        if (srcId == dstId) return;

        if (RogueRunManager.TrySwapHeldItems(_run, _catalog, srcId, srcSlot, dstId, dstSlot, out _))
        {
            RogueUiAudio.PlayButtonPress();
        }
        else
        {
            RogueUiAudio.PlayReject();
        }
        RefreshEdgeStrips(animate: false);
        _dock?.RefreshIfOpen();
    }

    private ItemDefinition ResolveShopItemDef(RogueShopOffer shopOffer)
    {
        if (shopOffer == null) return null;
        var handler = RogueModInterface.ShopOfferHandlers.Get(shopOffer.HandlerId);
        return handler != null
            ? handler.ResolveItemDef(shopOffer)
            : TryGetItemSafe(shopOffer.ItemId);
    }

    private static Sprite ResolveOfferSprite(RogueShopOffer offer, ItemDefinition itemDef)
    {
        if (offer == null) return itemDef?.itemSprite;
        var handler = RogueModInterface.ShopOfferHandlers.Get(offer.HandlerId);
        if (handler != null)
        {
            return handler.ResolveSprite(offer, itemDef);
        }
        if (itemDef?.itemSprite != null) return itemDef.itemSprite;
        var affType = ToPuzzleAffectionType(offer.CurrencyId);
        return Game.Data?.Tokens?.GetByResourceType(PuzzleResourceType.AFFECTION, affType)?.tokenSprite;
    }

    internal void BuildDateChoiceView()
    {
        var offer = _run.SelectedOffer;
        if (offer == null) return;

        var leftMeta = _catalog.GetGirl(offer.LeftGirlId);
        var rightMeta = _catalog.GetGirl(offer.RightGirlId);
        var choiceCtx = new RogueDateChoiceContext(_run, _catalog, offer, leftMeta, rightMeta);

        var options = new List<(IRogueDateType DateType, RogueDateChoiceOption Option)>();
        var dateTypes = RogueModInterface.DateTypes.All
            .Where(dt => dt.ShowInDateChoice)
            .OrderBy(dt => dt.Order);

        foreach (var dt in dateTypes)
        {
            var list = dt.GetChoiceOptions(choiceCtx);
            if (list == null) continue;
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    options.Add((dt, list[i]));
                }
            }
        }

        var positions = ComputeBubbleLayout(options.Count, topCenterY: 210f, bottomRowY: -10f, bottomSpreadX: 250f);
        var group = new List<ActionBubbleButton>(options.Count);

        for (var i = 0; i < options.Count; i++)
        {
            var (dateType, opt) = options[i];
            ActionBubbleButton bubble = null;
            bubble = RogueActionBubbleButton.Create(
                _contentRoot,
                opt.Key ?? $"BubbleDate_{i}",
                opt.Visual,
                opt.Label,
                positions[i],
                215f,
                opt.IsAvailable,
                opt.Tooltip,
                () => RogueActionBubbleButton.PlayGroupExitAndInvoke(group, bubble, () =>
                    LaunchSelectedDate(dateType, opt)),
                0.06f * i,
                group);
        }
    }

    private void LaunchSelectedDate(IRogueDateType dateType, RogueDateChoiceOption option)
    {
        var offer = _run.SelectedOffer;
        if (offer == null || dateType == null) return;

        RogueRunManager.SelectDateMode(
            _run,
            dateType.Id,
            option?.SingleTargetIsRight ?? true,
            option != null && option.TargetGirlId != RelativeId.Default ? option.TargetGirlId : null);
        _run.PhaseId = Phases.InPuzzle;
        HideAllForTransition();
        _onLaunchDateInPlace?.Invoke(dateType, option);
    }

    internal void BuildPostSoloRemovalView()
    {
        var offer = _run.SelectedOffer;
        var xShift = (offer != null && offer.SingleTargetIsRight) ? -360f : 360f;

        var panel = RogueUiFactory.CreatePanel(
            "SoloRemovalPanel",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(xShift - 350f, -210f),
            new Vector2(xShift + 350f, 210f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            panel.transform,
            "<b>Solo Date Success!</b>\n<size=16><color=#B8D8F0>Optionally remove one of this location's girls from the pool:</color></size>",
            22f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top,
            "exo_bold",
            "exo_bold_phone");
        PositionRect(title.gameObject, 0.06f, 0.72f, 0.94f, 0.94f);

        if (offer != null)
        {
            var leftName = _catalog.GetGirl(offer.LeftGirlId)?.Name ?? "Left";
            var rightName = _catalog.GetGirl(offer.RightGirlId)?.Name ?? "Right";
            var leftDef = ModInterface.GameData?.GetGirl(offer.LeftGirlId);
            var rightDef = ModInterface.GameData?.GetGirl(offer.RightGirlId);
            var canL = RogueWinnabilityGuard.CanRemoveGirl(_run, _catalog, offer.LeftGirlId, out var reasonL);
            var canR = RogueWinnabilityGuard.CanRemoveGirl(_run, _catalog, offer.RightGirlId, out var reasonR);

            var leftHead = leftDef?.GetHead(false) ?? leftDef?.GetHead(true);
            if (leftHead != null)
            {
                var headImgL = AddSpriteImage("RemLHead", panel.transform, leftHead, Vector2.zero, Vector2.zero);
                headImgL.rectTransform.anchorMin = new Vector2(0.28f, 0.56f);
                headImgL.rectTransform.anchorMax = new Vector2(0.28f, 0.56f);
                headImgL.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                headImgL.rectTransform.anchoredPosition = Vector2.zero;
                headImgL.SetNativeSize();
                headImgL.raycastTarget = false;
            }

            var btnL = RogueUiFactory.CreateButton("RemL", panel.transform, canL ? $"Remove {leftName}" : $"Cannot Remove {leftName}", 15, () =>
            {
                RogueRunManager.ApplySoloRemovalAndAdvance(_run, _catalog, offer.LeftGirlId, out _);
                HideAllForTransition();
                _onFinishSoloRemovalToHolodeck?.Invoke();
            }, canL);
            PositionRect(btnL.gameObject, 0.06f, 0.26f, 0.48f, 0.39f);
            if (!canL && !string.IsNullOrEmpty(reasonL))
            {
                AttachSimpleTooltip(btnL.gameObject, reasonL, CardinalDirection.NORTH);
            }

            var rightHead = rightDef?.GetHead(false) ?? rightDef?.GetHead(true);
            if (rightHead != null)
            {
                var headImgR = AddSpriteImage("RemRHead", panel.transform, rightHead, Vector2.zero, Vector2.zero);
                headImgR.rectTransform.anchorMin = new Vector2(0.72f, 0.56f);
                headImgR.rectTransform.anchorMax = new Vector2(0.72f, 0.56f);
                headImgR.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                headImgR.rectTransform.anchoredPosition = Vector2.zero;
                headImgR.SetNativeSize();
                headImgR.raycastTarget = false;
            }

            var btnR = RogueUiFactory.CreateButton("RemR", panel.transform, canR ? $"Remove {rightName}" : $"Cannot Remove {rightName}", 15, () =>
            {
                RogueRunManager.ApplySoloRemovalAndAdvance(_run, _catalog, offer.RightGirlId, out _);
                HideAllForTransition();
                _onFinishSoloRemovalToHolodeck?.Invoke();
            }, canR);
            PositionRect(btnR.gameObject, 0.52f, 0.26f, 0.94f, 0.39f);
            if (!canR && !string.IsNullOrEmpty(reasonR))
            {
                AttachSimpleTooltip(btnR.gameObject, reasonR, CardinalDirection.NORTH);
            }
        }

        var skipBtn = RogueUiFactory.CreateButton("SkipRem", panel.transform, "Keep Both & Continue ->", 18, () =>
        {
            RogueRunManager.ApplySoloRemovalAndAdvance(_run, _catalog, null, out _);
            HideAllForTransition();
            _onFinishSoloRemovalToHolodeck?.Invoke();
        });
        PositionRect(skipBtn.gameObject, 0.20f, 0.06f, 0.80f, 0.20f);

        RogueUiAnimations.RiseFromBottom(panel.GetComponent<RectTransform>(), new Vector2(xShift, 0f));
    }

    internal void BuildBossSelectView(bool animate = true)
    {
        var panel = RogueUiFactory.CreatePanel(
            "BossSelectPanel",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-790f, -220f),
            new Vector2(70f, 360f),
            RogueUiFactory.PanelBgColor);

        var titleText = _run.HasOddBossOpening
            ? $"Gauntlet (1 Solo Date + {_run.RequiredGauntletPairs} Pairs covering {_run.ActiveGirlCount} girls + Nymphojinn): Confirm Start?"
            : $"Gauntlet ({_run.RequiredGauntletPairs} Pairs covering all {_run.ActiveGirlCount} girls + Nymphojinn): Confirm Start?";

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            panel.transform,
            titleText,
            17f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top,
            "exo_demibold",
            "exo_demibold_phone");
        PositionRect(title.gameObject, 0.04f, 0.85f, 0.96f, 0.97f);

        // Build rows of 6 columns while keeping glued pairs adjacent on the same row
        const int cols = 6;
        const int rowsPerPage = 3;
        var allRows = BuildBossGirlRows(_run.Girls, cols);
        var totalPages = Mathf.Max(1, Mathf.CeilToInt(allRows.Count / (float)rowsPerPage));
        _bossPageIndex = Mathf.Clamp(_bossPageIndex, 0, totalPages - 1);

        var pageStartRow = _bossPageIndex * rowsPerPage;
        var pageRowCount = Mathf.Min(rowsPerPage, Math.Max(1, allRows.Count - pageStartRow));

        const float left = 0.03f;
        const float right = 0.97f;
        const float top = 0.83f;
        const float bottom = 0.22f;
        var cellW = (right - left) / cols;
        var cellH = (top - bottom) / Mathf.Max(1, pageRowCount);

        var gluePanelSprite = RogueUiSprites.GetRogueBossGluePanel();

        for (var r = 0; r < pageRowCount && (pageStartRow + r) < allRows.Count; r++)
        {
            var entries = allRows[pageStartRow + r];
            var yMin = top - (r + 1) * cellH + 0.01f;
            var yMax = top - r * cellH - 0.01f;

            // Draw backing panel behind adjacent glued pairs first
            for (var e = 0; e < entries.Count; e++)
            {
                var entry = entries[e];
                if (!entry.IsGluedPairStart) continue;

                var gxMin = left + entry.Col * cellW + 0.002f;
                var gxMax = left + (entry.Col + 2) * cellW - 0.002f;
                var glueGo = new GameObject($"BossGluePair_{entry.Col}_{r}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                glueGo.layer = gameObject.layer;
                glueGo.GetComponent<RectTransform>().SetParent(panel.transform, false);
                PositionRect(glueGo, gxMin, yMin - 0.004f, gxMax, yMax + 0.004f);

                var glueImg = glueGo.GetComponent<Image>();
                if (gluePanelSprite != null)
                {
                    glueImg.sprite = gluePanelSprite;
                    glueImg.type = gluePanelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    glueImg.color = Color.white;
                }
                else
                {
                    glueImg.color = new Color(0.55f, 0.28f, 0.48f, 0.62f);
                    var glueOutline = glueGo.AddComponent<Outline>();
                    glueOutline.effectColor = new Color(1f, 0.62f, 0.88f, 0.85f);
                    glueOutline.effectDistance = new Vector2(1.5f, 1.5f);
                }
                glueImg.raycastTarget = false;
            }

            // Render each girl card
            for (var e = 0; e < entries.Count; e++)
            {
                var entry = entries[e];
                var gs = entry.Girl;
                var col = entry.Col;

                var girlDef = ModInterface.GameData?.GetGirl(gs.GirlId);
                var meta = _catalog.GetGirl(gs.GirlId);
                var removed = gs.Removed;
                var hasLocket = !removed && gs.HasHeldItem(RogueDate.Ids.Items.Locket);
                var linkedPartnerNames = new List<string>();
                if (!removed && _run.WingedPairs != null)
                {
                    for (var w = 0; w < _run.WingedPairs.Count; w++)
                    {
                        var wk = _run.WingedPairs[w];
                        if (wk.GirlA == gs.GirlId)
                        {
                            linkedPartnerNames.Add(_catalog.GetGirl(wk.GirlB)?.Name ?? wk.GirlB.ToString());
                        }
                        else if (wk.GirlB == gs.GirlId)
                        {
                            linkedPartnerNames.Add(_catalog.GetGirl(wk.GirlA)?.Name ?? wk.GirlA.ToString());
                        }
                    }
                }

                var cardGo = new GameObject($"BossGirl_{gs.GirlId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                cardGo.layer = gameObject.layer;
                cardGo.GetComponent<RectTransform>().SetParent(panel.transform, false);
                PositionRect(cardGo, left + col * cellW + 0.007f, yMin + 0.005f, left + (col + 1) * cellW - 0.007f, yMax - 0.005f);

                var cardImg = cardGo.GetComponent<Image>();
                var cardSpr = RogueUiSprites.GetRogueCard9Slice();
                if (cardSpr != null)
                {
                    cardImg.sprite = cardSpr;
                    cardImg.type = cardSpr.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                }
                cardImg.color = removed
                    ? new Color(0.10f, 0.12f, 0.16f, 0.55f)
                    : RogueUiFactory.CardBgColor;

                var head = girlDef != null ? (girlDef.GetHead(true) ?? girlDef.GetHead(false)) : null;
                if (head != null)
                {
                    var hGo = new GameObject("Head", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    hGo.layer = gameObject.layer;
                    var hr = hGo.GetComponent<RectTransform>();
                    hr.SetParent(cardGo.transform, false);
                    hr.anchorMin = new Vector2(0.5f, 0.65f);
                    hr.anchorMax = new Vector2(0.5f, 0.65f);
                    hr.pivot = new Vector2(0.5f, 0.5f);
                    hr.anchoredPosition = Vector2.zero;
                    var hImg = hGo.GetComponent<Image>();
                    hImg.sprite = head;
                    hImg.useSpriteMesh = true;
                    hImg.preserveAspect = true;
                    hImg.SetNativeSize();
                    hImg.color = removed ? new Color(0.42f, 0.42f, 0.48f, 0.50f) : Color.white;
                    hImg.raycastTarget = false;
                }

                var favColor = GetAffectionTextColor(meta?.FavoriteTokenId ?? PuzzleAffectionId.Talent);
                var statusParts = new List<string>();
                if (removed)
                {
                    statusParts.Add("OUT");
                }
                else
                {
                    statusParts.Add($"Lv {gs.RelationshipLevel}");
                    if (gs.GluedPartnerId.HasValue)
                    {
                        statusParts.Add("<color=#FFA6E0>Glued</color>");
                    }
                    if (linkedPartnerNames.Count > 0)
                    {
                        statusParts.Add("<color=#FF88C8>Linked</color>");
                    }
                    if (hasLocket)
                    {
                        statusParts.Add("<color=#FFD166>Locket</color>");
                    }
                }
                var subLine = string.Join(" · ", statusParts);
                var nameLbl = RogueUiFactory.CreateTmpText(
                    "Lbl",
                    cardGo.transform,
                    $"{meta?.Name ?? gs.GirlId.ToString()}\n<size=11>{subLine}</size>",
                    13f,
                    removed ? new Color(0.5f, 0.52f, 0.58f, 0.7f) : favColor,
                    TextAlignmentOptions.Bottom,
                    "exo_demibold",
                    "exo_demibold_phone");
                nameLbl.raycastTarget = false;
                PositionRect(nameLbl.gameObject, 0.04f, 0.03f, 0.96f, 0.38f);

                if (!removed)
                {
                    var tipLines = new List<string> { $"{meta?.Name ?? gs.GirlId.ToString()} (Lv {gs.RelationshipLevel})" };
                    if (gs.GluedPartnerId.HasValue)
                    {
                        var pName = _catalog.GetGirl(gs.GluedPartnerId.Value)?.Name ?? gs.GluedPartnerId.Value.ToString();
                        tipLines.Add($"Glued with {pName} (always paired together)");
                    }
                    if (linkedPartnerNames.Count > 0)
                    {
                        tipLines.Add($"Soul Linked (Wings) with: {string.Join(", ", linkedPartnerNames)}");
                    }
                    if (hasLocket)
                    {
                        tipLines.Add("Locket: only pairs with compatible girls");
                    }
                    AttachSimpleTooltip(cardGo, string.Join("\n", tipLines), CardinalDirection.NORTH);
                }
            }
        }

        if (totalPages > 1)
        {
            var prevBtn = RogueUiFactory.CreateButton("BossPrevBtn", panel.transform, "<", 15, () =>
            {
                _bossPageIndex = (_bossPageIndex - 1 + totalPages) % totalPages;
                BuildBossSelectRefresh();
            });
            PositionRect(prevBtn.gameObject, 0.04f, 0.03f, 0.11f, 0.115f);

            var nextBtn = RogueUiFactory.CreateButton("BossNextBtn", panel.transform, ">", 15, () =>
            {
                _bossPageIndex = (_bossPageIndex + 1) % totalPages;
                BuildBossSelectRefresh();
            });
            PositionRect(nextBtn.gameObject, 0.89f, 0.03f, 0.96f, 0.115f);
        }

        var peekRng = new System.Random(_run.Seed ^ (_run.RoundNumber * 397));
        string statusMsg;
        bool canLaunch = false;
        if (RogueBossPairSelector.TrySelectGauntletMatchups(_run, _catalog, peekRng, out _, out var err))
        {
            statusMsg = _run.HasOddBossOpening
                ? $"<color=#66FFAA>Ready! Starts with 1 Solo Date, then {_run.RequiredGauntletPairs} Double Dates + Nymphojinn.</color>"
                : $"<color=#66FFAA>Ready! {_run.RequiredGauntletPairs} Double Dates covering all {_run.ActiveGirlCount} girls + Nymphojinn.</color>";
            canLaunch = true;
        }
        else
        {
            statusMsg = $"<color=#FF8888>{err}</color>";
        }

        var statusTxt = RogueUiFactory.CreateTmpText("Status", panel.transform, statusMsg, 15f, RogueUiFactory.TextLightColor, TextAlignmentOptions.Center, "exo_demibold", "exo_demibold_phone");
        PositionRect(statusTxt.gameObject, 0.06f, 0.125f, 0.94f, 0.21f);

        var startBtn = RogueUiFactory.CreateButton("StartBossBtn", panel.transform, "Start Final Gauntlet!", 16, () =>
        {
            if (!RogueBossPairSelector.TrySelectGauntletMatchups(_run, _catalog, _run.CreateStepRng(), out var readyMatchups, out _))
            {
                return;
            }
            RogueUiAudio.PlayLocationSelect();
            HideAllForTransition();
            _onLaunchBoss?.Invoke(readyMatchups);
        }, canLaunch, canLaunch ? new Color(0.58f, 0.16f, 0.36f, 0.98f) : RogueUiFactory.BtnDisabledColor, playClickSfx: false);
        PositionRect(startBtn.gameObject, totalPages > 1 ? 0.16f : 0.14f, 0.03f, 0.56f, 0.115f);

        var cancelBtn = RogueUiFactory.CreateButton("CancelBossBtn", panel.transform, "Cancel", 16, () =>
        {
            _run.PhaseId = Phases.LocationSelect;
            RefreshView();
        });
        PositionRect(cancelBtn.gameObject, 0.60f, 0.03f, totalPages > 1 ? 0.84f : 0.86f, 0.115f);

        if (animate)
        {
            RogueUiAnimations.RiseFromBottom(panel.GetComponent<RectTransform>(), new Vector2(-360f, 70f));
        }
    }

    private readonly struct BossCellEntry
    {
        public readonly RogueGirlState Girl;
        public readonly int Col;
        public readonly bool IsGluedPairStart;

        public BossCellEntry(RogueGirlState girl, int col, bool isGluedPairStart)
        {
            Girl = girl;
            Col = col;
            IsGluedPairStart = isGluedPairStart;
        }
    }

    private static List<List<BossCellEntry>> BuildBossGirlRows(List<RogueGirlState> girls, int cols)
    {
        var byId = new Dictionary<RelativeId, RogueGirlState>();
        for (var i = 0; i < girls.Count; i++) byId[girls[i].GirlId] = girls[i];

        var placed = new HashSet<RelativeId>();
        var rows = new List<List<BossCellEntry>>();
        var curRow = new List<BossCellEntry>();
        var col = 0;

        for (var i = 0; i < girls.Count; i++)
        {
            var g = girls[i];
            if (placed.Contains(g.GirlId)) continue;

            RogueGirlState partner = null;
            if (!g.Removed && g.GluedPartnerId.HasValue && byId.TryGetValue(g.GluedPartnerId.Value, out var p)
                && !p.Removed && !placed.Contains(p.GirlId))
            {
                partner = p;
            }

            if (partner != null)
            {
                if (col + 2 > cols)
                {
                    rows.Add(curRow);
                    curRow = new List<BossCellEntry>();
                    col = 0;
                }
                placed.Add(g.GirlId);
                placed.Add(partner.GirlId);
                curRow.Add(new BossCellEntry(g, col, isGluedPairStart: true));
                curRow.Add(new BossCellEntry(partner, col + 1, isGluedPairStart: false));
                col += 2;
            }
            else
            {
                if (col + 1 > cols)
                {
                    rows.Add(curRow);
                    curRow = new List<BossCellEntry>();
                    col = 0;
                }
                placed.Add(g.GirlId);
                curRow.Add(new BossCellEntry(g, col, isGluedPairStart: false));
                col += 1;
            }
        }

        if (curRow.Count > 0) rows.Add(curRow);
        return rows;
    }

    private void BuildBossSelectRefresh()
    {
        ClearContent();
        BuildBossSelectView(animate: false);
    }

    private static Color GetAffectionTextColor(RelativeId affectionId)
    {
        if (affectionId == PuzzleAffectionId.Talent) return new Color(0.45f, 0.96f, 0.56f, 1f);
        if (affectionId == PuzzleAffectionId.Flirtation) return new Color(1.00f, 0.72f, 0.32f, 1f);
        if (affectionId == PuzzleAffectionId.Romance) return new Color(1.00f, 0.45f, 0.75f, 1f);
        if (affectionId == PuzzleAffectionId.Sexuality) return new Color(0.45f, 0.88f, 1.00f, 1f);
        return RogueUiFactory.TextLightColor;
    }

    public void ShowRunEndedSummary(bool victory, string summaryLine)
    {
        if (_topBarRoot != null)
        {
            _topBarRoot.gameObject.SetActive(true);
            _topBarRoot.anchoredPosition = _topBarShownPos;
        }
        ClearContent();
        ClearEdgeStrips();

        var panel = RogueUiFactory.CreatePanel(
            "RunSummaryPanel",
            _contentRoot,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-340f, -210f),
            new Vector2(340f, 210f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Summary",
            panel.transform,
            victory
                ? $"<b>SIMULATION COMPLETE</b>\n\n{summaryLine}"
                : $"<b>SIMULATION FAILED</b>\n\n{summaryLine}",
            22f,
            victory ? RogueUiFactory.AccentGoldColor : new Color(1f, 0.5f, 0.5f, 1f),
            TextAlignmentOptions.Center,
            "exo_bold",
            "exo_bold_phone");
        PositionRect(title.gameObject, 0.08f, 0.28f, 0.92f, 0.90f);

        var returnBtn = RogueUiFactory.CreateButton("ReturnHolodeck", panel.transform, "Return to Holodeck", 18, () =>
        {
            HideAllForTransition();
            _onExitToHolodeck?.Invoke();
        });
        PositionRect(returnBtn.gameObject, 0.25f, 0.08f, 0.75f, 0.22f);

        RogueUiAnimations.RiseFromBottom(panel.GetComponent<RectTransform>(), Vector2.zero);
    }

    private (Sprite Sprite, string Label, bool ShouldPulse) ResolvePairStatusVisual(RogueLocationOffer offer, RogueGirlState leftState, RogueGirlState rightState)
    {
        if (_run.HasWingsForPair(offer.LeftGirlId, offer.RightGirlId))
        {
            return (ResolveRelationshipIcon(GirlPairRelationshipType.LOVERS), "Lovers", false);
        }

        if (!_catalog.AreCompatible(offer.LeftGirlId, offer.RightGirlId))
        {
            return (ResolveRelationshipIcon(GirlPairRelationshipType.UNKNOWN), "Incompatible", false);
        }

        var leftLv = leftState?.RelationshipLevel ?? 0;
        var rightLv = rightState?.RelationshipLevel ?? 0;
        if (leftLv >= 1 && rightLv >= 1)
        {
            return (ResolveHornyIcon() ?? ResolveRelationshipIcon(GirlPairRelationshipType.ATTRACTED), "Attracted & Horny!", true);
        }

        return (ResolveRelationshipIcon(GirlPairRelationshipType.COMPATIBLE), "Compatible", false);
    }

    private static Sprite ResolveHornyIcon()
    {
        var cellphone = Game.Session?.gameCanvas?.cellphone;
        if (cellphone != null)
        {
            var slots = cellphone.GetComponentsInChildren<UiAppRelationshipSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i]?.hornyIcon != null)
                {
                    return slots[i].hornyIcon;
                }
            }
        }

        var allSlots = Resources.FindObjectsOfTypeAll<UiAppRelationshipSlot>();
        if (allSlots != null)
        {
            for (var i = 0; i < allSlots.Length; i++)
            {
                if (allSlots[i]?.hornyIcon != null)
                {
                    return allSlots[i].hornyIcon;
                }
            }
        }

        return null;
    }

    private static Sprite ResolveRelationshipIcon(GirlPairRelationshipType relType)
    {
        var idx = (int)relType;
        var cellphone = Game.Session?.gameCanvas?.cellphone;
        if (cellphone != null)
        {
            var slots = cellphone.GetComponentsInChildren<UiAppRelationshipSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i]?.relationshipIcons != null && idx >= 0 && idx < slots[i].relationshipIcons.Length && slots[i].relationshipIcons[idx] != null)
                {
                    return slots[i].relationshipIcons[idx];
                }
            }
        }

        var allSlots = Resources.FindObjectsOfTypeAll<UiAppRelationshipSlot>();
        if (allSlots != null)
        {
            for (var i = 0; i < allSlots.Length; i++)
            {
                if (allSlots[i]?.relationshipIcons != null && idx >= 0 && idx < allSlots[i].relationshipIcons.Length && allSlots[i].relationshipIcons[idx] != null)
                {
                    return allSlots[i].relationshipIcons[idx];
                }
            }
        }

        return null;
    }

    private static PuzzleAffectionType ToPuzzleAffectionType(RelativeId id)
    {
        if (id == PuzzleAffectionId.Flirtation) return PuzzleAffectionType.FLIRTATION;
        if (id == PuzzleAffectionId.Romance) return PuzzleAffectionType.ROMANCE;
        if (id == PuzzleAffectionId.Sexuality) return PuzzleAffectionType.SEXUALITY;
        return PuzzleAffectionType.TALENT;
    }

    private static ItemDefinition TryGetItemSafe(RelativeId id)
    {
        if (id == RelativeId.Default || id.LocalId < 0) return null;
        if (ModInterface.Data == null || !ModInterface.Data.TryGetRuntimeDataId(GameDataType.Item, id, out _))
        {
            return null;
        }
        return ModInterface.GameData?.GetItem(id);
    }

    private void AttachSimpleTooltip(GameObject go, string text, CardinalDirection dir)
    {
        var tt = go.AddComponent<RogueHoverTooltipBehavior>();
        tt.SimpleText = text;
        tt.Direction = dir;
    }

    private Button AddClickableHeadButton(string name, Transform parent, Sprite headSprite, Vector2 anchorMin, Vector2 anchorMax, Action onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.sprite = headSprite;
        img.useSpriteMesh = true;
        img.preserveAspect = true;
        img.color = headSprite != null ? Color.white : RogueUiFactory.CardBgColor;
        img.raycastTarget = true;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            RogueUiAudio.PlayButtonPress();
            onClick?.Invoke();
        });
        return btn;
    }

    private Image AddSpriteImage(string name, Transform parent, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.useSpriteMesh = true;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static void PositionRect(GameObject go, float minX, float minY, float maxX, float maxY)
    {
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(minX, minY);
        r.anchorMax = new Vector2(maxX, maxY);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    private static void SetAnchoredSize(RectTransform rect, Vector2 anchorPos, Vector2 sizeDelta)
    {
        if (rect == null) return;
        rect.anchorMin = anchorPos;
        rect.anchorMax = anchorPos;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = sizeDelta;
    }
}

internal sealed class RogueHubButtonBehavior : MonoBehaviour,
    UnityEngine.EventSystems.IPointerEnterHandler,
    UnityEngine.EventSystems.IPointerExitHandler,
    UnityEngine.EventSystems.IPointerDownHandler,
    UnityEngine.EventSystems.IPointerUpHandler
{
    private const float TRANSITION_DURATION = 0.05f;
    private const float NORMAL_ALPHA = 0.6f;
    private const float OVER_ALPHA = 1f;
    private const float NORMAL_SCALE = 1f;
    private const float OVER_SCALE = 1.05f;

    public RectTransform InnerRect;
    public CanvasGroup InnerCanvasGroup;
    public Button Button;

    private static AudioKlip _cachedHubOverSfx;
    private static AudioKlip _cachedHubPressedSfx;

    private bool _isHovered;
    private bool _isPressed;
    private float _currentAlpha = NORMAL_ALPHA;
    private float _targetAlpha = NORMAL_ALPHA;
    private float _startAlpha = NORMAL_ALPHA;
    private float _alphaTimer = 1f;

    private float _currentScale = NORMAL_SCALE;
    private float _targetScale = NORMAL_SCALE;
    private float _startScale = NORMAL_SCALE;
    private float _scaleTimer = 1f;

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (Button != null && !Button.interactable) return;
        _isHovered = true;
        StartAlphaTween(OVER_ALPHA, TRANSITION_DURATION);
        StartScaleTween(_isPressed ? NORMAL_SCALE : OVER_SCALE, TRANSITION_DURATION);
        PlayHubOverSfx();
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        _isHovered = false;
        _isPressed = false;
        StartAlphaTween(NORMAL_ALPHA, TRANSITION_DURATION);
        StartScaleTween(NORMAL_SCALE, TRANSITION_DURATION);
    }

    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (eventData != null && eventData.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
        if (Button != null && !Button.interactable) return;
        _isPressed = true;
        // Vanilla Hub ButtonBehavior: downTransitionDefs scales InnerButton to 1.0 with duration 0
        SetScaleImmediate(NORMAL_SCALE);
    }

    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (eventData != null && eventData.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
        var wasPressed = _isPressed;
        _isPressed = false;
        if (_isHovered)
        {
            // Reversing downTransitionDefs & re-applying overTransitionDefs brings scale back to 1.05
            StartScaleTween(OVER_SCALE, TRANSITION_DURATION);
            StartAlphaTween(OVER_ALPHA, TRANSITION_DURATION);
            if (wasPressed && (Button == null || Button.interactable))
            {
                PlayHubPressedSfx();
            }
        }
        else
        {
            StartScaleTween(NORMAL_SCALE, TRANSITION_DURATION);
            StartAlphaTween(NORMAL_ALPHA, TRANSITION_DURATION);
        }
    }

    private void Update()
    {
        if (_alphaTimer < 1f)
        {
            _alphaTimer = Mathf.Clamp01(_alphaTimer + Time.unscaledDeltaTime / TRANSITION_DURATION);
            _currentAlpha = Mathf.Lerp(_startAlpha, _targetAlpha, _alphaTimer);
            if (InnerCanvasGroup != null)
            {
                InnerCanvasGroup.alpha = _currentAlpha;
            }
        }

        if (_scaleTimer < 1f)
        {
            _scaleTimer = Mathf.Clamp01(_scaleTimer + Time.unscaledDeltaTime / TRANSITION_DURATION);
            _currentScale = Mathf.Lerp(_startScale, _targetScale, _scaleTimer);
            if (InnerRect != null)
            {
                InnerRect.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }
        }
    }

    private void StartAlphaTween(float target, float duration)
    {
        _startAlpha = InnerCanvasGroup != null ? InnerCanvasGroup.alpha : _currentAlpha;
        _targetAlpha = target;
        if (duration <= 0f)
        {
            _alphaTimer = 1f;
            _currentAlpha = target;
            if (InnerCanvasGroup != null) InnerCanvasGroup.alpha = target;
        }
        else
        {
            _alphaTimer = 0f;
        }
    }

    private void StartScaleTween(float target, float duration)
    {
        _startScale = InnerRect != null ? InnerRect.localScale.x : _currentScale;
        _targetScale = target;
        if (duration <= 0f)
        {
            SetScaleImmediate(target);
        }
        else
        {
            _scaleTimer = 0f;
        }
    }

    private void SetScaleImmediate(float scale)
    {
        _startScale = scale;
        _targetScale = scale;
        _currentScale = scale;
        _scaleTimer = 1f;
        if (InnerRect != null)
        {
            InnerRect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private static void CacheHubSfx()
    {
        if (_cachedHubOverSfx != null && _cachedHubPressedSfx != null) return;
        var hubBtns = Resources.FindObjectsOfTypeAll<UiCellphoneHubButton>();
        for (var i = 0; i < hubBtns.Length; i++)
        {
            if (hubBtns[i] == null) continue;
            if (_cachedHubOverSfx == null && hubBtns[i].sfxOver != null)
            {
                _cachedHubOverSfx = hubBtns[i].sfxOver;
            }
            if (_cachedHubPressedSfx == null && hubBtns[i].buttonBehavior?.pressedSfx != null)
            {
                _cachedHubPressedSfx = hubBtns[i].buttonBehavior.pressedSfx;
            }
        }
    }

    private static void PlayHubOverSfx()
    {
        CacheHubSfx();
        if (_cachedHubOverSfx != null && Game.Manager?.Audio != null)
        {
            var src = Game.Manager.Audio.Play(AudioCategory.SOUND, _cachedHubOverSfx, null);
            if (src?.audioSource != null)
            {
                src.audioSource.pitch = UnityEngine.Random.Range(1f, 2f);
            }
        }
        else
        {
            RogueUiAudio.PlayBubbleOver();
        }
    }

    private static void PlayHubPressedSfx()
    {
        CacheHubSfx();
        if (_cachedHubPressedSfx != null && Game.Manager?.Audio != null)
        {
            Game.Manager.Audio.Play(AudioCategory.SOUND, _cachedHubPressedSfx, null);
        }
        else
        {
            RogueUiAudio.PlayButtonPress();
        }
    }
}
