using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.JsonData.Cutscenes;

public class CutsceneBranchJson
{
    public RelativeId? CutsceneDefinitionId { get; set; }
    public List<LogicConditionJson> Conditions { get; set; }
    public List<CutsceneStepJson> Steps { get; set; }

    public CutsceneBranchJson() { }

    public static CutsceneBranchJson FromDefinition(CutsceneBranchSubDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= ModInterface.Data;

        return new CutsceneBranchJson
        {
            CutsceneDefinitionId = def.cutsceneDefinition != null
                ? (modData != null ? modData.GetDataId(def.cutsceneDefinition) : new RelativeId(-1, def.cutsceneDefinition.id))
                : null,
            Conditions = def.conditions?.Select(c => LogicConditionJson.FromDefinition(c, modData)).ToList(),
            Steps = def.steps?.Select(s => CutsceneStepJson.FromDefinition(s, modData)).ToList()
        };
    }

    public IGameDefinitionInfo<CutsceneBranchSubDefinition> ToInfo() => new CutsceneBranchInfo
    {
        CutsceneDefinitionID = CutsceneDefinitionId,
        Conditions = Conditions?.Select(c => c.ToInfo()).ToList(),
        Steps = Steps?.Select(s => s.ToInfo()).ToList()
    };
}
