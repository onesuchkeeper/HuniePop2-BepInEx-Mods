using System;
using DG.Tweening;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;
using RogueDate.States;
using RogueDate.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Live top HUD bar displayed during Rogue Date puzzles matching HP2's AppHeader floating
/// slot aesthetic: Round, In-Date MOVES, Affection GOAL, Wings, 4 Fruit currencies, Settings,
/// plus a centered Active Challenges badge strip directly below when challenges are enabled.
/// </summary>
internal sealed class PuzzleMovePoolHud : MonoBehaviour
{
    private TextMeshProUGUI _roundText;
    private TextMeshProUGUI _movesText;
    private TextMeshProUGUI _goalText;
    private TextMeshProUGUI _wingsText;
    private TextMeshProUGUI _talText;
    private TextMeshProUGUI _flrText;
    private TextMeshProUGUI _romText;
    private TextMeshProUGUI _sexText;
    private RectTransform _movesSlotRect;
    private Image _movesSlotBg;
    private Vector2 _shownPos;
    private Transform _modalParent;
    private Action _onExitToHolodeck;
    private bool _closing;
    private bool _zeroMovesAlertActive;
    private Tween _zeroAlertTween;

    public static PuzzleMovePoolHud AttachToCanvas(Action onExitToHolodeck)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas == null || canvas.windowContainerLow == null) return null;

        var existingAll = FindObjectsOfType<PuzzleMovePoolHud>();
        for (var i = 0; i < existingAll.Length; i++)
        {
            var ex = existingAll[i];
            if (ex != null && !ex._closing)
            {
                ex._onExitToHolodeck = onExitToHolodeck;
                ex.RefreshText();
                return ex;
            }
        }

        var parent = canvas.GetComponent<RectTransform>() ?? canvas.windowContainerLow.parent;
        var rootGo = new GameObject("RogueDate_MovePoolHud", typeof(RectTransform));
        rootGo.layer = parent.gameObject.layer;

        var hudRect = rootGo.GetComponent<RectTransform>();
        hudRect.SetParent(parent, false);
        hudRect.anchorMin = new Vector2(0.5f, 1f);
        hudRect.anchorMax = new Vector2(0.5f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -8f);
        hudRect.sizeDelta = new Vector2(1420f, 54f);

        if (canvas.headerContainer != null && canvas.headerContainer.parent == parent)
        {
            hudRect.SetSiblingIndex(canvas.headerContainer.GetSiblingIndex() + 1);
        }
        else if (canvas.windowContainerLow.parent == parent)
        {
            hudRect.SetSiblingIndex(canvas.windowContainerLow.GetSiblingIndex() + 1);
        }

        var hud = rootGo.AddComponent<PuzzleMovePoolHud>();
        hud._modalParent = parent;
        hud._onExitToHolodeck = onExitToHolodeck;

        // Floating HP2-styled header capsules across the top bar
        hud._roundText = CreateSlotCapsule(rootGo.transform, "Round", RogueUiSprites.GetHeaderRound(), -605f, 195f, RogueUiFactory.Hp2CyanText, "exo_demibold", "exo_demibold_phone", 24f, out _, out _);
        hud._movesText = CreateSlotCapsule(rootGo.transform, "Moves", RogueUiSprites.GetHeaderMoves(), -402f, 195f, new Color(1f, 0.94f, 0.55f, 1f), "exo_demibold", "exo_demibold_phone", 23f, out hud._movesSlotRect, out hud._movesSlotBg, "In-Date Moves (before Reserve drains)");
        hud._goalText = CreateSlotCapsule(rootGo.transform, "Goal", RogueUiSprites.GetHeaderGoal(), -220f, 155f, RogueUiFactory.AccentGoldColor, "exo_demibold", "exo_demibold_phone", 22f, out _, out _, "Current Date Affection Goal");
        hud._wingsText = CreateSlotCapsule(rootGo.transform, "Wings", RogueUiSprites.GetHeaderWings(), -80f, 118f, RogueUiFactory.Hp2WingsText, "exo_demibold", "exo_demibold_wings", 25f, out _, out _, "Winged Pairs Earned");
        hud._talText = CreateSlotCapsule(rootGo.transform, "Tal", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.TALENT), 56f, 130f, RogueUiFactory.Hp2TalentText, "exo_demibold", "exo_demibold_fruit_talent", 25f, out _, out _);
        hud._flrText = CreateSlotCapsule(rootGo.transform, "Flr", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.FLIRTATION), 192f, 130f, RogueUiFactory.Hp2FlirtText, "exo_demibold", "exo_demibold_fruit_flirtation", 25f, out _, out _);
        hud._romText = CreateSlotCapsule(rootGo.transform, "Rom", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.ROMANCE), 328f, 130f, RogueUiFactory.Hp2RomanceText, "exo_demibold", "exo_demibold_fruit_romance", 25f, out _, out _);
        hud._sexText = CreateSlotCapsule(rootGo.transform, "Sex", RogueUiSprites.GetHeaderAffection(PuzzleAffectionType.SEXUALITY), 464f, 130f, RogueUiFactory.Hp2SexualityText, "exo_demibold", "exo_demibold_fruit_sexuality", 25f, out _, out _);

        var settingsBtn = RogueUiFactory.CreateButton(
            "SettingsBtn",
            rootGo.transform,
            "Settings",
            16,
            () => ToggleSettings(parent, onExitToHolodeck));
        var sr = settingsBtn.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.5f, 0.5f);
        sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.pivot = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(616f, 0f);
        sr.sizeDelta = new Vector2(140f, 44f);

        BuildActiveChallengesStrip(rootGo.transform, RogueSaveManager.CurrentProfile?.ActiveRun);

        hud._shownPos = hudRect.anchoredPosition;
        hud.RefreshText();
        RogueUiAnimations.SlideFromTop(hudRect, hud._shownPos);
        return hud;
    }

    public static void BuildActiveChallengesStrip(Transform topHudParent, RogueRunState run)
    {
        var existing = topHudParent.Find("ActiveChallengesStrip");
        if (existing != null) Destroy(existing.gameObject);

        var challengeCount = run?.ActiveChallenges?.Count ?? 0;
        var relicCount = run?.Relics?.Count ?? 0;
        var totalCount = challengeCount + relicCount;
        if (totalCount == 0) return;

        var stripGo = new GameObject("ActiveChallengesStrip", typeof(RectTransform));
        stripGo.layer = topHudParent.gameObject.layer;
        var stripRt = stripGo.GetComponent<RectTransform>();
        stripRt.SetParent(topHudParent, false);
        stripRt.anchorMin = new Vector2(0.5f, 0f);
        stripRt.anchorMax = new Vector2(0.5f, 0f);
        stripRt.pivot = new Vector2(0.5f, 1f);
        stripRt.anchoredPosition = new Vector2(0f, -4f);
        stripRt.sizeDelta = new Vector2(totalCount * 54f, 42f);

        var slotSp = RogueUiSprites.GetHeaderSlot();
        var startX = -((totalCount - 1) * 52f) * 0.5f;
        var slotIdx = 0;

        for (var i = 0; i < challengeCount; i++)
        {
            var challengeId = run.ActiveChallenges[i];
            var challenge = RogueModInterface.Challenges.Get(challengeId);
            if (challenge == null) continue;

            var badgeGo = new GameObject($"ChallengeBadge_{challenge.Order}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgeGo.layer = stripGo.layer;
            var br = badgeGo.GetComponent<RectTransform>();
            br.SetParent(stripRt, false);
            br.anchorMin = new Vector2(0.5f, 0.5f);
            br.anchorMax = new Vector2(0.5f, 0.5f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = new Vector2(startX + (slotIdx++) * 52f, 0f);
            br.sizeDelta = new Vector2(46f, 38f);

            var customIcon = RogueUiSprites.GetChallengeIcon(challenge.Order);
            var bg = badgeGo.GetComponent<Image>();
            if (customIcon != null)
            {
                bg.sprite = customIcon;
                bg.useSpriteMesh = true;
                bg.preserveAspect = true;
                bg.SetNativeSize();
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = slotSp;
                bg.type = slotSp != null && slotSp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color(0.95f, 0.55f, 0.65f, 0.95f);
                var lbl = RogueUiFactory.CreateTmpText("Lbl", br, challenge.ShortBadge, 17f, Color.white, TextAlignmentOptions.Center, "exo_bold", "exo_bold_phone");
                lbl.rectTransform.offsetMin = Vector2.zero;
                lbl.rectTransform.offsetMax = Vector2.zero;
            }

            var tt = badgeGo.AddComponent<RogueHoverTooltipBehavior>();
            tt.SimpleText = challenge.Description;
            tt.Direction = CardinalDirection.SOUTH;
        }

        for (var i = 0; i < relicCount; i++)
        {
            var relicId = run.Relics[i];
            var relic = RogueModInterface.Relics.Get(relicId);
            if (relic == null) continue;

            var badgeGo = new GameObject($"RelicBadge_{relic.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgeGo.layer = stripGo.layer;
            var br = badgeGo.GetComponent<RectTransform>();
            br.SetParent(stripRt, false);
            br.anchorMin = new Vector2(0.5f, 0.5f);
            br.anchorMax = new Vector2(0.5f, 0.5f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = new Vector2(startX + (slotIdx++) * 52f, 0f);
            br.sizeDelta = new Vector2(46f, 38f);

            var bg = badgeGo.GetComponent<Image>();
            bg.sprite = slotSp;
            bg.type = slotSp != null && slotSp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = RgbaToColor(relic.BadgeColorRgba);

            var lbl = RogueUiFactory.CreateTmpText("Lbl", br, relic.ShortBadge, 16f, Color.white, TextAlignmentOptions.Center, "exo_bold", "exo_bold_phone");
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            var tt = badgeGo.AddComponent<RogueHoverTooltipBehavior>();
            tt.SimpleText = $"{relic.Name} ({relic.Category})\n{relic.Description}";
            tt.Direction = CardinalDirection.SOUTH;
        }
    }

    private static Color RgbaToColor(uint rgba)
    {
        var r = ((rgba >> 24) & 0xFF) / 255f;
        var g = ((rgba >> 16) & 0xFF) / 255f;
        var b = ((rgba >> 8) & 0xFF) / 255f;
        var a = (rgba & 0xFF) / 255f;
        return new Color(r, g, b, a);
    }

    public void HideForTransition()
    {
        _closing = true;
        KillZeroAlert();
        RogueUiAnimations.SlideToTop(GetComponent<RectTransform>(), _shownPos);
    }

    private void Update()
    {
        RefreshText();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleSettings(_modalParent, _onExitToHolodeck);
        }
    }

    private static void ToggleSettings(Transform parent, Action onExitToHolodeck)
    {
        if (RogueSettingsModal.ActiveInstance != null)
        {
            RogueSettingsModal.ActiveInstance.CloseAnimated();
            return;
        }
        RogueSettingsModal.Show(parent, onExitToHolodeck, canExitToHolodeck: true);
    }

    private void RefreshText()
    {
        var tracker = PuzzleStateRogueBase.ActiveMoveTracker;
        var run = RogueSaveManager.CurrentProfile.ActiveRun;
        var status = Game.Session?.Puzzle?.puzzleStatus;
        if (tracker == null || run == null)
        {
            if (_roundText != null) _roundText.text = string.Empty;
            if (_movesText != null) _movesText.text = string.Empty;
            if (_goalText != null) _goalText.text = string.Empty;
            if (_wingsText != null) _wingsText.text = string.Empty;
            return;
        }

        var isBonusRound = status?.bonusRound == true;
        if (_roundText != null) _roundText.text = isBonusRound ? "BONUS" : $"ROUND {run.RoundNumber}";
        if (_movesText != null)
        {
            if (isBonusRound)
            {
                _movesText.text = "MOVES --";
                _movesText.color = new Color(1f, 0.94f, 0.55f, 1f);
            }
            else
            {
                _movesText.text = $"MOVES {tracker.InDateMoves}";
                _movesText.color = tracker.InDateMoves <= 0
                    ? new Color(1f, 0.46f, 0.35f, 1f)
                    : new Color(1f, 0.94f, 0.55f, 1f);
            }
        }
        UpdateZeroMoveAlert(!isBonusRound && tracker.InDateMoves <= 0 && tracker.ReserveMoves > 0);

        if (_goalText != null)
        {
            var goal = status != null ? status.affectionGoal : 0;
            _goalText.text = goal > 0 ? $"GOAL {goal}" : "GOAL --";
        }
        if (_wingsText != null) _wingsText.text = $"{run.WingedPairs.Count}/{run.RequiredWings}";
        if (_talText != null) _talText.text = $"{run.GetCurrency(PuzzleAffectionId.Talent)}";
        if (_flrText != null) _flrText.text = $"{run.GetCurrency(PuzzleAffectionId.Flirtation)}";
        if (_romText != null) _romText.text = $"{run.GetCurrency(PuzzleAffectionId.Romance)}";
        if (_sexText != null) _sexText.text = $"{run.GetCurrency(PuzzleAffectionId.Sexuality)}";
    }

    private void UpdateZeroMoveAlert(bool isZero)
    {
        if (isZero == _zeroMovesAlertActive) return;
        _zeroMovesAlertActive = isZero;
        KillZeroAlert();

        if (_movesSlotRect == null) return;
        if (isZero)
        {
            if (_movesSlotBg != null) _movesSlotBg.color = new Color(1f, 0.55f, 0.45f, 1f);
            _movesSlotRect.localScale = Vector3.one;
            _zeroAlertTween = _movesSlotRect.DOScale(new Vector3(1.06f, 1.06f, 1f), 0.45f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetTarget(_movesSlotRect);
            _zeroAlertTween.Play();
        }
        else
        {
            if (_movesSlotBg != null) _movesSlotBg.color = Color.white;
            _movesSlotRect.localScale = Vector3.one;
        }
    }

    private void KillZeroAlert()
    {
        if (_zeroAlertTween != null && _zeroAlertTween.active)
        {
            _zeroAlertTween.Kill(false);
        }
        _zeroAlertTween = null;
    }

    private void OnDestroy()
    {
        KillZeroAlert();
    }

    private static TextMeshProUGUI CreateSlotCapsule(
        Transform parent,
        string key,
        Sprite iconSprite,
        float xPos,
        float width,
        Color textColor,
        string fontName,
        string matName,
        float fontSize,
        out RectTransform slotRectOut,
        out Image slotBgOut,
        string tooltip = null)
    {
        var slotSprite = RogueUiSprites.GetHeaderSlot();
        var go = new GameObject($"{key}_Slot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = parent.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(xPos, 0f);
        rt.sizeDelta = new Vector2(width, 46f);

        var bgImg = go.GetComponent<Image>();
        if (slotSprite != null)
        {
            bgImg.sprite = slotSprite;
            bgImg.type = slotSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = RogueUiFactory.PanelBgColor;
        }

        if (iconSprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.layer = go.layer;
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
            bgImg.raycastTarget = true;
            var tt = go.AddComponent<RogueHoverTooltipBehavior>();
            tt.SimpleText = tooltip;
            tt.Direction = CardinalDirection.SOUTH;
        }
        else
        {
            bgImg.raycastTarget = false;
        }

        slotRectOut = rt;
        slotBgOut = bgImg;
        return txt;
    }
}
