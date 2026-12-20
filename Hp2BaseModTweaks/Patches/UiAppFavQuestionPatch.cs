using Hp2BaseMod;
using Hp2BaseMod.Extension;

namespace Hp2BaseModTweaks;

[UiHandler(typeof(UiAppFavAnswer))]
internal sealed partial class UiAppFavAnswerHandler : FavAnswerUiHandler
{
    public override void PrePopulate(FavAnswerPopulateArgs args)
    {
        var __instance = args.Instance;
        var playerFileGirl = args.PlayerFileGirl;
        var otherFileGirl = args.OtherFileGirl;
        var questionDef = __instance.GetFavQuestionDefinition();
        var questionId = ModInterface.Data.GetDataId(GameDataType.Question, questionDef.id);
        var questionDefExp = questionDef.GetExpansion();
        var girlDef = playerFileGirl.girlDefinition;
        var girlDefExp = girlDef.GetExpansion();

        var learnedAnswer = playerFileGirl.learnedFavs.Contains(questionDef.id);

        if (!girlDefExp.FavQuestionIdToAnswerId.TryGetValue(questionId, out var girlFavoriteAnswer))
        {
            __instance.textLabel.text = $"<color=#FF0000FF>{questionId} - {questionDef.questionName}</color>";
            args.Cancel = true;
            return;
        }

        bool isCommonAnswer = learnedAnswer
            && otherFileGirl != null
            && otherFileGirl.learnedFavs.Contains(questionDef.id);

        if (isCommonAnswer)
        {
            var otherExp = otherFileGirl.girlDefinition.GetExpansion();
            if (otherExp.FavQuestionIdToAnswerId.TryGetValue(questionId, out var otherFavAnswer))
            {
                isCommonAnswer = girlFavoriteAnswer == otherFavAnswer;
            }
            else
            {
                isCommonAnswer = false;
            }
        }

        string text = "<color=#85F7FF" + (learnedAnswer ? "FF" : "40") + ">•  ";

        if (Game.Session.Location.currentGirlPair != null
            && Game.Session.Location.currentGirlPair.HasGirlDef(playerFileGirl.girlDefinition))
        {
            text = "";
            __instance.textLabel.color = ColorUtils.ColorAlpha(__instance.textLabel.color, 0f);
            __instance.favStar.color = ColorUtils.ColorAlpha(__instance.favStar.color, 0f);
        }
        else if (learnedAnswer)
        {
            string text2 = questionDefExp.GetAnswer(questionDef, girlFavoriteAnswer);
            if (text2.Contains("/"))
            {
                text2 = text2.Split('/')[(Game.Persistence.playerFile.settingGender == SettingGender.FEMALE) ? 1 : 0];
            }
            text = text + questionDef.questionName + ":</color> " + text2;
            __instance.textLabel.color = ColorUtils.ColorAlpha(__instance.textLabel.color, 1f);
            __instance.favStar.color = ColorUtils.ColorAlpha(__instance.favStar.color, (!isCommonAnswer) ? 0 : 1);
        }
        else
        {
            text += "</color> ";
            __instance.textLabel.color = ColorUtils.ColorAlpha(__instance.textLabel.color, 0.25f);
            __instance.favStar.color = ColorUtils.ColorAlpha(__instance.favStar.color, 0f);
        }
        __instance.textLabel.text = text;

        args.Cancel = true;
    }
}
