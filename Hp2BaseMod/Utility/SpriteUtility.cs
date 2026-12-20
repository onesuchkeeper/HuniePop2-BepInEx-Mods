using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod.Utility;

/// <summary>
/// Helpers for configuring Unity UI <see cref="Image"/> components for modded sprites.
/// </summary>
public static class SpriteUtility
{
    /// <summary>
    /// Configures sprite mesh and optional aspect-ratio settings on an <see cref="Image"/>.
    /// When <paramref name="preserveAspect"/> is null, the image's existing <see cref="Image.preserveAspect"/> setting is left unchanged.
    /// </summary>
    /// <param name="image">The UI image to configure.</param>
    /// <param name="preserveAspect">Optional value for <see cref="Image.preserveAspect"/>.</param>
    /// <param name="useSpriteMesh">Whether to render using the sprite's mesh.</param>
    public static void ConfigureModdedImage(Image image, bool? preserveAspect = null, bool useSpriteMesh = true)
    {
        if (image == null) return;

        image.useSpriteMesh = useSpriteMesh;
        if (preserveAspect.HasValue)
        {
            image.preserveAspect = preserveAspect.Value;
        }
    }

    /// <summary>
    /// Adjusts an <see cref="Image"/>'s width to match its current sprite's aspect ratio while keeping its height unchanged.
    /// </summary>
    /// <param name="image">The UI image whose <see cref="RectTransform"/> will be resized.</param>
    public static void ResizeRectToSpriteAspect(Image image)
    {
        if (image == null || image.sprite == null) return;

        var rect = image.sprite.rect;
        if (rect.height <= 0f) return;

        var ratio = rect.width / rect.height;
        var oldSize = image.rectTransform.sizeDelta;
        image.rectTransform.sizeDelta = new Vector2(oldSize.y * ratio, oldSize.y);
    }
}
