# Hp2BaseModTweaks

Companion quality-of-life and UI support mod for [HuniePop 2 - Double Date](https://huniepop2doubledate.com/), built on [Hp2BaseMod](../Hp2BaseMod/README.md).

## Features

* **UI Pagination:** Adds page navigation controls to the cellphone Finder, Girls, Pairs, Profiles, Gifts, and Photo Album apps, as well as style selection lists for modded girls/outfits.
* **Wardrobe & Post-Game Unlocks:** Adds Kyu and the Nymphojinn (Moxie & Jewn) to the wardrobe after beating the game, unlocking a random style each time the Nymphojinn are defeated (`More Girls In The Wardrobe!`).
* **Inter-Mod Registries:** Exposes `AddLogoSprite` and `AddModCredit` for dependent mods to contribute title logos and credits.
* **Console Commands:**
  * `/seticon <fileIndex> <sourceGuid> <girlLocalId>`: Sets a save file's icon to a specific girl.
  * `/hub <fileIndex>`: Resets a save file's location and state to the Hub.
  * `/art`: Prints ASCII art to the log.
* **Secret Cellphone Codes:**
  * `JIZZ FOR ALL`: Toggles female "wet" photos.
  * `STAY FOCUSED`: Toggles running the game while unfocused.
  * `POR QUE NO LOS TRES`: Toggles showing all three Kyu photos when unlocked.
  * `PINK BITCH!`: Toggles fairy wings on all characters.
* **Configuration** (`BepInEx/config/OSK.BepInEx.Hp2BaseModTweaks.cfg`): Configure `UseModLogo`, `DigitalArtCollectionDir`, `RewardSpeedMult`, `InventorySlotCount`, `PuzzleGridColsOverride`, and `PuzzleGridRowsOverride`.

## Dependencies

* [**HuniePop 2 - Double Date**](<https://huniepop2doubledate.com/>)
* [**BepInEx**](<https://github.com/BepInEx/BepInEx/releases>)
* [**Hp2BaseMod**](<../Hp2BaseMod/README.md>)

## Installation

* Install [**Hp2BaseMod**](../Hp2BaseMod/README.md)
* Place the `Hp2BaseModTweaks` folder in `HuniePop 2 - Double Date/BepInEx/plugins`

## Contributions

* **Developer**: OneSuchKeeper ([Linktree](<https://linktr.ee/onesuchkeeper>))
