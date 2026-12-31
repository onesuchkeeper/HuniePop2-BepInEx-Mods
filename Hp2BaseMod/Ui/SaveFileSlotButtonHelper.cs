using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Manages secondary mode-launch buttons inside HuniePop 2's <see cref="UiAppSaveFile"/> cards,
/// fixing HP2's zero-width <c>saveFileButtonLabel</c> layout quirk and cleanly splitting the 498px card footer.
/// </summary>
public static class SaveFileSlotButtonHelper
{
    private const float DEFAULT_HALF_BUTTON_WIDTH = 222f;
    private const float DEFAULT_FOOTER_GAP = 12f;

    /// <summary>
    /// Attaches, updates, or hides a secondary button next to <see cref="UiAppSaveFile.saveFileButton"/>.
    /// When <paramref name="visible"/> is <see langword="false"/>, the primary button is re-centered.
    /// </summary>
    public static GameObject AttachOrUpdateSecondaryButton(
        UiAppSaveFile slot,
        string buttonName,
        string labelText,
        bool visible,
        Action onPressed)
    {
        if (slot == null || string.IsNullOrEmpty(buttonName)) return null;

        var loadRect = slot.saveFileButtonRectTransform;
        var parentTransform = loadRect != null ? loadRect.parent : slot.transform;
        if (parentTransform == null) return null;

        var existingTransform = parentTransform.Find(buttonName);
        if (!visible)
        {
            if (existingTransform != null)
            {
                existingTransform.gameObject.SetActive(false);
            }

            CenterPrimaryButton(loadRect);
            return existingTransform != null ? existingTransform.gameObject : null;
        }

        GameObject btnGo;
        if (existingTransform == null)
        {
            btnGo = CreateButtonFromTemplate(slot, parentTransform, buttonName, labelText);
        }
        else
        {
            btnGo = existingTransform.gameObject;
            btnGo.SetActive(true);
            ConfigureButtonLabel(btnGo, labelText);
        }

        if (btnGo == null) return null;

        ShareHorizontalFooterSpace(slot, loadRect, btnGo.GetComponent<RectTransform>());
        BindClickHandler(btnGo, onPressed);
        btnGo.transform.SetAsLastSibling();
        return btnGo;
    }

    /// <summary>
    /// Centers <paramref name="primaryButtonRect"/> horizontally inside its card footer.
    /// </summary>
    public static void CenterPrimaryButton(RectTransform primaryButtonRect)
    {
        if (primaryButtonRect == null) return;
        primaryButtonRect.anchoredPosition = new Vector2(0f, primaryButtonRect.anchoredPosition.y);
    }

    /// <summary>
    /// Stretches a button label <see cref="RectTransform"/> across its parent button so TMP auto-sizing does not wrap vertically.
    /// </summary>
    public static void StretchLabelRect(RectTransform labelRect)
    {
        if (labelRect == null) return;

        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.offsetMin = new Vector2(12f, 2f);
        labelRect.offsetMax = new Vector2(-12f, -2f);
        labelRect.localScale = Vector3.one;
    }

    /// <summary>
    /// Configures the TMP or legacy <see cref="Text"/> label inside <paramref name="buttonGo"/> with stretched bounds and auto-sizing.
    /// </summary>
    public static void ConfigureButtonLabel(
        GameObject buttonGo,
        string labelText,
        float minFontSize = 15f,
        float maxFontSize = 27f)
    {
        if (buttonGo == null) return;

        var tmp = buttonGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            // HP2's SaveFileButton label has a 0-width RectTransform with Overflow; stretch it so wrapping/autosizing never squishes into 1 char per line.
            StretchLabelRect(tmp.rectTransform);
            tmp.text = labelText;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSizeMax = maxFontSize;
            tmp.fontSizeMin = minFontSize;
            tmp.enableAutoSizing = true;
            return;
        }

        var uiText = buttonGo.GetComponentInChildren<Text>(true);
        if (uiText != null)
        {
            uiText.text = labelText;
            uiText.font?.RequestCharactersInTexture(labelText, uiText.fontSize, uiText.fontStyle);
            uiText.SetAllDirty();
        }
    }

    /// <summary>
    /// Splits the 498px save-file footer space evenly between <paramref name="primaryRect"/> and <paramref name="secondaryRect"/>.
    /// </summary>
    public static void ShareHorizontalFooterSpace(
        UiAppSaveFile slot,
        RectTransform primaryRect,
        RectTransform secondaryRect,
        float halfButtonWidth = DEFAULT_HALF_BUTTON_WIDTH,
        float gap = DEFAULT_FOOTER_GAP)
    {
        if (secondaryRect == null) return;

        var offsetX = (halfButtonWidth + gap) * 0.5f;

        if (primaryRect != null
            && Mathf.Approximately(primaryRect.anchorMin.x, primaryRect.anchorMax.x)
            && Mathf.Approximately(primaryRect.anchorMin.y, primaryRect.anchorMax.y))
        {
            var height = primaryRect.sizeDelta.y > 0f ? primaryRect.sizeDelta.y : Math.Max(primaryRect.rect.height, 58f);
            var y = primaryRect.anchoredPosition.y;

            primaryRect.pivot = new Vector2(0.5f, 0.5f);
            primaryRect.sizeDelta = new Vector2(halfButtonWidth, height);
            primaryRect.anchoredPosition = new Vector2(-offsetX, y);

            if (slot?.saveFileButtonLabel != null)
            {
                StretchLabelRect(slot.saveFileButtonLabel.rectTransform);
                slot.saveFileButtonLabel.enableWordWrapping = false;
                slot.saveFileButtonLabel.fontSizeMax = 27f;
                slot.saveFileButtonLabel.fontSizeMin = 15f;
                slot.saveFileButtonLabel.enableAutoSizing = true;
            }

            secondaryRect.anchorMin = primaryRect.anchorMin;
            secondaryRect.anchorMax = primaryRect.anchorMax;
            secondaryRect.pivot = new Vector2(0.5f, 0.5f);
            secondaryRect.localScale = primaryRect.localScale;
            secondaryRect.sizeDelta = new Vector2(halfButtonWidth, height);
            secondaryRect.anchoredPosition = new Vector2(offsetX, y);
            return;
        }

        secondaryRect.anchorMin = new Vector2(0.5f, 0f);
        secondaryRect.anchorMax = new Vector2(0.5f, 0f);
        secondaryRect.pivot = new Vector2(0.5f, 0f);
        secondaryRect.localScale = Vector3.one;
        secondaryRect.sizeDelta = new Vector2(halfButtonWidth, 58f);
        secondaryRect.anchoredPosition = new Vector2(offsetX, 12f);
    }

    private static GameObject CreateButtonFromTemplate(UiAppSaveFile slot, Transform parentTransform, string buttonName, string labelText)
    {
        if (slot.saveFileButton != null)
        {
            var clone = UnityEngine.Object.Instantiate(slot.saveFileButton.gameObject, parentTransform, false);
            clone.name = buttonName;
            clone.SetActive(true);

            var bb = clone.GetComponent<ButtonBehavior>();
            if (bb != null)
            {
                bb.Enable();
            }

            if (clone.GetComponentInChildren<TextMeshProUGUI>(true) == null && slot.saveFileButtonLabel != null)
            {
                var labelClone = UnityEngine.Object.Instantiate(slot.saveFileButtonLabel.gameObject, clone.transform, false);
                StretchLabelRect(labelClone.GetComponent<RectTransform>());
            }

            ConfigureButtonLabel(clone, labelText);
            return clone;
        }

        var fallbackBtn = ModUiFactory.CreateButton(buttonName, parentTransform, labelText, 18, null);
        return fallbackBtn.gameObject;
    }

    private static void BindClickHandler(GameObject btnGo, Action onPressed)
    {
        var bb = btnGo.GetComponent<ButtonBehavior>();
        if (bb != null)
        {
            // Reuse one driver component to avoid duplicate ButtonPressedEvent subscriptions across refreshes.
            var handler = btnGo.GetComponent<SaveFileButtonDriver>() ?? btnGo.AddComponent<SaveFileButtonDriver>();
            handler.Bind(bb, onPressed);
            return;
        }

        var uBtn = btnGo.GetComponent<Button>();
        if (uBtn != null)
        {
            uBtn.onClick.RemoveAllListeners();
            if (onPressed != null)
            {
                uBtn.onClick.AddListener(() => onPressed());
            }
        }
    }

    private sealed class SaveFileButtonDriver : MonoBehaviour
    {
        private ButtonBehavior _button;
        private Action _onPressed;

        public void Bind(ButtonBehavior button, Action onPressed)
        {
            if (_button != button && _button != null)
            {
                _button.ButtonPressedEvent -= HandlePressed;
            }

            _onPressed = onPressed;
            if (_button == null && button != null)
            {
                _button = button;
                _button.ButtonPressedEvent += HandlePressed;
            }
        }

        private void HandlePressed(ButtonBehavior _)
        {
            _onPressed?.Invoke();
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.ButtonPressedEvent -= HandlePressed;
                _button = null;
            }
        }
    }
}
