using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Hp2BaseMod.Commands;
using Hp2BaseMod.Elements;
using Hp2BaseMod.Extension;
using Hp2BaseMod.Save;
using Hp2BaseMod.Utility;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Hp2BaseMod;

/// <summary>
/// Main interface for interacting with the Hp2BaseMod
/// </summary>
public static class ModInterface
{
    private const int MAX_COMMAND_DEPTH = 16;

    [ThreadStatic]
    private static int _commandExecutionDepth;

    private static string _modSavePath;

    /// <summary>
    /// Commands registered to the mod interface
    /// </summary>
    public static IReadOnlyDictionary<string, ICommand> Commands => _commands;
    private static Dictionary<string, ICommand> _commands = new Dictionary<string, ICommand>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registry mapping MD5-hashed Steam64 IDs to encrypted startup command strings.
    /// </summary>
    public static SteamCommandRegistry SteamCommands => _steamCommands;
    private static SteamCommandRegistry _steamCommands = new SteamCommandRegistry();

    private static bool _startupSteamCommandsExecuted;
    private static bool _titleAnimationCompleted;

    /// <summary>
    /// Whether modded game data and initial mod save handling have completed loading.
    /// </summary>
    public static bool IsDataLoaded => _isDataLoaded;
    private static bool _isDataLoaded;

    private static Dictionary<int, Dictionary<string, object>> _interModValues = new Dictionary<int, Dictionary<string, object>>();

    /// <summary>
    /// Credits registered by mods for display in the Credits cellphone app.
    /// </summary>
    public static IReadOnlyList<ModCreditEntry> Credits => _credits;
    private static List<ModCreditEntry> _credits = new List<ModCreditEntry>();

    /// <summary>
    /// Custom title logo sprites registered by mods.
    /// </summary>
    public static IReadOnlyList<Sprite> TitleLogos => _titleLogos;
    private static List<Sprite> _titleLogos = new List<Sprite>();

    /// <summary>
    /// The session's log
    /// </summary>
    public static ModLog Log => _log;
    private static ModLog _log;

    /// <summary>
    /// Meta information about modded data.
    /// </summary>
    public static ModData Data => _data;
    private static ModData _data;

    /// <summary>
    /// State variables exposed to allow for tweaks.
    /// </summary>
    public static ModState State => _state;
    private static ModState _state = new ModState();

    /// <summary>
    /// Events raised by the base mod for dependant mods.
    /// </summary>
    public static ModEvents Events => _events;
    private static ModEvents _events = new ModEvents();

    /// <summary>
    /// Registered UI session handler pools checked by priority when claiming UI instances.
    /// </summary>
    public static UiHandlerRegistry Ui => _ui;
    private static UiHandlerRegistry _ui = new UiHandlerRegistry();

    /// <summary>
    /// Holds references to requested in-game assets.
    /// </summary>
    public static AssetProvider Assets => _assetProvider ??= new AssetProvider();
    private static AssetProvider _assetProvider;

    /// <summary>
    /// Provides access to GameData by RelativeId, Do not access Game.Data or this
    /// until Events.PostDataMods triggers
    /// </summary>
    public static GameDefinitionProvider GameData => _gameData;
    private static GameDefinitionProvider _gameData;

    public static DataModRegistry DataMod => _dataMod;
    private static DataModRegistry _dataMod;

    public static ModSaveData Save => _modSaveData;
    private static ModSaveData _modSaveData;

    internal static ModSaveMeta SaveMeta => _modSaveMeta;
    private static ModSaveMeta _modSaveMeta;

    public static GameStateManager GameState => _gameState;
    private static GameStateManager _gameState;

    internal static SaveManager SaveManager => _saveManager;
    private static SaveManager _saveManager;

    private static RangeSet<int> _idPool;
    private static Dictionary<int, string> _sourceId_GUID;

    private static JsonSerializer _jsonSerializer;
    private static JToken _saveDataToken;

    internal static void Init(string modSavePath = null)
    {
        _modSavePath = modSavePath ?? Path.Combine(Application.persistentDataPath, @"ModSaveData.json");
        _gameState = new();
        _saveManager = new();
        _dataMod = new DataModRegistry();

        var jsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore
        };

        jsonSettings.Converters.Add(new OptionalValueJsonConverter());
        jsonSettings.Converters.Add(new GameStatePayloadConverter());

        _jsonSerializer = JsonSerializer.Create(jsonSettings);

        _log = new ModLog("Hp2BaseMod");

        _data = new ModData();

        using (_log.MakeIndent("Loading save meta"))
        {
            //load in id cache
            if (File.Exists(_modSavePath))
            {
                _log.Message("Loading Existing save file");
                LoadSaveFromJson(File.ReadAllText(_modSavePath));
            }
            else
            {
                _log.Message("No save file found, creating new save");
                _modSaveMeta = new()
                {
                    SourceGUID_Id = new()
                };
                _modSaveData = new ModSaveData();
            }
        }

        _modSaveMeta.SourceGUID_Id["HP2"] = -1;

        _idPool = new(new IntOperator(), _modSaveMeta.SourceGUID_Id.Values);

        _sourceId_GUID = new Dictionary<int, string>();
        foreach (var guid_id in _modSaveMeta.SourceGUID_Id)
        {
            _sourceId_GUID[guid_id.Value] = guid_id.Key;
        }
    }

    internal static void LoadSaveFromJson(string json)
    {
        var root = JObject.Parse(json);

        _modSaveMeta = root["Meta"]?.ToObject<ModSaveMeta>(_jsonSerializer);
        _saveDataToken = root["Data"];

        if (_modSaveMeta == null)
        {
            _log.Message("No save meta found, converting from old format");
            _modSaveData = root.ToObject<ModSaveData>(_jsonSerializer);
#pragma warning disable CS0618 // Type or member is obsolete
            _modSaveMeta = new()
            {
                SourceGUID_Id = _modSaveData.SourceGUID_Id
            };
#pragma warning restore CS0618 // Type or member is obsolete
        }
    }

    internal static void SetGameDataForTesting(GameDefinitionProvider gameData) => _gameData = gameData;

    internal static void ResetForTesting()
    {
        _gameState = new();
        _saveManager = new();
        _dataMod = new DataModRegistry();
        _events = new ModEvents();
        _ui = new UiHandlerRegistry();
        _assetProvider = null;
        _commands = new Dictionary<string, ICommand>(StringComparer.OrdinalIgnoreCase);
        _steamCommands = new SteamCommandRegistry();
        _startupSteamCommandsExecuted = false;
        _titleAnimationCompleted = false;
        _isDataLoaded = false;
        _commandExecutionDepth = 0;
        CommandContext.ResetForTesting();
        CommandCrypto.SteamIdOverrideForTesting = null;
        _interModValues = new Dictionary<int, Dictionary<string, object>>();
        _credits = new List<ModCreditEntry>();
        _titleLogos = new List<Sprite>();
        _state = new ModState();
        _data = new ModData();
        _modSaveData = new ModSaveData();
        _modSaveMeta = new ModSaveMeta();
        _modSaveMeta.SourceGUID_Id["HP2"] = -1;
        _idPool = new(new IntOperator(), _modSaveMeta.SourceGUID_Id.Values);
        _sourceId_GUID = new Dictionary<int, string> { { -1, "HP2" } };
        _gameData = null;
        _saveDataToken = null;
        _log ??= new ModLog("Hp2BaseMod.Tests");

        if (_jsonSerializer == null)
        {
            var jsonSettings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };
            jsonSettings.Converters.Add(new OptionalValueJsonConverter());
            jsonSettings.Converters.Add(new GameStatePayloadConverter());
            _jsonSerializer = JsonSerializer.Create(jsonSettings);
        }
    }
    
    internal static void ApplyDataMods()
    {
        if (_dataMod.TryApplyDataMods(out var gameDefinitionProvider))
        {
            _gameData = gameDefinitionProvider;
            DeserializeModSaveData();
            _isDataLoaded = true;

            _gameState.ChangeState(new GameStateTitle.Payload());
            ModInterface.Events.NotifyPostDataMods();
        }
    }

    internal static IEnumerator RunStartupLoadingSteps(
        UiTitleCanvas titleCanvas,
        Action<float, string> onProgress,
        int frameBudgetMs = 16)
    {
        if (!_dataMod.BeginApplyDataMods(out var gameDefinitionProvider))
        {
            yield break;
        }

        var frameTimer = Stopwatch.StartNew();

        onProgress?.Invoke(0.02f, "Loading mod plugins...");
        var preDataHandlers = ModInterface.Events.GetPreDataModsInvocationList();
        if (preDataHandlers != null && preDataHandlers.Length > 0)
        {
            for (var i = 0; i < preDataHandlers.Length; i++)
            {
                onProgress?.Invoke(
                    0.02f + (0.04f * i / preDataHandlers.Length),
                    $"Loading mod plugins ({i + 1}/{preDataHandlers.Length})...");

                try
                {
                    ((Action)preDataHandlers[i]).Invoke();
                }
                catch (Exception e)
                {
                    Log.Error("Exception thrown during PreDataMods", e);
                }

                if (frameTimer.ElapsedMilliseconds >= frameBudgetMs)
                {
                    frameTimer.Restart();
                    yield return null;
                }
            }
        }
        else
        {
            frameTimer.Restart();
            yield return null;
        }

        var preDataStepHandlers = ModInterface.Events.GetPreDataModsStepsInvocationList();
        if (preDataStepHandlers != null && preDataStepHandlers.Length > 0)
        {
            for (var i = 0; i < preDataStepHandlers.Length; i++)
            {
                var stepHandler = (ModEvents.PreDataModsStepHandler)preDataStepHandlers[i];
                var stepBaseProgress = 0.06f + (0.12f * i / preDataStepHandlers.Length);
                onProgress?.Invoke(stepBaseProgress, $"Running mod loading steps ({i + 1}/{preDataStepHandlers.Length})...");

                IEnumerator stepCoroutine = null;
                try
                {
                    stepCoroutine = stepHandler.Invoke(
                        status => onProgress?.Invoke(stepBaseProgress, status),
                        frameTimer,
                        frameBudgetMs);
                }
                catch (Exception e)
                {
                    Log.Error("Exception thrown during PreDataModsSteps", e);
                }

                if (stepCoroutine != null)
                {
                    while (MoveNextSafe(stepCoroutine, "Exception thrown during PreDataModsSteps"))
                    {
                        yield return stepCoroutine.Current;
                    }
                }
            }
        }

        var modSteps = GameDataModder.ModSteps(
            Game.Data,
            gameDefinitionProvider,
            (progress, msg) => onProgress?.Invoke(0.18f + progress * 0.62f, msg),
            frameTimer,
            frameBudgetMs);
        while (modSteps.MoveNext())
        {
            yield return modSteps.Current;
        }

        _dataMod.CompleteApplyDataMods();
        _gameData = gameDefinitionProvider;
        DeserializeModSaveData();

        onProgress?.Invoke(0.80f, "Finalizing modded game data...");
        ModInterface.Events.NotifyPostDataMods();
        frameTimer.Restart();
        yield return null;

        _isDataLoaded = true;

        var persistence = Game.Persistence;
        if (persistence != null && GamePersistencePatches.IsInited(persistence))
        {
            onProgress?.Invoke(0.84f, "Loading mod save data...");
            if (!persistence.debugMode)
            {
                var saveData = GamePersistencePatches.GetRawSaveData(persistence);
                if (saveData != null)
                {
                    var saveSteps = _modSaveData.SetDataSteps(saveData, frameTimer, frameBudgetMs);
                    while (MoveNextSafe(saveSteps, "Exception thrown while loading mod save"))
                    {
                        yield return saveSteps.Current;
                    }

                    try
                    {
                        using (Log.MakeIndent("Cleaning Save Data"))
                        {
                            GamePersistencePatches.CleanSave(saveData);
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Error("Exception thrown while cleaning mod save", e);
                    }
                }
            }

            onProgress?.Invoke(0.92f, "Refreshing save persistence...");
            persistence.Reset();
            yield return null;
        }

        RefreshUnlockCodes();

        onProgress?.Invoke(1.0f, "Loading complete!");
        _gameState.ChangeState(new GameStateTitle.Payload());
        ExpandedUiTitleCanvas.ResumeTitleCanvasStart(titleCanvas);
        TryExecuteStartupSteamCommands();
    }

    private static bool MoveNextSafe(IEnumerator steps, string errorContext)
    {
        try
        {
            return steps.MoveNext();
        }
        catch (Exception e)
        {
            Log.Error(errorContext, e);
            return false;
        }
    }

    private static void DeserializeModSaveData()
    {
        if (_saveDataToken != null)
        {
            _modSaveData = _saveDataToken.ToObject<ModSaveData>(_jsonSerializer);
            _saveDataToken = null;
            if (_modSaveData == null)
            {
                Log.Warning("Failed to load mod save data");
                _modSaveData = new ModSaveData();
            }
        }
    }

    private static void RefreshUnlockCodes()
    {
        var settings = Game.Manager?.Settings;
        var codes = Game.Data?.Codes?.GetAll();
        if (settings == null || codes == null)
        {
            return;
        }

        var unlockCodes = settings.unlockCodes;
        unlockCodes.Clear();
        for (var i = 0; i < codes.Count; i++)
        {
            var code = codes[i];
            if (code != null && !StringUtils.IsEmpty(code.codeHash) && !code.disabled)
            {
                unlockCodes[code.codeHash] = code;
            }
        }
    }

    /// <summary>
    /// Strips modded data from the saveData and saves it separately.
    /// </summary>
    /// <param name="saveData"></param>
    internal static void StripSave(SaveData saveData)
    {
        _modSaveData.Strip(saveData);

        var root = new JObject
        {
            ["Meta"] = JObject.FromObject(_modSaveMeta, _jsonSerializer),
            ["Data"] = JObject.FromObject(_modSaveData, _jsonSerializer)
        };

        File.WriteAllText(_modSavePath, root.ToString(Formatting.Indented));
        Log.Message("Mod data saved");
    }

    internal static void InjectSave(SaveData saveData) => _modSaveData.SetData(saveData);

    /// <summary>
    /// Gets the internal id for the provided sourceGUID. 
    /// sourceGUIDs are not case-sensitive.
    /// If an id for the provided sourceGUID does not exist one will be assigned.
    /// </summary>
    public static int GetSourceId(string sourceGUID)
    {
        sourceGUID = sourceGUID.ToUpper();

        if (_modSaveMeta.SourceGUID_Id.TryGetValue(sourceGUID, out var sourceId))
        {
            return sourceId;
        }

        sourceId = _idPool.AddUnused();
        Log.Message($"Added new source id {sourceId} for previously unregistered GUID {sourceGUID}");
        _modSaveMeta.SourceGUID_Id.Add(sourceGUID, sourceId);
        _sourceId_GUID.Add(sourceId, sourceGUID);
        return sourceId;
    }

    /// <summary>
    /// Attempts to get the internal id for the provided sourceGUID. Returns false if no internal id has been assigned. 
    /// </summary>
    public static bool TryGetSourceId(string sourceGUID, out int id)
    {
        if (sourceGUID == null)
        {
            id = default;
            return false;
        }

        sourceGUID = sourceGUID.ToUpper();

        if (sourceGUID == "HP2")
        {
            id = -1;
            return true;
        }
        else if (_modSaveMeta.SourceGUID_Id.TryGetValue(sourceGUID, out var sourceId))
        {
            id = sourceId;
            return true;
        }

        id = default;
        return false;
    }

    /// <summary>
    /// Returns the sourceGUID for the internal id. Returns null if no internal id has been assigned.
    /// </summary>
    public static string GetSourceGUID(int sourceId)
    {
        if (sourceId == -1)
        {
            return "HP2";
        }
        else if (_sourceId_GUID.TryGetValue(sourceId, out var guid))
        {
            return guid;
        }

        throw new Exception($"SourceId {sourceId} has not been registered");
    }

    /// <summary>
    /// Sets the source's save string. This string will be added to the save file and available on load.
    /// </summary>
    public static void SetSourceSave(int sourceId, string data)
    {
        _modSaveData.SourceSaves ??= new Dictionary<int, string>();
        _modSaveData.SourceSaves[sourceId] = data;
    }

    /// <summary>
    /// Returns the source's save string or null if one has not been set
    /// </summary>
    public static string GetSourceSave(int sourceId) => (_modSaveData.SourceSaves?.TryGetValue(sourceId, out var saveString) ?? false)
        ? saveString :
        null;

    /// <summary>
    /// Attempts to execute the <see cref="ICommand"/> with the given name using the given parameters.
    /// </summary>
    public static bool TryExecuteCommand(string commandName, string[] parameters, out string result)
    {
        if (string.IsNullOrWhiteSpace(commandName))
        {
            result = "No command name provided";
            return false;
        }

        if (_commandExecutionDepth >= MAX_COMMAND_DEPTH)
        {
            result = $"Command recursion depth exceeded maximum ({MAX_COMMAND_DEPTH})";
            return false;
        }

        if (_commands.TryGetValue(commandName.Trim(), out var command))
        {
            _commandExecutionDepth++;
            try
            {
                return command.Invoke(parameters ?? Array.Empty<string>(), out result);
            }
            catch (Exception e)
            {
                Log.Error("Command exception", e);
                result = $"Exception thrown while executing command: {e.Message}";
                return false;
            }
            finally
            {
                _commandExecutionDepth--;
            }
        }

        result = $"No command {commandName} found";
        return false;
    }

    /// <summary>
    /// Parses and executes a full command line string (with or without a leading <c>/</c>).
    /// </summary>
    public static bool TryExecuteCommandLine(string commandLine, out string result)
    {
        if (!CommandParser.ParseCommandLine(commandLine, out var commandName, out var parameters))
        {
            result = "Empty command line";
            return false;
        }

        return TryExecuteCommand(commandName, parameters, out result);
    }

    /// <summary>
    /// Decrypts an encrypted command payload using <paramref name="key"/> and executes the resulting command line.
    /// </summary>
    public static bool TryExecuteEncryptedCommand(string key, string encryptedCommand, out string result)
    {
        if (!CommandCrypto.TryDecrypt(encryptedCommand, key, out var decryptedLine))
        {
            result = "Failed to decrypt command: invalid key or payload";
            return false;
        }

        return TryExecuteCommandLine(decryptedLine, out result);
    }

    /// <summary>
    /// Attempts to decrypt and execute an encrypted command payload keyed to the current player's Steam ID
    /// (with an optional <paramref name="salt"/>). Fails cleanly if Steam is unavailable or the Steam ID does not match.
    /// </summary>
    public static bool TryExecuteEncryptedCommandForSteam(string encryptedCommand, out string result, string salt = "")
    {
        if (!CommandCrypto.TryGetSteamId(out var steamId))
        {
            result = "Steam ID is not available";
            return false;
        }

        var key = CommandCrypto.BuildSteamKey(steamId, salt);
        return TryExecuteEncryptedCommand(key, encryptedCommand, out result);
    }

    /// <summary>
    /// Registers an encrypted command string under an MD5-hashed Steam64 ID to be decrypted
    /// and executed once startup completes if the active player's Steam ID matches.
    /// </summary>
    public static void RegisterSteamCommand(string hashedSteamId, string encryptedCommand)
        => _steamCommands.Register(hashedSteamId, encryptedCommand);

    internal static void NotifyTitleInitialAnimationComplete()
    {
        _titleAnimationCompleted = true;
        TryExecuteStartupSteamCommands();
    }

    internal static void TryExecuteStartupSteamCommands()
    {
        if (!_isDataLoaded || !_titleAnimationCompleted)
        {
            return;
        }

        ExecuteStartupSteamCommands();
    }

    internal static void ExecuteStartupSteamCommands()
    {
        if (_startupSteamCommandsExecuted)
        {
            return;
        }

        _startupSteamCommandsExecuted = true;
        _steamCommands.ExecuteForCurrentSteamId();
    }

    public static void AddCommand(ICommand command)
    {
        if (command == null || command.Name == null)
        {
            Log.Error($"Attempt to register invalid command {command}");
            return;
        }

        if (command.Name.Any(x => x == '.' || x == ' ' || x == '\t'))
        {
            Log.Error($"Invalid command name \"{command.Name}\"");
            return;
        }

        _commands[command.Name.ToUpper()] = command;
    }

    /// <summary>
    /// Registers a mod credits entry for display in the Credits UI.
    /// </summary>
    public static void RegisterCredits(ModCreditEntry entry)
    {
        if (entry == null) throw new ArgumentNullException(nameof(entry));
        _credits.Add(entry);
    }

    /// <summary>
    /// Registers a mod credits entry from a logo sprite and contributor button tuples.
    /// </summary>
    public static void RegisterCredits(
        Sprite logoSprite,
        IEnumerable<(Sprite creditButtonSprite, Sprite creditButtonOverSprite, string redirectLink)> members)
    {
        _credits.Add(new ModCreditEntry(logoSprite, members));
    }

    /// <summary>
    /// Registers a title logo sprite into the shared title logo pool.
    /// </summary>
    public static void RegisterTitleLogo(Sprite logoSprite)
    {
        if (ReferenceEquals(logoSprite, null)) throw new ArgumentNullException(nameof(logoSprite));
        _titleLogos.Add(logoSprite);
    }

    /// <summary>
    /// InterMod Values are accessible to all mods
    /// </summary>
    public static void RegisterInterModValue(int modId, string name, object value)
    {
        ModInterface.Log.Message($"Registering interop value with name {name}, for mod with id {modId}.");
        ModInterface.Log.IsNull(_interModValues, nameof(_interModValues));
        _interModValues.GetOrNew(modId)[name] = value;
    }

    /// <summary>
    /// Attempts to get a value registered by a mod via <see cref="RegisterInterModValue"/>.<para/>
    /// You may want to add a soft dependency to your mod to make sure the value gets registered first: [BepInDependency("modGuid", BepInDependency.DependencyFlags.SoftDependency)]
    /// </summary>
    /// <returns>True if value exists, false otherwise</returns>
    public static bool TryGetInterModValue<T>(string modGuid, string name, out T value) => TryGetInterModValue<T>(GetSourceId(modGuid), name, out value);

    /// <summary>
    /// Attempts to get a value registered by a mod via <see cref="RegisterInterModValue"/>.<para/>
    /// You may want to add a soft dependency to your mod to make sure the value gets registered first: [BepInDependency("modGuid", BepInDependency.DependencyFlags.SoftDependency)]
    /// </summary>
    /// <returns>True if value exists, false otherwise</returns>
    public static bool TryGetInterModValue<T>(int modId, string name, out T value)
    {
        if (_interModValues.TryGetValue(modId, out var modValues)
            && modValues.TryGetValue(name, out var valueObj)
            && valueObj is T asT)
        {
            value = asT;
            return true;
        }

        value = default;
        return false;
    }

    public static IEnumerable<PhotoDefinition> RequestPlayerPhotos()
    {
        var earnedPhotos = Game.Persistence.playerFile.girlPairs
                        .Where(x => x.relationshipType == GirlPairRelationshipType.LOVERS)
                        .Select(x => x.girlPairDefinition.photoDefinition)
                        .Append(Game.Session.Hub.tutorialPhotoDef);

        if (Game.Persistence.playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_POOLSIDE_ENDING)
        {
            earnedPhotos = earnedPhotos.Concat(Game.Session.Hub.nymphojinnPhotoDefs);
        }

        if (Game.Persistence.playerFile.storyProgress >= PlayerFile.STORY_PROGRESS_POST_GAME)
        {
            var kyuHole = Game.Persistence.playerFile.GetFlagValue(Flags.KYU_HOLE_SELECTION);
            earnedPhotos = earnedPhotos.Append(Game.Session.Hub.kyuPhotoDefs[Mathf.Clamp(kyuHole, 0, Game.Session.Hub.kyuPhotoDefs.Length - 1)]);
        }

        var args = new RequestUnlockedPhotosEventArgs() { 
            UnlockedPhotos = earnedPhotos.ToList() 
        };
        _events.NotifyRequestUnlockedPhotos(args);

        if (args.UnlockedPhotos == null) return Enumerable.Empty<PhotoDefinition>();

        return args.UnlockedPhotos.Distinct().OrderBy(x => x.id);
    }
}