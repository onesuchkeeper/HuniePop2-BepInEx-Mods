# ModState Toggles & Inter-Mod APIs Reference

`Hp2BaseMod` centralizes global gameplay/UI toggles on `ModInterface.State` (`ModState`) and provides a type-safe inter-mod communication layer via `[InteropMethod]`, `RegisterInterModValue`, and `TryGetInterModValue`.

---

## 1. `ModState` Toggles (`ModInterface.State`)

`ModInterface.State` exposes five public fields that alter base-game behavior without requiring custom Harmony patches. Set them during plugin initialization (`Awake`) or dynamically in event handlers.

| Field | Type | Default | Effect |
| :--- | :--- | :--- | :--- |
| `FavQuestionOptionCount` | `int` | `3` | Number of favorite-question options displayed when talking with a girl |
| `CellphoneOnLeft` | `bool` | `false` | Positions the cellphone UI on the left side of the screen (matching Hub layout) |
| `RewardSpeedMult` | `float` | `1f` | Multiplier for post-date fruit reward animation speed |
| `UseSpriteMeshForModdedImages` | `bool` | `false` | When `true`, `Hp2BaseMod` UI patches set `useSpriteMesh = true` on modded sprite `UnityEngine.UI.Image` components |
| `InventorySlotCount` | `int` | `PlayerFile.INVENTORY_SLOT_COUNT` (`35`) | Total number of player inventory slots |

```csharp
// Example: Enabling sprite-mesh rendering for modded images and moving the cellphone left
ModInterface.State.UseSpriteMeshForModdedImages = true;
ModInterface.State.CellphoneOnLeft = true;
```

---

## 2. Publishing Inter-Mod APIs (`[InteropMethod]`)

Mods expose callable APIs to other plugins by marking methods with `[InteropMethod]` inside a `partial` class that inherits from `Hp2BaseModPlugin`.

### Requirements & Lifecycle

1. Inherit from `Hp2BaseModPlugin` and pass your plugin GUID to `base(MyPluginInfo.PLUGIN_GUID)` so `ModId` is assigned via `ModInterface.GetSourceId(pluginGuid)`.
2. Declare your plugin class `partial` (required by `Hp2BaseMod.Analyzer` — missing `partial` triggers `HP005`, and placing `[InteropMethod]` outside an `Hp2BaseModPlugin` triggers `HP004`).
3. Call `base.Awake()` if you override `Awake()`. On first `Awake()`, `Hp2BaseModPlugin` runs the source-generated `RegisterInteropMethods()`, which calls `ModInterface.RegisterInterModValue(ModId, methodName, delegate)` for each `[InteropMethod]`.

```csharp
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod")]
public partial class MyPlugin : Hp2BaseModPlugin
{
    public MyPlugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    [InteropMethod]
    public void AddGirlDatePhotos(RelativeId girlId, IEnumerable<RelativeId> photoIds)
    {
        // Exposed under key "AddGirlDatePhotos" for this plugin's ModId
    }
}
```

### Manual Registration

For non-method values (or outside `Hp2BaseModPlugin`), register directly:

```csharp
ModInterface.RegisterInterModValue(ModId, "MyConfigFlag", true);
```

---

## 3. Consuming Inter-Mod APIs (`TryGetInterModValue`)

Dependent mods look up another mod's registered delegate or value using `ModInterface.TryGetInterModValue<T>(...)`:

| Overload | Signature | Notes |
| :--- | :--- | :--- |
| **By GUID** | `bool TryGetInterModValue<T>(string modGuid, string name, out T value)` | Resolves `modGuid` via `GetSourceId(modGuid)` internally |
| **By Mod ID** | `bool TryGetInterModValue<T>(int modId, string name, out T value)` | Direct lookup when `modId` is already cached |

### Load-Order Best Practice

Add a soft (or hard) BepInEx dependency on the target plugin GUID so its `Awake()` runs and registers its interop values before your mod queries them:

```csharp
[BepInDependency("OSK.BepInEx.SingleDate", BepInDependency.DependencyFlags.SoftDependency)]
```

Then query safely with the exact delegate signature:

```csharp
if (ModInterface.TryGetInterModValue(
        "OSK.BepInEx.SingleDate",
        "AddGirlDatePhotos",
        out Action<RelativeId, IEnumerable<RelativeId>> addPhotos))
{
    addPhotos(girlId, photoIds);
}
```
