using System;
using DataLoader.Characters.Ui;
using DataLoader.Cutscenes.Ui;
using DataLoader.Editors.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Adds an "Editors  v" dropdown menu on the Title Screen next to <see cref="UiCoverArt.closeButton"/>
/// allowing the player to choose which DataLoader editor to open.
/// </summary>
internal static class TitleScreenEditorMenuHandler
{
    private const string EditorButtonName = "DataLoader_TitleEditorDropdownButton";
    private const string DropdownMenuName = "DataLoader_TitleEditorDropdownMenu";
    private const string BlockerName = "DataLoader_TitleEditorDropdownBlocker";

    public static void OnTitleCanvasReady(UiTitleCanvas titleCanvas)
    {
        if (Plugin.IsDeveloperUiHidden) return;
        if (titleCanvas == null || !titleCanvas.titleCanvas) return;

        var coverArt = titleCanvas.GetCoverArt() ?? titleCanvas.coverArt;
        if (coverArt == null || coverArt.closeButton == null) return;

        var closeRt = coverArt.closeButton.GetComponent<RectTransform>();
        if (closeRt == null || closeRt.parent == null) return;
        if (closeRt.parent.Find(EditorButtonName) != null) return;

        var layer = closeRt.gameObject.layer;

        var btnGo = new GameObject(EditorButtonName, typeof(RectTransform), typeof(Image));
        btnGo.layer = layer;
        btnGo.transform.SetParent(closeRt.parent, false);
        btnGo.transform.SetAsLastSibling();

        var closeWidth = closeRt.rect.width > 0f ? closeRt.rect.width : closeRt.sizeDelta.x;
        var closeHeight = closeRt.rect.height > 0f ? closeRt.rect.height : closeRt.sizeDelta.y;
        var btnWidth = 196f;
        var btnHeight = Mathf.Max(38f, closeHeight);

        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = closeRt.anchorMin;
        btnRt.anchorMax = closeRt.anchorMax;
        btnRt.pivot = closeRt.pivot;
        btnRt.sizeDelta = new Vector2(btnWidth, btnHeight);

        // Position directly to the left of closeButton, vertically centered with it
        var closeLeftEdge = closeRt.anchoredPosition.x - closeWidth * closeRt.pivot.x;
        var myX = closeLeftEdge - 14f - btnWidth * (1f - btnRt.pivot.x);
        var closeCenterY = closeRt.anchoredPosition.y + closeHeight * (0.5f - closeRt.pivot.y);
        var myY = closeCenterY - btnHeight * (0.5f - btnRt.pivot.y);
        btnRt.anchoredPosition = new Vector2(myX, myY);

        var btnImg = btnGo.GetComponent<Image>();
        btnImg.color = new Color(0.76f, 0.28f, 0.52f, 0.95f);
        btnImg.raycastTarget = true;

        var labelTxt = UiFactory.CreateText("Label", btnGo.transform, "Editors  v", 16, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        labelTxt.gameObject.layer = layer;
        labelTxt.raycastTarget = false;
        var txtRt = labelTxt.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(8f, 4f);
        txtRt.offsetMax = new Vector2(-8f, -4f);

        // Outside-click dismiss blocker + dropdown menu panel (each with overrideSorting so nothing on UiTitleCanvas blocks clicks)
        var blockerGo = new GameObject(BlockerName, typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster), typeof(Button));
        blockerGo.layer = layer;
        blockerGo.transform.SetParent(closeRt.parent, false);
        var blockerCanvas = blockerGo.GetComponent<Canvas>();
        blockerCanvas.overrideSorting = true;
        blockerCanvas.sortingOrder = 449;
        var blockerRt = blockerGo.GetComponent<RectTransform>();
        blockerRt.anchorMin = Vector2.zero;
        blockerRt.anchorMax = Vector2.one;
        blockerRt.offsetMin = Vector2.zero;
        blockerRt.offsetMax = Vector2.zero;
        var blockerImg = blockerGo.GetComponent<Image>();
        blockerImg.color = new Color(0f, 0f, 0f, 0.01f);
        blockerGo.SetActive(false);

        var menuGo = UiFactory.CreatePanel(DropdownMenuName, closeRt.parent, new Color(0.14f, 0.15f, 0.20f, 0.98f));
        var menuCanvas = menuGo.AddComponent<Canvas>();
        menuCanvas.overrideSorting = true;
        menuCanvas.sortingOrder = 450;
        menuGo.AddComponent<GraphicRaycaster>();
        var menuRt = menuGo.GetComponent<RectTransform>();
        menuRt.anchorMin = btnRt.anchorMin;
        menuRt.anchorMax = btnRt.anchorMax;
        menuRt.pivot = new Vector2(0.5f, 1f);

        // Always open downward from the button's bottom edge
        var centerX = btnRt.anchoredPosition.x + btnWidth * (0.5f - btnRt.pivot.x);
        var bottomEdge = btnRt.anchoredPosition.y - btnHeight * btnRt.pivot.y;
        menuRt.anchoredPosition = new Vector2(centerX, bottomEdge - 6f);
        menuRt.sizeDelta = new Vector2(btnWidth, 430f);

        var (menuScroll, menuContent) = UiFactory.CreateScrollView("MenuScroll", menuGo.transform);
        var scrollRt = menuScroll.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(4f, 4f);
        scrollRt.offsetMax = new Vector2(-4f, -4f);

        SetLayerRecursive(menuGo, layer);
        menuGo.SetActive(false);

        void CloseMenu()
        {
            menuGo.SetActive(false);
            blockerGo.SetActive(false);
            labelTxt.text = "Editors  v";
        }

        void AddOption(string optionTitle, Action onSelected)
        {
            var optGo = UiFactory.CreatePanel($"Opt_{optionTitle}", menuContent, new Color(0.28f, 0.34f, 0.48f, 1f));
            var optLe = optGo.AddComponent<LayoutElement>();
            optLe.minHeight = 34f;
            optLe.preferredHeight = 34f;
            optGo.GetComponent<Image>().raycastTarget = true;

            var optTxt = UiFactory.CreateText("Label", optGo.transform, optionTitle, 14, TextAnchor.MiddleCenter, Color.white);
            optTxt.raycastTarget = false;
            var optTxtRt = optTxt.rectTransform;
            optTxtRt.anchorMin = Vector2.zero;
            optTxtRt.anchorMax = Vector2.one;
            optTxtRt.offsetMin = new Vector2(4f, 2f);
            optTxtRt.offsetMax = new Vector2(-4f, -2f);

            var optBehavior = optGo.AddComponent<ButtonBehavior>();
            optBehavior.ignoreDragDrop = true;
            optBehavior.pressedSfx = coverArt.closeButton.pressedSfx;
            optBehavior.overSfx = coverArt.closeButton.overSfx;
            optBehavior.ButtonPressedEvent += _ =>
            {
                CloseMenu();
                try
                {
                    onSelected();
                }
                catch (Exception ex)
                {
                    ModInterface.Log.Error($"DataLoader: Failed to open {optionTitle}: {ex}");
                }
            };
            SetLayerRecursive(optGo, layer);
        }

        AddOption("Cutscene Editor", () =>
        {
            ModInterface.Log.Message("DataLoader: Opening Cutscene Editor overlay.");
            CutsceneEditorOverlay.Open(titleCanvas, Plugin.StepRegistry);
        });

        AddOption("Character Editor", () =>
        {
            ModInterface.Log.Message("DataLoader: Opening Character Editor overlay.");
            CharacterEditorOverlay.Open(titleCanvas);
        });

        AddOption("Girl Pair Editor", () => GirlPairEditorOverlay.Open(titleCanvas));
        AddOption("Dialog Trigger Editor", () => DialogTriggerEditorOverlay.Open(titleCanvas));
        AddOption("Item Editor", () => ItemEditorOverlay.Open(titleCanvas));
        AddOption("Location Editor", () => LocationEditorOverlay.Open(titleCanvas));
        AddOption("Photo Editor", () => PhotoEditorOverlay.Open(titleCanvas));
        AddOption("Fav Question Editor", () => QuestionEditorOverlay.Open(titleCanvas));
        AddOption("Ability Editor", () => AbilityEditorOverlay.Open(titleCanvas));
        AddOption("Ailment Editor", () => AilmentEditorOverlay.Open(titleCanvas));
        AddOption("Token Editor", () => TokenEditorOverlay.Open(titleCanvas));
        AddOption("Energy Editor", () => EnergyEditorOverlay.Open(titleCanvas));
        AddOption("Code Editor", () => CodeEditorOverlay.Open(titleCanvas));

        AddOption("Meta Data Editor", () =>
        {
            ModInterface.Log.Message("DataLoader: Opening Meta Data Editor overlay.");
            MetadataEditorOverlay.Open(titleCanvas);
        });

        blockerGo.GetComponent<Button>().onClick.AddListener(CloseMenu);

        var btnBehavior = btnGo.AddComponent<ButtonBehavior>();
        btnBehavior.ignoreDragDrop = true;
        btnBehavior.pressedSfx = coverArt.closeButton.pressedSfx;
        btnBehavior.overSfx = coverArt.closeButton.overSfx;
        btnBehavior.overTransitionDefs.Add(new ButtonStateTransitionDef
        {
            type = ButtonStateTransitionType.SCALE,
            val = 1.05f,
            rectTransformTarget = btnRt
        });
        btnBehavior.downTransitionDefs.Add(new ButtonStateTransitionDef
        {
            type = ButtonStateTransitionType.SCALE,
            val = 0.92f,
            rectTransformTarget = btnRt
        });

        btnBehavior.ButtonPressedEvent += _ =>
        {
            var nextOpen = !menuGo.activeSelf;
            if (nextOpen)
            {
                blockerGo.transform.SetAsLastSibling();
                btnGo.transform.SetAsLastSibling();
                menuGo.transform.SetAsLastSibling();
                blockerGo.SetActive(true);
                menuGo.SetActive(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(menuContent);
                menuScroll.verticalNormalizedPosition = 1f;
                labelTxt.text = "Editors  ^";
            }
            else
            {
                CloseMenu();
            }
        };

        ModInterface.Log.Message($"DataLoader: Added Title Screen Editors dropdown at {btnRt.anchoredPosition}.");
    }

    private static void SetLayerRecursive(GameObject root, int layer)
    {
        root.layer = layer;
        foreach (Transform child in root.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }
}
