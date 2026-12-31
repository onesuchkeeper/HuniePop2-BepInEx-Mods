using System;
using System.Collections.Generic;
using System.Reflection;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.ModGameData;
using Hp2BaseMod.Ui;
using Hp2BaseMod.Utility;
using UnityEngine;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class Phase2UtilitiesTests
{
    private static readonly FieldInfo F_CACHED_PTR =
        typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic);

    private static int _nextUnityPtr = 5000;

    private static T CreateUnityDef<T>() where T : UnityEngine.Object
    {
        var obj = TestFixtures.CreateUninitialized<T>();
        F_CACHED_PTR.SetValue(obj, new IntPtr(_nextUnityPtr++));
        return obj;
    }

    [Fact]
    public void UiTooltipUtility_ResolveInwardDirectionForScreenX_FlipsNearEdges()
    {
        // At 1920px wide, margin is 300px
        Assert.Equal(CardinalDirection.EAST, UiTooltipUtility.ResolveInwardDirectionForScreenX(100f, 1920f, CardinalDirection.NORTH));
        Assert.Equal(CardinalDirection.WEST, UiTooltipUtility.ResolveInwardDirectionForScreenX(1800f, 1920f, CardinalDirection.NORTH));
        Assert.Equal(CardinalDirection.SOUTH, UiTooltipUtility.ResolveInwardDirectionForScreenX(960f, 1920f, CardinalDirection.SOUTH));

        // Scales margin proportionally at 1280px (margin = 200px)
        Assert.Equal(CardinalDirection.EAST, UiTooltipUtility.ResolveInwardDirectionForScreenX(150f, 1280f, CardinalDirection.NORTH));
        Assert.Equal(CardinalDirection.NORTH, UiTooltipUtility.ResolveInwardDirectionForScreenX(250f, 1280f, CardinalDirection.NORTH));

        // Guard against non-positive screen width
        Assert.Equal(CardinalDirection.NORTH, UiTooltipUtility.ResolveInwardDirectionForScreenX(50f, 0f, CardinalDirection.NORTH));
    }

    [Fact]
    public void UiTooltipUtility_FormatSuperTextTooltip_ConvertsColorTags()
    {
        Assert.Null(UiTooltipUtility.FormatSuperTextTooltip(null));
        Assert.Equal(string.Empty, UiTooltipUtility.FormatSuperTextTooltip(string.Empty));
        Assert.Equal("<c=#FF0000>Alert</c>", UiTooltipUtility.FormatSuperTextTooltip("<color=#FF0000>Alert</color>"));
    }

    [Fact]
    public void AssetProvider_TryFindLoadedAsset_HandlesEmptyAndPreCachedAssets()
    {
        var assets = new AssetProvider();
        Assert.Null(assets.TryFindLoadedAsset<Sprite>(null));
        Assert.Null(assets.TryFindLoadedAsset<Sprite>(string.Empty));

        // Verify runtime lookup cache returns cached entries without invoking Unity ECall
        var cacheField = typeof(AssetProvider).GetField("_runtimeLookupCache", BindingFlags.Instance | BindingFlags.NonPublic);
        var cache = (Dictionary<Type, Dictionary<string, UnityEngine.Object>>)cacheField.GetValue(assets);
        var fakeSprite = CreateUnityDef<Sprite>();
        cache[typeof(Sprite)] = new Dictionary<string, UnityEngine.Object> { ["cached_icon"] = fakeSprite };

        Assert.Same(fakeSprite, assets.TryFindLoadedAsset<Sprite>("cached_icon"));
    }

    [Fact]
    public void UiAudioUtility_DoesNotThrowWithoutActiveGameSession()
    {
        ModInterface.ResetForTesting();

        UiAudioUtility.PlayButtonPress();
        UiAudioUtility.PlayPhoneTab();
        UiAudioUtility.PlayPhoneOpen();
        UiAudioUtility.PlayPhoneClose();
        UiAudioUtility.PlayPurchase();
        UiAudioUtility.PlayReject();
        UiAudioUtility.PlayBlocked();
        UiAudioUtility.PlayLocationSelect();
        UiAudioUtility.PlayBubbleOver();
        UiAudioUtility.PlayBubbleSelect();
        UiAudioUtility.PlayFlourish();
        UiAudioUtility.PlayBaggageUnlock();
    }

    [Fact]
    public void GirlStyleUtility_ResolveLocationStyleInfoAndIndices_FollowsPrecedence()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 1);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 10);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 11);

        var girlDef = CreateUnityDef<GirlDefinition>();
        girlDef.id = 1;
        girlDef.hairstyles = new List<GirlHairstyleSubDefinition> { new(), new(), new() };
        girlDef.outfits = new List<GirlOutfitSubDefinition> { new(), new(), new() };

        var locWithOverride = CreateUnityDef<LocationDefinition>();
        locWithOverride.id = 10;
        locWithOverride.locationType = LocationType.DATE;

        var locDefaultOnly = CreateUnityDef<LocationDefinition>();
        locDefaultOnly.id = 11;
        locDefaultOnly.locationType = LocationType.DATE;

        var defaultStyleId = new RelativeId(-1, 1);
        var overrideOutfitId = new RelativeId(-1, 2);
        var overrideHairId = new RelativeId(-1, 2);

        ExpandedLocationDefinition.Get(locWithOverride).DefaultStyle = defaultStyleId;
        ExpandedLocationDefinition.Get(locDefaultOnly).DefaultStyle = defaultStyleId;

        var girlExp = ExpandedGirlDefinition.Get(girlDef);
        var bodyId = new RelativeId(-1, 0);
        var body = new GirlBodySubDefinition
        {
            LocationIdToOutfitId = new Dictionary<RelativeId, GirlStyleInfo>
            {
                [new RelativeId(-1, 10)] = new GirlStyleInfo(overrideOutfitId, overrideHairId)
            }
        };
        girlExp.Bodies[bodyId] = body;
        girlExp.HairstyleLookup.GetIndex(defaultStyleId);
        girlExp.HairstyleLookup.GetIndex(overrideHairId);
        girlExp.OutfitLookup.GetIndex(defaultStyleId);
        girlExp.OutfitLookup.GetIndex(overrideOutfitId);

        var saveFile = ModInterface.Save.GetCurrentFile();
        saveFile.GetGirl(new RelativeId(-1, 1)).BodyId = bodyId;

        var overrideResult = GirlStyleUtility.ResolveLocationStyleInfo(girlDef, locWithOverride);
        Assert.NotNull(overrideResult);
        Assert.Equal(overrideOutfitId, overrideResult.OutfitId);
        Assert.Equal(overrideHairId, overrideResult.HairstyleId);

        var defaultResult = GirlStyleUtility.ResolveLocationStyleInfo(girlDef, locDefaultOnly);
        Assert.NotNull(defaultResult);
        Assert.Equal(defaultStyleId, defaultResult.OutfitId);
        Assert.Equal(defaultStyleId, defaultResult.HairstyleId);

        var pfgWardrobeOff = TestFixtures.CreateUninitialized<PlayerFileGirl>();
        pfgWardrobeOff.stylesOnDates = false;
        pfgWardrobeOff.hairstyleIndex = 0;
        pfgWardrobeOff.outfitIndex = 2;

        GirlStyleUtility.ResolveLocationStyleIndices(girlDef, locWithOverride, pfgWardrobeOff, out var hairIdx, out var outfitIdx);
        Assert.Equal(girlExp.HairstyleLookup[overrideHairId], hairIdx);
        Assert.Equal(girlExp.OutfitLookup[overrideOutfitId], outfitIdx);

        // Boss location falls back to saved wardrobe indices
        GirlStyleUtility.ResolveLocationStyleIndices(girlDef, locWithOverride, pfgWardrobeOff, out var bossHairIdx, out var bossOutfitIdx, isBossLocation: true);
        Assert.Equal(0, bossHairIdx);
        Assert.Equal(2, bossOutfitIdx);

        // stylesOnDates = true overrides location date style with saved wardrobe indices
        var pfgWardrobeOn = TestFixtures.CreateUninitialized<PlayerFileGirl>();
        pfgWardrobeOn.stylesOnDates = true;
        pfgWardrobeOn.hairstyleIndex = 2;
        pfgWardrobeOn.outfitIndex = 0;

        GirlStyleUtility.ResolveLocationStyleIndices(girlDef, locWithOverride, pfgWardrobeOn, out var wearHairIdx, out var wearOutfitIdx);
        Assert.Equal(2, wearHairIdx);
        Assert.Equal(0, wearOutfitIdx);
    }
}
