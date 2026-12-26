<!--
  GENERATED FILE -- DO NOT EDIT. Source: ExtraPairs/page.md
  Generator: 2.2.0 (92b5f550)
-->

# ExtraPairs

Adds new character pairings, custom relationship cutscenes, and baggage mechanics for [HuniePop 2 - Double Date](https://huniepop2doubledate.com/), built on [Hp2BaseMod](../Hp2BaseMod/README.md) and [HuniePop Ultimate](../HuniePopUltimate/README.md).

## Features

* **Tiffany x Audrey Pairing**: Full pairing with custom intro (Airport), attracted, pre-sex (Rooftop Lounge, Evening), and post-sex cutscenes, plus a pair CG photo.
* **Tiffany's Baggages** (replaces [HuniePop Ultimate](../HuniePopUltimate/README.md) placeholders):
  * **Mommy Issues**: Romance tokens also count as Tiffany's least desired affection type.
  * **People Pleaser**: Tiffany gives some of her sentiment, stamina, and passion matches to her date instead.
  * **Perfectionist**: Power tokens have a 50% chance to not be scored and remain on the grid.
* **Audrey's Baggages** (replaces [HuniePop Ultimate](../HuniePopUltimate/README.md) placeholders):
  * **Mega Bitch**: Audrey loses 5% Passion whenever sentiment is matched on her or her date.
  * **Materialistic**: Audrey earns 50% affection until given a date gift.
  * **Addict**: After matching a power token on Audrey, focus locks to her, she no longer loses stamina, and she becomes upset if a match of 3 without a power token is made.
* **Location & Progression Gating** (configurable in `BepInEx/config/OSK.BepInEx.ExtraPairs.cfg`):
  * `RestrictToHpuLocationsBeforeMeeting`: Keeps Tiffany and Audrey at HuniePop Ultimate locations until their pair is met (excluding the Airport meeting).
  * `EnablePairMeetingRequirements`: When [Single Date](../SingleDate/README.md) is installed, unlocks Tiffany x Audrey only after going on a single date with Tiffany and reaching lovers with Audrey.

## Dependencies

* [**HuniePop 2 - Double Date**](<https://huniepop2doubledate.com/>)
* [**BepInEx**](<https://github.com/BepInEx/BepInEx/releases>)
* [**Hp2BaseMod**](<../Hp2BaseMod/README.md>)
* [**HuniePop Ultimate**](<../HuniePopUltimate/README.md>)

## Installation

* Install [**Hp2BaseMod**](../Hp2BaseMod/README.md)
* Install [**HuniePop Ultimate**](../HuniePopUltimate/README.md)
* *(Optional)* Install [**Single Date**](../SingleDate/README.md) for single-date progression gating
* Place the `ExtraPairs` folder in `HuniePop 2 - Double Date/BepInEx/plugins`

(The folder must be `ExtraPairs`! If it's something like `ExtraPairs_v1.x.x`, take the `ExtraPairs` folder out of that one!)

## Contributions

* **Developer**: OneSuchKeeper ([Linktree](<https://linktr.ee/onesuchkeeper>))
