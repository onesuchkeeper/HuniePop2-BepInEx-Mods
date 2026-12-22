# 01 - Getting Started and Plugin Base

This guide covers setting up a modding project for **HuniePop 2: Double Date** using `Hp2BaseMod`, creating your main plugin class with `Hp2BaseModPlugin`, and interacting with core framework services through `ModInterface`.

---

## Prerequisites & Project Setup

### Target Framework & Assembly References
To build a mod compatible with `Hp2BaseMod` and HuniePop 2, set up your C# project with the following parameters:

* **Target Framework**: `.NET Standard 2.0` (`netstandard2.0`)
* **Core Dependencies**:
  * `BepInEx` (v5.x) — Package: `BepInEx.Core` / Assembly: `BepInEx.dll`
  * `BepInEx.PluginInfoProps` (v2.x) — Generates `MyPluginInfo` constants from your `.csproj` metadata
  * `Harmony` — Assembly: `0Harmony.dll` (included with `BepInEx.Core`; only needed directly if writing custom Harmony patches)
  * `UnityEngine` modules (`UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.UI.dll`, etc.)
  * `OSK.BepInEx.Hp2BaseMod.dll` — The base mod framework library
  * `Hp2BaseMod.Analyzer` — Roslyn source generator and analyzer (`OutputItemType="Analyzer"`)
  * `Assembly-CSharp.dll` — Game assembly

### Sample `.csproj` Template
Mod projects in the suite use `netstandard2.0`, `<LangVersion>latest</LangVersion>`, BepInEx NuGet feeds for `BepInEx.Core` / `BepInEx.PluginInfoProps`, local `lib/` references for game assemblies, and a `PostBuild` target to copy the compiled DLL into `BepInEx\plugins\$(Product)`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
    <TargetFramework>netstandard2.0</TargetFramework>
    <AssemblyName>Me.BepInEx.MyMod</AssemblyName>
    <Product>MyMod</Product>
    <Version>1.0.0</Version>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <LangVersion>latest</LangVersion>
    <RestoreAdditionalProjectSources>
      https://api.nuget.org/v3/index.json;
      https://nuget.bepinex.dev/v3/index.json;
      https://nuget.samboy.dev/v3/index.json
    </RestoreAdditionalProjectSources>
    <RootNamespace>MyCustomHp2Mod</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="BepInEx.Analyzers" Version="1.*" PrivateAssets="all" />
    <PackageReference Include="BepInEx.Core" Version="5.*" />
    <PackageReference Include="BepInEx.PluginInfoProps" Version="2.*" />
    <PackageReference Include="Hp2BaseMod.Analyzer" Version="1.0.0" PrivateAssets="all" />
  </ItemGroup>

  <ItemGroup>
    <Reference Include="OSK.BepInEx.Hp2BaseMod">
      <HintPath>..\lib\OSK.BepInEx.Hp2BaseMod.dll</HintPath>
    </Reference>
    <Reference Include="Assembly_CSharp">
      <HintPath>..\lib\Assembly-CSharp.dll</HintPath>
    </Reference>
    <Reference Include="UnityEngine">
      <HintPath>..\lib\UnityEngine.dll</HintPath>
    </Reference>
    <Reference Include="UnityEngine.CoreModule">
      <HintPath>..\lib\UnityEngine.CoreModule.dll</HintPath>
    </Reference>
    <Reference Include="UnityEngine.UI">
      <HintPath>..\lib\UnityEngine.UI.dll</HintPath>
    </Reference>
  </ItemGroup>

  <Target Name="PostBuild" AfterTargets="PostBuildEvent">
    <Exec Command="Copy &quot;$(OutDir)$(AssemblyName).dll&quot; &quot;C:\Program Files (x86)\Steam\steamapps\common\HuniePop 2 - Double Date\BepInEx\plugins\$(Product)&quot;" />
  </Target>

</Project>
```

### BepInEx Plugin Attributes
Every mod must declare its BepInEx metadata and state its dependency on `Hp2BaseMod`:

```csharp
using BepInEx;
using Hp2BaseMod;

[BepInPlugin("Me.BepInEx.MyMod", "My Mod", "1.0.0")]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
public partial class Plugin : Hp2BaseModPlugin
{
    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }
    // ...
}
```

> **Note**: Your plugin class **must** be declared as `partial` to support automatic source generation for `[InteropMethod]` and `[UiHandler]` registration.

---

## The `Hp2BaseModPlugin` Base Class

Inheriting from `Hp2BaseModPlugin` (instead of raw `BaseUnityPlugin`) gives your mod automatic integration with `Hp2BaseMod`'s ID tracking, UI handler registration, and intermod communication systems.

### 1. Automatic `ModId` Assignment
When your plugin constructor calls `base(pluginGuid)`, `Hp2BaseModPlugin` automatically resolves or registers a unique integer `ModId` via `ModInterface.GetSourceId(pluginGuid)`.
* This `ModId` is stored in the `ModId` property:
  ```csharp
  public int ModId { get; private set; }
  ```
* All custom game definitions created by your mod should use this integer as their `SourceId` when constructing `RelativeId` instances.

### 2. Overriding `Awake()`
If your plugin overrides Unity's `Awake()` method, you **must call `base.Awake()`**. Calling `base.Awake()` ensures that `Hp2BaseModPlugin` executes its internal setup, including interop method registration (`RegisterInteropMethods()`) and UI handler registration (`RegisterUiHandlers()`).

```csharp
protected override void Awake()
{
    base.Awake(); // REQUIRED: Registers interop methods, UI handlers & initializes plugin services
    
    ModInterface.Log.Message($"{MyPluginInfo.PLUGIN_NAME} awake!");
}
```

### 3. Configuration (`Config.Bind`)
BepInEx automatically creates a per-plugin `.cfg` file in `BepInEx/config/` keyed by your plugin GUID. Use `Config.Bind` inside `Awake()` with `Hp2BaseModPlugin.CONFIG_GENERAL` (`"general"`) to expose user-editable options:

```csharp
private ConfigEntry<bool> _enableFeature;

protected override void Awake()
{
    base.Awake();

    _enableFeature = Config.Bind(
        Hp2BaseModPlugin.CONFIG_GENERAL,
        "EnableFeature",
        true,
        "Enables the custom feature."
    );
}
```

### 4. Intermod Communication with `[InteropMethod]`
Methods with the `[InteropMethod]` attribute are automatically registered as interop endpoints on `base.Awake()`. Other mods can query and invoke these methods without needing hard compile-time assembly references.

```csharp
[InteropMethod]
public void CustomModAction(string message)
{
    ModInterface.Log.Message($"Received interop call: {message}");
}
```

To invoke interop methods provided by another mod (add `[BepInDependency("other.mod.guid", BepInDependency.DependencyFlags.SoftDependency)]` to your plugin class so the target mod's `Awake()` registers its methods first):
```csharp
if (ModInterface.TryGetInterModValue("other.mod.guid", "CustomModAction", out Action<string> action))
{
    action("Hello from my mod!");
}
```

---

## Core Services via `ModInterface`

The `ModInterface` static facade provides centralized access to framework features:

| Facade Property | Type | Description |
| :--- | :--- | :--- |
| `ModInterface.Log` | `ModLog` | Central logging utility for outputting info, warnings, errors, and indented log blocks. |
| `ModInterface.Events` | `ModEvents` | Event hub for subscribing to game lifecycle, travel, puzzle, and store events. |
| `ModInterface.DataMod` | `DataModRegistry` | Registry for registering custom game definitions (`Girls`, `Items`, `Locations`, etc.). |
| `ModInterface.GameData` | `GameDefinitionProvider` | Lookup provider for runtime definitions. *Only access after `PostDataMods` triggers!* |
| `ModInterface.Data` | `ModData` | Metadata and ID translation between `RelativeId` and runtime integer IDs. |
| `ModInterface.State` | `ModState` | Global tweakable options (e.g., `CellphoneOnLeft`, `FavQuestionOptionCount`). |
| `ModInterface.Ui` | `UiHandlerRegistry` | Priority-claimed UI session handler pools for modifying vanilla UI components. |
| `ModInterface.Assets` | `AssetProvider` | Holding space for requesting internal game assets and loading external assets. |
| `ModInterface.GameState` | `GameStateManager` | Manages the active `IGameState` and state transitions. |
| `ModInterface.Save` | `ModSaveData` | Isolated mod save data container. |
| `ModInterface.Commands` | `IReadOnlyDictionary<string, ICommand>` | Registry for custom developer terminal commands. |
| `ModInterface.Credits` | `IReadOnlyList<ModCreditEntry>` | Credits registered by mods for display in the Credits cellphone app. |
| `ModInterface.TitleLogos` | `IReadOnlyList<Sprite>` | Custom title logo sprites registered by mods. |

### Logging with `ModLog`
Use `ModInterface.Log` rather than standard `Console.WriteLine` or Unity's `Debug.Log`. `ModLog` supports structured indentation blocks, making initialization logs clean and readable:

```csharp
using (ModInterface.Log.MakeIndent("Initializing Subsystem"))
{
    ModInterface.Log.Message("Loading assets...");
    ModInterface.Log.Warning("Asset cache empty, using fallback.");
}
```

You may also choose to use your mods own logging system, just keep in mind it may not align with the indent of the rest of the logging.

When testing your mod in-game, check `BepInEx/LogOutput.log` to inspect `ModInterface.Log` output, initialization order, and any runtime exceptions.

---

## Quickstart Example

Here is a minimal starting plugin demonstrating project structure, event subscription, and logging:

```csharp
using BepInEx;
using Hp2BaseMod;
using System;

namespace MyCustomHp2Mod
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
    public partial class Plugin : Hp2BaseModPlugin
    {
        public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

        protected override void Awake()
        {
            base.Awake(); // Essential for Hp2BaseModPlugin setup

            using (ModInterface.Log.MakeIndent($"[{MyPluginInfo.PLUGIN_NAME}] Initializing"))
            {
                ModInterface.Log.Message($"Assigned Source ID: {ModId}");

                // Subscribe to lifecycle events
                ModInterface.Events.LocationManagerReady += OnLocationManagerReady;
            }
        }

        private void OnLocationManagerReady(LocationManager locationManager)
        {
            locationManager.GetExpansion().PreLocationArrive += OnPreLocationArrive;
        }

        private void OnPreLocationArrive(LocationArriveArgs args)
        {
            ModInterface.Log.Message($"Arriving at location: {args.locationDef?.locationName ?? "null"}");
        }

        [InteropMethod]
        public void PingMod(string sender)
        {
            ModInterface.Log.Message($"Ping received from {sender}");
        }
    }
}
```
