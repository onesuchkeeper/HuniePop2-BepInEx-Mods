using HarmonyLib;

namespace Hp2BaseMod;

[HarmonyPatch(typeof(LocationManager))]
internal static class LocationManagerAwakePatch
{
    [HarmonyPatch("Awake")]
    [HarmonyPostfix]
    private static void Awake_Postfix(LocationManager __instance)
        => ModInterface.Events.NotifyLocationManagerReady(__instance);
}

[Expansion(typeof(UiCellphoneTrashZone))]
public partial class ExpandedUiCellphoneTrashZone
{
    [HarmonyPatch(typeof(UiCellphoneTrashZone))]
    private static class Patch
    {
        [HarmonyPatch("OnDrop")]
        [HarmonyPrefix]
        private static void OnDrop_Prefix(
            UiCellphoneTrashZone __instance,
            Draggable draggable,
            out ItemDefinition __state)
        {
            __state = null;
            if (draggable == null || draggable.itemDefinition == null) return;

            var expansion = Get(__instance);
            var error = expansion.GetErrorMessage(draggable);
            if (string.IsNullOrEmpty(error))
            {
                __state = draggable.itemDefinition;
            }
        }

        [HarmonyPatch("OnDrop")]
        [HarmonyPostfix]
        private static void OnDrop_Postfix(UiCellphoneTrashZone __instance, ItemDefinition __state)
        {
            if (__state != null)
            {
                ModInterface.Events.NotifyItemTrashed(__instance, __state);
            }
        }

        [HarmonyPatch("OnDestroy")]
        [HarmonyPostfix]
        private static void OnDestroy_Postfix(UiCellphoneTrashZone __instance)
            => Destroy(__instance);
    }
}
