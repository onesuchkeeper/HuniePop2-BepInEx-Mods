using DataLoader.CustomDate;
using DataLoader.GameData.Metadata;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using DataLoader.Cutscenes.Registry;
using DataLoader.Ui.RenderSteps;
using Hp2BaseMod.JsonData.Abilities;
using Hp2BaseMod.JsonData.Ailments;
using Hp2BaseMod.JsonData.Codes;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.JsonData.DialogTriggers;
using Hp2BaseMod.JsonData.Dlcs;
using Hp2BaseMod.JsonData.Energy;
using Hp2BaseMod.JsonData.GirlPairs;
using Hp2BaseMod.JsonData.Girls;
using Hp2BaseMod.JsonData.Items;
using Hp2BaseMod.JsonData.Locations;
using Hp2BaseMod.JsonData.Photos;
using Hp2BaseMod.JsonData.Questions;
using Hp2BaseMod.JsonData.Tokens;
using DataLoader.Ui;
using Hp2BaseMod;

namespace DataLoader;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
public partial class Plugin : Hp2BaseModPlugin
{
    public static string RootDir => Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
    public static string OverridesRootDir => Path.Combine(Paths.ConfigPath, MyPluginInfo.PLUGIN_NAME);

    public static string RootMetadataPath => Path.Combine(RootDir, "metadata.json");
    public static string OverridesMetadataPath => Path.Combine(OverridesRootDir, "metadata.json");

    public static string CutscenesDir => Path.Combine(RootDir, "Cutscenes");
    public static string OverridesCutscenesDir => Path.Combine(OverridesRootDir, "Cutscenes");
    public static string GirlsDir => Path.Combine(RootDir, "Girls");
    public static string OverridesGirlsDir => Path.Combine(OverridesRootDir, "Girls");
    public static string AbilitiesDir => Path.Combine(RootDir, "Abilities");
    public static string OverridesAbilitiesDir => Path.Combine(OverridesRootDir, "Abilities");
    public static string AilmentsDir => Path.Combine(RootDir, "Ailments");
    public static string OverridesAilmentsDir => Path.Combine(OverridesRootDir, "Ailments");
    public static string CodesDir => Path.Combine(RootDir, "Codes");
    public static string OverridesCodesDir => Path.Combine(OverridesRootDir, "Codes");
    public static string DialogTriggersDir => Path.Combine(RootDir, "DialogTriggers");
    public static string OverridesDialogTriggersDir => Path.Combine(OverridesRootDir, "DialogTriggers");
    public static string DlcsDir => Path.Combine(RootDir, "DLCs");
    public static string OverridesDlcsDir => Path.Combine(OverridesRootDir, "DLCs");
    public static string EnergyDir => Path.Combine(RootDir, "Energy");
    public static string OverridesEnergyDir => Path.Combine(OverridesRootDir, "Energy");
    public static string QuestionsDir => Path.Combine(RootDir, "Questions");
    public static string OverridesQuestionsDir => Path.Combine(OverridesRootDir, "Questions");
    public static string GirlPairsDir => Path.Combine(RootDir, "GirlPairs");
    public static string OverridesGirlPairsDir => Path.Combine(OverridesRootDir, "GirlPairs");
    public static string ItemsDir => Path.Combine(RootDir, "Items");
    public static string OverridesItemsDir => Path.Combine(OverridesRootDir, "Items");
    public static string LocationsDir => Path.Combine(RootDir, "Locations");
    public static string OverridesLocationsDir => Path.Combine(OverridesRootDir, "Locations");
    public static string PhotosDir => Path.Combine(RootDir, "Photos");
    public static string OverridesPhotosDir => Path.Combine(OverridesRootDir, "Photos");
    public static string TokensDir => Path.Combine(RootDir, "Tokens");
    public static string OverridesTokensDir => Path.Combine(OverridesRootDir, "Tokens");

    public static ConfigEntry<bool> HideDeveloperUi => _hideDeveloperUi;
    private static ConfigEntry<bool> _hideDeveloperUi;

    internal static bool? DeveloperUiHiddenOverride { get; set; }
    internal static bool IsDeveloperUiHidden => DeveloperUiHiddenOverride ?? (_hideDeveloperUi?.Value == true);

    public static CutsceneStepRegistry StepRegistry { get; private set; }
    public static TextureRenderStepUiRegistry RenderStepUiRegistry { get; private set; }

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        base.Awake();

        _hideDeveloperUi = Config.Bind(
            CONFIG_GENERAL,
            nameof(HideDeveloperUi),
            false,
            "If true, hides developer UI elements (the GameData editors dropdown on the title screen and the Custom Date button in the hub).");

        StepRegistry = BuiltInStepDescriptors.CreateDefaultRegistry();
        RenderStepUiRegistry = TextureRenderStepUiRegistry.CreateDefault();

        CustomDateSession.CustomDatePuzzleStateId = new RelativeId(ModId, 0);

        ModInterface.Events.TitleCanvasReady += TitleScreenEditorMenuHandler.OnTitleCanvasReady;
        ModInterface.Events.PopulateHubOptions += HubCustomDateOptionHandler.OnPopulateHubOptions;
    }

    protected override void OnLoading()
    {
        ModInterface.Log.Message("DataLoader: Preparing content directories...");
        string[] dirs =
        {
            CutscenesDir, OverridesCutscenesDir,
            GirlsDir, OverridesGirlsDir,
            AbilitiesDir, OverridesAbilitiesDir,
            AilmentsDir, OverridesAilmentsDir,
            CodesDir, OverridesCodesDir,
            DialogTriggersDir, OverridesDialogTriggersDir,
            DlcsDir, OverridesDlcsDir,
            EnergyDir, OverridesEnergyDir,
            QuestionsDir, OverridesQuestionsDir,
            GirlPairsDir, OverridesGirlPairsDir,
            ItemsDir, OverridesItemsDir,
            LocationsDir, OverridesLocationsDir,
            PhotosDir, OverridesPhotosDir,
            TokensDir, OverridesTokensDir
        };
        foreach (var d in dirs)
        {
            Directory.CreateDirectory(d);
        }

        ModInterface.Log.Message("DataLoader: Loading mod metadata and rescanning asset catalog...");
        ModMetadataManager.LoadFromFileIfExists(RootMetadataPath);
        ModMetadataManager.LoadFromFileIfExists(OverridesMetadataPath);
        ModMetadataManager.RescanCatalog();

        // Register base dependencies first (DLCs, Codes, Energy, Tokens, Abilities, Ailments, Items, Locations, Questions, Girls, Photos, GirlPairs, Cutscenes, DialogTriggers)
        ModInterface.Log.Message("DataLoader: Loading core JSON definitions (DLCs, Codes, Energy, Tokens, Abilities, Ailments)...");
        DlcJson.LoadFromDirectory(DlcsDir);
        DlcJson.LoadFromDirectory(OverridesDlcsDir);
        CodeJson.LoadFromDirectory(CodesDir);
        CodeJson.LoadFromDirectory(OverridesCodesDir);
        EnergyJson.LoadFromDirectory(EnergyDir);
        EnergyJson.LoadFromDirectory(OverridesEnergyDir);
        TokenJson.LoadFromDirectory(TokensDir);
        TokenJson.LoadFromDirectory(OverridesTokensDir);
        AbilityJson.LoadFromDirectory(AbilitiesDir);
        AbilityJson.LoadFromDirectory(OverridesAbilitiesDir);
        AilmentJson.LoadFromDirectory(AilmentsDir);
        AilmentJson.LoadFromDirectory(OverridesAilmentsDir);

        ModInterface.Log.Message("DataLoader: Loading world & character JSON definitions (Items, Locations, Questions, Girls, Photos, GirlPairs)...");
        ItemJson.LoadFromDirectory(ItemsDir);
        ItemJson.LoadFromDirectory(OverridesItemsDir);
        LocationJson.LoadFromDirectory(LocationsDir);
        LocationJson.LoadFromDirectory(OverridesLocationsDir);
        FavQuestionJson.LoadFromDirectory(QuestionsDir);
        FavQuestionJson.LoadFromDirectory(OverridesQuestionsDir);
        GirlFileManager.LoadFromDirectory(GirlsDir);
        GirlFileManager.LoadFromDirectory(OverridesGirlsDir);
        PhotoJson.LoadFromDirectory(PhotosDir);
        PhotoJson.LoadFromDirectory(OverridesPhotosDir);
        GirlPairJson.LoadFromDirectory(GirlPairsDir);
        GirlPairJson.LoadFromDirectory(OverridesGirlPairsDir);

        ModInterface.Log.Message("DataLoader: Loading cutscene & dialog trigger JSON definitions...");
        CutsceneFileManager.LoadFromDirectory(CutscenesDir);
        CutsceneFileManager.LoadFromDirectory(OverridesCutscenesDir);
        DialogTriggerJson.LoadFromDirectory(DialogTriggersDir);
        DialogTriggerJson.LoadFromDirectory(OverridesDialogTriggersDir);

        ModInterface.Log.Message("DataLoader: Registering Custom Date puzzle state...");
        ModInterface.DataMod.AddData(
            CustomDateSession.CustomDatePuzzleStateId,
            new CustomDatePuzzleState.Factory(),
            new PuzzleTypeDescriptor
            {
                Name = "Custom Date",
                Description = "Custom date with any 2 characters, baggage, inventory items, and rule overrides.",
                InputRequirement = PuzzleInputRequirement.TwoGirls
            });
    }

    private void OnDestroy()
    {
        ModInterface.Events.TitleCanvasReady -= TitleScreenEditorMenuHandler.OnTitleCanvasReady;
        ModInterface.Events.PopulateHubOptions -= HubCustomDateOptionHandler.OnPopulateHubOptions;
    }
}
