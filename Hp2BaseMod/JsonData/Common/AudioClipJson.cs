using System;
using System.IO;
using System.Linq;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Common;

public class AudioClipJson
{
    public string Path { get; set; }
    public string BundlePath { get; set; }
    public bool IsExternal { get; set; }
    public AudioClipJson Fallback { get; set; }

    public AudioClipJson() { }

    public AudioClipJson Clone() => new()
    {
        Path = Path,
        BundlePath = BundlePath,
        IsExternal = IsExternal,
        Fallback = Fallback?.Clone()
    };

    public static AudioClipJson FromUnity(AudioClip clip)
    {
        if (ReferenceEquals(clip, null)) return null;

        if (ModAssetCatalog.TryGetAudioJsonSpec(clip, out var spec))
        {
            return spec;
        }

        if (ModAssetCatalog.TryGetAudioOrigin(clip, out var origin))
        {
            if (!string.IsNullOrEmpty(origin.TokenName) && !string.IsNullOrEmpty(origin.TokenRelativePath))
            {
                return new AudioClipJson
                {
                    Path = $"${{{origin.TokenName}}}/{origin.TokenRelativePath}",
                    IsExternal = true
                };
            }

            var baseDir = ModPathUtility.CurrentJsonDirectory;
            if (!string.IsNullOrEmpty(origin.BundlePath))
            {
                return new AudioClipJson
                {
                    Path = origin.AssetName ?? clip.name,
                    BundlePath = ModPathUtility.MakeRelativePath(baseDir, origin.BundlePath),
                    IsExternal = true
                };
            }

            if (!string.IsNullOrEmpty(origin.FullFilePath))
            {
                return new AudioClipJson
                {
                    Path = ModPathUtility.MakeRelativePath(baseDir, origin.FullFilePath),
                    IsExternal = true
                };
            }
        }

        return new AudioClipJson
        {
            Path = clip.name,
            IsExternal = false
        };
    }

    public IGameDefinitionInfo<AudioClip> ToInfo()
        => ToInfo(ModPathUtility.CurrentPathResolver, ModPathUtility.CurrentJsonDirectory);

    public IGameDefinitionInfo<AudioClip> ToInfo(IPathResolver pathResolver, string baseDirectory = null)
    {
        var resolvedBaseDir = baseDirectory ?? ModPathUtility.CurrentJsonDirectory;
        var resolvedPathResolver = pathResolver ?? ModPathUtility.CurrentPathResolver;
        return new AudioClipInfoWithFallback
        {
            Path = Path,
            BundlePath = BundlePath,
            IsExternal = IsExternal,
            BaseDirectory = resolvedBaseDir,
            PathResolver = resolvedPathResolver,
            SourceSpec = Clone(),
            FallbackInfo = Fallback?.ToInfo(resolvedPathResolver, resolvedBaseDir)
        };
    }

    private sealed class AudioClipInfoWithFallback : IGameDefinitionInfo<AudioClip>
    {
        public string Path;
        public string BundlePath;
        public bool IsExternal;
        public string BaseDirectory;
        public IPathResolver PathResolver;
        public AudioClipJson SourceSpec;
        public IGameDefinitionInfo<AudioClip> FallbackInfo;

        public void SetData(ref AudioClip def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider, InsertStyle insertStyle)
        {
            if (!string.IsNullOrWhiteSpace(BundlePath))
            {
                var resolvedBundle = ModPathUtility.ResolvePath(BaseDirectory, BundlePath, PathResolver);
                var loaded = !string.IsNullOrWhiteSpace(resolvedBundle)
                    ? ModAssetCatalog.LoadAudioFromBundle(resolvedBundle, Path)
                    : null;
                if (loaded != null)
                {
                    def = loaded;
                    RegisterUniqueSpecIfNeeded(loaded);
                    return;
                }

                if (FallbackInfo != null)
                {
                    FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                }
                return;
            }

            if (IsExternal)
            {
                var resolvedPath = ModPathUtility.ResolvePath(BaseDirectory, Path, PathResolver);
                if (!string.IsNullOrWhiteSpace(resolvedPath) && File.Exists(resolvedPath))
                {
                    var loaded = ModAssetCatalog.LoadAudioFromFile(resolvedPath);
                    if (loaded != null)
                    {
                        def = loaded;
                        RegisterUniqueSpecIfNeeded(loaded);
                        return;
                    }

                    AudioClip externalClip = null;
                    new AudioClipInfo { Path = resolvedPath, IsExternal = true }
                        .SetData(ref externalClip, gameDataProvider, assetProvider, insertStyle);
                    if (externalClip != null)
                    {
                        def = externalClip;
                        RegisterUniqueSpecIfNeeded(externalClip);
                        return;
                    }
                }

                if (FallbackInfo != null)
                {
                    FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                    return;
                }

                new AudioClipInfo { Path = resolvedPath ?? Path, IsExternal = true }
                    .SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                return;
            }

            if (string.IsNullOrWhiteSpace(Path))
            {
                if (FallbackInfo != null)
                {
                    FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                    return;
                }

                new AudioClipInfo { Path = Path, IsExternal = false }
                    .SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                return;
            }

            // Try loaded Unity AudioClips (covers mod-created clips such as HuniePopUltimate's extracted clips)
            // before falling back to Hp2BaseMod's AssetProvider internal lookup.
            AudioClip loadedInternal = null;
            try
            {
                loadedInternal = Resources.FindObjectsOfTypeAll<AudioClip>()
                    .FirstOrDefault(c => c != null && string.Equals(c.name, Path, StringComparison.Ordinal));
            }
            catch (System.Security.SecurityException)
            {
                // Outside Unity runtime (e.g. unit tests), ECall Resources.FindObjectsOfTypeAll is unavailable.
            }
            if (loadedInternal != null)
            {
                def = loadedInternal;
                return;
            }

            if (assetProvider != null)
            {
                def = assetProvider.GetInternalAsset<AudioClip>(Path);
            }

            if (def == null && FallbackInfo != null)
            {
                FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
            }
        }

        private void RegisterUniqueSpecIfNeeded(AudioClip clip)
        {
            if (ReferenceEquals(clip, null) || SourceSpec == null) return;
            if (SourceSpec.Fallback != null
                || PathTokenResolver.TryParseToken(SourceSpec.Path, out _, out _)
                || PathTokenResolver.TryParseToken(SourceSpec.BundlePath, out _, out _))
            {
                ModAssetCatalog.RegisterAudioJsonSpec(clip, SourceSpec);
            }
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (!IsExternal && string.IsNullOrWhiteSpace(BundlePath) && !string.IsNullOrWhiteSpace(Path))
            {
                assetProvider.RequestInternal(typeof(AudioClip), Path);
            }

            FallbackInfo?.RequestInternals(assetProvider);
        }
    }
}
