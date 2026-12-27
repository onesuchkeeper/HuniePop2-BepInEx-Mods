using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AssetStudio;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace HuniePopUltimate;

public class HpExtraction : BaseExtraction
{
    public const string DATA_DIR = "HuniePop_Data";
    public static readonly string ASSEMBLY_DIR = Path.Combine(DATA_DIR, "Managed");

    public IReadOnlyDictionary<RelativeId, SingleDatePairData> SingleDatePairData => _singleDatePairData;

    private readonly Dictionary<RelativeId, SingleDatePairData> _singleDatePairData = new();
    private readonly Dictionary<int, IGirlConfigurator> _hpGirlConfigs;
    private readonly Action<RelativeId, IEnumerable<(RelativeId, float)>> _addGirlDatePhotos;
    private readonly Action<RelativeId, IEnumerable<(RelativeId, RelativeId)>> _addGirlSexPhotos;
    private readonly IBodySubDataMod<GirlPartSubDefinition> _nudeOutfitPart;
    private readonly UnityEngine.AssetBundle _assetBundle;

    public HpExtraction(
        string dir,
        Action<RelativeId, IEnumerable<(RelativeId, float)>> addGirlDatePhotos,
        Action<RelativeId, IEnumerable<(RelativeId, RelativeId)>> addGirlSexPhotos,
        Action<RelativeId, UnityEngine.Sprite> setCharmSprite,
        IBodySubDataMod<GirlPartSubDefinition> nudeOutfitPart,
        UnityEngine.AssetBundle assetBundle)
        : base(Path.Combine(dir, DATA_DIR), Path.Combine(dir, ASSEMBLY_DIR))
    {
        _addGirlDatePhotos = addGirlDatePhotos;
        _addGirlSexPhotos = addGirlSexPhotos;
        _nudeOutfitPart = nudeOutfitPart;
        _assetBundle = assetBundle;

        _hpGirlConfigs = new()
        {
            {1, new TiffanyConfigurator(addGirlSexPhotos, setCharmSprite)},
            {2, new AikoConfigurator(addGirlSexPhotos, setCharmSprite)},
            {3, new KyannaConfigurator(addGirlSexPhotos, setCharmSprite)},
            {4, new AudreyConfigurator(addGirlSexPhotos, setCharmSprite)},
            {5, new LolaConfigurator()},
            {6, new NikkiConfigurator(addGirlSexPhotos, setCharmSprite)},
            {7, new JessieConfigurator()},
            {8, new BeliConfigurator(addGirlSexPhotos, setCharmSprite)},
            {9, new KyuConfigurator(addGirlSexPhotos, setCharmSprite)},
            {10, new MomoConfigurator(addGirlSexPhotos, setCharmSprite)},
            {11, new CelesteConfigurator(addGirlSexPhotos, setCharmSprite)},
            {12, new VenusConfigurator(addGirlSexPhotos, setCharmSprite)},
        };
    }

    public void Extract(string audioCacheFilePath)
    {
        var steps = ExtractSteps(audioCacheFilePath, null, null, 0);
        while (steps.MoveNext())
        {
        }
    }

    public IEnumerator ExtractSteps(string audioCacheFilePath, Action<string> setStatus, Stopwatch frameTimer, int frameBudgetMs)
    {
        bool ShouldYield() => frameTimer != null && frameTimer.ElapsedMilliseconds >= frameBudgetMs;
        void RestartTimer()
        {
            if (frameTimer != null)
            {
                frameTimer.Restart();
            }
        }

        ModInterface.Log.Message("Initializing HP1 audio cache...");
        setStatus?.Invoke("HuniePopUltimate: Initializing HP1 audio cache...");
        HpAudioCache audioCache = null;
        var audioSteps = HpAudioCache.CreateSteps(
            audioCacheFilePath,
            _extractor.SerializedFiles,
            setStatus,
            frameTimer,
            frameBudgetMs,
            cache => audioCache = cache);
        while (audioSteps.MoveNext())
        {
            yield return audioSteps.Current;
        }

        var spriteCache = new HpSpriteCache(_extractor);

        ModInterface.Log.Message("Indexing HP1 sprite collections...");
        setStatus?.Invoke("HuniePopUltimate: Indexing sprite collections...");
        var collectionData = new Dictionary<string, (SerializedFile, OrderedDictionary)>();
        foreach (var file_behaviorList in _extractor.ExtractMonoBehaviors("tk2dSpriteCollectionData"))
        {
            foreach (var behavior in file_behaviorList.Value)
            {
                if (behavior.TryGetValue("spriteCollectionName", out string name))
                {
                    collectionData[name] = (file_behaviorList.Key, behavior);
                }
            }
        }
        ModInterface.Log.Message($"Indexed {collectionData.Count} sprite collections.");
        if (ShouldYield()) { RestartTimer(); yield return null; }

        var parts = new HpPartsExtractor(spriteCache);
        var dialog = new HpDialogExtractor(audioCache, _hpGirlConfigs);
        var cutscenes = new HpCutsceneExtractor(dialog, _hpGirlConfigs, _extractor);
        var thumbnailCollection = collectionData["AllPhotoIconsSpriteCollection"];
        var itemCache = new HpItemCache(_extractor, spriteCache);
        var itemFile = _extractor.SerializedFiles.FirstOrDefault(x => x.fileName == "sharedassets0.assets");

        ModInterface.Log.Message("Extracting HP1 items...");
        setStatus?.Invoke("HuniePopUltimate: Extracting HP1 items...");
        if (itemFile != null
            && collectionData.TryGetValue("ItemIconsSpriteCollection", out var itemIconSpriteCollection))
        {
            itemCache.Extract(itemFile, _hpGirlConfigs.Values.SelectMany(x => x.ExtractItemIds).Concat([(Items.WeirdThing, 9184)]), itemIconSpriteCollection);
            ModInterface.Log.Message($"Extracted {itemCache.Mods.Count} items.");
        }
        else
        {
            ModInterface.Log.Warning("Failed to find sharedassets0.assets");
        }

        if (itemCache.Mods.TryGetValue(Items.WeirdThing, out var weirdThing))
        {
            ConfigureWeirdThing(weirdThing);
        }
        else
        {
            ModInterface.Log.Warning("Failed to configure 'Weird Thing'");
        }
        if (ShouldYield()) { RestartTimer(); yield return null; }

        var girls = new HpGirlExtractor(
            _extractor,
            parts,
            spriteCache,
            audioCache,
            itemCache,
            dialog,
            cutscenes,
            _hpGirlConfigs,
            _nudeOutfitPart,
            _assetBundle,
            _singleDatePairData,
            _addGirlDatePhotos,
            _addGirlSexPhotos,
            thumbnailCollection);

        var locations = new HpLocationExtractor(spriteCache, audioCache, _assetBundle);

        ModInterface.Log.Message("Extracting HP1 dialog triggers...");
        setStatus?.Invoke("HuniePopUltimate: Extracting HP1 dialog triggers...");
        var dialogTriggerCount = 0;
        foreach (var file_dialogTriggers in _extractor.ExtractMonoBehaviors("DialogTriggerDefinition"))
        {
            foreach (var dtDef in file_dialogTriggers.Value)
            {
                dialog.ExtractDialogTrigger(dtDef, file_dialogTriggers.Key);
                dialogTriggerCount++;
                if (ShouldYield()) { RestartTimer(); yield return null; }
            }
        }
        ModInterface.Log.Message($"Extracted {dialogTriggerCount} dialog triggers.");

        if (Plugin.PConfig.AddCharacters.Value)
        {
            ModInterface.Log.Message("Extracting HP1 girls...");
            foreach (var file_girlDefs in _extractor.ExtractMonoBehaviors("GirlDefinition"))
            {
                foreach (var girlDef in file_girlDefs.Value)
                {
                    var girlLabel = girlDef.TryGetValue("firstName", out string firstName) ? firstName : "Girl";
                    setStatus?.Invoke($"HuniePopUltimate: Extracting {girlLabel}...");
                    girls.ExtractGirl(file_girlDefs.Key, girlDef, collectionData);
                    if (ShouldYield()) { RestartTimer(); yield return null; }
                }
            }
        }
        else
        {
            ModInterface.Log.Message("Skipping HP1 girl extraction (disabled in config).");
        }

        ModInterface.Log.Message("Extracting HP1 locations...");
        foreach (var file_locationDef in _extractor.ExtractMonoBehaviors("LocationDefinition"))
        {
            foreach (var locationDef in file_locationDef.Value)
            {
                var locLabel = locationDef.TryGetValue("name", out string locName) ? locName : "Location";
                setStatus?.Invoke($"HuniePopUltimate: Extracting location {locLabel}...");
                locations.ExtractLocation(file_locationDef.Key, locationDef, collectionData);
                if (ShouldYield()) { RestartTimer(); yield return null; }
            }
        }

        ModInterface.Log.Message("Applying HP2 location style compatibility mods...");
        AddHp2GirlMods();

        ModInterface.Log.Message($"Uploading {spriteCache.TextureCount} sprite texture atlases to GPU...");
        var finalizeSteps = spriteCache.FinalizeTexturesSteps(setStatus, frameTimer, frameBudgetMs);
        while (finalizeSteps.MoveNext())
        {
            yield return finalizeSteps.Current;
        }
        ModInterface.Log.Message("HP1 asset extraction complete.");
    }

    public void AddHp2GirlMods()
    {
        foreach (var girl in Hp2BaseMod.GirlId.NormalGirls.Append(Hp2BaseMod.GirlId.Kyu))
        {
            var body = new GirlBodyDataMod(new RelativeId(-1, 0), Hp2BaseMod.Utility.InsertStyle.append)
            {
                LocationIdToStyleInfo = new Dictionary<RelativeId, GirlStyleInfo>() {
                    {LocationIds.FarmersMarket, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Activity, OutfitId = Hp2BaseMod.StyleId.Activity }},
                    {LocationIds.Casino, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Party, OutfitId = Hp2BaseMod.StyleId.Party }},
                    {LocationIds.OutdoorLounge, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Romantic, OutfitId = Hp2BaseMod.StyleId.Romantic }},
                    {LocationIds.BotanicalGarden, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Activity, OutfitId = Hp2BaseMod.StyleId.Activity }},
                    {LocationIds.HotSprings, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Water, OutfitId = Hp2BaseMod.StyleId.Water }},
                    {LocationIds.HikingTrail, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Activity, OutfitId = Hp2BaseMod.StyleId.Activity }},
                    {LocationIds.IceRink, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Activity, OutfitId = Hp2BaseMod.StyleId.Activity }},
                    {LocationIds.WaterPark, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Water, OutfitId = Hp2BaseMod.StyleId.Water }},
                    {LocationIds.TennisCourts, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Activity, OutfitId = Hp2BaseMod.StyleId.Activity }},
                    {LocationIds.ScenicOverlook, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Relaxing, OutfitId = Hp2BaseMod.StyleId.Relaxing }},
                    {LocationIds.Restaurant, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Romantic, OutfitId = Hp2BaseMod.StyleId.Romantic }},
                    {LocationIds.BedRoomDate, new GirlStyleInfo() { HairstyleId = Hp2BaseMod.StyleId.Sexy, OutfitId = Hp2BaseMod.StyleId.Sexy }},
                    {LocationIds.Carnival, new GirlStyleInfo(Hp2BaseMod.StyleId.Activity)},
                }
            };

            if (girl == Hp2BaseMod.GirlId.Lola)
            {
                body.LocationIdToStyleInfo[LocationIds.TennisCourts] = new GirlStyleInfo(Hp2BaseMod.StyleId.Bonus2);
            }

            ModInterface.DataMod.AddDataMod(new GirlDataMod(girl, Hp2BaseMod.Utility.InsertStyle.append)
            {
                bodies = new(){
                    body
                }
            });
        }
    }

    public void ConfigureWeirdThing(ItemDataMod mod)
    {
        mod.StoreCost = 30;
        mod.AffectionId = PuzzleAffectionId.Talent;
        mod.CategoryDescription = "Special Item";
        mod.CategoryPrefix = "Misc";
        mod.TooltipColorIndex = 0;
        mod.StoreSectionPreference = true;
        mod.ItemStoreHandlerId = ItemTypeId.Misc;
        ModInterface.DataMod.AddDataMod(mod);
    }
}