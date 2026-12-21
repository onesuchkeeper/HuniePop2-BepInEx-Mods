# Custom Game States & Puzzle States Reference

`Hp2BaseMod` replaces vanilla location-type branching (`LocationManager.AtLocationType` and `PuzzleStatus.statusType` / `IsTutorial`) with two polymorphic state interfaces: `IGameState` (overall game mode) and `IPuzzleState` (puzzle rules and lifecycle). Mods register custom states via `ModInterface.DataMod.AddData(...)` and transition via `ModInterface.GameState`.

---

## 1. Registering & Transitioning `IGameState`

### Registration & Lookup

* **Register a factory:** `ModInterface.DataMod.AddData<TPayload>(RelativeId id, IGameStateFactory<TPayload> factory)` where `TPayload : IGameStatePayload`.
* **Built-in `GameStateId` constants:** `Sim` (`-1, 0`), `Puzzle` (`-1, 1`), `Hub` (`-1, 5`), `Special` (`-1, 6`), `Title` (`-1, 7`).
* **Active state & transitions:** Read `ModInterface.GameState.CurrentState` or subscribe to `ModInterface.GameState.GameStateChanged`. Call `ModInterface.GameState.ChangeState(IGameStatePayload payload)` to transition; mods can intercept or replace payloads via `ModInterface.Events.ResolveStatePayload`.

### `IGameStatePayload` & Save Serialization

`IGameStatePayload` is a marker interface for state initialization data. When `IGameState.IsSavable` is `true`, `GeneratePayload()` must return a serializable payload. `GameStatePayloadConverter` automatically serializes the payload to JSON with a `"GameStateId"` discriminator looked up from `GameStateFactoryRegistry` and restores the state on load via `IGameStateFactory<T>.Create(T payload)`.

### `IGameStateFactory<T>` Contract

| Member | Purpose |
| :--- | :--- |
| `IGameState Create(T payload)` | Instantiates the `IGameState` from its payload |
| `string GetProfileString(PlayerFile playerFile)` | Returns the location/status label shown on save file slots |
| `bool ValidateSave(SaveFile saveFile, out string error)` | Validates save compatibility before loading |

---

## 2. `IGameState` Interface Contract

Rather than pretending to be a vanilla `LocationType`, an `IGameState` answers each UI and gameplay capability question directly:

| Category | Members | What They Control |
| :--- | :--- | :--- |
| **Identity & Lifecycle** | `RelativeId Id`, `bool IsSavable`, `IGameStatePayload GeneratePayload()`, `DepartTransition(...)`, `Dispose()` | State ID, save eligibility, departure callback (`continueTransitionCallback` must be called once), and cleanup |
| **Gifts** | `bool AllowGifts`, `string GetGiftError(ItemDefinition item)` | Whether `GiftManager` allows gifting and whether the Gifts app dims girl heads |
| **Cellphone & Apps** | `bool HidesCellphone(UiCellphone)`, `bool AllowsStore`, `bool StoreShowsNotice`, `bool AllowsPairApp`, `bool ShowsHubMenu` | Cellphone visibility, Store access/notice badge, Pair app availability, and Hub menu display |
| **Finder** | `FinderStatus GetFinderStatus()`, `bool OnFinderSlotChosen(UiCellphoneAppFinder, UiAppFinderSlot)` | Finder app state and click handling |
| **Dolls & Dialog** | `bool HasGirlsPresent`, `bool DialogIgnoresCellphone`, `bool DollFocusIsInteractive` | Girl doll presence, dialog layering, and whether clicking a doll changes focus |
| **Hints, Save & Misc** | `bool HintsSimStaminaCost`, `bool AutosavesOnArrival`, `bool AllowsPause`, `bool UseStylesOnDatesFlag` | Stamina bar hints (`UiPuzzleStaminaHint`), post-departure autosave, pause menu access, and date style selection |

---

## 3. Custom Puzzle States (`IPuzzleState`, `IPuzzleStateFactory`)

When a location/puzzle state runs a match-3 encounter, `IPuzzleState` (extending `IPuzzleStatusRules`) governs puzzle mechanics, round transitions, and post-puzzle rewards.

### Registration & Built-in IDs

* **Register:** `ModInterface.DataMod.AddData(RelativeId id, IPuzzleStateFactory factory)`
* **Factory signature:** `IFullPuzzleState Create(IGameStateLocation gameState)`
* **Built-in `PuzzleStateId` constants:** `Normal` (`-1, 0`), `Boss` (`-1, 1`), `Nonstop` (`-1, 2`), `Tutorial` (`-1, 3`).
* **Base class:** Inherit from `PuzzleStateBase(IGameStateLocation owner)` to get standard `IDisposable` scaffolding and default `OnArrivalCompleted` behavior.

### `IPuzzleState` Members

| Group | Members | Responsibility |
| :--- | :--- | :--- |
| **Rules & Input** | `FailsWhenOutOfMoves`, `AllowsMove(from, to)`, `AllowsGift`, `AllowsForfeit`, `CreatesReplacementTokens`, `SwitchesFocusInBonusRound`, `IsRepeatDate`, `AllowsAction(PuzzleTutorialStepType)`, `AllowsTokenPickup(slot)`, `SuppressesDollDialog` | Governs legal moves, forfeiting, gifting, replacement token spawning, and tutorial gating |
| **Presentation** | `TryGetHeaderLabel(out PuzzleHeaderLabel)`, `OnPhotoWindowClosed()` | Customizes the cellphone header (`PuzzleHeaderIcon`: `Daytime`, `Alpha`, `Round`) and restores doll mood after closing photos |
| **Lifecycle Hooks** | `OnPuzzleStarting()`, `OnRoundOver(PuzzleRoundOverContext)`, `OnNextRound()`, `OnPuzzleStateChanged()`, `OnPuzzleEnded(bool succeeded)` | Called by `ExpandedPuzzleManager`; `PuzzleRoundOverContext` exposes `RoundSucceeded`, `RoundOverCutscene`, `NewRoundCutscene`, and `GameOver` |
| **Post-Puzzle Rewards** | `UnlocksStylesAfterRewards`, `UnlocksStylesAfterRoundClear`, `GetPostRewardFruitCount(baseFruitCount, out failed)`, `GetPostRewardFruits(rewardIndex, out forFocused, out forUnfocused)` | Controls style unlocks and per-reward fruit drops for focused/unfocused girls |

### Helper Utilities

* `PuzzleGirlPool.GetMetRegularGirls()` and `PuzzleGirlPool.PadToAtLeast(girls, minimumCount, puzzleName)` help populate nonstop or custom multi-girl puzzle rosters safely.
* `PuzzleRoundOverContext` lets `OnRoundOver` override cutscenes or continue to another round by setting `GameOver = false`.
