using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Cutscenes;

public class DialogLineJson
{
    public string DialogText { get; set; }
    public AudioClipJson AudioClip { get; set; }
    public bool? Yuri { get; set; }
    public string YuriDialogText { get; set; }
    public AudioClipJson YuriAudioClip { get; set; }
    public DialogLineExpressionJson StartExpression { get; set; }
    public List<DialogLineExpressionJson> Expressions { get; set; }
    public DialogLineExpressionJson EndExpression { get; set; }

    public DialogLineJson() { }

    public static DialogLineJson FromDefinition(DialogLine def)
    {
        if (def == null) return null;

        return new DialogLineJson
        {
            DialogText = def.dialogText,
            AudioClip = AudioClipJson.FromUnity(def.audioClip),
            Yuri = def.yuri,
            YuriDialogText = def.yuriDialogText,
            YuriAudioClip = AudioClipJson.FromUnity(def.yuriAudioClip),
            StartExpression = DialogLineExpressionJson.FromDefinition(def.startExpression),
            Expressions = def.expressions?
                .Where(e => e != null)
                .Select(DialogLineExpressionJson.FromDefinition)
                .OrderBy(e => e.PercentRead)
                .ToList(),
            EndExpression = DialogLineExpressionJson.FromDefinition(def.endExpression)
        };
    }

    public DialogLineDataMod ToDataMod(RelativeId id, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        return new DialogLineDataMod(id, insertStyle, priority)
        {
            DialogText = DialogText,
            AudioClipInfo = AudioClip?.ToInfo(),
            Yuri = Yuri,
            YuriDialogText = YuriDialogText,
            YuriAudioClipInfo = YuriAudioClip?.ToInfo(),
            StartExpression = StartExpression?.ToDefinition(),
            Expressions = Expressions?
                .Where(e => e != null)
                .OrderBy(e => e.PercentRead)
                .Select(e => e.ToDefinition())
                .ToList(),
            EndExpression = EndExpression?.ToDefinition()
        };
    }
}
