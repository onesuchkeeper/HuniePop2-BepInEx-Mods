using System.Linq;
using UnityEngine;
using Hp2BaseMod;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiAppFinderSlot))]
internal sealed partial class UiAppFinderSlotHandler : FinderSlotUiHandler
{
    // show hub girl even if not met
    public override bool Claim(UiAppFinderSlot slot, bool settled)
        => slot.locationDefinition.ModId() == LocationId.HotelRoom;

    public override void Populated(UiAppFinderSlot slot, bool settled)
    {
        var pairs = Game.Persistence.playerFile.finderSlots.Select(x => x.girlPairDefinition).Append(Game.Session.Location.currentGirlPair);

        if (pairs.Any(x => x != null && x.GetExpansion().ContainsGirl(Game.Session.Hub.hubGirlDefinition)))
        {
            slot.headSlotLeft.Populate(null);
        }
        else
        {
            slot.headSlotLeft.itemIcon.color = Color.white;
        }
    }
}
