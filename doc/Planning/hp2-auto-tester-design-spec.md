# HuniePop 2 Automated End-to-End Test Runner Design Specification

## 1. Architectural Rationale: In-Process Coroutine Driver Over OS Macros

Testing *HuniePop 2: Double Date* and the `Hp2BaseMod` modding suite requires exercising the game's actual user interface, state transitions, and persistence pipelines from start to finish. External OS-level mouse macros fail whenever resolution, aspect ratio, or UI layout mods—such as `SingleDate` shifting the date interface or `Hp2BaseModTweaks` paginating cellphone apps—alter screen coordinates. Conversely, cheat plugins that directly mutate `PlayerFile` flags bypass UI event handlers, `CutsceneManager` sequences, and `UiPuzzleGrid` state transitions, leaving integration bugs undetected.

Implementing the test runner as a standalone BepInEx plugin (`Hp2AutoTester`) that executes inside Unity's main loop resolves both limitations. Running in-process gives the driver read-only visibility into `Game.Data`, `Game.Session`, `Game.Persistence`, and `ModInterface` while still dispatching inputs through the game's own UI components and event pipelines. The table below summarizes the four core subsystems that compose the runner.

| Subsystem | Primary Responsibility | Key Game / Mod Interfaces |
| :--- | :--- | :--- |
| **State-Machine Driver** | Tracks active screen and dispatches per-phase actions | `ModInterface.GameState`, `Game.Manager.Windows`, `CutsceneManager`, `TalkManager` |
| **Input Simulation Layer** | Drives UI controls, dialog options, and puzzle drags | `ButtonBehavior`, `UiDialogOption`, `UiPuzzleSlot`, `UiPuzzleGrid` |
| **Internal State Oracle** | Resolves optimal answers, preferences, and progression routes | `TalkManager.questionPool`, `GirlPairDefinition`, `PlayerFile` |
| **Match-3 Puzzle Solver** | Enumerates, filters, and scores legal board moves | `UiPuzzleGrid`, `PuzzleSet`, `PuzzleStatus`, `PuzzleStatusGirl` |

Separating observation (the oracle) from execution (the input layer) ensures that every button click, dialog selection, and token swap exercises the exact same code paths a human player triggers.

---

## 2. State-Machine Driver and Screen Routing

The driver operates as a Unity coroutine loop attached to the plugin's `MonoBehaviour` host, subscribing to `ModInterface.GameState.GameStateChanged` and polling `Game.Manager.Windows` and `CutsceneManager.isCutscenePlaying` to determine when the game is ready for the next input. Rather than hardcoding fixed frame delays, the state machine blocks on explicit readiness predicates before issuing any action.

Each top-level `GameStateId` maps to a dedicated handler routine that governs progression until a transition occurs:

1. **Title Screen (`GameStateId.Title`)**: Wait for `UiTitleCanvas` initialization, select a designated test save slot (or reset it to a clean state), and trigger a new game start.
2. **Simulation and Hub (`GameStateId.Sim`, `GameStateId.Hub`)**: While `CutsceneManager.isCutscenePlaying` is true, yield until the cutscene finishes or advance standby steps. Once `UiWindowActionBubbles` is active and `TalkManager.isTalking` is false, consult the progression planner to choose between talking (`ActionBubbleType.TALK`), gifting, starting a date (`ActionBubbleType.DATE`), or opening `UiCellphoneAppFinder` to travel to another `UiAppFinderSlot`.
3. **Date Puzzle (`GameStateId.Puzzle`)**: Wait until `Game.Session.Puzzle.isPuzzleActive` is true and `UiPuzzleGrid.state` reaches `PuzzleGameState.WAITING`, then hand control to the Match-3 Puzzle Solver until `UiPuzzleGrid.roundOver` fires or the post-date cutscene begins.
4. **Special Encounters (`GameStateId.Special`)**: Handle non-standard sequences such as the Nymphojinn boss encounter (`PuzzleStatusType.BOSS`) at `STORY_PROGRESS_VOLCANO` and the poolside ending sequence.

Because `CutsceneManager` and `UiWindowDialog` can overlap with both `Sim` and `Puzzle` states, the driver always evaluates modal overlays and active cutscenes at the top of each loop tick before delegating to the current `GameStateId` handler.

---

## 3. Input Simulation Layer and the Legacy Input Constraint

To remain resilient against UI rescaling and layout mods, the input layer avoids raw pixel coordinates and instead invokes Unity's component event handlers directly on active GameObjects. This approach still respects `CanvasGroup.blocksRaycasts` and component visibility, ensuring that invisible UI overlays or broken raycast targets introduced by a mod are caught as test failures.

Different UI systems in *HuniePop 2* require tailored interaction patterns:

* **Buttons, Finder Slots, and Action Bubbles**: Components backed by `ButtonBehavior` implement `IPointerEnterHandler`, `IPointerExitHandler`, `IPointerDownHandler`, and `IPointerUpHandler`. The input layer verifies that the target `GameObject` is active in the hierarchy and its parent `CanvasGroup` allows raycasts before invoking `OnPointerEnter`, `OnPointerDown`, and `OnPointerUp`.
* **Dialog and Question Options**: When `UiWindowDialog` displays `dialogOptions`, the driver triggers the selected `UiDialogOption`'s selection flow rather than calling `Game.Session.Dialog.SelectDialogOption` directly. This preserves the window's `Hide` tween sequence, audio playback, and event unsubscription in `OnHidden`.
* **Cutscene and Dialog Standby**: In `CutsceneManager.Update()`, steps waiting on player confirmation poll `_isOnStandby` and `_standbyProceed`. Setting `Game.Session.Cutscenes.standbyProceed = true` (or simulating the click on the active dialog/cutscene advance target) cleanly triggers `NextStep(true)`.

Puzzle board interaction presents a specific technical constraint uncovered in `UiPuzzleGrid.Update()`. While `UiPuzzleSlot` initiates a move through `ButtonBehavior.OnPointerDown` (`TokenDownEvent` leading to `UiPuzzleGrid.OnTokenDown`) and previews the slide through `ButtonBehavior.OnPointerEnter` (`SlotEnterEvent` leading to `UiPuzzleGrid.OnSlotEnter`), the grid commits the move inside `UiPuzzleGrid.Update()` by polling Unity's legacy `Input.GetMouseButtonUp(0)` rather than an `IPointerUpHandler` callback.

To simulate a complete, valid puzzle move without hijacking the OS cursor, `Hp2AutoTester` must execute a three-step sequence synchronized with `UiPuzzleGrid.state`:

1. **Select Source Slot**: Confirm `UiPuzzleGrid.state == PuzzleGameState.WAITING` and invoke `OnPointerDown` on the source `UiPuzzleSlot`'s `ButtonBehavior`, transitioning the grid to `PuzzleGameState.MOVING`.
2. **Slide to Target Slot**: Invoke `OnPointerEnter` on the target `UiPuzzleSlot` along the same row or column, populating `_moveSlots` and `_moveMatchSet`.
3. **Commit Move via Synthetic Mouse-Up**: Use a scoped Harmony prefix on `UnityEngine.Input.GetMouseButtonUp` (returning `true` for button `0` only during the single frame the bot commits a move) so `UiPuzzleGrid.Update()` executes its native stamina check, `TutorialStepCheck`, move deduction, and token destruction pipeline.

During tutorial puzzles where `Game.Session.Puzzle.puzzleStatus.IsTutorial(true)` is active, the input layer must query `Game.Session.Puzzle.GetTutorialStep()` and restrict its move to the exact `fromKey` and target slot required by `PuzzleTutorialStepType.MATCH`.

---

## 4. Internal State Oracle and Route Planner

A human player learns girl preferences and favorite answers through trial and error across multiple runs, which would make an automated full-game run slow and non-deterministic. Because `Hp2AutoTester` runs in-process, it can inspect read-only game definitions and save state as an internal oracle to make optimal decisions on the first attempt.

The oracle supports three decision domains:

* **Favorite Question Resolution**: During `TalkManager.TalkWith`, `TalkManager` populates its public `questionPool` property with three candidate `QuestionDefinition` entries (two non-matching and one matching) and passes `DialogOptionInfo` indices into `favQuestionDefinitions` to `UiWindowDialog`. The oracle iterates `Game.Session.Talk.questionPool`, evaluates `currentGirlPair.GetMatchingFavQuestion(questionDef)`, and selects the `UiDialogOption` whose `index` corresponds to the non-null `GirlPairFavQuestionSubDefinition`. This guarantees a positive response, seed/fruit reward, and progress toward learned favorites.
* **Girl Preferences and Ailment Awareness**: For any active `PuzzleStatusGirl`, the oracle reads `girlDefinition.GetMostFavAffectionType()` and `girlDefinition.GetLeastFavAffectionType()` alongside active ailment restrictions (`noSpawnMatchTokenDef` and `extraNoSpawnMatchTokenDefs`, plus whether `brokenProtectionAilmentDefinition` is present). This data feeds directly into both gifting decisions and the puzzle solver's move-scoring weights.
* **Progression and Finder Routing**: The route planner inspects `Game.Persistence.playerFile.finderSlots`, `daytimeElapsed`, and each pair's `GirlPairRelationshipType` (`UNKNOWN`, `COMPATIBLE`, `ATTRACTED`, `LOVERS`) to select the next destination in `UiCellphoneAppFinder`. It prioritizes unmet `introductionPair` entries to unlock the roster, transitions `ATTRACTED` pairs at their matching `sexDaytime` (one level below max relationship level) to advance to `LOVERS`, and tracks `PlayerFile` story milestones (`STORY_PROGRESS_WINGS_COLLECTED` at 7, `STORY_PROGRESS_NYMPHOJINN_READY` at 8, `STORY_PROGRESS_VOLCANO` at 9, `STORY_PROGRESS_POOLSIDE_ENDING` at 12, and `STORY_PROGRESS_COMPLETE` at 14).

---

## 5. Match-3 Puzzle Solver

The puzzle solver mirrors the exact board-evaluation mechanism already used by `UiPuzzleGrid.PossibleMovesCheck()`. Rather than maintaining a separate shadow copy of the board that could drift from modded token rules, the solver evaluates candidate slides directly on `_slotGrid` using `UiPuzzleSlot.SetTempToken(..., true)` and `UiPuzzleGrid.GetMatchSetWithSlots(list, true, 3)`, always restoring `SetTempToken(null, true)` on every touched slot after evaluation.

For each turn in `PuzzleGameState.WAITING`, the solver executes a four-stage pipeline:

1. **Candidate Enumeration**: Iterate every `UiPuzzleSlot` in the grid and slide along each of the four cardinal directions (`adjacents[0..3]`), recording every non-null `PuzzleSet` returned by `GetMatchSetWithSlots`.
2. **Legality and Stamina Filtering**: Discard any candidate `PuzzleSet` where `GetStaminaCost(true, true)` (or `GetStaminaCost(false, false)` for the actual focused girl) exceeds `girlStatusFocused.stamina`. If no legal move exists for the focused girl, check `girlStatusUnfocused.stamina`; if the partner has a valid move, trigger `UiPuzzleGrid.AttemptGirlFocusSwitch()` (or simulate the focus button / `KeyCode.Tab` input) before re-evaluating.
3. **Heuristic Move Scoring**: Rank all legal `(fromSlot, toSlot, puzzleSet)` candidates using the weighted criteria in the table below.
4. **Execution**: Pass the highest-scoring `(fromSlot, toSlot)` pair to the Input Simulation Layer and yield until the board settles back to `PuzzleGameState.WAITING` or `roundOver` becomes true.

The following table defines the heuristic weights used to rank candidate moves during normal, nonstop, and boss rounds.

| Heuristic Signal | Detection Method on `PuzzleSet` / `PuzzleStatusGirl` | Scoring Effect |
| :--- | :--- | :--- |
| **Upset / Ailment Penalty** | `HasMatchWithTokenDef(noSpawnMatchTokenDef)` or `extraNoSpawnMatchTokenDefs` without `brokenProtectionAilmentDefinition` | Heavy negative penalty |
| **Most-Favorite Affection** | `HasMatchWithAffectionType(girlDefinition.GetMostFavAffectionType())` | High positive bonus |
| **Least-Favorite Affection** | `HasMatchWithAffectionType(girlDefinition.GetLeastFavAffectionType())` | Low priority / slight penalty |
| **Stamina Recovery** | `HasMatchWithResourceType(PuzzleResourceType.STAMINA)` when focused stamina is low | High priority bonus |
| **Free Move / Sentiment** | `GetMovesCost() == 0` or `HasMatchWithResourceType(PuzzleResourceType.MOVES)` | Positive bonus |
| **Match Length & Cascades** | `HasMatchWithLength(NumberComparisonType.GREATER_THAN, 3)` and total `allSlots.Count` | Scales linearly per extra token |

This lightweight one-ply evaluator is fast enough to run in under a millisecond per turn while reliably clearing dates, nonstop rounds, and the Nymphojinn boss encounter.

---

## 6. Supporting Systems for Speed, Determinism, and Observability

A full playthrough of *HuniePop 2* involves thousands of DOTween animations, token drops, and dialog delays. Running the game at `1x` speed would make automated regression testing impractical, so `Hp2AutoTester` requires supporting infrastructure to keep runs fast, reproducible, and diagnostic:

* **Time, Background Execution, and Tween Acceleration**: Enable `Application.runInBackground = true` so unattended test runs do not pause when the window loses focus, and provide a configurable `Time.timeScale` multiplier (for example, `5x` to `20x`) paired with automatic `CutsceneManager.standbyProceed` advancement so animations and waits complete rapidly without skipping tween completion callbacks.
* **Deterministic RNG Seeding**: Initialize `UnityEngine.Random.InitState(seed)` at the start of each test run and record the seed in the run header. This allows any soft-lock, unwinnable board, or mod interaction bug to be reproduced deterministically.
* **Soft-Lock Watchdog**: Track elapsed real-time seconds since the last meaningful state change (`GameStateId`, `PuzzleGameState`, `CutsceneManager` step index, or `TalkManager` step). If the runner stalls in `ANIMATING`, `MOVING`, or an active cutscene past a configurable threshold (such as 15 real-time seconds), abort the run and dump the current state, location, active `GirlPairDefinition`, open `UiWindow` stack, and recent log entries.
* **Continuous Invariant Assertions**: Attach a listener to `Application.logMessageReceived` to fail the run on any unhandled `Exception` or `NullReferenceException`. At state transitions, verify that `Game.Persistence.SaveGame()` and `ModSaveData` serialization complete without error and that active UI slots remain within expected bounds.
* **Milestone Save Snapshots**: Automatically copy `PlayerFile` and `ModSaveData.json` at key checkpoints (post-tutorial, pre-Volcano, and post-game) so late-game or boss-specific test scenarios can be launched in seconds without replaying the early game.
* **Structured Run Telemetry**: Emit a machine-readable JSON or Markdown summary at the end of every run capturing the RNG seed, loaded BepInEx plugins, real-time duration, dates completed, pairs brought to `LOVERS`, story milestones reached, and any logged warnings or assertions.

---

## 7. End-to-End Test Scenarios and Mod-Suite Matrix

Once the core driver and supporting systems are operational, test runs can be parameterized by active mod profile and starting save snapshot. Running the suite against both vanilla and modded configurations validates that `Hp2BaseMod` remains neutral on its own while supporting complex downstream mechanics.

The table below outlines the primary test scenarios and the specific invariants each scenario verifies.

| Scenario | Active Mods / Setup | Target Progression & Key Verification |
| :--- | :--- | :--- |
| **Vanilla Baseline** | `Hp2BaseMod` only, clean save | Full run from tutorial to `STORY_PROGRESS_COMPLETE`; confirms zero vanilla regressions |
| **`SingleDate` Integration** | `Hp2BaseMod` + `SingleDate` | Selects single-girl pairs in Finder, completes single dates (talk, gift, puzzle), and reaches ending without null-refs on the empty partner slot |
| **`ExtraLocations` Coverage** | `Hp2BaseMod` + `ExtraLocations` | Navigates to added sim and date venues; verifies Finder pagination, arrival/departure sequences, and date greetings |
| **Wardrobe & Tweaks UI** | `Hp2BaseMod` + `ExpandedWardrobe` + `Hp2BaseModTweaks` | Verifies wardrobe/photo album pagination, style unlocks, and post-boss Kyu, Moxie, and Jewn unlocks |
| **`RepeatThreesome` Post-Game** | `Hp2BaseMod` + `RepeatThreesome` (post-game snapshot) | Re-dates `LOVERS` pairs at sex and non-sex locations (with local code unlocked) to verify `PuzzleRoundOver` overrides |
| **`Randomizer` Compatibility** | `Hp2BaseMod` + `Randomizer` (seeded) | Completes dates with randomized pairs, names, and preferences to confirm the oracle and solver make no hardcoded vanilla assumptions |
| **No-Moves & Save/Reload Stress** | Any profile, mid-run injection | Forces `PossibleMovesCheck()` failure to verify `noMovesAbilityQueue` recovery, and triggers `Game.Persistence.SaveGame()` + reload mid-session to verify `ModInterface.Save` persistence |

Executing this matrix on a fixed schedule or before mod releases provides end-to-end confidence across the entire *HuniePop 2* modding ecosystem.
