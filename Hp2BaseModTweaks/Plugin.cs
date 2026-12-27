using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.JsonData.Codes;
using Hp2BaseMod.JsonData.Items;
using Hp2BaseMod.Utility;
using Newtonsoft.Json;
using UnityEngine;

namespace Hp2BaseModTweaks;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
public partial class Plugin : Hp2BaseModPlugin
{
    internal static readonly string ROOT_DIR = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
    internal static readonly string IMAGES_DIR = Path.Combine(ROOT_DIR, "images");

    public static ConfigEntry<string> DigitalArtCollectionDir => _digitalArtCollectionDir;
    private static ConfigEntry<string> _digitalArtCollectionDir;

    public static ConfigEntry<bool> UseModLogo => _useModLogo;
    private static ConfigEntry<bool> _useModLogo;

    public static ConfigEntry<float> RewardSpeedMult => _rewardSpeedMult;
    private static ConfigEntry<float> _rewardSpeedMult;

    public static ConfigEntry<int> InventorySlotCount => _inventorySlotCount;
    private static ConfigEntry<int> _inventorySlotCount;

    public static ConfigEntry<int> PuzzleGridColsOverride => _puzzleGridColsOverride;
    private static ConfigEntry<int> _puzzleGridColsOverride;

    public static ConfigEntry<int> PuzzleGridRowsOverride => _puzzleGridRowsOverride;
    private static ConfigEntry<int> _puzzleGridRowsOverride;

    internal static TweaksSaveData Save => _instance._save;
    private TweaksSaveData _save;

    public static new int ModId => ((Hp2BaseModPlugin)_instance).ModId;

    private static Plugin _instance;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        _instance = this;
        base.Awake();

        Config.SaveOnConfigSet = false;

        _useModLogo = Config.Bind(Hp2BaseModPlugin.CONFIG_GENERAL, nameof(UseModLogo), true, "If the \"HuneiePop 2: Modded\" logo should be included in logo rotation. You may want to disable this if you've installed a mod with another custom logo.");
        _digitalArtCollectionDir = Config.Bind(Hp2BaseModPlugin.CONFIG_GENERAL, nameof(DigitalArtCollectionDir), Path.Combine(Paths.PluginPath, "..", "..", "Digital Art Collection"), "Directory containing the HuniePop 2 Digital Art Collection Dlc");
        _rewardSpeedMult = Config.Bind(Hp2BaseModPlugin.CONFIG_GENERAL, nameof(RewardSpeedMult), 1f, "Multiplies the speed at which you get rewards after a date (the fruit).");
        _inventorySlotCount = Config.Bind(Hp2BaseModPlugin.CONFIG_GENERAL, nameof(InventorySlotCount), PlayerFile.INVENTORY_SLOT_COUNT, "Number of player inventory slots.");
        _puzzleGridColsOverride = Config.Bind(
            Hp2BaseModPlugin.CONFIG_GENERAL,
            nameof(PuzzleGridColsOverride),
            -1,
            $"Overrides the number of columns in the puzzle grid when greater than 0. Default grid size is {PuzzleManager.GRID_COLS}x{PuzzleManager.GRID_ROWS} (8x7 for SingleDate); values <= 0 use the default.");
        _puzzleGridRowsOverride = Config.Bind(
            Hp2BaseModPlugin.CONFIG_GENERAL,
            nameof(PuzzleGridRowsOverride),
            -1,
            $"Overrides the number of rows in the puzzle grid when greater than 0. Default grid size is {PuzzleManager.GRID_COLS}x{PuzzleManager.GRID_ROWS} (8x7 for SingleDate); values <= 0 use the default.");

        ModInterface.State.RewardSpeedMult = _rewardSpeedMult.Value;
        ModInterface.State.InventorySlotCount = Math.Max(1, _inventorySlotCount.Value);
        if (_puzzleGridColsOverride.Value > 0)
        {
            ModInterface.State.PuzzleGridColsOverride = _puzzleGridColsOverride.Value;
        }
        if (_puzzleGridRowsOverride.Value > 0)
        {
            ModInterface.State.PuzzleGridRowsOverride = _puzzleGridRowsOverride.Value;
        }
        ModInterface.State.UseSpriteMeshForModdedImages = true;

        _puzzleGridColsOverride.SettingChanged += OnPuzzleGridDimensionSettingChanged;
        _puzzleGridRowsOverride.SettingChanged += OnPuzzleGridDimensionSettingChanged;

        ToggleCodeMods.InitIds(ModId);

        ModInterface.AddCommand(new SetIconCommand());
        ModInterface.AddCommand(new HubCommand());

        ModInterface.Events.RequestStyleChange += RandomizeStyles.On_RequestStyleChange;
        ModInterface.Events.PostCodeSubmitted += On_PostCodeSubmitted;

        ModInterface.Assets.RequestInternal(typeof(Sprite), Common.AllSprites());
        ModInterface.Assets.RequestInternal(typeof(AudioClip), Common.Sfx_PhoneAppButtonPressed);

        ModInterface.Events.PreDataMods += On_PreDataMods;
        ModInterface.Events.PostDataMods += On_PostDataMods;
        ModInterface.Events.PreGameSave += On_PreGameSave;
        ModInterface.Events.SaveFileReset += On_SaveFileReset;
        ModInterface.Events.PrePersistenceReset += On_PrePersistenceReset;
        ModInterface.Events.PostPersistenceReset += On_PostPersistenceReset;
        ModInterface.Events.RequestUnlockedPhotos += On_RequestUnlockedPhotos;

        RegisterUiEvents();

        ModInterface.AddCommand(new ArtCommand());
        ModInterface.Log.Message(Art.Random());
    }

    protected override void OnLoading()
    {
        UiPrefabs.Init();

        ModInterface.Log.Message("Applying puzzle grid visual overrides...");
        ApplyPuzzleGridVisuals();

        if (UiPrefabs.CreditsLogo != null
            && UiPrefabs.CreditsOneSuchKeeper != null
            && UiPrefabs.CreditsOneSuchKeeperOver != null)
        {
            ModInterface.Log.Message("Registering credits...");
            ModInterface.RegisterCredits(UiPrefabs.CreditsLogo, [
                (
                    UiPrefabs.CreditsOneSuchKeeper,
                    UiPrefabs.CreditsOneSuchKeeperOver,
                    "https://linktr.ee/onesuchkeeper"
                )
            ]);
        }

        if (_useModLogo.Value && UiPrefabs.ModLogo != null)
        {
            ModInterface.Log.Message("Registering title logo...");
            ModInterface.RegisterTitleLogo(UiPrefabs.ModLogo);
        }

        ModInterface.Log.Message("Loading Code and Item JSON files...");
        CodeJson.LoadFromDirectory(Path.Combine(ROOT_DIR, "Codes"));
        ItemJson.LoadFromDirectory(Path.Combine(ROOT_DIR, "Items"));

        var steamCommandsPath = Path.Combine(ROOT_DIR, "SteamCommands.json");
        if (File.Exists(steamCommandsPath))
        {
            ModInterface.Log.Message("Loading SteamCommands.json...");
            ModInterface.SteamCommands.LoadFromFile(steamCommandsPath);
        }
    }

    private void OnDestroy()
    {
        _puzzleGridColsOverride.SettingChanged -= OnPuzzleGridDimensionSettingChanged;
        _puzzleGridRowsOverride.SettingChanged -= OnPuzzleGridDimensionSettingChanged;

        ModInterface.Events.RequestStyleChange -= RandomizeStyles.On_RequestStyleChange;
        ModInterface.Events.PostCodeSubmitted -= On_PostCodeSubmitted;
        ModInterface.Events.PreDataMods -= On_PreDataMods;
        ModInterface.Events.PostDataMods -= On_PostDataMods;
        ModInterface.Events.PreGameSave -= On_PreGameSave;
        ModInterface.Events.SaveFileReset -= On_SaveFileReset;
        ModInterface.Events.PrePersistenceReset -= On_PrePersistenceReset;
        ModInterface.Events.PostPersistenceReset -= On_PostPersistenceReset;
        ModInterface.Events.RequestUnlockedPhotos -= On_RequestUnlockedPhotos;
        ModInterface.Events.TitleInitialAnimationComplete -= TitleCanvasHandler.OnTitleInitialAnimationComplete;
        ModInterface.Events.PostPuzzleRoundOver -= PuzzleManagerHandler.OnPostPuzzleRoundOver;
    }

    private static void RegisterUiEvents()
    {
        ModInterface.Events.TitleInitialAnimationComplete += TitleCanvasHandler.OnTitleInitialAnimationComplete;
        ModInterface.Events.PostPuzzleRoundOver += PuzzleManagerHandler.OnPostPuzzleRoundOver;
    }

    /// <summary>
    /// Adds a logo to the title logo pool.
    /// </summary>
    [InteropMethod]
    public void AddLogoSprite(Sprite value) => ModInterface.RegisterTitleLogo(value);

    /// <summary>
    /// Adds a credit entry.
    /// </summary>
    [InteropMethod]
    public void AddModCredit(Sprite logoSprite, IEnumerable<(Sprite creditButtonSprite, Sprite creditButtonOverSprite, string redirectLink)> creditEntries)
        => ModInterface.RegisterCredits(logoSprite, creditEntries);

    private void On_PrePersistenceReset(SaveData data)
    {
        if (File.Exists(this.Config.ConfigFilePath))
        {
            foreach (var codeId in ModInterface.Data.GetIds(GameDataType.Code).Where(x => x.SourceId == -1 || x.SourceId == ModId))
            {
                var code = ModInterface.GameData.GetCode(codeId);
                var key = $"{codeId}{code.name}";

                var config = this.Config.Bind("Codes", key, false, code.codeType == CodeType.TOGGLE ? $"False:{code.offMessage}, True:{code.onMessage}" : code.onMessage);

                var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.Code, codeId);
                if (config.Value)
                {
                    if (!data.unlockedCodes.Contains(runtimeId))
                    {
                        data.unlockedCodes.Add(runtimeId);
                    }
                }
                else
                {
                    data.unlockedCodes.Remove(runtimeId);
                }
            }
        }
    }

    private void On_PostPersistenceReset(SaveData data)
    {
        var handledCodes = ModInterface.Data.GetIds(GameDataType.Code).Where(x => x.SourceId == -1 || x.SourceId == ModId);

        if (!File.Exists(this.Config.ConfigFilePath))
        {
            foreach (var codeId in handledCodes)
            {
                var code = ModInterface.GameData.GetCode(codeId);
                var key = $"{codeId}{code.name}";

                var config = this.Config.Bind("Codes", key, false, code.codeType == CodeType.TOGGLE ? $"False:{code.offMessage}, True:{code.onMessage}" : code.onMessage);
                config.Value = ModInterface.GameData.IsCodeUnlocked(codeId);
            }
        }

        Config.SaveOnConfigSet = true;
        Config.Save();

        Application.runInBackground = data.unlockedCodes.Contains(ModInterface.Data.GetRuntimeDataId(GameDataType.Code, ToggleCodeMods.RunInBackgroundCodeId));

        var saveStr = ModInterface.GetSourceSave(ModId);

        if (!string.IsNullOrWhiteSpace(saveStr))
        {
            _save = JsonConvert.DeserializeObject<TweaksSaveData>(saveStr);
        }

        _save ??= new TweaksSaveData();
        _save.Clean();

        UpdatePinkBitch();
    }

    private List<(RelativeId, List<UiDollSpecialEffect>)> _replacedSpecialEffects;

    private void UpdatePinkBitch()
    {
        if (ModInterface.GameData.IsCodeUnlocked(ToggleCodeMods.FairyWingsCodeId))
        {
            var kyu = ModInterface.GameData.GetGirl(GirlId.Kyu);
            var kyuWings = kyu?.GetExpansion().GetCurrentBody()?.SpecialEffectPrefab
                ?? kyu?.specialEffectPrefab;

            ModInterface.Log.Message("Applying wings");
            if (kyuWings == null)
            {
                ModInterface.Log.Warning("Unable to find Kyu's wings, \"PINK BITCH!\" wings not applied D:");
                return;
            }

            _replacedSpecialEffects = new();

            foreach (var girl in Game.Data.Girls.GetAllBySpecial(false))
            {
                girl.specialEffectPrefab = kyuWings;

                var bodySpecialEffectPairs = new List<UiDollSpecialEffect>();

                foreach (var body in girl.GetExpansion().Bodies.Values)
                {
                    bodySpecialEffectPairs.Add(body.SpecialEffectPrefab);
                    body.SpecialEffectPrefab = kyuWings;
                }

                _replacedSpecialEffects.Add((girl.ModId(), bodySpecialEffectPairs));
            }
        }
        else if (_replacedSpecialEffects != null)
        {
            foreach ((var girlId, var specialEffects) in _replacedSpecialEffects)
            {
                var girl = ModInterface.GameData.GetGirl(girlId);

                foreach ((var body, var specialEffect) in girl.GetExpansion().Bodies.Values.Zip(specialEffects, (x,y) => (x,y)))
                {
                    body.SpecialEffectPrefab = specialEffect;
                }
            }

            _replacedSpecialEffects = null;
        }
    }

    private void On_PreGameSave()
    {
        ModInterface.SetSourceSave(ModId, JsonConvert.SerializeObject(_save));
    }

    private void On_SaveFileReset(int fileIndex)
    {
        if (_save?.Files != null && fileIndex >= 0 && fileIndex < _save.Files.Count)
        {
            var cleanFile = new TweaksSaveFile();
            cleanFile.Clean();
            _save.Files[fileIndex] = cleanFile;
        }
    }

    /// <summary>
    /// Adds head/back position and glow eyes where missing
    /// </summary>
    private void On_PreDataMods()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;

        void MakeBackPosMod(RelativeId girlId, int x, int y)
        {
            ModInterface.DataMod.AddDataMod(new GirlDataMod(girlId, InsertStyle.replace)
            {
                bodies = new()
                {
                    new GirlBodyDataMod(new RelativeId(-1, 0), InsertStyle.append)
                    {
                        BackPosition = new VectorInfo()
                        {
                            Xpos = x,
                            Ypos = y
                        }
                    }
                }
            });
        }

        ModInterface.Log.Message("Hp2BaseModTweaks: Registering character back positions...");
        MakeBackPosMod(GirlId.Abia, 253, 473);
        MakeBackPosMod(GirlId.Ashley, 227, 540);
        MakeBackPosMod(GirlId.Brooke, 263, 496);
        MakeBackPosMod(GirlId.Candace, 228, 518);
        MakeBackPosMod(GirlId.Jessie, 227, 514);
        MakeBackPosMod(GirlId.Jewn, 258, 495);
        MakeBackPosMod(GirlId.Lailani, 275, 487);
        MakeBackPosMod(GirlId.Lillian, 263, 494);
        MakeBackPosMod(GirlId.Lola, 264, 511);
        MakeBackPosMod(GirlId.Moxie, 232, 482);
        MakeBackPosMod(GirlId.Nora, 298, 522);
        MakeBackPosMod(GirlId.Polly, 264, 505);
        MakeBackPosMod(GirlId.Sarah, 264, 473);
        MakeBackPosMod(GirlId.Zoey, 272, 466);

        var kyuEyesGlowNeutralPartId = new RelativeId(ModId, 0);
        var kyuEyesGlowNeutralPart = new GirlPartDataMod(kyuEyesGlowNeutralPartId, InsertStyle.replace)
        {
            X = 590,
            Y = 854,
            PartType = GirlPartType.EYESGLOW,
            SpriteInfo = UiPrefabs.KyuEyesGlowNeutral != null ? new SpriteInfoSprite(UiPrefabs.KyuEyesGlowNeutral) : null
        };

        var kyuEyesGlowAnnoyedPartId = new RelativeId(ModId, 1);
        var kyuEyesGlowAnnoyedPart = new GirlPartDataMod(kyuEyesGlowAnnoyedPartId, InsertStyle.replace)
        {
            X = 592,
            Y = 852,
            PartType = GirlPartType.EYESGLOW,
            SpriteInfo = UiPrefabs.KyuEyesGlowAnnoyed != null ? new SpriteInfoSprite(UiPrefabs.KyuEyesGlowAnnoyed) : null
        };

        var kyuEyesGlowHornyPartId = new RelativeId(ModId, 2);
        var kyuEyesGlowHornyPart = new GirlPartDataMod(kyuEyesGlowHornyPartId, InsertStyle.replace)
        {
            X = 590,
            Y = 851,
            PartType = GirlPartType.EYESGLOW,
            SpriteInfo = UiPrefabs.KyuEyesGlowHorny != null ? new SpriteInfoSprite(UiPrefabs.KyuEyesGlowHorny) : null
        };

        ModInterface.Log.Message("Hp2BaseModTweaks: Registering Kyu eyes glow and head position...");
        ModInterface.DataMod.AddDataMod(new GirlDataMod(GirlId.Kyu, InsertStyle.append)
        {
            bodies = new()
            {
                new KyuBodyDataMod(new GirlBodyDataMod(new RelativeId(-1, 0), InsertStyle.append)
                {
                    expressions = new List<IBodySubDataMod<GirlExpressionSubDefinition>>() {
                        new GirlExpressionDataMod(GirlExpressionId.Neutral, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Annoyed, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowAnnoyedPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Horny, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowHornyPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Disappointed, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Excited, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Confused, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Inquisitive, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Sarcastic, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Shy, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowNeutralPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Exhausted, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowAnnoyedPart
                        },
                        new GirlExpressionDataMod(GirlExpressionId.Upset, InsertStyle.append){
                            PartEyesGlow = kyuEyesGlowAnnoyedPart
                        },
                    },
                    HeadPosition = new VectorInfo()
                    {
                        Xpos = 250,
                        Ypos = 804,
                    }
                }),
            },
            CellphoneMiniHead = new SpriteInfoInternal("ui_title_icon_kyu")
        });

        if (Directory.Exists(_digitalArtCollectionDir.Value))
        {
            ModInterface.Log.Message("Hp2BaseModTweaks: Loading Digital Art Collection cellphone sprites for Jewn & Moxie...");
            CellphoneSprites.AddUiCellphoneSprites("Jewn", GirlId.Jewn, new Vector2(2636, 1990), new Vector2(3911, 4711));
            CellphoneSprites.AddUiCellphoneSprites("Moxie", GirlId.Moxie, new Vector2(2411, 2287), new Vector2(3900, 5068));
        }
        else
        {
            ModInterface.Log.Message("Hp2BaseModTweaks: Digital Art Collection directory not found; skipping Jewn & Moxie cellphone sprites.");
        }
    }

    private void On_RequestUnlockedPhotos(RequestUnlockedPhotosEventArgs args)
    {
        if (Game.Persistence.playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_POST_GAME
            && ModInterface.GameData.IsCodeUnlocked(ToggleCodeMods.KyuHoleCodeId))
        {
            args.UnlockedPhotos ??= new List<PhotoDefinition>();
            args.UnlockedPhotos.AddRange(Game.Session.Hub.kyuPhotoDefs);
        }
    }

    private void On_PostDataMods()
    {
        ModInterface.Events.PostDataMods -= On_PostDataMods;

        ModInterface.Log.Message("Hp2BaseModTweaks: Finalizing special character eyes glow references...");

        Game.Data.Girls.GetAllBySpecial(true)
            .SelectMany(x => x.expressions)
            .Where(x => x != null && x.partIndexEyesGlow == -1)
            .ForEach(x => x.partIndexEyesGlow = x.partIndexEyes);

        var kyu = ModInterface.GameData.GetGirl(GirlId.Kyu).GetExpansion();
    }

    private void On_PostCodeSubmitted(CodeDefinition codeDefinition)
    {
        if (codeDefinition == null)
        {
            ModInterface.Log.Message("null code");
            return;
        }

        var id = ModInterface.Data.GetDataId(GameDataType.Code, codeDefinition.id);

        if (id.SourceId == -1 || id.SourceId == ModId)
        {
            if (this.Config.TryGetEntry<bool>("Codes", $"{id}{codeDefinition.name}", out var config))
            {
                config.Value = ModInterface.GameData.IsCodeUnlocked(id);
            }
        }

        if (id == ToggleCodeMods.RunInBackgroundCodeId)
        {
            Application.runInBackground = ModInterface.GameData.IsCodeUnlocked(ToggleCodeMods.RunInBackgroundCodeId);
        }
        else if (id == ToggleCodeMods.FairyWingsCodeId)
        {
            UpdatePinkBitch();
        }
    }

    private static void ApplyPuzzleGridVisuals()
    {
        var visuals = ModInterface.State.PuzzleGridVisuals;
        if (UiPrefabs.PuzzleGridBackground != null) visuals.Background = UiPrefabs.PuzzleGridBackground;
        if (UiPrefabs.PuzzleGridBackgroundTileMask != null) visuals.BackgroundTileMask = UiPrefabs.PuzzleGridBackgroundTileMask;
        if (UiPrefabs.PuzzleGridBackgroundTiles != null) visuals.BackgroundTiles = UiPrefabs.PuzzleGridBackgroundTiles;
        if (UiPrefabs.PuzzleGridForeground != null) visuals.Foreground = UiPrefabs.PuzzleGridForeground;
        if (UiPrefabs.PuzzleGridForegroundStripesMask != null) visuals.ForegroundStripesMask = UiPrefabs.PuzzleGridForegroundStripesMask;
        if (UiPrefabs.PuzzleGridForegroundStripes != null) visuals.ForegroundStripes = UiPrefabs.PuzzleGridForegroundStripes;
        if (UiPrefabs.PuzzleGuideHor != null) visuals.GuideHorizontal = UiPrefabs.PuzzleGuideHor;
        if (UiPrefabs.PuzzleGuideVer != null) visuals.GuideVertical = UiPrefabs.PuzzleGuideVer;
        if (UiPrefabs.PuzzleGridBlurMask != null) visuals.BlurMask = UiPrefabs.PuzzleGridBlurMask;
        if (UiPrefabs.PuzzleGridMask != null) visuals.Mask = UiPrefabs.PuzzleGridMask;
        if (UiPrefabs.PuzzleGridCells != null) visuals.Cells = UiPrefabs.PuzzleGridCells;
    }

    private static void OnPuzzleGridDimensionSettingChanged(object sender, EventArgs e)
    {
        ModInterface.State.PuzzleGridColsOverride = _puzzleGridColsOverride.Value > 0
            ? _puzzleGridColsOverride.Value
            : null;
        ModInterface.State.PuzzleGridRowsOverride = _puzzleGridRowsOverride.Value > 0
            ? _puzzleGridRowsOverride.Value
            : null;

        var puzzleGrid = Game.Session?.Puzzle?.puzzleGrid;
        if (puzzleGrid != null && !Game.Session.Puzzle.isPuzzleActive)
        {
            puzzleGrid.GetExpansion().ResetToBaseDimensions();
        }
    }
}
