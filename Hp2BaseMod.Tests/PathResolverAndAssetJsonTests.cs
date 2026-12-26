using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Locations;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Serialization;
using Hp2BaseMod.Utility;
using UnityEngine;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class PathResolverAndAssetJsonTests
{
    private sealed class DictResolver : ISourceIdResolver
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

    private sealed class StubPathResolver : IPathResolver
    {
        private readonly string _prefix;
        private readonly string _target;

        public StubPathResolver(string prefix, string target)
        {
            _prefix = prefix;
            _target = target;
        }

        public bool TryResolvePath(string path, out string resolvedPath)
        {
            if (path != null && path.StartsWith(_prefix, StringComparison.Ordinal))
            {
                resolvedPath = _target;
                return true;
            }
            resolvedPath = null;
            return false;
        }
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

    private static void MarkScraped(AssetProvider provider)
    {
        typeof(AssetProvider).GetField("_internalsScraped", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(provider, true);
    }

    private static HashSet<string> GetRequestedInternals(AssetProvider provider, Type assetType)
    {
        var dict = (Dictionary<Type, HashSet<string>>)typeof(AssetProvider)
            .GetField("_internalAssetRequests", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(provider);
        return dict != null && dict.TryGetValue(assetType, out var set) ? set : new HashSet<string>();
    }

    [Fact]
    public void PathTokenResolver_ResolvesTokensCaseInsensitivelyAndHandlesMissingRoots()
    {
        var dynamicRoot = Path.Combine(Path.GetTempPath(), "hp2_ost_root");
        var resolver = new PathTokenResolver()
            .WithRoot("ost", () => dynamicRoot)
            .WithRoot("dac", Path.Combine(Path.GetTempPath(), "hp2_dac_root"))
            .WithRoot("empty", () => null);

        Assert.True(resolver.TryResolvePath("${OST}/31 Track.wav", out var ostTrack));
        Assert.Equal(Path.GetFullPath(Path.Combine(dynamicRoot, "31 Track.wav")), ostTrack);

        Assert.True(resolver.TryResolvePath("${dac}\\Misc\\Waterfall\\Morning.jpg", out var dacImg));
        Assert.Equal(Path.GetFullPath(Path.Combine(Path.GetTempPath(), "hp2_dac_root", "Misc", "Waterfall", "Morning.jpg")), dacImg);

        Assert.True(resolver.TryResolvePath("${dac}", out var dacRoot));
        Assert.Equal(Path.GetFullPath(Path.Combine(Path.GetTempPath(), "hp2_dac_root")), dacRoot);

        // Dynamic provider returning null still claims the token and resolves to null
        dynamicRoot = "   ";
        Assert.True(resolver.TryResolvePath("${ost}/31 Track.wav", out var clearedOst));
        Assert.Null(clearedOst);

        Assert.True(resolver.TryResolvePath("${empty}/foo.png", out var emptyResolved));
        Assert.Null(emptyResolved);

        // Plain relative paths are not claimed by PathTokenResolver
        Assert.False(resolver.TryResolvePath("../images/icon.png", out _));
        Assert.False(resolver.TryResolvePath("${unknown}/file.wav", out _));
    }

    [Fact]
    public void ModPathUtility_ResolvePath_RespectsScopedAndGlobalResolvers()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "ModDir", "Locations");
        var scoped = new PathTokenResolver().WithRoot("ost", Path.Combine(Path.GetTempPath(), "ScopedOst"));
        var global = new StubPathResolver("custom://", Path.Combine(Path.GetTempPath(), "GlobalTarget.png"));

        ModPathUtility.RegisterPathResolver(global);
        try
        {
            Assert.Equal(
                Path.GetFullPath(Path.Combine(Path.GetTempPath(), "ScopedOst", "song.wav")),
                ModPathUtility.ResolvePath(baseDir, "${ost}/song.wav", scoped));

            Assert.Equal(
                Path.GetFullPath(Path.Combine(Path.GetTempPath(), "GlobalTarget.png")),
                ModPathUtility.ResolvePath(baseDir, "custom://icon", scoped));

            // Unrecognized ${token} returns null instead of combining with baseDir
            Assert.Null(ModPathUtility.ResolvePath(baseDir, "${missing}/file.png", scoped));

            // Standard relative path resolves against baseDir
            Assert.Equal(
                Path.GetFullPath(Path.Combine(Path.GetTempPath(), "ModDir", "images", "bg.png")),
                ModPathUtility.ResolvePath(baseDir, "../images/bg.png", scoped));
        }
        finally
        {
            ModPathUtility.UnregisterPathResolver(global);
        }
    }

    [Fact]
    public void AudioClipJson_WithFallbackAndPathResolver_RequestsInternalFallbackAndResolvesWhenExternalMissing()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "hp2_audio_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var resolver = new PathTokenResolver().WithRoot("ost", () => null);
            var jsonModel = new AudioClipJson
            {
                Path = "${ost}/31 Double Date Party Mix (Bonus).wav",
                IsExternal = true,
                Fallback = new AudioClipJson
                {
                    Path = "bgm_volcano_top",
                    IsExternal = false
                }
            };

            var serialized = DataSerializer.Serialize(jsonModel, new DictResolver());
            var rt = DataSerializer.Deserialize<AudioClipJson>(serialized, new DictResolver());
            Assert.NotNull(rt.Fallback);
            Assert.Equal("bgm_volcano_top", rt.Fallback.Path);
            Assert.False(rt.Fallback.IsExternal);

            var info = rt.ToInfo(resolver, tempDir);
            var assetProvider = CreateTestAssetProvider();
            info.RequestInternals(assetProvider);

            var requestedAudio = GetRequestedInternals(assetProvider, typeof(AudioClip));
            Assert.Contains("bgm_volcano_top", requestedAudio);

            var stubClip = TestFixtures.CreateUninitialized<AudioClip>();
            assetProvider.AddAsset(typeof(AudioClip), "bgm_volcano_top", stubClip);
            MarkScraped(assetProvider);

            AudioClip resolved = null;
            info.SetData(ref resolved, null, assetProvider, InsertStyle.replace);
            Assert.Same(stubClip, resolved);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void SpriteJson_And_TextureRenderStepJson_RoundTripAndFallback()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "hp2_sprite_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var spriteJson = new SpriteJson
            {
                Path = "${dac}/Misc/Cut Locations/Waterfall/Morning.jpg",
                IsExternal = true,
                CachePath = "../images/hiddenWaterfall_Morning.png",
                FilterMode = FilterMode.Bilinear,
                ReadOnly = true,
                RenderSteps = new List<TextureRenderStepJson>
                {
                    new() { Type = TextureRenderStepTypes.Scale, TargetSize = new Vector2Json { X = 2008f, Y = 1130f } },
                    new() { Type = TextureRenderStepTypes.CellphoneOutline, BlueRadius = 4f, BlackRadius = 0f, OutlineAlpha = 1f },
                    new() { Type = TextureRenderStepTypes.Pad, AllSides = 4, Color = new ColorJson { R = 1f, G = 1f, B = 1f, A = 0f } },
                    new() { Type = TextureRenderStepTypes.Transform, FlipX = true }
                },
                Fallback = new SpriteJson
                {
                    Path = "loc_bg_default",
                    IsExternal = false
                }
            };

            var serialized = DataSerializer.Serialize(spriteJson, new DictResolver());
            var rt = DataSerializer.Deserialize<SpriteJson>(serialized, new DictResolver());

            Assert.Equal("../images/hiddenWaterfall_Morning.png", rt.CachePath);
            Assert.Equal(FilterMode.Bilinear, rt.FilterMode);
            Assert.True(rt.ReadOnly);
            Assert.Equal(4, rt.RenderSteps.Count);
            Assert.Equal(2008f, rt.RenderSteps[0].TargetSize.X);
            Assert.IsType<TextureRsCellphoneOutline>(rt.RenderSteps[1].ToRenderStep());
            Assert.IsType<TextureRsPad>(rt.RenderSteps[2].ToRenderStep());
            Assert.IsType<TextureRsTransform>(rt.RenderSteps[3].ToRenderStep());
            Assert.NotNull(rt.Fallback);

            var resolver = new PathTokenResolver().WithRoot("dac", () => null);
            var info = rt.ToInfo(resolver, tempDir);
            var assetProvider = CreateTestAssetProvider();
            info.RequestInternals(assetProvider);

            Assert.Contains("loc_bg_default", GetRequestedInternals(assetProvider, typeof(Sprite)));

            var stubSprite = TestFixtures.CreateUninitialized<Sprite>();
            assetProvider.AddAsset(typeof(Sprite), "loc_bg_default", stubSprite);
            MarkScraped(assetProvider);

            Sprite resolved = null;
            info.SetData(ref resolved, null, assetProvider, InsertStyle.replace);
            Assert.Same(stubSprite, resolved);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void SpriteJson_CachedInternalSprite_RequestsInternalAssetBeforeCacheExists()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "hp2_icon_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var iconJson = new SpriteJson
            {
                Path = "item_unique_hot_stones",
                IsExternal = false,
                CachePath = "../images/hiddenWaterfall_Icon.png",
                ReadOnly = true,
                RenderSteps = new List<TextureRenderStepJson>
                {
                    new() { Type = TextureRenderStepTypes.CellphoneOutline, BlueRadius = 4f, BlackRadius = 0f, OutlineAlpha = 1f }
                }
            };

            var info = iconJson.ToInfo(null, tempDir);
            var assetProvider = CreateTestAssetProvider();
            info.RequestInternals(assetProvider);

            Assert.Contains("item_unique_hot_stones", GetRequestedInternals(assetProvider, typeof(Sprite)));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void LocationJson_LoadFromFile_CapturesPathResolverForDeferredSetData()
    {
        ModInterface.ResetForTesting();
        var tempDir = Path.Combine(Path.GetTempPath(), "hp2_loc_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var loc = new LocationJson
            {
                Id = new RelativeId(12, 1),
                LocationName = "Volcano",
                DefaultStyle = StyleId.Activity,
                AllowNonStop = true,
                AllowNormal = true,
                AllowSim = false,
                PostBoss = true,
                DateTimes = new List<ClockDaytimeType> { ClockDaytimeType.NIGHT },
                BgMusic = new AudioKlipJson
                {
                    Volume = 0.8f,
                    AudioClip = new AudioClipJson
                    {
                        Path = "${ost}/31 Double Date Party Mix (Bonus).wav",
                        IsExternal = true,
                        Fallback = new AudioClipJson
                        {
                            Path = "bgm_volcano_top",
                            IsExternal = false
                        }
                    }
                }
            };

            var filePath = Path.Combine(tempDir, "Volcano.json");
            File.WriteAllText(filePath, DataSerializer.Serialize(loc, new DictResolver()));

            var resolver = new PathTokenResolver().WithRoot("ost", () => null);
            Assert.True(LocationJson.LoadFromFile(filePath, resolver));
            Assert.Null(ModPathUtility.CurrentJsonDirectory);
            Assert.Null(ModPathUtility.CurrentPathResolver);

            var locMod = Assert.Single(ModInterface.DataMod.LocationDataMods);
            var assetProvider = CreateTestAssetProvider();
            locMod.RequestInternals(assetProvider);
            Assert.Contains("bgm_volcano_top", GetRequestedInternals(assetProvider, typeof(AudioClip)));

            var stubClip = TestFixtures.CreateUninitialized<AudioClip>();
            assetProvider.AddAsset(typeof(AudioClip), "bgm_volcano_top", stubClip);
            MarkScraped(assetProvider);

            var def = TestFixtures.CreateUninitialized<LocationDefinition>();
            def.id = 999;
            ModInterface.Data.RegisterDefaultData(GameDataType.Location, 999);
            locMod.SetData(def, null, assetProvider);

            Assert.Equal("Volcano", def.locationName);
            Assert.NotNull(def.bgMusic);
            Assert.Same(stubClip, def.bgMusic.clip);
            Assert.Equal(0.8f, def.bgMusic.volume);

            // Exporting back to AudioKlipJson preserves the primary ${ost} path and Fallback even though clip resolved to fallback
            var exportedKlip = AudioKlipJson.FromDefinition(def.bgMusic);
            Assert.NotNull(exportedKlip?.AudioClip);
            Assert.Equal("${ost}/31 Double Date Party Mix (Bonus).wav", exportedKlip.AudioClip.Path);
            Assert.True(exportedKlip.AudioClip.IsExternal);
            Assert.NotNull(exportedKlip.AudioClip.Fallback);
            Assert.Equal("bgm_volcano_top", exportedKlip.AudioClip.Fallback.Path);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void SpriteJson_FromUnity_PreservesRegisteredSpecAndTokenOrigin()
    {
        var stubSprite = TestFixtures.CreateUninitialized<Sprite>();
        var spec = new SpriteJson
        {
            Path = "${dac}/Misc/Cut Locations/Waterfall/Morning.jpg",
            IsExternal = true,
            CachePath = "../images/hiddenWaterfall_Morning.png",
            FilterMode = FilterMode.Bilinear,
            RenderSteps = new List<TextureRenderStepJson>
            {
                new() { Type = TextureRenderStepTypes.Scale, TargetSize = new Vector2Json { X = 2008f, Y = 1130f } }
            }
        };

        ModAssetCatalog.RegisterSpriteJsonSpec(stubSprite, spec);
        var roundTrip = SpriteJson.FromUnity(stubSprite);
        Assert.Equal("${dac}/Misc/Cut Locations/Waterfall/Morning.jpg", roundTrip.Path);
        Assert.Equal("../images/hiddenWaterfall_Morning.png", roundTrip.CachePath);
        Assert.Equal(FilterMode.Bilinear, roundTrip.FilterMode);
        Assert.Single(roundTrip.RenderSteps);
        Assert.Equal(2008f, roundTrip.RenderSteps[0].TargetSize.X);

        var tokenSprite = TestFixtures.CreateUninitialized<Sprite>();
        ModAssetCatalog.RegisterSpriteSource(tokenSprite, @"C:\DAC\img.png", null, "img", "dac", "Misc/img.png");
        var exportedToken = SpriteJson.FromUnity(tokenSprite);
        Assert.Equal("${dac}/Misc/img.png", exportedToken.Path);
        Assert.True(exportedToken.IsExternal);
    }
}
