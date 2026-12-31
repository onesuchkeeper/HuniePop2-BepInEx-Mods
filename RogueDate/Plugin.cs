using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Utility;
using RogueDate.Content.Ailments;
using RogueDate.Content.Cutscenes;
using RogueDate.Content.Items;
using RogueDate.Content.Tokens;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Patches;
using RogueDate.States;
using UnityEngine;

namespace RogueDate;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(ExternalIds.BaseModGuid, "1.0.3")]
[BepInDependency("OSK.BepInEx.SingleCore", "1.0.0")]
[BepInDependency(ExternalIds.HuniePopUltimateGuid)]
public partial class Plugin : Hp2BaseModPlugin
{
    private const string ASSET_BUNDLE_NAME = "roguedate_assetbundle";
    private const string HOLODECK_BG_ASSET_NAME = "loc_bg_roguehub_holodeck_0";
    private const string HOLOGRAM_MATERIAL_NAME = "HologramMat";
    private const string HOLOGRAM_SHADER_NAME = "Hologram";
    private const string HOLOGRAM_OPEN_SFX_ASSET_NAME = "hologram_open_sfx";
    private const string HOLOGRAM_CLOSE_SFX_ASSET_NAME = "hologram_close_sfx";

    public static string ROOT_DIR => _rootDir ??= Paths.PluginPath != null
        ? Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME)
        : string.Empty;

    public static new int ModId => _instance != null ? ((Hp2BaseModPlugin)_instance).ModId : 0;

    public static Material HologramMaterial => _instance._hologramMaterial;
    public static Shader HologramShader => _instance._hologramShader;
    public static AudioClip HologramOpenSfxClip => _instance != null ? _instance._hologramOpenSfxClip : null;
    public static AudioClip HologramCloseSfxClip => _instance != null ? _instance._hologramCloseSfxClip : null;
    public static AssetBundle AssetBundle => _instance._assetBundle;
    public static ConfigEntry<bool> UnlockBeforePostGame { get; private set; }

    private static string _rootDir;
    private static Plugin _instance;

    private AssetBundle _assetBundle;
    private Harmony _harmony;
    private Material _hologramMaterial;
    private Shader _hologramShader;
    private AudioClip _hologramOpenSfxClip;
    private AudioClip _hologramCloseSfxClip;
    private Sprite _holodeckBgSprite;
    private LocationManager _hookedLocationManager;
    private bool _pendingIntroOnHubArrival;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        _instance = this;
        base.Awake();
        RogueModInterface.EnsureBuiltInRegistered();

        ModInterface.State.UseSpriteMeshForModdedImages = true;

        UnlockBeforePostGame = Config.Bind(
            "General",
            "UnlockBeforePostGame",
            false,
            "Allow entering The Holodeck and triggering the Celeste intro before defeating the Nymphojinn.");

        ModInterface.Events.PreDataMods += On_PreDataMods;
        ModInterface.Events.PostDataMods += On_PostDataMods;
        ModInterface.Events.LocationManagerReady += On_LocationManagerReady;
        ModInterface.Events.PopulateHubOptions += On_PopulateHubOptions;
        ModInterface.Events.PopulateStoreProducts += On_PopulateStoreProducts;
        RogueSaveManager.Initialize();
        UiAppSaveFileRogueButtonPatch.Initialize();
        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll(typeof(Plugin).Assembly);
    }

    protected override void OnLoading()
    {
        LoadAssets();
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;
        ModInterface.Events.PostDataMods -= On_PostDataMods;
        ModInterface.Events.LocationManagerReady -= On_LocationManagerReady;
        ModInterface.Events.PopulateHubOptions -= On_PopulateHubOptions;
        ModInterface.Events.PopulateStoreProducts -= On_PopulateStoreProducts;
        UnhookLocationManager();
        _harmony?.UnpatchSelf();
        RogueSaveManager.Shutdown();
        UiAppSaveFileRogueButtonPatch.Shutdown();
    }

    private void LoadAssets()
    {
        var bundlePath = Path.Combine(ROOT_DIR, ASSET_BUNDLE_NAME);
        if (!File.Exists(bundlePath))
        {
            ModInterface.Log.Warning($"RogueDate: AssetBundle not found at '{bundlePath}'.");
            return;
        }

        ModInterface.Log.Message($"Loading AssetBundle '{ASSET_BUNDLE_NAME}'...");
        _assetBundle = ModAssetCatalog.GetOrLoadBundle(bundlePath);
        if (_assetBundle == null)
        {
            ModInterface.Log.Error($"RogueDate: Failed to load AssetBundle from '{bundlePath}'.");
            return;
        }

        _holodeckBgSprite = _assetBundle.LoadAsset<Sprite>(HOLODECK_BG_ASSET_NAME);
        if (_holodeckBgSprite == null)
        {
            ModInterface.Log.Warning($"RogueDate: Sprite '{HOLODECK_BG_ASSET_NAME}' not found in '{ASSET_BUNDLE_NAME}'.");
        }

        _hologramMaterial = _assetBundle.LoadAsset<Material>(HOLOGRAM_MATERIAL_NAME);
        if (_hologramMaterial == null)
        {
            ModInterface.Log.Warning($"RogueDate: Material '{HOLOGRAM_MATERIAL_NAME}' not found in '{ASSET_BUNDLE_NAME}'.");
        }

        _hologramShader = _assetBundle.LoadAsset<Shader>(HOLOGRAM_SHADER_NAME) ?? Shader.Find("UI/Hologram");
        if (_hologramMaterial != null
            && (_hologramMaterial.shader == null || _hologramMaterial.shader.name == "Standard")
            && _hologramShader != null)
        {
            _hologramMaterial.shader = _hologramShader;
        }

        _hologramOpenSfxClip = _assetBundle.LoadAsset<AudioClip>(HOLOGRAM_OPEN_SFX_ASSET_NAME);
        if (_hologramOpenSfxClip == null)
        {
            ModInterface.Log.Warning($"RogueDate: AudioClip '{HOLOGRAM_OPEN_SFX_ASSET_NAME}' not found in '{ASSET_BUNDLE_NAME}'.");
        }

        _hologramCloseSfxClip = _assetBundle.LoadAsset<AudioClip>(HOLOGRAM_CLOSE_SFX_ASSET_NAME);
        if (_hologramCloseSfxClip == null)
        {
            ModInterface.Log.Warning($"RogueDate: AudioClip '{HOLOGRAM_CLOSE_SFX_ASSET_NAME}' not found in '{ASSET_BUNDLE_NAME}'.");
        }

        ModInterface.Log.Message("RogueDate: AssetBundle resources loaded.");
    }

    private void On_PreDataMods()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;

        ModInterface.Log.Message("RogueDate: Registering game states, puzzle states, items, ailments, and cutscenes...");
        ModInterface.DataMod.AddData(GameStateIds.Holodeck, new GameStateHolodeck.Factory());
        ModInterface.DataMod.AddData(GameStateIds.RogueRound, new GameStateRogueRound.Factory());

        ModInterface.DataMod.AddData(PuzzleStateIds.RogueSingle, new PuzzleStateRogueSingle.Factory());
        ModInterface.DataMod.AddData(PuzzleStateIds.RogueDouble, new PuzzleStateRogueDouble.Factory());
        ModInterface.DataMod.AddData(PuzzleStateIds.RogueBoss, new PuzzleStateRogueBoss.Factory());

        MinimalismAilment.Register();
        HighMaintenanceAilment.Register();
        StageFrightAilment.Register();
        RogueItemRegistry.RegisterAll();
        NeutralAffectionTokenRegistry.Register();
        CelesteIntroCutscene.Register();
        BossGauntletCutscenes.Register();

        var bgSpriteInfo = _holodeckBgSprite != null
            ? new SpriteInfoSprite(_holodeckBgSprite)
            : (Hp2BaseMod.GameDataInfo.Interface.IGameDefinitionInfo<Sprite>)new SpriteInfoInternal("loc_bg_hub_room_3");

        ModInterface.DataMod.AddDataMod(new LocationDataMod(Locations.Holodeck, InsertStyle.replace)
        {
            LocationName = "The Holodeck",
            BgMusic = new AudioKlipInfo
            {
                AudioClipInfo = new AudioClipInfo
                {
                    IsExternal = false,
                    Path = "bgm_hotel_room"
                },
                Volume = 0.8f
            },
            Backgrounds = [bgSpriteInfo, bgSpriteInfo],
            StaticBackground = true,
            AllowSim = false,
            AllowNormal = false,
            AllowNonStop = false,
        });
    }

    private void On_PostDataMods()
    {
        ModInterface.Events.PostDataMods -= On_PostDataMods;
        RogueItemRegistry.EnforceBaseGameIsolation();
        NeutralAffectionTokenRegistry.PostDataInit();
    }

    private void On_PopulateStoreProducts(StoreProductsPopulateArgs args)
    {
        // When both RogueDate and SingleDate are installed, Celeste is met via the RogueDate cutscene
        // instead of purchasing HuniePopUltimate's Weird Thing from the vanilla store.
        if (args?.ItemCategories == null || ExternalIds.SingleDateSourceId < 0 || ExternalIds.HpuSourceId < 0)
        {
            return;
        }

        var weirdThingId = new RelativeId(ExternalIds.HpuSourceId, 0);
        args.ItemCategories.Remove(weirdThingId);
        foreach (var category in args.ItemCategories.Values)
        {
            category?.Pool?.RemoveAll(entry => entry.Value?.Core?.ModId() == weirdThingId);
        }
    }

    private void On_LocationManagerReady(LocationManager locationManager)
    {
        UnhookLocationManager();
        _hookedLocationManager = locationManager;
        if (_hookedLocationManager == null) return;

        var exp = _hookedLocationManager.GetExpansion();
        exp.PreLocationArrive += On_LocationPreArrive;
        exp.ArrivalCompleted += On_LocationArrivalCompleted;
    }

    private void UnhookLocationManager()
    {
        if (_hookedLocationManager == null) return;
        var exp = _hookedLocationManager.GetExpansion();
        exp.PreLocationArrive -= On_LocationPreArrive;
        exp.ArrivalCompleted -= On_LocationArrivalCompleted;
        _hookedLocationManager = null;
    }

    private void On_LocationPreArrive(LocationArriveArgs args)
    {
        _pendingIntroOnHubArrival = false;
        if (args == null) return;

        // Only activate after leaving another location and arriving at the Hub (not when loading a save file directly into the Hub).
        if (args.initialArrive || args.previousLocationDef == null || args.previousLocationDef.ModId() == LocationId.HotelRoom) return;
        if (ModInterface.GameState.CurrentState is not GameStateHub) return;

        var playerFile = Game.Persistence?.playerFile;
        if (playerFile == null) return;

        var unlockedByStory = UnlockBeforePostGame.Value
            || playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_COMPLETE;
        if (!unlockedByStory) return;

        if (!RogueSaveManager.CurrentProfile.IntroCutsceneSeen)
        {
            _pendingIntroOnHubArrival = true;
        }
    }

    private void On_LocationArrivalCompleted(ArrivalCompletedArgs args)
    {
        if (!_pendingIntroOnHubArrival || args == null) return;
        _pendingIntroOnHubArrival = false;

        if (args.ArrivalCutscene != null) return;

        var introCutscene = ModInterface.GameData?.GetCutscene(Cutscenes.CelesteIntro);
        if (introCutscene != null)
        {
            args.ArrivalCutscene = introCutscene;
        }
    }

    private void On_PopulateHubOptions(PopulateHubOptionsArgs args)
    {
        if (args == null) return;

        var playerFile = Game.Persistence?.playerFile;
        if (playerFile == null) return;

        var unlockedByStory = UnlockBeforePostGame.Value
            || playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_COMPLETE;
        if (!unlockedByStory) return;

        var profile = RogueSaveManager.CurrentProfile;
        if (!profile.IntroCutsceneSeen) return;

        var holodeckLoc = ModInterface.GameData?.GetLocation(Locations.Holodeck);
        if (holodeckLoc == null) return;

        args.AddOption(
            label: "The Holodeck",
            onSelected: ctx => ctx.Depart(new GameStateHolodeck.Payload(), holodeckLoc),
            order: 5,
            hideHubStageOnOpen: false,
            playValedictionOnDepart: true);
    }
}
