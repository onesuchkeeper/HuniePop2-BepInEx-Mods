using System;
using System.Linq;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Common;

/// <summary>
/// Portable JSON representation of a <see cref="Sprite"/> supporting external files,
/// Unity AssetBundles, and internal/runtime sprites.
/// </summary>
public class SpriteJson
{
    public string Path { get; set; }
    public string BundlePath { get; set; }
    public bool IsExternal { get; set; }

    public SpriteJson() { }

    public static SpriteJson FromUnity(Sprite sprite)
    {
        if (ReferenceEquals(sprite, null)) return null;

        if (ModAssetCatalog.TryGetSpriteOrigin(sprite, out var origin))
        {
            var baseDir = ModPathUtility.CurrentJsonDirectory;
            if (!string.IsNullOrEmpty(origin.BundlePath))
            {
                return new SpriteJson
                {
                    Path = origin.AssetName ?? sprite.name,
                    BundlePath = ModPathUtility.MakeRelativePath(baseDir, origin.BundlePath),
                    IsExternal = true
                };
            }

            if (!string.IsNullOrEmpty(origin.FullFilePath))
            {
                return new SpriteJson
                {
                    Path = ModPathUtility.MakeRelativePath(baseDir, origin.FullFilePath),
                    IsExternal = true
                };
            }
        }

        return new SpriteJson
        {
            Path = sprite.name,
            IsExternal = false
        };
    }

    public IGameDefinitionInfo<Sprite> ToInfo() => new SpriteInfoWithFallback
    {
        Path = Path,
        BundlePath = BundlePath,
        IsExternal = IsExternal,
        BaseDirectory = ModPathUtility.CurrentJsonDirectory
    };

    private sealed class SpriteInfoWithFallback : IGameDefinitionInfo<Sprite>
    {
        public string Path;
        public string BundlePath;
        public bool IsExternal;
        public string BaseDirectory;

        public void SetData(ref Sprite def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider, InsertStyle insertStyle)
        {
            if (!string.IsNullOrWhiteSpace(BundlePath))
            {
                var resolvedBundle = ModPathUtility.ResolveRelativePath(BaseDirectory, BundlePath);
                var loaded = ModAssetCatalog.LoadSpriteFromBundle(resolvedBundle, Path);
                if (loaded != null)
                {
                    def = loaded;
                }
                return;
            }

            if (IsExternal)
            {
                var resolvedPath = ModPathUtility.ResolveRelativePath(BaseDirectory, Path);
                var loaded = ModAssetCatalog.LoadSpriteFromFile(resolvedPath);
                if (loaded != null)
                {
                    def = loaded;
                }
                return;
            }

            if (string.IsNullOrWhiteSpace(Path))
            {
                return;
            }

            var loadedInternal = Resources.FindObjectsOfTypeAll<Sprite>()
                .FirstOrDefault(s => s != null && string.Equals(s.name, Path, StringComparison.Ordinal));
            if (loadedInternal != null)
            {
                def = loadedInternal;
                return;
            }

            if (assetProvider != null)
            {
                new SpriteInfoInternal(Path).SetData(ref def, gameDataProvider, assetProvider, insertStyle);
            }
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (!IsExternal && string.IsNullOrWhiteSpace(BundlePath) && !string.IsNullOrWhiteSpace(Path))
            {
                assetProvider.RequestInternal(typeof(Sprite), Path);
            }
        }
    }
}
