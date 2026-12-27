using System.IO;
using BepInEx;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using RogueDate.Ids;
using UnityEngine;

namespace RogueDate;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(ExternalIds.BaseModGuid, "1.0.3")]
[BepInDependency(ExternalIds.HuniePopUltimateGuid)]
public partial class Plugin : Hp2BaseModPlugin
{
    private const string AssetBundleName = "roguedate_assetbundle";
    private const string HolodeckBgAssetName = "loc_bg_roguehub_holodeck_0";
    private const string HologramMaterialName = "HologramMat";
    private const string HologramShaderName = "Hologram";

    public static readonly string RootDir = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);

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

        LoadAssets();

        ModInterface.Events.PreDataMods += On_PreDataMods;
        ModInterface.Events.PopulateHubOptions += On_PopulateHubOptions;
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;
        ModInterface.Events.PopulateHubOptions -= On_PopulateHubOptions;
    }

    private void LoadAssets()
    {
        var bundlePath = Path.Combine(RootDir, AssetBundleName);
        if (!File.Exists(bundlePath))
        {
            ModInterface.Log.Warning($"RogueDate: AssetBundle not found at '{bundlePath}'.");
            return;
        }

        _assetBundle = AssetBundle.LoadFromFile(bundlePath);
        if (_assetBundle == null)
        {
            ModInterface.Log.Error($"RogueDate: Failed to load AssetBundle from '{bundlePath}'.");
            return;
        }

        _holodeckBgSprite = _assetBundle.LoadAsset<Sprite>(HolodeckBgAssetName);
        if (_holodeckBgSprite == null)
        {
            ModInterface.Log.Warning($"RogueDate: Sprite '{HolodeckBgAssetName}' not found in '{AssetBundleName}'.");
        }

        _hologramMaterial = _assetBundle.LoadAsset<Material>(HologramMaterialName);
        if (_hologramMaterial == null)
        {
            ModInterface.Log.Warning($"RogueDate: Material '{HologramMaterialName}' not found in '{AssetBundleName}'.");
        }

        _hologramShader = _assetBundle.LoadAsset<Shader>(HologramShaderName) ?? Shader.Find("UI/Hologram");
        if (_hologramMaterial != null
            && (_hologramMaterial.shader == null || _hologramMaterial.shader.name == "Standard")
            && _hologramShader != null)
        {
            _hologramMaterial.shader = _hologramShader;
        }
    }

    private void On_PreDataMods()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;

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
