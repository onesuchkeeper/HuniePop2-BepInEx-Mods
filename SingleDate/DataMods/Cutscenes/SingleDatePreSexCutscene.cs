using System.Collections.Generic;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
namespace SingleDate;

/// <summary>
/// The cutscene (<see cref="CutsceneIds.PreSex"/>) before the sex date. Currently only the girl's moan line.
/// </summary>
[DataMod(typeof(CutsceneDefinition))]
public sealed class SingleDatePreSexCutscene : CutsceneDataMod
{
    /// <summary>Initializes the cutscene, replacing the pair's pre sex cutscene.</summary>
    public SingleDatePreSexCutscene() : base(CutsceneIds.PreSex, InsertStyle.replace)
    {
        Name = "SingleDate_PreSex";
        CleanUpType = CutsceneCleanUpType.NONE;
        Steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>()
        {
            //moan
            CutsceneStepUtility.MakeDialogTriggerInfo(Hp2BaseMod.DialogTriggerId.SexMoans1).TargetOrientation(DollOrientationType.RIGHT),
        };
    }
}
