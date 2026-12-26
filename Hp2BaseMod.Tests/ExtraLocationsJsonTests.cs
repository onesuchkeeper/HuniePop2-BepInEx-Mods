using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Hp2BaseMod.JsonData.Locations;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Serialization;
using UnityEngine;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class ExtraLocationsJsonTests
{
    private sealed class ExtraLocationsResolver : ISourceIdResolver
    {
        public string GetSourceGuid(int sourceId) => sourceId switch
        {
            -1 => "HP2",
            12 => "OSK.BepInEx.ExtraLocations",
            _ => sourceId.ToString()
        };

        public int GetSourceId(string sourceGuid) => sourceGuid switch
        {
            "HP2" => -1,
            "OSK.BepInEx.ExtraLocations" => 12,
            _ => 0
        };
    }

    private static string FindExtraLocationsDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "ExtraLocations", "Locations");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        return null;
    }

    private static AssetProvider CreateTestAssetProvider()
    {
        var provider = TestFixtures.CreateUninitialized<AssetProvider>();
        typeof(AssetProvider).GetField("_assets", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(provider, new Dictionary<Type, Dictionary<string, UnityEngine.Object>>());
        typeof(AssetProvider).GetField("_internalAssetRequests", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(provider, new Dictionary<Type, HashSet<string>>());
        return provider;
    }

    [Fact]
    public void ExtraLocationsJsonFiles_DeserializeAndMapAllLocations()
    {
        var dir = FindExtraLocationsDir();
        Assert.NotNull(dir);

        var files = Directory.GetFiles(dir, "*.json");
        Assert.Equal(8, files.Length);

        var resolver = new ExtraLocationsResolver();
        var byLocalId = new Dictionary<int, LocationJson>();

        foreach (var file in files)
        {
            var doc = DataSerializer.DeserializeDocument<LocationJson>(File.ReadAllText(file), resolver);
            Assert.NotNull(doc?.Data);
            Assert.Contains("HP2", doc.Sources.Values);
            Assert.Contains("OSK.BepInEx.ExtraLocations", doc.Sources.Values);
            Assert.Equal(12, doc.Data.Id.SourceId);
            byLocalId[doc.Data.Id.LocalId] = doc.Data;
        }

        Assert.Equal(8, byLocalId.Count);
        Assert.Equal("Hidden Waterfall", byLocalId[0].LocationName);
        Assert.Equal(StyleId.Water, byLocalId[0].DefaultStyle);
        Assert.Equal(4, byLocalId[0].Backgrounds.Count);
        Assert.NotNull(byLocalId[0].FinderLocationIcon);
        Assert.Equal("../images/hiddenWaterfall_Icon.png", byLocalId[0].FinderLocationIcon.CachePath);
        Assert.Equal("item_unique_hot_stones", byLocalId[0].FinderLocationIcon.Path);
        Assert.Equal("bgm_secret_grotto", byLocalId[0].BgMusic.AudioClip.Fallback.Path);

        Assert.Equal("Volcano", byLocalId[1].LocationName);
        Assert.Equal("bgm_volcano_top", byLocalId[1].BgMusic.AudioClip.Fallback.Path);

        Assert.Equal("Hotel Room", byLocalId[2].LocationName);
        Assert.Equal("bgm_hotel_room", byLocalId[2].BgMusic.AudioClip.Fallback.Path);

        Assert.Equal("Space", byLocalId[3].LocationName);
        Assert.Equal("Airplane Bathroom", byLocalId[4].LocationName);
        Assert.Equal("Airplane Cabin", byLocalId[5].LocationName);
        Assert.Equal("Poolside", byLocalId[6].LocationName);
        Assert.Equal("Your Apartment", byLocalId[7].LocationName);
    }

    [Fact]
    public void ExtraLocationsJsonFiles_LoadFromDirectory_WithPathResolver_AppliesFallbackAudio()
    {
        ModInterface.ResetForTesting();
        var sourceId = ModInterface.GetSourceId("OSK.BepInEx.ExtraLocations");
        var dir = FindExtraLocationsDir();
        Assert.NotNull(dir);

        var pathResolver = new PathTokenResolver()
            .WithRoot("dac", () => null)
            .WithRoot("ost", () => null);

        LocationJson.LoadFromDirectory(dir, pathResolver);
        Assert.Null(ModPathUtility.CurrentJsonDirectory);
        Assert.Null(ModPathUtility.CurrentPathResolver);

        var mods = ModInterface.DataMod.LocationDataMods.ToList();
        Assert.Equal(8, mods.Count);

        var assetProvider = CreateTestAssetProvider();
        foreach (var mod in mods)
        {
            mod.RequestInternals(assetProvider);
        }

        var requestedAudio = (Dictionary<Type, HashSet<string>>)typeof(AssetProvider)
            .GetField("_internalAssetRequests", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(assetProvider);
        Assert.Contains("bgm_volcano_top", requestedAudio[typeof(AudioClip)]);
        Assert.Contains("bgm_hotel_room", requestedAudio[typeof(AudioClip)]);
        Assert.Contains("bgm_secret_grotto", requestedAudio[typeof(AudioClip)]);
        Assert.Contains("bgm_outer_space_bonus", requestedAudio[typeof(AudioClip)]);

        var volcanoClip = TestFixtures.CreateUninitialized<AudioClip>();
        assetProvider.AddAsset(typeof(AudioClip), "bgm_volcano_top", volcanoClip);
        typeof(AssetProvider).GetField("_internalsScraped", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(assetProvider, true);

        var volcanoMod = mods.Single(m => m.Id == new RelativeId(sourceId, 1));
        var volcanoDef = TestFixtures.CreateUninitialized<LocationDefinition>();
        volcanoDef.id = ModInterface.Data.GetRuntimeDataId(GameDataType.Location, volcanoMod.Id);
        volcanoMod.SetData(volcanoDef, null, assetProvider);

        Assert.Equal("Volcano", volcanoDef.locationName);
        Assert.Same(volcanoClip, volcanoDef.bgMusic.clip);
        Assert.Equal(0.8f, volcanoDef.bgMusic.volume);
    }
}
