<!--
  GENERATED FILE -- DO NOT EDIT. Source: DataLoader/page.md
  Generator: 2.2.0 (92b5f550)
-->

# DataLoader

An in-game editor suite and standalone JSON content loader for [HuniePop 2 - Double Date](https://huniepop2doubledate.com/), built on [Hp2BaseMod](../Hp2BaseMod/README.md).

DataLoader lets players and mod authors create, inspect, clone, edit, and export game data as portable JSON files without writing C# code—and automatically loads JSON mods placed in its plugin or config folders on startup.

## Opening the Editors

On the **Title Screen**, click the **`Editors v`** dropdown next to the Close button to open any of the built-in editors:

* **Meta Data Editor** — Set your mod identifier (`ModGuid`), register external audio/image folders, path roots, and Unity AssetBundles, and preview assets.
* **Cutscene Editor** — Browse cutscenes per mod, drag-and-reorder steps horizontally, visually align word/pause timing and expression keyframes against audio waveforms, edit dialog options & branches, and preview live doll animations/lip-sync.
* **Character Editor** — Edit character properties, talk handlers, favorite/least-favorite affections, multiple bodies (`Scale`, FX offsets, `BackPos`/`HeadPos`, location styles), doll parts (with drag positioning & 1:1 / Fit preview), outfits, hairstyles, expressions, special parts, favorite answers, her questions, and per-location date greetings.
* **Girl Pair Editor** — Edit pairings (2 or N participants), meeting/sex locations, location pools, pair styles, relationship cutscenes, and custom outcome cutscenes.
* **Dialog Trigger Editor** — Edit trigger rules, response triggers, priority, and per-character dialog lines using the Cutscene dialog-line editor.
* **Item Editor** — Edit items, expansion handlers (`GiftHandler`, `StoreHandler`, `Affection`), costs, prerequisites, and baggage items.
* **Location Editor** — Edit locations, hub/normal/non-stop/post-boss flags, allowed times of day, backgrounds, music, special labels, and arrive/depart logic bundles.
* **Photo Editor** — Edit photo metadata and big/thumbnail sprites (censored, uncensored, wet, and alt variants).
* **Fav Question Editor** — Edit favorite questions and answer entries with stable `RelativeId` lookups.
* **Ability Editor** — Edit data-driven puzzle abilities, target token conditions, and execution steps (or inspect functional C# abilities).
* **Ailment Editor** — Edit data-driven baggage ailments, hints, triggers, modifiers, and conditions (or inspect functional C# ailments).
* **Token Editor** — Edit puzzle tokens, `PuzzleResource`/`TokenHandler` bindings, difficulty weights, match SFX, and sprites.
* **Energy Editor** — Edit energy colors, materials, surge expressions, and sprite sets.
* **Code Editor** — Edit secret cellphone codes and generate MD5 hashes from uppercase plaintext matching the base game.

## Where JSON Files Live

On startup, `DataLoader` loads `metadata.json` and all `*.json` files from:

1. **Mod / Plugin content:** `BepInEx/plugins/DataLoader/<Type>/`
2. **User / Editor overrides:** `BepInEx/config/DataLoader/<Type>/`

`<Type>` folders: `Abilities`, `Ailments`, `Codes`, `Cutscenes`, `DialogTriggers`, `DLCs`, `Energy`, `GirlPairs`, `Girls`, `Items`, `Locations`, `Photos`, `Questions`, `Tokens`.

Clicking **Save JSON** in any editor writes to `BepInEx/config/DataLoader/<Type>/` with portable relative asset paths and `RelativeId` source mappings so mods can be redistributed cleanly.

## Dependencies

* [**HuniePop 2 - Double Date**](<https://huniepop2doubledate.com/>)
* [**BepInEx**](<https://github.com/BepInEx/BepInEx/releases>)
* [**Hp2BaseMod**](<../Hp2BaseMod/README.md>)

## Installation

* Install [**Hp2BaseMod**](../Hp2BaseMod/README.md) (`OSK.BepInEx.Hp2BaseMod.dll` and `Newtonsoft.Json.dll`) in `HuniePop 2 - Double Date/BepInEx/plugins/Hp2BaseMod/`
* Place the `DataLoader` folder (`OSK.BepInEx.DataLoader.dll`) in `HuniePop 2 - Double Date/BepInEx/plugins`

(The folder must be `DataLoader`! If it's something like `DataLoader_v1.x.x`, take the `DataLoader` folder out of that one!)

## Further Reading

* [DataLoader & JSON GameDataMods Guide](../doc/Reference%20Guides/dataloader-and-json-gamedatamods-guide.md)
* [02. Data Modding & Relative ID System](../doc/Starter%20Guide/02-data-modding-and-relative-id.md)

## Contributions

* **Developer**: OneSuchKeeper ([Linktree](<https://linktr.ee/onesuchkeeper>))
