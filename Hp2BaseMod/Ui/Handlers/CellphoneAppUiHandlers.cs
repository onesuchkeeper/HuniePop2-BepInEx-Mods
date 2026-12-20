namespace Hp2BaseMod;

/// <summary>
/// Handler for <see cref="UiCellphoneAppCredits"/> sessions.
/// </summary>
public abstract class CreditsAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this credits app session.</summary>
    public virtual bool Claim(UiCellphoneAppCredits app) => true;

    /// <summary>Called after <see cref="UiCellphoneAppCredits"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppCredits app) { }

    /// <summary>Called each frame during <see cref="UiCellphoneAppCredits"/> Update.</summary>
    public virtual void Update(UiCellphoneAppCredits app) { }

    /// <summary>Called after <see cref="UiCellphoneAppCredits.Refresh"/>.</summary>
    public virtual void Refresh(UiCellphoneAppCredits app) { }

    /// <summary>Called when <see cref="UiCellphoneAppCredits"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppCredits app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppFinder"/> sessions.
/// </summary>
public abstract class FinderAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this finder app session.</summary>
    public virtual bool Claim(UiCellphoneAppFinder app) => true;

    /// <summary>Called after <see cref="UiCellphoneAppFinder"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppFinder app) { }

    /// <summary>Called after <see cref="UiCellphoneAppFinder.Refresh"/>.</summary>
    public virtual void Refresh(UiCellphoneAppFinder app) { }

    /// <summary>Called when <see cref="UiCellphoneAppFinder"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppFinder app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppGirls"/> sessions.
/// </summary>
public abstract class GirlsAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this girls app session.</summary>
    public virtual bool Claim(UiCellphoneAppGirls app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppGirls"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppGirls app) { }

    /// <summary>Called after <see cref="UiCellphoneAppGirls"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppGirls app) { }

    /// <summary>Called when <see cref="UiCellphoneAppGirls"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppGirls app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppPairs"/> sessions.
/// </summary>
public abstract class PairsAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this pairs app session.</summary>
    public virtual bool Claim(UiCellphoneAppPairs app) => true;

    /// <summary>Called after <see cref="UiCellphoneAppPairs"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppPairs app) { }

    /// <summary>Called when <see cref="UiCellphoneAppPairs"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppPairs app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppPair"/> sessions.
/// </summary>
public abstract class PairAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this pair detail app session.</summary>
    public virtual bool Claim(UiCellphoneAppPair app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppPair"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppPair app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppProfile"/> sessions.
/// </summary>
public abstract class ProfileAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this profile app session.</summary>
    public virtual bool Claim(UiCellphoneAppProfile app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppProfile"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppProfile app) { }

    /// <summary>Called after <see cref="UiCellphoneAppProfile"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppProfile app) { }

    /// <summary>Called when <see cref="UiCellphoneAppProfile"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppProfile app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppNew"/> sessions.
/// </summary>
public abstract class NewAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this new-save app session.</summary>
    public virtual bool Claim(UiCellphoneAppNew app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppNew"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppNew app) { }

    /// <summary>Called after <see cref="UiCellphoneAppNew"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppNew app) { }

    /// <summary>Called when <see cref="UiCellphoneAppNew"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppNew app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppWardrobe"/> sessions.
/// </summary>
public abstract class WardrobeAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this wardrobe app session.</summary>
    public virtual bool Claim(UiCellphoneAppWardrobe app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppWardrobe"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppWardrobe app) { }

    /// <summary>Called after <see cref="UiCellphoneAppWardrobe.Refresh"/>.</summary>
    public virtual void Refresh(UiCellphoneAppWardrobe app) { }

    /// <summary>Called when <see cref="UiCellphoneAppWardrobe"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppWardrobe app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppStatus"/> sessions.
/// </summary>
public abstract class StatusAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this status app session.</summary>
    public virtual bool Claim(UiCellphoneAppStatus app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppStatus"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppStatus app) { }

    /// <summary>Called after <see cref="UiCellphoneAppStatus"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppStatus app) { }

    /// <summary>Called when <see cref="UiCellphoneAppStatus"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppStatus app) { }
}

/// <summary>
/// Handler for <see cref="UiCellphoneAppGifts"/> sessions.
/// </summary>
public abstract class GiftsAppUiHandler : UiHandler
{
    /// <summary>Returns <see langword="true"/> to claim this gifts app session.</summary>
    public virtual bool Claim(UiCellphoneAppGifts app) => true;

    /// <summary>Called before <see cref="UiCellphoneAppGifts"/> initializes.</summary>
    public virtual void PreStart(UiCellphoneAppGifts app) { }

    /// <summary>Called after <see cref="UiCellphoneAppGifts"/> initializes.</summary>
    public virtual void Start(UiCellphoneAppGifts app) { }

    /// <summary>Called after <see cref="UiCellphoneAppGifts.Refresh"/>.</summary>
    public virtual void Refresh(UiCellphoneAppGifts app) { }

    /// <summary>Called when <see cref="UiCellphoneAppGifts"/> is destroyed.</summary>
    public virtual void Destroy(UiCellphoneAppGifts app) { }
}
