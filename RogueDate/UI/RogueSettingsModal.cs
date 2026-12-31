using System;
using System.Collections.Generic;
using Hp2BaseMod.Ui;
using RogueDate.Data;
using RogueDate.Patches;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RogueDate.UI;

/// <summary>
/// Recreated Rogue Date Settings menu styled like the top cellphone's Settings app:
/// mirrors all base-game PlayerData settings plus "Save & Exit to Holodeck" and "Return to Title".
/// </summary>
internal sealed class RogueSettingsModal : MonoBehaviour
{
    public static RogueSettingsModal ActiveInstance { get; private set; }

    private RectTransform _panelRect;
    private Vector2 _panelTargetPos;
    private bool _isClosing;
    private TextMeshProUGUI _fullscreenVal;
    private TextMeshProUGUI _resolutionVal;
    private TextMeshProUGUI _censorshipVal;
    private TextMeshProUGUI _musicVal;
    private TextMeshProUGUI _soundVal;
    private TextMeshProUGUI _voiceVal;
    private TextMeshProUGUI _skipCutscenesVal;
    private TextMeshProUGUI _hologramGirlsVal;
    private List<string> _resolutions;

    public static RogueSettingsModal Show(Transform parent, Action onExitToHolodeck, bool canExitToHolodeck)
    {
        if (parent == null) return null;
        if (ActiveInstance != null)
        {
            ActiveInstance.CloseAnimated();
            return null;
        }

        var scrim = new GameObject("RogueDate_SettingsScrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        scrim.layer = parent.gameObject.layer;
        var scrimRect = scrim.GetComponent<RectTransform>();
        scrimRect.SetParent(parent, false);
        scrimRect.anchorMin = Vector2.zero;
        scrimRect.anchorMax = Vector2.one;
        scrimRect.offsetMin = Vector2.zero;
        scrimRect.offsetMax = Vector2.zero;
        scrim.GetComponent<Image>().color = new Color(0f, 0.03f, 0.08f, 0.72f);

        var modal = scrim.AddComponent<RogueSettingsModal>();
        ActiveInstance = modal;
        modal.Build(scrimRect, onExitToHolodeck, canExitToHolodeck);
        return modal;
    }

    public void CloseAnimated()
    {
        if (_isClosing) return;
        _isClosing = true;
        Game.Persistence?.SaveGame();
        RogueUiAnimations.SlideToTop(_panelRect, _panelTargetPos, 620f, 0.28f, () =>
        {
            if (this != null && gameObject != null) Destroy(gameObject);
        });
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(ActiveInstance, this)) ActiveInstance = null;
    }

    private void Build(RectTransform scrimRect, Action onExitToHolodeck, bool canExitToHolodeck)
    {
        var playerData = Game.Persistence?.playerData;
        _resolutions = Game.Manager?.gameCamera?.GetScreenResolutionOptions() ?? new List<string>();

        var panel = RogueUiFactory.CreatePanel(
            "SettingsPanel",
            scrimRect,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(-310f, -624f),
            new Vector2(310f, -64f),
            RogueUiFactory.PanelBgColor);
        _panelRect = panel.GetComponent<RectTransform>();
        _panelTargetPos = _panelRect.anchoredPosition;

        var title = RogueUiFactory.CreateTmpText(
            "Title",
            panel.transform,
            "ROGUE DATE SETTINGS",
            22f,
            RogueUiFactory.AccentGoldColor,
            TextAlignmentOptions.Top,
            "exo_bold",
            "exo_bold_phone");
        title.rectTransform.offsetMin = new Vector2(16f, 16f);
        title.rectTransform.offsetMax = new Vector2(-16f, -14f);

        var rowY = 0.885f;
        const float rowH = 0.062f;
        const float rowStep = 0.070f;

        _fullscreenVal = BuildSelectorRow(panel.transform, "Fullscreen", rowY, rowH, () => ChangeFullscreen(-1), () => ChangeFullscreen(1));
        rowY -= rowStep;

        _resolutionVal = BuildSelectorRow(panel.transform, "Resolution", rowY, rowH, () => ChangeResolution(-1), () => ChangeResolution(1));
        rowY -= rowStep;

        if (playerData != null && playerData.censorPatched)
        {
            _censorshipVal = BuildSelectorRow(panel.transform, "Censorship", rowY, rowH, () => ChangeCensorship(), () => ChangeCensorship());
            rowY -= rowStep;
        }

        _musicVal = BuildSelectorRow(panel.transform, "Music Volume", rowY, rowH,
            () => ChangeVolume(pd => pd.musicVol, (pd, v) => pd.musicVol = v, -1),
            () => ChangeVolume(pd => pd.musicVol, (pd, v) => pd.musicVol = v, 1));
        rowY -= rowStep;

        _soundVal = BuildSelectorRow(panel.transform, "Sound Volume", rowY, rowH,
            () => ChangeVolume(pd => pd.soundVol, (pd, v) => pd.soundVol = v, -1),
            () => ChangeVolume(pd => pd.soundVol, (pd, v) => pd.soundVol = v, 1));
        rowY -= rowStep;

        _voiceVal = BuildSelectorRow(panel.transform, "Voice Volume", rowY, rowH,
            () => ChangeVolume(pd => pd.voiceVol, (pd, v) => pd.voiceVol = v, -1),
            () => ChangeVolume(pd => pd.voiceVol, (pd, v) => pd.voiceVol = v, 1));
        rowY -= rowStep;

        _skipCutscenesVal = BuildSelectorRow(panel.transform, "Skip Cutscenes", rowY, rowH, ToggleSkipCutscenes, ToggleSkipCutscenes);
        rowY -= rowStep;

        _hologramGirlsVal = BuildSelectorRow(panel.transform, "Hologram Girls", rowY, rowH, ToggleHologramGirls, ToggleHologramGirls);

        // Save & Exit to Holodeck
        if (canExitToHolodeck)
        {
            var holodeckBtn = RogueUiFactory.CreateButton("ExitHolodeckBtn", panel.transform, "Save & Exit to Holodeck", 16, () =>
            {
                Game.Persistence?.SaveGame();
                Destroy(gameObject);
                onExitToHolodeck?.Invoke();
            });
            PositionRect(holodeckBtn.gameObject, 0.12f, 0.195f, 0.88f, 0.27f);
        }

        // Return to Title
        var titleBtn = RogueUiFactory.CreateButton("ReturnTitleBtn", panel.transform, "Return to Title Screen", 16, () =>
        {
            Game.Persistence?.SaveGame();
            Destroy(gameObject);
            Game.Session?.gameCanvas?.UnloadGame();
        });
        PositionRect(titleBtn.gameObject, 0.12f, 0.11f, 0.88f, 0.185f);

        // Close
        var closeBtn = RogueUiFactory.CreateButton("CloseBtn", panel.transform, "Resume", 17, CloseAnimated);
        PositionRect(closeBtn.gameObject, 0.28f, 0.025f, 0.72f, 0.095f);

        RefreshLabels();
        RogueUiAnimations.SlideFromTop(_panelRect, _panelTargetPos, 620f, 0.36f);
    }

    private TextMeshProUGUI BuildSelectorRow(Transform parent, string label, float yTop, float height, Action onPrev, Action onNext)
    {
        var yMin = yTop - height;
        var rowCard = RogueUiFactory.CreateCardPanel($"{label}_RowBg", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.12f, 0.20f, 0.36f, 0.65f));
        var settingBg = RogueUiSprites.GetSettingBg();
        if (settingBg != null)
        {
            var bgImg = rowCard.GetComponent<Image>();
            bgImg.sprite = settingBg;
            bgImg.type = settingBg.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = Color.white;
        }
        PositionRect(rowCard, 0.05f, yMin, 0.95f, yTop);

        var lbl = RogueUiFactory.CreateTmpText($"{label}_Lbl", rowCard.transform, label, 16f, RogueUiFactory.TextLightColor, TextAlignmentOptions.MidlineLeft, "exo_demibold", "exo_demibold_phone");
        PositionRect(lbl.gameObject, 0.04f, 0.06f, 0.44f, 0.94f);

        CreateArrowButton($"{label}_Prev", rowCard.transform, isRight: false, "<", onPrev, 0.46f, 0.56f);

        var valText = RogueUiFactory.CreateTmpText($"{label}_Val", rowCard.transform, string.Empty, 16f, RogueUiFactory.AccentGoldColor, TextAlignmentOptions.Center, "exo_bold", "exo_bold_phone");
        PositionRect(valText.gameObject, 0.56f, 0.06f, 0.86f, 0.94f);

        CreateArrowButton($"{label}_Next", rowCard.transform, isRight: true, ">", onNext, 0.87f, 0.97f);

        return valText;
    }

    private static void CreateArrowButton(string name, Transform parent, bool isRight, string fallback, Action onClick, float xMin, float xMax)
    {
        var normal = isRight ? RogueUiSprites.GetSettingArrowRight() : RogueUiSprites.GetSettingArrowLeft();
        var over = isRight ? RogueUiSprites.GetSettingArrowRightOver() : RogueUiSprites.GetSettingArrowLeftOver();
        if (normal == null)
        {
            var fb = RogueUiFactory.CreateButton(name, parent, fallback, 16, onClick);
            PositionRect(fb.gameObject, xMin, 0.10f, xMax, 0.90f);
            return;
        }

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = parent.gameObject.layer;
        go.GetComponent<RectTransform>().SetParent(parent, false);
        PositionRect(go, xMin, 0.12f, xMax, 0.88f);

        var img = go.GetComponent<Image>();
        img.sprite = normal;
        img.preserveAspect = true;
        img.color = Color.white;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            RogueUiAudio.PlayButtonPress();
            onClick?.Invoke();
        });

        var swap = go.AddComponent<ModUiFactory.ButtonHoverSwapBehavior>();
        swap.Image = img;
        swap.Normal = normal;
        swap.Over = over ?? normal;
        swap.Button = btn;
    }

    private void ChangeFullscreen(int delta)
    {
        var pd = Game.Persistence?.playerData;
        if (pd == null) return;

        pd.windowMode = !pd.windowMode;
        if (Game.Manager?.gameCamera != null)
        {
            Game.Manager.gameCamera.skipScreenCheck = true;
            Game.Manager.gameCamera.Refresh();
        }
        RefreshLabels();
    }

    private void ChangeResolution(int delta)
    {
        var pd = Game.Persistence?.playerData;
        if (pd == null || _resolutions.Count == 0) return;

        var count = _resolutions.Count;
        pd.resolutionIndex = ((pd.resolutionIndex + delta) % count + count) % count;
        Game.Manager?.gameCamera?.Refresh();
        RefreshLabels();
    }

    private void ChangeCensorship()
    {
        var pd = Game.Persistence?.playerData;
        if (pd == null) return;
        pd.censoredMode = !pd.censoredMode;
        RefreshLabels();
    }

    private void ChangeVolume(Func<PlayerData, int> getter, Action<PlayerData, int> setter, int delta)
    {
        var pd = Game.Persistence?.playerData;
        if (pd == null) return;

        setter(pd, Mathf.Clamp(getter(pd) + delta, 0, 10));
        Game.Manager?.Audio?.Refresh();
        RefreshLabels();
    }

    private void ToggleSkipCutscenes()
    {
        var save = RogueSaveManager.SaveData;
        if (save == null) return;
        save.SkipCutscenes = !save.SkipCutscenes;
        Game.Persistence?.SaveGame();
        RefreshLabels();
    }

    private void ToggleHologramGirls()
    {
        var save = RogueSaveManager.SaveData;
        if (save == null) return;
        save.HologramAllGirls = !save.HologramAllGirls;
        Game.Persistence?.SaveGame();
        UiDollDialogAndBossPatch.RefreshLiveDollHolograms();
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        var pd = Game.Persistence?.playerData;
        if (pd == null) return;

        if (_fullscreenVal != null)
        {
            _fullscreenVal.text = pd.windowMode ? "Windowed" : "Fullscreen";
        }

        if (_resolutionVal != null)
        {
            if (_resolutions.Count > 0 && pd.resolutionIndex >= 0 && pd.resolutionIndex < _resolutions.Count)
            {
                _resolutionVal.text = _resolutions[pd.resolutionIndex];
            }
            else
            {
                _resolutionVal.text = $"{Screen.width} x {Screen.height}";
            }
        }

        if (_censorshipVal != null)
        {
            _censorshipVal.text = pd.censoredMode ? "Censored" : "Uncensored";
        }

        if (_musicVal != null) _musicVal.text = $"{pd.musicVol * 10}%";
        if (_soundVal != null) _soundVal.text = $"{pd.soundVol * 10}%";
        if (_voiceVal != null) _voiceVal.text = $"{pd.voiceVol * 10}%";
        if (_skipCutscenesVal != null) _skipCutscenesVal.text = RogueSaveManager.SaveData.SkipCutscenes ? "On" : "Off";
        if (_hologramGirlsVal != null) _hologramGirlsVal.text = RogueSaveManager.SaveData.HologramAllGirls ? "On" : "Off";
    }

    private static void PositionRect(GameObject go, float minX, float minY, float maxX, float maxY)
    {
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(minX, minY);
        r.anchorMax = new Vector2(maxX, maxY);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
