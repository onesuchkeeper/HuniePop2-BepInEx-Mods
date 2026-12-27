using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.Utility;
using UnityEngine;
using UnityEngine.Networking;

namespace Hp2BaseMod.JsonData.Metadata;

public sealed class AudioAssetEntry
{
    public string DisplayName;
    public string FullFilePath;
    public string BundlePath;
    public string AssetName;
    public string TokenName;
    public string TokenRelativePath;
    public AudioClip CachedClip;

    public AudioClip GetOrLoad()
    {
        if (CachedClip != null) return CachedClip;
        CachedClip = !string.IsNullOrEmpty(BundlePath)
            ? ModAssetCatalog.LoadAudioFromBundle(BundlePath, AssetName)
            : ModAssetCatalog.LoadAudioFromFile(FullFilePath);
        if (CachedClip != null)
        {
            ModAssetCatalog.RegisterAudioSource(CachedClip, FullFilePath, BundlePath, AssetName, TokenName, TokenRelativePath);
        }
        return CachedClip;
    }
}

public sealed class SpriteAssetEntry
{
    public string DisplayName;
    public string FullFilePath;
    public string BundlePath;
    public string AssetName;
    public string TokenName;
    public string TokenRelativePath;
    public Sprite CachedSprite;

    public Sprite GetOrLoad()
    {
        if (CachedSprite != null) return CachedSprite;
        CachedSprite = !string.IsNullOrEmpty(BundlePath)
            ? ModAssetCatalog.LoadSpriteFromBundle(BundlePath, AssetName)
            : ModAssetCatalog.LoadSpriteFromFile(FullFilePath);
        if (CachedSprite != null)
        {
            ModAssetCatalog.RegisterSpriteSource(CachedSprite, FullFilePath, BundlePath, AssetName, TokenName, TokenRelativePath);
        }
        return CachedSprite;
    }
}

public static class ModAssetCatalog
{
    public sealed class AssetOrigin
    {
        public string FullFilePath;
        public string BundlePath;
        public string AssetName;
        public string TokenName;
        public string TokenRelativePath;
    }

    private static readonly string[] AudioExtensions = { ".wav", ".ogg", ".mp3" };
    private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

    private static readonly Dictionary<string, AssetBundle> LoadedBundles = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, AudioClip> FileAudioCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Sprite> FileSpriteCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<AudioClip, AssetOrigin> AudioOrigins = new();
    private static readonly Dictionary<Sprite, AssetOrigin> SpriteOrigins = new();
    private static readonly Dictionary<AudioClip, AudioClipJson> AudioJsonSpecs = new();
    private static readonly Dictionary<Sprite, SpriteJson> SpriteJsonSpecs = new();
    private static readonly ConditionalWeakTable<AudioKlip, AudioClipJson> AudioKlipSpecs = new();

    public static readonly List<AudioAssetEntry> AudioEntries = new();
    public static readonly List<SpriteAssetEntry> SpriteEntries = new();

    public static void Rescan(IEnumerable<string> folders, IEnumerable<string> bundlePaths)
        => Rescan(folders, bundlePaths, null);

    public static void Rescan(
        IEnumerable<string> folders,
        IEnumerable<string> bundlePaths,
        IReadOnlyDictionary<string, string> pathRoots)
    {
        AudioEntries.Clear();
        SpriteEntries.Clear();

        ModInterface.Log?.Message("Hp2BaseMod: Scanning mod asset catalog...");

        if (folders != null)
        {
            foreach (var folder in folders)
            {
                ScanDirectory(folder, null);
            }
        }

        if (pathRoots != null)
        {
            foreach (var kv in pathRoots)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
                {
                    ScanDirectory(kv.Value, kv.Key.Trim());
                }
            }
        }

        if (bundlePaths != null)
        {
            foreach (var bundlePath in bundlePaths)
            {
                if (string.IsNullOrWhiteSpace(bundlePath) || !File.Exists(bundlePath)) continue;

                var bundle = GetOrLoadBundle(bundlePath);
                if (bundle == null) continue;

                var bundleFileName = Path.GetFileName(bundlePath);
                try
                {
                    foreach (var clip in bundle.LoadAllAssets<AudioClip>())
                    {
                        if (clip == null) continue;
                        RegisterAudioSource(clip, null, bundlePath, clip.name);
                        AudioEntries.Add(new AudioAssetEntry
                        {
                            DisplayName = $"[Bundle:{bundleFileName}] {clip.name}",
                            BundlePath = bundlePath,
                            AssetName = clip.name,
                            CachedClip = clip
                        });
                    }

                    foreach (var sp in bundle.LoadAllAssets<Sprite>())
                    {
                        if (sp == null) continue;
                        RegisterSpriteSource(sp, null, bundlePath, sp.name);
                        SpriteEntries.Add(new SpriteAssetEntry
                        {
                            DisplayName = $"[Bundle:{bundleFileName}] {sp.name}",
                            BundlePath = bundlePath,
                            AssetName = sp.name,
                            CachedSprite = sp
                        });
                    }
                }
                catch (Exception ex)
                {
                    ModInterface.Log.Warning($"Hp2BaseMod: Error enumerating AssetBundle '{bundlePath}': {ex.Message}");
                }
            }
        }

        ModInterface.Log?.Message($"Hp2BaseMod: Asset catalog ready ({SpriteEntries.Count} sprites, {AudioEntries.Count} audio clips).");
    }

    private static void ScanDirectory(string folder, string tokenName)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return;

        try
        {
            foreach (var file in Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file)?.ToLowerInvariant();
                if (string.IsNullOrEmpty(ext)) continue;

                var relLabel = ModPathUtility.MakeRelativePath(folder, file);
                var tokenRel = string.IsNullOrEmpty(tokenName) ? null : relLabel.Replace('\\', '/');
                var prefix = string.IsNullOrEmpty(tokenName) ? "[Folder]" : $"[Root:${{{tokenName}}}]";

                if (AudioExtensions.Contains(ext))
                {
                    FileAudioCache.TryGetValue(file, out var cached);
                    AudioEntries.Add(new AudioAssetEntry
                    {
                        DisplayName = $"{prefix} {relLabel}",
                        FullFilePath = file,
                        AssetName = Path.GetFileNameWithoutExtension(file),
                        TokenName = tokenName,
                        TokenRelativePath = tokenRel,
                        CachedClip = cached
                    });
                }
                else if (ImageExtensions.Contains(ext))
                {
                    FileSpriteCache.TryGetValue(file, out var cached);
                    SpriteEntries.Add(new SpriteAssetEntry
                    {
                        DisplayName = $"{prefix} {relLabel}",
                        FullFilePath = file,
                        AssetName = Path.GetFileNameWithoutExtension(file),
                        TokenName = tokenName,
                        TokenRelativePath = tokenRel,
                        CachedSprite = cached
                    });
                }
            }
        }
        catch (Exception ex)
        {
            ModInterface.Log.Warning($"Hp2BaseMod: Error scanning asset folder '{folder}': {ex.Message}");
        }
    }

    public static void RegisterAudioSource(
        AudioClip clip,
        string fullFilePath,
        string bundlePath,
        string assetName,
        string tokenName = null,
        string tokenRelativePath = null)
    {
        if (ReferenceEquals(clip, null)) return;
        AudioOrigins[clip] = new AssetOrigin
        {
            FullFilePath = fullFilePath,
            BundlePath = bundlePath,
            AssetName = assetName ?? clip.name,
            TokenName = tokenName,
            TokenRelativePath = tokenRelativePath
        };
    }

    public static void RegisterSpriteSource(
        Sprite sprite,
        string fullFilePath,
        string bundlePath,
        string assetName,
        string tokenName = null,
        string tokenRelativePath = null)
    {
        if (ReferenceEquals(sprite, null)) return;
        SpriteOrigins[sprite] = new AssetOrigin
        {
            FullFilePath = fullFilePath,
            BundlePath = bundlePath,
            AssetName = assetName ?? sprite.name,
            TokenName = tokenName,
            TokenRelativePath = tokenRelativePath
        };
    }

    public static void RegisterAudioJsonSpec(AudioClip clip, AudioClipJson spec)
    {
        if (ReferenceEquals(clip, null) || spec == null) return;
        AudioJsonSpecs[clip] = spec.Clone();
    }

    public static bool TryGetAudioJsonSpec(AudioClip clip, out AudioClipJson spec)
    {
        if (!ReferenceEquals(clip, null) && AudioJsonSpecs.TryGetValue(clip, out var stored))
        {
            spec = stored.Clone();
            return true;
        }
        spec = null;
        return false;
    }

    public static void RegisterAudioKlipSpec(AudioKlip klip, AudioClipJson spec)
    {
        if (klip == null) return;
        AudioKlipSpecs.Remove(klip);
        if (spec != null)
        {
            AudioKlipSpecs.Add(klip, spec.Clone());
        }
    }

    public static bool TryGetAudioKlipSpec(AudioKlip klip, out AudioClipJson spec)
    {
        if (klip != null && AudioKlipSpecs.TryGetValue(klip, out var stored))
        {
            spec = stored.Clone();
            return true;
        }
        spec = null;
        return false;
    }

    public static void RegisterSpriteJsonSpec(Sprite sprite, SpriteJson spec)
    {
        if (ReferenceEquals(sprite, null) || spec == null) return;
        SpriteJsonSpecs[sprite] = spec.Clone();
    }

    public static bool TryGetSpriteJsonSpec(Sprite sprite, out SpriteJson spec)
    {
        if (!ReferenceEquals(sprite, null) && SpriteJsonSpecs.TryGetValue(sprite, out var stored))
        {
            spec = stored.Clone();
            return true;
        }
        spec = null;
        return false;
    }

    public static bool TryGetAudioOrigin(AudioClip clip, out AssetOrigin origin)
    {
        if (!ReferenceEquals(clip, null) && AudioOrigins.TryGetValue(clip, out origin)) return true;
        origin = null;
        return false;
    }

    public static bool TryGetSpriteOrigin(Sprite sprite, out AssetOrigin origin)
    {
        if (!ReferenceEquals(sprite, null) && SpriteOrigins.TryGetValue(sprite, out origin)) return true;
        origin = null;
        return false;
    }

    public static void RegisterLoadedBundle(string fullPath, AssetBundle bundle)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || bundle == null) return;
        LoadedBundles[Path.GetFullPath(fullPath)] = bundle;
    }

    public static AssetBundle GetOrLoadBundle(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath)) return null;
        fullPath = Path.GetFullPath(fullPath);

        if (LoadedBundles.TryGetValue(fullPath, out var existing) && existing != null)
        {
            return existing;
        }

        try
        {
            var bundle = AssetBundle.LoadFromFile(fullPath);
            if (bundle != null) LoadedBundles[fullPath] = bundle;
            return bundle;
        }
        catch (Exception ex)
        {
            ModInterface.Log.Warning($"Hp2BaseMod: Failed to load AssetBundle '{fullPath}': {ex.Message}");
            return null;
        }
    }

    public static AudioClip LoadAudioFromBundle(string bundlePath, string assetName)
    {
        if (string.IsNullOrWhiteSpace(bundlePath) || string.IsNullOrWhiteSpace(assetName)) return null;
        var bundle = GetOrLoadBundle(bundlePath);
        if (bundle == null) return null;

        var clip = bundle.LoadAsset<AudioClip>(assetName);
        if (clip != null) RegisterAudioSource(clip, null, Path.GetFullPath(bundlePath), assetName);
        return clip;
    }

    public static Sprite LoadSpriteFromBundle(string bundlePath, string assetName)
    {
        if (string.IsNullOrWhiteSpace(bundlePath) || string.IsNullOrWhiteSpace(assetName)) return null;
        var bundle = GetOrLoadBundle(bundlePath);
        if (bundle == null) return null;

        var sprite = bundle.LoadAsset<Sprite>(assetName);
        if (sprite != null) RegisterSpriteSource(sprite, null, Path.GetFullPath(bundlePath), assetName);
        return sprite;
    }

    public static AudioClip LoadAudioFromFile(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath)) return null;
        fullPath = Path.GetFullPath(fullPath);

        if (FileAudioCache.TryGetValue(fullPath, out var cached) && cached != null)
        {
            return cached;
        }

        try
        {
            AudioClip clip = null;
            var ext = Path.GetExtension(fullPath)?.ToLowerInvariant();
            if (ext == ".wav")
            {
                clip = AudioUtility.LoadWav(fullPath);
            }
            else
            {
                var audioType = ext switch
                {
                    ".ogg" => AudioType.OGGVORBIS,
                    ".mp3" => AudioType.MPEG,
                    _ => AudioType.UNKNOWN
                };

                using var request = UnityWebRequestMultimedia.GetAudioClip("file://" + fullPath, audioType);
                request.SendWebRequest();
                while (!request.isDone) { }
                if (!request.isNetworkError && !request.isHttpError)
                {
                    clip = DownloadHandlerAudioClip.GetContent(request);
                }
            }

            if (clip != null)
            {
                clip.name = Path.GetFileNameWithoutExtension(fullPath);
                FileAudioCache[fullPath] = clip;
                RegisterAudioSource(clip, fullPath, null, clip.name);
            }
            return clip;
        }
        catch (Exception ex)
        {
            ModInterface.Log.Warning($"Hp2BaseMod: Failed to load audio '{fullPath}': {ex.Message}");
            return null;
        }
    }

    public static Sprite LoadSpriteFromFile(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath)) return null;
        fullPath = Path.GetFullPath(fullPath);

        if (FileSpriteCache.TryGetValue(fullPath, out var cached) && cached != null)
        {
            return cached;
        }

        try
        {
            var bytes = File.ReadAllBytes(fullPath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes, false))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }
            tex.name = Path.GetFileNameWithoutExtension(fullPath);
            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            sprite.name = tex.name;
            FileSpriteCache[fullPath] = sprite;
            RegisterSpriteSource(sprite, fullPath, null, sprite.name);
            return sprite;
        }
        catch (Exception ex)
        {
            ModInterface.Log.Warning($"Hp2BaseMod: Failed to load image '{fullPath}': {ex.Message}");
            return null;
        }
    }
}
