using Hp2BaseMod;

namespace DataLoader.CustomDate;

/// <summary>
/// Registers DataLoader's "Custom Date" option in the Hub root dialog menu via Hp2BaseMod's Hub option API.
/// </summary>
internal static class HubCustomDateOptionHandler
{
    public static void OnPopulateHubOptions(PopulateHubOptionsArgs args)
    {
        if (args == null || Plugin.IsDeveloperUiHidden) return;

        args.AddOption(
            label: "Custom Date",
            onSelected: ctx => CustomDateOverlay.Open(Game.Session?.gameCanvas, ctx),
            order: 10,
            hideHubStageOnOpen: true);
    }
}
