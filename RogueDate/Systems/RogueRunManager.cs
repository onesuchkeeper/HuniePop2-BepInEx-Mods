using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;

namespace RogueDate.Systems;

/// <summary>
/// Result of completing a non-boss date inside a Rogue Date run.
/// </summary>
public sealed class RogueDateOutcome
{
    public bool AwardedWings { get; set; }
    public List<RelativeId> BonkRemovedGirls { get; } = new();
    public bool CanChooseSoloRemoval { get; set; }
    public RelativeId NextPhaseId { get; set; } = RelativeId.Default;
}

/// <summary>
/// Coordinates all pure state transitions for a Rogue Date run.
/// </summary>
public static class RogueRunManager
{
    public static int ResolveSeedFromString(string seedText, int? fallbackSeed = null)
    {
        if (string.IsNullOrWhiteSpace(seedText))
        {
            var fb = fallbackSeed ?? Environment.TickCount;
            return fb == int.MinValue ? 0 : fb;
        }

        var trimmed = seedText.Trim();
        if (int.TryParse(trimmed, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed == int.MinValue ? 0 : parsed;
        }

        // Deterministic FNV-1a masked to non-negative 31-bit int so Random(seed) never hits Int32.MinValue.
        unchecked
        {
            var hash = 2166136261u;
            for (var i = 0; i < trimmed.Length; i++)
            {
                hash ^= trimmed[i];
                hash *= 16777619u;
            }
            return (int)(hash & 0x7FFFFFFFu);
        }
    }

    public static RogueRunState StartNewRun(
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        IEnumerable<RelativeId> challenges = null,
        int? seed = null)
    {
        RogueModInterface.EnsureBuiltInRegistered();
        var challengeList = challenges?.Where(id => id != RelativeId.Default).Distinct().ToList() ?? new List<RelativeId>();
        var actualSeed = seed ?? Environment.TickCount;
        if (actualSeed == int.MinValue) actualSeed = 0;

        var run = new RogueRunState
        {
            Seed = actualSeed,
            RngStep = 0,
            RoundNumber = 1,
            CompletedDates = 0,
            ActiveChallenges = challengeList,
            PhaseId = Phases.LocationSelect
        };
        run.ReserveMoves = RogueBalanceConfig.GetStartingReserveMoves(run);

        foreach (var tokenId in RogueBalanceConfig.AllTokenAffectionIds)
        {
            run.Currencies.Add(new RogueIdValue { Id = tokenId, Value = RogueBalanceConfig.STARTING_CURRENCY_EACH });
            run.TokenStatLevels.Add(new RogueIdValue { Id = tokenId, Value = 0 });
        }

        foreach (var girl in catalog.Girls)
        {
            run.Girls.Add(new RogueGirlState
            {
                GirlId = girl.GirlId,
                RelationshipLevel = 0,
                UnlockedSlots = RogueBalanceConfig.INITIAL_UNLOCKED_SLOTS,
                BaggagePool = new List<RelativeId>(girl.BaggagePool)
            });
        }

        var rng = run.CreateStepRng();
        RogueShopGenerator.RestockShop(run, profile, catalog, rng);
        run.CurrentOffers = RoguePoolGenerator.GenerateRoundOffers(run, catalog, rng);

        if (profile != null)
        {
            profile.RunsAttempted++;
            profile.ActiveRun = run;
        }

        RogueModInterface.Events.NotifyRunStarted(new RogueRunLifecycleArgs(run, profile, catalog));
        return run;
    }

    public static bool SelectLocationOffer(RogueRunState run, int offerIndex)
    {
        if (run.PhaseId != Phases.LocationSelect) return false;
        if (offerIndex < 0 || offerIndex >= run.CurrentOffers.Count) return false;

        run.SelectedOfferIndex = offerIndex;
        run.ActionTakenThisRound = false;

        var offer = run.SelectedOffer;
        offer.RapLeftBaggageId = PickRandomLockedBaggage(run, offer.LeftGirlId);
        offer.RapRightBaggageId = PickRandomLockedBaggage(run, offer.RightGirlId);

        run.PhaseId = (offer.RapLeftBaggageId.HasValue || offer.RapRightBaggageId.HasValue)
            ? Phases.Rap
            : Phases.Actions;
        return true;
    }

    public static void ProceedFromShopToDateChoice(RogueRunState run)
    {
        if (run == null) return;
        run.PhaseId = Phases.DateChoice;
    }

    public static bool SelectDateMode(
        RogueRunState run,
        RelativeId dateTypeId,
        bool singleTargetIsRight = true,
        RelativeId? targetGirlId = null)
    {
        var offer = run?.SelectedOffer;
        if (offer == null) return false;
        if (!RogueModInterface.DateTypes.Contains(dateTypeId)) return false;

        offer.SelectedDateTypeId = dateTypeId;
        offer.SelectedTargetGirlId = targetGirlId ?? RelativeId.Default;
        offer.SingleTargetIsRight = singleTargetIsRight;
        return true;
    }

    public static RelativeId? PickRandomLockedBaggage(RogueRunState run, RelativeId girlId)
    {
        var girl = run.GetGirl(girlId);
        if (girl == null || !girl.CanRap) return null;

        var locked = girl.GetLockedBaggage();
        if (locked.Count == 0) return null;
        if (locked.Count == 1) return locked[0];

        var rng = run.CreateStepRng();
        return locked[rng.Next(locked.Count)];
    }

    public static bool ApplyRap(RogueRunState run, RelativeId girlId, RelativeId chosenBaggageId)
    {
        if (run.PhaseId != Phases.Rap) return false;
        var offer = run.SelectedOffer;
        if (offer == null) return false;

        RelativeId? offeredBaggage = null;
        if (girlId == offer.LeftGirlId) offeredBaggage = offer.RapLeftBaggageId;
        else if (girlId == offer.RightGirlId) offeredBaggage = offer.RapRightBaggageId;

        if (!offeredBaggage.HasValue || offeredBaggage.Value != chosenBaggageId) return false;

        var girl = run.GetGirl(girlId);
        if (girl == null || !girl.CanRap) return false;
        if (!girl.BaggagePool.Contains(chosenBaggageId) || girl.UnlockedBaggage.Contains(chosenBaggageId)) return false;

        girl.UnlockedBaggage.Add(chosenBaggageId);
        girl.UnlockedSlots = Math.Min(RogueBalanceConfig.MAX_UNLOCKED_SLOTS, girl.UnlockedSlots + 1);
        offer.RapLeftBaggageId = null;
        offer.RapRightBaggageId = null;
        run.PhaseId = Phases.Actions;
        return true;
    }

    public static bool ApplyRest(RogueRunState run)
    {
        if (run.PhaseId != Phases.Actions || run.ActionTakenThisRound) return false;
        run.ReserveMoves += RogueBalanceConfig.GetRestMoves(run);
        run.ActionTakenThisRound = true;
        RogueModInterface.Events.NotifyActionExecuted(new RogueActionExecutedArgs(run, Actions.Rest));
        return true;
    }

    public static bool ApplyTalk(
        RogueRunState run,
        RelativeId tokenAffectionId,
        bool answeredCorrectly,
        RelativeId? targetGirlId = null)
    {
        if (run.PhaseId != Phases.Actions || run.ActionTakenThisRound) return false;
        if (answeredCorrectly)
        {
            var gain = GetTokenStatGain(run, StatGainSources.Talk, tokenAffectionId, targetGirlId ?? RelativeId.Default, 1);
            run.AddTokenStatLevel(tokenAffectionId, gain);
        }
        run.ActionTakenThisRound = true;
        RogueModInterface.Events.NotifyActionExecuted(new RogueActionExecutedArgs(run, Actions.Talk));
        return true;
    }

    public static int GetTokenStatGain(
        RogueRunState run,
        RelativeId sourceId,
        RelativeId tokenAffectionId,
        RelativeId girlId,
        int baseGain)
    {
        var args = new RogueStatGainArgs(run, sourceId, tokenAffectionId, girlId, baseGain);
        RogueModInterface.Events.NotifyModifyTokenStatGain(args);
        return Math.Max(0, args.Gain);
    }

    public static void ProceedToShop(RogueRunState run, RogueProfileData profile, RogueGirlCatalog catalog)
    {
        var rng = run.CreateStepRng();
        var isBonusRefresh = run.PendingShopBonusRefresh;
        if (isBonusRefresh)
        {
            // Shopping Bag refreshes and discounts the shop as a bonus WITHOUT resetting the 3-date restock timer.
            var savedDatesUntilRestock = run.Shop.DatesUntilRestock;
            RogueShopGenerator.RestockShop(run, profile, catalog, rng);
            run.Shop.DatesUntilRestock = savedDatesUntilRestock;
            run.Shop.DiscountPercent = RogueBalanceConfig.SHOPPING_BAG_DISCOUNT_PERCENT;
            run.PendingShopBonusRefresh = false;
        }
        else
        {
            run.Shop.DiscountPercent = 0;
            RogueShopGenerator.RefreshRemovalCandidate(run, catalog, rng);
        }

        run.PhaseId = Phases.Shop;
        RogueModInterface.Events.NotifyShopRestocked(new RogueShopArgs(run, profile, catalog, isBonusRefresh));
    }

    public static bool PurchaseShopOffer(
        RogueRunState run,
        RogueGirlCatalog catalog,
        string offerId,
        RelativeId targetGirlId,
        int? replaceSlotIndex,
        out string error)
    {
        var offer = run.Shop.Stock.FirstOrDefault(o => o.OfferId == offerId);
        if (offer == null || offer.Sold)
        {
            error = "Shop item is not available.";
            return false;
        }

        var price = offer.GetEffectivePrice(run.GetShopDiscountPercent());
        if (run.GetCurrency(offer.CurrencyId) < price)
        {
            error = $"Not enough {RogueShopGenerator.GetTokenDisplayName(offer.CurrencyId)} currency.";
            return false;
        }

        var handler = RogueModInterface.ShopOfferHandlers.Get(offer.HandlerId);
        if (handler == null)
        {
            error = "No handler registered for this shop offer type.";
            return false;
        }

        var purchaseContext = new RogueShopPurchaseContext(
            run,
            catalog,
            offer,
            price,
            targetGirlId,
            replaceSlotIndex);

        if (!handler.TryPurchase(purchaseContext, out error))
        {
            return false;
        }

        RogueModInterface.Events.NotifyShopOfferPurchased(new RogueShopPurchaseEventArgs(run, offer, targetGirlId));
        return true;
    }

    public static bool PurchaseShopRemoval(
        RogueRunState run,
        RogueGirlCatalog catalog,
        out string error)
    {
        if (run.Shop.RemovalPurchased || !run.Shop.RemovalCandidateGirlId.HasValue)
        {
            error = "No girl removal offer available.";
            return false;
        }

        var girlId = run.Shop.RemovalCandidateGirlId.Value;
        if (!RogueWinnabilityGuard.CanRemoveGirl(run, catalog, girlId, out error))
        {
            return false;
        }

        var price = RogueBalanceConfig.ApplyDiscount(run.Shop.RemovalBasePrice, run.GetShopDiscountPercent());
        if (!run.TrySpendCurrency(run.Shop.RemovalCurrencyId, price))
        {
            error = $"Not enough {RogueShopGenerator.GetTokenDisplayName(run.Shop.RemovalCurrencyId)} currency.";
            return false;
        }

        RemoveGirlInternal(run, girlId);
        run.Shop.RemovalPurchased = true;
        error = string.Empty;
        return true;
    }

    public static bool TrySwapHeldItems(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlAId,
        int slotA,
        RelativeId girlBId,
        int slotB,
        out string error)
    {
        var girlA = run.GetGirl(girlAId);
        var girlB = run.GetGirl(girlBId);
        if (girlA == null || girlB == null || girlAId == girlBId)
        {
            error = "Invalid girls for swap.";
            return false;
        }

        if (slotA < 0 || slotA >= girlA.HeldItems.Count)
        {
            error = "Invalid source item slot.";
            return false;
        }

        var itemA = girlA.HeldItems[slotA];
        var passiveA = RogueModInterface.PassiveGifts.Get(itemA);
        if (passiveA != null && !passiveA.AllowSwap)
        {
            error = "Bound or pending-removal passive gifts cannot be swapped.";
            return false;
        }

        if (slotB >= 0 && slotB < girlB.HeldItems.Count)
        {
            var itemB = girlB.HeldItems[slotB];
            var passiveB = RogueModInterface.PassiveGifts.Get(itemB);
            if (passiveB != null && !passiveB.AllowSwap)
            {
                error = "Bound or pending-removal passive gifts cannot be swapped.";
                return false;
            }

            if (passiveA != null && !passiveA.CanEquip(run, catalog, girlBId, girlAId, out error))
            {
                return false;
            }
            if (passiveB != null && !passiveB.CanEquip(run, catalog, girlAId, girlBId, out error))
            {
                return false;
            }

            girlA.HeldItems[slotA] = itemB;
            girlB.HeldItems[slotB] = itemA;
            error = string.Empty;
            return true;
        }

        if (girlB.OpenSlotCount <= 0)
        {
            error = "Target girl has no open item slots.";
            return false;
        }

        if (passiveA != null && !passiveA.CanEquip(run, catalog, girlBId, girlAId, out error))
        {
            return false;
        }

        girlA.HeldItems.RemoveAt(slotA);
        girlB.HeldItems.Add(itemA);
        error = string.Empty;
        return true;
    }

    public static RogueDateOutcome CompleteDate(
        RogueRunState run,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        RelativeId dateTypeId,
        RelativeId leftGirlId,
        RelativeId rightGirlId,
        bool singleTargetIsRight,
        int remainingReserveMoves,
        RelativeId? selectedTargetGirlId = null)
    {
        run.ReserveMoves = Math.Max(0, remainingReserveMoves);
        run.CompletedDates++;
        run.NextDateModifiers.Reset();

        var dateType = RogueModInterface.DateTypes.Get(dateTypeId)
            ?? RogueModInterface.DateTypes.Get(DateTypes.Double);
        var completeCtx = new RogueDateCompleteContext(
            run,
            profile,
            catalog,
            run.SelectedOffer,
            leftGirlId,
            rightGirlId,
            singleTargetIsRight,
            selectedTargetGirlId);

        var outcome = dateType != null
            ? dateType.CompleteDate(completeCtx)
            : new RogueDateOutcome();

        // Apply deferred Bonk Hammer removals at round end
        foreach (var girl in run.Girls.Where(g => !g.Removed && g.PendingBonkRemoval).ToList())
        {
            girl.Removed = true;
            girl.PendingBonkRemoval = false;
            outcome.BonkRemovedGirls.Add(girl.GirlId);
        }

        // 3-date automatic shop restock cadence (unaffected by Shopping Bag bonus refresh)
        run.Shop.DatesUntilRestock--;
        if (run.Shop.DatesUntilRestock <= 0)
        {
            RogueShopGenerator.RestockShop(run, profile, catalog, run.CreateStepRng());
        }

        if (outcome.AwardedWings)
        {
            run.PendingRelicChoices = RogueModInterface.Relics.DrawChoices(run, run.CreateStepRng());
        }

        RogueModInterface.Events.NotifyDateCompleted(new RogueDateCompletedArgs(run, dateType, outcome));

        if (outcome.NextPhaseId != RelativeId.Default)
        {
            run.PhaseId = outcome.NextPhaseId;
        }
        else
        {
            AdvanceToNextRound(run, catalog);
        }

        return outcome;
    }

    internal static void NotifyPassiveDateCompleted(
        RogueRunState run,
        IReadOnlyList<RogueGirlState> datedGirls,
        RogueDateOutcome outcome)
    {
        var allPassives = RogueModInterface.PassiveGifts.All;
        for (var i = 0; i < allPassives.Count; i++)
        {
            allPassives[i].OnDateCompleted(run, datedGirls, outcome);
        }
    }

    public static bool ApplySoloRemovalAndAdvance(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId? girlToRemove,
        out string error)
    {
        if (girlToRemove.HasValue)
        {
            if (!RogueWinnabilityGuard.CanRemoveGirl(run, catalog, girlToRemove.Value, out error))
            {
                return false;
            }
            RemoveGirlInternal(run, girlToRemove.Value);
        }

        AdvanceToNextRound(run, catalog);
        error = string.Empty;
        return true;
    }

    public static void AdvanceToNextRound(RogueRunState run, RogueGirlCatalog catalog)
    {
        run.RoundNumber++;
        run.SelectedOfferIndex = -1;
        run.ActionTakenThisRound = false;
        run.CurrentOffers = RoguePoolGenerator.GenerateRoundOffers(run, catalog, run.CreateStepRng());
        run.PhaseId = (run.PendingRelicChoices != null && run.PendingRelicChoices.Count > 0)
            ? Phases.RelicChoice
            : Phases.LocationSelect;
        RogueModInterface.Events.NotifyRoundStarted(new RogueRoundArgs(run, catalog));
    }

    public static bool GrantRelic(RogueRunState run, RelativeId relicId)
    {
        if (run == null) return false;
        var relic = RogueModInterface.Relics.Get(relicId);
        if (relic == null) return false;
        if (!run.TryAddRelic(relicId)) return false;

        relic.OnAcquired(run);
        RogueModInterface.Events.NotifyRelicAcquired(new RogueRelicAcquiredArgs(run, relic));
        return true;
    }

    public static bool SelectRelic(RogueRunState run, RelativeId relicId)
    {
        if (run == null || run.PhaseId != Phases.RelicChoice) return false;
        if (run.PendingRelicChoices == null || !run.PendingRelicChoices.Contains(relicId)) return false;

        GrantRelic(run, relicId);

        run.PendingRelicChoices.Clear();
        run.PhaseId = Phases.LocationSelect;
        return true;
    }

    public static RogueRunRecord CompleteRun(
        RogueProfileData profile,
        bool victory,
        IEnumerable<string> bossPairNames = null)
    {
        var activeRun = profile.ActiveRun;
        var record = new RogueRunRecord
        {
            TimestampUtc = DateTime.UtcNow.ToString("o"),
            Victory = victory,
            DatesCompleted = activeRun?.CompletedDates ?? 0,
            WingsEarned = activeRun?.WingedPairs.Count ?? 0,
            Challenges = activeRun != null ? new List<RelativeId>(activeRun.ActiveChallenges) : new List<RelativeId>(),
            BossPairNames = bossPairNames?.ToList() ?? new List<string>()
        };

        profile.RunHistory.Insert(0, record);

        if (victory && activeRun != null)
        {
            profile.RunsCompleted++;
            for (var i = 0; i < activeRun.ActiveChallenges.Count; i++)
            {
                profile.TryMarkChallengeCleared(activeRun.ActiveChallenges[i]);
            }

            // Progressive passive gift unlocks driven by registered passive gifts
            UnlockNextRewards(profile);
        }

        profile.ActiveRun = null;
        RogueModInterface.Events.NotifyRunCompleted(new RogueRunCompletedArgs(activeRun, profile, record, victory));
        return record;
    }

    private static void UnlockNextRewards(RogueProfileData profile)
    {
        var orderedUnlocks = RogueModInterface.PassiveGifts.All
            .Where(p => p.UnlockOrder > 0)
            .OrderBy(p => p.UnlockOrder);

        foreach (var passive in orderedUnlocks)
        {
            if (!profile.UnlockedPassiveGifts.Contains(passive.Id))
            {
                profile.UnlockedPassiveGifts.Add(passive.Id);
                break;
            }
        }
    }

    private static void RemoveGirlInternal(RogueRunState run, RelativeId girlId)
    {
        var girl = run.GetGirl(girlId);
        if (girl == null) return;
        girl.Removed = true;
        girl.PendingBonkRemoval = false;

        for (var i = 0; i < girl.HeldItems.Count; i++)
        {
            var passive = RogueModInterface.PassiveGifts.Get(girl.HeldItems[i]);
            passive?.OnGirlRemoved(run, girl);
        }
    }

    internal static bool TryPlaceItemOnGirl(
        RogueGirlState girl,
        RelativeId itemId,
        int? replaceSlotIndex,
        out RelativeId replacedItemId,
        out string error)
    {
        replacedItemId = RelativeId.Default;
        if (girl.TryAddItem(itemId))
        {
            error = string.Empty;
            return true;
        }

        if (replaceSlotIndex.HasValue)
        {
            if (replaceSlotIndex.Value >= 0 && replaceSlotIndex.Value < girl.HeldItems.Count)
            {
                var existingId = girl.HeldItems[replaceSlotIndex.Value];
                var existingPassive = RogueModInterface.PassiveGifts.Get(existingId);
                if (existingPassive != null && !existingPassive.AllowReplace)
                {
                    error = $"{existingPassive.Name} cannot be replaced.";
                    return false;
                }
            }

            if (girl.ReplaceItem(replaceSlotIndex.Value, itemId, out replacedItemId))
            {
                error = string.Empty;
                return true;
            }
        }

        error = "Girl's item slots are full; choose a slot to replace.";
        return false;
    }
}
