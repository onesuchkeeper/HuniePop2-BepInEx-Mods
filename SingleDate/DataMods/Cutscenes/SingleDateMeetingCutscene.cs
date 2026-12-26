using System.Collections.Generic;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
namespace SingleDate;

/// <summary>
/// The cutscene (<see cref="CutsceneIds.Meeting"/>) for meeting the girl on a single date: she greets the player.
/// </summary>
[DataMod(typeof(CutsceneDefinition))]
public sealed class SingleDateMeetingCutscene : CutsceneDataMod
{
    /// <summary>Initializes the cutscene. It replaces the pair's meeting cutscene, and doesn't clean anything up afterwards.</summary>
    public SingleDateMeetingCutscene() : base(CutsceneIds.Meeting, InsertStyle.replace)
    {
        Name = "SingleDate_Meeting";
        CleanUpType = CutsceneCleanUpType.NONE;
        Steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>()
        {
            // The right (and only) girl says her afternoon greeting.
            CutsceneStepUtility.MakeDialogTriggerInfo(Hp2BaseMod.DialogTriggerId.GreetingAfternoon).TargetOrientation(DollOrientationType.RIGHT),
        };
    }
}
