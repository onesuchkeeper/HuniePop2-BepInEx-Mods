namespace SingleDate;

/// <summary>Fixes the location bar's label for single pairs.</summary>
internal static class UiBackgroundBarHandler
{
    /// <summary>The bar shows the time of day and both girls' names, for single pairs it shows only the real girl's name.</summary>
    public static bool Refresh(UiBackgroundBar __instance, LocationDefinition locationDef, int daytimeElapsed, GirlPairDefinition girlPairDef = null, bool sidesFlipped = false)
    {
        if (!State.IsSingle(girlPairDef))
        {
            return false;
        }

        __instance.locationLabel.text = $"- {locationDef.locationName.ToUpper()} -";
        __instance.daytimeLabel.text = $"{((ClockDaytimeType)(daytimeElapsed % 4)).ToString().ToUpper()} | {girlPairDef.girlDefinitionTwo.girlName}";
        return true;
    }
}
