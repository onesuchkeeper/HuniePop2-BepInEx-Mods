# Hp2BaseMod Test Plan and Testability Refactoring Guide

Testing `Hp2BaseMod` requires a strategy tailored to its role as a BepInEx and Harmony modding framework for *HuniePop 2: Double Date*. Unlike a standalone greenfield library, `Hp2BaseMod` targets `.NET Standard 2.0` / `.NET Framework 4.7.1` and binds directly to `Assembly-CSharp`, `BepInEx.dll`, `0Harmony.dll`, and `UnityEngine` modules, while also serving as the shared runtime contract for downstream mods such as `Hp2BaseModTweaks`, `SingleDate`, `HuniePopUltimate`, `ExpandedWardrobe`, `ExtraLocations`, and `Randomizer`. Because Harmony patches, Unity `MonoBehaviour` and `ScriptableObject` lifecycles, and static `Game.*` singletons cannot be replaced with standard dependency injection without breaking either the base game or dependent mods, effective testing depends on separating pure C# logic from engine-coupled glue and introducing minimal, backward-compatible seams.

## 1. Testing Reality Under Harmony and Unity Constraints

`Hp2BaseMod` is architected around two realities documented in its project overview: *HuniePop 2* uses a tightly coupled, functional-style design with global static state (`Game.Data`, `Game.Persistence`, `Game.Session`, `Game.Manager`), and `Hp2BaseMod` itself exposes a static facade (`ModInterface`) so dependent mods can register data, subscribe to `ModEvents`, and query `GameDefinitionProvider` without writing their own Harmony patches. Any test plan must respect these boundaries so that testability improvements never alter public static signatures or break `Hp2BaseMod.Analyzer` source generation.

To prioritize effort, the codebase's basic functionalities fall into three distinct testability tiers based on their runtime dependencies.

| Testability Tier | Runtime Dependencies | Examples in `Hp2BaseMod` | Recommended Test Approach |
| :--- | :--- | :--- | :--- |
| **Tier 1: Pure C# (Headless-Ready)** | None beyond .NET BCL and `Newtonsoft.Json` | `RelativeId`, `RangeSet<T>`, `IntSetChecker`, `OptionalValue<T>`, `IdIndexMap`, `ModData`, `GameStateFactoryRegistry`, `StreamLog`, `Extension/` helpers, `EchoCommand` | Standard headless unit tests (`NUnit` / `xUnit`) running directly via `dotnet test` with zero mocking. |
| **Tier 2: Static-Facade Coupled** | `ModInterface.*` static properties (`Data`, `Log`, `GameData`, `Save`, `SaveManager`, `GameState`), `File` I/O, or `Assembly-CSharp` POCO types (`SaveData`, `SaveFile`, `SaveFileGirl`) | `ValidatedSet`, `CodeUtility`, `DataModRegistry`, `GameDefinitionProvider`, `IndexedIdLists`, `ItemListIndexMap`, `IdIndexMapAdapter`, `ModSaveData`, `ModSaveFile`, `ModSaveGirl`, `ModSaveFinderSlot`, `ModSaveInventorySlot`, `SavePipeline`, `SaveUtility`, `GameDataModApplicator`, `HelpCommand`, `GameStateManager`, `GameStatePayloadConverter` | Headless unit tests after introducing `InternalsVisibleTo`, resettable/injectable `ModInterface` state, and `ILogger`/`ModData` parameter seams. |
| **Tier 3: Unity & Harmony Runtime Coupled** | `UnityEngine.Object` (`ScriptableObject`, `MonoBehaviour`, `Texture2D`, `Sprite`, `AudioClip`, `Coroutine`), `Application.persistentDataPath`, `Game.Session.*`, or Harmony `AccessTools` | `ExpandedLocationManager`, `ExpandedPuzzleSet`, `ExpandedPuzzleStatus`, `UiPatchController<T>`, `TextureInfoComposite`, `TextureRsScale`, `AudioClipInfo`, `AssetProvider`, `Patches/*` | Thin Harmony forwarders verified via Unity Test Runner (`UnityEngine.TestRunner`) or in-game smoke checks, while extracting pure decision logic into Tier 1/2 helpers. |

Focusing automated test coverage on Tier 1 and Tier 2 yields the highest return because those layers hold the framework's most complex invariants—ID collision prevention, `InsertStyle` merging, and save-file stripping/injection—and can execute in milliseconds outside the Unity Editor.

## 2. Phased Test Plan for Core `Hp2BaseMod` Functionalities

The following test plan targets the core, foundational behaviors of `Hp2BaseMod` in order of increasing dependency complexity. Each area lists the specific behaviors and edge cases to verify, grounded in the current implementation.

### 2.1 Foundational Identifiers, Collections, Logging, and Extensions

The lowest-level primitives in `Hp2BaseMod` underpin every registry, data mod, and save structure. Because they have no Unity or Harmony dependencies, they can be tested immediately without modifying production code.

*   **`RelativeId` (`ModGameData/RelativeId.cs`)**: Verify construction, `Default` (`-1.-1`) and `Zero` (`-1.0`) constants, equality operators (`==`, `!=`, `Equals`), `GetHashCode` consistency for dictionary keys, `CompareTo` ordering (sorting by `SourceId` then `LocalId`), `ToString()` formatting (`"{SourceId}.{LocalId}"`), `TryParse` with valid, whitespace, malformed, and single-segment strings, and `RelativeId.Converter` (`CanConvertFrom`, `ConvertFrom`, `ConvertTo`).
*   **`IntSetChecker` (`Utility/IntSetChecker.cs`) and `RangeSet<T>` (`Elements/RangeSet.cs`)**: Verify `IntSetChecker` range compression for contiguous integers, non-contiguous gaps, duplicate inputs, `null` or empty enumerables, and negative numbers. Verify `RangeSet<T>` uniqueness, min-to-max enumeration order, and boundary merging.
*   **`OptionalValue<T>` (`Elements/OptionalValue.cs`) and `IdIndexMap` (`GameDataInfo/DataMods/IdIndexMap.cs`)**: Verify `OptionalValue<T>` distinction between unset (`HasValue == false`) and explicitly set to `null` or `default(T)`, including round-trip serialization through `OptionalValueJsonConverter`. Verify `IdIndexMap` bidirectional mapping (`Ids`, `Indexes`, `TryGetId`, `TryGetIndex`) and its `IdIndexMap.JsonConverter`.
*   **Logging (`Logging/ILogger.cs`, `Logging/StreamLog.cs`)**: Verify `MakeIndent` increments indentation on construction and decrements on `Dispose()`, and verify `StreamLog` formats messages, warnings, errors, and conditional `Debug` output based on `ShowDebug`.
*   **Collection and String Extensions (`Extension/`)**: Test `IList_Ext.FillSet` (padding intermediate slots with default values or `fillValueFactory`, overwriting existing indices, and throwing `ArgumentOutOfRangeException` on negative indices), `IList_Ext.GetOrNew`, `IList_Ext.TryGet` (bounds checking), `IList_Ext.IsNullOrEmpty`, `DictionaryExtension.GetOrDefault` and `GetOrNew`, `IntExtension.InInclusiveRange`, `IEnumerableExtension.SelectManyNN` (skipping `null` outer elements and `null` inner sequences), and `StringExtension.Replace` (handling `null`, whitespace, and multi-pattern replacement).

### 2.2 ID Allocation and Registries (`ModData` and `GameStateFactoryRegistry`)

`ModData` and `GameStateFactoryRegistry` enforce global uniqueness across all loaded mods. Regressions here silently corrupt cross-mod references or break save-file resolution.

*   **`ModData` (`ModData.cs`)**:
    *   **Default data registration**: Verify `RegisterDefaultData(GameDataType, int)` maps `new RelativeId(-1, localId)` bidirectionally to `localId` and records it in `GetIds(type)` and `IsRegistered(type, id)`.
    *   **Modded ID allocation**: Verify `TryRegisterDataId(GameDataType, RelativeId)` assigns sequential runtime IDs starting at `1,000,000` independently per `GameDataType`, rejects `SourceId == -1` (returning `false`), and rejects duplicate `RelativeId` registrations (returning `false` without incrementing the counter).
    *   **Lookup behavior**: Verify `TryGetRuntimeDataId` (including `RelativeId?` overload returning `false` and `-1` for `null`), `TryGetDataId` (returning `RelativeId.Default` when missing), and `RelativeId.Default` / `RelativeId.Zero` pre-populated mappings.
*   **`GameStateFactoryRegistry` (`GameState/GameStateRegistry.cs`)**:
    *   **Registration and creation**: Verify `Register<T>(id, factory)` stores both payload-type and `RelativeId` mappings, and `Create(payload)` invokes the matching `IGameStateFactory<T>.Create`.
    *   **Guard rails**: Verify `InvalidOperationException` is thrown when registering a duplicate payload type or duplicate `RelativeId`, or when calling `Create` with an unregistered payload type, and `ArgumentNullException` when `Create(null)` is called.
    *   **Reverse lookups**: Verify `TryGetFactory` (by ID and by `Type`), `TryGetId`, and `TryGetPayloadType` for both registered and unregistered inputs.

### 2.3 Data Mod Registration, Application, and `GameDefinitionProvider`

Data mods mutate base-game definitions using `InsertStyle` rules (`replace`, `append`, `prepend`, `assignNull`) and `LoadPriority` ordering, after which `GameDefinitionProvider` exposes those definitions by `RelativeId`. Testing these behaviors ensures that multiple mods modifying the same definition compose predictably.

*   **`ValidatedSet` (`Utility/ValidatedSet.cs`)**:
    *   **Scalar and nullable values**: Test `SetValue<T>(ref target, value, style)` confirming non-null values overwrite, `null` values are ignored under `replace`/`append`/`prepend`, and `null` overwrites only under `InsertStyle.assignNull`. Test `SetValue<T>(ref target, T? value)` for structs.
    *   **List merging (`SetListValue`)**: Test all four `InsertStyle` modes on both reference-type and nullable-struct lists: `assignNull` replacing with `null`, `append` concatenating to the end, `prepend` inserting at the start, and `replace` performing element-wise replacement where non-null incoming elements overwrite existing indices while `null` incoming elements preserve existing values and trailing incoming elements extend the list.
    *   **Dictionary merging (`SetDictValues`)**: Verify key-by-key upsert behavior and `assignNull` clearing the dictionary reference to `null`.
    *   **ID resolution (`SetModIds`, `TrySetFromRelativeId`)**: Verify valid `RelativeId` values resolve to runtime IDs and deduplicate via `Distinct()`, while unregistered IDs are skipped with a warning rather than throwing.
*   **`DataModRegistry` (`DataModRegistry.cs`) and `GameDataModApplicator` (`GameDataModder/GameDataModApplicator.cs`)**:
    *   **Registration**: Verify `AddDataMod` registers the mod's `RelativeId` in `ModData` and queues the mod for application, and verify `AddData` registers sub-system handlers (`IItemGiftHandler`, `IItemStoreHandler`, `IPuzzleResource`, `ITokenHandler`, `IAffection`, `IPuzzleStatusGirlState`).
    *   **Priority ordering**: Verify `GameDataModApplicator` groups mods by runtime ID and executes `SetData` in ascending `LoadPriority` order so higher-priority mods override lower-priority ones cleanly.
    *   **Missing runtime definitions**: Verify an exception is thrown with a clear message when a mod targets a runtime ID absent from the data dictionary.
    *   **Pure POCO `DataMod`s**: Test `CodeDataMod`, `DlcDataMod`, `FavQuestionDataMod` (verifying `QuestionAnswers` populates `AnswerLookup` via `FillSet`), `MatchModifierInfo`, `LogicConditionInfo`, and `GiftConditionInfo` against uninitialized or default target objects.
*   **`GameDefinitionProvider` (`GameDefinitionProvider.cs`)**: Verify typed lookups (`GetGirl`, `GetLocation`, `GetItem`, `GetCode`, `GetQuestion`), generic `GetDefinition(GameDataType, RelativeId)`, sub-system lookups (`GetAffection`, `GetPuzzleResource`, `GetTokenHandler`, `GetItemStoreHandler`), and safe handling of `null` or `RelativeId.Default` inputs.

### 2.4 Save Isolation Pipeline (`ModSaveIndexMaps`, `SaveUtility`, `ModSave*`, `SavePipeline`)

Save isolation is the highest-risk subsystem in `Hp2BaseMod`: bugs here can lose player progress or corrupt `HP2SaveData1.dat`. Nearly all of `Save/` operates on plain serializable classes (`SaveData`, `SaveFile`, `SaveFileGirl`, `SaveFileFinderSlot`, `SaveFileInventorySlot`, `SaveFileStoreProduct`) and can be tested headlessly.

*   **`IndexedIdLists` and `IIndexIdMap` (`Save/ModSaveIndexMaps.cs`)**:
    *   **`Strip` behavior**: Given a runtime index list containing interleaved base-game (`SourceId == -1`) and modded entries, duplicate indices, and out-of-range indices, verify `Strip` drops invalid and duplicate entries, records all valid `RelativeId`s in order in `Ids`, records only base-game entries mapped to their base-game positions in `BaseGameIndexes`, and appends unresolved IDs from `previous` so disabled mods do not lose saved progress.
    *   **`Merge` behavior**: Verify `Merge` reconstructs runtime indices with `stored` order taking precedence, appends base-game-only entries afterward, handles `legacy = true` (trying out-of-range base positions as runtime positions for pre-`IndexFormat` 1 saves), and drops unresolvable entries with a warning.
    *   **`FindActivePosition`**: Verify active baggage selection prefers `activeId` when resolvable in `merged`, falls back to `baseActiveRuntimeIndex`, and defaults to `0` when neither resolves.
    *   **`IdIndexMapAdapter`**: Verify bounds checking against `Count` and `TryGetBaseGameIndex` returning `LocalId` only when `SourceId == -1`.
*   **`SaveUtility` (`Save/SaveUtility.cs`), `CodeUtility` (`Utility/CodeUtility.cs`), and `SaveCopy` (`Save/SaveCopy.cs`)**:
    *   Verify `MatchListLength` pads shorter lists with `new()` and trims excess tail entries via `RemoveRange` without shifting earlier indices.
    *   Verify `HandleModSaves` updates existing entries matching runtime IDs in-place and appends `Convert`-ed entries for modded IDs not yet in `dataList`.
    *   Verify `CodeUtility.ValidateCode` idempotently adds or removes a code's runtime ID in `SaveData.unlockedCodes`.
    *   Verify `SaveCopy.Copy` produces deep-enough copies of `unlockedCodes` and `files` so mutating the stripped copy does not mutate the original in-memory `SaveData`.
*   **`ModSaveData`, `ModSaveFile`, `ModSaveGirl`, `ModSaveFinderSlot`, `ModSaveInventorySlot`**:
    *   **Strip/SetData round-trips**: Verify `ModSaveData.Strip` separates `DefaultData.IsDefaultCode` codes from modded codes, truncates `files` to `DEFAULT_FILE_COUNT` (4) while moving extra files to `AdditionalFiles`, and restores them on `SetData`.
    *   **`ModSaveFile.Strip` sanitization**: Verify modded `WardrobeGirlId` (`Flags.WARDROBE_GIRL_ID`) and `FileIconGirlId` are replaced with `LOLA_GIRL_ID` in the stripped vanilla file, and verify non-savable active states (`!IsSavable`) reset `GameStatePayload` to `GameStateHub.Payload` with `HOTEL_ROOM_LOC_ID` and `girlPairId = -1`.
    *   **`ModSaveGirl` index format & active baggage**: Verify `StripBaggage` shifts `activeBaggageIndex` correctly when modded baggage precedes a base-game active baggage item, and resets `activeBaggageIndex` to `0` when the active baggage belongs to a mod. Verify `RecentHerQuestions` caps at `MAX_RECENT_HER_QUESTIONS` (4) on `Inject`.
    *   **`ModSaveFile.ResolveGameState` fallback**: Verify invalid `locationId`, invalid `girlPairId`, unregistered `GameStatePayload` type, or `ValidateSave` returning `false` cleanly falls back to `GameStateHub` (`HOTEL_ROOM_LOC_ID`, `girlPairId = -1`) without throwing.
    *   **`SavePipeline` variants**: Verify `LoadedSavePipeline`, `CreatedSavePipeline` (setting `GameStateSpecial.Payload(true)` and resetting the slot), and `ResetSavePipeline` execute `Prepare` -> `SetData` -> `Clean` -> `ResolveGameState` in order.

### 2.5 Game State, Commands, and Pure Logic Handlers

Several gameplay subsystems contain pure decision logic alongside Unity-coupled methods.

*   **`GameStateManager` (`GameState/GameStateManager.cs`) and `GameStatePayloadConverter`**: Verify `ChangeState` raises `NotifyResolveStatePayload` (allowing payload substitution, as used by `SingleDate`), ignores `null` resolved payloads, disposes the previous state, creates the new state, falls back to `GameStateHub.Payload` if `Create` returns `null`, and invokes `GameStateChanged` with `(prevStateId, currentStateId)`. Verify `GameStatePayloadConverter` round-trips registered `IGameStatePayload` types through `Newtonsoft.Json`.
*   **`GameStateLocation` pure helpers (`GameState/GameStateLocation.cs`)**: Verify `ResolveGirlDefinitions` (with `sidesFlipped` false and true), `ResolveMeetingStyles`, `ResolveDefaultStyles` (`UNKNOWN` relationship vs. `Location.DefaultStyle` vs. fallback), `QueueTransition` (last-write-wins) and `TryConsumePendingState` (consumes once and clears `_pendingState`).
*   **`NormalGirlState` (`PuzzleStatusGirlState.cs/NormalGirlState.cs`) and `Commands/`**: Verify `NormalGirlState.OnBrokenHeartMatched` returns `PuzzleStatusGirlStateId.Upset`, `EchoCommand.Invoke` joins input arguments with spaces, and `HelpCommand.Invoke` validates argument count (`inputs.Length != 1`) and returns command help or a not-found error.

## 3. Codebase Refactorings to Improve Testability

Because `Hp2BaseMod` is a Harmony mod, refactoring cannot replace `ModInterface` with an IoC container or convert `MonoBehaviour` patches into constructor-injected services. Instead, the codebase should adopt **non-breaking internal seams** that preserve every public API and Harmony patch signature while allowing tests to run in isolation.

### 3.1 Project Setup: `InternalsVisibleTo` and Test Assembly Structure

Many of the most valuable classes to test—such as `IndexedIdLists`, `ItemListIndexMap`, `IdIndexMapAdapter`, `SavePipeline`, `LoadedSavePipeline`, `CreatedSavePipeline`, `ResetSavePipeline`, `SaveManager`, `GameDataModApplicator`, and `GameDataContext`—are marked `internal`. Keeping them `internal` is good encapsulation for downstream mods, so they should not be made `public`.

*   **Add `InternalsVisibleTo`**: Add `[assembly: InternalsVisibleTo("Hp2BaseMod.Tests")]` in `AssemblyInfo.cs` so a dedicated `Hp2BaseMod.Tests` project can exercise internal pipelines directly.
*   **Test Project Configuration**: Create `Hp2BaseMod.Tests` targeting `.NET Framework 4.7.1` (matching `Unity` and `Assembly-CSharp` compatibility) with `NUnit` or `xUnit`, referencing `Hp2BaseMod.csproj` and the game's `Assembly-CSharp.dll` / `0Harmony.dll` / `UnityEngine.CoreModule.dll` (only as compile/metadata references for Tier 1–2 tests).

### 3.2 Decoupling `ModInterface` Static Dependencies via Parameter Injection and Resettable State

Currently, Tier 2 classes call `ModInterface.Data`, `ModInterface.Log`, `ModInterface.GameData`, `ModInterface.Save`, and `ModInterface.GameState` directly inside their methods. For example:
*   `ValidatedSet.SetModIds` and `TrySetFromRelativeId` call `ModInterface.Data` and `ModInterface.Log`.
*   `IndexedIdLists.Strip` and `Merge` call `ModInterface.Log`; `ItemListIndexMap` calls `ModInterface.Data`.
*   `ModSaveData.Strip` and `ModSaveFile.Strip` call `ModInterface.Data`, `ModInterface.GameState`, and `Game.Persistence.loadedFileIndex`.
*   `GameStateManager.ChangeState` calls `ModInterface.Events`, `ModInterface.GameData`, and `ModInterface.Log`.

To make these testable without breaking any caller:
*   **Internal Dependency Overloads**: Keep existing public/internal methods as thin forwarders that pass `ModInterface.Data` and `ModInterface.Log` into overloads accepting `ModData` and `ILogger` (note that `Hp2BaseMod` already defines `ILogger` in `Logging/ILogger.cs`, and `StreamLog` exists alongside `FileLog` and `ModLog`). For example, `IndexedIdLists.Strip(..., ILogger log)` and `ItemListIndexMap(IReadOnlyList<ItemDefinition> definitions, ModData modData)` allow tests to pass a `ModData` instance and a lightweight test `ILogger` without touching global static state.
*   **`ModInterface.ResetForTesting()`**: Add an `internal static void ResetForTesting()` method on `ModInterface` that re-initializes `_data`, `_dataMod`, `_gameState`, `_saveManager`, `_events`, `_commands`, `_modSaveData`, and `_log` (using a non-file `ILogger` or in-memory `StreamLog`) without touching `Application.persistentDataPath` or `File.Exists`. This prevents test cross-contamination when testing static-facade flows.
*   **Pass `loadedFileIndex` Explicitly**: In `ModSaveData.Strip(SaveData)` and `ModSaveData.GetCurrentFile()`, forward to an internal overload `Strip(SaveData saveData, int loadedFileIndex)` so tests do not need an initialized `Game.Persistence` singleton just to indicate which save slot is active.

### 3.3 Abstracting File I/O and Unity Engine Calls

Several initialization and asset paths fail immediately outside a running Unity player because they invoke `Application.persistentDataPath`, `UnityEngine.Object`, or `Game.*` singletons. While Harmony `[HarmonyPatch]` classes in `Patches/` only trigger their `AccessTools` static initializers if referenced or patched via `Harmony.PatchAll()`, static field initializers on `ModInterface` run in its static constructor on the very first access to *any* `ModInterface` member.

*   **`ModInterface.Init` File Path Seam**: `ModInterface.Init()` currently relies on `_modSavePath` initialized at static construction time via `Path.Combine(Application.persistentDataPath, @"ModSaveData.json")`. Calling any `ModInterface` property in a headless test triggers that static constructor and throws outside Unity. Defer resolving `_modSavePath` into `Init(string modSavePath = null)` (falling back to `Application.persistentDataPath` only when `null` is passed) and split JSON parsing into an `internal static void LoadSaveFromJson(string json)` helper.
*   **`ScriptableObject` Instantiation in Tests**: Base-game definitions (`GirlDefinition`, `ItemDefinition`, `LocationDefinition`, `QuestionDefinition`, `CodeDefinition`, `DlcDefinition`) inherit from `Definition : ScriptableObject`. Outside Unity, `new GirlDefinition()` or `ScriptableObject.CreateInstance<T>()` may throw or warn. In test helpers, use `System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T))` (the same technique `ReplacementGenerator` uses for uninitialized objects) to construct lightweight `Definition` instances with populated fields (`id`, `girlName`, `baggageItemDefs`, etc.) for Tier 2 tests.
*   **`Game.*` Static Singletons**: Because `Game.Data`, `Game.Persistence`, `Game.Session`, and `Game.Manager` are defined in `Assembly-CSharp` with private or guard-railed setters (`Game.Session` only assigns when null or setting null; `Game.Manager` only assigns when null), Tier 2 code in `Hp2BaseMod` should avoid reaching into `Game.*` inside pure transformation methods. Where `SavePipeline.Clean` or `ModSaveFile` needs `Game.Data.Girls` or `Game.Data.Questions`, pass `GameDefinitionProvider` (or a lookup delegate) into an internal method so tests can supply definitions without booting `GameData`.

### 3.4 Keeping Harmony Patches and `[Expansion]` Classes as Thin Forwarders

`Hp2BaseMod`'s coding standards already mandate that Harmony patches remain thin forwarding layers that delegate meaningful work to `Expanded*` classes. Applying this consistently to the remaining logic-heavy patches maximizes what can be tested in Tier 2:

*   **`SaveFilePatches` and `GamePersistencePatches`**: Keep the Harmony `[HarmonyPatch]` classes strictly responsible for reading private fields via `AccessTools` (`f_saveData`, `f_inited`, `f_debugMode`) and forwarding to `SaveManager` or `SaveSlotReset`, which can then be tested directly via `InternalsVisibleTo`.
*   **`UiPatchController<T>` (`Ui/UiPatchController.cs`)**: The state machine (`None -> Running -> Applied -> Destroyed`) is currently coupled to `_core.StartCoroutine(Pipeline())` and `WaitForEndOfFrame`. While `Pipeline()` itself requires Unity, the state-transition guards (`Start()` ignoring calls when `_state != None`, `OnDestroy()` stopping the coroutine and calling `OnCleanup()` once) can be verified if coroutine start/stop is wrapped behind virtual protected hooks or tested in Unity PlayMode tests.
*   **`Hp2BaseMod.Analyzer` Verification**: Because `Hp2BaseMod.Analyzer` is a Roslyn `IIncrementalGenerator` with zero Unity runtime dependency, its diagnostics (`HP001`–`HP016`) and generated `[Expansion]` / `[InteropMethod]` code can be tested independently using `Microsoft.CodeAnalysis.CSharp` compilation tests in a separate analyzer test project.

## 4. Recommended Implementation Roadmap

To build test coverage safely without stalling on Unity/Harmony mocking, execute the plan in four incremental phases:

1.  **Phase 1 — Zero-Friction Baseline**: Add `Hp2BaseMod.Tests` and `[assembly: InternalsVisibleTo("Hp2BaseMod.Tests")]` to `Hp2BaseMod`. Write Tier 1 tests for `RelativeId`, `RangeSet<T>`, `IntSetChecker`, `OptionalValue<T>`, `IdIndexMap`, `StreamLog`, `ModData`, `GameStateFactoryRegistry`, and all `Extension/` utilities.
2.  **Phase 2 — `ModInterface` Seam & `ValidatedSet` Coverage**: Make `ModInterface._modSavePath` lazy so `ModInterface` can load headlessly, add `ModInterface.ResetForTesting()`, and add internal `ModData`/`ILogger` overloads to `ValidatedSet`. Write tests for `DataModRegistry`, all four `InsertStyle` modes, `GameDataModApplicator` priority ordering, `GameDefinitionProvider`, and `CodeDataMod`/`DlcDataMod`/`FavQuestionDataMod`.
3.  **Phase 3 — Save Isolation & Pipeline Coverage**: Add internal `ModData`/`ILogger` and `loadedFileIndex` overloads to `ModSaveIndexMaps`, `ModSaveData`, `ModSaveFile`, `ModSaveGirl`, and `SavePipeline`. Write comprehensive round-trip, legacy-migration, disabled-mod preservation, and hub-fallback tests using `FormatterServices.GetUninitializedObject` for `Definition` fixtures.
4.  **Phase 4 — State, Logic, and Optional Unity/Analyzer Tests**: Decouple `GameStateManager` and `GameStateLocation` helpers from `Game.Session`/`Game.Persistence` where pure, test `GameStateManager.ChangeState`, `GameStatePayloadConverter`, and `NormalGirlState`, and optionally add Roslyn compilation tests for `Hp2BaseMod.Analyzer` and Unity Test Runner PlayMode tests for `UiPatchController<T>` and texture/audio pipelines.

| Phase | Target Scope | Codebase Changes Required | Risk to Downstream Mods |
| :--- | :--- | :--- | :--- |
| **Phase 1** | Pure primitives, `ModData`, `GameStateFactoryRegistry`, `StreamLog`, extensions | `InternalsVisibleTo` only | None |
| **Phase 2** | `ValidatedSet`, `DataModRegistry`, `DataMod`s, `GameDataModApplicator`, `GameDefinitionProvider` | Lazy `_modSavePath`, `ResetForTesting()`, internal overloads | None (public API unchanged) |
| **Phase 3** | `ModSaveIndexMaps`, `ModSave*`, `SavePipeline`, `SaveUtility`, `CodeUtility` | Internal `ModData`/`ILogger`/`loadedFileIndex` parameters | None (public API unchanged) |
| **Phase 4** | `GameStateManager`, `GameStateLocation`, `GameStatePayloadConverter`, `UiPatchController<T>`, Analyzer | Virtual hooks / state-logic extraction | Low (verify `IExpansionCore<T>` and Harmony patch targets) |
