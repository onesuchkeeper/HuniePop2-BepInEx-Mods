using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiGirlSlot))]
internal sealed partial class UiGirlSlotHandler : GirlSlotUiHandler
{
    public override void Populated(UiGirlSlot slot)
        => SpriteUtility.ResizeRectToSpriteAspect(slot.portraitImage);
}