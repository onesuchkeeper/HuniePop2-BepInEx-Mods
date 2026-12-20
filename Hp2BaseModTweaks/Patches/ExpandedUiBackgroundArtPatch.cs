using Hp2BaseMod;
using UnityEngine;
using UnityEngine.UI;

[UiHandler(typeof(UiBackgroundBlur))]
public partial class UiBackgroundBlurUiHandler : BackgroundBlurUiHandler
{
    public override void Start(UiBackgroundBlur blur)
    {
        blur.image.type = Image.Type.Simple;
        blur.image.useSpriteMesh = true;
        blur.image.preserveAspect = false;
    }
}

[UiHandler(typeof(UiBackgroundArt))]
public partial class UiBackgroundArtUiHandler : BackgroundArtUiHandler
{
    private Vector2 _bgRectSizeDelta;

    public override void Start(UiBackgroundArt bg)
    {
        _core.image.type = Image.Type.Simple;
        _core.image.useSpriteMesh = true;
        _core.image.preserveAspect = false;
        _bgRectSizeDelta = _core.image.rectTransform.sizeDelta;
    }

    public override void Refresh(UiBackgroundArt bg)
    {
        var image = _core.image;
        var sprite = image.sprite;
        if (sprite == null) return;

        float spriteWidth = sprite.rect.width;
        float spriteHeight = sprite.rect.height;

        float rectWidth = _bgRectSizeDelta.x;
        float rectHeight = _bgRectSizeDelta.y;

        float spriteRatio = spriteWidth / spriteHeight;
        float rectRatio = rectWidth / rectHeight;

        Vector2 size;

        if (rectRatio > spriteRatio)
        {
            size.x = rectWidth;
            size.y = rectWidth / spriteRatio;
        }
        else
        {
            size.y = rectHeight;
            size.x = rectHeight * spriteRatio;
        }

        image.rectTransform.sizeDelta = size;
    }
}
