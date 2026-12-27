using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Girls;
using Hp2BaseMod.Utility;

namespace ExpandedWardrobe;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
[BepInDependency("OSK.BepInEx.Hp2BaseModTweaks", BepInDependency.DependencyFlags.SoftDependency)]
internal partial class Plugin : Hp2BaseModPlugin
{
    private const string CONFIG_CAT_STYLES = "styles";

    public static ConfigEntry<bool> AbiaStyles => _abiaStyles;
    private static ConfigEntry<bool> _abiaStyles;

    public static ConfigEntry<bool> AshleyStyles => _ashleyStyles;
    private static ConfigEntry<bool> _ashleyStyles;

    public static ConfigEntry<bool> BrookeStyles => _brookeStyles;
    private static ConfigEntry<bool> _brookeStyles;

    public static ConfigEntry<bool> CandaceStyles => _candaceStyles;
    private static ConfigEntry<bool> _candaceStyles;

    public static ConfigEntry<bool> JessieStyles => _jessieStyles;
    private static ConfigEntry<bool> _jessieStyles;

    public static ConfigEntry<bool> JewnStyles => _jewnStyles;
    private static ConfigEntry<bool> _jewnStyles;

    public static ConfigEntry<bool> KyuStyles => _kyuStyles;
    private static ConfigEntry<bool> _kyuStyles;

    public static ConfigEntry<bool> LailaniStyles => _lailaniStyles;
    private static ConfigEntry<bool> _lailaniStyles;

    public static ConfigEntry<bool> LillianStyles => _lillianStyles;
    private static ConfigEntry<bool> _lillianStyles;

    public static ConfigEntry<bool> LolaStyles => _lolaStyles;
    private static ConfigEntry<bool> _lolaStyles;

    public static ConfigEntry<bool> MoxieStyles => _moxieStyles;
    private static ConfigEntry<bool> _moxieStyles;

    public static ConfigEntry<bool> NoraStyles => _noraStyles;
    private static ConfigEntry<bool> _noraStyles;

    public static ConfigEntry<bool> PollyStyles => _pollyStyles;
    private static ConfigEntry<bool> _pollyStyles;

    public static ConfigEntry<bool> SarahStyles => _sarahStyles;
    private static ConfigEntry<bool> _sarahStyles;

    public static ConfigEntry<bool> ZoeyStyles => _zoeyStyles;
    private static ConfigEntry<bool> _zoeyStyles;

    public static ConfigEntry<bool> UnlockAll => _unlockAll;
    private static ConfigEntry<bool> _unlockAll;

    public static new int ModId => _instance != null ? ((Hp2BaseModPlugin)_instance).ModId : -1;

    private static Plugin _instance;

    private string _rootDir;
    private string _imagesDir;
    private string _girlsDir;
    private List<(ConfigEntry<bool> toggle, string fileName)> _girlStyleFiles;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        _instance = this;
        base.Awake();

        _rootDir = Path.GetDirectoryName(Info.Location) ?? Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
        _imagesDir = Path.Combine(_rootDir, "images");
        _girlsDir = Path.Combine(_rootDir, "Girls");

        _abiaStyles = Config.Bind(CONFIG_CAT_STYLES, "Abia Styles", true, "If all Abia's styles should be added.");
        _ashleyStyles = Config.Bind(CONFIG_CAT_STYLES, "Ashley Styles", true, "If all Ashley's styles should be added.");
        _brookeStyles = Config.Bind(CONFIG_CAT_STYLES, "Brooke Styles", true, "If all Brooke's styles should be added.");
        _candaceStyles = Config.Bind(CONFIG_CAT_STYLES, "Candace Styles", true, "If all Candace's styles should be added.");
        _jessieStyles = Config.Bind(CONFIG_CAT_STYLES, "Jessie Styles", true, "If all Jessie's styles should be added.");
        _jewnStyles = Config.Bind(CONFIG_CAT_STYLES, "Jewn Styles", true, "If all Jewn's styles should be added.");
        _kyuStyles = Config.Bind(CONFIG_CAT_STYLES, "Kyu Styles", true, "If all Kyu's styles should be added.");
        _lailaniStyles = Config.Bind(CONFIG_CAT_STYLES, "Lailani Styles", true, "If all Lailani's styles should be added.");
        _lillianStyles = Config.Bind(CONFIG_CAT_STYLES, "Lillian Styles", true, "If all Lillian's styles should be added.");
        _lolaStyles = Config.Bind(CONFIG_CAT_STYLES, "Lola Styles", true, "If all Lola's styles should be added.");
        _moxieStyles = Config.Bind(CONFIG_CAT_STYLES, "Moxie Styles", true, "If all Moxie's styles should be added.");
        _noraStyles = Config.Bind(CONFIG_CAT_STYLES, "Nora Styles", true, "If all Nora's styles should be added.");
        _pollyStyles = Config.Bind(CONFIG_CAT_STYLES, "Polly Styles", true, "If all Polly's styles should be added.");
        _sarahStyles = Config.Bind(CONFIG_CAT_STYLES, "Sarah Styles", true, "If all Sarah's styles should be added.");
        _zoeyStyles = Config.Bind(CONFIG_CAT_STYLES, "Zoey Styles", true, "If all Zoey's styles should be added.");

        _unlockAll = Config.Bind(Hp2BaseModPlugin.CONFIG_GENERAL, "Unlock All Styles", true, "If all expanded wardrobe outfits and hairstyles should be automatically unlocked.");

        _girlStyleFiles =
        [
            (_abiaStyles, "Abia.json"),
            (_ashleyStyles, "Ashley.json"),
            (_brookeStyles, "Brooke.json"),
            (_candaceStyles, "Candace.json"),
            (_jessieStyles, "Jessie.json"),
            (_jewnStyles, "Jewn.json"),
            (_kyuStyles, "Kyu.json"),
            (_lailaniStyles, "Lailani.json"),
            (_lillianStyles, "Lillian.json"),
            (_lolaStyles, "Lola.json"),
            (_moxieStyles, "Moxie.json"),
            (_noraStyles, "Nora.json"),
            (_pollyStyles, "Polly.json"),
            (_sarahStyles, "Sarah.json"),
            (_zoeyStyles, "Zoey.json"),
        ];

        ModInterface.Events.PreDataMods += OnPreDataMods;
        ModInterface.Events.PreLoadPlayerFile += On_PreLoadPlayerFile;
    }

    protected override void OnLoading()
    {
        ModInterface.Log.Message("Registering credits...");
        ModInterface.RegisterCredits(TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "CreditsLogo.png"), true), [
            (
                TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "ScallyCapFan_credits.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "ScallyCapFan_credits_over.png"), true),
                "https://www.reddit.com/user/scallycapfan/"
            ),
            (
                TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "onesuchKeeper_credits_art.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(_imagesDir, "onesuchKeeper_credits_art_over.png"), true),
                "https://linktr.ee/onesuchkeeper"
            ),
        ]);
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= OnPreDataMods;
        ModInterface.Events.PreLoadPlayerFile -= On_PreLoadPlayerFile;
    }

    private void OnPreDataMods()
    {
        ModInterface.Log.Message("ExpandedWardrobe: Loading girl wardrobe files...");
        var loadedCount = 0;
        var skippedCount = 0;

        foreach (var (toggle, fileName) in _girlStyleFiles)
        {
            if (toggle.Value)
            {
                GirlFileManager.LoadFromFile(Path.Combine(_girlsDir, fileName));
                loadedCount++;
            }
            else
            {
                skippedCount++;
            }
        }

        ModInterface.Log.Message($"ExpandedWardrobe: Loaded {loadedCount} girl style file(s) ({skippedCount} disabled in config).");
    }

    // unlock all expanded wardrobe styles
    private void On_PreLoadPlayerFile(PlayerFile file)
    {
        if (_unlockAll.Value)
        {
            foreach (var fileGirl in file.girls)
            {
                var expansion = fileGirl.girlDefinition.GetExpansion();

                foreach (var outfitId in expansion.OutfitLookup.Ids.Where(x => x.SourceId == ModId))
                {
                    fileGirl.UnlockOutfit(expansion.OutfitLookup[outfitId]);
                }

                foreach (var hairstyleId in expansion.HairstyleLookup.Ids.Where(x => x.SourceId == ModId))
                {
                    fileGirl.UnlockHairstyle(expansion.HairstyleLookup[hairstyleId]);
                }
            }
        }
    }
}
