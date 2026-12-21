# Proposed Improvements to Hp2BaseMod: Supporting Downstream Mods and Eliminating Harmony Patches

Across the *HuniePop 2* modding suite, `Hp2BaseMod` already serves as the central abstraction layer for data definitions, `RelativeId` allocation, save isolation, game states, and lifecycle events. The framework's documentation explicitly encourages dependent mods to avoid creating their own Harmony patches and instead subscribe to `ModInterface.Events`. In practice, `Hp2BaseMod` has already proven this model works: `SingleDate` was able to comment out four major gameplay patches (`CutsceneStepSpecialPostRewards`, `PlayerFileGirlPair.RelationshipLevelUp`, `PuzzleStatus`, and `UiPuzzleGrid.StartPuzzle`) once `Hp2BaseMod` introduced `IPuzzleState`, `IGameState`, and `ExpandedPuzzleStatus`.

However, an audit of all eleven downstream mods in the suite reveals that dependent mods still maintain nearly 40 active `[HarmonyPatch]` classes and more than twenty `AccessTools.Field` private-field bindings. Almost all of these remaining patches fall into predictable categories: UI slot and cellphone app customization, a handful of missing puzzle/talk entry hooks, private field access on vanilla MonoBehaviours, and duplicated inter-mod infrastructure. Addressing these gaps inside `Hp2BaseMod` will let downstream mods shed fragile Harmony patches, eliminate redundant reflection, and avoid patch collisions when multiple mods are installed together.

---

## 1. Auditing Downstream Harmony Patches and Reflection Hotspots

Before designing new APIs, it is useful to map where downstream mods currently rely on Harmony patches and private reflection. Some mods—such as `ExpandedWardrobe`, `ExtraLocations`, `HiraganaLogo`, `MidSingleDatePhotos`, and `Randomizer`—already operate without any `[HarmonyPatch]` attributes, relying on `DataModRegistry`, `ModInterface.Events`, and `TryGetInterModValue`. By contrast, `Hp2BaseModTweaks`, `SingleDate`, `HuniePopUltimate`, `Cheat`, `AnniversaryTitle`, and `RepeatThreesome` still reach into vanilla internals.

The table below summarizes the active Harmony patches and reflection patterns across the downstream suite and identifies the underlying gap in `Hp2BaseMod`.

| Downstream Mod | Active `[HarmonyPatch]` Targets | Private Field Reflection (`AccessTools`) | Underlying `Hp2BaseMod` Gap |
| :--- | :--- | :--- | :--- |
| **Hp2BaseModTweaks** | `UiCellphoneAppCredits`, `UiCellphoneAppFinder`, `UiCellphoneAppGirls`, `UiCellphoneAppPairs`, `UiCellphoneAppProfile`, `UiCellphoneAppWardrobe`, `UiCellphoneAppNew`, `UiCellphoneAppPair`, `UiAppLevelMeter`, `UiAppLevelPlate`, `UiAppStyleSelectList`, `UiAppFavAnswer`, `UiAppFinderSlot`, `UiAppPairSlot`, `UiGirlSlot`, `UiPhotoSlot`, `UiStatusPortrait`, `UiTooltipItem`, `UiWindowItemNotifier`, `UiWindowPhotos`, `UiBackgroundArt`, `UiBackgroundBlur`, `UiDollPart`, `ItemSlotBehavior`, `CursorBehavior`, `UiTitleCanvas`, `PuzzleManager.OnRoundOver` | `PuzzleManager._puzzleStatus`, `GamePersistence._saveData`, `GamePersistence._loadedFileIndex`, `UiTitleCanvas.coverArt`, `UiDollPart._currentGirlPart`, `UiPhotoSlot._photoDefinition`, `UiWindowPhotos._bigPhotoDefinition`, `UiTooltipItem._direction` | No UI lifecycle/slot events; no sprite-mesh/aspect normalization flag; missing `NewRoundCutscene` or boss-bonus context; private vanilla fields unexposed |
| **SingleDate** | `UiAppFinderSlot`, `UiAppPairSlot`, `UiCellphoneAppStatus`, `LocationManager.Awake`, `UiAppRelationshipSlot`, `UiAppSaveFile`, `UiBackgroundBar`, `UiPuzzleDateGiftsContainer`, `UiStatusPortrait`, `UiWindowActionBubbles` | `WindowManager._currentWindow`, `UiWindowPhotos._bigPhotoDefinition`, `UiAppHeadSlot._girlDefinition`, `ButtonStateTransition._transitionDef`, `ButtonBehavior._overTransitions`, `UiAppRelationshipSlot._hornySequence` / `_playerFileGirlPair` / `_daytimeOffset` / `_tooltip`, `UiAppSaveFile._playerFile`, `UiWindowActionBubbles._highlightedBubble` / `_tooltip` | No native girl pair display abstraction (`GirlNobody` workaround); no UI slot/tooltip/bar events; no prefab-ready hook replacing `LocationManager.Awake`. Needs an abstraction for custom "pairs" with any number of girls or no girls at all. A factory for their ui by pair type. |
| **HuniePopUltimate** | `UiCellphoneTrashZone.OnDrop`, `UiDoll.PurifyDialogText`, `UiDoll.OnDestroy` | None | No trash-drop event in `ModEvents`; `ExpandedUiDoll` lacks a dialog-text purification hook |
| **Cheat** | `UiPuzzleGrid.StartPuzzle`, `TalkManager.TalkWith` | `PlayerFileGirl._learnedBaggage` | `ModEvents` lacks `PrePuzzleStart` (outside `ExpandedAilmentManager`) and `PreTalkWith`; `PlayerFileGirl._learnedBaggage` unexposed |
| **AnniversaryTitle** | `UiTitleCanvas.Start`, `UiTitleCanvas.OnDestroy` | None | `ModEvents.TitleCanvasReady` exists (`UiTitleCanvas_Awake.cs`) but lacks a matching `TitleCanvasDestroyed` / `PreTitleCanvasStart` and non-blocking WAV loader |
| **RepeatThreesome** | None (uses `ModInterface.Events.PuzzleRoundOver`) | `PuzzleManager._newRoundCutscene` | `PuzzleManager._newRoundCutscene` is private and not surfaced in `PuzzleRoundOverArgs` or `Game.Session.Puzzle` extensions |
| **Randomizer** | None (uses `DataMod` and interop) | `ExpandedGirlDefinition._herQuestionIdToIndex`, `_herQuestionGoodResponseIdToIndex`, `_herQuestionBadResponseIdToIndex` | `ExpandedGirlDefinition` keeps her-question index maps private without a swap/clone helper |

This distribution makes the priority clear: `Hp2BaseMod` has already solved most *data* and *puzzle-rule* patching, so the next wave of improvements should target UI extensibility, a few remaining gameplay entry points, centralized field accessors, and shared mod utilities.

---

## 2. Expanding UI Lifecycle and Slot Customization Hooks

UI classes are by far the largest source of Harmony patches in the suite, accounting for 10 active patch files in `SingleDate` and over 20 in `Hp2BaseModTweaks`, plus `UiCellphoneTrashZone` and `UiDoll.PurifyDialogText` in `HuniePopUltimate`. Because `Hp2BaseMod` already patches several of these exact UI classes—such as `UiAppFinderSlotPatch`, `UiAppRelationshipSlotPatch`, `UiBackgroundBarPatch`, `UiCellphoneAppPairPatch`, `UiCellphoneAppStatusPatch`, `UiTitleCanvas_Awake`, `UiWindowActionBubblesPatch`, and `UiWindowPhotosPatch`—downstream mods that also patch them risk prefix-skipping conflicts or redundant `PatchAll()` overhead.

Rather than forcing every mod to create its own `[HarmonyPatch(typeof(Ui...))]` and `[Expansion(typeof(Ui...))]` boilerplate, `Hp2BaseMod` should centralize UI hooks under `ModInterface.Events` (or a `ModEvents.Ui` sub-object) so `Hp2BaseMod` owns the single Harmony patch per vanilla UI class and dispatches clean, typed events.

### Cellphone App and Slot Lifecycle Events

Both `Hp2BaseModTweaks` and `SingleDate` patch `Start`, `Refresh`, `Populate`, `ShowTooltip`, and `OnDestroy` on cellphone apps and slots (`UiCellphoneAppFinder`, `UiCellphoneAppGirls`, `UiCellphoneAppPairs`, `UiCellphoneAppProfile`, `UiCellphoneAppWardrobe`, `UiCellphoneAppCredits`, `UiCellphoneAppStatus`, `UiAppFinderSlot`, `UiAppPairSlot`, `UiAppRelationshipSlot`, `UiAppSaveFile`). Exposing paired lifecycle events lets mods attach pagination, custom backgrounds, or single-girl layouts without Harmony:

- **App lifecycle**: Add `CellphoneAppStarted(UiCellphoneApp app)` and `CellphoneAppDestroyed(UiCellphoneApp app)` (or generic `UiLifecycleArgs<T>` events) for the cellphone apps, allowing `Hp2BaseModTweaks` to inject pagination buttons and `SingleDate` to attach its heart ring and charm display to `UiCellphoneAppStatus` cleanly.
- **Slot population and tooltips**: Add cancellable/modifiable events for `FinderSlotPopulated(UiAppFinderSlot slot, bool settled)`, `PairSlotRefreshed(UiAppPairSlot slot)`, `PairSlotShowTooltip(UiAppPairSlot slot, ref bool handled)`, `RelationshipSlotRefresh(UiAppRelationshipSlot slot, ref bool handled)`, `RelationshipSlotShowTooltip(UiAppRelationshipSlot slot)`, `SaveFileSlotRefreshed(UiAppSaveFile slot)`, and `StatusPortraitPopulating(UiStatusPortrait portrait, GirlDefinition girlDef, ref bool showTraitIcons)`.
- **Photo gallery and slots**: `Hp2BaseMod` already patches `UiWindowPhotos` in `UiWindowPhotosPatch.cs` for `SinglePhotoDisplayed`. Extending that same patch to raise `WindowPhotosInit(UiWindowPhotos window)`, `WindowPhotosRefreshed(UiWindowPhotos window)`, `WindowPhotosBigPhotoRefreshed(UiWindowPhotos window, PhotoDefinition photo)`, `GetDefaultPhotoViewMode(ref int viewMode)` (currently patched by `Hp2BaseModTweaks` for `FemaleJizzToggleCodeID`), and `PhotoSlotRefreshed(UiPhotoSlot slot, int thumbnailIndex)` would allow `Hp2BaseModTweaks` to implement photo pagination, blurred backgrounds, and censored fallbacks without maintaining a second `UiWindowPhotos` patch.

### Dialog Purification, Trash Drop, and Title Canvas Hooks

Three targeted UI hooks in `HuniePopUltimate` and `AnniversaryTitle` can be absorbed directly into existing `Hp2BaseMod` patches with minimal code:

- **`ExpandedUiDoll.PurifyDialogText` event**: `HuniePopUltimate` patches `UiDoll.PurifyDialogText` solely to strip `*...*` stage directions while respecting `<...>` rich-text tags. Because `Hp2BaseMod` already owns `ExpandedUiDoll`, adding a `PurifyDialogText(UiDoll doll, ref string text)` event (or delegate pipeline) lets `HuniePopUltimate` register its text filter without patching `UiDoll`.
- **`CellphoneTrashDropped` event**: `HuniePopUltimate` patches `UiCellphoneTrashZone.OnDrop` to detect when the player throws out the Goldfish Plushie to unlock Venus. Adding `ModEvents.ItemTrashed(UiCellphoneTrashZone zone, Draggable item, ItemDefinition itemDef)` removes that patch entirely.
- **Title canvas lifecycle completeness**: `Hp2BaseMod` already provides `ModEvents.TitleCanvasReady` via `UiTitleCanvas_Awake.cs`, which fires on `UiTitleCanvas.Start` postfix. However, `AnniversaryTitle` still patches `UiTitleCanvas.Start` (prefix) and `OnDestroy` (postfix) to manage its custom `AudioSource` and DOTween `Sequence`, while `Hp2BaseModTweaks` patches `UiTitleCanvas.OnInitialAnimationComplete` to swap the logo sprite. Adding `PreTitleCanvasStart`, `TitleCanvasDestroyed`, and `TitleInitialAnimationComplete(UiTitleCanvas canvas)` to `ModEvents` covers all title-screen mods under one patch.

---

## 3. Closing Remaining Gameplay and Puzzle Lifecycle Gaps

While `ExpandedAilmentManager` and `ExpandedLocationManager` already cover most in-date and location transitions, three gameplay entry points still force downstream mods to write Harmony patches.

### Puzzle Entry Hook for Global Ailments (`PrePuzzleStart`)

`Cheat` patches `UiPuzzleGrid.StartPuzzle` as a `[HarmonyPrefix]` solely to call `Game.Session.Ailment.GetExpansion().AddGlobal(Plugin.CheatAilmentId)` before the puzzle begins. Although `ExpandedUiPuzzleGrid` already patches `UiPuzzleGrid.StartPuzzle` in `Hp2BaseMod` and `ExpandedAilmentManager` exposes `RoundStarted`, there is no top-level `ModEvents.PrePuzzleStart(UiPuzzleGrid grid)` or `ModEvents.PostPuzzleStart(UiPuzzleGrid grid)` event. Exposing `PrePuzzleStart` in `ExpandedUiPuzzleGrid` allows mods to inject global ailments or modify initial puzzle state without patching `UiPuzzleGrid`.

### Talk Action Hook (`PreTalkWith`)

`Cheat` also patches `TalkManager.TalkWith` as a `[HarmonyPrefix]` to refill both girls' stamina before a conversation. Adding `ModEvents.PreTalkWith` (and optionally `PostTalkWith`) alongside the existing `ModEvents.FavQuestionResponse` gives mods a clean hook for sim-location talk behavior without patching `TalkManager`.

### Enriching `PuzzleRoundOverArgs` and Cutscene Transitions

Both `Hp2BaseModTweaks` and `RepeatThreesome` need information immediately after a puzzle round ends:

- `RepeatThreesome` subscribes to `ModInterface.Events.PuzzleRoundOver`, which is the intended pattern, but then subscribes to `Game.Session.Cutscenes.CutsceneCompleteEvent` and uses `AccessTools.Field(typeof(PuzzleManager), "_newRoundCutscene")` to check whether `cutsceneNewroundBossBonus` is about to play so it can equip nude outfits.
- `Hp2BaseModTweaks` patches `PuzzleManager.OnRoundOver` as a postfix to unlock Kyu, Moxie, and Jewn styles when `statusType == PuzzleStatusType.BOSS && status.bonusRound`.

If `Hp2BaseMod` passes `CutsceneDefinition NewRoundCutscene` (or a `PostPuzzleRoundOver` event / `BossBonusRoundStarted` hook) and ensures `PuzzleRoundOverArgs` exposes `PuzzleStatus` and `IsBonusRound`, neither `RepeatThreesome` nor `Hp2BaseModTweaks` will need to patch `PuzzleManager.OnRoundOver` or reflect `_newRoundCutscene`.

### Location Prefab Initialization Hook

`SingleDate` patches `LocationManager.Awake` (postfix) to clone `actionBubblesWindow` and `cutsceneMeeting` once `LocationManager` exists. Because `Hp2BaseMod` already has `ExpandedLocationManager`, raising a `LocationManagerReady(LocationManager manager)` event on `ModEvents` (or `ExpandedLocationManager`) eliminates this patch and guarantees `LocationManager` is initialized before dependent mods clone its UI prefabs.

---

## 4. Centralizing Typed Accessors for Vanilla and Expansion Internals

Across the suite, downstream mods duplicate `AccessTools.Field(...)` and `AccessTools.Method(...)` declarations to read private fields on vanilla Unity classes and, in one case, on `Hp2BaseMod` itself. Every duplicated `AccessTools.Field` call is a maintenance hazard if a field is renamed or if multiple mods cache separate `FieldInfo` handles.

`Hp2BaseMod` can eliminate these reflection blocks by providing public extension methods (in `Hp2BaseMod.Extension`) or properties on `Expanded*` classes that wrap `AccessTools.FieldRefAccess` once internally:

- **Core session and persistence accessors**: Expose `PuzzleManager.GetPuzzleStatus()` and `PuzzleManager.GetNewRoundCutscene()`, `GamePersistence.GetSaveData()` and `GamePersistence.GetLoadedFileIndex()` (used by `Hp2BaseModTweaks` and `RepeatThreesome`), and `PlayerFileGirl.GetLearnedBaggage()` (used by `Cheat`).
- **UI component accessors**: Expose `UiTitleCanvas.GetCoverArt()`, `UiPhotoSlot.GetPhotoDefinition()` / `SetPhotoDefinition()`, `UiWindowPhotos.GetBigPhotoDefinition()` / `GetPhotoViewMode()` / `RefreshBigPhoto()`, `UiAppSaveFile.GetPlayerFile()`, `UiAppHeadSlot.GetGirlDefinition()`, `UiAppRelationshipSlot.GetPlayerFileGirlPair()` / `GetDaytimeOffset()` / `GetTooltip()`, `UiWindowActionBubbles.GetHighlightedBubble()` / `GetTooltip()`, `UiDollPart.GetCurrentGirlPart()`, `UiTooltipItem.GetDirection()`, and `ButtonBehavior` / `ButtonStateTransition` transition-def helpers (used heavily by `Hp2BaseModTweaks` and `SingleDate`).
- **Expansion accessors**: `Randomizer` uses `AccessTools.Field` on `ExpandedGirlDefinition` to access `_herQuestionIdToIndex`, `_herQuestionGoodResponseIdToIndex`, and `_herQuestionBadResponseIdToIndex`. `ExpandedGirlDefinition` should expose these `IdIndexMap`s as `IReadOnlyIdIndexMap` or provide a dedicated swap method.

---

## 5. Consolidating Shared Mod Registries and Asset Pipelines

Several Harmony patches and inter-mod workarounds exist not because of missing game hooks, but because downstream mods share common presentation and asset-loading needs that currently live in `Hp2BaseModTweaks` or in per-mod boilerplate.

### Moving Mod Credits and Title Logo Registries into `Hp2BaseMod`

Currently, `Hp2BaseModTweaks` defines `[InteropMethod] AddLogoSprite(Sprite)` and `[InteropMethod] AddModCredit(...)`. Four other mods—`AnniversaryTitle`, `HiraganaLogo`, `MidSingleDatePhotos`, and `SingleDate`—must declare a dependency on `OSK.BepInEx.Hp2BaseModTweaks` and invoke `ModInterface.TryGetInterModValue("OSK.BepInEx.Hp2BaseModTweaks", "AddModCredit", ...)` using an identical 3-tuple delegate signature. `HiraganaLogo` even carries a `HardDependency` on `Hp2BaseModTweaks` solely to register a logo sprite.

Moving the lightweight registration data structures (`ModCreditEntry`, `LogoSprites` list, and typed `ModInterface.RegisterCredits(...)` / `ModInterface.RegisterTitleLogo(...)` methods) into `Hp2BaseMod` decouples content mods from `Hp2BaseModTweaks`. `Hp2BaseModTweaks` can then simply read those registries when rendering the Credits app and Title screen, removing brittle string-keyed interop calls across the suite.

### Sprite Rendering Defaults (`useSpriteMesh` and `preserveAspect`)

`Hp2BaseModTweaks` maintains four separate UI patches (`ItemSlotBehaviorPatch`, `UiDollPartPatch`, `UiPhotoSlotPatch`, and `UiAppPairSlotPatch_Start`, plus aspect-ratio resizing in `UiGirlSlotPatch` and `UiStatusPortraitPatch`) largely to set `useSpriteMesh = true` and `preserveAspect = true` on `Image` components so custom-dimensioned modded sprites do not stretch or clip.

Providing an opt-in configuration or helper in `Hp2BaseMod` (for example, `ModState.UseSpriteMeshForModdedImages` or a `SpriteUtility.ConfigureModdedImage(Image, bool preserveAspect)` helper invoked by `Hp2BaseMod`'s own UI patches) would consolidate this visual fix in one place.

### Non-Blocking Audio Loading and Standard Texture Render Presets

Two asset-pipeline patterns recur across mods:

- **Non-blocking WAV/OGG loading**: `AnniversaryTitle` uses a blocking `while (!request.isDone) System.Threading.Thread.Sleep(1);` loop inside `UiTitleCanvas.Start` on `UnityWebRequestMultimedia.GetAudioClip`, noting in a comment that the resource pipeline lacks a clean way to await external audio. Adding a synchronous/pre-decoded WAV loader or async callback helper in `AudioClipInfo` / `Hp2BaseMod.Utility` prevents frame-hitching workarounds in downstream mods.
- **Standardized cellphone and thumbnail render presets**: `Hp2BaseModTweaks` (`CellphoneSprites.cs`), `HuniePopUltimate` (`PhotoRegistrar.cs`, `HpLocationExtractor.cs`), and `SingleDate` (`UiPrefabs.cs`) all hand-assemble `TextureInfoCache` + `TextureInfoRender` + `TextureRsScale` + `TextureRsPad` + `TextureRsCellphoneOutline` chains. Providing factory presets on `TextureUtility` (such as `CreateCellphoneHeadSpriteInfo`, `CreateCellphoneMiniHeadSpriteInfo`, and `CreatePhotoThumbnailSpriteInfo`) reduces duplicated math and shader-step setup.

---

## 6. Native Support for Asymmetric Pairs and Data-Modding Ergonomics

Beyond UI and asset helpers, `SingleDate`, `Randomizer`, `ExpandedWardrobe`, and `HuniePopUltimate` reveal structural assumptions in `Hp2BaseMod` that force workarounds.

### First-Class Single-Girl / Hidden-Partner Pair Display

To represent a single-girl date without breaking vanilla two-girl systems, `SingleDate` had to create `GirlNobody` (a dummy `GirlDefinition` with empty sprites) and still patch `UiBackgroundBar`, `UiAppSaveFile`, `UiAppFinderSlot`, `UiAppPairSlot`, `UiAppRelationshipSlot`, `UiStatusPortrait`, `UiPuzzleDateGiftsContainer`, and `UiWindowActionBubbles` to hide `Nobody` and display only `girlDefinitionTwo`.

`Hp2BaseMod` can support asymmetric or single-girl pairs natively by adding a `bool IsHiddenInUi` (or `SingleGirlPair` display mode) on `ExpandedGirlDefinition` / `ExpandedGirlPairDefinition`. When enabled, `Hp2BaseMod`'s existing patches on `UiBackgroundBar`, `UiAppFinderSlot`, `UiAppRelationshipSlot`, and `UiStatusPortrait` can automatically omit the hidden partner's name, head icon, and trait icons—dramatically shrinking `SingleDate`'s Harmony footprint.

### Multi-Location Sex Date Pools and Data-Mod Shorthands

Downstream data mods also highlight three focused improvements to `GameDataInfo` and `ExpandedGirlDefinition`:

- **Multiple sex locations per pair/girl**: As noted in `SingleDate`'s `Plugin.cs` remarks, `SingleDate` had to build its own `AddGirlSexPhotos` and `AddSexLocationBlackList` interop system because vanilla `GirlPairDefinition` only supports a single `sexLocationDefinition`. Supporting an optional `List<RelativeId> SexLocationPool` on `ExpandedGirlPairDefinition` would let `Hp2BaseMod` handle multi-location sex date selection natively.
- **Her-question swap helper**: `Randomizer` reflects private fields on `ExpandedGirlDefinition` to swap `herQuestions` and their lookup maps between special and normal characters. Adding `ExpandedGirlDefinition.SwapHerQuestions(ExpandedGirlDefinition other)` eliminates that reflection.
- **Default-body shorthand on `GirlDataMod`**: `ExpandedWardrobe` and `Hp2BaseModTweaks` repeatedly nest `new GirlBodyDataMod(new RelativeId(-1, 0), InsertStyle.append)` inside `GirlDataMod` just to add outfits, hairstyles, or emitter/back positions to a girl's default body. Adding convenience properties or a `WithDefaultBody(...)` helper on `GirlDataMod` streamlines the most common data-modding pattern in the suite.

---

## 7. Implementation Priority Roadmap

To maximize impact while preserving backward compatibility for existing mods, `Hp2BaseMod` improvements should be rolled out in three phases:

1. **Phase 1 — Zero-Risk Foundations (Typed Accessors, Shared Registries, and Missing Entry Events)**: Add `Extension` accessors for private vanilla fields (`PuzzleStatus`, `SaveData`, `LearnedBaggage`, UI slot fields), add `PrePuzzleStart`, `PreTalkWith`, `LocationManagerReady`, `ItemTrashed`, `ExpandedUiDoll.PurifyDialogText`, and `TitleCanvasDestroyed`/`TitleInitialAnimationComplete` to `ModEvents`, and expose `NewRoundCutscene` on `PuzzleRoundOverArgs`. These changes are purely additive, immediately eliminate the patches in `Cheat`, `AnniversaryTitle`, `HuniePopUltimate`, and `RepeatThreesome`, and remove `AccessTools` reflection from `Randomizer`.
2. **Phase 2 — Consolidated UI Hooks and Asset Helpers**: Extend `Hp2BaseMod`'s existing UI patches (`UiWindowPhotos`, `UiAppFinderSlot`, `UiAppRelationshipSlot`, `UiBackgroundBar`, `UiStatusPortrait`) with customization events and `useSpriteMesh`/`preserveAspect` normalization, and move the Credits/Title Logo registries into `Hp2BaseMod` with `TextureUtility` presets and non-blocking WAV loading. This allows `Hp2BaseModTweaks` to retire most of its standalone UI Harmony patches.
3. **Phase 3 — Native Asymmetric Pair Display and Multi-Location Sex Pools**: Introduce `IsHiddenInUi` / single-girl pair display support in `Hp2BaseMod`'s UI patches and multi-location sex pools on `ExpandedGirlPairDefinition`, allowing `SingleDate` to drop its remaining UI patches (`UiBackgroundBar`, `UiAppSaveFile`, `UiStatusPortrait`, and slot overrides).
