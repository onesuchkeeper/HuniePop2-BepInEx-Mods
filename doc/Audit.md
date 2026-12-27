# Codebase Audit Guide & Review Checklist

This document is the master checklist for auditing the **HuniePop2-BepInEx-Mods** repository. Use it during codebase reviews to verify architectural consistency, code quality, mod isolation, analyzer compliance, and documentation accuracy across `Hp2BaseMod`, its tooling, and all dependent mods.

---

## Audit Scope & Exclusions

### In-Scope Projects
- **Core & Tooling:** `Hp2BaseMod`, `Hp2BaseMod.Analyzer`, `Hp2BaseMod.Tests`, `DataLoader`, `DataLoader.Tests`, `Hp2BaseModTweaks`, `ReplacementGenerator`
- **Dependent Content & Gameplay Mods:** `SingleDate`, `RepeatThreesome`, `Randomizer`, `HuniePopUltimate`, `ExtraLocations`, `ExtraPairs`, `ExpandedWardrobe`, `AnniversaryTitle`, `MidSingleDatePhotos`, `HiraganaLogo`, `Cheat`, `RogueDate`
- **Documentation & Distribution:** `README.md`, `doc/`, `<Mod>/page.md`, `ItchPages/`

### Out of Scope (Do Not Audit Style/Architecture)
- `Assembly-CSharp/` (decompiled base-game reference code; only reformat if copied/adapted into contributor-authored files)
- `Unity/`, `lib/`, `Utility/` (external tools, Unity editor project, binary dependencies)
- Generated files (`*/README.md` when generated from `page.md`, `ItchPages/*/description.html`, `obj/`, `bin/`, Roslyn `*.g.cs`)

---

## 1. Coding Standards (`doc/CodeStandards.md`)

Verify every contributor-authored `.cs` file against [CodeStandards.md](doc/CodeStandards.md):

### Runtime & Formatting
- [ ] **Unity 2019.4 Mono / `netstandard2.0` compatibility:** No modern .NET APIs or syntax unsupported by the target runtime/compiler configuration.
- [ ] **Indentation & Braces:** 4 spaces only (no tabs). Allman braces (`{` and `}` on their own lines) for all types and multi-line blocks.
- [ ] **Single-line control flow:** Allowed only when the entire statement and body fit on one line (`if (x == null) return;`). `else`, `catch`, and `finally` **always** use braces.
- [ ] **No vertical alignment padding:** No extra spaces added to align declarations, assignments, operators, comments, or `.` in chained calls.
- [ ] **Line wrapping:** Long member chains, argument lists, and initializers indent continuation lines exactly once relative to the initial expression.

### Naming & Typing
- [ ] **Type & member casing:** `PascalCase` for types, interfaces (`I`-prefixed), generic params (`T`-prefixed), properties, methods, events, and enum types/values; `camelCase` for locals and parameters; `ALL_CAPS_SNAKE_CASE` for `const` and `static readonly` pseudo-constants.
- [ ] **`var` usage:** `var` is used everywhere the compiler can infer the type; explicit local types appear only when required for compilation (e.g., uninitialized declaration).
- [ ] **Private field marker convention:**
  - `_camelCase` for standard private fields.
  - `x_camelCase` for fields accessed **exclusively** via getter.
  - `_camelCase_x` for fields accessed **exclusively** via setter.
  - `x_camelCase_x` for fields accessed via both getter and setter.
  - Declaring class never bypasses the intended accessor to touch `x_` / `_x` fields directly.

### Structure, Visibility & Comments
- [ ] **Explicit access modifiers:** Every type member explicitly declares an access modifier (`internal` by default; `public` only for intentional supported library API).
- [ ] **Backing fields over auto-properties:** Non-trivial classes (with behavior beyond simple data storage/DTOs) use explicit private backing fields and explicit properties.
- [ ] **Member ordering:** Strictly ordered top-to-bottom:
  1. Constants
  2. Public nested types
  3. Public properties (with private backing fields directly beneath each property)
  4. Private and protected fields
  5. Constructors
  6. Initialization methods
  7. Cleanup methods
  8. Other methods (grouped by topic, not split solely by access level)
  9. Event-handler methods
- [ ] **File-scoped namespaces:** Uses `namespace ...;` and cohesive file grouping (do not split tightly coupled Expansion/extension/patch types needlessly).
- [ ] **Comments & XML docs:** All `public` APIs have XML doc comments (`/// <summary>...`). Inline comments explain *why* (intent, game quirks, invariants), never *what*.
- [ ] **No unfinished/dead markers:** Zero `TODO`, `FIXME`, commented-out code, temporary debug logging, or placeholder implementations.

### Error Handling & Logging
- [ ] **Centralized logging:** Uses `ModInterface.Log` exclusively (no `UnityEngine.Debug.Log`, `Console.WriteLine`, or custom BepInEx logger calls bypassing `ModInterface.Log`).
- [ ] **Load-time vs. runtime exceptions:** Load-time failures propagate unless a documented recovery path exists. Runtime gameplay/UI paths catch expected failures, log operation + relevant IDs/state, and never silently swallow exceptions.

---

## 2. Attributes, Source Generators & Plugin Lifecycle

Check that mods leverage `Hp2BaseMod` attributes and `Hp2BaseMod.Analyzer` code generation instead of manual boilerplate (see [Hp2BaseModPlugin.cs](Hp2BaseMod/PluginSupport/Hp2BaseModPlugin.cs), [ExpansionAttributes.cs](Hp2BaseMod/PluginSupport/ExpansionAttributes.cs), [DataModAttribute.cs](Hp2BaseMod/PluginSupport/DataModAttribute.cs), and [DiagnosticStrings.cs](Hp2BaseMod.Analyzer/DiagnosticStrings.cs)):

- [ ] **`Hp2BaseModPlugin` base class:** Plugin class inherits `Hp2BaseModPlugin` (not raw `BaseUnityPlugin`), passes `MyPluginInfo.PLUGIN_GUID` to `base(...)`, is declared `partial`, and calls `base.Awake()` if `Awake()` is overridden.
- [ ] **`[DataMod(typeof(...))]` usage:** Standalone data mod classes (`IGameDataMod<T>`, `IGirlDataMod`, `IGirlPairDataMod`, `IFavQuestionDataMod`) with parameterless constructors use `[DataMod]` for automatic `PreDataMods` registration via `RegisterDataMods()` instead of manual `ModInterface.DataMod.AddDataMod(...)` registration blocks where practical.
- [ ] **`[UiHandler(typeof(...))]` usage:** UI customizations targeting any of the 32 types registered in `UiHandlerRegistry` inherit the corresponding handler base class, carry `[UiHandler(typeof(TargetType))]`, and are declared `partial` so wrappers, session factories, and `RegisterUiHandlers()` generate automatically.
- [ ] **`[InteropMethod]` usage:** Cross-mod callable methods live on the `partial` `Hp2BaseModPlugin` subclass and use `[InteropMethod]` instead of manual `ModInterface.RegisterInterModValue(...)` delegate wiring. Consumers use `ModInterface.TryGetInterModValue<T>` with appropriate `[BepInDependency]` (soft or hard).
- [ ] **`[Expansion(typeof(...))]` usage (in `Hp2BaseMod`):**
  - Partial `Expanded<BaseType>` class matches naming convention (`HP006`, `HP010`).
  - Persistent game-data expansions use `HasModId = true` and `RelativeId`-keyed lookups; runtime Unity/UI expansions key by core object reference and remove entries on `OnDestroy`.
  - `Fields` and `Methods` lists on `[Expansion]` are valid (`HP013`–`HP015`) and avoid colliding manual `Get`/`Destroy`/`ModId` members (`HP012`).
  - Overridden, deprecated, or repurposed vanilla members carry `[Deprecates]`, `[Overwrites]`, or `[Repurposes]` with clear replacement guidance (`HP001`–`HP003`, `HP009`).
- [ ] **Clean analyzer build:** Solution builds with zero `HP004`–`HP025` errors/warnings, and no unaddressed `HP001`–`HP003` deprecation warnings in dependent mods.

---

## 3. JSON DataMods (`Hp2BaseMod.JsonData.*`) vs. C# Definitions

Review static content definitions across mods against [dataloader-and-json-gamedatamods-guide.md](doc/Reference%20Guides/dataloader-and-json-gamedatamods-guide.md):

- [ ] **Static data externalized to JSON where practical:** Cutscenes, dialog triggers, items/baggage metadata, locations, photos, favorite questions, girl definitions/body parts, girl pairs, abilities, ailments, tokens, energy, codes, and DLCs that do not require C# runtime logic are stored as `DataDocument<T>` JSON files and loaded via `*FileManager.LoadFromDirectory(...)` / `FromDefinition` / `ToDataMod()` during `PreDataMods` rather than verbose C# object graphs.
- [ ] **Behavioral/functional logic stays in C#:** Scripted implementations (`IFunctionalCutsceneStep`, `IScriptedAbility`, `IScriptedAilment`, `IFunctionalLogicAction`, `UiProvider`, `IItemGiftHandler`, `IItemStoreHandler`, `IGameStateFactory<T>`, `IPuzzleStateFactory`) remain in C#, paired cleanly with JSON metadata/cutscenes where helpful (e.g., `ExtraPairs` pattern).
- [ ] **Portable `DataDocument<T>` IDs:** JSON files declare `"Sources"` mapping assumed indices to mod GUIDs (and `"-1"` / `"HP2"` for vanilla) rather than hardcoded runtime IDs (`1000000+`).
- [ ] **Portable relative asset & bundle paths:** `AudioClipJson` and `SpriteJson` use paths relative to the JSON directory (`ModPathUtility`), and any C# plugin sharing an AssetBundle with JSON mods mounts it via `ModAssetCatalog.GetOrLoadBundle(...)` / `RegisterLoadedBundle(...)` to prevent duplicate Unity AssetBundle loads.
- [ ] **Zero unnecessary `DataLoader` dependency:** Dependent mods loading JSON files reference `Hp2BaseMod.JsonData.*` / `Hp2BaseMod.Serialization` directly without taking a dependency on `DataLoader`.

---

## 4. Encapsulation of Logic, Polymorphism & Avoiding Enums

Audit domain modeling and object-oriented boundaries (see [CodeStandards.md](doc/CodeStandards.md), [hp2basemod-enum-replacement-analysis.md](doc/Planning/hp2basemod-enum-replacement-analysis.md), and [hp2basemod-registered-classes-analysis.md](doc/Planning/hp2basemod-registered-classes-analysis.md)):

### Avoiding Enums & Closed Switches
- [ ] **No enums as instance identifiers:** Zero custom enums used to identify girls, items, locations, ailments, abilities, photos, game states, puzzle states, resources, or other extensible content—use `RelativeId` instances instead.
- [ ] **No behavioral dispatch enums for extensible domains:** Avoid introducing new enums where new behaviors/variants could be added by other mods or future expansions; replace `switch (enumVal)` dispatch with polymorphic interfaces and `DataModRegistry` / factory registries (e.g., `IGameState`, `IPuzzleState`, `IAffection`, `IPuzzleResource`, `ITokenHandler`, `IItemGiftHandler`, `IItemStoreHandler`, `IScriptedAbility`, `IScriptedAilment`, `IFunctionalCutsceneStep`, `IFunctionalLogicAction`, `IPuzzleStatusGirlState`, `IExpInfo`, `ICommand`).
- [ ] **Track base-mod extensibility gaps:** Flag any enum switches or closed types in `Hp2BaseMod` forcing workarounds in dependent mods (e.g., `LogicConditionType` / `IFunctionalLogicCondition`, `ItemGiveConditionType` / `IItemGiveCondition`, `ActionBubbleType`, `TalkWithType`, `GirlValueType`, `HubStepType`, `AilmentHintType`, `AilmentEnableType`, missing `DataModRegistry.AddData(RelativeId, IItemStoreHandler)`, dead `GameStateDataMods`, or missing `UiHandlerRegistry` pools such as `UiCellphoneAppStore`, `UiPuzzleGrid`, `UiPuzzleSlot`, `UiWindowDialogOptions`).

### Encapsulation & Maintainability
- [ ] **Thin entry points (`Plugin.cs` & Harmony patches):** `Plugin.cs` only handles configuration binding, event wiring, and delegating initialization; substantial logic lives in cohesive domain/handler/service classes.
- [ ] **No leaked mutable internals:** Expansions and services expose intentional methods/properties that preserve invariants rather than public mutable fields or raw internal dictionaries/lists.
- [ ] **DRY & shallow nesting:** Eliminate duplicated logic (e.g., duplicated `switch` blocks or repeated UI setup across slots/handlers); extract shared helpers or base classes; keep functions small with early returns.
- [ ] **Lifecycle & memory hygiene:** Every event subscription (`ModInterface.Events`, `ExpandedLocationManager`, UI element events, `SceneManager`) has a matching unsubscribe in `OnDestroy` / `Dispose`. Destroyed Unity objects are never retained in static maps or expansion caches.
- [ ] **Hot-path allocation discipline:** No LINQ allocations, delegate/closure captures, temporary collections, or unnecessary string formatting inside `Update`, `LateUpdate`, repeated UI refresh loops, or high-frequency patches.

---

## 5. Eliminating Harmony Patches in Dependent Mods

Dependent mods should **never** carry `[HarmonyPatch]` attributes (or manual `Harmony.Patch` calls) when `Hp2BaseMod` already covers—or should cover—the extension point (see [03-events-and-lifecycle.md](doc/Starter%20Guide/03-events-and-lifecycle.md)):

- [ ] **Audit every `[HarmonyPatch]` and `Harmony` instance outside `Hp2BaseMod`:** Search all non-`Hp2BaseMod` projects (known targets to inspect include `SingleDate/Patches/*`, `ExtraPairs/Cutscenes/TiffanyAudreyCutscenes.cs`, `RogueDate/Patches/*`, plus any `Harmony.CreateAndPatchAll` calls).
- [ ] **Replace with existing `Hp2BaseMod` abstractions where available:**
  - Lifecycle/travel/dialog/save/store hooks $\rightarrow$ `ModInterface.Events` & `ExpandedLocationManager` events
  - Global UI/gameplay toggles $\rightarrow$ `ModInterface.State` (`ModState`)
  - Custom locations/modes & puzzle rules $\rightarrow$ `IGameState` / `IGameStateFactory<T>` and `IPuzzleState` / `IPuzzleStateFactory`
  - UI overrides/extensions $\rightarrow$ `[UiHandler]` pools (`ModInterface.Ui`)
  - Custom logic/cutscenes/abilities/ailments $\rightarrow$ `IFunctionalLogicAction`, `IFunctionalCutsceneStep`, `IScriptedAbility`, `IScriptedAilment`
- [ ] **Promote missing hooks into `Hp2BaseMod`:** If a dependent mod patches base-game code because `Hp2BaseMod` lacks an event, `UiHandlerPool`, `IGameState`/`IPuzzleState` capability, or polymorphic interface, document the gap and move the thin Harmony hook into `Hp2BaseMod` behind a clean public API.
- [ ] **Audit `Hp2BaseMod` patches themselves:** Verify every Harmony patch in `Hp2BaseMod` is a thin forwarding shim into an `Expanded*` class or `ModEvents`, caches any reflected `MethodInfo`/`FieldInfo` in `static readonly` fields, and targets the narrowest stable method signature.

---

## 6. `RelativeId`, Save Isolation, Assets & Runtime Safety

Verify runtime correctness and cross-mod safety across the ecosystem:

- [ ] **`RelativeId` discipline:** Zero hardcoded raw integer IDs for modded content; vanilla IDs use `-1` / built-in constants (`GirlId`, `LocationId`, `ItemId`, `GameStateId`, `PuzzleStateId`, `PuzzleResourceId`, `StyleId`, etc.); mod IDs derive from `ModId` (`ModInterface.GetSourceId(guid)`).
- [ ] **Data initialization ordering:** No access to `ModInterface.GameData`, `Game.Data`, or `AssetProvider.GetInternal*` prior to `ModEvents.PostDataMods`. All `RequestInternal*` calls happen during `Awake` or `PreDataMods`.
- [ ] **Save isolation & cleanup:** Custom mod persistence uses `ModInterface.GetSourceSave` / `SetSourceSave` (via `PreLoadPlayerFile` / `PreGameSave`), `IModSave`, or `IGameStatePayload` (`IsSavable`), never corrupting `HP2SaveData1.dat`. Uninstalling a mod leaves saves loadable without exceptions.
- [ ] **BepInEx dependency & config hygiene:** `[BepInDependency]` attributes accurately list hard and soft dependencies (`Hp2BaseMod`, `Hp2BaseModTweaks`, `SingleDate`, etc.); config entries use clear section/key constants, sensible defaults, and `Config.Bind` descriptions.
- [ ] **Asset & texture efficiency:** Cached disk textures use `TextureInfoCache` / `TextureUtility` presets; static UI sprites set `readOnly: true`; modded `UnityEngine.UI.Image` components respect `SpriteUtility.ConfigureModdedImage` / `ModInterface.State.UseSpriteMeshForModdedImages` when needed.
- [ ] **Inline text syntax correctness:** Verify markup matches rendering component per [inline-text-syntax-guide.md](doc/Reference%20Guides/inline-text-syntax-guide.md) (`UnityEngine.UI.Text` dialog lines use `▸` pauses and Unity Rich Text without unmatched `[`; `SuperTextMesh` tooltips/store labels use `<c=...>`, `<q=...>`, or `ColorizeText` `[[key]text]`).
- [ ] **Build & project configuration:** `.csproj` files consistently target `netstandard2.0`, reference `Hp2BaseMod.Analyzer` properly, avoid broken/machine-specific hardcoded paths where avoidable (or document `PostBuild` assumptions), and register in `Hp2BaseMod.sln` if active.

---

## 7. Documentation (`page.md`, `ItchPages/`, & `doc/`)

Verify user-facing and developer documentation stays accurate and generator-clean (see [WRITING_PAGES.md](doc/Reference%20Guides/WRITING_PAGES.md)):

### Per-Mod `page.md` & `ItchPages` Checks
- [ ] **Coverage:** Every releasable mod folder has a `page.md` (check coverage for `Hp2BaseMod`, `DataLoader`, `SingleDate`, `RepeatThreesome`, `Randomizer`, `HuniePopUltimate`, `ExtraLocations`, `ExtraPairs`, `ExpandedWardrobe`, `AnniversaryTitle`, `MidSingleDatePhotos`, `HiraganaLogo`, and evaluate whether `Hp2BaseModTweaks`, `Cheat`, and `RogueDate` need `page.md` or intentional omission notes).
- [ ] **Single source of truth:** Only `page.md` is edited; `<Mod>/README.md` and `ItchPages/<Mod>/description.html` are regenerated via `ItchPages/mdToItchHtml.py` and never manually edited out of sync.
- [ ] **Generator validation:** Running `python mdToItchHtml.py --dry-run` in `ItchPages/` completes with **zero warnings** (`!` lines).
- [ ] **Directives & metadata:**
  - `<!-- dependencies ... -->`, `<!-- contributions ... -->`, `<!-- mod-grid -->`, `<!-- itch-only -->`, and `<!-- readme-only -->` blocks are properly closed, non-nested, and match actual plugin dependencies and contributors.
  - `ItchPages/mods.csv` has accurate `name`, `title`, `url`, and `cover` entries; `ItchPages/contributors.csv` has current contributor links.
- [ ] **Links & Markdown:** Relative image, file, folder, and `../OtherMod/page.md` links resolve; literal `#12` or `@name` strings are wrapped in backticks; no unsupported `~subscript~` or unclosed HTML comments.
- [ ] **Factual accuracy:** Listed features, config file paths (`BepInEx/config/<PLUGIN_GUID>.cfg`), console `/commands`, secret codes, DLC notes, and install folder names match the current implementation.

### Developer Docs (`README.md` & `doc/`)
- [ ] **Sync with code reality:** Check [README.md](README.md), [doc/Starter Guide/](doc/Starter%20Guide), and [doc/Reference Guides/](doc/Reference%20Guides) against current APIs and analyzer rules (for example: verify `HP020`–`HP025` for `[DataMod]` are documented in [roslyn-analyzer-diagnostics-and-deprecations-guide.md](doc/Reference%20Guides/roslyn-analyzer-diagnostics-and-deprecations-guide.md), and remove or update stale doc references such as `[ConfigProperty]` in [01-getting-started-and-plugin-base.md](doc/Starter%20Guide/01-getting-started-and-plugin-base.md)).

---

## 8. Build, Tests & Verification Commands

Run these checks at the start and end of every audit pass:

1. **Full solution build (Release/Debug):** Verify all projects in `Hp2BaseMod.sln` compile cleanly and inspect analyzer diagnostics (`HP001`–`HP025`).
2. **Unit tests:** Run `dotnet test` on `Hp2BaseMod.Tests` and `DataLoader.Tests`; confirm 100% pass with no skipped tests.
3. **Harmony patch scan in dependent mods:** Search for `[HarmonyPatch` and `new Harmony(` outside `Hp2BaseMod/`.
4. **Enum & `switch` scan:** Search for `enum ` declarations and `switch (` statements on vanilla/mod enums across contributor code.
5. **Documentation build:** From `ItchPages/`, run:
   ```powershell
   python mdToItchHtml.py --dry-run
   ```
   and confirm zero warnings; regenerate with `python mdToItchHtml.py` whenever any `page.md` changes.

---

## 9. Per-Project Audit Tracking Matrix

Use this matrix during the codebase review to track progress across every module (`[ ]` = Pending, `[~]` = In Progress / Issues Logged, `[x]` = Audited & Clean).

| Project / Area | Code Standards | Attributes & Generators | JSON DataMods | Encapsulation & No Enums | Zero Dependent Patches | Save / Assets / Safety | `page.md` / Docs | Tests & Build |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `Hp2BaseMod` | [ ] | [ ] | N/A | [ ] | N/A (Core) | [ ] | [ ] | [ ] |
| `Hp2BaseMod.Analyzer` | [ ] | N/A | N/A | [ ] | N/A | N/A | [ ] | [ ] |
| `Hp2BaseMod.Tests` | [ ] | N/A | N/A | [ ] | N/A | N/A | N/A | [ ] |
| `DataLoader` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `DataLoader.Tests` | [ ] | N/A | N/A | [ ] | N/A | N/A | N/A | [ ] |
| `Hp2BaseModTweaks` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `SingleDate` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `RepeatThreesome` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `Randomizer` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `HuniePopUltimate` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `ExtraLocations` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `ExtraPairs` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `ExpandedWardrobe` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `AnniversaryTitle` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `MidSingleDatePhotos` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `HiraganaLogo` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `Cheat` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `RogueDate` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| `ReplacementGenerator` | [ ] | N/A | N/A | [ ] | N/A | [ ] | N/A | [ ] |
| `doc/` & `ItchPages/` | N/A | N/A | N/A | N/A | N/A | N/A | [ ] | [ ] |

---

## 10. Finding Log Template

Record issues found during an audit using this format so fixes can be batched and verified cleanly:

```markdown
### [SEVERITY: High | Medium | Low] <Short Title>
- **Category:** <Standards | Attributes | JSON DataMods | Encapsulation/Enums | Dependent Patch | Safety/Assets | Docs>
- **Location:** `<Project>/<File.cs>#L<start>-L<end>`
- **Issue:** <What violates the checklist and why it matters>
- **Recommendation:** <Concrete refactor, Hp2BaseMod hook to add, JSON migration, or doc fix>
```
