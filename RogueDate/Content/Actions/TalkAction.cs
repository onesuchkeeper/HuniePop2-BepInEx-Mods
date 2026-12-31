using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Modding;
using RogueDate.Systems;
using RogueDate.UI;

namespace RogueDate.Content.Actions;

/// <summary>
/// Round action: Talk with either girl at the location to level up her favorite affection token stat.
/// </summary>
public sealed class TalkAction : IRogueAction
{
    public RelativeId Id => Ids.Actions.Talk;
    public int Order => 1;

    public IEnumerable<RogueActionChoice> GetChoices(RogueActionContext context)
    {
        var shareFavorites = RogueQuestionHelper.HasFavoritesInCommon(context.LeftGirlDef, context.RightGirlDef);

        yield return BuildGirlTalkChoice(
            context,
            isRightGirl: false,
            context.LeftGirlDef,
            context.LeftMeta,
            shareFavorites,
            "ActTalkL",
            RogueBubbleVisual.TalkLeft);

        yield return BuildGirlTalkChoice(
            context,
            isRightGirl: true,
            context.RightGirlDef,
            context.RightMeta,
            shareFavorites,
            "ActTalkR",
            RogueBubbleVisual.TalkRight);
    }

    private static RogueActionChoice BuildGirlTalkChoice(
        RogueActionContext context,
        bool isRightGirl,
        GirlDefinition girlDef,
        RogueGirlMetadata meta,
        bool shareFavorites,
        string key,
        RogueBubbleVisual visual)
    {
        var favId = meta?.FavoriteTokenId ?? PuzzleAffectionId.Talent;
        var talkGain = RogueRunManager.GetTokenStatGain(
            context.Run,
            Ids.StatGainSources.Talk,
            favId,
            meta?.GirlId ?? RelativeId.Default,
            1);
        var favStat = RogueShopGenerator.GetTokenDisplayName(favId);
        var canTalk = (girlDef?.herQuestions != null && girlDef.herQuestions.Count > 0) || shareFavorites;

        return new RogueActionChoice
        {
            Key = key,
            Label = "Talk",
            Tooltip = shareFavorites
                ? $"Talk with {meta?.Name}\nAnswer Question (+{talkGain} {favStat} Lv)"
                : $"Talk with {meta?.Name}\nHer Question (+{talkGain} {favStat} Lv)",
            Visual = visual,
            IsAvailable = canTalk,
            Execute = exec =>
            {
                exec.SetCutscenePlaying(true);
                RogueQuestionHelper.PlayTalkQuestion(exec.Run, isRightGirl, exec.LeftGirlDef, exec.RightGirlDef, _ =>
                {
                    exec.SetCutscenePlaying(false);
                    exec.ProceedToShop();
                });
            }
        };
    }
}
