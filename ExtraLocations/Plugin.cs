using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Locations;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Utility;

namespace ExtraLocations;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
[BepInDependency("OSK.BepInEx.Hp2BaseModTweaks", BepInDependency.DependencyFlags.SoftDependency)]
public partial class Plugin : Hp2BaseModPlugin
{
    public static ConfigEntry<string> ConfigDac => _configDac;
    private static ConfigEntry<string> _configDac;

    public static ConfigEntry<string> ConfigOst => _configOst;
    private static ConfigEntry<string> _configOst;

    public static new int ModId => _instance != null ? ((Hp2BaseModPlugin)_instance).ModId : -1;

    private static Plugin _instance;

    private string _rootDir;
    private string _imagesDir;
    private string _locationsDir;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        _instance = this;
        base.Awake();

        _rootDir = Path.GetDirectoryName(Info.Location) ?? Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
        _imagesDir = Path.Combine(_rootDir, "images");
        _locationsDir = Path.Combine(_rootDir, "Locations");

        _configDac = Config.Bind(CONFIG_GENERAL,
            "DigitalArtCollectionDir",
            Path.Combine(Paths.PluginPath, "..", "..", "Digital Art Collection"),
            "Directory containing the HuniePop 2 Digital Art Collection Dlc");

        _configOst = Config.Bind(CONFIG_GENERAL,
            "DoubleDateOstDir",
            Path.Combine(Paths.PluginPath, "..", "..", "..", "..", "music", "HuniePop 2 - Double Date OST", "WAV"),
            "Directory containing the HuniePop 2 OST");

        ModInterface.Events.PreDataMods += OnPreDataMods;
    }

    protected override void OnLoading()
    {
        ModInterface.Log.Message("Registering credits...");
        ModInterface.RegisterCredits(TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "CreditsLogo.png"), true), [
            (
                TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "onesuchKeeper_credits_dev.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "onesuchKeeper_credits_dev_over.png"), true),
                "https://linktr.ee/onesuchkeeper"
            ),
        ]);
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= OnPreDataMods;
    }

    private void OnPreDataMods()
    {
        if (!Directory.Exists(_locationsDir))
        {
            ModInterface.Log.Warning($"ExtraLocations: Locations directory not found at '{_locationsDir}'.");
            return;
        }

        var hasDac = !string.IsNullOrWhiteSpace(_configDac.Value) && Directory.Exists(_configDac.Value);
        var hasOst = !string.IsNullOrWhiteSpace(_configOst.Value) && Directory.Exists(_configOst.Value);

        ModInterface.Log.Message($"ExtraLocations: Loading location JSONs (DAC={(hasDac ? "found" : "missing")}, OST={(hasOst ? "found" : "missing")})...");

        var pathResolver = new PathTokenResolver()
            .WithRoot("dac", () => hasDac ? _configDac.Value : null)
            .WithRoot("ost", () => hasOst ? _configOst.Value : null);

        var loadedCount = 0;
        foreach (var file in Directory.GetFiles(_locationsDir, "*.json", SearchOption.AllDirectories))
        {
            if (!hasDac && string.Equals(Path.GetFileName(file), "HiddenWaterfall.json", StringComparison.OrdinalIgnoreCase))
            {
                ModInterface.Log.Message("ExtraLocations: Skipping HiddenWaterfall.json (Digital Art Collection not found).");
                continue;
            }

            if (LocationJson.LoadFromFile(file, pathResolver))
            {
                loadedCount++;
            }
        }

        ModInterface.Log.Message($"ExtraLocations: Loaded {loadedCount} location(s).");
    }
}
