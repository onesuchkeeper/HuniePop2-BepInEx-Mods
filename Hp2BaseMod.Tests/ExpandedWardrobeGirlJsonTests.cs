using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.JsonData.Girls;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.ModGameData;
using Hp2BaseMod.Serialization;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class ExpandedWardrobeGirlJsonTests
{
    private sealed class ExpandedWardrobeResolver : ISourceIdResolver
    {
        public string GetSourceGuid(int sourceId) => sourceId switch
        {
            -1 => "HP2",
            42 => "OSK.BepInEx.ExpandedWardrobe",
            _ => sourceId.ToString()
        };

        public int GetSourceId(string sourceGuid) => sourceGuid switch
        {
            "HP2" => -1,
            "OSK.BepInEx.ExpandedWardrobe" => 42,
            _ => 0
        };
    }

    private static string FindExpandedWardrobeDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "ExpandedWardrobe", "Girls");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void ExpandedWardrobeGirlJsonFiles_DeserializeAndMapAllStyles()
    {
        var girlsDir = FindExpandedWardrobeDir();
        Assert.NotNull(girlsDir);

        var files = Directory.GetFiles(girlsDir, "*.json");
        Assert.Equal(15, files.Length);

        var resolver = new ExpandedWardrobeResolver();
        int totalParts = 0;
        int totalOutfits = 0;
        int totalHairstyles = 0;

        foreach (var file in files)
        {
            var json = File.ReadAllText(file);
            var doc = DataSerializer.DeserializeDocument<GirlBodyPartsJson>(json, resolver);

            Assert.NotNull(doc?.Data);
            Assert.Contains("HP2", doc.Sources.Values);
            Assert.Contains("OSK.BepInEx.ExpandedWardrobe", doc.Sources.Values);
            Assert.Equal(-1, doc.Data.GirlId.SourceId);
            Assert.Equal(new RelativeId(-1, 0), doc.Data.BodyId);
            Assert.NotEmpty(doc.Data.Parts);
            Assert.NotEmpty(doc.Data.Outfits);

            foreach (var part in doc.Data.Parts)
            {
                Assert.Equal(42, part.Id.SourceId);
                Assert.Equal("../expandedwardrobe_assetbundle", part.SpriteBundlePath);
                Assert.False(string.IsNullOrWhiteSpace(part.SpriteAssetName));
                if (part.MirroredPartId.HasValue)
                {
                    Assert.Equal(42, part.MirroredPartId.Value.SourceId);
                }
            }

            foreach (var outfit in doc.Data.Outfits)
            {
                Assert.Equal(42, outfit.Id.SourceId);
                Assert.True(outfit.OutfitPartId.HasValue);
                Assert.Equal(42, outfit.OutfitPartId.Value.SourceId);
                if (outfit.PairHairstyleId.HasValue)
                {
                    Assert.Equal(42, outfit.PairHairstyleId.Value.SourceId);
                    Assert.True(outfit.TightlyPaired);
                }
            }

            foreach (var hair in doc.Data.Hairstyles)
            {
                Assert.Equal(42, hair.Id.SourceId);
                Assert.True(hair.FrontHairPartId.HasValue);
                Assert.True(hair.BackHairPartId.HasValue);
                Assert.Equal(42, hair.FrontHairPartId.Value.SourceId);
                Assert.Equal(42, hair.BackHairPartId.Value.SourceId);
                if (hair.PairOutfitId.HasValue)
                {
                    Assert.Equal(42, hair.PairOutfitId.Value.SourceId);
                    Assert.True(hair.TightlyPaired);
                }
            }

            totalParts += doc.Data.Parts.Count;
            totalOutfits += doc.Data.Outfits.Count;
            totalHairstyles += doc.Data.Hairstyles.Count;
        }

        Assert.Equal(73, totalParts);
        Assert.Equal(36, totalOutfits);
        Assert.Equal(18, totalHairstyles);
    }

    [Fact]
    public void GirlFileManager_LoadFromFile_AppliesLillianMirroredPartAndKyuHideSpecial()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, GirlId.Lillian.LocalId);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, GirlId.Kyu.LocalId);
        var modSourceId = ModInterface.GetSourceId("OSK.BepInEx.ExpandedWardrobe");
        var girlsDir = FindExpandedWardrobeDir();
        Assert.NotNull(girlsDir);

        Assert.True(GirlFileManager.LoadFromFile(Path.Combine(girlsDir, "Lillian.json")));
        Assert.True(GirlFileManager.LoadFromFile(Path.Combine(girlsDir, "Kyu.json")));
        Assert.False(GirlFileManager.LoadFromFile(Path.Combine(girlsDir, "DoesNotExist.json")));

        var mods = ModInterface.DataMod.GirlDataMods.ToList();
        Assert.Equal(2, mods.Count);

        var lillianDef = TestFixtures.CreateUninitialized<GirlDefinition>();
        lillianDef.id = GirlId.Lillian.LocalId;
        lillianDef.girlName = "Lillian";

        var kyuDef = TestFixtures.CreateUninitialized<GirlDefinition>();
        kyuDef.id = GirlId.Kyu.LocalId;
        kyuDef.girlName = "Kyu";

        var lillianBody = new GirlBodySubDefinition();
        var kyuBody = new GirlBodySubDefinition();
        lillianDef.GetExpansion().Bodies.GetOrNew(RelativeId.Zero);
        lillianDef.GetExpansion().Bodies[RelativeId.Zero] = lillianBody;
        kyuDef.GetExpansion().Bodies.GetOrNew(RelativeId.Zero);
        kyuDef.GetExpansion().Bodies[RelativeId.Zero] = kyuBody;

        GirlSubDataModder.GatherSubMods(mods, out var girlToBodyToMods, out var dialogLineMods);

        var context = new GameDataContext
        {
            abilityDataDict = new(),
            abilityDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<AbilityDefinition>>(),
            ailmentDataDict = new(),
            ailmentDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<AilmentDefinition>>(),
            codeDataDict = new(),
            codeDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<CodeDefinition>>(),
            cutsceneDataDict = new(),
            cutsceneDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<CutsceneDefinition>>(),
            dialogTriggerDataDict = new(),
            dialogTriggerDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<DialogTriggerDefinition>>(),
            dlcDataDict = new(),
            dlcDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<DlcDefinition>>(),
            energyDataDict = new(),
            energyDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<EnergyDefinition>>(),
            girlDataDict = new Dictionary<int, GirlDefinition>
            {
                [GirlId.Lillian.LocalId] = lillianDef,
                [GirlId.Kyu.LocalId] = kyuDef
            },
            girlDataMods = mods,
            girlPairDataDict = new(),
            girlPairDataMods = Enumerable.Empty<GameDataInfo.Interface.IGirlPairDataMod>(),
            itemDataDict = new(),
            itemDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<ItemDefinition>>(),
            locationDataDict = new(),
            locationDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<LocationDefinition>>(),
            photoDataDict = new(),
            photoDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<PhotoDefinition>>(),
            questionDataDict = new(),
            questionDataMods = Enumerable.Empty<GameDataInfo.Interface.IFavQuestionDataMod>(),
            tokenDataDict = new(),
            tokenDataMods = Enumerable.Empty<GameDataInfo.Interface.IGameDataMod<TokenDefinition>>(),
            dollSpecialEffects = new(),
            puzzleResources = new()
        };

        var provider = new GameDefinitionProvider(
            TestFixtures.CreateUninitialized<GameData>(),
            new Dictionary<RelativeId, IItemStoreHandler>(),
            new Dictionary<RelativeId, IItemGiftHandler>(),
            new Dictionary<RelativeId, IAffection>(),
            new Dictionary<RelativeId, IPuzzleResource>(),
            new Dictionary<RelativeId, ITokenHandler>(),
            new Dictionary<RelativeId, IPuzzleStatusGirlState>(),
            new Dictionary<RelativeId, UiDollSpecialEffect>(),
            new GameStateFactoryRegistry(),
            new Dictionary<RelativeId, IPuzzleStateFactory>(),
            new List<IExpInfo>());

        GameDataModApplicator.ApplyDataMods(
            TestFixtures.CreateUninitialized<GameData>(),
            provider,
            null,
            context,
            girlToBodyToMods,
            dialogLineMods);

        // Verify Lillian's Scene Queen outfit part resolves MirroredPartId -> sceneQueenOutfitLillianMirror
        var sceneQueenPart = lillianBody.GetPart(new RelativeId(modSourceId, 2));
        var mirrorPart = lillianBody.GetPart(new RelativeId(modSourceId, 3));
        Assert.NotNull(sceneQueenPart);
        Assert.NotNull(mirrorPart);
        Assert.Equal("sceneQueenOutfitlillian", sceneQueenPart.partName);
        Assert.Equal("sceneQueenOutfitLillianMirror", mirrorPart.partName);
        Assert.True(sceneQueenPart.mirroredPartIndex >= 0);
        Assert.Same(mirrorPart, lillianBody.Parts[sceneQueenPart.mirroredPartIndex]);

        // Verify Lillian's Scene Queen outfit & hairstyle pair tightly
        var sceneQueenOutfit = lillianDef.GetExpansion().OutfitLookup[new RelativeId(modSourceId, 0)];
        var sceneQueenHair = lillianDef.GetExpansion().HairstyleLookup[new RelativeId(modSourceId, 0)];
        Assert.Equal("Scene Queen", lillianBody.Outfits[sceneQueenOutfit].outfitName);
        Assert.Equal(sceneQueenHair, lillianBody.Outfits[sceneQueenOutfit].pairHairstyleIndex);
        Assert.Equal(sceneQueenOutfit, lillianBody.Hairstyles[sceneQueenHair].pairOutfitIndex);
        Assert.True(lillianBody.Outfits[sceneQueenOutfit].tightlyPaired);
        Assert.True(lillianBody.Hairstyles[sceneQueenHair].tightlyPaired);

        // Verify Kyu's Crushed outfit sets HideSpecial = true
        var crushedOutfitIdx = kyuDef.GetExpansion().OutfitLookup[new RelativeId(modSourceId, 0)];
        var crushedOutfit = kyuBody.Outfits[crushedOutfitIdx];
        Assert.Equal("Crushed", crushedOutfit.outfitName);
        Assert.True(crushedOutfit.GetExpansion().HideSpecial);
    }

    [Fact]
    public void GirlPartOffsetJson_MirroredAndAltPartIds_RoundTripAndResolve()
    {
        var json = DataSerializer.Serialize(new GirlBodyPartsJson
        {
            GirlId = new RelativeId(-1, 3),
            BodyId = new RelativeId(-1, 0),
            Parts = new List<GirlPartOffsetJson>
            {
                new()
                {
                    Id = new RelativeId(42, 10),
                    PartType = GirlPartType.OUTFIT,
                    PartName = "main",
                    X = 10,
                    Y = 20,
                    MirroredPartId = new RelativeId(42, 11),
                    AltPartId = new RelativeId(42, 12)
                },
                new()
                {
                    Id = new RelativeId(42, 11),
                    PartType = GirlPartType.OUTFIT,
                    PartName = "mirror"
                },
                new()
                {
                    Id = new RelativeId(42, 12),
                    PartType = GirlPartType.OUTFIT,
                    PartName = "alt"
                }
            }
        }, new ExpandedWardrobeResolver());

        var rt = DataSerializer.Deserialize<GirlBodyPartsJson>(json, new ExpandedWardrobeResolver());
        Assert.Equal(new RelativeId(42, 11), rt.Parts[0].MirroredPartId);
        Assert.Equal(new RelativeId(42, 12), rt.Parts[0].AltPartId);

        var mod = rt.ToDataMod();
        var bodyMod = Assert.Single(mod.GetBodyMods());
        var girlDef = TestFixtures.CreateUninitialized<GirlDefinition>();
        var bodyDef = new GirlBodySubDefinition();

        foreach (var partMod in bodyMod.GetPartDataMods())
        {
            var partDef = bodyDef.GetOrNewPart(partMod.Id);
            partMod.SetData(partDef, null, null, girlDef, bodyDef);
        }

        var mainPart = bodyDef.GetPart(new RelativeId(42, 10));
        var mirrorPart = bodyDef.GetPart(new RelativeId(42, 11));
        var altPart = bodyDef.GetPart(new RelativeId(42, 12));
        Assert.Same(mirrorPart, bodyDef.Parts[mainPart.mirroredPartIndex]);
        Assert.Same(altPart, bodyDef.Parts[mainPart.altPartIndex]);
    }
}
