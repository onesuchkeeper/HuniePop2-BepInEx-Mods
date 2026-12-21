using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.JsonData.Common;

public class LogicBundleJson
{
    public List<LogicConditionJson> Conditions { get; set; } = new();
    public List<LogicActionJson> Actions { get; set; } = new();

    public LogicBundleJson() { }

    public static LogicBundleJson FromDefinition(LogicBundle def, ModData modData = null)
    {
        if (def == null) return null;
        return new LogicBundleJson
        {
            Conditions = def.conditions?.Select(c => LogicConditionJson.FromDefinition(c, modData)).Where(x => x != null).ToList()
                ?? new List<LogicConditionJson>(),
            Actions = def.actions?.Select(a => LogicActionJson.FromDefinition(a, modData)).Where(x => x != null).ToList()
                ?? new List<LogicActionJson>()
        };
    }

    public IGameDefinitionInfo<LogicBundle> ToInfo() => new LogicBundleInfo
    {
        Conditions = Conditions?.Select(c => c?.ToInfo()).Where(x => x != null).ToList(),
        Actions = Actions?.Select(a => a?.ToInfo()).Where(x => x != null).ToList()
    };
}
