using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using ExtraPairs.Baggages;
using ExtraPairs.Pair;
using HarmonyLib;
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
public class Plugin : BaseUnityPlugin
{
    public const string SingleDateGuid = "OSK.BepInEx.SingleDate";

    private static int _modId = -1;
    public static int ModId => _modId;

    public static bool HasSingleDate { get; private set; }

    public static ConfigEntry<bool> RestrictToHpuLocationsBeforeMeeting { get; private set; }
    public static ConfigEntry<bool> EnablePairMeetingRequirements { get; private set; }

    private AssetLoader _assets;
    private Harmony _harmony;

    private void Awake()
    {
        _modId = ModInterface.GetSourceId(MyPluginInfo.PLUGIN_GUID);
        HasSingleDate = Chainloader.PluginInfos.ContainsKey(SingleDateGuid);

        RestrictToHpuLocationsBeforeMeeting = Config.Bind(
            "General",
            "RestrictToHpuLocationsBeforeMeeting",
            true,
            "When true, Tiffany and Audrey only appear at HuniePop Ultimate sim and date locations until their pair is met (excluding the pair's meeting at the Airport).");

        EnablePairMeetingRequirements = Config.Bind(
            "General",
            "EnablePairMeetingRequirements",
            true,
            "When true and SingleDate is installed, the Tiffany x Audrey pair only unlocks after going on a single-date with Tiffany and reaching lovers with Audrey.");

        _assets = new AssetLoader(this);

        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll();

        ModInterface.Events.PreDataMods += OnPreDataMods;
        LocationAndSingleDateGating.Initialize();
    }

    private void OnPreDataMods()
    {
        BaggageRegistrar.RegisterDataMods(_assets);

        var cutscenesDir = Path.Combine(Path.GetDirectoryName(Info.Location) ?? string.Empty, "Cutscenes");
        CutsceneFileManager.LoadFromDirectory(cutscenesDir);

        TiffanyAudreyRegistrar.RegisterDataMods(_assets);
    }
}
