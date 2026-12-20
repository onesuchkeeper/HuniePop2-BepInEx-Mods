// Hp2BaseMod 2022, By OneSuchKeeper

using System.IO;
using System.Linq;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using UnityEngine;

namespace Hp2BaseMod.Utility
{
    public static class TextureUtility
    {
        public static Sprite SpriteFromPng(string path, bool readOnly, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
        {
            var texture = LoadFromPng(path, readOnly, wrapMode);
            return texture == null
                ? null
                : TextureToSprite(texture, Vector2.zero);
        }

        public static Texture2D LoadFromPng(string path, bool readOnly, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
        {
            if (!File.Exists(path))
            {
                ModInterface.Log.Warning($"Failed to load png file {path}");
                return null;
            }

            return LoadFromBytes(File.ReadAllBytes(path), readOnly, wrapMode);
        }

        public static Texture2D LoadFromBytes(byte[] bytes, bool readOnly, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(bytes, readOnly);
            texture.wrapMode = wrapMode;

            return texture;
        }

        public static Texture2D LoadFromRaw(byte[] bytes, int width, int height, TextureFormat format, bool readOnly)
        {
            var texture = new Texture2D(width, height, format, false);
            texture.LoadRawTextureData(bytes);
            texture.Apply(false, readOnly);
            return texture;
        }

        public static Texture2D Empty() => new Texture2D(1, 1, TextureFormat.ARGB32, false);

        public static Sprite TextureToSprite(Texture2D texture, Vector2 pivot) => Sprite.Create(texture,
            new Rect(0, 0, texture.width, texture.height),
            pivot);

        private static Material _uiDefaultMat
        {
            get
            {
                if (x_uiDefaultMat == null)
                {
                    x_uiDefaultMat = ModInterface.Assets.GetInternalAsset<Material>("UIDefault");
                }
                return x_uiDefaultMat;
            }
        }
        private static Material x_uiDefaultMat;

        public static Texture2D RenderSpriteToTexture(Sprite sprite, bool readOnly)
        {
            var mesh = new Mesh
            {
                bounds = sprite.bounds,
                vertices = sprite.vertices.Select(v => new Vector3(v.x, v.y, 0)).ToArray(),
                normals = Enumerable.Repeat(Vector3.back, sprite.vertices.Length).ToArray(),
                uv = sprite.uv,
                triangles = sprite.triangles.Select(t => (int)t).ToArray()
            };

            int width = (int)sprite.rect.width;
            int height = (int)sprite.rect.height;

            var renderTexture = RenderTexture.GetTemporary(width, height);
            var old = RenderTexture.active;
            RenderTexture.active = renderTexture;

            GL.Clear(true, true, Color.clear);

            var mat = _uiDefaultMat;
            mat.mainTexture = sprite.texture;

            // Center the sprite based on its pivot within texture space
            var translation = new Vector3(
                width * 0.5f - sprite.pivot.x,
                height * 0.5f - sprite.pivot.y,
                0f
            );
            var matrix = Matrix4x4.TRS(translation, Quaternion.identity, Vector3.one);

            Graphics.DrawMeshNow(mesh, matrix);

            var texture = new Texture2D(width, height, sprite.texture.format, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply(false, readOnly);

            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(renderTexture);

            return texture;
        }

        public static Texture2D Duplicate(Texture2D source)
        {
            var dupe = new Texture2D(source.width, source.height, source.format, false);
            dupe.SetPixels(source.GetPixels());
            dupe.wrapMode = source.wrapMode;
            dupe.filterMode = source.filterMode;
            dupe.Apply();
            return dupe;
        }

        /// <summary>
        /// Computes a uniform scale vector that fits <paramref name="sourceSize"/> inside <paramref name="bounds"/> while preserving aspect ratio.
        /// </summary>
        public static Vector2 KeepRatioScale(Vector2 sourceSize, Vector2 bounds)
        {
            var ratio = bounds / sourceSize;
            var min = Mathf.Min(ratio.x, ratio.y);
            return new Vector2(min, min);
        }

        /// <summary>
        /// Wraps an <see cref="ITextureInfo"/> with a <see cref="TextureInfoRender"/> (when steps are provided) and <see cref="TextureInfoCache"/>, returning a <see cref="SpriteInfoTexture"/>.
        /// </summary>
        public static SpriteInfoTexture CreateCachedSpriteInfo(
            string cachePath,
            ITextureInfo source,
            bool readOnly = true,
            params ITextureRenderStep[] steps)
        {
            var textureInfo = steps != null && steps.Length > 0
                ? new TextureInfoRender(source, false, steps)
                : source;

            return new SpriteInfoTexture(new TextureInfoCache(cachePath, textureInfo, readOnly));
        }

        /// <summary>
        /// Builds a standard cellphone head sprite info (138x126 bounds with cellphone outline) cached to <paramref name="cachePath"/>.
        /// </summary>
        public static SpriteInfoTexture CreateCellphoneHeadSpriteInfo(
            ITextureInfo source,
            string cachePath,
            Vector2 sourceSize,
            int extraPadding = 10,
            Vector2? targetBounds = null)
        {
            var bounds = targetBounds ?? new Vector2(138f, 126f);
            var diff = (int)(Mathf.Abs(sourceSize.x - sourceSize.y) / 2f);
            var padding = sourceSize.x > sourceSize.y
                ? new Vector2(0f, diff + extraPadding)
                : new Vector2(diff + extraPadding, 0f);

            var scale = KeepRatioScale(sourceSize, bounds);

            return CreateCachedSpriteInfo(
                cachePath,
                source,
                true,
                new TextureRsScale(scale),
                new TextureRsPad((int)(padding.x * scale.x) + 5, (int)(padding.y * scale.y) + 5),
                new TextureRsCellphoneOutline());
        }

        /// <summary>
        /// Builds a standard cellphone mini-head sprite info (80x80 bounds with cellphone outline) cached to <paramref name="cachePath"/>.
        /// </summary>
        public static SpriteInfoTexture CreateCellphoneMiniHeadSpriteInfo(
            ITextureInfo source,
            string cachePath,
            Vector2 sourceSize,
            int extraPadding = 10,
            Vector2? targetBounds = null)
        {
            var bounds = targetBounds ?? new Vector2(80f, 80f);
            var diff = (int)(Mathf.Abs(sourceSize.x - sourceSize.y) / 2f);
            var padding = sourceSize.x > sourceSize.y
                ? new Vector2(0f, diff + extraPadding)
                : new Vector2(diff + extraPadding, 0f);

            var scale = KeepRatioScale(sourceSize, bounds);

            return CreateCachedSpriteInfo(
                cachePath,
                source,
                true,
                new TextureRsScale(scale),
                new TextureRsPad((int)(padding.x * scale.x) + 4, (int)(padding.y * scale.y) + 4),
                new TextureRsCellphoneOutline(3f, 0f, 1f));
        }

        /// <summary>
        /// Builds a standard cellphone portrait sprite info (214x270 bounds with bottom trim and cellphone outline) cached to <paramref name="cachePath"/>.
        /// </summary>
        public static SpriteInfoTexture CreateCellphonePortraitSpriteInfo(
            ITextureInfo source,
            string cachePath,
            Vector2 sourceSize,
            float bottomTrimRatio = 0.1f,
            Vector2? targetBounds = null)
        {
            var bounds = targetBounds ?? new Vector2(214f, 270f);
            var trimAmount = sourceSize.y * bottomTrimRatio;
            var scale = KeepRatioScale(new Vector2(sourceSize.x, sourceSize.y - trimAmount), bounds);
            trimAmount *= scale.y;

            return CreateCachedSpriteInfo(
                cachePath,
                source,
                true,
                new TextureRsScale(scale),
                new TextureRsPad(0, 0, 0, (int)-trimAmount),
                new TextureRsPad(8),
                new TextureRsCellphoneOutline());
        }

        /// <summary>
        /// Creates standard render steps for a photo gallery thumbnail (scaled to fit, white border, transparent outer padding).
        /// </summary>
        public static ITextureRenderStep[] CreatePhotoThumbnailSteps(
            float nativeWidth,
            float nativeHeight,
            int thumbWidth = 301,
            int thumbHeight = 171,
            int borderSize = 3,
            int outerPadding = 7)
        {
            var ratio = Mathf.Min(thumbWidth / nativeWidth, thumbHeight / nativeHeight);
            return
            [
                new TextureRsScale(new Vector2(ratio, ratio)),
                new TextureRsPad(borderSize, Color.white),
                new TextureRsPad(outerPadding),
            ];
        }

        /// <summary>
        /// Builds a cached photo thumbnail <see cref="SpriteInfoTexture"/> using <see cref="CreatePhotoThumbnailSteps"/>.
        /// </summary>
        public static SpriteInfoTexture CreatePhotoThumbnailSpriteInfo(
            ITextureInfo source,
            string cachePath,
            float nativeWidth,
            float nativeHeight,
            int thumbWidth = 301,
            int thumbHeight = 171,
            int borderSize = 3,
            int outerPadding = 7)
        {
            return CreateCachedSpriteInfo(
                cachePath,
                source,
                true,
                CreatePhotoThumbnailSteps(nativeWidth, nativeHeight, thumbWidth, thumbHeight, borderSize, outerPadding));
        }
    }
}
