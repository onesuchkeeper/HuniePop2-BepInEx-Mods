using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Common;

/// <summary>
/// Portable JSON representation of a <see cref="Sprite"/> supporting external files,
/// Unity AssetBundles, internal/runtime sprites, render steps, PNG caching, and fallbacks.
/// </summary>
public class SpriteJson
{
    public string Path { get; set; }
    public string BundlePath { get; set; }
    public bool IsExternal { get; set; }
    public string CachePath { get; set; }
    public FilterMode? FilterMode { get; set; }
    public bool? ReadOnly { get; set; }
    public List<TextureRenderStepJson> RenderSteps { get; set; }
    public SpriteJson Fallback { get; set; }

    public SpriteJson() { }

    public SpriteJson Clone() => new()
    {
        Path = Path,
        BundlePath = BundlePath,
        IsExternal = IsExternal,
        CachePath = CachePath,
        FilterMode = FilterMode,
        ReadOnly = ReadOnly,
        RenderSteps = RenderSteps?.Where(s => s != null).Select(s => s.Clone()).ToList(),
        Fallback = Fallback?.Clone()
    };

    public static SpriteJson FromUnity(Sprite sprite)
    {
        if (ReferenceEquals(sprite, null)) return null;

        if (ModAssetCatalog.TryGetSpriteJsonSpec(sprite, out var spec))
        {
            return spec;
        }

        if (ModAssetCatalog.TryGetSpriteOrigin(sprite, out var origin))
        {
            if (!string.IsNullOrEmpty(origin.TokenName) && !string.IsNullOrEmpty(origin.TokenRelativePath))
            {
                return new SpriteJson
                {
                    Path = $"${{{origin.TokenName}}}/{origin.TokenRelativePath}",
                    IsExternal = true
                };
            }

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

    public IGameDefinitionInfo<Sprite> ToInfo()
        => ToInfo(ModPathUtility.CurrentPathResolver, ModPathUtility.CurrentJsonDirectory);

    public IGameDefinitionInfo<Sprite> ToInfo(IPathResolver pathResolver, string baseDirectory = null)
    {
        var resolvedBaseDir = baseDirectory ?? ModPathUtility.CurrentJsonDirectory;
        var resolvedPathResolver = pathResolver ?? ModPathUtility.CurrentPathResolver;
        return new SpriteInfoWithFallback
        {
            Path = Path,
            BundlePath = BundlePath,
            IsExternal = IsExternal,
            CachePath = CachePath,
            FilterMode = FilterMode,
            ReadOnly = ReadOnly,
            RenderSteps = RenderSteps?.Where(s => s != null).Select(s => s.ToRenderStep()).ToList(),
            BaseDirectory = resolvedBaseDir,
            PathResolver = resolvedPathResolver,
            SourceSpec = Clone(),
            FallbackInfo = Fallback?.ToInfo(resolvedPathResolver, resolvedBaseDir)
        };
    }

    private sealed class SpriteInfoWithFallback : IGameDefinitionInfo<Sprite>
    {
        public string Path;
        public string BundlePath;
        public bool IsExternal;
        public string CachePath;
        public FilterMode? FilterMode;
        public bool? ReadOnly;
        public List<ITextureRenderStep> RenderSteps;
        public string BaseDirectory;
        public IPathResolver PathResolver;
        public SpriteJson SourceSpec;
        public IGameDefinitionInfo<Sprite> FallbackInfo;

        public void SetData(ref Sprite def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider, InsertStyle insertStyle)
        {
            var resolvedCache = !string.IsNullOrWhiteSpace(CachePath)
                ? ModPathUtility.ResolvePath(BaseDirectory, CachePath, PathResolver)
                : null;

            if (!string.IsNullOrWhiteSpace(resolvedCache) && File.Exists(resolvedCache))
            {
                var cachedTex = new TextureInfoExternal(
                    resolvedCache,
                    ReadOnly ?? true,
                    FilterMode ?? UnityEngine.FilterMode.Bilinear);
                new SpriteInfoTexture(cachedTex).SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                RegisterUniqueSpecIfNeeded(def);
                return;
            }

            if (!string.IsNullOrWhiteSpace(BundlePath))
            {
                var resolvedBundle = ModPathUtility.ResolvePath(BaseDirectory, BundlePath, PathResolver);
                var loaded = !string.IsNullOrWhiteSpace(resolvedBundle)
                    ? ModAssetCatalog.LoadSpriteFromBundle(resolvedBundle, Path)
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

            var hasSteps = RenderSteps != null && RenderSteps.Count > 0;
            var hasTexturePipeline = !string.IsNullOrWhiteSpace(resolvedCache) || hasSteps || FilterMode.HasValue;

            if (IsExternal)
            {
                var resolvedPath = ModPathUtility.ResolvePath(BaseDirectory, Path, PathResolver);
                if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
                {
                    if (FallbackInfo != null)
                    {
                        FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                    }
                    return;
                }

                if (hasTexturePipeline)
                {
                    ITextureInfo texInfo = new TextureInfoExternal(
                        resolvedPath,
                        hasSteps ? false : (ReadOnly ?? true),
                        FilterMode ?? UnityEngine.FilterMode.Bilinear,
                        RenderSteps);

                    if (!string.IsNullOrWhiteSpace(resolvedCache))
                    {
                        texInfo = new TextureInfoCache(resolvedCache, texInfo, ReadOnly ?? true);
                    }

                    new SpriteInfoTexture(texInfo).SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                    RegisterUniqueSpecIfNeeded(def);
                    return;
                }

                var loaded = ModAssetCatalog.LoadSpriteFromFile(resolvedPath);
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

            if (string.IsNullOrWhiteSpace(Path))
            {
                if (FallbackInfo != null)
                {
                    FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                }
                return;
            }

            if (hasTexturePipeline)
            {
                ITextureInfo texInfo = new TextureInfoSprite(
                    new SpriteInfoInternal(Path),
                    false,
                    false,
                    true,
                    RenderSteps);

                if (!string.IsNullOrWhiteSpace(resolvedCache))
                {
                    texInfo = new TextureInfoCache(resolvedCache, texInfo, ReadOnly ?? true);
                }

                new SpriteInfoTexture(texInfo).SetData(ref def, gameDataProvider, assetProvider, insertStyle);
                RegisterUniqueSpecIfNeeded(def);
                return;
            }

            Sprite loadedInternal = null;
            try
            {
                loadedInternal = Resources.FindObjectsOfTypeAll<Sprite>()
                    .FirstOrDefault(s => s != null && string.Equals(s.name, Path, StringComparison.Ordinal));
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
                new SpriteInfoInternal(Path).SetData(ref def, gameDataProvider, assetProvider, insertStyle);
            }

            if (def == null && FallbackInfo != null)
            {
                FallbackInfo.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
            }
        }

        private void RegisterUniqueSpecIfNeeded(Sprite sprite)
        {
            if (ReferenceEquals(sprite, null) || SourceSpec == null) return;
            if (!string.IsNullOrWhiteSpace(SourceSpec.CachePath)
                || (SourceSpec.RenderSteps != null && SourceSpec.RenderSteps.Count > 0)
                || SourceSpec.FilterMode.HasValue
                || SourceSpec.ReadOnly.HasValue
                || SourceSpec.Fallback != null
                || PathTokenResolver.TryParseToken(SourceSpec.Path, out _, out _)
                || PathTokenResolver.TryParseToken(SourceSpec.BundlePath, out _, out _))
            {
                ModAssetCatalog.RegisterSpriteJsonSpec(sprite, SourceSpec);
            }
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (!IsExternal && string.IsNullOrWhiteSpace(BundlePath) && !string.IsNullOrWhiteSpace(Path))
            {
                assetProvider.RequestInternal(typeof(Sprite), Path);
            }

            FallbackInfo?.RequestInternals(assetProvider);
        }
    }
}
