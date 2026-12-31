using UnityEngine;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Centralized helpers for suppressing and restoring HuniePop 2's vanilla cellphone, status open button,
/// and header HUD elements when custom modes take over screen space.
/// </summary>
public static class UiHudSuppressionUtility
{
    /// <summary>
    /// Locks and hides (or restores) the vanilla <see cref="UiCellphone"/> completely off-screen.
    /// </summary>
    public static void SetVanillaPhoneHidden(bool hidden)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas?.cellphone == null) return;

        var phone = canvas.cellphone;
        if (hidden)
        {
            phone.isLocked = true;
            phone.openAppLocked = true;
            if (phone.canvasGroup != null)
            {
                phone.canvasGroup.blocksRaycasts = false;
            }

            phone.rectTransform.anchoredPosition = new Vector2(phone.xValues.x, phone.yValues.x);
            return;
        }

        phone.isLocked = false;
        phone.openAppLocked = false;
        phone.gameObject.SetActive(true);
        if (phone.canvasGroup != null)
        {
            phone.canvasGroup.blocksRaycasts = true;
        }

        var statusApp = phone.GetComponentInChildren<UiCellphoneAppStatus>(true);
        statusApp?.openButtonBehavior?.Enable();
    }

    /// <summary>
    /// Keeps the vanilla <see cref="UiCellphone"/> active as a closed status bar while locking out
    /// its open apps and optionally hiding the status open button, or restores normal open behavior.
    /// </summary>
    public static void SetVanillaPhoneAppsLocked(bool locked, bool hideOpenButton = true)
    {
        var canvas = Game.Session?.gameCanvas;
        if (canvas?.cellphone == null) return;

        var phone = canvas.cellphone;
        phone.gameObject.SetActive(true);
        phone.isLocked = locked;
        phone.openAppLocked = locked;

        if (locked && phone.isOpen)
        {
            phone.Close();
        }

        var statusApp = phone.GetComponentInChildren<UiCellphoneAppStatus>(true);
        if (statusApp?.openButtonBehavior == null) return;

        if (locked)
        {
            statusApp.openButtonBehavior.Disable();
            if (hideOpenButton)
            {
                statusApp.openButtonBehavior.gameObject.SetActive(false);
            }
        }
        else
        {
            statusApp.openButtonBehavior.gameObject.SetActive(true);
            statusApp.openButtonBehavior.Enable();
        }
    }

    /// <summary>
    /// Locks and hides (or restores) the vanilla <see cref="UiAppHeader"/> bar.
    /// </summary>
    public static void SetVanillaHeaderSuppressed(bool suppressed)
    {
        var header = Game.Session?.gameCanvas?.header;
        if (header == null) return;

        if (suppressed)
        {
            header.isLocked = true;
            header.rectTransform.anchoredPosition = new Vector2(header.xValues.x, header.yValues.x);
            header.gameObject.SetActive(false);
            return;
        }

        header.isLocked = false;
        header.gameObject.SetActive(true);
    }
}
