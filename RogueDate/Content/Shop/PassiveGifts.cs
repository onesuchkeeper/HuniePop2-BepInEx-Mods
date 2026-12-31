using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Modding;
using RogueDate.Systems;

namespace RogueDate.Content.Shop;

/// <summary>
/// Passive gift: Dating the holder refreshes and discounts the shop without resetting the 3-date restock timer.
/// </summary>
public sealed class ShoppingBagPassiveGift : RoguePassiveGiftBase
{
    public override RelativeId Id => Ids.Items.ShoppingBag;
    public override string Name => "Shopping Bag";
    public override string Description => "Dating her refreshes and discounts the shop.";

    public override void OnDateCompleted(RogueRunState run, IReadOnlyList<RogueGirlState> datedGirls, RogueDateOutcome outcome)
    {
        for (var i = 0; i < datedGirls.Count; i++)
        {
            if (datedGirls[i] != null && datedGirls[i].HasHeldItem(Id))
            {
                run.PendingShopBonusRefresh = true;
                break;
            }
        }
    }
}

/// <summary>
/// Passive gift: Holder always starts double dates at full stamina (6/6).
/// </summary>
public sealed class CoffeePassiveGift : RoguePassiveGiftBase
{
    public override RelativeId Id => Ids.Items.Coffee;
    public override string Name => "Hot Coffee";
    public override string Description => "Holder always starts double dates at 6/6 stamina.";

    public override int? ModifyStartingStamina(RogueRunState run, RogueGirlState girlState, int currentStamina)
    {
        return girlState != null && girlState.HasHeldItem(Id)
            ? RogueBalanceConfig.COFFEE_START_STAMINA
            : null;
    }
}

/// <summary>
/// Passive gift: Removes holder from the pool after the current round completes.
/// </summary>
public sealed class BonkHammerPassiveGift : RoguePassiveGiftBase
{
    public override RelativeId Id => Ids.Items.BonkHammer;
    public override string Name => "Bonk Hammer";
    public override string Description => "Removes holder from the pool after this round.";
    public override int Price => RogueBalanceConfig.BONK_HAMMER_PRICE;
    public override bool AllowSwap => false;
    public override bool AllowReplace => false;

    public override bool CanEquip(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        RelativeId? currentPartnerId,
        out string reason)
        => RogueWinnabilityGuard.CanRemoveGirl(run, catalog, girlId, out reason);

    public override void OnPurchased(RogueRunState run, RogueGirlState holder, RogueLocationOffer currentOffer)
    {
        if (holder == null) return;
        holder.PendingBonkRemoval = true;
        if (holder.GluedPartnerId.HasValue)
        {
            var partner = run.GetGirl(holder.GluedPartnerId.Value);
            if (partner != null)
            {
                partner.PendingBonkRemoval = true;
            }
        }
    }
}

/// <summary>
/// Passive gift: Holder only appears alongside compatible girls.
/// </summary>
public sealed class LocketPassiveGift : RoguePassiveGiftBase
{
    public override RelativeId Id => Ids.Items.Locket;
    public override string Name => "Locket";
    public override string Description => "Holder only appears alongside compatible girls.";
    public override int UnlockOrder => 1;
    public override string LockRequirementText => "Win 1 Rogue Date run to unlock";

    public override bool IsUnlocked(RogueProfileData profile)
        => profile == null || profile.RunsCompleted > 0 || profile.UnlockedPassiveGifts.Contains(Id);

    public override bool CanPair(RogueGirlState holder, RogueGirlState other, RogueGirlCatalog catalog)
        => catalog.AreCompatible(holder.GirlId, other.GirlId);

    public override bool CanEquip(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        RelativeId? currentPartnerId,
        out string reason)
        => RogueWinnabilityGuard.CanEquipLocket(run, catalog, girlId, out reason);
}

/// <summary>
/// Passive gift: Holder and her current partner only appear together.
/// </summary>
public sealed class GluePassiveGift : RoguePassiveGiftBase
{
    public override RelativeId Id => Ids.Items.Glue;
    public override string Name => "Soul Glue";
    public override string Description => "Holder and her current partner only appear together.";
    public override int UnlockOrder => 2;
    public override string LockRequirementText => "Win 2 Rogue Date runs to unlock";
    public override bool AllowSwap => false;

    public override bool IsUnlocked(RogueProfileData profile)
        => profile == null || profile.RunsCompleted > 1 || profile.UnlockedPassiveGifts.Contains(Id);

    public override bool CanPair(RogueGirlState holder, RogueGirlState other, RogueGirlCatalog catalog)
        => !holder.GluedPartnerId.HasValue || holder.GluedPartnerId.Value == other.GirlId;

    public override bool CanEquip(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        RelativeId? currentPartnerId,
        out string reason)
        => RogueWinnabilityGuard.CanEquipGlue(run, catalog, girlId, currentPartnerId, out reason);

    public override void OnPurchased(RogueRunState run, RogueGirlState holder, RogueLocationOffer currentOffer)
    {
        if (run == null || holder == null || currentOffer == null) return;
        var partnerId = currentOffer.LeftGirlId == holder.GirlId ? currentOffer.RightGirlId : currentOffer.LeftGirlId;
        var partner = run.GetGirl(partnerId);
        if (partner != null)
        {
            holder.GluedPartnerId = partner.GirlId;
            partner.GluedPartnerId = holder.GirlId;
        }
    }

    public override void OnReplaced(RogueRunState run, RogueGirlState holder)
    {
        if (run == null || holder == null || !holder.GluedPartnerId.HasValue) return;
        var oldPartner = run.GetGirl(holder.GluedPartnerId.Value);
        if (oldPartner != null)
        {
            oldPartner.GluedPartnerId = null;
        }
        holder.GluedPartnerId = null;
    }

    public override void OnGirlRemoved(RogueRunState run, RogueGirlState removedGirl)
    {
        if (run == null || removedGirl == null || !removedGirl.GluedPartnerId.HasValue) return;
        var partner = run.GetGirl(removedGirl.GluedPartnerId.Value);
        if (partner != null)
        {
            partner.Removed = true;
            partner.PendingBonkRemoval = false;
        }
    }
}
