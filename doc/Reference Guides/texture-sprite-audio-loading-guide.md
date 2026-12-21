# Texture, Sprite, and Audio Loading Reference

`Hp2BaseMod` separates asset loading into declarative descriptor objects (`ITextureInfo`, `IGameDefinitionInfo<Sprite>`, `IGameDefinitionInfo<AudioClip>`) and an internal asset scraper (`AssetProvider`). Data mods register internal asset names during `RequestInternals(AssetProvider)` and resolve textures, sprites, and audio clips during `SetData(...)`.

---

## 1. `AssetProvider` & Internal Asset Scraping

`ModInterface.Assets` holds the shared `AssetProvider` instance. Base-game assets are not loaded into memory until `GameDataModder` triggers scraping, so mods must declare internal asset needs before `SetData` runs.

| Member / Pattern | Purpose | When Called |
| :--- | :--- | :--- |
| `assetProvider.RequestInternal(typeof(T), name)` | Queues a base-game asset by type and Unity asset name for scraping | `RequestInternals(AssetProvider)` |
| `assetProvider.GetInternal<T>(name)` | Retrieves a previously scraped internal asset | `SetData(...)` |
| `assetProvider.NameAndAddAsset(ref target, unityObj)` | Records an object's `name` and registers it in the provider | Wrapping vanilla definitions |
| `assetProvider.EmptySprite` | Built-in `0x0` transparent `Sprite` placeholder | Any time a blank sprite is needed |

---

## 2. Texture Descriptors (`ITextureInfo`)

Every texture descriptor implements `ITextureInfo`, exposing `Texture2D GetTexture()`. Descriptors compose via the decorator pattern so external PNGs or internal sprites can be transformed and cached on disk.

| Class | Constructor Signature | Behavior |
| :--- | :--- | :--- |
| `TextureInfoExternal` | `(string filePath, bool readOnly, FilterMode filter = FilterMode.Bilinear, IEnumerable<ITextureRenderStep> renderSteps = null)` | Loads an image file from disk, applies optional `renderSteps`, and marks non-readable if `readOnly` is `true` |
| `TextureInfoRaw` | `(int width, int height, byte[] data, TextureFormat format, FilterMode filterMode, TextureWrapMode wrapMode, IEnumerable<ITextureRenderStep> renderSteps = null)` | Builds a `Texture2D` from raw byte arrays |
| `TextureInfoSprite` | `(IGameDefinitionInfo<Sprite> spriteData, bool readOnly, bool forceTight = false, bool renderSprite = false, IEnumerable<ITextureRenderStep> renderSteps = null)` | Extracts a `Texture2D` from an internal or external `Sprite` |
| `TextureInfoComposite` | `(Vector2Int size, bool readOnly, IEnumerable<(ITextureInfo texture, Vector2Int offset)> textures)` | Composites multiple `ITextureInfo` layers onto a single canvas at pixel offsets |
| `TextureInfoRender` | `(ITextureInfo decorated, bool readOnly, IEnumerable<ITextureRenderStep> renderSteps)` | Duplicates the decorated texture and runs `renderSteps` in sequence |
| `TextureInfoCache` | `(string path, ITextureInfo decorated, bool readOnly = true)` | Caches the decorated texture to disk at `path` so expensive render steps only run once |

---

## 3. Texture Render Steps (`ITextureRenderStep`)

Render steps mutate a `ref Texture2D target` inside `TextureInfoExternal`, `TextureInfoRaw`, `TextureInfoSprite`, or `TextureInfoRender`.

| Render Step | Constructors | Effect |
| :--- | :--- | :--- |
| `TextureRsPad` | `(int allSides)`, `(int allSides, Color color)`, `(int horizontal, int vertical)`, `(int left, int right, int top, int bottom, Color color)` | Expands canvas edges with transparent (`Color.clear`) or solid padding |
| `TextureRsScale` | `(float scale)`, `(Vector2 scale)` | Scales the texture; steps down in `0.5x` increments via `RenderTexture` to avoid downscale artifacts |
| `TextureRsTransform` | `(bool flipX, bool flipY, bool transpose)` | Mirrors horizontally/vertically or transposes X/Y axes |
| `TextureRsCellphoneOutline` | `(float blueRad = 3f, float blackRad = 5f, float outlineAlpha = 0.64f)` | Draws the game's blue/dark-blue cellphone icon outline; requires sufficient transparent padding (`TextureRsPad`) first |

---

## 4. Sprite Descriptors & UI Helpers

Sprite descriptors implement `IGameDefinitionInfo<Sprite>`.

| Class | Constructor / Usage | Purpose |
| :--- | :--- | :--- |
| `SpriteInfoInternal` | `(string spriteName)` or `(Sprite def, AssetProvider assetProvider)` | Scrapes and returns a vanilla `Sprite` by name |
| `SpriteInfoSprite` | `(Sprite sprite)` | Wraps an already-instantiated `Sprite` |
| `SpriteInfoTexture` | `(ITextureInfo texture, ...)` | Converts any `ITextureInfo` into a `Sprite` via `GetSprite()` |

### `TextureUtility` Presets

`TextureUtility` provides factory methods that combine `TextureInfoRender` and `TextureInfoCache` into a ready-to-use `SpriteInfoTexture`:

* `TextureUtility.CreateCachedSpriteInfo(ITextureInfo source, string cachePath, bool readOnly = true, params ITextureRenderStep[] steps)` — Generic render + disk cache pipeline.
* `TextureUtility.CreateCellphoneHeadSpriteInfo(ITextureInfo source, ...)` — Scales, pads, and applies `TextureRsCellphoneOutline` for cellphone head icons.
* `TextureUtility.CreateCellphoneMiniHeadSpriteInfo(ITextureInfo source, ...)` — Builds mini head icons for finder/relationship slots.
* `TextureUtility.CreateCellphonePortraitSpriteInfo(ITextureInfo source, ...)` — Formats girl profile portraits.
* `TextureUtility.CreatePhotoThumbnailSteps(...)` — Returns the standard render-step array for album photo thumbnails.

### `SpriteUtility` for Modded `UnityEngine.UI.Image`

* `SpriteUtility.ConfigureModdedImage(Image image, bool? preserveAspect = null, bool useSpriteMesh = true)` — Enables `useSpriteMesh` and optionally sets `preserveAspect` (also controlled globally via `ModInterface.State.UseSpriteMeshForModdedImages`).
* `SpriteUtility.ResizeRectToSpriteAspect(Image image)` — Adjusts `RectTransform` width to match the assigned sprite's aspect ratio while preserving height.

---

## 5. Audio Loading (`AudioClipInfo`, `AudioKlipInfo`, `AudioUtility`)

| Class / Helper | Fields / Purpose | Notes |
| :--- | :--- | :--- |
| `AudioClipInfo` | `string Path`, `bool IsExternal` | When `IsExternal == false`, scrapes an internal `AudioClip` by name via `AssetProvider`. When `IsExternal == true`, loads from `Path` using `UnityWebRequestMultimedia.GetAudioClip("file://" + Path.GetFullPath(Path), audioType)` |
| `AudioClipInfoRaw` | `float[] Data`, `int Samples`, `int Channels`, `int SampleRate` | Creates a runtime `AudioClip` via `AudioClip.Create` and `SetData` without disk I/O |
| `AudioKlipInfo` | `IGameDefinitionInfo<AudioClip> AudioClipInfo` | Wraps `AudioKlip` (which pairs an `AudioClip` with volume/pitch metadata in `AudioGroup`) |
| `AudioUtility` | Static loader helpers | Handles file-extension-to-`AudioType` mapping and `UnityWebRequestMultimedia` loading for external audio files |

```csharp
// Example: Cached external sprite with cellphone outline
var rawTex = new TextureInfoExternal(Path.Combine(assetDir, "head.png"), readOnly: false);
var headSprite = TextureUtility.CreateCachedSpriteInfo(
    rawTex,
    Path.Combine(cacheDir, "head_outlined.png"),
    readOnly: true,
    new TextureRsPad(6),
    new TextureRsCellphoneOutline()
);

// Example: External audio clip
var voiceClip = new AudioClipInfo
{
    Path = Path.Combine(assetDir, "greeting.ogg"),
    IsExternal = true
};
```
