using System.IO;
using BepInEx;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Utility;
using RogueDate.Ids;
using UnityEngine;

namespace RogueDate;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(ExternalIds.BaseModGuid, "1.0.3")]
[BepInDependency(ExternalIds.HuniePopUltimateGuid)]
public partial class Plugin : Hp2BaseModPlugin
{
    private const string ASSET_BUNDLE_NAME = "roguedate_assetbundle";
    private const string HOLODECK_BG_ASSET_NAME = "loc_bg_roguehub_holodeck_0";
    private const string HOLOGRAM_MATERIAL_NAME = "HologramMat";
    private const string HOLOGRAM_SHADER_NAME = "Hologram";

    public static readonly string ROOT_DIR = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);

    public static new int ModId => ((Hp2BaseModPlugin)_instance).ModId;

    public static Material HologramMaterial => _instance._hologramMaterial;
    public static Shader HologramShader => _instance._hologramShader;
    public static AssetBundle AssetBundle => _instance._assetBundle;

    private static Plugin _instance;

    private AssetBundle _assetBundle;
    private Material _hologramMaterial;
    private Shader _hologramShader;
    private Sprite _holodeckBgSprite;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        _instance = this;
        base.Awake();

        ModInterface.Events.PreDataMods += On_PreDataMods;
        ModInterface.Events.PopulateHubOptions += On_PopulateHubOptions;
    }

    protected override void OnLoading()
    {
        LoadAssets();
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;
        ModInterface.Events.PopulateHubOptions -= On_PopulateHubOptions;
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

        ModInterface.Log.Message("RogueDate: AssetBundle resources loaded.");
    }

    private void On_PreDataMods()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;

        ModInterface.Log.Message("RogueDate: Registering Holodeck game state and location...");
        ModInterface.DataMod.AddData(GameStateIds.Holodeck, new GameStateHolodeck.Factory());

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

    private void On_PopulateHubOptions(PopulateHubOptionsArgs args)
    {
        if (args == null) return;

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
