using System;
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

    public AudioClipJson() { }

    public static AudioClipJson FromUnity(AudioClip clip)
    {
        if (ReferenceEquals(clip, null)) return null;

        if (ModAssetCatalog.TryGetAudioOrigin(clip, out var origin))
        {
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

    public IGameDefinitionInfo<AudioClip> ToInfo() => new AudioClipInfoWithFallback
    {
        Path = Path,
        BundlePath = BundlePath,
        IsExternal = IsExternal,
        BaseDirectory = ModPathUtility.CurrentJsonDirectory
    };

    private sealed class AudioClipInfoWithFallback : IGameDefinitionInfo<AudioClip>
    {
        public string Path;
        public string BundlePath;
        public bool IsExternal;
        public string BaseDirectory;

        public void SetData(ref AudioClip def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider, InsertStyle insertStyle)
        {
            if (!string.IsNullOrWhiteSpace(BundlePath))
            {
                var resolvedBundle = ModPathUtility.ResolveRelativePath(BaseDirectory, BundlePath);
                var loaded = ModAssetCatalog.LoadAudioFromBundle(resolvedBundle, Path);
                if (loaded != null)
                {
                    def = loaded;
                }
                return;
            }

            if (IsExternal)
            {
                var resolvedPath = ModPathUtility.ResolveRelativePath(BaseDirectory, Path);
                var loaded = ModAssetCatalog.LoadAudioFromFile(resolvedPath);
                if (loaded != null)
                {
                    def = loaded;
                    return;
                }

                new AudioClipInfo { Path = resolvedPath, IsExternal = true }
                    .SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                return;
            }

            if (string.IsNullOrWhiteSpace(Path))
            {
                new AudioClipInfo { Path = Path, IsExternal = false }
                    .SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                return;
            }

            // Try loaded Unity AudioClips (covers mod-created clips such as HuniePopUltimate's extracted clips)
            // before falling back to Hp2BaseMod's AssetProvider internal lookup.
            var loadedInternal = Resources.FindObjectsOfTypeAll<AudioClip>()
                .FirstOrDefault(c => c != null && string.Equals(c.name, Path, StringComparison.Ordinal));
            if (loadedInternal != null)
            {
                def = loadedInternal;
                return;
            }

            new AudioClipInfo { Path = Path, IsExternal = false }
                .SetData(ref def, gameDataProvider, assetProvider, insertStyle);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (!IsExternal && string.IsNullOrWhiteSpace(BundlePath) && !string.IsNullOrWhiteSpace(Path))
            {
                assetProvider.RequestInternal(typeof(AudioClip), Path);
            }
        }
    }
}
