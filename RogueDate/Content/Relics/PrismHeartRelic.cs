using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Modding;

namespace RogueDate.Content.Relics;

/// <summary>
/// Relic: Enables Neutral Prism affection tokens during Rogue Date puzzles and grants bonus Passion on match.
/// </summary>
public sealed class PrismHeartRelic : RogueRelicBase
{
    public override RelativeId Id => Ids.Relics.PrismHeart;
    public override string Name => "Prism Heart";
    public override string Category => "Neutral Token";
    public override string ShortBadge => "PR";
    public override string Description => "Adds Neutral Prism affection tokens (never anyone's favorite or least favorite) that grant +35% Affection and +2 Passion when matched.";
    public override uint BadgeColorRgba => 0xC8A0FFFF;

    public override void Subscribe(RogueEventSubscription events)
    {
        events.QueryTokenCanSpawn += OnQueryTokenCanSpawn;
        events.PostMatchReward += OnPostMatchReward;
    }

    private static void OnQueryTokenCanSpawn(RogueTokenSpawnArgs e)
    {
        if (e != null && e.TokenId == Ids.Tokens.NeutralPrism)
        {
            e.Allowed = true;
        }
    }

    private static void OnPostMatchReward(RoguePuzzleMatchArgs e)
    {
        var rewards = e?.MatchArgs?.Rewards;
        if (rewards == null) return;

        var matchedPrism = false;
        for (var i = 0; i < rewards.Count; i++)
        {
            var res = rewards[i].Reward?.TokenDefinition?.PuzzleResource;
            if (res != null && res.Id == Ids.PuzzleResources.NeutralAffection)
            {
                matchedPrism = true;
                break;
            }
        }

        if (matchedPrism)
        {
            var statusExp = Game.Session?.Puzzle?.puzzleStatus?.GetExpansion();
            statusExp?.AddResourceValue(
                PuzzleResourceId.Passion,
                RogueBalanceConfig.PRISM_BONUS_PASSION,
                e.MatchArgs.StatusGirl?.altGirl ?? true);
        }
    }
}
