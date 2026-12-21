using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.JsonData.Cutscenes;

public class CutsceneDialogOptionJson
{
    public string DialogOptionText { get; set; }
    public string YuriDialogOptionText { get; set; }
    public bool? Yuri { get; set; }
    public List<CutsceneStepJson> Steps { get; set; }

    public CutsceneDialogOptionJson() { }

    public static CutsceneDialogOptionJson FromDefinition(CutsceneDialogOptionSubDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= ModInterface.Data;

        return new CutsceneDialogOptionJson
        {
            DialogOptionText = def.dialogOptionText,
            YuriDialogOptionText = def.yuriDialogOptionText,
            Yuri = def.yuri,
            Steps = def.steps?.Select(s => CutsceneStepJson.FromDefinition(s, modData)).ToList()
        };
    }

    public IGameDefinitionInfo<CutsceneDialogOptionSubDefinition> ToInfo() => new CutsceneDialogOptionInfo
    {
        DialogOptionText = DialogOptionText,
        YuriDialogOptionText = YuriDialogOptionText,
        Yuri = Yuri,
        Steps = Steps?.Select(s => s.ToInfo()).ToList()
    };
}
