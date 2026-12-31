using Hp2BaseMod.GameDataInfo;
using UnityEngine;

namespace Hp2BaseMod.Utility;

/// <summary>
/// Resolves girl hairstyles and outfits for arbitrary girls and locations without requiring a <see cref="GirlPairDefinition"/>,
/// following HuniePop 2's wardrobe-versus-location rules.
/// </summary>
public static class GirlStyleUtility
{
    /// <summary>
    /// Resolves the <see cref="GirlStyleInfo"/> configured for <paramref name="girlDef"/> at <paramref name="locationDef"/>
    /// (checking girl-specific location outfit overrides first, then the location's default style).
    /// </summary>
    public static GirlStyleInfo ResolveLocationStyleInfo(GirlDefinition girlDef, LocationDefinition locationDef)
    {
        if (girlDef == null || locationDef == null) return null;

        if (ModInterface.Data != null && ModInterface.Data.TryGetDataId(GameDataType.Location, locationDef.id, out var locationId))
        {
            var body = girlDef.GetExpansion()?.GetCurrentBody();
            if (body != null && body.LocationIdToOutfitId != null && body.LocationIdToOutfitId.TryGetValue(locationId, out var style))
            {
                return style;
            }
        }

        var defaultStyle = locationDef.GetExpansion()?.DefaultStyle;
        return defaultStyle.HasValue ? new GirlStyleInfo(defaultStyle.Value) : null;
    }

    /// <summary>
    /// Resolves hairstyle and outfit indices for <paramref name="girlDef"/> at <paramref name="locationDef"/>,
    /// respecting <see cref="PlayerFileGirl.stylesOnDates"/> and boss-location wardrobe overrides.
    /// </summary>
    public static void ResolveLocationStyleIndices(
        GirlDefinition girlDef,
        LocationDefinition locationDef,
        out int hairstyleIndex,
        out int outfitIndex,
        bool isBossLocation = false)
    {
        var pfg = girlDef != null ? Game.Persistence?.playerFile?.GetPlayerFileGirl(girlDef) : null;
        ResolveLocationStyleIndices(girlDef, locationDef, pfg, out hairstyleIndex, out outfitIndex, isBossLocation);
    }

    /// <summary>
    /// Resolves hairstyle and outfit indices for <paramref name="girlDef"/> at <paramref name="locationDef"/>
    /// using an explicit <see cref="PlayerFileGirl"/> save entry.
    /// </summary>
    public static void ResolveLocationStyleIndices(
        GirlDefinition girlDef,
        LocationDefinition locationDef,
        PlayerFileGirl playerFileGirl,
        out int hairstyleIndex,
        out int outfitIndex,
        bool isBossLocation = false)
    {
        hairstyleIndex = -1;
        outfitIndex = -1;
        if (girlDef == null) return;

        var wearSaveStyleOnDates = playerFileGirl != null && playerFileGirl.stylesOnDates;
        var expansion = girlDef.GetExpansion();

        if (!wearSaveStyleOnDates && locationDef != null && locationDef.locationType == LocationType.DATE && !isBossLocation)
        {
            var locStyle = ResolveLocationStyleInfo(girlDef, locationDef);
            if (locStyle != null && expansion != null)
            {
                if (locStyle.HairstyleId.HasValue && expansion.HairstyleLookup != null)
                {
                    expansion.HairstyleLookup.TryGetIndex(locStyle.HairstyleId.Value, out hairstyleIndex);
                }

                if (locStyle.OutfitId.HasValue && expansion.OutfitLookup != null)
                {
                    expansion.OutfitLookup.TryGetIndex(locStyle.OutfitId.Value, out outfitIndex);
                }

                return;
            }
        }

        if (playerFileGirl != null)
        {
            hairstyleIndex = girlDef.hairstyles.Count > 0 ? Mathf.Clamp(playerFileGirl.hairstyleIndex, 0, girlDef.hairstyles.Count - 1) : -1;
            outfitIndex = girlDef.outfits.Count > 0 ? Mathf.Clamp(playerFileGirl.outfitIndex, 0, girlDef.outfits.Count - 1) : -1;
        }
    }

    /// <summary>
    /// Loads <paramref name="girlDef"/> onto <paramref name="doll"/> using resolved location or wardrobe style indices.
    /// Unloads <paramref name="doll"/> when <paramref name="girlDef"/> is <see langword="null"/>.
    /// </summary>
    public static void LoadDollWithLocationStyle(
        UiDoll doll,
        GirlDefinition girlDef,
        LocationDefinition locationDef,
        bool isBossLocation = false)
    {
        if (doll == null) return;

        if (girlDef == null)
        {
            doll.UnloadGirl();
            return;
        }

        ResolveLocationStyleIndices(girlDef, locationDef, out var hairIdx, out var outfitIdx, isBossLocation);
        doll.LoadGirl(girlDef, girlDef.defaultExpressionIndex, hairIdx, outfitIdx, null);
    }
}
