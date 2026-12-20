using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiAppPairSlot))]
internal sealed partial class UiAppPairSlotHandler : PairSlotUiHandler
{
    public override void Start(UiAppPairSlot slot)
    {
        SpriteUtility.ConfigureModdedImage(slot.girlHeadOne, preserveAspect: true);
        SpriteUtility.ConfigureModdedImage(slot.girlHeadTwo, preserveAspect: true);
    }
}
