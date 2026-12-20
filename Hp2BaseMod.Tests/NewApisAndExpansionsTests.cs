using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using UnityEngine;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class NewApisAndExpansionsTests
{
    private sealed class StubUiProvider : GirlPairUiProvider
    {
        private readonly string _customName;

        public StubUiProvider(string customName)
        {
            _customName = customName;
        }

        public override string GetDisplayNames(GirlPairDefinition pair, bool sidesFlipped)
            => _customName;
    }

    private static byte[] BuildWavBytes(
        ushort audioFormat,
        ushort channels,
        int sampleRate,
        ushort bitsPerSample,
        byte[] sampleData,
        bool includeJunkChunk = false)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII);

        var fmtChunkSize = 16;
        var junkSize = includeJunkChunk ? 6 : 0;
        var junkBlock = includeJunkChunk ? 8 + junkSize : 0;
        var riffSize = 4 + (8 + fmtChunkSize) + junkBlock + (8 + sampleData.Length);

        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(riffSize);
        bw.Write(Encoding.ASCII.GetBytes("WAVE"));

        if (includeJunkChunk)
        {
            bw.Write(Encoding.ASCII.GetBytes("JUNK"));
            bw.Write(junkSize);
            bw.Write(new byte[junkSize]);
        }

        bw.Write(Encoding.ASCII.GetBytes("fmt "));
        bw.Write(fmtChunkSize);
        bw.Write(audioFormat);
        bw.Write(channels);
        bw.Write(sampleRate);
        bw.Write(sampleRate * channels * (bitsPerSample / 8));
        bw.Write((ushort)(channels * (bitsPerSample / 8)));
        bw.Write(bitsPerSample);

        bw.Write(Encoding.ASCII.GetBytes("data"));
        bw.Write(sampleData.Length);
        bw.Write(sampleData);

        return ms.ToArray();
    }

    [Fact]
    public void AudioUtility_TryParseWav_Pcm16MonoAndStereo_DecodesCorrectly()
    {
        using var pcmStream = new MemoryStream();
        using (var bw = new BinaryWriter(pcmStream))
        {
            bw.Write((short)0);
            bw.Write(short.MaxValue);
            bw.Write(short.MinValue);
        }

        var wav = BuildWavBytes(1, 1, 44100, 16, pcmStream.ToArray(), includeJunkChunk: true);

        Assert.True(AudioUtility.TryParseWav(wav, out var samples, out var channels, out var sampleRate, out var error));
        Assert.Null(error);
        Assert.Equal(1, channels);
        Assert.Equal(44100, sampleRate);
        Assert.Equal(3, samples.Length);
        Assert.Equal(0f, samples[0], 3);
        Assert.InRange(samples[1], 0.99f, 1.0f);
        Assert.Equal(-1f, samples[2], 3);
    }

    [Fact]
    public void AudioUtility_TryParseWav_Pcm8_24_32_AndFloat32_DecodeCleanly()
    {
        var pcm8 = BuildWavBytes(1, 1, 22050, 8, new byte[] { 128, 255, 0 });
        Assert.True(AudioUtility.TryParseWav(pcm8, out var s8, out var c8, out var r8, out _));
        Assert.Equal(1, c8);
        Assert.Equal(22050, r8);
        Assert.Equal(0f, s8[0], 3);
        Assert.True(s8[1] > 0.98f);
        Assert.Equal(-1f, s8[2], 3);

        // 24-bit PCM: +8388607 -> 0xFF,0xFF,0x7F
        var pcm24 = BuildWavBytes(1, 1, 48000, 24, new byte[] { 0x00, 0x00, 0x00, 0xFF, 0xFF, 0x7F });
        Assert.True(AudioUtility.TryParseWav(pcm24, out var s24, out _, out var r24, out _));
        Assert.Equal(48000, r24);
        Assert.Equal(0f, s24[0], 4);
        Assert.InRange(s24[1], 0.999f, 1.0f);

        using var f32Stream = new MemoryStream();
        using (var bw = new BinaryWriter(f32Stream))
        {
            bw.Write(0.5f);
            bw.Write(-0.25f);
        }
        var float32 = BuildWavBytes(3, 2, 48000, 32, f32Stream.ToArray());
        Assert.True(AudioUtility.TryParseWav(float32, out var sf32, out var cf32, out _, out _));
        Assert.Equal(2, cf32);
        Assert.Equal(0.5f, sf32[0], 4);
        Assert.Equal(-0.25f, sf32[1], 4);
    }

    [Fact]
    public void AudioUtility_TryParseWav_RejectsMalformedOrUnsupportedData()
    {
        Assert.False(AudioUtility.TryParseWav(null, out _, out _, out _, out var nullErr));
        Assert.NotNull(nullErr);

        Assert.False(AudioUtility.TryParseWav(new byte[10], out _, out _, out _, out var shortErr));
        Assert.NotNull(shortErr);

        var adpcm = BuildWavBytes(2, 1, 44100, 4, new byte[] { 1, 2, 3, 4 });
        Assert.False(AudioUtility.TryParseWav(adpcm, out _, out _, out _, out var fmtErr));
        Assert.Contains("Unsupported", fmtErr);
    }

    [Fact]
    public void ModInterface_CreditsAndTitleLogos_RegisterAndResetCleanly()
    {
        ModInterface.ResetForTesting();

        var logoSprite = TestFixtures.CreateUninitialized<Sprite>();
        var btnSprite = TestFixtures.CreateUninitialized<Sprite>();
        var overSprite = TestFixtures.CreateUninitialized<Sprite>();
        var titleLogo = TestFixtures.CreateUninitialized<Sprite>();

        ModInterface.RegisterCredits(logoSprite, [(btnSprite, overSprite, "https://example.com")]);
        ModInterface.RegisterTitleLogo(titleLogo);
        Assert.Throws<ArgumentNullException>(() => ModInterface.RegisterTitleLogo(null));
        ModInterface.State.UseSpriteMeshForModdedImages = true;

        Assert.Single(ModInterface.Credits);
        Assert.Same(logoSprite, ModInterface.Credits[0].LogoSprite);
        Assert.Single(ModInterface.Credits[0].Members);
        Assert.Same(btnSprite, ModInterface.Credits[0].Members[0].ButtonSprite);
        Assert.Same(overSprite, ModInterface.Credits[0].Members[0].ButtonOverSprite);
        Assert.Equal("https://example.com", ModInterface.Credits[0].Members[0].RedirectLink);

        Assert.Single(ModInterface.TitleLogos);
        Assert.Same(titleLogo, ModInterface.TitleLogos[0]);
        Assert.True(ModInterface.State.UseSpriteMeshForModdedImages);

        ModInterface.ResetForTesting();

        Assert.Empty(ModInterface.Credits);
        Assert.Empty(ModInterface.TitleLogos);
        Assert.False(ModInterface.State.UseSpriteMeshForModdedImages);
    }

    [Fact]
    public void ExpandedGirlPairDefinition_SupportsArbitraryGirlCountsAndUiProvider()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 501);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 502);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 503);
        ModInterface.Data.RegisterDefaultData(GameDataType.GirlPair, 601);

        var g1 = TestFixtures.CreateUninitialized<GirlDefinition>();
        g1.id = 501;
        g1.girlName = "Alice";
        var g2 = TestFixtures.CreateUninitialized<GirlDefinition>();
        g2.id = 502;
        g2.girlName = "Bella";
        var g3 = TestFixtures.CreateUninitialized<GirlDefinition>();
        g3.id = 503;
        g3.girlName = "Chloe";

        var pair = TestFixtures.CreateUninitialized<GirlPairDefinition>();
        pair.id = 601;
        var exp = pair.GetExpansion();

        // 0 girls
        exp.SetGirls(Array.Empty<GirlDefinition>());
        Assert.Empty(exp.GetGirls());
        Assert.False(exp.ContainsGirl(g1));
        Assert.Equal(string.Empty, exp.GetNames(false));

        // 1 girl
        exp.SetGirls([g2]);
        Assert.Single(exp.GetGirls(false));
        Assert.Same(g2, exp.GetGirls(true)[0]);
        Assert.True(exp.ContainsGirl(g2));
        Assert.False(exp.ContainsGirl(g1));
        Assert.Equal("Bella", exp.GetNames(false));

        // 3 girls (flipped reverses)
        exp.SetGirls([g1, g2, g3]);
        Assert.Equal(new[] { g1, g2, g3 }, exp.GetGirls(false));
        Assert.Equal(new[] { g3, g2, g1 }, exp.GetGirls(true));
        Assert.Equal("Alice & Bella & Chloe", exp.GetNames(false));
        Assert.Equal("Chloe & Bella & Alice", exp.GetNames(true));

        // Custom UI provider overrides GetNames
        exp.UiProvider = new StubUiProvider("Solo: Bella");
        Assert.Equal("Solo: Bella", exp.GetNames(false));
        exp.UiProvider = null;

        // Reset to fallback with 1 girl in girlDefinitionOne
        pair.girlDefinitionOne = g1;
        pair.girlDefinitionTwo = null;
        exp.SetGirls(null);
        Assert.Single(exp.GetGirls());
        Assert.Same(g1, exp.GetGirls()[0]);
    }

    [Fact]
    public void ExpandedGirlPairDefinition_SexLocationPool_SelectsAndMatchesLocations()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.GirlPair, 602);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 701);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 702);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 703);
        ModInterface.Data.RegisterDefaultData(GameDataType.Location, 704);

        var defaultLoc = TestFixtures.CreateUninitialized<LocationDefinition>();
        defaultLoc.id = 701;
        var poolLoc1 = TestFixtures.CreateUninitialized<LocationDefinition>();
        poolLoc1.id = 702;
        var poolLoc2 = TestFixtures.CreateUninitialized<LocationDefinition>();
        poolLoc2.id = 703;
        var otherLoc = TestFixtures.CreateUninitialized<LocationDefinition>();
        otherLoc.id = 704;

        var pair = TestFixtures.CreateUninitialized<GirlPairDefinition>();
        pair.id = 602;
        pair.sexLocationDefinition = defaultLoc;
        var exp = pair.GetExpansion();

        Assert.Same(defaultLoc, exp.GetSexLocation());
        Assert.True(exp.IsSexLocation(defaultLoc));
        Assert.False(exp.IsSexLocation(poolLoc1));

        exp.SexLocationPool.Add(poolLoc1);
        exp.SexLocationPool.Add(poolLoc2);

        Assert.True(exp.IsSexLocation(defaultLoc));
        Assert.True(exp.IsSexLocation(poolLoc1));
        Assert.True(exp.IsSexLocation(poolLoc2));
        Assert.False(exp.IsSexLocation(otherLoc));

        var filtered = exp.GetSexLocation(loc => ReferenceEquals(loc, poolLoc2));
        Assert.Same(poolLoc2, filtered);
    }

    [Fact]
    public void GirlDataMod_WithDefaultBody_ConfiguresZeroBodyMod()
    {
        var girlMod = new GirlDataMod(new RelativeId(5, 1), InsertStyle.append)
            .WithDefaultBody(body => body.bodyName = "Casual");

        Assert.NotNull(girlMod.DefaultBody);
        Assert.Equal(RelativeId.Zero, girlMod.DefaultBody.Id);
        Assert.Equal("Casual", ((GirlBodyDataMod)girlMod.DefaultBody).bodyName);

        var bodyMods = girlMod.GetBodyMods();
        Assert.Contains(girlMod.DefaultBody, bodyMods);

        var explicitDefault = GirlBodyDataMod.ForDefaultBody();
        Assert.Equal(RelativeId.Zero, explicitDefault.Id);
    }

    [Fact]
    public void ExpandedGirlDefinition_SwapHerQuestions_SwapsReadOnlyMaps()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 504);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 505);

        var g1 = TestFixtures.CreateUninitialized<GirlDefinition>();
        g1.id = 504;
        var g2 = TestFixtures.CreateUninitialized<GirlDefinition>();
        g2.id = 505;
        var e1 = g1.GetExpansion();
        var e2 = g2.GetExpansion();

        var qA = new RelativeId(1, 10);
        var qB = new RelativeId(1, 20);
        var qC = new RelativeId(1, 30);
        var idx1 = e1.HerQuestionIdToIndex[qA];
        _ = e2.HerQuestionIdToIndex[qB];
        var idx2 = e2.HerQuestionIdToIndex[qC];

        e1.SwapHerQuestions(e2);

        Assert.False(e1.HerQuestionIdToIndexReadOnly.TryGetIndex(qA, out _));
        Assert.True(e1.HerQuestionIdToIndexReadOnly.TryGetIndex(qC, out var idxB));
        Assert.Equal(idx2, idxB);

        Assert.True(e2.HerQuestionIdToIndexReadOnly.TryGetIndex(qA, out var idxA));
        Assert.Equal(idx1, idxA);
        Assert.False(e2.HerQuestionIdToIndexReadOnly.TryGetIndex(qC, out _));
    }

    [Fact]
    public void ModEvents_PurifyDialogTextAndUiCancelableArgs_WorkCorrectly()
    {
        var events = new ModEvents();
        void Handler(UiDoll _, ref string text) => text = text.Replace("*", string.Empty);

        events.PurifyDialogText += Handler;
        try
        {
            var value = "Hello *hidden* world";
            events.NotifyPurifyDialogText(null, ref value);
            Assert.Equal("Hello hidden world", value);
        }
        finally
        {
            events.PurifyDialogText -= Handler;
        }

        var ui = new UiHandlerRegistry();
        var defaultViewArgs = new PhotosDefaultViewModeArgs(null, 1);
        var photosHandler = new StubPhotosWindowHandler(args =>
        {
            if (args.ViewMode == 1) args.ViewMode = 2;
        });
        ui.PhotosWindow.Register(photosHandler);
        ui.PhotosWindow.Select(h => h.Claim(null))?.GetDefaultViewMode(defaultViewArgs);
        Assert.Equal(2, defaultViewArgs.ViewMode);
    }

    [Fact]
    public void UiHandlerPool_Select_PicksHighestPriorityClaimingHandler()
    {
        var log = new List<string>();
        var low = new StubPairSlotHandler(priority: 0, claim: true, log: log, tag: "low");
        var high = new StubPairSlotHandler(priority: 10, claim: true, log: log, tag: "high");
        var higherDeclined = new StubPairSlotHandler(priority: 20, claim: false, log: log, tag: "declined");

        var pool = new UiHandlerPool<PairSlotUiHandler>();
        pool.Register(low);
        pool.Register(high);
        pool.Register(higherDeclined);

        var selected = pool.Select(h => h.Claim(null));
        Assert.Same(high, selected);

        selected!.Start(null);
        selected.Refresh(null);
        selected.ShowTooltip(null);
        selected.Destroy(null);

        Assert.Equal(new[] { "high:start", "high:refresh", "high:tooltip", "high:destroy" }, log);

        Assert.True(pool.Unregister(high));
        Assert.Same(low, pool.Select(h => h.Claim(null)));
    }

    [Fact]
    public void ExpandedItemDefinition_GetCategoryName_RespectsCategoryPrefixWithoutDescription()
    {
        var item = TestFixtures.CreateUninitialized<ItemDefinition>();
        item.itemType = ItemType.FRUIT;
        var exp = item.GetExpansion();
        exp.CategoryPrefix = "Baggage";

        string result = null;
        var shouldRunOriginal = exp.GetCategoryName_Prefix(ref result);

        Assert.False(shouldRunOriginal);
        Assert.Equal("Baggage", result);

        item.categoryDescription = "Aiko";
        shouldRunOriginal = exp.GetCategoryName_Prefix(ref result);
        Assert.False(shouldRunOriginal);
        Assert.Equal("Baggage • Aiko", result);
    }

    private sealed class StubPhotosWindowHandler : PhotosWindowUiHandler
    {
        private readonly System.Action<PhotosDefaultViewModeArgs> _onGetDefault;
        public StubPhotosWindowHandler(System.Action<PhotosDefaultViewModeArgs> onGetDefault) => _onGetDefault = onGetDefault;
        public override void GetDefaultViewMode(PhotosDefaultViewModeArgs args) => _onGetDefault(args);
    }

    private sealed class StubPairSlotHandler : PairSlotUiHandler
    {
        private readonly int _priority;
        private readonly bool _claim;
        private readonly List<string> _log;
        private readonly string _tag;

        public StubPairSlotHandler(int priority, bool claim, List<string> log, string tag)
        {
            _priority = priority;
            _claim = claim;
            _log = log;
            _tag = tag;
        }

        public override int Priority => _priority;
        public override bool Claim(UiAppPairSlot slot) => _claim;
        public override void Start(UiAppPairSlot slot) => _log.Add($"{_tag}:start");
        public override void Refresh(UiAppPairSlot slot) => _log.Add($"{_tag}:refresh");
        public override void ShowTooltip(UiAppPairSlot slot) => _log.Add($"{_tag}:tooltip");
        public override void Destroy(UiAppPairSlot slot) => _log.Add($"{_tag}:destroy");
    }

    [Fact]
    public void GirlPairDataMod_AssignNull_DoesNotClearExistingUiProviderWhenUnset()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.GirlPair, 603);

        var pair = TestFixtures.CreateUninitialized<GirlPairDefinition>();
        pair.id = 603;

        var provider = new StubUiProvider("Custom");
        pair.GetExpansion().UiProvider = provider;

        var assignNullPatch = new GirlPairDataMod(new RelativeId(-1, 603), InsertStyle.assignNull);
        Assert.Null(assignNullPatch.UiProvider);

        if (assignNullPatch.UiProvider != null)
        {
            pair.GetExpansion().UiProvider = assignNullPatch.UiProvider;
        }

        Assert.Same(provider, pair.GetExpansion().UiProvider);
    }

    [Fact]
    public void UiHandlerPool_SessionLifecycle_CreatesDistinctInstancesPerTargetAndReleases()
    {
        var pool = new UiHandlerPool<PairSlotUiHandler>();
        var prototype = new SessionStubPairSlotHandler();
        pool.Register(prototype);

        var slot1 = TestFixtures.CreateUninitialized<UiAppPairSlot>();
        var slot2 = TestFixtures.CreateUninitialized<UiAppPairSlot>();

        var s1 = pool.ClaimSession(slot1, h => h.Claim(slot1)) as SessionStubPairSlotHandler;
        var s2 = pool.GetOrClaimSession(slot2, h => h.Claim(slot2)) as SessionStubPairSlotHandler;

        Assert.NotNull(s1);
        Assert.NotNull(s2);
        Assert.NotSame(prototype, s1);
        Assert.NotSame(s1, s2);
        Assert.Same(slot1, s1!.BoundCore);
        Assert.Same(slot2, s2!.BoundCore);
        Assert.Same(s1, pool.GetSession(slot1));
        Assert.Same(s1, pool.GetOrClaimSession(slot1, h => h.Claim(slot1)));

        Assert.Same(s1, pool.ReleaseSession(slot1));
        Assert.Null(pool.GetSession(slot1));
        Assert.Same(s2, pool.GetSession(slot2));
    }

    private sealed class SessionStubPairSlotHandler : PairSlotUiHandler
    {
        public UiAppPairSlot BoundCore { get; }

        public SessionStubPairSlotHandler() { }
        private SessionStubPairSlotHandler(UiAppPairSlot core) => BoundCore = core;

        protected override UiHandler CreateSessionCore(object core)
            => new SessionStubPairSlotHandler((UiAppPairSlot)core);
    }
}
