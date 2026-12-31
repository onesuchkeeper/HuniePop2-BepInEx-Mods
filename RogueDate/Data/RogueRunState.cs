using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Ids;
using RogueDate.Modding;

namespace RogueDate.Data;

/// <summary>
/// Serializable key-value pair for RelativeId -> int maps so DataSerializer remaps source IDs safely.
/// </summary>
[Serializable]
public sealed class RogueIdValue
{
    public RelativeId Id { get; set; }
    public int Value { get; set; }
}

/// <summary>
/// Serializable unordered pair of girl IDs so DataSerializer remaps both RelativeIds across loads.
/// </summary>
[Serializable]
public sealed class RoguePairKey
{
    public RelativeId GirlA { get; set; }
    public RelativeId GirlB { get; set; }

    public bool Matches(RelativeId a, RelativeId b)
        => (GirlA == a && GirlB == b) || (GirlA == b && GirlB == a);
}

/// <summary>
/// Temporary next-date buffs granted by immediate-use Food items in the shop.
/// </summary>
[Serializable]
public sealed class RogueNextDateModifiers
{
    public int BonusInDateMoves { get; set; }
    public bool EasyGoal { get; set; }
    public int StartingPassion { get; set; }
    public int StartingSentiment { get; set; }

    public void Reset()
    {
        BonusInDateMoves = 0;
        EasyGoal = false;
        StartingPassion = 0;
        StartingSentiment = 0;
    }
}

/// <summary>
/// Complete serializable state of an in-progress Rogue Date run.
/// </summary>
[Serializable]
public sealed class RogueRunState
{
    public int Seed { get; set; }
    public int RngStep { get; set; }
    public int RoundNumber { get; set; } = 1;
    public int CompletedDates { get; set; }
    public int ReserveMoves { get; set; }

    public RelativeId PhaseId { get; set; } = Phases.LocationSelect;
    public int SelectedOfferIndex { get; set; } = -1;
    public bool ActionTakenThisRound { get; set; }
    public bool PendingShopBonusRefresh { get; set; }

    public List<RelativeId> ActiveChallenges { get; set; } = new();
    public List<RelativeId> Relics { get; set; } = new();
    public List<RelativeId> PendingRelicChoices { get; set; } = new();
    public List<RogueIdValue> Currencies { get; set; } = new();
    public List<RogueIdValue> TokenStatLevels { get; set; } = new();
    public List<RogueGirlState> Girls { get; set; } = new();
    public List<RoguePairKey> WingedPairs { get; set; } = new();
    public List<RogueLocationOffer> CurrentOffers { get; set; } = new();

    public RogueShopState Shop { get; set; } = new();
    public RogueNextDateModifiers NextDateModifiers { get; set; } = new();

    public int RequiredWings => RogueBalanceConfig.GetRequiredWings(this);

    public bool CanChallengeBoss => WingedPairs.Count >= RequiredWings
        && ActiveGirlCount >= RogueBalanceConfig.MIN_GIRL_POOL_SIZE;

    public int ActiveGirlCount => Girls.Count(g => !g.Removed);

    public bool HasOddBossOpening => ActiveGirlCount % 2 != 0;

    public int RequiredGauntletPairs => ActiveGirlCount / 2;

    public bool HasChallenge(RelativeId challengeId)
        => challengeId != RelativeId.Default
        && ActiveChallenges != null
        && ActiveChallenges.Contains(challengeId);

    public bool HasRelic(RelativeId relicId)
        => relicId != RelativeId.Default
        && Relics != null
        && Relics.Contains(relicId);

    public bool TryAddRelic(RelativeId relicId)
    {
        if (relicId == RelativeId.Default || HasRelic(relicId)) return false;
        Relics.Add(relicId);
        return true;
    }

    public int GetShopDiscountPercent()
        => Math.Min(90, Math.Max(0, (Shop?.DiscountPercent ?? 0) + RogueModInterface.Relics.GetShopDiscountBonus(this)));

    public RogueLocationOffer SelectedOffer => SelectedOfferIndex >= 0 && SelectedOfferIndex < CurrentOffers.Count
        ? CurrentOffers[SelectedOfferIndex]
        : null;

    public RogueGirlState GetGirl(RelativeId girlId)
        => Girls.FirstOrDefault(g => g.GirlId == girlId);

    public IEnumerable<RogueGirlState> GetActiveGirls()
        => Girls.Where(g => !g.Removed);

    public int GetCurrency(RelativeId tokenAffectionId)
    {
        var entry = Currencies.FirstOrDefault(c => c.Id == tokenAffectionId);
        return entry?.Value ?? 0;
    }

    public void AddCurrency(RelativeId tokenAffectionId, int delta)
    {
        var entry = Currencies.FirstOrDefault(c => c.Id == tokenAffectionId);
        if (entry == null)
        {
            entry = new RogueIdValue { Id = tokenAffectionId, Value = 0 };
            Currencies.Add(entry);
        }

        entry.Value = Math.Max(0, entry.Value + delta);
    }

    public bool TrySpendCurrency(RelativeId tokenAffectionId, int amount)
    {
        if (amount < 0) return false;
        var current = GetCurrency(tokenAffectionId);
        if (current < amount) return false;
        AddCurrency(tokenAffectionId, -amount);
        return true;
    }

    public int GetTokenStatLevel(RelativeId tokenAffectionId)
    {
        var entry = TokenStatLevels.FirstOrDefault(t => t.Id == tokenAffectionId);
        return entry?.Value ?? 0;
    }

    public void AddTokenStatLevel(RelativeId tokenAffectionId, int delta)
    {
        var entry = TokenStatLevels.FirstOrDefault(t => t.Id == tokenAffectionId);
        if (entry == null)
        {
            entry = new RogueIdValue { Id = tokenAffectionId, Value = 0 };
            TokenStatLevels.Add(entry);
        }

        entry.Value = Math.Max(0, entry.Value + delta);
    }

    public bool HasWingsForPair(RelativeId a, RelativeId b)
    {
        for (var i = 0; i < WingedPairs.Count; i++)
        {
            if (WingedPairs[i].Matches(a, b)) return true;
        }
        return false;
    }

    public bool TryAwardWings(RelativeId a, RelativeId b)
    {
        if (HasWingsForPair(a, b)) return false;
        WingedPairs.Add(new RoguePairKey { GirlA = a, GirlB = b });
        return true;
    }

    public Random CreateStepRng()
    {
        var step = RngStep++;
        unchecked
        {
            return new Random((Seed * 397) ^ step);
        }
    }

    public void Clean()
    {
        if (PhaseId == RelativeId.Default)
        {
            PhaseId = Phases.LocationSelect;
        }

        ActiveChallenges ??= new List<RelativeId>();
        Relics ??= new List<RelativeId>();
        PendingRelicChoices ??= new List<RelativeId>();
        Currencies ??= new List<RogueIdValue>();
        TokenStatLevels ??= new List<RogueIdValue>();
        Girls ??= new List<RogueGirlState>();
        WingedPairs ??= new List<RoguePairKey>();
        CurrentOffers ??= new List<RogueLocationOffer>();
        Shop ??= new RogueShopState();
        Shop.Clean();
        NextDateModifiers ??= new RogueNextDateModifiers();

        foreach (var girl in Girls)
        {
            girl?.Clean();
        }
    }
}
