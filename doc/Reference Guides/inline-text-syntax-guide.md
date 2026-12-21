# HuniePop 2 Inline Text Syntax Developer Reference

Modders authoring custom dialog lines, choice prompts, and item descriptions in *HuniePop 2* interact with two distinct text-rendering pipelines: standard Unity `Text` components (such as character dialog boxes and dialog options) and `SuperTextMesh` components (such as item tooltips and store slots). Using the wrong tag syntax for a given surface causes raw markup to appear in-game or get stripped before rendering.

## 1. Text Rendering Pipelines at a Glance

Before writing inline markup, verify which component and preprocessor handle the target text field. The table below maps each major mod-authored text surface to its underlying component, preprocessor, and supported inline syntax.

| Text Surface | Underlying Component | Preprocessor | Supported Markup |
| :--- | :--- | :--- | :--- |
| **Dialog Lines** (`DialogLine.dialogText`, `yuriDialogText`) | `UnityEngine.UI.Text` (`UiDoll.dialogText`) | `UiDoll.PurifyDialogText` + `ModInterface.Events.PurifyDialogText` | `▸` pauses; Unity Rich Text (`<color=...>`, `<b>`, `<i>`); avoid `[` and `]` |
| **Dialog Options** (`UiWindowDialogOptions` / `dialogOptionInfos`) | `UnityEngine.UI.Text` (`UiWindowDialogOptions`) | `UiManager.ColorizeText(..., false, ...)` | `[[key]text]` (expands `@` to `` `#|#` `` and wraps in `<color=#RRGGBBFF>`) |
| **Item Descriptions** (`ItemDefinition.itemDescription`) | `SuperTextMesh` (`UiTooltipItem.descriptionLabel`) | `UiManager.ColorizeText(..., true, false)` | `[[key]text]` (expands `@` to `<q=iconName>` and wraps in `<c=#RRGGBBFF>`), plus `SuperTextMesh` tags |
| **Item Category & Store Labels** (`ItemDefinition.categoryDescription`, `UiAppStoreSlot`) | `SuperTextMesh` (`UiTooltipItem.categoryLabel`, `UiAppStoreSlot`) | Direct `SuperTextMesh.ParseText` | `SuperTextMesh` tags (`<c=...>`, `<q=...>`, `<b>`, `<i>`, etc.) |

## 2. Dialog Line Syntax (`UiDoll` & `DialogLine`)

Character dialog in `UiDoll.ReadDialogLine` and `ExpandedUiDoll` is rendered through a standard `UnityEngine.UI.Text` field (`UiDoll.dialogText`) rather than `SuperTextMesh`. Its primary inline control is the pause character `▸` (`\u25B8`), which paces text reveal and mouth animation without appearing on screen.

### Inline Pauses (`▸`)

When a dialog line begins, `UiDoll.ReadDialogLine` (and `ExpandedUiDoll`) automatically appends five trailing pause characters (`"▸▸▸▸▸"`) to the active line (`_currentDialogText`). Total line duration is computed as:

$$\text{duration} = \begin{cases} \max(\text{audioClip.length},\; 0.25\text{s}) & \text{if voiced} \\ \max(\text{rawLength} \times 0.05\text{s},\; 0.25\text{s}) & \text{if unvoiced} \end{cases}$$

Each frame, `UiDoll` reveals `Floor(rawLength * Clamp01(elapsed / duration))` characters. Because `PurifyDialogText` executes `text.Replace("▸", "")` before assigning `dialogText.text`, every `▸` in `dialogText` or `yuriDialogText` is invisible to the player while consuming $1 / \text{rawLength}$ of the total duration.

*   **Unvoiced pause estimation:** At the default $0.05\text{s}$ per character, inserting `N` copies of `▸` adds roughly $N \times 0.05\text{s}$ of pause (for example, `10` characters for ~`0.5s`).
*   **Voiced pause estimation:** Because total duration is anchored to `audioClip.length`, inserting `▸` redistributes reveal pacing across the clip rather than extending it; approximate count is $\text{seconds} \times \text{rawLength} / \text{audioClip.length}$.

### `PurifyDialogText` Caveats & Mod Hooks

During typewriter reveal, `UiDoll.Update` wraps the unrevealed suffix in `INLINE_STYLER_START` (`"<color=#FFFFFF00>"`) and `INLINE_STYLER_END` (`"</color>"`) to keep word-wrapping stable. `UiDoll.PurifyDialogText` then runs a loop (`while (text.Contains("["))`) that strips every substring from `[` through `]` (preserving only substrings that contain `INLINE_STYLER_START`).

*   **Avoid square brackets in dialog lines:** `UiDoll` does not call `ColorizeText`, so `[[key]text]` is not supported in dialog lines. Any `[...]` substring is stripped by `PurifyDialogText`, and an unmatched `[` without a closing `]` causes `IndexOf("]")` to return `-1` and throw an `ArgumentOutOfRangeException`.
*   **Use Unity Rich Text, not `SuperTextMesh` tags:** Because `UiDoll.dialogText` is a `UnityEngine.UI.Text`, `<c=...>` and `<q=...>` tags are not parsed there.
*   **Custom purification via `ModInterface.Events.PurifyDialogText`:** Mods can subscribe to `PurifyDialogText` to implement custom inline tokens. For example, `HuniePopUltimate` uses `*...*` to hide silent/action text during rendering while still counting those characters toward reveal timing, and converts `·` to `▸` when importing legacy lines.

## 3. Color & Icon Markup (`UiManager.ColorizeText`)

`UiManager.ColorizeText(string strText, bool superText = false, bool justClean = false)` provides a shared shorthand for themed colors and inline icons. It scans for `[[key]text]` tokens and looks up `key` in `UiManager._keyColors` (populated from `UiManager.keyColorInfos`, where each `KeyColorInfo` defines `key`, `color`, and `iconName`).

*   **`superText: true` (Item descriptions & `SuperTextMesh` fields):** Replaces `@` inside `text` with `<q={iconName}>` and wraps `text` in `<c=#{RRGGBB}FF>...</c>`.
*   **`superText: false` (Dialog options & `UnityEngine.UI.Text` fields):** Replaces `@` inside `text` with `` `#|#` `` and wraps `text` in `<color=#{RRGGBB}FF>...</color>`.
*   **`justClean: true` (Shadow/outline passes):** Strips the `[[key]...]` wrapper and leaves plain `text` without color tags (used by `UiWindowDialogOptions` for `labelShadow`).
*   **Unknown keys:** If `key` is not in `_keyColors`, `ColorizeText` strips the `[[key]` and `]` wrapper and outputs `text` unmodified.

The table below lists `[[key]text]` keys observed across the base game and downstream mods.

| Key | Example Usage | Target Surface |
| :--- | :--- | :--- |
| `style` | `"Give to a professor for +1 [[style]@Style] EXP."` | Item description (`HuniePopUltimate`) |
| `passion` | `"+1 [[passion]@Passion] EXP."` | Item description (`HuniePopUltimate`) |
| `broken` | `"[[broken]@Sensitivity]"` | Item / resource text (`SingleDate`) |
| `Hunie` | `"Earn an additional +50% [[Hunie]hunie] while talking with her."` | Item description (`HuniePopUltimate`) |
| `highlight` | `"How [[highlight]old are you]?"`, `"The [[highlight]VOLCANO]."` | Dialog / question options (`HuniePopUltimate`, `ExtraLocations`) |

## 4. Item Descriptions & Tooltips (`UiTooltipItem` & `ItemDefinition`)

`UiTooltipItem.Populate` assembles item tooltips using three text fields on `ItemDefinition` (`itemName`, `categoryDescription`, `itemDescription`) and passes `itemDescription` through `Game.Manager.Ui.ColorizeText(text, true, false)`.

*   **Fallback template placeholders:** If `itemDef.itemDescription` is empty, `UiTooltipItem` falls back to `itemTypeDescs[(int)itemDef.itemType]` and substitutes `(SHOES_ADJ)` and `(UNIQUE_ADJ)` from `itemDef.girlDefinition.shoesAdj` and `itemDef.girlDefinition.uniqueAdj`. If still empty, it displays a placeholder message.
*   **Category header formatting:** `ItemDefinition.GetCategoryName()` (and `ExpandedItemDefinition.GetCategoryName_Prefix`) formats the category line as `"{prefix} • {categoryDescription}"` when `categoryDescription` is non-empty, using `ExpandedItemDefinition.CategoryPrefix` if set (otherwise titleizing `itemType`, or `"Misc"` when negative).
*   **Tooltip color presets:** `UiTooltipItem` tints `nameLabel`, `categoryLabel`, and `costLabel` from `colorInfos` indexed by `itemType` (or `itemDef.tooltipColorIndex` if `> 0`).
*   **Direct `SuperTextMesh` tags in descriptions:** Because `descriptionLabel` is a `SuperTextMesh`, mods can also embed raw `<c=#RRGGBBAA>...</c>` and `<q=iconName>` tags directly when targeting a custom color or icon not registered in `UiManager._keyColors` (for example, `SingleDate` uses `"On single dates, each <c=#5E2782FF><q=hp_token_broken>Broken Heart</c> token matched..."`).

## 5. `SuperTextMesh` Inline Tag Quick Reference

Any field backed by `SuperTextMesh` (`UiTooltipItem.descriptionLabel`, `UiTooltipItem.categoryLabel`, `UiAppStoreSlot`) is parsed by `SuperTextMesh.ParseText`. The table below summarizes the core tags available to modders.

| Tag | Closing Tag | Purpose & Accepted Values |
| :--- | :--- | :--- |
| `<c=...>` | `</c>` | Sets text color, gradient, or texture. Accepts `STMColorData`/`STMGradientData`/`STMTextureData` keys, comma-separated combinations, built-in names (`red`, `green`, `blue`, `yellow`, `cyan`, `magenta`, `white`, `black`, `gray`, `grey`, `clear`), or hex codes (`ValidHexcode`: 3, 4, 6, or 8 hex digits, with or without leading `#`). |
| `<q=iconName>` | *(none)* | Inserts an inline quad sprite/icon registered in `SuperTextMeshData.quads` (such as `hp_token_broken` or a `KeyColorInfo.iconName`). |
| `<b>` / `<i>` | `</b>` / `</i>` | Applies bold or italic `FontStyle` to the enclosed text. |
| `<size=N>` | `</size>` | Sets character size to float `N` (parsed with `CultureInfo.InvariantCulture`). |
| `<w>` / `<w=name>` | `</w>` | Applies default or named wave animation from `SuperTextMeshData.waves`. |
| `<j>` / `<j=name>` | `</j>` | Applies default or named jitter animation from `SuperTextMeshData.jitters`. |
| `<br>` | *(none)* | Inserts a newline (`\n`). |
| `<pause>` | *(none)* | Pauses `SuperTextMesh` reading until advanced (distinct from `UiDoll`'s `▸` dialog pause). |
