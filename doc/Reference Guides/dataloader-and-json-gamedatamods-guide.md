# DataLoader & JSON GameDataMods Guide

This guide explains how **Hp2BaseMod** JSON `GameData` serialization works and how to use **DataLoader**—either to author standalone JSON mods visually in-game or to load JSON definitions inside a C# BepInEx plugin.

---

## 1. Architecture Split: `Hp2BaseMod` vs. `DataLoader`

| Component | Responsibility |
| :--- | :--- |
| **`Hp2BaseMod.Serialization`** | `DataSerializer`, `DataDocument<T>`, `RelativeIdJsonConverter`, `ISourceIdResolver`, `ModInterfaceSourceIdResolver` |
| **`Hp2BaseMod.JsonData.*`** | JSON-serializable models (`CutsceneJson`, `GirlBodyPartsJson`, `ItemJson`, `LocationJson`, etc.), `ModPathUtility`, `ModAssetCatalog`, and `LoadFromDirectory` / `SaveToFile` helpers |
| **`DataLoader`** | In-game Title Screen editor overlays, `ModMetadataManager` (`metadata.json`), and automatic startup loading of JSON files in `BepInEx/plugins/DataLoader/` and `BepInEx/config/DataLoader/` |

Because all JSON models and serializers live in `Hp2BaseMod`, **mods that load JSON data do not need a dependency on `DataLoader`**—they only depend on `Hp2BaseMod`.

---

## 2. How `RelativeId` Source Mapping Works in JSON

In `Hp2BaseMod`, every modded definition is identified by a `RelativeId(SourceId, LocalId)`, where runtime `SourceId` integers are dynamically assigned per mod GUID (vanilla base game definitions always use `-1` / `"HP2"`).

To keep JSON files portable across any load order, `DataSerializer.Serialize(...)` wraps every payload in a **`DataDocument<T>`**:

```json
{
  "Sources": {
    "0": "OSK.BepInEx.ExtraPairs",
    "1": "OSK.BepInEx.HuniePopUltimate"
  },
  "Data": {
    "Id": "0.1",
    "Name": "ExtraPairs_TiffanyAudreyAttract",
    "InsertStyle": "replace",
    "LoadPriority": 0,
    "Steps": [
      {
        "StepType": "DIALOG_LINE",
        "TargetGirlDefinitionId": "1.3"
      }
    ]
  }
}
```

### Write & Read Lifecycle
1. **On Write (`DataSerializer.Serialize`)**:
   - `RelativeIdJsonConverter` encounters each `RelativeId` (`runtimeSourceId.localId`).
   - Vanilla IDs (`-1`) remain `"-1.<localId>"`.
   - Mod source IDs are looked up via `ISourceIdResolver.GetSourceGuid(runtimeSourceId)` and assigned deterministic assumed indices (`0`, `1`, `2`, ...) recorded in `"Sources"`.
2. **On Read (`DataSerializer.Deserialize<T>` / `DeserializeDocument<T>`)**:
   - `"Sources"` is read first; each `assumedId -> modGuid` entry is resolved to the current session's real runtime source ID via `ISourceIdResolver.GetSourceId(modGuid)`.
   - Every `RelativeId` field inside `"Data"` is automatically remapped back to its real runtime `SourceId` before `ToDataMod()` is constructed.

> **Tip:** Both `"0.1"` compact string syntax and legacy `{"SourceId": 0, "LocalId": 1}` objects are accepted when reading.

---

## 3. Portable Asset & AssetBundle Paths (`AudioClipJson` & `SpriteJson`)

Both audio and sprite references support three modes seamlessly:

1. **Internal base-game asset** (`IsExternal: false`):
   ```json
   { "Path": "bgm_lobby", "IsExternal": false }
   ```
2. **External loose file** (`IsExternal: true`, `.wav`/`.ogg`/`.mp3` or `.png`/`.jpg`):
   ```json
   { "Path": "../assets/voice_01.ogg", "IsExternal": true }
   ```
3. **Unity AssetBundle asset** (`BundlePath` + asset name `Path`):
   ```json
   {
     "Path": "vo_ta_attract_audrey_01",
     "BundlePath": "../extrapairs_assetbundle",
     "IsExternal": true
   }
   ```

All file and bundle paths are stored **relative to the directory of the JSON file** (`ModPathUtility.CurrentJsonDirectory`). Moving an entire mod folder preserves all asset links automatically.

If a C# plugin also loads the same AssetBundle directly (for example, for sprites or UI icons), load it through **`ModAssetCatalog.GetOrLoadBundle(bundlePath)`** or register it via **`ModAssetCatalog.RegisterLoadedBundle(bundlePath, bundle)`** so Unity never attempts to mount the same AssetBundle twice.

---

## 4. Authoring Mods Visually with DataLoader

### Recommended Workflow
1. **Configure Metadata First**:
   - Open **`Editors v` → `Meta Data Editor`** on the Title Screen.
   - Enter your mod's GUID (e.g., `com.yourname.mymod`) as the **Mod Identifier (`ModGuid`)** so newly created/cloned IDs are owned by your mod's `SourceId`.
   - Add any local asset folders and `.assetbundle` files containing your custom sprites/audio and click **Save Metadata**.
2. **Create or Clone Content**:
   - Use **`+ New`** to allocate a fresh `RelativeId(activeSourceId, localId)` or **`Clone`** an existing vanilla/mod entry as a starting template.
   - Note that runtime **`InsertStyle`** (`replace` vs. `append`) and **`LoadPriority`** in the inspector header control how the JSON merges when loaded at startup.
3. **Edit & Test**:
   - **Cutscenes**: Use the Cutscene Editor to place steps, preview doll expressions/lip-sync, and drag word/pause/expression handles directly along the audio timeline.
   - **Characters**: Edit girl metadata, expand `TalkHandler`/`Affection` registrations, tune body part offsets (`Drag Part` or X/Y inputs) at 1:1 or Fit scale, manage outfits/hairstyles/expressions/special parts, and edit favorite/her-question/date-greeting lines using the full cutscene line editor.
   - **Secret Codes**: In the Code Editor, enter plaintext in the uppercase **Hash Generator Utility** and click **`Hash -> Code Hash`** to compute the exact MD5 hash expected by HuniePop 2.
4. **Export & Package**:
   - Clicking **Save JSON** exports to `BepInEx/config/DataLoader/<Type>/`.
   - To bundle into a standalone DataLoader pack or plugin, copy the exported `<Type>/*.json` files (and any relative assets/bundles + `metadata.json` if using external folders) into `BepInEx/plugins/<YourMod>/` or `BepInEx/plugins/DataLoader/<Type>/`.

---

## 5. Loading JSON `GameDataMods` Inside a C# Mod

Any `Hp2BaseMod` plugin can keep runtime logic/scripts in C# while moving cutscenes, items, locations, pairs, etc. to JSON files:

```csharp
private void Awake()
{
    ModInterface.Events.PreDataMods += OnPreDataMods;
}

private void OnPreDataMods()
{
    // Register any C# Item/Ailment/Pair mods...
    RegisterScriptedBaggages();

    // Load all JSON cutscenes shipped in <YourModDir>/Cutscenes/
    var cutscenesDir = Path.Combine(Path.GetDirectoryName(Info.Location), "Cutscenes");
    CutsceneFileManager.LoadFromDirectory(cutscenesDir);
}
```

### Supported `Hp2BaseMod.JsonData` Loaders

Every JSON type exposes `FromDefinition(...)`, `ToDataMod()`, `LoadFromDirectory(dir)`, and `SaveToFile(...)`:

| Type | Namespace & Class | Registers With |
| :--- | :--- | :--- |
| Cutscene | `Hp2BaseMod.JsonData.Cutscenes.CutsceneJson` / `CutsceneFileManager` | `IGameDataMod<CutsceneDefinition>` |
| Girl & Body Parts | `Hp2BaseMod.JsonData.Girls.GirlBodyPartsJson` / `GirlFileManager` | `IGirlDataMod` / `IGirlBodyDataMod` |
| Girl Pair | `Hp2BaseMod.JsonData.GirlPairs.GirlPairJson` | `IGirlPairDataMod` |
| Dialog Trigger | `Hp2BaseMod.JsonData.DialogTriggers.DialogTriggerJson` | `IGameDataMod<DialogTriggerDefinition>` |
| Item / Baggage | `Hp2BaseMod.JsonData.Items.ItemJson` | `IGameDataMod<ItemDefinition>` |
| Location | `Hp2BaseMod.JsonData.Locations.LocationJson` | `IGameDataMod<LocationDefinition>` |
| Photo | `Hp2BaseMod.JsonData.Photos.PhotoJson` | `IGameDataMod<PhotoDefinition>` |
| Fav Question | `Hp2BaseMod.JsonData.Questions.FavQuestionJson` | `IFavQuestionDataMod` |
| Ability | `Hp2BaseMod.JsonData.Abilities.AbilityJson` | `IGameDataMod<AbilityDefinition>` |
| Ailment | `Hp2BaseMod.JsonData.Ailments.AilmentJson` | `IGameDataMod<AilmentDefinition>` |
| Token | `Hp2BaseMod.JsonData.Tokens.TokenJson` | `IGameDataMod<TokenDefinition>` |
| Energy | `Hp2BaseMod.JsonData.Energy.EnergyJson` | `IGameDataMod<EnergyDefinition>` |
| Code | `Hp2BaseMod.JsonData.Codes.CodeJson` | `IGameDataMod<CodeDefinition>` |
| DLC | `Hp2BaseMod.JsonData.Dlcs.DlcJson` | `IGameDataMod<DlcDefinition>` |

---

## 6. Functional (Code-Driven) Types vs. JSON

Some gameplay features require runtime C# behavior that cannot be represented purely as static data:
- **`IFunctionalCutsceneStep`** (`FunctionalCutsceneStep`, `ChangeLocationCutsceneStep`)
- **Scripted Abilities** (`ExpandedAbilityDefinition.ScriptedAbilityFactory`)
- **Scripted Ailments / Baggages** (`ExpandedAilmentDefinition.ScriptedAilmentFactory`)
- **Custom Girl Pair UI** (`ExpandedGirlPairDefinition.UiProvider`)

In **DataLoader**, these are clearly tagged (`[Functional]`, `[Baggage]`, `[Code]`) and unused data-driven fields are hidden. Keep scripted factories in C# plugins while authoring their cutscenes, items, dialog lines, and metadata cleanly in JSON (as demonstrated by **ExtraPairs** in `ExtraPairs/Cutscenes/*.json`).
