using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiStatusPortrait))]
internal sealed partial class UiStatusPortraitHandler : StatusPortraitUiHandler
{
    public override void Populate(UiStatusPortrait portrait)
        => SpriteUtility.ResizeRectToSpriteAspect(portrait.portraitImage);
}