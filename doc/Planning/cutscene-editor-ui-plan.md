# Cutscene Editor UI — Design Plan

## 1. Overview & Goals

This document plans an in-game **Cutscene Editor UI** for HuniePop 2 (`Hp2BaseMod` / mod suite). The editor allows players and modders to:

1. Open the editor from the **Settings** app on the **Title Screen** (`UiTitleCanvas`).
2. Browse and select any loaded `CutsceneDefinition` (base-game or modded).
3. Inspect, add, remove, reorder, and edit `CutsceneStepSubDefinition` entries via an **extensible step-type registry** where each step type is a registered class instance that supplies its own editor UI (generic parameter form for simple steps, or dedicated UI for complex steps like `DialogLine`).
4. Author `DIALOG_LINE` (`DialogLine`) steps with:
   - **Inline pause syntax** (`▸`) editing and duration/preview helpers.
   - A **visual expression timeline** for `startExpression`, `expressions` (`percentRead` keyframes), and `endExpression`.
5. Preview changes live and export/save edits in a format compatible with `CutsceneDataMod` / `CutsceneStepInfo` / `DialogLineDataMod`.

---

## 2. Entry Point: Title Screen Settings

### 2.1 Existing Title Screen & Settings Behavior

- On the title screen (`UiTitleCanvas`), `Game.Manager.Ui.currentCanvas.titleCanvas` is `true`.
- When the player opens the cellphone on the title screen and navigates to the Settings app (`UiCellphoneAppSettings`), `UiCellphoneAppSettingsPatch.Refresh` hides the in-game-only UI (`postGameContainer`, `forfeitCanvasGroup`, `returnCanvasGroup`) and moves `settingSelectorsContainer` to `settingSelectorsAltPos`.
- This leaves the lower portion of the Settings app screen unused on the title screen.

### 2.2 Integration Plan

- **Button Placement:** Add a **"CUTSCENE EDITOR"** button inside `UiCellphoneAppSettings` (styled consistently with `returnButton` / `ButtonBehavior` via `Hp2ButtonWrapper`), shown **only** when `Game.Manager.Ui.currentCanvas.titleCanvas` is `true` and hidden during active gameplay.
- **Opening Flow:**
  1. Player clicks **CUTSCENE EDITOR** in Title Screen Settings.
  2. `UiTitleCanvas` locks/hides the cellphone (or dims the title background) and opens the Cutscene Editor root canvas/overlay above the title screen.
  3. Clicking **Close / Back** prompts if there are unsaved changes, tears down or hides the editor overlay, and restores the Title Screen (and cellphone state).
- **UI Framework:**
  - Can be built as a dedicated `Canvas` overlay (using Unity uGUI / `ScrollRect` / `TMP` or `UnityEngine.UI.Text` matching base-game assets) managed by a controller attached via `ModEvents.TitleCanvasReady` / `UiCellphoneAppSettings` patch, or packaged with an AssetBundle prefab similar to `Hp2BaseModTweaks/UiPrefabs.cs`.
  - Ensure `UiTitleCanvas.canvasLocked` or a raycast-blocking backdrop prevents accidental clicks on title screen elements while the editor is open.

---

## 3. Workspace Layout

A 3-column layout (plus top toolbar) fits naturally at 16:9 resolutions:

```text
+-----------------------------------------------------------------------------------+
| [Cutscene Selector / Filter]   [Cutscene Name & CleanUpType]   [Save/Export] [X]  |
+----------------------+-------------------------------+----------------------------+
|                      |                               |                            |
|  1. Cutscene Browser |  2. Step List                 |  3. Step Inspector         |
|  (Collapsible)       |  (Ordered steps in branch)    |  (Context-sensitive fields |
|                      |                               |   for selected stepType)   |
|  - Search box        |  [#0] LOAD_GIRL (Girl A)      |                            |
|  - Filter: All/Mod   |  [#1] DIALOG_LINE (Girl A)    |  If DIALOG_LINE:           |
|  - Cutscene list     |  [#2] CHANGE_EXPRESSION       |   - Text + Inline Pauses   |
|    (ID, Name, Steps) |  [#3] BRANCH                  |   - Expression Timeline    |
|                      |  [+ Add Step] [Duplicate]     |   - Live Preview / Scrub   |
|                      |                               |                            |
+----------------------+-------------------------------+----------------------------+
```

1. **Top Toolbar:**
   - Currently loaded cutscene label (`RelativeId` / internal index + name).
   - `CutsceneDefinition.cleanUpType` dropdown (`CutsceneCleanUpType`: `NONE`, `EMPTY`, `FULL`).
   - **Save / Apply to Memory** (updates the live `CutsceneDefinition` for the current session), **Export JSON** (writes `CutsceneDataMod`-compatible JSON to disk), **Revert**, and **Close**.
2. **Left Panel — Cutscene Browser (Collapsible):**
   - Search bar (filters by cutscene name, numeric ID, or mod source).
   - Category/source filter (`All`, `Base Game`, `Modded`, `Modified in Session`).
   - Scrollable list showing cutscene ID, name, and step count.
   - Selecting a cutscene loads `CutsceneDefinition.steps` into the Step List (with an unsaved-changes confirmation if dirty).
3. **Center Panel — Step List:**
   - Ordered list of `CutsceneStepSubDefinition` items in the active `steps` list (or active sub-branch when drilling into `BRANCH` or `DIALOG_OPTIONS`).
   - Each row displays:
     - Step index (`#0`, `#1`, …)
     - Registered step type badge & summary provided by the matching step descriptor (e.g., target girl/orientation, first ~30 chars of dialog text, branch count, or custom mod step summary)
     - `skipStep` mute/eye toggle
     - Reorder controls (Up / Down / drag handle), Duplicate, and Delete.
   - Footer: **+ Add Step** button (opens a picker populated from the **Step Type Registry**, grouped by category/mod).
   - Breadcrumb bar when editing nested steps inside `CutsceneBranchSubDefinition.steps` or `CutsceneDialogOptionSubDefinition.steps`.
4. **Right Panel — Step Inspector:**
   - Resolves the matching descriptor from the Step Type Registry for the selected step and mounts that descriptor's editor UI.

---

## 4. Extensible Step Type Registry & Inspector Architecture

Instead of hardcoding UI logic around the `CutsceneStepType` enum, the editor uses a **registry of step-type descriptor instances** (e.g., `CutsceneStepRegistry` / `CutsceneStepDescriptor`). This allows base-game steps, `IFunctionalCutsceneStep` implementations, and mod-defined `CutsceneStepSubDefinition` subclasses to be edited uniformly.

### 4.1 Registry & Descriptor Design

- **Registry (`CutsceneStepRegistry`):**
  - Exposed through `ModInterface` (or the Cutscene Editor module) with `Register(CutsceneStepDescriptor descriptor)` and `Resolve(CutsceneStepSubDefinition step)`.
  - Pre-populated at startup with descriptors for all built-in base-game step types.
  - Mods can register custom step types (e.g., `IFunctionalCutsceneStep` or custom `CutsceneStepSubDefinition` subclasses) during plugin initialization without modifying the editor.
  - Resolution checks registered descriptors (preferring more specific matches, such as concrete `IFunctionalCutsceneStep` types, before falling back to a default/raw step descriptor if an unknown step is encountered).

- **Step Descriptor (`CutsceneStepDescriptor`):**
  Each registered class instance defines:
  - `Id` / `DisplayName` / `Category` (for the **+ Add Step** picker).
  - `Matches(CutsceneStepSubDefinition step)`: returns `true` if this descriptor owns the step instance.
  - `CreateDefaultStep()`: instantiates a new `CutsceneStepSubDefinition` (or custom subclass / `IFunctionalCutsceneStep`) when added in the editor.
  - `GetSummary(CutsceneStepSubDefinition step)`: formats the one-line summary shown in the Step List.
  - `CreateEditorUi()` (or `ICutsceneStepEditorUi`): returns the UI view/controller responsible for editing this step in the Step Inspector.

### 4.2 Editor UI Implementations

1. **Generic Parameter UI (`GenericStepEditorUi`):**
   - Used by most step types so they do not need bespoke UI code.
   - Configured declaratively by the descriptor via a list of **field/section bindings** (e.g., `bool`, `int`, `float`, `string`, `Enum`, `Vector2`, `GirlDefinition`, `DialogTriggerDefinition`, `AudioKlip`, `Ease`, plus reusable **Common Header** and **Doll Target** sections).
   - Automatically renders labeled controls, binds two-way updates to the step instance, and notifies the editor when dirty.
2. **Custom Step UIs (`ICutsceneStepEditorUi`):**
   - Complex step types supply their own dedicated UI implementation:
     - **`DialogLineStepEditorUi`** (Section 5): Inline `▸` pause editor, purified preview, gender variant tabs, and the visual Expression Timeline + playback scrubber.
     - **`BranchStepEditorUi`**: Condition list editor + branch list with "Edit Branch Steps" drill-down.
     - **`DialogOptionsStepEditorUi`**: Option list editor (`dialogOptionText`, `yuri`, `yuriDialogOptionText`) with "Edit Option Steps" drill-down.
     - **Mod-Provided Custom UIs**: Any mod registering a custom step descriptor can supply either a `GenericStepEditorUi` configuration or its own `ICutsceneStepEditorUi` implementation.

### 4.3 Reusable Common & Doll-Target Sections

- **Common Header (optional/shared):**
  - Descriptor/type label (with option to convert/replace step), `skipStep` toggle, `proceedType` (`CutsceneStepProceedType`: `AUTOMATIC`, `INSTANT`, `WAIT`, `STANDBY`), and `proceedBool` / `proceedFloat` when used by the step.
- **Doll Target Section (opt-in per descriptor):**
  - `dollTargetType` (`CutsceneStepDollTargetType`: `GIRL_DEFINITION`, `ORIENTATION_TYPE`, `RANDOM`, `FOCUSED`)
  - Conditionally shown based on `dollTargetType`:
    - `GIRL_DEFINITION` → `targetGirlDefinition` (Girl picker)
    - `ORIENTATION_TYPE` → `targetDollOrientation` (`DollOrientationType`)
    - `FOCUSED` → `targetAlt` (bool)

### 4.4 Built-In Step Descriptor Registrations

The table below lists the built-in descriptors registered for base-game `CutsceneStepSubDefinition` steps (most using `GenericStepEditorUi` with the listed fields; `DIALOG_LINE`, `BRANCH`, and `DIALOG_OPTIONS` using custom UIs):

| Built-In Descriptor | UI Implementation | Relevant `CutsceneStepSubDefinition` Fields |
| :--- | :--- |
| `NOTHING` | `GenericStepEditorUi` | Common header only |
| `BRANCH` | `BranchStepEditorUi` (Custom) | `branches` (`List<CutsceneBranchSubDefinition>`: `conditions`, `cutsceneDefinition`, nested `steps` with "Edit Branch Steps" button) |
| `GAME_ACTION` | `GenericStepEditorUi` | `logicAction` (`LogicAction` inspector) |
| `SPECIAL_STEP` | `GenericStepEditorUi` | `specialStepPrefab` (prefab picker/name) |
| `CHANGE_EXPRESSION` | `GenericStepEditorUi` | Doll Target + `expressionType` (`GirlExpressionType`), `setMood` (bool); if `!setMood`: `boolValue` (`eyesClosed`); if `setMood`: `floatValue` (mood duration) |
| `DIALOG_LINE` | `DialogLineStepEditorUi` (Custom) | Doll Target + `boolValue` (`isDialogBoxLocked`) + **Dialog Line Editor** (Section 5) |
| `DIALOG_TRIGGER` | `GenericStepEditorUi` | Doll Target + `dialogTriggerDefinition` (DialogTrigger picker) |
| `DOUBLE_TRIGGER` | `GenericStepEditorUi` | `dialogTriggerDefinition`, `boolValue` (use focused girl on date vs random), `proceedBool` |
| `DIALOG_OPTIONS` | `DialogOptionsStepEditorUi` (Custom) | `boolValue` + `dialogOptions` (`List<CutsceneDialogOptionSubDefinition>`: `dialogOptionText`, `yuri`, `yuriDialogOptionText`, nested `steps` with "Edit Option Steps" button) |
| `DOLL_MOVE` | `GenericStepEditorUi` | Doll Target + `dollPositionType` (`DollPositionType`), `floatValue` (duration, default `1f`), `easeType` (`DG.Tweening.Ease`) |
| `LOAD_GIRL` | `GenericStepEditorUi` | Doll Target + `girlDefinition` (null = unload doll), `boolValue` (use explicit indices); if `boolValue`: `expressionIndex`, `hairstyleIndex`, `outfitIndex` |
| `TOGGLE_PHONE` | `GenericStepEditorUi` | `boolValue` (show/hide), `intValue` (`>= 0` header, `<= 0` cellphone, `0` both) |
| `REWIND` | `GenericStepEditorUi` | `intValue` (number of steps to rewind) |
| `PUZZLE_GRID` | `GenericStepEditorUi` | `boolValue` (show/hide) |
| `BANNER_TEXT` | `GenericStepEditorUi` | `boolValue` (show/hide), `bannerTextPrefab`, `intValue` |
| `PUZZLE_REFOCUS` | `GenericStepEditorUi` | `boolValue` (reset moods & set failure expression) |
| `SET_EXHAUSTION` | `GenericStepEditorUi` | Doll Target + `boolValue` (exhausted state) |
| `PLAY_ANIMATION` | `GenericStepEditorUi` | `animationType` (`CutsceneStepAnimationType`), `floatValue`, `intValue`, `boolValue` |
| `SUB_CUTSCENE` | `GenericStepEditorUi` | `subCutsceneType` (`STRAIGHT`, `GIRL_PAIR`, `GIRL_PAIR_ROUND`, `INNER`); if `STRAIGHT`: `subCutsceneDefinition`; if `GIRL_PAIR`: `girlPairRelationshipType` |
| `SHOW_WINDOW` | `GenericStepEditorUi` | `windowPrefab`, `boolValue` |
| `USE_CELLPHONE` | `GenericStepEditorUi` | `intValue` (`openAppIndex`), `boolValue` (`openAppLocked`), `stringValue` (comma-separated frozen app indices) |
| `SHAKE_SCREEN` | `GenericStepEditorUi` | `floatValue` (duration), `intValue` (strength), `boolValue` (fadeOut) |
| `RESET_DOLLS` | `GenericStepEditorUi` | Common header only |
| `TOGGLE_OVERLAY` | `GenericStepEditorUi` | `boolValue` (fade in/out), `floatValue` (duration) |
| `SOUND_EFFECT` | `GenericStepEditorUi` | `audioKlip`, `boolValue` (`false` = `SOUND`, `true` = `VOICE`) |
| `CLEAR_MOOD` | `GenericStepEditorUi` | Doll Target only |
| `PARTICLE_EMITTER` | `GenericStepEditorUi` | `emitterBehavior`, `intValue` (effects container index), `position` (`Vector2`) |
| `SHOW_NOTIFICATION` | `GenericStepEditorUi` | Doll Target + `notificationType` (`CutsceneStepNotificationType`), `stringValue` (message), `floatValue` (duration) |

---

## 5. Dialog Line Editor (`CutsceneStepType.DIALOG_LINE`)

`DialogLine` contains:
- `dialogText` (`string`) & `audioClip` (`AudioClip`)
- `yuri` (`bool`), `yuriDialogText` (`string`), `yuriAudioClip` (`AudioClip`)
- `startExpression` (`DialogLineExpression`)
- `expressions` (`List<DialogLineExpression>`)
- `endExpression` (`DialogLineExpression`)

### 5.1 Inline Pause Syntax (`▸`)

#### How the Game Processes Pauses
In `UiDoll.ReadDialogLine` / `UiDoll.Update` (and `ExpandedUiDoll`):
- Five trailing pause characters (`"▸▸▸▸▸"`) are automatically appended to the active text (`_currentDialogText`).
- Total duration is `_dialogDuration = audioClip != null ? Max(audioClip.length, 0.25f) : Max(_currentDialogText.Length * 0.05f, 0.25f)`.
- Each frame, `num = Clamp01(elapsed / _dialogDuration)` and `num2 = Floor(_currentDialogText.Length * num)`.
- `PurifyDialogText` strips all `▸` (`\u25B8`) characters before assigning `dialogText.text`.
- Consequently, every `▸` inserted into `dialogText` (or `yuriDialogText`) is invisible to the player while consuming `1 / _currentDialogText.Length` of `_dialogDuration`—creating a natural pause in text reveal and mouth animation.

#### UI Design for Inline Pauses
1. **Gender Variant Tabs:** Toggle between **Default (`dialogText` / `audioClip`)** and **Yuri (`yuriDialogText` / `yuriAudioClip`)** when `yuri` is enabled.
2. **Pause-Aware Text Input:**
   - Standard multiline text field where `▸` is preserved and editable directly.
   - **Quick-Insert Pause Toolbar** above the text box:
     - Buttons to insert `▸` at the current caret position: **`+1▸`**, **`+3▸`**, **`+5▸`**, **`+10▸`**.
     - **Insert by Seconds** helper: user enters a target pause duration (e.g., `0.5s`) and clicks **Insert**; the editor computes the approximate `▸` count (when unvoiced, `seconds / 0.05f`; when voiced, `seconds * totalLength / audioClip.length`) and inserts that many `▸` characters.
     - **Remove Pauses** utility button to strip `▸` from the selection or entire line.
3. **Purified Live Preview:**
   - Read-only preview box below the input showing the exact rendered text (with `▸` stripped) alongside calculated total duration (`_dialogDuration` in seconds) and character count (raw vs. purified).

---

### 5.2 Expression Timeline

#### How the Game Evaluates Expressions
- **`startExpression`:** Applied immediately when `ReadDialogLine` starts (`expressionType`, `eyesClosed`).
- **`expressions` (`List<DialogLineExpression>`):** Checked sequentially during `UiDoll.Update`:
  ```csharp
  if (_dialogExpressionIndex < _currentDialogLine.expressions.Count
      && num >= _currentDialogLine.expressions[_dialogExpressionIndex].percentRead)
  ```
  Because `UiDoll` advances `_dialogExpressionIndex` linearly, **`expressions` must always remain sorted in ascending order of `percentRead` (`0.0f` to `1.0f`)**.
- **`endExpression`:** Applied in `StopDialogLine` when the line finishes (unless `soft == true` or a mood override is active).

#### Timeline UI Design
1. **Horizontal Timeline Track (`0%` → `100%`):**
   - **Start Pin (`0%`):** Fixed marker on the left representing `startExpression`.
   - **End Pin (`100%`):** Fixed marker on the right representing `endExpression`.
   - **Keyframe Track:** Interactive horizontal bar between `0%` and `100%` displaying a draggable marker for each entry in `DialogLine.expressions`.
     - Clicking an empty spot on the track adds a new `DialogLineExpression` at that `percentRead` (defaulting to the previous expression's type).
     - Dragging a marker updates its `percentRead` in real time and **auto-sorts** `DialogLine.expressions` so `_dialogExpressionIndex` order is always valid.
2. **Text-Sync Ruler (Character Mapping):**
   - Directly above or below the timeline track, display a tick/preview indicator showing **which character in `_currentDialogText`** corresponds to the hovered or selected `percentRead` (`Floor((text.Length + 5) * percentRead)`).
   - This lets the user see the exact word or `▸` pause where an expression change will trigger.
3. **Selected Keyframe Inspector:**
   - Appears below the timeline when `Start`, `End`, or any mid-line keyframe is selected:
     - **Expression Type:** Dropdown/grid of all `GirlExpressionType` values (`NEUTRAL`, `ANNOYED`, `DISAPPOINTED`, `EXCITED`, `CONFUSED`, `INQUISITIVE`, `SARCASTIC`, `SHY`, `HORNY`, `EXHAUSTED`, `UPSET`).
     - **Eyes Closed:** Toggle (`eyesClosed`).
     - **Position (`percentRead`):** Numeric input + slider (`0.00` – `1.00`, disabled/locked for `Start` and `End`), plus a readout in seconds (`percentRead * _dialogDuration`).
     - **Delete Keyframe** button (for mid-line `expressions` entries).
4. **Live Line Playback & Scrubber:**
   - **Play / Pause / Scrub** controls on the timeline:
     - Plays `audioClip` (if assigned) and animates the purified typewriter reveal in the preview box.
     - Displays the active `GirlExpressionType` + `eyesClosed` state (and optional target girl portrait preview) as the playhead crosses `startExpression`, each `expressions` keyframe, and `endExpression`.

---

## 6. Persistence & Export

- **Session Apply:** Edits mutate the in-memory `CutsceneDefinition` (or a working copy applied on save) so the player can immediately start a save or test the cutscene in-game.
- **File Export / Persistence:**
  - Export modified cutscenes as JSON matching `Hp2BaseMod.GameDataInfo.CutsceneDataMod` (`CutsceneStepInfo`, `DialogLineDataMod`, `DialogLineExpression`) so modders can drop exported files directly into their mod's data folder.
  - Optionally store user overrides in a dedicated `CutsceneEditor` folder under BepInEx config/mod data and auto-apply them on `PostDataMods` if the player wants persistent personal edits across launches.

---

## 7. Implementation Phases (Suggested)

1. **Phase 1 — Title Screen Entry & Shell:** Add the Settings button on `UiTitleCanvas`, open/close the editor overlay, and build the Cutscene Browser + Step List.
2. **Phase 2 — Step Type Registry & Generic Inspector:** Implement `CutsceneStepRegistry`, `CutsceneStepDescriptor`, `GenericStepEditorUi`, reusable Common/Doll-Target sections, and register built-in descriptors (plus `BranchStepEditorUi` and `DialogOptionsStepEditorUi` for nested navigation).
3. **Phase 3 — Custom Dialog Line UI (`DialogLineStepEditorUi`):** Build the `▸` inline pause editor/toolbar, purified preview, and the Expression Timeline with drag/auto-sort and playback scrubber.
4. **Phase 4 — Export & Persistence:** Add `CutsceneDataMod` JSON export and optional auto-load overrides.
