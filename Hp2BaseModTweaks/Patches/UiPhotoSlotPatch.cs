using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseModTweaks;
using UnityEngine;

[UiHandler(typeof(UiPhotoSlot))]
internal sealed partial class UiPhotoSlotHandler : PhotoSlotUiHandler
{
    public override void Awake(UiPhotoSlot slot)
    {
        slot.thumbnailImage.preserveAspect = true;
        slot.thumbnailImage.useSpriteMesh = true;
        slot.slotType = PhotoSlotType.NORMAL;
    }

    public override void Refresh(UiPhotoSlot slot, int thumbnailIndex)
    {
        var photoDef = slot.GetPhotoDefinition();

        if (photoDef != null)
        {
            //if no thumb for current photo mode, use next existing at a lower mode. If none use censored.
            var index = Game.Persistence.playerData.uncensored ? thumbnailIndex : 0;

            var sprite = photoDef.GetThumbnailImage(index);
            while (sprite == null && index != 0)
            {
                index--;
                sprite = photoDef.GetThumbnailImage(index);
            }

            slot.thumbnailImage.sprite = sprite ?? UiPrefabs.CensoredThumb;
        }
        else
        {
            slot.thumbnailImage.sprite = ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_PhotoAlbumSlot);
        }
    }
}
