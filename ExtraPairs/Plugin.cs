using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using ExtraPairs.Baggages;
using ExtraPairs.Cutscenes;
using ExtraPairs.Pair;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Cutscenes;

namespace ExtraPairs;

/// <summary>
/// ExtraPairs plugin entry point adding the Tiffany x Audrey pairing, cutscenes, and baggages.
/// </summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("OSK.BepInEx.HuniePopUltimate", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("OSK.BepInEx.SingleDate", BepInDependency.DependencyFlags.SoftDependency)]
public partial class Plugin : Hp2BaseModPlugin
{
    public const string SINGLE_DATE_GUID = "OSK.BepInEx.SingleDate";

    public static new int ModId => _instance != null ? ((Hp2BaseModPlugin)_instance).ModId : -1;

    public static bool HasSingleDate { get; private set; }

    public static ConfigEntry<bool> RestrictToHpuLocationsBeforeMeeting { get; private set; }
    public static ConfigEntry<bool> EnablePairMeetingRequirements { get; private set; }

    private static Plugin _instance;

    private AssetLoader _assets;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        _instance = this;
        base.Awake();

        HasSingleDate = Chainloader.PluginInfos.ContainsKey(SINGLE_DATE_GUID);

        RestrictToHpuLocationsBeforeMeeting = Config.Bind(
            CONFIG_GENERAL,
            "RestrictToHpuLocationsBeforeMeeting",
            true,
            "When true, Tiffany and Audrey only appear at HuniePop Ultimate sim and date locations until their pair is met (excluding the pair's meeting at the Airport).");

        EnablePairMeetingRequirements = Config.Bind(
            CONFIG_GENERAL,
            "EnablePairMeetingRequirements",
            true,
            "When true and SingleDate is installed, the Tiffany x Audrey pair only unlocks after going on a single-date with Tiffany and reaching lovers with Audrey.");

        ModInterface.Events.PreDataMods += OnPreDataMods;
        TiffanyAudreyCutscenes.Initialize();
        LocationAndSingleDateGating.Initialize();
    }

    protected override void OnLoading()
    {
        _assets = new AssetLoader(this);
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= OnPreDataMods;
        TiffanyAudreyCutscenes.Cleanup();
        LocationAndSingleDateGating.Cleanup();
    }

    private void OnPreDataMods()
    {
        ModInterface.Log.Message("ExtraPairs: Registering Tiffany & Audrey baggages and dialog triggers...");
        BaggageRegistrar.RegisterDataMods(_assets);

        ModInterface.Log.Message("ExtraPairs: Loading cutscenes...");
        var cutscenesDir = Path.Combine(Path.GetDirectoryName(Info.Location) ?? string.Empty, "Cutscenes");
        CutsceneFileManager.LoadFromDirectory(cutscenesDir);

        ModInterface.Log.Message("ExtraPairs: Registering Tiffany x Audrey photo and pair...");
        TiffanyAudreyRegistrar.RegisterDataMods(_assets);
    }
}
