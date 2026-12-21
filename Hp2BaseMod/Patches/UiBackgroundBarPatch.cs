using HarmonyLib;

namespace Hp2BaseMod;

/// <summary>The location bar says "NON-STOP DATE" for a date without a pair, which is a puzzle state.</summary>
[HarmonyPatch(typeof(UiBackgroundBar))]
internal static class UiBackgroundBarStatePatch
{
    private static void NotifyRefreshed(UiBackgroundBar instance, LocationDefinition locationDef, int daytimeElapsed, GirlPairDefinition girlPairDef, bool sidesFlipped)
    {
        var args = new BackgroundBarRefreshArgs(instance, locationDef, daytimeElapsed, girlPairDef, sidesFlipped);
        ModInterface.Ui.BackgroundBar.GetOrClaimSession(instance, h => h.Claim(args))?.Refresh(args);
    }

    [HarmonyPatch(nameof(UiBackgroundBar.Refresh))]
    [HarmonyPrefix]
    private static bool Refresh(UiBackgroundBar __instance, LocationDefinition locationDef, int daytimeElapsed, GirlPairDefinition girlPairDef, bool sidesFlipped)
    {
        if (girlPairDef?.GetExpansion()?.UiProvider is { } uiProvider
            && uiProvider.RefreshBackgroundBar(__instance, locationDef, daytimeElapsed, girlPairDef, sidesFlipped))
        {
            NotifyRefreshed(__instance, locationDef, daytimeElapsed, girlPairDef, sidesFlipped);
            return false;
        }

        var locationText = "- " + locationDef.locationName.ToUpper() + " -";
        var daytimeText = ((ClockDaytimeType)(daytimeElapsed % 4)).ToString().ToUpper();
        var hasSpecialLabel = false;

        if (locationDef.specialLabels.Count > 0)
        {
            for (var i = 0; i < locationDef.specialLabels.Count; i++)
            {
                var label = locationDef.specialLabels[i];

                if (StringUtils.IsEmpty(label.flagName)
                    || (!label.inverse && Game.Persistence.playerFile.GetFlagValue(label.flagName) >= 0)
                    || (label.inverse && Game.Persistence.playerFile.GetFlagValue(label.flagName) < 0))
                {
                    daytimeText = label.labelText;
                    hasSpecialLabel = true;
                    break;
                }
            }
        }

        if (!hasSpecialLabel)
        {
            if (IsNonstopBanner(ModInterface.GameState.CurrentState, girlPairDef != null))
            {
                daytimeText = "NON-STOP DATE";
            }
            else if (girlPairDef != null && !girlPairDef.specialPair)
            {
                var girls = girlPairDef.GetExpansion().GetGirls(sidesFlipped);
                var names = "";
                var allMet = girls.Count > 0;
                for (var i = 0; i < girls.Count; i++)
                {
                    var g = girls[i];
                    if (g == null || (!g.specialCharacter && !(Game.Persistence.playerFile.GetPlayerFileGirl(g)?.playerMet ?? false)))
                    {
                        allMet = false;
                        break;
                    }

                    if (i > 0) names += " & ";
                    names += g.girlName.ToUpper();
                }

                if (allMet && names.Length > 0)
                {
                    daytimeText += "  |  " + names;
                }
            }
        }

        __instance.locationLabel.text = locationText;
        __instance.daytimeLabel.text = daytimeText;
        NotifyRefreshed(__instance, locationDef, daytimeElapsed, girlPairDef, sidesFlipped);
        return false;
    }

    internal static bool IsNonstopBanner(IGameState currentState, bool hasGirlPair)
    {
        if (hasGirlPair) return false;

        // DepartStart refreshes nextBg.bar for the destination before Arrive_Prefix
        // consumes _pendingState, so check the queued destination payload first.
        if (currentState is GameStateLocation locState && locState.PendingState is { } pending)
        {
            return pending is GameStatePuzzle.Payload puzzlePayload
                && puzzlePayload.InitialPuzzleStateId == PuzzleStateId.Nonstop;
        }

        return currentState is IPuzzleState puzzleState
            && puzzleState.ConditionDateType == PuzzleStatusType.NONSTOP;
    }
}