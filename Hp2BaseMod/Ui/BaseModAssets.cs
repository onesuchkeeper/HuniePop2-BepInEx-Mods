// Hp2BaseMod 2026, By OneSuchKeeper

using System.IO;
using BepInEx;
using UnityEngine;

namespace Hp2BaseMod.Ui;

/// <summary>
/// Lazily loads UI icons and fonts shipped in <c>hp2basemod_assetbundle</c>.
/// </summary>
internal static class BaseModAssets
{
    private const string BUNDLE_FILE_NAME = "hp2basemod_assetbundle";

    private static bool _loaded;
    private static Font _monospaceFont;
    private static Sprite _iconError;
    private static Sprite _iconInformation;
    private static Sprite _iconWarning;

    internal static Font MonospaceFont
    {
        get
        {
            EnsureLoaded();
            return _monospaceFont;
        }
    }

    internal static Sprite IconError
    {
        get
        {
            EnsureLoaded();
            return _iconError;
        }
    }

    internal static Sprite IconInformation
    {
        get
        {
            EnsureLoaded();
            return _iconInformation;
        }
    }

    internal static Sprite IconWarning
    {
        get
        {
            EnsureLoaded();
            return _iconWarning;
        }
    }

    private static void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;

        var bundlePath = ResolveBundlePath();
        if (string.IsNullOrEmpty(bundlePath))
        {
            ModInterface.Log?.Warning($"Hp2BaseMod asset bundle '{BUNDLE_FILE_NAME}' was not found.");
            return;
        }

        AssetBundle bundle;
        using (var stream = File.OpenRead(bundlePath))
        {
            bundle = AssetBundle.LoadFromStream(stream);
        }

        if (bundle == null)
        {
            ModInterface.Log?.Warning($"Failed to load '{BUNDLE_FILE_NAME}' from '{bundlePath}'.");
            return;
        }

        _monospaceFont = LoadAsset<Font>(bundle, "Inconsolata-Bold", "Assets/Hp2BaseMod/Inconsolata-Bold.ttf");
        _iconError = LoadSprite(bundle, "icon_error", "Assets/Hp2BaseMod/icon_error.png");
        _iconInformation = LoadSprite(bundle, "icon_information", "Assets/Hp2BaseMod/icon_information.png");
        _iconWarning = LoadSprite(bundle, "icon_warning", "Assets/Hp2BaseMod/icon_warning.png");
    }

    private static string ResolveBundlePath()
    {
        var assemblyDir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
        if (!string.IsNullOrEmpty(assemblyDir))
        {
            var adjacent = Path.Combine(assemblyDir, BUNDLE_FILE_NAME);
            if (File.Exists(adjacent))
            {
                return adjacent;
            }
        }

        var pluginRoot = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME, BUNDLE_FILE_NAME);
        if (File.Exists(pluginRoot))
        {
            return pluginRoot;
        }

        return null;
    }

    private static T LoadAsset<T>(AssetBundle bundle, params string[] names) where T : Object
    {
        for (var i = 0; i < names.Length; i++)
        {
            var asset = bundle.LoadAsset<T>(names[i]);
            if (asset != null)
            {
                return asset;
            }
        }

        return null;
    }

    private static Sprite LoadSprite(AssetBundle bundle, params string[] names)
    {
        var sprite = LoadAsset<Sprite>(bundle, names);
        if (sprite != null)
        {
            return sprite;
        }

        var texture = LoadAsset<Texture2D>(bundle, names);
        if (texture != null)
        {
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        return null;
    }
}
