# Enum Usage and Handler-Class Replacement Analysis in Hp2BaseMod

In *HuniePop 2: Double Date* (`Assembly-CSharp`), 103 public enums define everything from puzzle resources and item categories to cutscene steps, logic conditions, and UI states. Because C# enums are compiled, closed value sets, any vanilla `switch` statement on an enum creates a hard extensibility wall: a downstream mod cannot add a new enum member without colliding with other mods or patching every `switch` site in the game. `Hp2BaseMod` already addresses this friction for several core gameplay systems by replacing enum-driven `switch` dispatch with `RelativeId`-keyed registries and polymorphic handler interfaces—a philosophy made explicit in `Hp2BaseMod`'s `[Deprecates(...)]` annotations, such as the deprecation on `PuzzleStatus.statusType` instructing callers to ask `IPuzzleState` for the specific rule they need rather than switching on a kind.

Despite that progress, a full audit of `Assembly-CSharp` and `Hp2BaseMod` shows that dozens of behavioral dispatch enums remain active in both vanilla managers and `Hp2BaseMod` expansions. Auditing these remaining enums separates the 103 base-game enums into three distinct groups: enums already replaced or bypassed by `Hp2BaseMod`, behavioral dispatch enums still in use that would benefit from handler-class replacements, and closed structural or utility enums that are best left as enums.

---

## 1. Enums Already Replaced or Bypassed — and Where Residual Coupling Lingers

`Hp2BaseMod` has already migrated the highest-traffic content and state enums onto `RelativeId` lookups and interface-based handlers registered through `DataModRegistry` (`ModInterface.DataMod`) or attached to `[Expansion]` wrappers. These migrations establish the template for any future enum replacement: vanilla enum values are mapped to default `RelativeId` instances during `DefaultGameDataHandler.CollectDefaultData`, while mods register new implementations under their own mod-scoped `RelativeId`.

The table below summarizes the vanilla enums that `Hp2BaseMod` has already replaced or bypassed, alongside the replacement mechanism and any residual enum usage that still persists.

| Vanilla Enum (`Assembly-CSharp`) | Members | Replacement Class / Interface (`Hp2BaseMod`) | Registration / Attachment Point | Residual Enum Usage |
| :--- | :---: | :--- | :--- | :--- |
| `ItemType` (+ `ItemDateGiftType`, `ItemFoodType`, `ItemShoesType`, `ItemUniqueType`) | 8 | `IItemGiftHandler`, `IItemStoreHandler`, `CategoryPrefix`, `IsPerishable` | `DataModRegistry.AddData(RelativeId, IItemGiftHandler)` and `ExpandedItemDefinition` | `ItemDataMod` and `DefaultGameDataHandler` still switch on `ItemType` for default mapping |
| `PuzzleResourceType` | 6 | `IPuzzleResource`, `ITokenHandler` | `DataModRegistry.AddData(RelativeId, IPuzzleResource)` and `AddData(RelativeId, ITokenHandler)` | `PuzzleResourceId`, `TokenDataMod`, and `ExpandedTokenDefinition` switch on vanilla values for mapping |
| `PuzzleAffectionType` | 4 | `IAffection` (`Affection`) | `DataModRegistry.AddData(RelativeId, IAffection)` and `ExpandedItemDefinition.Affection` | `FoodItemHandler`, `StaminaFoodItemHandler`, `ItemDataMod`, `TokenDataMod`, and `DefaultGameDataHandler` still switch on or reference it |
| `LocationType` | 4 | `IGameState`, `IGameStateFactory<T>` | `DataModRegistry.AddData<T>(RelativeId, IGameStateFactory<T>)` | `LocationManager.AtLocationType` is deprecated and throws; `IGameState` replaces it |
| `PuzzleStatusType` | 3 | `IPuzzleState`, `IPuzzleStateFactory` | `DataModRegistry.AddData(RelativeId, IPuzzleStateFactory)` | `PuzzleStatus.statusType` is deprecated; `ExpandedPuzzleStatus` delegates rules to `IPuzzleState` |
| `AbilityStepType` (+ `AbilityStepConditionType`, `TokenConditionType`, `TokenConditionTokenType`, `AbilityStepValueType`, `AbilityStepAilmentAlterType`, `AbilityStepVisualEffectEnergyType`) | 11 | `IScriptedAbility` | `ExpandedAbilityDefinition.ScriptedAbilityFactory` | Vanilla non-scripted abilities still execute through `AbilityManager` and `ExpandedAbilityManager` switches |
| `AilmentStepType`, `AilmentTriggerType` (+ `GirlConditionType`, `MatchConditionType`, `MatchConditionTokenType`, `MoveConditionType`, `MoveConditionTokenType`, `AilmentTriggerStepsProcessType`) | 18, 15 | `IScriptedAilment` | `ExpandedAilmentDefinition.ScriptedAilmentFactory` | `ExpandedAilmentManager` still switches on these enums for data-driven ailments |
| `LogicActionType` | 16 | `IFunctionalLogicAction` | Subclasses passed where `LogicAction` is expected (`LogicManagerPatch`) | Vanilla actions still dispatch on `LogicActionType` in `LogicManager.PerformAction` |
| `CutsceneStepType` | 28 | `IFunctionalCutsceneStep` (`FunctionalCutsceneStep`) | Instances added to cutscene step lists (`ExpandedCutsceneManager`) | `ExpandedCutsceneManager`, `GameDataLogUtility_Cutscene`, and `Randomizer` still switch on `CutsceneStepType` |
| `GirlExpressionType`, `GirlPartType`, `GirlStyleType` | 11, 18, 10 | `RelativeId` lookups (`GirlExpressionId`, `SpecialPartId`, `StyleId`, `UiDollSpecialEffect`) | `DataModRegistry.AddData(RelativeId, UiDollSpecialEffect)` and `IdIndexMap` | Vanilla `GirlExpressionType` and `GirlPartType` remain in `Assembly-CSharp` signatures |

Two structural gaps stand out even among these completed migrations. First, `DataModRegistry` holds a `_itemStoreHandlers` dictionary and passes it to `GameDefinitionProvider`, yet exposes `AddData(RelativeId, IItemGiftHandler)` without a matching public `AddData(RelativeId, IItemStoreHandler)` overload—forcing mods that want custom store category logic to attach `StoreHandler` directly on `ExpandedItemDefinition` rather than registering a reusable handler ID. Second, `FoodItemHandler` and `StaminaFoodItemHandler` both hardcode `PuzzleAffectionType.TALENT`, `FLIRTATION`, `ROMANCE`, and `SEXUALITY` inside their `CanGive` methods rather than querying `IAffection`, meaning custom affection types added via `IAffection` cannot be referenced by standard food or stamina-food gift conditions. Beyond these already-migrated systems, several active behavioral-dispatch enums remain untouched by handler abstractions.

---

## 2. Unreplaced Dispatch Enums: Proposed Handler Classes by Tier

Across `Assembly-CSharp` and `Hp2BaseMod`, 15 active behavioral-dispatch enums (grouped into 13 replacement targets) still control gameplay rules, condition evaluation, UI slot behavior, or cutscene/hub flow via hardcoded `switch` statements. Below, these candidates are grouped into three tiers based on how **practical** (scope of Harmony patches, save-compatibility risk, and API surface) and how **useful** (modder demand, elimination of downstream Harmony patches, and new mechanics unlocked) replacing them with handler classes would be.

### Tier 1: High Usefulness, High Practicality

These enums have clean, localized dispatch sites—often already partially patched by `Hp2BaseMod`—where introducing an interface or handler class immediately unlocks new mod capabilities with minimal save-format risk.

1. **`LogicConditionType` (12 members)**
   `LogicManager.IsConditionMet` switches on 12 fixed condition types (`LOCATION`, `DAYTIME`, `GIRL_PAIR`, `GIRL_ORIENTATION`, `WING_COUNT`, `FRUIT_COUNT`, `PUZZLE_RESOURCE`, `STORY_PROGRESS`, `FLAG_VALUE`, `IS_TUTORIAL`, `DIFFICULTY`, `DATE_TYPE`). `Hp2BaseMod` already patches `LogicManager.PerformAction` to support `IFunctionalLogicAction` and already prefixes `LogicManager.IsConditionMet` in `LogicManager_FunctionalLogicAction.cs` (`LogicManagerPatch`) to delegate `IS_TUTORIAL` and `DATE_TYPE` to `IPuzzleState`. Adding a sibling `IFunctionalLogicCondition` interface (with `bool IsMet()`) in that exact same prefix would give mods parity between custom logic actions and custom logic conditions without touching save files or data serialization.

2. **`ItemGiveConditionType` (10 members)**
   In vanilla `GiftManager`, and now duplicated identically across both `FoodItemHandler.cs` and `StaminaFoodItemHandler.cs` in `Hp2BaseMod`, `CanGive` runs a 9-case `switch` on `ItemGiveConditionType` (`BAGGAGE`, `UNIQUE_GIFTS`, `SHOES`, `PASSION`, `SENTIMENT`, `TALENT_LVL`, `FLIRTATION_LVL`, `ROMANCE_LVL`, `SEXUALITY_LVL`). Replacing this enum with an `IItemGiveCondition` interface (or a `Func<ExpandedItemDefinition, ExpandedGirlDefinition, PuzzleStatusGirl, PlayerFileGirl, bool, bool>` predicate on `ExpandedItemDefinition`, paired with a `DefaultData` lookup or `RelativeId` registry) would eliminate the duplicated `switch` block, remove hardcoded `PuzzleAffectionType` and `PuzzleResourceId` references from item handlers, and let mods define arbitrary gift prerequisites (such as custom resource thresholds or mod-specific flags).

3. **`ActionBubbleType` (3 members)**
   `UiWindowActionBubbles` switches on `DATE`, `TALK`, and `PHONE` when an action bubble is pressed. `Hp2BaseMod`'s `UiWindowActionBubblesPatch.cs` currently intercepts only `ActionBubbleType.DATE` to fire `DateLocationSelectedArgs`, while downstream `SingleDate` (`UiPrefabs.cs`) has to switch on `ActionBubbleType` itself to customize bubble behavior. Introducing an `IActionBubbleHandler` interface (or expanding `ActionBubblesUiHandler` in `UiHandlerRegistry`) keyed by `RelativeId` would let mods add custom location action bubbles or override `TALK` and `PHONE` cleanly without writing UI patches.

4. **`TalkWithType` (3 members)**
   `TalkManager.TalkWith` and `ExpandedTalkManager.cs` switch on `HER_QUESTION`, `FAVORITE_QUESTION`, and `BAGGAGE_CONVO`. While `IGirlTalkHandler` (`GirlTalkHandler`, `TelepathGirlTalkHandler`) already abstracts *how* a girl responds to questions, the set of top-level conversation categories remains locked to those three `TalkWithType` values. Replacing `TalkWithType` dispatch with a registered `ITalkTopicHandler` (or extending `IGirlTalkHandler` to return available topic handlers) would allow mods to introduce new conversation modes (such as custom lore chats, quest prompts, or post-game dialogue) during dates.

### Tier 2: High Usefulness, Moderate Practicality

These enums govern deeper gameplay loops or multi-site subsystems. Replacing them yields substantial modding power, but requires coordinating multiple manager methods, UI components, or data-mod serialization.

5. **`GirlValueType` (10 members)**
   `PlayerFileGirl.GetGirlValue` switches on 10 fixed metrics (`BAGGAGE_COUNT`, `UNIQUE_COUNT`, `SHOES_COUNT`, `DATE_GIFT_COUNT`, `TALENT_LEVEL`, `FLIRTATION_LEVEL`, `ROMANCE_LEVEL`, `SEXUALITY_LEVEL`, `MOST_FAV_LEVEL`, `LEAST_FAV_LEVEL`), which are consumed by `AbilityStepSubDefinition` and ability scaling. Like `ItemGiveConditionType`, `PlayerFileGirl.GetGirlValue` hardcodes `PuzzleAffectionType` levels. Replacing `GirlValueType` with an `IGirlValueProvider` (`int GetValue(PlayerFileGirl girl)`) registered by `RelativeId` would let abilities and mods scale off custom girl stats, custom affection types, or modded save data.

6. **`HubStepType` (6 members)**
   `HubManager.HubStep` and `ExpandedHubManager.cs` drive hub navigation through a 6-case `switch` (`ROOT`, `SLEEP`, `WINGS`, `NONSTOP`, `WARDROBE`, `ALBUM`). Although `GameStateHub` and `ExpandedHubManager.StateDeparting` wrap hub entry and departure, mods cannot easily inject a new hub menu or destination into the hub loop itself. Modeling hub steps as `IHubStepHandler` instances registered by `RelativeId` would turn the hub into an extensible state machine rather than a closed 6-branch switch.

7. **`AilmentHintType` (4 members)**
   `UiPuzzleAilmentSlot.cs` switches on 4 `AilmentHintType` values (`THRESHOLD`, `DISABLED`, `ENABLED`, `FLAG`) with zero `Hp2BaseMod` hooks. Even when a mod uses `IScriptedAilment` to bypass `AilmentStepType` and `AilmentTriggerType`, it cannot define custom hint-text formatting in the puzzle ailment UI without patching `UiPuzzleAilmentSlot`. Exposing an `IAilmentHintProvider` on `ExpandedAilmentDefinition` (or via `RelativeId`) is a clean, low-risk UI extension.

8. **`AilmentEnableType` (10 members)**
   In `AilmentManager`, `AilmentEnableType` switches across 10 passive modifier types (`TOKEN_WEIGHT`, `TOKEN_SPAWN_BLOCK`, `ADD_INVALID_TOKEN`, `ABILITY`, `ADJUST_OFFSET`, `ADD_NO_STAMINA_DEF`, `ADD_NO_MOVE_DEF`, `FORCE_MOVE_COST`, `FLAT_STAMINA_COST`). Mods that want data-driven ailments with custom passive modifiers currently have to rewrite the entire ailment in C# via `IScriptedAilment`. Introducing `IAilmentEnableHandler` would allow composable passive ailment modifiers alongside standard data definitions.

9. **`CutsceneStepDollTargetType` (4 members), `CutsceneStepSubCutsceneType` (4 members), & `CutsceneStepProceedType` (4 members)**
   `ExpandedCutsceneManager.cs` already supports `IFunctionalCutsceneStep` for custom step execution, yet still switches on `CutsceneStepDollTargetType` (`FOCUSED`, `GIRL_DEFINITION`, `ORIENTATION_TYPE`, `RANDOM`), `CutsceneStepSubCutsceneType` (`GIRL_PAIR`, `GIRL_PAIR_ROUND`, `INNER`, `STRAIGHT`), and `CutsceneStepProceedType` (`AUTOMATIC`, `INSTANT`, `STANDBY`, `WAIT`). Downstream `Randomizer` (`RandomizeUtil.cs`) also has to switch on `CutsceneStepSubCutsceneType` and `CutsceneStepType` to rewrite cutscenes. Extracting `ICutsceneDollTargetResolver` and `ISubCutsceneResolver` strategies would make cutscene targeting and branching extensible for mods that support more than two dolls or custom pairing rules.

### Tier 3: Moderate Usefulness, Lower Practicality

These enums are tightly coupled to `PlayerFile` save serialization, UI prefab hierarchies, or already have partial event-based workarounds in `Hp2BaseMod`.

10. **`PhotoSlotType` (4 members)**
    `UiPhotoSlot.cs` switches on `NORMAL`, `TUTORIAL`, `NYMPHOJINN`, and `KYU` with no `Hp2BaseMod` hooks. However, `ModInterface.RequestPlayerPhotos` and `ModEvents.RequestUnlockedPhotos` already let mods inject custom `PhotoDefinition` entries into the album, making a dedicated `IPhotoSlotProvider` only necessary if a mod needs distinct slot-rendering rules rather than additional photos.

11. **`ClockDaytimeType` (4 members)**
    Used across 13 `Assembly-CSharp` files and 11 `Hp2BaseMod` files—including `LocationManager`, `PlayerFile`, `UiBackgroundBar`, `UiCellphoneAppHeader`, `DefaultGameDataHandler`, and downstream `HuniePopUltimate` (`ModEventHandles.cs`)—`ClockDaytimeType` (`MORNING`, `AFTERNOON`, `EVENING`, `NIGHT`) assumes a 4-phase day cycle baked into location pools, backgrounds, and save slots. Replacing it with a `RelativeId`-registered `IDaytimeSlot` is theoretically possible for custom time systems, but the pervasive save-data and UI coupling makes the engineering cost high relative to modder demand.

12. **`GirlPairRelationshipType` (4 members)**
    `GirlPairRelationshipType` (`UNKNOWN`, `COMPATIBLE`, `ATTRACTED`, `LOVERS`) is persisted directly on `PlayerFileGirlPair`, switched in `PlayerFileGirlPairPatch.cs`, and checked in `ModInterface.RequestPlayerPhotos`, `UiAppRelationshipSlot`, and `UiWindowActionBubblesPatch`. Replacing it with a polymorphic `IRelationshipState` would allow custom relationship tiers, but would require migrating `PlayerFileGirlPair` save serialization and updating numerous UI checks.

13. **`CodeType` (2 members) & `DialogTriggerForceType` (2 members)**
    Both are small 2-member enums (`TOGGLE`/`UNLOCK` for `CodeType`; `NONE`/`DATE_LOCATION` for `DialogTriggerForceType`). `ModEvents.PostCodeSubmitted` already handles custom code effects, and `ExpandedUiDoll` already wraps `DialogTriggerForceType` checks. Wrapping either in a formal handler registry yields little practical benefit unless a mod needs fundamentally new code activation mechanics or custom dialog-forcing scopes.

---

## 3. Enums That Should Remain Enums

Not every `switch` on an enum in `Assembly-CSharp` represents an extensibility bottleneck. Replacing closed internal state machines, mathematical operators, or third-party library enums with registered handler classes would add indirection and allocation overhead without enabling meaningful mod content.

* **Internal Puzzle & UI State Machines**: `PuzzleGameState` (`INACTIVE`, `DROPPING`, `WAITING`, `MOVING`, `RESETTING`), `PuzzleSlotState` (`EMPTY`, `PREDROP`, `DROPPING`, `SETTLED`, `SLIDING`), `PuzzleRoundState`, `ButtonBehaviorState`, and `ButtonStateTransitionType` represent fixed lifecycle phases of a specific MonoBehaviour (`UiPuzzleGrid`, `UiPuzzleSlot`, `ButtonBehavior`). Extensibility here belongs in `IPuzzleState` or UI handler hooks, not in adding new slot-drop phases.
* **Math, Geometry, and Layout Primitives**: `NumberComparisonType`, `NumberCombineOperation`, `CardinalDirection`, `GradientDirection`, `RectToMatch`, `TextNumberFormatType`, and `InsertStyle` are closed mathematical or layout operators.
* **Fixed Configuration & Formatting Options**: `SettingDifficulty`, `SettingGender`, `AudioCategory`, `DialogLineFormat`, `EnergyTrailFormat`, `BannerTextAnimType`, `BannerTextShowType`, and `TooltipType` map directly to fixed Unity inspector/audio-mixer configurations.
* **Third-Party & Embedded Library Enums**: Enums from `Boomlagoon.JSON` (`JSONValueType`), `Coffee.UIExtensions` (`EffectArea`, `BlurMode`, `ColorMode`, `EffectMode`, `ShadowStyle`), and `SuperTextMesh` (`PitchMode`, `MaskMode`, `Alignment`, `DrawOrder`) are external library internals and should never be wrapped in mod registries.

Distinguishing these closed primitives from true behavioral-dispatch enums keeps the framework focused on high-leverage extension points, which are ranked below.

---

## 4. Practicality vs. Usefulness Ranking and Implementation Roadmap

To guide `Hp2BaseMod` maintenance, the 13 replacement targets covering the 15 candidate dispatch enums are ranked below on two 1–5 scales: **Usefulness** (5 = eliminates active downstream Harmony patches or unlocks major new moddable systems) and **Practicality** (5 = isolated dispatch site, zero save-schema breakage, fits existing `Hp2BaseMod` patterns).

| Rank | Enum Target (`Assembly-CSharp`) | Usefulness (1–5) | Practicality (1–5) | Composite Score | Proposed Replacement Pattern |
| :---: | :--- | :---: | :---: | :---: | :--- |
| 1 | `LogicConditionType` | 5 | 5 | 10 | `IFunctionalLogicCondition` checked in `LogicManager_FunctionalLogicAction.cs` |
| 2 | `ItemGiveConditionType` | 4 | 5 | 9 | `IItemGiveCondition` / predicate on `ExpandedItemDefinition` (removes duplicated switch in food handlers) |
| 3 | `ActionBubbleType` | 4 | 4 | 8 | `IActionBubbleHandler` / `ActionBubbleUiHandler` in `UiHandlerRegistry` |
| 4 | `TalkWithType` | 4 | 4 | 8 | `ITalkTopicHandler` integrated with `IGirlTalkHandler` and `ExpandedTalkManager` |
| 5 | `GirlValueType` | 4 | 3 | 7 | `IGirlValueProvider` registered by `RelativeId` for `PlayerFileGirl.GetGirlValue` |
| 6 | `HubStepType` | 4 | 3 | 7 | `IHubStepHandler` state-step registry in `ExpandedHubManager` |
| 7 | `AilmentHintType` | 3 | 4 | 7 | `IAilmentHintProvider` hooked into `UiPuzzleAilmentSlot` |
| 8 | `AilmentEnableType` | 4 | 3 | 7 | `IAilmentEnableHandler` complementing `IScriptedAilment` in `ExpandedAilmentManager` |
| 9 | `CutsceneStepDollTargetType` / `CutsceneStepSubCutsceneType` / `CutsceneStepProceedType` | 3 | 3 | 6 | Strategy interfaces (`ICutsceneDollTargetResolver`, `ISubCutsceneResolver`) in `ExpandedCutsceneManager` |
| 10 | `PhotoSlotType` | 2 | 4 | 6 | `IPhotoSlotProvider` (low urgency due to `ModEvents.RequestUnlockedPhotos`) |
| 11 | `ClockDaytimeType` | 3 | 2 | 5 | `IDaytimeSlot` registered by `RelativeId` (high save/UI coupling) |
| 12 | `GirlPairRelationshipType` | 3 | 2 | 5 | `IRelationshipState` (high `PlayerFileGirlPair` save/UI coupling) |
| 13 | `CodeType` / `DialogTriggerForceType` | 1 | 4 | 5 | `ICodeHandler` / `IDialogTriggerResolver` (minimal gain over `PostCodeSubmitted`) |

### Recommended Next Steps for Hp2BaseMod

1. **Close the residual loops in existing migrations first**: Expose `DataModRegistry.AddData(RelativeId, IItemStoreHandler)` to match `IItemGiftHandler`, and replace the hardcoded `PuzzleAffectionType` checks in `FoodItemHandler` and `StaminaFoodItemHandler` with `IAffection` lookups.
2. **Ship Tier 1 as low-risk, high-impact additions**: Implement `IFunctionalLogicCondition` alongside `IFunctionalLogicAction` in `LogicManagerPatch`, extract `IItemGiveCondition` from the food handlers, and generalize `UiWindowActionBubblesPatch` into a handler-based `ActionBubble` registry so downstream mods like `SingleDate` can drop their `ActionBubbleType` switches.
3. **Target Tier 2 subsystems as data-mod demand grows**: Tackle `GirlValueType` alongside `IAffection` cleanup, and introduce `IHubStepHandler` and `IAilmentHintProvider` when mods require custom hub destinations or custom ailment UI hints without full `IScriptedAilment` rewrites.
