# Analyzing Hp2BaseMod Class Registrations Against Assembly-CSharp

`Hp2BaseMod` serves as the central modding abstraction layer over *HuniePop 2*'s `Assembly-CSharp` codebase, replacing fragile per-mod Harmony patches with `RelativeId`-keyed data definitions, behavioral handler registries, priority-ordered UI handler pools, and expanded manager hooks. Across the twelve downstream mods in the repository—including `SingleDate`, `ExtraPairs`, `ExtraLocations`, `ExpandedWardrobe`, `Randomizer`, and `Hp2BaseModTweaks`—this architecture has already eliminated active `[HarmonyPatch]` attributes entirely.

Despite that coverage, comparing `Hp2BaseMod` against the full `Assembly-CSharp` type surface reveals specific structural gaps. Out of 16 top-level `Definition` types in `GameData`, 14 are registered while two remain unexposed; several behavioral registries inside `DataModRegistry` are partially wired without public registration methods; 76 of the game's 108 `Ui*` and `*Behavior` classes lack `UiHandlerRegistry` pools; and multiple core condition, reward, transition, and manager systems remain closed to mod-defined implementations. This analysis audits what `Hp2BaseMod` currently registers, contrasts it against `Assembly-CSharp`, and identifies the unregistered classes that should be exposed so mods can implement their own versions cleanly.

## 1. Core GameData Definitions: 14 of 16 Registered, With Two Overlooked Types

In `Assembly-CSharp`, static game configuration is organized into 16 `IData<T>` collections instantiated inside `GameData`, where each entry inherits from `Definition` (a `UnityEngine.ScriptableObject` with an `int id` and `bool active`). `Hp2BaseMod` mirrors most of this layer through `GameDataType`, `ModData`, `DataModRegistry.AddDataMod(...)`, `DefaultGameDataHandler`, and `GameDefinitionProvider`, translating mod-local `RelativeId` values into runtime integer IDs starting at `1,000,000` so mods never collide with vanilla IDs or one another.

The comparison below maps every `GameData` collection in `Assembly-CSharp` against its registration status in `Hp2BaseMod`, showing where coverage is complete and where two base-game `Definition` types are omitted.

| `Assembly-CSharp` Definition | `GameData` Collection | `Hp2BaseMod` Registration (`DataModRegistry`) | `Expanded*Definition` Wrapper | Status |
| :--- | :--- | :--- | :--- | :--- |
| `AbilityDefinition` | `Abilities` (`AbilityData`) | `AddDataMod(IGameDataMod<AbilityDefinition>)` | `ExpandedAbilityDefinition` | Registered |
| `AilmentDefinition` | `Ailments` (`AilmentData`) | `AddDataMod(IGameDataMod<AilmentDefinition>)` | `ExpandedAilmentDefinition` | Registered |
| `CodeDefinition` | `Codes` (`CodeData`) | `AddDataMod(IGameDataMod<CodeDefinition>)` | `ExpandedCodeDefinition` | Registered |
| `CutsceneDefinition` | `Cutscenes` (`CutsceneData`) | `AddDataMod(IGameDataMod<CutsceneDefinition>)` | `ExpandedCutsceneDefinition` | Registered |
| `DialogTriggerDefinition` | `DialogTriggers` (`DialogTriggerData`) | `AddDataMod(IGameDataMod<DialogTriggerDefinition>)` | `ExpandedDialogTriggerDefinition` | Registered |
| `DlcDefinition` | `Dlcs` (`DlcData`) | `AddDataMod(IGameDataMod<DlcDefinition>)` | `ExpandedDlcDefinition` | Registered |
| `EnergyDefinition` | `Energy` (`EnergyData`) | `AddDataMod(IGameDataMod<EnergyDefinition>)` | `ExpandedEnergyDefinition` | Registered |
| `GirlDefinition` | `Girls` (`GirlData`) | `AddDataMod(IGirlDataMod)` | `ExpandedGirlDefinition` | Registered |
| `GirlPairDefinition` | `GirlPairs` (`GirlPairData`) | `AddDataMod(IGirlPairDataMod)` | `ExpandedGirlPairDefinition` | Registered |
| `ItemDefinition` | `Items` (`ItemData`) | `AddDataMod(IGameDataMod<ItemDefinition>)` | `ExpandedItemDefinition` | Registered |
| `LocationDefinition` | `Locations` (`LocationData`) | `AddDataMod(IGameDataMod<LocationDefinition>)` | `ExpandedLocationDefinition` | Registered |
| `PhotoDefinition` | `Photos` (`PhotoData`) | `AddDataMod(IGameDataMod<PhotoDefinition>)` | `ExpandedPhotoDefinition` | Registered |
| `QuestionDefinition` | `Questions` (`QuestionData`) | `AddDataMod(IFavQuestionDataMod)` | `ExpandedQuestionDefinition` | Registered |
| `TokenDefinition` | `Tokens` (`TokenData`) | `AddDataMod(IGameDataMod<TokenDefinition>)` | `ExpandedTokenDefinition` | Registered |
| `PauseDefinition` | `Pause` (`PauseData`) | None | None | Unregistered |
| `DebugProfileDefinition` | `DebugProfiles` (`DebugProfileData`) | None | None | Unregistered |

In addition to the 14 registered `Definition` types, `GameDataType` and `ModData` define three virtual types—`Fruit`, `Affection`, and `SpecialEffect`—that do not correspond to standalone `Definition` classes in `Assembly-CSharp`, while `ExpandedStyleDefinition` and `ExpandedGirlSpecialPartDefinition` extend sub-definitions (`GirlOutfitSubDefinition`, `GirlHairstyleSubDefinition`, and `GirlSpecialPartSubDefinition`) via `GirlDataMod`.

The two omitted top-level definitions represent different levels of modding utility:

- **Unregistered `PauseDefinition` (`PauseData`)**: `PauseDefinition` defines `pauseName` and a recursive `subPauseDefinition`, and is referenced directly by `AudioGroup.pauseDefinition` and `TimeManager` for pause-group scoping (such as pausing audio or timers during specific overlays). Because `PauseDefinition` is absent from `GameDataType`, `DataModRegistry`, and `GameDefinitionProvider`, mods that introduce custom `AudioGroup`s, custom `GameState` overlays, or custom `CutsceneStepSpecial` pauses cannot register new pause categories or look up `PauseDefinition` instances by `RelativeId`.
- **Unregistered `DebugProfileDefinition` (`DebugProfileData`)**: `DebugProfileDefinition` stores `testMode` and a `PlayerData` snapshot for developer test profiles. While lower priority for end-user gameplay mods, registering it (or exposing a mod-accessible test-profile hook) would let modders and automated test harnesses define reproducible starting states without hand-constructing `PlayerFile` objects in code.

Beyond top-level `Definition`s, `Assembly-CSharp` contains 20 `SubDefinition` classes (excluding `PlayerData` and `PlayerFile*` save structures). `Hp2BaseMod` provides `DataMod` or `Info` wrappers for girl parts, bodies, expressions, hairstyles, outfits, special parts, dialog lines, questions, favorites, ability/ailment steps and triggers, and cutscene steps/branches/dialog options. However, three `SubDefinition` types—`AilmentHintSubDefinition` (only referenced inside `AilmentDataMod`), `LocationSpecialLabelSubDefinition`, and `AudioGroup`—lack standalone mod-registration or expansion wrappers, limiting mods that want to add conditional location labels or reusable audio groups across definitions.

## 2. Behavioral Registries and Half-Wired Extension Points

To let mods replace hardcoded `Assembly-CSharp` `switch` statements on enums like `ItemType`, `PuzzleAffectionType`, `PuzzleResourceType`, `TokenType`, and `PuzzleGameState`, `Hp2BaseMod` introduces behavioral interfaces registered through `DataModRegistry`, `ModInterface`, and `Expanded*Definition` delegates. Save persistence for modded state is handled through `IModSave`, `ModSaveData`, `ModSave*` wrappers (covering `PlayerFileGirl`, `PlayerFileGirlPair`, `PlayerFileFinderSlot`, `PlayerFileInventorySlot`, and `PlayerFileStoreProduct`), and `ModEvents` lifecycle hooks (`PreGameSave`, `PostGameSave`, `PreLoadPlayerFile`). Auditing the behavioral entry points shows a split between mature, fully wired registries and several half-wired systems where internal dictionaries exist without public registration methods.

The table below catalogs the behavioral and state extension points currently in `Hp2BaseMod` and highlights where registration is incomplete.

| System / Interface | Registration Entry Point | Lookup / Consumption | Registration Completeness |
| :--- | :--- | :--- | :--- |
| `IAffection` | `DataModRegistry.AddData(RelativeId, IAffection)` | `GameDefinitionProvider.GetAffection(RelativeId)` | Complete |
| `IPuzzleResource` | `DataModRegistry.AddData(RelativeId, IPuzzleResource)` | `GameDefinitionProvider.GetPuzzleResource(RelativeId)` | Complete |
| `ITokenHandler` | `DataModRegistry.AddData(RelativeId, ITokenHandler)` | `GameDefinitionProvider.GetTokenHandler(RelativeId)` | Complete |
| `IPuzzleStatusGirlState` | `DataModRegistry.AddData(RelativeId, IPuzzleStatusGirlState)` | `GameDefinitionProvider.GetPuzzleStatusGirlState(RelativeId)` | Complete |
| `IItemGiftHandler` | `DataModRegistry.AddData(RelativeId, IItemGiftHandler)` | `GameDefinitionProvider.GetItemGiftHandler(RelativeId)` | Complete |
| `UiDollSpecialEffect` | `DataModRegistry.AddData(RelativeId, UiDollSpecialEffect)` | `GameDefinitionProvider.GetSpecialEffect(RelativeId)` | Complete |
| `IGameStateFactory<T>` | `DataModRegistry.AddData<T>(RelativeId, IGameStateFactory<T>)` | `GameStateFactoryRegistry` / `ModInterface.GameState` | Complete |
| `IPuzzleStateFactory` | `DataModRegistry.AddData(RelativeId, IPuzzleStateFactory)` | `GameDefinitionProvider` / `ExpandedPuzzleManager` | Complete |
| `IExpInfo` | `DataModRegistry.AddExp(IExpInfo)` | `GameDefinitionProvider` (`ExpDisplays`) | Complete |
| `ICommand` | `ModInterface.AddCommand(ICommand)` | `ModInterface.TryExecuteCommand(...)` | Complete |
| `IItemStoreHandler` | **Missing in `DataModRegistry`** | `GameDefinitionProvider.GetItemStoreHandler(RelativeId)` | Half-wired (internal dict only) |
| `IGameDataMod<IGameState>` | **Missing in `DataModRegistry`** | `DataModRegistry.GameStateDataMods` (unused) | Half-wired (dead field) |
| `IGirlTalkHandler` | Direct field on `ExpandedGirlDefinition.TalkHandler` | `ExpandedTalkManager` | Uncentralized (no `DataModRegistry`) |
| `IScriptedAbility` | Delegate on `ExpandedAbilityDefinition.ScriptedAbilityFactory` | `ExpandedAbilityManager` | Factory-only (no `RelativeId` registry) |
| `IScriptedAilment` | Delegate on `ExpandedAilmentDefinition.ScriptedAilmentFactory` | `ExpandedAilmentManager` | Factory-only (no `RelativeId` registry) |
| `IFunctionalCutsceneStep` | Subclass `FunctionalCutsceneStep` | `ExpandedCutsceneManager` | Polymorphic-only |
| `IFunctionalLogicAction` | Subclass implementing `IFunctionalLogicAction` | `LogicManagerPatch` (`PerformAction_Prefix`) | Polymorphic-only |

Two concrete defects in `DataModRegistry` stand out from this audit:

1. **Missing `AddData(RelativeId, IItemStoreHandler)`**: `DataModRegistry` declares `private Dictionary<RelativeId, IItemStoreHandler> _itemStoreHandlers = new()`, passes it into `GameDefinitionProvider`, and `DefaultGameDataHandler` populates it with the six vanilla store handlers (`DateGiftStoreHandler`, `FoodStoreHandler`, `ShoeItemStoreHandler`, `SmoothieStoreHandler`, `UniqueItemStoreHandler`, and `MiscItemStoreHandler`). `GameDefinitionProvider` even exposes `public IItemStoreHandler GetItemStoreHandler(RelativeId id)`. However, `DataModRegistry` never exposes a public `AddData(RelativeId id, IItemStoreHandler itemStoreHandler)` method. As a result, a mod implementing `IItemStoreHandler` cannot register a reusable store handler by `RelativeId` in the central registry and must instead assign `ExpandedItemDefinition.StoreHandler` per item.
2. **Dead `GameStateDataMods` Field**: `DataModRegistry` declares `internal IEnumerable<IGameDataMod<IGameState>> GameStateDataMods => _gameStateDataMods` and clears `_gameStateDataMods` in `TryApplyDataMods`, yet has no `AddDataMod(IGameDataMod<IGameState>)` method—likely a leftover superseded by `AddData<T>(RelativeId, IGameStateFactory<T>)` and `GameStateFactoryRegistry`.

Similarly, `IGirlTalkHandler` (implemented by `GirlTalkHandler` and `TelepathGirlTalkHandler`) lives only as a mutable field on `ExpandedGirlDefinition.TalkHandler` rather than a `RelativeId`-keyed registry in `DataModRegistry`. Adding `AddData(RelativeId, IGirlTalkHandler)` would allow mods to share custom conversation-flow handlers across multiple modded girls cleanly.

## 3. UI Handler Pools: 32 Registered vs. 76 Unregistered UI and Behavior Classes

`ModInterface.Ui` (`UiHandlerRegistry`) is one of `Hp2BaseMod`'s most effective abstractions. By letting mods register priority-ordered `UiHandlerPool<T>` handlers for specific UI components, multiple mods can customize the same cellphone app, slot, or window without competing Harmony patches. However, `Assembly-CSharp` contains 108 `Ui*` and `*Behavior` classes, of which `UiHandlerRegistry` currently registers 32, leaving 76 unregistered. Several of those unregistered classes (`UiPuzzleGrid`, `UiPuzzleStaminaHint`, `UiTitleCanvas`, `UiDoll`, `ButtonBehavior`, `ButtonStateTransition`, and `EnergyTrailBehavior`) already have `Expanded*` patch wrappers or `ModEvents` hooks, but still lack `UiHandlerPool<T>` instances for priority-claimed mod overrides.

The table below groups the 76 unregistered `Ui*` and `*Behavior` classes by functional area and highlights the highest-value candidates for `UiHandlerRegistry` expansion.

| UI / Behavior Category | Registered in `UiHandlerRegistry` (32 Total) | Unregistered in `Assembly-CSharp` (76 Total) | High-Priority Candidates to Register |
| :--- | :--- | :--- | :--- |
| **Cellphone Apps & Core** | `CreditsApp`, `FinderApp`, `GirlsApp`, `PairsApp`, `PairApp`, `ProfileApp`, `NewApp`, `WardrobeApp`, `StatusApp`, `GiftsApp` | `UiCellphoneAppStore`, `UiCellphoneAppCode`, `UiCellphoneAppContinue`, `UiCellphoneAppErase`, `UiCellphoneAppHeader`, `UiCellphoneAppReconfig`, `UiCellphoneAppSettings`, `UiCellphone`, `UiCellphoneApp`, `UiCellphoneButton`, `UiCellphoneErrorMsg`, `UiCellphoneHubButton`, `UiCellphoneInventorySlot`, `UiCellphoneTrashZone` | `UiCellphoneAppStore`, `UiCellphoneAppCode`, `UiCellphoneAppHeader`, `UiCellphoneAppSettings`, `UiCellphoneInventorySlot`, `UiCellphoneTrashZone` |
| **App Slots & Controls** | `FinderSlot`, `GirlSlot`, `PairSlot`, `FavAnswer`, `SaveFileSlot`, `StyleSelectList`, `LevelMeter`, `LevelPlate`, `RelationshipSlot` | `UiAppStoreSlot`, `UiAppStoreSection`, `UiAppCheckBox`, `UiAppDisplaySlot`, `UiAppFileIconSlot`, `UiAppFilterButton`, `UiAppHeadSlot`, `UiAppMostLeastSlot`, `UiAppPairSide`, `UiAppRecordSlot`, `UiAppSaveFileBit`, `UiAppSelectListItem`, `UiAppSettingSelector`, `UiAppTitleBar` | `UiAppStoreSlot`, `UiAppStoreSection`, `UiAppHeadSlot`, `UiAppSettingSelector`, `UiAppMostLeastSlot` |
| **Windows & Dialogs** | `PhotosWindow`, `ItemNotifier`, `ActionBubbles` | `UiWindowDialogOptions`, `UiDialogOption`, `UiWindowWardrobe`, `UiWindowKyuButt`, `UiWindow` | `UiWindowDialogOptions`, `UiDialogOption`, `UiWindowWardrobe` |
| **Puzzle UI** | `PuzzleDateGiftsContainer` | `UiPuzzleGrid`, `UiPuzzleToken`, `UiPuzzleSlot`, `UiPuzzleAilmentContainer`, `UiPuzzleAilmentSide`, `UiPuzzleAilmentSlot`, `UiPuzzleDateGiftSlot`, `UiPuzzleGuideContainer`, `UiPuzzleStaminaHint` | `UiPuzzleGrid`, `UiPuzzleToken`, `UiPuzzleSlot`, `UiPuzzleAilmentSlot`, `UiPuzzleDateGiftSlot`, `UiPuzzleStaminaHint` |
| **Scene, Doll & Background** | `StatusPortrait`, `PhotoSlot`, `ItemSlot`, `TooltipItem`, `DollPart`, `BackgroundBar`, `BackgroundArt`, `BackgroundBlur` | `UiTitleCanvas`, `UiGameCanvas`, `UiStoryCanvas`, `UiInitCanvas`, `UiCanvas`, `UiDoll`, `UiDollPartSpecial`, `UiDollSpecialEffect` (in `DataModRegistry`), `UiDollSpecialEffectFairyWings`, `UiDollSpecialEffectGloWings`, `UiBackgroundFrame`, `UiBackgroundLocationInfo`, `UiBackgroundLocations`, `UiCoverArt`, `UiEffectsContainer`, `UiTooltip`, `UiTooltipSimple`, `UiStoryLight` | `UiTitleCanvas`, `UiDoll`, `UiDollPartSpecial`, `UiBackgroundLocationInfo`, `UiTooltipSimple` |
| **Behaviors** | `Cursor` (`CursorBehavior`), `ItemSlot` (`ItemSlotBehavior`) | `ButtonBehavior`, `ButtonStateTransition`, `DragBehavior`, `DropBehavior`, `ConditionsBehavior`, `EmitterBehavior`, `EnergyTrailBehavior`, `BannerTextBehavior`, `PopTextBehavior`, `SplashTextBehavior`, `NotificationBoxBehavior`, `MeterRollerBehavior`, `MousePanBehavior`, `AutoScrollBehavior`, `PauseBehavior` | `DragBehavior`, `DropBehavior`, `ButtonBehavior`, `EnergyTrailBehavior`, `PopTextBehavior` |

Three specific UI gaps stand out for modders trying to implement custom gameplay systems:

- **Store App and Store Slots (`UiCellphoneAppStore`, `UiAppStoreSlot`, `UiAppStoreSection`)**: While `Hp2BaseMod` includes `ExpandedUiAppStoreSlot` and `ModEvents.PopulateStoreProducts`, neither `UiCellphoneAppStore` nor `UiAppStoreSlot`/`UiAppStoreSection` has a `UiHandlerRegistry` pool. Mods adding new item categories, currencies, or store tabs cannot claim or restyle the store UI cleanly through `ModInterface.Ui`.
- **Puzzle Grid, Tokens, and Slots (`UiPuzzleGrid`, `UiPuzzleToken`, `UiPuzzleSlot`, `UiPuzzleAilmentSlot`)**: `Hp2BaseMod` provides `ExpandedUiPuzzleGrid` and `PrePuzzleStart`/`PostPuzzleStart` events, as well as `ITokenHandler` and `IPuzzleResource` for token mechanics. However, `UiPuzzleToken` and `UiPuzzleSlot` have no `UiHandlerPool`, preventing mods from hooking token/slot rendering, hover tooltips, or custom match visuals through the standard UI handler pattern.
- **Dialog Options Window (`UiWindowDialogOptions`, `UiDialogOption`)**: `PhotosWindow`, `ItemNotifier`, and `ActionBubbles` are all registered in `UiHandlerRegistry`, but `UiWindowDialogOptions` and `UiDialogOption` are omitted, leaving mods with no UI handler pool for custom branching dialog UI.

## 4. System Managers, Conditions, and Puzzle Sub-Systems

At the gameplay-logic layer, `Assembly-CSharp` is driven by 20 `SystemManager` and `MonoBehaviour` manager classes, alongside hardcoded enum-driven condition evaluators, puzzle round/slot state machines, and location transition routines.

### System Managers: 10 Expanded vs. 10 Unexpanded

`Hp2BaseMod` wraps or patches 10 of the 20 managers (`AbilityManager`, `AilmentManager`, `CutsceneManager`, `GiftManager`, `HubManager`, `LocationManager`, `LogicManager`, `PuzzleManager`, `TalkManager`, and `WindowManager`), exposing events and expansion hooks for them. The remaining 10 managers have no `Expanded*` wrapper or mod-registration interface:

- **Gameplay & Presentation Managers**: `AudioManager`, `DialogManager`, `DragDropManager`, `TimeManager`, `UiManager`, and `SettingManager`. Mods cannot register custom `AudioCategory` channels, custom `DialogLineFormat` processors (beyond `ModEvents.PurifyDialogText`), custom `DraggableType` drag-and-drop behaviors, or custom persistent settings tabs in `SettingManager`.
- **Core / Platform Managers**: `GameManager`, `PlatformManager`, `SteamManager`, and the `SystemManager` base class. While `PlatformManager` and `SteamManager` are platform-specific, `SettingManager` and `AudioManager` are common targets for quality-of-life and total-conversion mods.

### Unregistered Condition Evaluators, Rewards, and Transitions

One of the sharpest asymmetries in `Hp2BaseMod` is between **actions/effects** (which are increasingly polymorphic and mod-extensible) and **conditions/sub-states** (which remain locked to vanilla `Assembly-CSharp` enums):

- **No `IFunctionalLogicCondition`**: `LogicManagerPatch` intercepts `LogicManager.PerformAction` for `IFunctionalLogicAction`, allowing mods to define arbitrary C# logic actions. By contrast, `LogicManagerPatch.IsConditionMet_Prefix` only overrides `LogicConditionType.IS_TUTORIAL` and `LogicConditionType.DATE_TYPE` to query `IPuzzleState`; there is no `IFunctionalLogicCondition` interface for mods to implement custom `LogicCondition` checks in cutscenes, dialog triggers, or branches.
- **Unregistered Puzzle & Ailment Condition Types**: `Assembly-CSharp` evaluates `GiftCondition`, `GirlCondition`, `MatchCondition`, `MoveCondition`, and `TokenCondition` (`TokenConditionSet`) via fixed enum `switch` blocks (`GiftConditionType`, `GirlConditionType`, `MatchConditionType`, `MoveConditionType`, `TokenConditionType`). None of these have functional interfaces or `DataModRegistry` registries, meaning mods creating custom abilities or ailments must either use `IScriptedAbility`/`IScriptedAilment` to bypass the step system entirely or stay within vanilla condition enums.
- **Unregistered `IPuzzleReward` and `ISlotReward`**: `Hp2BaseMod` defines `IPuzzleReward` and `ISlotReward` (implemented by `SlotPuzzleReward` and `TokenPuzzleReward` and consumed by `ExpandedPuzzleSet` and `ExpandedEnergyTrailBehavior`), yet neither interface has a `DataModRegistry` registration method or `RelativeId` lookup, restricting custom post-match or slot-based reward types.
- **Hardcoded `PuzzleRoundState` and `PuzzleSlotState`**: `Hp2BaseMod` registered `IPuzzleStateFactory` (replacing `PuzzleGameState`) and `IPuzzleStatusGirlState` (replacing hardcoded girl states), which enabled mods like `SingleDate`. However, `PuzzleRoundState` and `PuzzleSlotState` remain closed enums, limiting mods that want to introduce new puzzle turn phases or special board-slot behaviors.
- **Unregistered Location Transitions**: `Hp2BaseMod` implements `ModLocationTransitionNormal` for `LocationManager`, but there is no `ILocationTransition` (or `LocationTransitionType`) registry in `DataModRegistry` for mods to register custom arrival/departure transition sequences.

Addressing these manager, condition, and sub-state gaps alongside the half-wired `DataModRegistry` and `UiHandlerRegistry` omissions gives a clear roadmap for expanding `Hp2BaseMod`'s registration surface.

## 5. Prioritized Recommendations for Expanding Registration

To maximize modder capability while preserving `Hp2BaseMod`'s zero-Harmony-patch architecture for downstream mods, future registration additions should follow three tiers of priority.

1. **Tier 1 — Complete Half-Wired `DataModRegistry` Entry Points (Immediate Wins)**:
   - Add `public void AddData(RelativeId id, IItemStoreHandler itemStoreHandler)` to `DataModRegistry` so mods can register reusable store handlers alongside `IItemGiftHandler`.
   - Add `public void AddData(RelativeId id, IGirlTalkHandler talkHandler)` to `DataModRegistry` and wire `GameDefinitionProvider.GetGirlTalkHandler(RelativeId)` so custom talk handlers are centrally discoverable rather than attached ad hoc to `ExpandedGirlDefinition`.
   - Clean up or implement `GameStateDataMods` (`AddDataMod(IGameDataMod<IGameState>)`) if data-only game state mods are intended, or remove the dead field to clarify that `AddData<T>(RelativeId, IGameStateFactory<T>)` is the sole registration path.

2. **Tier 2 — Register High-Traffic Missing UI Pools and Definitions**:
   - Add `UiHandlerPool<T>` entries to `UiHandlerRegistry` for `UiCellphoneAppStore`, `UiAppStoreSlot`, `UiAppStoreSection`, `UiWindowDialogOptions`, `UiDialogOption`, `UiPuzzleGrid`, `UiPuzzleToken`, `UiPuzzleSlot`, `UiPuzzleAilmentSlot`, `UiTitleCanvas`, and `UiDoll`.
   - Register `PauseDefinition` (`GameDataType.Pause`) in `DataModRegistry`, `ModData`, and `GameDefinitionProvider` so modded `AudioGroup`s and custom overlays can define and reference their own pause scopes by `RelativeId`.
   - Expose `UiHandlerPool<T>` or `DataModRegistry` hooks for `DragBehavior` and `DropBehavior` to support custom inventory or puzzle drag-and-drop interactions.

3. **Tier 3 — Open Closed Condition, Reward, and Manager Systems**:
   - Introduce `IFunctionalLogicCondition` (mirroring `IFunctionalLogicAction`) in `LogicManagerPatch.IsConditionMet_Prefix`, and consider functional interfaces for `GirlCondition`, `GiftCondition`, `MatchCondition`, `MoveCondition`, and `TokenCondition` so custom steps can use custom predicates without abandoning data-driven definitions.
   - Add `DataModRegistry` registration for `IPuzzleReward` / `ISlotReward` and `ILocationTransition` (for custom `LocationTransitionType`s).
   - Add `ExpandedSettingManager` and `ExpandedAudioManager` (or `ModEvents` hooks for `SettingManager` and `AudioManager`) to let mods register custom settings controls and audio categories without Harmony patches.
