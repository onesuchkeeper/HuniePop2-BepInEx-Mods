using Hp2BaseMod;
using Hp2BaseMod.Extension;
using RogueDate.Ids;

namespace RogueDate;

[UiHandler(typeof(UiAppSaveFile))]
internal sealed partial class UiAppSaveFileHandler : SaveFileSlotUiHandler
{
    public override bool Claim(UiAppSaveFile slot)
    {
        var playerFile = slot?.playerFile;
        return playerFile != null
            && playerFile.started
            && playerFile.locationDefinition != null
            && playerFile.locationDefinition.ModId() == Locations.Holodeck;
    }

    public override void Refresh(UiAppSaveFile slot)
    {
        var celesteName = ModInterface.GameData?.GetGirl(ExternalIds.Celeste)?.girlName ?? "Celeste";
        slot.bitPair.Populate(celesteName, false);
    }
}
