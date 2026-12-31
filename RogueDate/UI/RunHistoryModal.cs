using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate.UI;

internal sealed class RogueStartRunConfig
{
    public List<RelativeId> Challenges { get; set; } = new();
    public bool ExcludeNonBasePairGirls { get; set; }
    public bool ExcludeUnpairedGirls { get; set; }
    public List<RelativeId> SelectedGirlIds { get; set; }
    public int? Seed { get; set; }
}

internal sealed class RoguePendingRunSummary
{
    public bool Victory { get; set; }
    public string Summary { get; set; }
    public RogueRunRecord Record { get; set; }
}

/// <summary>
/// Modals launched from The Holodeck menu for configuring and launching a Rogue Date run
/// (challenges, character pool filters, seed, and options) and viewing Run History / Unlocks.
/// </summary>
internal static class HolodeckModals
{
    public static void ShowStartRunModal(Transform parent, RogueProfileData profile, Action<RogueStartRunConfig> onStartConfirmed)
    {
        if (parent == null || profile == null) return;

        var fullCatalog = RogueGirlCatalog.FromGameData();
        var scrim = CreateScrim(parent, "RogueDate_StartRunScrim");
        var modal = RogueUiFactory.CreatePanel(
            "StartRunModal",
            scrim.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-490f, -320f),
            new Vector2(490f, 320f),
            RogueUiFactory.PanelBgColor);

        var selectedChallenges = new HashSet<RelativeId>();
        var excludeNoBasePair = false;
        var excludeUnpaired = false;
        HashSet<RelativeId> manualSelectedGirls = null;
        var currentSeed = Environment.TickCount;
        var allChallenges = RogueModInterface.Challenges.All
            .OrderBy(c => c.Order)
            .ToList();
        TextMeshProUGUI poolPreviewText = null;
        TextMeshProUGUI pickGirlsBtnLabel = null;
        Button startBtn = null;

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            modal.transform,
            profile.ActiveRun != null ? "START NEW RUN? (REPLACES ACTIVE RUN)" : "CONFIGURE ROGUE DATE SIMULATION",
            26f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top);
        title.rectTransform.offsetMin = new Vector2(24f, 20f);
        title.rectTransform.offsetMax = new Vector2(-24f, -18f);

        // Left Column: Stacking Challenges
        var leftCol = RogueUiFactory.CreateCardPanel(
            "ChallengesCol",
            modal.transform,
            new Vector2(0.03f, 0.17f),
            new Vector2(0.51f, 0.86f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        var challHdr = RogueUiFactory.CreateTmpText(
            "ChallHdr",
            leftCol.transform,
            "<b>STACKING CHALLENGES</b>",
            19f,
            RogueUiFactory.Hp2CyanText,
            TextAlignmentOptions.MidlineLeft);
        PositionAnchors(challHdr.rectTransform, 0.05f, 0.86f, 0.95f, 0.96f);

        var checkBg = RogueUiSprites.GetCheckboxBg();
        var checkMark = RogueUiSprites.GetCheckboxCheck();
        var lockMark = RogueUiSprites.GetCheckboxLock();

        var rowStep = allChallenges.Count > 0 ? Math.Min(0.195f, 0.78f / allChallenges.Count) : 0.195f;
        var rowHeight = rowStep * 0.87f;

        for (var i = 0; i < allChallenges.Count; i++)
        {
            var challenge = allChallenges[i];
            var unlocked = challenge.IsUnlocked(profile);
            var yTop = 0.83f - i * rowStep;
            var yBot = yTop - rowHeight;

            var rowBtn = CreateCheckboxRow(
                leftCol.transform,
                $"Challenge_{challenge.Order}",
                unlocked ? challenge.Description : $"{challenge.Description}\n<color=#88AACC>(Locked)</color>",
                unlocked,
                false,
                checkBg,
                checkMark,
                lockMark,
                0.04f,
                yBot,
                0.96f,
                yTop,
                out var markImg,
                out _);

            if (unlocked)
            {
                var capturedId = challenge.Id;
                rowBtn.onClick.AddListener(() =>
                {
                    if (selectedChallenges.Contains(capturedId)) selectedChallenges.Remove(capturedId);
                    else selectedChallenges.Add(capturedId);

                    if (markImg != null)
                    {
                        markImg.enabled = selectedChallenges.Contains(capturedId);
                    }
                    RefreshPoolPreview();
                });
            }
        }

        // Right Column: Character Pool & Run Options
        var rightCol = RogueUiFactory.CreateCardPanel(
            "OptionsCol",
            modal.transform,
            new Vector2(0.53f, 0.17f),
            new Vector2(0.97f, 0.86f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        var optHdr = RogueUiFactory.CreateTmpText(
            "OptHdr",
            rightCol.transform,
            "<b>POOL & RUN OPTIONS</b>",
            19f,
            RogueUiFactory.Hp2CyanText,
            TextAlignmentOptions.MidlineLeft);
        PositionAnchors(optHdr.rectTransform, 0.05f, 0.87f, 0.95f, 0.97f);

        var basePairsBtn = CreateCheckboxRow(
            rightCol.transform,
            "OptExcludeNonBasePairs",
            "Exclude characters without base-game non-single date pairs\n<size=13><color=#9BC2DF>Filters out solo/special characters lacking vanilla double-date pairs</color></size>",
            true,
            false,
            checkBg,
            checkMark,
            lockMark,
            0.04f,
            0.69f,
            0.96f,
            0.85f,
            out var basePairsMark,
            out _);

        var unpairedBtn = CreateCheckboxRow(
            rightCol.transform,
            "OptExcludeUnpaired",
            "Exclude characters with zero compatible pairs\n<size=13><color=#9BC2DF>Keeps modded double-date pairs while removing solo-only girls</color></size>",
            true,
            false,
            checkBg,
            checkMark,
            lockMark,
            0.04f,
            0.51f,
            0.96f,
            0.67f,
            out var unpairedMark,
            out _);

        var skipCutsceneBtn = CreateCheckboxRow(
            rightCol.transform,
            "OptSkipCutscenes",
            "Skip date & baggage cutscenes\n<size=13><color=#9BC2DF>Fast-forwards bonus round and Rap dialog sequences</color></size>",
            true,
            RogueSaveManager.SaveData.SkipCutscenes,
            checkBg,
            checkMark,
            lockMark,
            0.04f,
            0.33f,
            0.96f,
            0.49f,
            out var skipMark,
            out _);

        var pickGirlsBtn = RogueUiFactory.CreateButton(
            "PickGirlsBtn",
            rightCol.transform,
            $"Select Girls in Pool ({fullCatalog.Girls.Count}/{fullCatalog.Girls.Count})...",
            15,
            () =>
            {
                var currentEffective = fullCatalog.CreateFiltered(excludeUnpaired, excludeNoBasePair, manualSelectedGirls);
                var initialSelection = new HashSet<RelativeId>(currentEffective.Girls.Select(g => g.GirlId));
                var previewRun = new RogueRunState { ActiveChallenges = selectedChallenges.ToList() };
                var reqWings = RogueBalanceConfig.GetRequiredWings(previewRun);
                ShowGirlPoolPickerModal(
                    scrim.transform,
                    fullCatalog,
                    initialSelection,
                    reqWings,
                    confirmed =>
                    {
                        manualSelectedGirls = confirmed;
                        RefreshPoolPreview();
                    });
            });
        PositionAnchors(pickGirlsBtn.GetComponent<RectTransform>(), 0.04f, 0.21f, 0.96f, 0.31f);
        pickGirlsBtnLabel = pickGirlsBtn.GetComponentInChildren<TextMeshProUGUI>();

        // Seed bar (editable string seed + reroll) + pool preview at bottom of right column
        var seedLbl = RogueUiFactory.CreateTmpText(
            "SeedLbl",
            rightCol.transform,
            "<b>Seed:</b>",
            15f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.MidlineLeft);
        PositionAnchors(seedLbl.rectTransform, 0.05f, 0.105f, 0.18f, 0.19f);

        var seedBox = RogueUiFactory.CreateCardPanel(
            "SeedInputBox",
            rightCol.transform,
            new Vector2(0.18f, 0.108f),
            new Vector2(0.64f, 0.188f),
            Vector2.zero,
            Vector2.zero,
            new Color(0.05f, 0.09f, 0.18f, 0.96f));
        var seedInput = seedBox.AddComponent<InputField>();
        seedInput.characterLimit = 48;

        var seedValueTxt = RogueUiFactory.CreateText(
            "Text",
            seedBox.transform,
            currentSeed.ToString(),
            15,
            Color.white,
            TextAnchor.MiddleLeft);
        seedValueTxt.supportRichText = false;
        PositionAnchors(seedValueTxt.rectTransform, 0.06f, 0.08f, 0.94f, 0.92f);

        var seedPlaceholder = RogueUiFactory.CreateText(
            "Placeholder",
            seedBox.transform,
            "Enter seed or text...",
            14,
            new Color(0.62f, 0.72f, 0.85f, 0.55f),
            TextAnchor.MiddleLeft);
        seedPlaceholder.supportRichText = false;
        PositionAnchors(seedPlaceholder.rectTransform, 0.06f, 0.08f, 0.94f, 0.92f);

        seedInput.targetGraphic = seedBox.GetComponent<Image>();
        seedInput.textComponent = seedValueTxt;
        seedInput.placeholder = seedPlaceholder;
        seedInput.text = currentSeed.ToString();

        var rerollBtn = RogueUiFactory.CreateButton("RerollSeedBtn", rightCol.transform, "New Seed", 14, () =>
        {
            currentSeed = unchecked(currentSeed * 1664525 + 1013904223) & 0x7FFFFFFF;
            if (currentSeed == 0) currentSeed = Environment.TickCount & 0x7FFFFFFF;
            seedInput.text = currentSeed.ToString();
        });
        PositionAnchors(rerollBtn.GetComponent<RectTransform>(), 0.66f, 0.108f, 0.95f, 0.188f);

        poolPreviewText = RogueUiFactory.CreateTmpText(
            "PoolPreview",
            rightCol.transform,
            string.Empty,
            15f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.MidlineLeft);
        PositionAnchors(poolPreviewText.rectTransform, 0.05f, 0.015f, 0.95f, 0.095f);

        // Launch & Cancel buttons
        var startSp = RogueUiSprites.GetNewStartButton();
        var startSpOver = RogueUiSprites.GetNewStartButtonOver();
        startBtn = RogueUiFactory.CreateButton(
            "LaunchBtn",
            modal.transform,
            startSp != null ? string.Empty : "LAUNCH SIMULATION",
            20,
            () =>
            {
                var list = new List<RelativeId>(selectedChallenges);
                var cfg = new RogueStartRunConfig
                {
                    Challenges = list,
                    ExcludeNonBasePairGirls = excludeNoBasePair,
                    ExcludeUnpairedGirls = excludeUnpaired,
                    SelectedGirlIds = manualSelectedGirls?.ToList(),
                    Seed = RogueRunManager.ResolveSeedFromString(seedInput.text, currentSeed)
                };
                UnityEngine.Object.Destroy(scrim);
                onStartConfirmed?.Invoke(cfg);
            },
            true,
            null,
            true,
            startSp,
            startSpOver);
        var sr = startBtn.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.5f, 0f);
        sr.anchorMax = new Vector2(0.5f, 0f);
        sr.offsetMin = new Vector2(-260f, 18f);
        sr.offsetMax = new Vector2(-12f, 76f);

        var cancelBtn = RogueUiFactory.CreateButton(
            "CancelBtn",
            modal.transform,
            "Cancel",
            19,
            () => RogueUiAnimations.DropToBottom(modal.GetComponent<RectTransform>(), Vector2.zero, onComplete: () => UnityEngine.Object.Destroy(scrim)));
        var cr = cancelBtn.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0.5f, 0f);
        cr.anchorMax = new Vector2(0.5f, 0f);
        cr.offsetMin = new Vector2(12f, 18f);
        cr.offsetMax = new Vector2(260f, 76f);

        void RefreshPoolPreview()
        {
            if (poolPreviewText == null || startBtn == null) return;
            var filtered = fullCatalog.CreateFiltered(excludeUnpaired, excludeNoBasePair, manualSelectedGirls);
            var previewRun = new RogueRunState { ActiveChallenges = selectedChallenges.ToList() };
            var reqWings = RogueBalanceConfig.GetRequiredWings(previewRun);
            var valid = filtered.Girls.Count >= RogueBalanceConfig.MIN_GIRL_POOL_SIZE
                && filtered.CompatiblePairCount >= reqWings;

            if (pickGirlsBtnLabel != null)
            {
                pickGirlsBtnLabel.text = manualSelectedGirls != null
                    ? $"Select Girls in Pool ({filtered.Girls.Count}/{fullCatalog.Girls.Count} Custom)..."
                    : $"Select Girls in Pool ({filtered.Girls.Count}/{fullCatalog.Girls.Count})...";
            }

            poolPreviewText.text = valid
                ? $"Pool: <b>{filtered.Girls.Count}</b> Girls  •  <b>{filtered.CompatiblePairCount}</b> Compatible Pairs (Need {reqWings} Wings)"
                : $"<color=#FF7777>Pool too small: {filtered.Girls.Count} Girls, {filtered.CompatiblePairCount} Pairs (Need 6+ Girls & {reqWings}+ Pairs)</color>";
            startBtn.interactable = valid;
        }

        basePairsBtn.onClick.AddListener(() =>
        {
            excludeNoBasePair = !excludeNoBasePair;
            if (basePairsMark != null) basePairsMark.enabled = excludeNoBasePair;
            RefreshPoolPreview();
        });

        unpairedBtn.onClick.AddListener(() =>
        {
            excludeUnpaired = !excludeUnpaired;
            if (unpairedMark != null) unpairedMark.enabled = excludeUnpaired;
            RefreshPoolPreview();
        });

        skipCutsceneBtn.onClick.AddListener(() =>
        {
            RogueSaveManager.SaveData.SkipCutscenes = !RogueSaveManager.SaveData.SkipCutscenes;
            Game.Persistence?.SaveGame();
            if (skipMark != null) skipMark.enabled = RogueSaveManager.SaveData.SkipCutscenes;
        });

        RefreshPoolPreview();
        Canvas.ForceUpdateCanvases();
        RogueUiAnimations.RiseFromBottom(modal.GetComponent<RectTransform>(), Vector2.zero);
    }

    private static void ShowGirlPoolPickerModal(
        Transform parent,
        RogueGirlCatalog fullCatalog,
        HashSet<RelativeId> selectedGirls,
        int requiredWings,
        Action<HashSet<RelativeId>> onConfirmed)
    {
        var pickerScrim = CreateScrim(parent, "RogueDate_GirlPoolPickerScrim");
        var modal = RogueUiFactory.CreatePanel(
            "GirlPoolPickerModal",
            pickerScrim.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-460f, -310f),
            new Vector2(460f, 310f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            modal.transform,
            $"SELECT GIRLS FOR RUN POOL (MINIMUM {RogueBalanceConfig.MIN_GIRL_POOL_SIZE})",
            22f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top);
        title.rectTransform.offsetMin = new Vector2(20f, 16f);
        title.rectTransform.offsetMax = new Vector2(-20f, -14f);

        var gridCard = RogueUiFactory.CreateCardPanel(
            "GirlPickerGrid",
            modal.transform,
            new Vector2(0.03f, 0.19f),
            new Vector2(0.97f, 0.87f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        var statusTxt = RogueUiFactory.CreateTmpText(
            "StatusTxt",
            modal.transform,
            string.Empty,
            15f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.Center);
        PositionAnchors(statusTxt.rectTransform, 0.04f, 0.115f, 0.96f, 0.185f);

        Button confirmBtn = null;
        var pageIndex = 0;
        const int cols = 6;
        const int rows = 3;
        const int perPage = cols * rows;
        var allGirls = fullCatalog.Girls;
        var totalPages = Math.Max(1, (int)Math.Ceiling(allGirls.Count / (double)perPage));

        void RebuildGrid()
        {
            for (var i = gridCard.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(gridCard.transform.GetChild(i).gameObject);
            }

            pageIndex = Mathf.Clamp(pageIndex, 0, totalPages - 1);
            var startIdx = pageIndex * perPage;

            const float left = 0.025f;
            const float right = 0.975f;
            const float top = 0.96f;
            var bottom = totalPages > 1 ? 0.13f : 0.04f;
            var cellW = (right - left) / cols;
            var cellH = (top - bottom) / rows;

            for (var i = 0; i < perPage && (startIdx + i) < allGirls.Count; i++)
            {
                var meta = allGirls[startIdx + i];
                var isSelected = selectedGirls.Contains(meta.GirlId);
                var col = i % cols;
                var row = i / cols;

                var cardGo = new GameObject($"PickGirl_{meta.GirlId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                cardGo.layer = modal.layer;
                cardGo.GetComponent<RectTransform>().SetParent(gridCard.transform, false);
                PositionAnchors(
                    cardGo.GetComponent<RectTransform>(),
                    left + col * cellW + 0.006f,
                    top - (row + 1) * cellH + 0.008f,
                    left + (col + 1) * cellW - 0.006f,
                    top - row * cellH - 0.008f);

                var cardImg = cardGo.GetComponent<Image>();
                var cardSpr = RogueUiSprites.GetRogueCard9Slice();
                if (cardSpr != null)
                {
                    cardImg.sprite = cardSpr;
                    cardImg.type = cardSpr.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                }
                cardImg.color = isSelected
                    ? new Color(0.16f, 0.34f, 0.56f, 0.96f)
                    : new Color(0.08f, 0.10f, 0.15f, 0.62f);

                if (isSelected)
                {
                    var outline = cardGo.AddComponent<Outline>();
                    outline.effectColor = RogueUiFactory.AccentGoldColor;
                    outline.effectDistance = new Vector2(2f, 2f);
                }

                var girlDef = ModInterface.GameData?.GetGirl(meta.GirlId);
                var head = girlDef != null ? (girlDef.GetHead(true) ?? girlDef.GetHead(false)) : null;
                if (head != null)
                {
                    var headGo = new GameObject("Head", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    headGo.layer = modal.layer;
                    var hr = headGo.GetComponent<RectTransform>();
                    hr.SetParent(cardGo.transform, false);
                    hr.anchorMin = new Vector2(0.5f, 0.62f);
                    hr.anchorMax = new Vector2(0.5f, 0.62f);
                    hr.pivot = new Vector2(0.5f, 0.5f);
                    hr.anchoredPosition = Vector2.zero;
                    var hImg = headGo.GetComponent<Image>();
                    hImg.sprite = head;
                    hImg.useSpriteMesh = true;
                    hImg.preserveAspect = true;
                    hImg.SetNativeSize();
                    hImg.color = isSelected ? Color.white : new Color(0.45f, 0.45f, 0.50f, 0.55f);
                    hImg.raycastTarget = false;
                }

                var statusStr = isSelected ? "<color=#66FFAA>IN</color>" : "<color=#8899AA>OUT</color>";
                var lbl = RogueUiFactory.CreateTmpText(
                    "Name",
                    cardGo.transform,
                    $"{meta.Name}\n<size=11>{statusStr}</size>",
                    13f,
                    isSelected ? Color.white : new Color(0.60f, 0.65f, 0.72f, 0.80f),
                    TextAlignmentOptions.Bottom);
                lbl.raycastTarget = false;
                PositionAnchors(lbl.rectTransform, 0.04f, 0.04f, 0.96f, 0.34f);

                var tt = cardGo.AddComponent<RogueHoverTooltipBehavior>();
                var pairCount = meta.CompatiblePartners.Count(p => selectedGirls.Contains(p));
                tt.SimpleText = $"{meta.Name}\nLoves: {RogueShopGenerator.GetTokenDisplayName(meta.FavoriteTokenId)}\nCompatible in selection: {pairCount}";
                tt.Direction = CardinalDirection.NORTH;

                var capturedId = meta.GirlId;
                var btn = cardGo.GetComponent<Button>();
                btn.targetGraphic = cardImg;
                btn.onClick.AddListener(() =>
                {
                    RogueUiAudio.PlayPhoneTab();
                    if (selectedGirls.Contains(capturedId)) selectedGirls.Remove(capturedId);
                    else selectedGirls.Add(capturedId);
                    RebuildGrid();
                });
            }

            if (totalPages > 1)
            {
                var prevBtn = RogueUiFactory.CreateButton("PrevPage", gridCard.transform, "<", 14, () =>
                {
                    pageIndex = (pageIndex - 1 + totalPages) % totalPages;
                    RebuildGrid();
                });
                PositionAnchors(prevBtn.GetComponent<RectTransform>(), 0.34f, 0.02f, 0.43f, 0.11f);

                var pageLbl = RogueUiFactory.CreateTmpText("PageLbl", gridCard.transform, $"{pageIndex + 1}/{totalPages}", 14f, RogueUiFactory.TextLightColor, TextAlignmentOptions.Center);
                PositionAnchors(pageLbl.rectTransform, 0.44f, 0.02f, 0.56f, 0.11f);

                var nextBtn = RogueUiFactory.CreateButton("NextPage", gridCard.transform, ">", 14, () =>
                {
                    pageIndex = (pageIndex + 1) % totalPages;
                    RebuildGrid();
                });
                PositionAnchors(nextBtn.GetComponent<RectTransform>(), 0.57f, 0.02f, 0.66f, 0.11f);
            }

            var preview = fullCatalog.CreateFiltered(false, false, selectedGirls);
            var meetsMin = preview.Girls.Count >= RogueBalanceConfig.MIN_GIRL_POOL_SIZE;
            var meetsWings = preview.CompatiblePairCount >= requiredWings;
            var valid = meetsMin && meetsWings;

            statusTxt.text = !meetsMin
                ? $"<color=#FF7777>Selected: {preview.Girls.Count} Girls — Minimum {RogueBalanceConfig.MIN_GIRL_POOL_SIZE} girls required.</color>"
                : !meetsWings
                ? $"<color=#FF7777>Selected: {preview.Girls.Count} Girls, {preview.CompatiblePairCount} Compatible Pairs — Need at least {requiredWings} pairs for Wings.</color>"
                : $"<color=#66FFAA>Selected: {preview.Girls.Count} Girls  •  {preview.CompatiblePairCount} Compatible Pairs (Ready)</color>";

            if (confirmBtn != null)
            {
                confirmBtn.interactable = valid;
            }
        }

        var selectAllBtn = RogueUiFactory.CreateButton("SelectAllBtn", modal.transform, "Select All", 15, () =>
        {
            foreach (var g in allGirls) selectedGirls.Add(g.GirlId);
            RebuildGrid();
        });
        PositionAnchors(selectAllBtn.GetComponent<RectTransform>(), 0.03f, 0.025f, 0.21f, 0.105f);

        var clearBtn = RogueUiFactory.CreateButton("ClearBtn", modal.transform, "Clear All", 15, () =>
        {
            selectedGirls.Clear();
            RebuildGrid();
        });
        PositionAnchors(clearBtn.GetComponent<RectTransform>(), 0.23f, 0.025f, 0.41f, 0.105f);

        confirmBtn = RogueUiFactory.CreateButton("ConfirmPoolBtn", modal.transform, "Confirm Pool", 16, () =>
        {
            var copy = new HashSet<RelativeId>(selectedGirls);
            UnityEngine.Object.Destroy(pickerScrim);
            onConfirmed?.Invoke(copy);
        });
        PositionAnchors(confirmBtn.GetComponent<RectTransform>(), 0.56f, 0.025f, 0.78f, 0.105f);

        var cancelPickerBtn = RogueUiFactory.CreateButton("CancelPoolBtn", modal.transform, "Cancel", 16, () =>
        {
            UnityEngine.Object.Destroy(pickerScrim);
        });
        PositionAnchors(cancelPickerBtn.GetComponent<RectTransform>(), 0.80f, 0.025f, 0.97f, 0.105f);

        RebuildGrid();
        Canvas.ForceUpdateCanvases();
        RogueUiAnimations.RiseFromBottom(modal.GetComponent<RectTransform>(), Vector2.zero);
    }

    public static void ShowRunHistoryModal(Transform parent, RogueProfileData profile)
    {
        if (parent == null || profile == null) return;

        var scrim = CreateScrim(parent, "RogueDate_HistoryScrim");
        var modal = RogueUiFactory.CreatePanel(
            "HistoryModal",
            scrim.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-410f, -290f),
            new Vector2(410f, 290f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            modal.transform,
            "ROGUE DATE RUN HISTORY & UNLOCKS",
            24f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top);
        title.rectTransform.offsetMin = new Vector2(20f, 16f);
        title.rectTransform.offsetMax = new Vector2(-20f, -16f);

        // Summary stats card
        var summaryCard = RogueUiFactory.CreateCardPanel(
            "SummaryCard",
            modal.transform,
            new Vector2(0.04f, 0.74f),
            new Vector2(0.96f, 0.88f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);
        var totalChallenges = RogueModInterface.Challenges.All.Count;
        var summaryTxt = RogueUiFactory.CreateTmpText(
            "SummaryTxt",
            summaryCard.transform,
            $"<b>Runs Attempted:</b> {profile.RunsAttempted}     •     <b>Victories:</b> <color=#66FFAA>{profile.RunsCompleted}</color>     •     <b>Highest Challenge:</b> {profile.HighestChallengeCleared}/{totalChallenges}",
            17f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.Center);
        PositionAnchors(summaryTxt.rectTransform, 0.03f, 0.08f, 0.97f, 0.92f);

        // Passive Unlocks row with HP2 item slots + tooltips
        var passivesCard = RogueUiFactory.CreateCardPanel(
            "PassivesCard",
            modal.transform,
            new Vector2(0.04f, 0.49f),
            new Vector2(0.96f, 0.72f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        var passHdr = RogueUiFactory.CreateTmpText(
            "PassHdr",
            passivesCard.transform,
            "<b>PASSIVE GIFT UNLOCKS</b>",
            15f,
            RogueUiFactory.Hp2CyanText,
            TextAlignmentOptions.MidlineLeft);
        PositionAnchors(passHdr.rectTransform, 0.03f, 0.72f, 0.97f, 0.96f);

        var allPassives = RogueModInterface.PassiveGifts.All
            .OrderBy(p => p.UnlockOrder)
            .ToList();
        var slotSprite = RogueUiSprites.GetPhoneItemSlot();
        var pStep = allPassives.Count > 0 ? Math.Min(0.176f, 0.84f / allPassives.Count) : 0.176f;
        var pWidth = Math.Min(0.13f, pStep * 0.78f);
        for (var i = 0; i < allPassives.Count; i++)
        {
            var passive = allPassives[i];
            var id = passive.Id;
            var unlocked = passive.IsUnlocked(profile);

            var itemDef = ModInterface.Data != null && ModInterface.Data.TryGetRuntimeDataId(GameDataType.Item, id, out _)
                ? ModInterface.GameData?.GetItem(id)
                : null;

            var x0 = 0.08f + i * pStep;
            var slotGo = new GameObject($"Passive_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            slotGo.layer = modal.layer;
            slotGo.GetComponent<RectTransform>().SetParent(passivesCard.transform, false);
            PositionAnchors(slotGo.GetComponent<RectTransform>(), x0, 0.10f, x0 + pWidth, 0.68f);

            var bg = slotGo.GetComponent<Image>();
            bg.sprite = slotSprite;
            bg.preserveAspect = true;
            bg.color = unlocked ? Color.white : new Color(0.42f, 0.44f, 0.52f, 0.55f);

            if (itemDef?.itemSprite != null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.layer = modal.layer;
                var ir = iconGo.GetComponent<RectTransform>();
                ir.SetParent(slotGo.transform, false);
                ir.anchorMin = new Vector2(0.5f, 0.5f);
                ir.anchorMax = new Vector2(0.5f, 0.5f);
                ir.pivot = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = Vector2.zero;
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = itemDef.itemSprite;
                iconImg.useSpriteMesh = true;
                iconImg.preserveAspect = true;
                iconImg.SetNativeSize();
                iconImg.color = unlocked ? Color.white : new Color(0.25f, 0.25f, 0.30f, 0.45f);
                iconImg.raycastTarget = false;
            }

            var tt = slotGo.AddComponent<RogueHoverTooltipBehavior>();
            tt.Direction = CardinalDirection.NORTH;
            if (unlocked && itemDef != null)
            {
                tt.ItemDef = itemDef;
            }
            else
            {
                var reqText = !string.IsNullOrEmpty(passive.LockRequirementText)
                    ? passive.LockRequirementText
                    : "Win more Rogue Date runs to unlock";
                tt.SimpleText = $"Locked Passive Gift\n{reqText}";
            }
        }

        // Recent Runs list
        var historyCard = RogueUiFactory.CreateCardPanel(
            "RecentRunsCard",
            modal.transform,
            new Vector2(0.04f, 0.15f),
            new Vector2(0.96f, 0.47f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        var recHdr = RogueUiFactory.CreateTmpText("RecHdr", historyCard.transform, "<b>RECENT RUNS</b>", 15f, RogueUiFactory.Hp2CyanText, TextAlignmentOptions.MidlineLeft);
        PositionAnchors(recHdr.rectTransform, 0.03f, 0.80f, 0.97f, 0.96f);

        if (profile.RunHistory.Count == 0)
        {
            var empty = RogueUiFactory.CreateTmpText("Empty", historyCard.transform, "No completed runs yet.", 16f, RogueUiFactory.TextMutedColor, TextAlignmentOptions.Center);
            PositionAnchors(empty.rectTransform, 0.05f, 0.15f, 0.95f, 0.78f);
        }
        else
        {
            var limit = Math.Min(6, profile.RunHistory.Count);
            var rowBgSprite = RogueUiSprites.GetPairsBg();
            for (var i = 0; i < limit; i++)
            {
                var r = profile.RunHistory[i];
                var col = i % 2;
                var row = i / 2;
                var x0 = 0.03f + col * 0.485f;
                var y1 = 0.76f - row * 0.24f;
                var y0 = y1 - 0.21f;

                var rowGo = new GameObject($"RunRow_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                rowGo.layer = modal.layer;
                rowGo.GetComponent<RectTransform>().SetParent(historyCard.transform, false);
                PositionAnchors(rowGo.GetComponent<RectTransform>(), x0, y0, x0 + 0.455f, y1);
                var rImg = rowGo.GetComponent<Image>();
                if (rowBgSprite != null)
                {
                    rImg.sprite = rowBgSprite;
                    rImg.type = rowBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    rImg.color = Color.white;
                }
                else
                {
                    rImg.color = new Color(0.06f, 0.16f, 0.30f, 0.88f);
                }

                var outcome = r.Victory ? "<color=#66FFAA>WIN</color>" : "<color=#FF7777>LOSS</color>";
                var challengeBadges = r.Challenges.Select(c => RogueModInterface.Challenges.Get(c)?.ShortBadge ?? c.ToString());
                var chall = r.Challenges.Count > 0 ? $"  [{string.Join(",", challengeBadges)}]" : string.Empty;
                var txt = RogueUiFactory.CreateTmpText(
                    "Txt",
                    rowGo.transform,
                    $"<b>{outcome}</b>  •  {r.DatesCompleted} dates, {r.WingsEarned} wings{chall}",
                    14f,
                    RogueUiFactory.TextLightColor,
                    TextAlignmentOptions.Center);
                PositionAnchors(txt.rectTransform, 0.04f, 0.06f, 0.96f, 0.94f);
            }
        }

        var closeBtn = RogueUiFactory.CreateButton(
            "CloseBtn",
            modal.transform,
            "Close",
            19,
            () => RogueUiAnimations.DropToBottom(modal.GetComponent<RectTransform>(), Vector2.zero, onComplete: () => UnityEngine.Object.Destroy(scrim)));
        var cr = closeBtn.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0.5f, 0f);
        cr.anchorMax = new Vector2(0.5f, 0f);
        cr.offsetMin = new Vector2(-100f, 16f);
        cr.offsetMax = new Vector2(100f, 66f);
        Canvas.ForceUpdateCanvases();
        RogueUiAnimations.RiseFromBottom(modal.GetComponent<RectTransform>(), Vector2.zero);
    }

    public static void ShowRunSummaryModal(Transform parent, RoguePendingRunSummary pending)
    {
        if (parent == null || pending == null) return;

        var scrim = CreateScrim(parent, "RogueDate_RunSummaryScrim");
        var modal = RogueUiFactory.CreatePanel(
            "RunSummaryModal",
            scrim.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-360f, -240f),
            new Vector2(360f, 240f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            modal.transform,
            pending.Victory ? "SIMULATION COMPLETE" : "SIMULATION FAILED",
            25f,
            pending.Victory ? RogueUiFactory.AccentGoldColor : new Color(1f, 0.52f, 0.48f, 1f),
            TextAlignmentOptions.Top,
            "exo_bold",
            "exo_bold_phone");
        title.rectTransform.offsetMin = new Vector2(22f, 20f);
        title.rectTransform.offsetMax = new Vector2(-22f, -20f);

        var card = RogueUiFactory.CreateCardPanel(
            "SummaryCard",
            modal.transform,
            new Vector2(0.05f, 0.22f),
            new Vector2(0.95f, 0.80f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        var rec = pending.Record;
        var extraLines = new List<string>();
        if (!string.IsNullOrEmpty(pending.Summary)) extraLines.Add(pending.Summary);
        if (rec?.Challenges != null && rec.Challenges.Count > 0)
        {
            var challengeNames = rec.Challenges.Select(c => RogueModInterface.Challenges.Get(c)?.Name ?? c.ToString());
            extraLines.Add($"Active Challenges: {string.Join(", ", challengeNames)}");
        }
        if (rec?.BossPairNames != null && rec.BossPairNames.Count > 0)
        {
            extraLines.Add($"Gauntlet Pairs: {string.Join("  •  ", rec.BossPairNames)}");
        }
        if (pending.Victory)
        {
            extraLines.Add("<color=#66FFAA>New challenges & shop rewards unlocked in The Holodeck!</color>");
        }

        var body = RogueUiFactory.CreateTmpText(
            "Body",
            card.transform,
            string.Join("\n\n", extraLines),
            17f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.Center,
            "exo_demibold",
            "exo_demibold_phone");
        PositionAnchors(body.rectTransform, 0.06f, 0.06f, 0.94f, 0.94f);

        var closeBtn = RogueUiFactory.CreateButton(
            "ContinueBtn",
            modal.transform,
            "Continue",
            19,
            () => RogueUiAnimations.DropToBottom(modal.GetComponent<RectTransform>(), Vector2.zero, onComplete: () => UnityEngine.Object.Destroy(scrim)));
        var cr = closeBtn.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0.5f, 0f);
        cr.anchorMax = new Vector2(0.5f, 0f);
        cr.offsetMin = new Vector2(-120f, 18f);
        cr.offsetMax = new Vector2(120f, 74f);

        Canvas.ForceUpdateCanvases();
        RogueUiAnimations.RiseFromBottom(modal.GetComponent<RectTransform>(), Vector2.zero);
    }

    public static void ShowTutorialModal(Transform parent)
    {
        if (parent == null) return;

        var scrim = CreateScrim(parent, "RogueDate_TutorialScrim");
        var modal = RogueUiFactory.CreatePanel(
            "TutorialModal",
            scrim.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-470f, -315f),
            new Vector2(470f, 315f),
            RogueUiFactory.PanelBgColor);

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            modal.transform,
            "ROGUE DATE — HOW TO PLAY",
            25f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top,
            "exo_bold",
            "exo_bold_phone");
        title.rectTransform.offsetMin = new Vector2(20f, 16f);
        title.rectTransform.offsetMax = new Vector2(-20f, -16f);

        var card = RogueUiFactory.CreateCardPanel(
            "TutorialBodyCard",
            modal.transform,
            new Vector2(0.03f, 0.14f),
            new Vector2(0.97f, 0.87f),
            Vector2.zero,
            Vector2.zero,
            RogueUiFactory.CardBgColor);

        const string tutorialText =
            "<b><color=#FFD659>1. GOAL — SCULPT YOUR ROSTER & BEAT THE GAUNTLET</color></b>\n" +
            "• Earn <b>Wings</b> from <b>3 compatible pairs</b> (4 on Challenge 1), then challenge <b>Mt. Nymphojaro</b>.\n" +
            "• In the Final Gauntlet, you must date <b>EVERY active girl in your pool</b> in pairs before facing <b>Moxie & Jewn</b>!\n" +
            "• Trim weak or badly-baggaged girls down to an <b>even roster (minimum 6)</b> before Affection Goals grow too high.\n\n" +
            "<b><color=#66E6FF>2. ROUND FLOW</color></b>\n" +
            "• <b>Location Select:</b> Pick 1 of 3 locations (2 girls each). Click portraits to inspect compatibility & baggage.\n" +
            "• <b>Baggage Choice (Rap):</b> On arrival, pick <b>1 baggage from either girl</b> (1 random option per girl). That girl unlocks the baggage AND +1 Gift Slot. <i>Tip: Stack bad baggage onto a girl you plan to remove later!</i>\n" +
            "• <b>Action:</b> Choose <b>Talk</b> (answer her question for +1 Favorite stat level) or <b>Rest</b> (+Reserve Moves).\n" +
            "• <b>Shop:</b> Spend <b>Fruits</b> earned after dates! Drag Smoothies, Foods, Date Gifts, or Passive Gifts onto girls/slots, swap gifts between girls, or pay to remove a girl. Stock refreshes every 3 dates.\n" +
            "• <b>Date:</b> Pick a <b>Double Date</b> (both girls, HP2 rules) or <b>Solo Date</b> (1 girl, 8x8 HP1 rules — Broken Hearts reduce Affection, and winning lets you remove 1 of the pair for free!).\n\n" +
            "<b><color=#FF88CC>3. TWO-POOL MOVES, FRUITS, WINGS & RELICS</color></b>\n" +
            "• <b>Moves:</b> Each date gives fresh <b>In-Date Moves</b> (spent first & boosted by Joy matches) plus shared <b>Reserve Moves</b>. Unused In-Date Moves do not carry over; losing all Reserve Moves ends the run.\n" +
            "• <b>Fruits:</b> All post-date currency is awarded as <b>Fruit drops</b> after winning a date (+1 Fruit per Relationship Level).\n" +
            "• <b>Wings & Relics:</b> Winning a Double Date with a <b>compatible pair where both are Lv 1+</b> earns <b>Wings</b> and triggers a bonus round. Returning to The Holodeck lets you draft <b>1 of 3 Relics</b> for the rest of the run!";

        var body = RogueUiFactory.CreateTmpText(
            "TutorialBody",
            card.transform,
            tutorialText,
            14.2f,
            RogueUiFactory.TextLightColor,
            TextAlignmentOptions.TopLeft,
            "exo_demibold",
            "exo_demibold_phone");
        PositionAnchors(body.rectTransform, 0.03f, 0.03f, 0.97f, 0.97f);

        var closeBtn = RogueUiFactory.CreateButton(
            "CloseBtn",
            modal.transform,
            "Close",
            19,
            () => RogueUiAnimations.DropToBottom(modal.GetComponent<RectTransform>(), Vector2.zero, onComplete: () => UnityEngine.Object.Destroy(scrim)));
        var cr = closeBtn.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0.5f, 0f);
        cr.anchorMax = new Vector2(0.5f, 0f);
        cr.offsetMin = new Vector2(-110f, 16f);
        cr.offsetMax = new Vector2(110f, 68f);

        Canvas.ForceUpdateCanvases();
        RogueUiAnimations.RiseFromBottom(modal.GetComponent<RectTransform>(), Vector2.zero);
    }

    private static Button CreateCheckboxRow(
        Transform parent,
        string name,
        string label,
        bool unlocked,
        bool initialChecked,
        Sprite boxSprite,
        Sprite checkSprite,
        Sprite lockSprite,
        float x0,
        float y0,
        float x1,
        float y1,
        out Image markImg,
        out TextMeshProUGUI labelTmp)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = parent.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        PositionAnchors(rt, x0, y0, x1, y1);

        var bg = go.GetComponent<Image>();
        bg.color = unlocked ? new Color(0.08f, 0.22f, 0.40f, 0.72f) : new Color(0.08f, 0.11f, 0.18f, 0.50f);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.interactable = unlocked;

        // Checkbox box on the left
        var boxGo = new GameObject("Box", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        boxGo.layer = go.layer;
        var br = boxGo.GetComponent<RectTransform>();
        br.SetParent(rt, false);
        br.anchorMin = new Vector2(0f, 0.5f);
        br.anchorMax = new Vector2(0f, 0.5f);
        br.pivot = new Vector2(0f, 0.5f);
        br.anchoredPosition = new Vector2(12f, 0f);
        br.sizeDelta = new Vector2(36f, 36f);
        var bImg = boxGo.GetComponent<Image>();
        bImg.sprite = boxSprite;
        bImg.preserveAspect = true;
        bImg.color = unlocked ? Color.white : new Color(0.6f, 0.6f, 0.68f, 0.6f);
        bImg.raycastTarget = false;

        var markGo = new GameObject("Mark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        markGo.layer = go.layer;
        var mr = markGo.GetComponent<RectTransform>();
        mr.SetParent(br, false);
        mr.anchorMin = Vector2.zero;
        mr.anchorMax = Vector2.one;
        mr.offsetMin = new Vector2(4f, 4f);
        mr.offsetMax = new Vector2(-4f, -4f);
        markImg = markGo.GetComponent<Image>();
        markImg.sprite = unlocked ? checkSprite : (lockSprite ?? checkSprite);
        markImg.preserveAspect = true;
        markImg.color = unlocked ? Color.white : new Color(0.85f, 0.85f, 0.9f, 0.85f);
        markImg.enabled = !unlocked || initialChecked;
        markImg.raycastTarget = false;

        labelTmp = RogueUiFactory.CreateTmpText(
            "Label",
            rt,
            label,
            15f,
            unlocked ? RogueUiFactory.TextLightColor : RogueUiFactory.TextMutedColor,
            TextAlignmentOptions.MidlineLeft);
        PositionAnchors(labelTmp.rectTransform, 0f, 0.06f, 1f, 0.94f);
        labelTmp.rectTransform.offsetMin = new Vector2(58f, 0f);
        labelTmp.rectTransform.offsetMax = new Vector2(-10f, 0f);

        return btn;
    }

    private static void PositionAnchors(RectTransform r, float x0, float y0, float x1, float y1)
    {
        r.anchorMin = new Vector2(x0, y0);
        r.anchorMax = new Vector2(x1, y1);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    private static GameObject CreateScrim(Transform parent, string name)
    {
        var scrim = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        scrim.layer = parent.gameObject.layer;
        var rect = scrim.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        scrim.GetComponent<Image>().color = new Color(0f, 0.03f, 0.08f, 0.72f);
        return scrim;
    }
}
