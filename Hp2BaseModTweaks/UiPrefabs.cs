using System.IO;
using Hp2BaseMod;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseModTweaks;

public static class UiPrefabs
{
    private static readonly Vector2 COMPACT_GRID_NINE_SLICE_PADDING = new Vector2(94f, 94f);

    public static Sprite CreditsBG => _creditsBG;
    private static Sprite _creditsBG;

    public static Sprite PairBG => _pairBG;
    private static Sprite _pairBG;

    public static Sprite CensoredThumb => _censoredThumb;
    private static Sprite _censoredThumb;

    public static Sprite CensoredBig => _censoredBig;
    private static Sprite _censoredBig;

    public static Sprite WardrobeBodiesPanel => _wardrobeBodiesPanel;
    private static Sprite _wardrobeBodiesPanel;

    public static Sprite ProfileBG => _profileBG;
    private static Sprite _profileBG;

    public static Sprite ProfileFavoritesBG => _profileFavoritesBG;
    private static Sprite _profileFavoritesBG;

    public static Sprite CreditsLogo => _creditsLogo;
    private static Sprite _creditsLogo;

    public static Sprite CreditsOneSuchKeeper => _creditsOneSuchKeeper;
    private static Sprite _creditsOneSuchKeeper;

    public static Sprite CreditsOneSuchKeeperOver => _creditsOneSuchKeeperOver;
    private static Sprite _creditsOneSuchKeeperOver;

    public static Sprite ModLogo => _modLogo;
    private static Sprite _modLogo;

    public static Sprite KyuEyesGlowNeutral => _kyuEyesGlowNeutral;
    private static Sprite _kyuEyesGlowNeutral;

    public static Sprite KyuEyesGlowAnnoyed => _kyuEyesGlowAnnoyed;
    private static Sprite _kyuEyesGlowAnnoyed;

    public static Sprite KyuEyesGlowHorny => _kyuEyesGlowHorny;
    private static Sprite _kyuEyesGlowHorny;

    public static Material BgBlur => _bgBlur;
    private static Material _bgBlur;

    public static ScalableSpriteOverride PuzzleGridBackground => _puzzleGridBackground;
    private static ScalableSpriteOverride _puzzleGridBackground;

    public static ScalableSpriteOverride PuzzleGridBackgroundTileMask => _puzzleGridBackgroundTileMask;
    private static ScalableSpriteOverride _puzzleGridBackgroundTileMask;

    public static ScalableSpriteOverride PuzzleGridBackgroundTiles => _puzzleGridBackgroundTiles;
    private static ScalableSpriteOverride _puzzleGridBackgroundTiles;

    public static ScalableSpriteOverride PuzzleGridForeground => _puzzleGridForeground;
    private static ScalableSpriteOverride _puzzleGridForeground;

    public static ScalableSpriteOverride PuzzleGridForegroundStripesMask => _puzzleGridForegroundStripesMask;
    private static ScalableSpriteOverride _puzzleGridForegroundStripesMask;

    public static ScalableSpriteOverride PuzzleGridForegroundStripes => _puzzleGridForegroundStripes;
    private static ScalableSpriteOverride _puzzleGridForegroundStripes;

    public static ScalableSpriteOverride PuzzleGuideHor => _puzzleGuideHor;
    private static ScalableSpriteOverride _puzzleGuideHor;

    public static ScalableSpriteOverride PuzzleGuideVer => _puzzleGuideVer;
    private static ScalableSpriteOverride _puzzleGuideVer;

    public static ScalableSpriteOverride PuzzleGridBlurMask => _puzzleGridBlurMask;
    private static ScalableSpriteOverride _puzzleGridBlurMask;

    public static ScalableSpriteOverride PuzzleGridMask => _puzzleGridMask;
    private static ScalableSpriteOverride _puzzleGridMask;

    public static ScalableSpriteOverride PuzzleGridCells => _puzzleGridCells;
    private static ScalableSpriteOverride _puzzleGridCells;

    internal static void Init()
    {
        var bundlePath = Path.Combine(Plugin.ROOT_DIR, "hp2basemodtweaks_assetbundle");
        if (!File.Exists(bundlePath))
        {
            ModInterface.Log.Warning($"Hp2BaseModTweaks asset bundle not found at {bundlePath}");
            return;
        }

        ModInterface.Log.Message("Hp2BaseModTweaks: Loading AssetBundle...");
        AssetBundle bundle;
        using (var bundleFile = File.OpenRead(bundlePath))
        {
            bundle = AssetBundle.LoadFromStream(bundleFile);
        }

        if (bundle == null)
        {
            ModInterface.Log.Warning("Failed to load Hp2BaseModTweaks asset bundle");
            return;
        }

        _bgBlur = bundle.LoadAsset<Material>("BgBlur");

        _creditsBG = LoadBundleSprite(bundle, "ui_app_credits_modded_background");
        _pairBG = LoadBundleSprite(bundle, "ui_app_pair_background");
        _censoredThumb = LoadBundleSprite(bundle, "ui_photo_album_slot_censored");
        _censoredBig = LoadBundleSprite(bundle, "cg_censored");
        _wardrobeBodiesPanel = LoadBundleSprite(bundle, "ui_phone_wardrobe_body_panel");
        _profileBG = LoadBundleSprite(bundle, "ui_app_profile_modded_background");
        _profileFavoritesBG = LoadBundleSprite(bundle, "ui_app_profile_favorites_background");

        _creditsLogo = LoadBundleSprite(bundle, "CreditsLogo");
        _creditsOneSuchKeeper = LoadBundleSprite(bundle, "onesuchKeeper_credits_art");
        _creditsOneSuchKeeperOver = LoadBundleSprite(bundle, "onesuchKeeper_credits_art_over");
        _modLogo = LoadBundleSprite(bundle, "logo");

        _kyuEyesGlowNeutral = LoadBundleSprite(bundle, "kyu_eyesglow_neutral");
        _kyuEyesGlowAnnoyed = LoadBundleSprite(bundle, "kyu_eyesglow_annoyed");
        _kyuEyesGlowHorny = LoadBundleSprite(bundle, "kyu_eyesglow_horny");

        _puzzleGridBlurMask = LoadBundleOverride(bundle, Image.Type.Sliced, scaleWithTokens: false, COMPACT_GRID_NINE_SLICE_PADDING, "ui_puzzle_grid_blur_mask", "ui_puzzle_grid_mask");
        _puzzleGridMask = _puzzleGridBlurMask;
        _puzzleGridBackground = LoadBundleOverride(bundle, Image.Type.Sliced, scaleWithTokens: false, COMPACT_GRID_NINE_SLICE_PADDING, "ui_puzzle_grid_background");
        _puzzleGridBackgroundTileMask = LoadBundleOverride(bundle, Image.Type.Sliced, scaleWithTokens: false, COMPACT_GRID_NINE_SLICE_PADDING, "ui_puzzle_grid_background_tile_mask");
        _puzzleGridBackgroundTiles = LoadBundleOverride(bundle, Image.Type.Tiled, scaleWithTokens: true, defaultCompactPadding: null, "ui_puzzle_grid_background_tiles");
        _puzzleGridForeground = LoadBundleOverride(bundle, Image.Type.Sliced, scaleWithTokens: false, COMPACT_GRID_NINE_SLICE_PADDING, "ui_puzzle_grid_foreground");
        _puzzleGridForegroundStripesMask = LoadBundleOverride(bundle, Image.Type.Sliced, scaleWithTokens: false, COMPACT_GRID_NINE_SLICE_PADDING, "ui_puzzle_grid_foreground_stripes_mask");
        _puzzleGridForegroundStripes = LoadBundleOverride(bundle, Image.Type.Tiled, scaleWithTokens: false, defaultCompactPadding: null, "ui_puzzle_grid_foreground_stripes");
        _puzzleGuideHor = LoadBundleOverride(bundle, imageType: null, scaleWithTokens: true, defaultCompactPadding: null, "ui_puzzle_guide_hor");
        _puzzleGuideVer = LoadBundleOverride(bundle, imageType: null, scaleWithTokens: true, defaultCompactPadding: null, "ui_puzzle_guid_ver", "ui_puzzle_guide_ver");
        _puzzleGridCells = LoadBundleOverride(bundle, Image.Type.Tiled, scaleWithTokens: true, defaultCompactPadding: null, "ui_puzzle_grid_cells");

        ModInterface.Log.Message("Hp2BaseModTweaks: Checking puzzle grid checkerboard visuals...");
        EnsureCrispBackgroundVisuals();
        ModInterface.Log.Message("Hp2BaseModTweaks: UI AssetBundle initialization complete.");
    }

    private static void EnsureCrispBackgroundVisuals()
    {
        if (_puzzleGridBackground?.Sprite == null || _puzzleGridBackgroundTiles?.Sprite == null)
        {
            return;
        }

        var origTilesSprite = _puzzleGridBackgroundTiles.Sprite;
        var origBgSprite = _puzzleGridBackground.Sprite;
        if (origTilesSprite.texture == null || origBgSprite.texture == null)
        {
            return;
        }

        var tilesPixels = ReadTexturePixels(origTilesSprite.texture);
        var bgPixels = ReadTexturePixels(origBgSprite.texture);
        if (tilesPixels == null || bgPixels == null)
        {
            return;
        }

        var tilesW = origTilesSprite.texture.width;
        var tilesH = origTilesSprite.texture.height;
        var lightSample = tilesPixels[(3 * tilesH / 4) * tilesW + (tilesW / 4)];

        var bgW = origBgSprite.texture.width;
        var bgH = origBgSprite.texture.height;
        var bgCenterSample = bgPixels[(bgH / 2) * bgW + (bgW / 2)];

        // Upgrade legacy double-blended assets (transparent light tiles over semi-opaque white interior)
        // without overriding future AssetBundles that already ship single-pass light+dark tiles.
        if (lightSample.a >= 12 || bgCenterSample.a <= 12)
        {
            return;
        }

        _puzzleGridBackground = new ScalableSpriteOverride
        {
            Sprite = BuildRimShadowBackgroundSprite(origBgSprite, bgPixels, bgW, bgH),
            ImageType = _puzzleGridBackground.ImageType,
            ScaleWithTokens = _puzzleGridBackground.ScaleWithTokens,
            Padding = _puzzleGridBackground.Padding,
            UseSpriteMesh = _puzzleGridBackground.UseSpriteMesh
        };

        _puzzleGridBackgroundTiles = new ScalableSpriteOverride
        {
            Sprite = BuildCrispCheckerboardTilesSprite(origTilesSprite),
            ImageType = _puzzleGridBackgroundTiles.ImageType,
            ScaleWithTokens = _puzzleGridBackgroundTiles.ScaleWithTokens,
            Padding = _puzzleGridBackgroundTiles.Padding,
            UseSpriteMesh = _puzzleGridBackgroundTiles.UseSpriteMesh
        };

        ModInterface.Log.Message("Hp2BaseModTweaks: Applied crisp single-pass checkerboard and rim shadow fix to PuzzleGrid background sprites.");
    }

    private static Color32[] ReadTexturePixels(Texture2D source)
    {
        if (source == null || source.width <= 0 || source.height <= 0)
        {
            return null;
        }

        var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prevActive = RenderTexture.active;
        try
        {
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var readable = new Texture2D(source.width, source.height, TextureFormat.ARGB32, false);
            readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            readable.Apply(false, false);
            var pixels = readable.GetPixels32();
            UnityEngine.Object.Destroy(readable);
            return pixels;
        }
        finally
        {
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    private static Sprite BuildRimShadowBackgroundSprite(Sprite origSprite, Color32[] origPixels, int width, int height)
    {
        const int shadowRadius = 24;
        var outPixels = new Color32[width * height];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var srcAlpha = origPixels[y * width + x].a;
                if (srcAlpha == 0)
                {
                    continue;
                }

                var minDistSq = shadowRadius * shadowRadius + 1;
                var yMin = Mathf.Max(0, y - shadowRadius);
                var yMax = Mathf.Min(height - 1, y + shadowRadius);
                var xMin = Mathf.Max(0, x - shadowRadius);
                var xMax = Mathf.Min(width - 1, x + shadowRadius);

                for (var ny = yMin; ny <= yMax; ny++)
                {
                    var dy = ny - y;
                    var dySq = dy * dy;
                    if (dySq >= minDistSq) continue;

                    for (var nx = xMin; nx <= xMax; nx++)
                    {
                        if (origPixels[ny * width + nx].a > 0) continue;

                        var dx = nx - x;
                        var distSq = dx * dx + dySq;
                        if (distSq < minDistSq)
                        {
                            minDistSq = distSq;
                        }
                    }
                }

                if (minDistSq > shadowRadius * shadowRadius)
                {
                    continue;
                }

                var dist = Mathf.Max(0f, Mathf.Sqrt(minDistSq) - 1f);
                var t = Mathf.Clamp01(dist / shadowRadius);
                var edgeAntialias = Mathf.Clamp01(srcAlpha / 51f);
                var alpha = Mathf.RoundToInt(69f * Mathf.Pow(1f - t, 2.2f) * edgeAntialias);
                if (alpha > 0)
                {
                    outPixels[y * width + x] = new Color32(0, 0, 0, (byte)alpha);
                }
            }
        }

        var tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
        tex.name = "ui_puzzle_grid_background_runtime";
        tex.wrapMode = origSprite.texture.wrapMode;
        tex.filterMode = origSprite.texture.filterMode;
        tex.SetPixels32(outPixels);
        tex.Apply(false, true);

        var ppu = origSprite.pixelsPerUnit > 0f ? origSprite.pixelsPerUnit : 100f;
        return Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, origSprite.border);
    }

    private static Sprite BuildCrispCheckerboardTilesSprite(Sprite origSprite)
    {
        var width = origSprite.texture.width > 0 ? origSprite.texture.width : 180;
        var height = origSprite.texture.height > 0 ? origSprite.texture.height : 180;
        var halfW = width * 0.5f;
        var halfH = height * 0.5f;
        var pixels = new Color32[width * height];

        for (var y = 0; y < height; y++)
        {
            var topHalf = y >= halfH;
            var localY = topHalf ? y - halfH : y;
            var distY = Mathf.Min(localY + 0.5f, halfH - localY - 0.5f);

            for (var x = 0; x < width; x++)
            {
                var leftHalf = x < halfW;
                var localX = leftHalf ? x : x - halfW;
                var distX = Mathf.Min(localX + 0.5f, halfW - localX - 0.5f);

                var edgeDist = Mathf.Max(0f, Mathf.Min(distX, distY));
                var t = Mathf.Clamp01(edgeDist / 26f);
                var curve = 1f - (1f - t) * (1f - t);

                // Top-left and bottom-right cells are light; top-right and bottom-left cells are dark.
                var isLight = leftHalf == topHalf;
                var lum = isLight
                    ? Mathf.RoundToInt(197f + curve * (255f - 197f))
                    : Mathf.RoundToInt(77f + curve * (102f - 77f));
                var b = (byte)Mathf.Clamp(lum, 0, 255);
                pixels[y * width + x] = new Color32(b, b, b, 51);
            }
        }

        var tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
        tex.name = "ui_puzzle_grid_background_tiles_runtime";
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = origSprite.texture.filterMode;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        var ppu = origSprite.pixelsPerUnit > 0f ? origSprite.pixelsPerUnit : 100f;
        return Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
    }

    private static Sprite LoadBundleSprite(AssetBundle bundle, string name)
    {
        var sprite = bundle.LoadAsset<Sprite>(name);
        if (sprite == null)
        {
            ModInterface.Log.Warning($"Failed to load sprite '{name}' from Hp2BaseModTweaks asset bundle");
        }
        return sprite;
    }

    private static ScalableSpriteOverride LoadBundleOverride(
        AssetBundle bundle,
        Image.Type? imageType,
        bool scaleWithTokens,
        Vector2? defaultCompactPadding,
        params string[] candidateNames)
    {
        var baseGridWidth = PuzzleManager.GRID_COLS * PuzzleManager.GRID_SLOT_SIZE;

        foreach (var name in candidateNames)
        {
            var bundledSprite = bundle.LoadAsset<Sprite>(name);
            if (bundledSprite == null) continue;

            var spritePpu = bundledSprite.pixelsPerUnit > 0f ? bundledSprite.pixelsPerUnit : 100f;
            var uiWidth = bundledSprite.rect.width * (100f / spritePpu);

            return new ScalableSpriteOverride
            {
                Sprite = bundledSprite,
                ImageType = imageType,
                ScaleWithTokens = scaleWithTokens,
                Padding = uiWidth < baseGridWidth ? defaultCompactPadding : null
            };
        }

        return null;
    }
}
