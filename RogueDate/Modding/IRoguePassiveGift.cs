using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Data;
using RogueDate.Systems;

namespace RogueDate.Modding;

/// <summary>
/// Encapsulates a Rogue Date passive gift item's shop metadata, unlock progression,
/// pairing/equipping safeguards, and lifecycle behavior.
/// </summary>
public interface IRoguePassiveGift : IRogueIdentifiable
{
    string Name { get; }
    string Description { get; }
    int Price { get; }

    /// <summary>Ordering key for progressive unlocks after victorious runs (0 = always unlocked).</summary>
    int UnlockOrder { get; }

    /// <summary>Tooltip message shown in Run History when locked.</summary>
    string LockRequirementText { get; }

    /// <summary>Whether this passive gift can be swapped between girls once equipped.</summary>
    bool AllowSwap { get; }

    /// <summary>Whether this passive gift can be overwritten in its slot by another item.</summary>
    bool AllowReplace { get; }

    bool IsUnlocked(RogueProfileData profile);
    bool CanPair(RogueGirlState holder, RogueGirlState other, RogueGirlCatalog catalog);
    bool CanEquip(RogueRunState run, RogueGirlCatalog catalog, RelativeId girlId, RelativeId? currentPartnerId, out string reason);
    void OnPurchased(RogueRunState run, RogueGirlState holder, RogueLocationOffer currentOffer);
    void OnReplaced(RogueRunState run, RogueGirlState holder);
    void OnGirlRemoved(RogueRunState run, RogueGirlState removedGirl);
    void OnDateCompleted(RogueRunState run, IReadOnlyList<RogueGirlState> datedGirls, RogueDateOutcome outcome);
    int? ModifyStartingStamina(RogueRunState run, RogueGirlState girlState, int currentStamina);
}

/// <summary>
/// Convenience base class for <see cref="IRoguePassiveGift"/> implementations.
/// </summary>
public abstract class RoguePassiveGiftBase : IRoguePassiveGift
{
    public abstract RelativeId Id { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public virtual int Price => RogueBalanceConfig.PASSIVE_GIFT_PRICE;
    public virtual int UnlockOrder => 0;
    public virtual string LockRequirementText => string.Empty;
    public virtual bool AllowSwap => true;
    public virtual bool AllowReplace => true;

    public virtual bool IsUnlocked(RogueProfileData profile) => true;

    public virtual bool CanPair(RogueGirlState holder, RogueGirlState other, RogueGirlCatalog catalog) => true;

    public virtual bool CanEquip(
        RogueRunState run,
        RogueGirlCatalog catalog,
        RelativeId girlId,
        RelativeId? currentPartnerId,
        out string reason)
    {
        reason = string.Empty;
        return true;
    }

    public virtual void OnPurchased(RogueRunState run, RogueGirlState holder, RogueLocationOffer currentOffer)
    {
    }

    public virtual void OnReplaced(RogueRunState run, RogueGirlState holder)
    {
    }

    public virtual void OnGirlRemoved(RogueRunState run, RogueGirlState removedGirl)
    {
    }

    public virtual void OnDateCompleted(RogueRunState run, IReadOnlyList<RogueGirlState> datedGirls, RogueDateOutcome outcome)
    {
    }

    public virtual int? ModifyStartingStamina(RogueRunState run, RogueGirlState girlState, int currentStamina) => null;
}
