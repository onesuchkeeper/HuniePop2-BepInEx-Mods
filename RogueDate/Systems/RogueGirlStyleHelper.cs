using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace RogueDate.Systems;

/// <summary>
/// Resolves girl hairstyles and outfits using <see cref="GirlStyleUtility"/>,
/// adding Rogue Date boss-location detection and optional <c>RepeatThreesome</c> nude outfit support.
/// </summary>
internal static class RogueGirlStyleHelper
{
    public static void LoadDollWithLocationStyle(UiDoll doll, GirlDefinition girlDef, LocationDefinition locationDef)
        => GirlStyleUtility.LoadDollWithLocationStyle(doll, girlDef, locationDef, IsBossLocation(locationDef));

    public static void ResolveStyleIndices(GirlDefinition girlDef, LocationDefinition locationDef, out int hairstyleIndex, out int outfitIndex)
        => GirlStyleUtility.ResolveLocationStyleIndices(girlDef, locationDef, out hairstyleIndex, out outfitIndex, IsBossLocation(locationDef));

    public static void ApplyToCharacterSetup(PuzzleCharacterSetup setup, GirlDefinition girlDef, LocationDefinition locationDef)
    {
        if (setup == null || girlDef == null) return;

        setup.StyleMode = IsBossLocation(locationDef)
            ? PuzzleStyleMode.FileWardrobe
            : PuzzleStyleMode.Auto;
    }

    public static bool TryApplyBonusRoundNudeOutfit(UiDoll doll, GirlDefinition girlDef)
    {
        if (doll == null || girlDef == null || ModInterface.Data == null || ModInterface.GameData == null)
        {
            return false;
        }

        if (!ModInterface.TryGetSourceId("OSK.BepInEx.RepeatThreesome", out var repeatId))
        {
            return false;
        }

        var nudeCodeId = new RelativeId(repeatId, 1);
        if (!ModInterface.GameData.IsCodeUnlocked(nudeCodeId))
        {
            return false;
        }

        var expansion = girlDef.GetExpansion();
        var nudeOutfitId = new RelativeId(repeatId, 0);
        if (expansion?.OutfitLookup != null && expansion.OutfitLookup.TryGetIndex(nudeOutfitId, out var nudeOutfitIdx))
        {
            doll.ChangeOutfit(nudeOutfitIdx);
            return true;
        }

        return false;
    }

    private static bool IsBossLocation(LocationDefinition locationDef)
    {
        if (locationDef == null) return false;
        if (locationDef == Game.Session?.Puzzle?.bossLocationDefinition) return true;
        var id = locationDef.ModId();
        return id == LocationId.VolcanoTop || id == LocationId.OuterSpace;
    }
}
