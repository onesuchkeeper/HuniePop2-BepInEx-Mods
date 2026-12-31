using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Patches;

namespace RogueDate;

[UiHandler(typeof(UiAppSaveFile))]
internal sealed partial class UiAppSaveFileHandler : SaveFileSlotUiHandler
{
    public override bool Claim(UiAppSaveFile slot)
        => slot != null && slot.playerFile != null;

    public override void Refresh(UiAppSaveFile slot)
    {
        if (slot == null) return;

        if (slot.playerFile != null
            && slot.playerFile.started
            && slot.playerFile.locationDefinition != null
            && slot.playerFile.locationDefinition.ModId() == Locations.Holodeck)
        {
            var slotIdx = Game.Persistence?.playerData?.files?.IndexOf(slot.playerFile) ?? -1;
            if (slotIdx >= 0)
            {
                var profile = RogueSaveManager.SaveData.GetOrCreateProfile(slotIdx);
                if (profile.ActiveRun != null)
                {
                    slot.bitPair.Populate($"Rogue Date (R{profile.ActiveRun.RoundNumber})", false);
                }
                else
                {
                    var celesteName = ModInterface.GameData?.GetGirl(ExternalIds.Celeste)?.girlName ?? "Celeste";
                    slot.bitPair.Populate(celesteName, false);
                }
            }
            else
            {
                var celesteName = ModInterface.GameData?.GetGirl(ExternalIds.Celeste)?.girlName ?? "Celeste";
                slot.bitPair.Populate(celesteName, false);
            }
        }

        UiAppSaveFileRogueButtonPatch.RefreshSlotButton(slot);
    }
}
