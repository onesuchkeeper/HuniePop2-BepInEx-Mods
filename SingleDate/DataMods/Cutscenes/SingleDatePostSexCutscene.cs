using System.Collections.Generic;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
namespace SingleDate;

/// <summary>
/// The cutscene (<see cref="CutsceneIds.PostSex"/>) after the sex date: a moan line, her date success line, then a
/// short wait.
/// </summary>
[DataMod(typeof(CutsceneDefinition))]
public sealed class SingleDatePostSexCutscene : CutsceneDataMod
{
    /// <summary>Initializes the cutscene, replacing the pair's post sex cutscene.</summary>
    public SingleDatePostSexCutscene() : base(CutsceneIds.PostSex, InsertStyle.replace)
    {
        Name = "SingleDate_PostSex";
        CleanUpType = CutsceneCleanUpType.NONE;
        Steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>()
        {
            //moan 
            CutsceneStepUtility.MakeDialogTriggerInfo(Hp2BaseMod.DialogTriggerId.SexMoans1).TargetOrientation(DollOrientationType.RIGHT),
            CutsceneStepUtility.MakeDialogTriggerInfo(Hp2BaseMod.DialogTriggerId.DateSuccess).TargetOrientation(DollOrientationType.RIGHT),
            CutsceneStepUtility.MakeWaitInfo(0.5f),
        };
    }
}
