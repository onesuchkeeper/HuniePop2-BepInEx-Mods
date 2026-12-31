using System.Collections.Generic;
using System.IO;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace SingleCore;

/// <summary>
/// Shared girl charm sprite registry and <c>Digital Art Collection/Charms</c> cache loader.
/// </summary>
public static class SingleGirlCharmCache
{
    private static readonly Dictionary<RelativeId, Sprite> _girlCharms = new();
    private static readonly TextureRsScale CHARM_SCALE = new(new Vector2(14f / 45f, 14f / 45f));

    private static readonly (RelativeId Id, string Name)[] BASE_GIRLS =
    {
        (GirlId.Abia, "Abia"),
        (GirlId.Ashley, "Ashley"),
        (GirlId.Brooke, "Brooke"),
        (GirlId.Candace, "Candace"),
        (GirlId.Jessie, "Jessie"),
        (GirlId.Jewn, "Jewn"),
        (GirlId.Kyu, "Kyu"),
        (GirlId.Lailani, "Lailani"),
        (GirlId.Lillian, "Lillian"),
        (GirlId.Lola, "Lola"),
        (GirlId.Moxie, "Moxie"),
        (GirlId.Nora, "Nora"),
        (GirlId.Polly, "Polly"),
        (GirlId.Sarah, "Sarah"),
        (GirlId.Zoey, "Zoey")
    };

    private static Sprite _defaultCharmSprite;
    private static bool _artCollectionAttempted;

    /// <summary>
    /// Sets the fallback charm sprite used when a girl has no specific charm registered.
    /// </summary>
    /// <param name="sprite">Fallback charm sprite.</param>
    public static void SetDefaultCharm(Sprite sprite)
    {
        if (sprite != null) _defaultCharmSprite = sprite;
    }

    /// <summary>
    /// Registers or overrides the charm sprite for a specific girl.
    /// </summary>
    /// <param name="girlId">Target girl ID.</param>
    /// <param name="charmSprite">Charm sprite to display.</param>
    public static void SetGirlCharm(RelativeId girlId, Sprite charmSprite)
    {
        if (charmSprite != null)
        {
            _girlCharms[girlId] = charmSprite;
        }
    }

    /// <summary>
    /// Gets the registered charm sprite for <paramref name="girlId"/>, or a fallback sprite if none is set.
    /// </summary>
    /// <param name="girlId">Target girl ID.</param>
    /// <param name="fallback">Optional fallback overriding the cached default charm.</param>
    public static Sprite GetCharmSprite(RelativeId girlId, Sprite fallback = null)
    {
        if (_girlCharms.TryGetValue(girlId, out var sprite) && sprite != null)
        {
            return sprite;
        }

        return fallback ?? _defaultCharmSprite;
    }

    /// <summary>
    /// Loads and caches scaled base-game girl charms from the <c>Digital Art Collection/Charms</c> directory if present.
    /// </summary>
    /// <param name="cacheDir">Directory where scaled charm textures are cached.</param>
    public static void EnsureArtCollectionLoaded(string cacheDir)
    {
        if (_artCollectionAttempted) return;
        _artCollectionAttempted = true;

        var charmsDir = Path.Combine(BepInEx.Paths.PluginPath, "..", "..", "Digital Art Collection", "Charms");
        if (!Directory.Exists(charmsDir)) return;

        Directory.CreateDirectory(cacheDir);
        for (var i = 0; i < BASE_GIRLS.Length; i++)
        {
            var (id, name) = BASE_GIRLS[i];
            if (_girlCharms.ContainsKey(id)) continue;

            var srcPath = Path.Combine(charmsDir, $"{name}.png");
            if (!File.Exists(srcPath)) continue;

            var sprite = new SpriteInfoTexture(new TextureInfoCache(
                Path.Combine(cacheDir, $"{name}Charm.png"),
                new TextureInfoExternal(srcPath, false, FilterMode.Bilinear, [CHARM_SCALE])
            )).GetSprite();

            if (sprite != null)
            {
                _girlCharms[id] = sprite;
            }
        }
    }
}
