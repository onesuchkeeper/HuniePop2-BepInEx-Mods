# Girl Body, Parts, and Wardrobe Layout Reference

Characters in `Hp2BaseMod` support multiple bodies (`GirlBodySubDefinition`) per `GirlDefinition`, modular sprite parts (`GirlPartSubDefinition`), expressions, hairstyles, outfits, and conditional special parts. Mods author these declaratively through `GirlBodyDataMod` and its sub-mod classes.

---

## 1. Body Hierarchy & `GirlBodyDataMod`

`GirlDataMod` supplies `IEnumerable<IGirlBodyDataMod>` via `GetBodyMods()`. Each `GirlBodyDataMod` builds or modifies a `GirlBodySubDefinition` (in `Hp2BaseMod.ModGameData`), keyed by `RelativeId`.

| `GirlBodyDataMod` Field | Target on `GirlBodySubDefinition` | Role |
| :--- | :--- | :--- |
| `bodyName` | `BodyName` | Display name for the body variant |
| `HeadPosition` / `BackPosition` | `HeadPos` / `BackPos` | Anchor offsets used for special effects (`UiDollSpecialEffect`) and UI positioning (replaces deprecated `GirlDefinition.specialEffectOffset`) |
| `BreathEmitterPos` / `UpsetEmitterPos` | `BreathEmitterPos` / `UpsetEmitterPos` | Particle emitter coordinates for breath and upset states |
| `SpecialEffect` | `SpecialEffectPrefab` | `RelativeId` referencing a registered `UiDollSpecialEffect` |
| `PartBody`, `PartNipples`, `PartBlushLight`, `PartBlushHeavy`, `PartBlink`, `PartMouthNeutral` | `PartIndex*` (`int`, default `-1`) | Core doll layer indices resolved from `GirlPartDataMod` entries |
| `expressions` | `Expressions` | `List<IBodySubDataMod<GirlExpressionSubDefinition>>` |
| `hairstyles` | `Hairstyles` | `List<IBodySubDataMod<GirlHairstyleSubDefinition>>` |
| `outfits` | `Outfits` | `List<IBodySubDataMod<GirlOutfitSubDefinition>>` |
| `specialParts` | `SpecialParts` | `List<IBodySubDataMod<GirlSpecialPartSubDefinition>>` |

`GirlSubDataModder.GatherSubMods(...)` aggregates all `bodyMods`, `partMods`, `expressionMods`, `outfitMods`, `hairstyleMods`, and `specialPartMods` by `GirlId` and `BodyId`, including nested sub-parts returned by `GetPartDataMods()`.

---

## 2. Doll Parts & Layer Slots (`GirlPartDataMod`, `GirlPartType`)

Every visual piece on a `UiDoll` is a `GirlPartSubDefinition` configured by `GirlPartDataMod`:

| Property | Type | Purpose |
| :--- | :--- | :--- |
| `PartType` | `GirlPartType?` | Determines the rendering layer on the doll |
| `PartName` | `string` | Identifier for the part |
| `X`, `Y` | `int?` | Pixel coordinates relative to the doll's canvas |
| `SpriteInfo` | `IGameDefinitionInfo<Sprite>` | Sprite source (`SpriteInfoExternal` / `SpriteInfoTexture` / `SpriteInfoInternal`) |
| `MirroredPart` | `IBodySubDataMod<GirlPartSubDefinition>` | Optional mirrored variant |
| `AltPart` | `IBodySubDataMod<GirlPartSubDefinition>` | Optional alternate variant |

### `GirlPartType` Values (18 Layers)

| Category | Enum Members |
| :--- | :--- |
| **Base & Body** | `BODY`, `NIPPLES`, `OUTFIT` |
| **Hair** | `BACKHAIR`, `FRONTHAIR` |
| **Face & Expressions** | `EYEBROWS`, `EYES`, `EYESGLOW`, `BLINK`, `BLUSHHEAVY`, `BLUSHLIGHT`, `MOUTH`, `MOUTHOPEN`, `PHONEMES`, `PHONEMESTEETH` |
| **Special Accessories** | `SPECIAL1`, `SPECIAL2`, `SPECIAL3` |

---

## 3. Hairstyles, Outfits, and `ExpandedStyleDefinition`

Hairstyles (`HairstyleDataMod` → `GirlHairstyleSubDefinition`) and outfits (`OutfitDataMod` → `GirlOutfitSubDefinition`) share common pairing and unlock metadata stored on `ExpandedStyleDefinition` (accessed via `.GetExpansion()`).

### Common Style Properties

| Property | `HairstyleDataMod` | `OutfitDataMod` | Meaning |
| :--- | :--- | :--- | :--- |
| `Name` | Yes | Yes | Display name in Wardrobe app |
| `FrontHairPart` / `BackHairPart` | Yes | — | `GirlPartDataMod` for front and back hair layers |
| `OutfitPart` | — | Yes | `GirlPartDataMod` for the outfit layer |
| `HideNipples` | — | Yes | Hides the `NIPPLES` layer when worn |
| `HideSpecial` | Yes | Yes | Suppresses special parts when worn |
| `IsNSFW` | Yes | Yes | Marks style as NSFW (gated by NSFW/censor rules) |
| `IsCodeUnlocked` | Yes | Yes | Unlocked via secret code rather than default progression |
| `IsPurchased` | Yes | Yes | Available/purchased state in store/wardrobe |
| `TightlyPaired` | Yes | Yes | Forces matching hairstyle/outfit to equip together |
| `PairOutfitId` / `PairHairstyleId` | Yes (`PairOutfitId`) | Yes (`PairHairstyleId`) | `RelativeId?` of the paired style |

### Vanilla `StyleId` Constants

`StyleId` (`DefaultDataLookup/StyleId.cs`) provides `RelativeId` constants for the 10 vanilla style slots (`-1, 0` through `-1, 9`): `Relaxing` (0), `Activity` (1), `Romantic` (2), `Party` (3), `Water` (4), `Sexy` (5), `Bonus1` (6), `Bonus2` (7), `Bonus3` (8), `Bonus4` (9).

### Applying Styles Programmatically (`GirlStyleInfo`)

`GirlStyleInfo` pairs `RelativeId? OutfitId` and `RelativeId? HairstyleId` and exposes `Apply(UiDoll doll, int defaultOutfitIndex, int defaultHairstyleIndex)` to resolve modded IDs to runtime indices and update a doll.

---

## 4. Special Parts (`GirlSpecialPartDataMod`) & Gating

`GirlSpecialPartDataMod` configures `GirlSpecialPartSubDefinition` and its expansion `ExpandedGirlSpecialPartSubDefinition` (accessed via `def.GetExpansion()`):

| Field | Type | Behavior |
| :--- | :--- | :--- |
| `Part` | `IBodySubDataMod<GirlPartSubDefinition>` | Underlying sprite and coordinates |
| `AnimType` | `DollPartSpecialAnimType?` | Animation mode for the special part |
| `SortingPartType` | `GirlPartType?` | Layer slot used for draw ordering (`SPECIAL1`, `SPECIAL2`, `SPECIAL3`, etc.) |
| `IsToggleable` | `bool?` | Whether the player can toggle the part in the Wardrobe |
| `RequiredHairstyles` | `List<RelativeId>` | Hairstyle IDs required for the part to appear; **empty shows for all hairstyles** |
| `RequiredOutfits` | `List<RelativeId>` | Outfit IDs required for the part to appear; **empty shows for all outfits** |

Vanilla special part IDs are defined in `SpecialPartId`: `KyuWingId` (`-1, 0`), `MoxieWingId` (`-1, 1`), `JewnWingId` (`-1, 2`).
