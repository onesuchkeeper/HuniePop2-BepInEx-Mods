using RogueDate.Content.Actions;
using RogueDate.Content.Challenges;
using RogueDate.Content.DateTypes;
using RogueDate.Content.Phases;
using RogueDate.Content.PhoneTabs;
using RogueDate.Content.Relics;
using RogueDate.Content.Shop;
using RogueDate.Data;

namespace RogueDate.Modding;

/// <summary>
/// Public extensibility entry point for Rogue Date.
/// Dependent mods register custom relics, date types, actions, phases, shop offer handlers,
/// passive gifts, consumables, challenges, phone tabs, and subscribe to <see cref="Events"/> here.
/// </summary>
public static class RogueModInterface
{
    private static readonly RogueEvents _events = new();
    private static readonly RogueRelicRegistry _relics = new(_events, EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRogueDateType> _dateTypes = new(EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRogueAction> _actions = new(EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRogueRoundPhase> _phases = new(EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRogueShopOfferHandler> _shopOfferHandlers = new(EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRoguePassiveGift> _passiveGifts = new(EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRogueConsumable> _consumables = new(EnsureBuiltInRegistered);
    private static readonly RogueChallengeRegistry _challenges = new(_events, EnsureBuiltInRegistered);
    private static readonly RogueRegistry<IRoguePhoneTab> _phoneTabs = new(EnsureBuiltInRegistered);

    private static readonly object _syncLock = new();
    private static bool _builtInRegistered;
    private static bool _isRegisteringBuiltIn;

    /// <summary>Event bus for Rogue Date lifecycle, calculation, and puzzle events.</summary>
    public static RogueEvents Events => _events;

    /// <summary>Registry of run-wide passive relics.</summary>
    public static RogueRelicRegistry Relics => _relics;

    /// <summary>Registry of date encounter types (Double Date, Solo Date, Boss Gauntlet, etc.).</summary>
    public static RogueRegistry<IRogueDateType> DateTypes => _dateTypes;

    /// <summary>Registry of round actions presented during the Actions phase.</summary>
    public static RogueRegistry<IRogueAction> Actions => _actions;

    /// <summary>Registry of round state-machine phases.</summary>
    public static RogueRegistry<IRogueRoundPhase> Phases => _phases;

    /// <summary>Registry of shop offer handlers.</summary>
    public static RogueRegistry<IRogueShopOfferHandler> ShopOfferHandlers => _shopOfferHandlers;

    /// <summary>Registry of slottable Rogue Date passive gifts.</summary>
    public static RogueRegistry<IRoguePassiveGift> PassiveGifts => _passiveGifts;

    /// <summary>Registry of immediate/next-date Food consumables.</summary>
    public static RogueRegistry<IRogueConsumable> Consumables => _consumables;

    /// <summary>Registry of stacking run challenges.</summary>
    public static RogueChallengeRegistry Challenges => _challenges;

    /// <summary>Registry of tabs shown in the Rogue Date cellphone dock.</summary>
    public static RogueRegistry<IRoguePhoneTab> PhoneTabs => _phoneTabs;

    /// <summary>The active Rogue Date profile for the loaded save slot, if available.</summary>
    public static RogueProfileData CurrentProfile => RogueSaveManager.CurrentProfile;

    /// <summary>The active Rogue Date run for the loaded save slot, or null if no run is active.</summary>
    public static RogueRunState CurrentRun => RogueSaveManager.CurrentProfile?.ActiveRun;

    /// <summary>
    /// Ensures all built-in Rogue Date content is registered. Safe to call multiple times.
    /// </summary>
    public static void EnsureBuiltInRegistered()
    {
        if (_builtInRegistered) return;
        lock (_syncLock)
        {
            if (_builtInRegistered || _isRegisteringBuiltIn) return;
            _isRegisteringBuiltIn = true;

            try
            {
                RegisterBuiltInRelics();
                RegisterBuiltInDateTypes();
                RegisterBuiltInActions();
                RegisterBuiltInPhases();
                RegisterBuiltInShopHandlers();
                RegisterBuiltInPassiveGifts();
                RegisterBuiltInConsumables();
                RegisterBuiltInChallenges();
                RegisterBuiltInPhoneTabs();
                _builtInRegistered = true;
            }
            finally
            {
                _isRegisteringBuiltIn = false;
            }
        }
    }

    internal static void ResetForTesting()
    {
        lock (_syncLock)
        {
            _builtInRegistered = false;
            _isRegisteringBuiltIn = true;
            try
            {
                _events.ClearAll();
                _relics.Clear();
                _dateTypes.Clear();
                _actions.Clear();
                _phases.Clear();
                _shopOfferHandlers.Clear();
                _passiveGifts.Clear();
                _consumables.Clear();
                _challenges.Clear();
                _phoneTabs.Clear();
            }
            finally
            {
                _isRegisteringBuiltIn = false;
            }
            EnsureBuiltInRegistered();
        }
    }

    private static void RegisterBuiltInRelics()
    {
        _relics.RegisterDirect(new WideLensRelic());
        _relics.RegisterDirect(new TightFocusRelic());
        _relics.RegisterDirect(new PrismHeartRelic());
        _relics.RegisterDirect(new GoldenLedgerRelic());
        _relics.RegisterDirect(new SmoothieBlenderRelic());
        _relics.RegisterDirect(new ChronoWatchRelic());
        _relics.RegisterDirect(new EspressoShotRelic());
        _relics.RegisterDirect(new StarlightBroochRelic());
        _relics.RegisterDirect(new SparklingCharmRelic());
        _relics.RegisterDirect(new VelvetRibbonRelic());
    }

    private static void RegisterBuiltInDateTypes()
    {
        _dateTypes.RegisterDirect(new DoubleDateType());
        _dateTypes.RegisterDirect(new SingleDateType());
        _dateTypes.RegisterDirect(new BossGauntletDateType());
    }

    private static void RegisterBuiltInActions()
    {
        _actions.RegisterDirect(new RestAction());
        _actions.RegisterDirect(new TalkAction());
    }

    private static void RegisterBuiltInPhases()
    {
        _phases.RegisterDirect(new LocationSelectPhase());
        _phases.RegisterDirect(new RapPhase());
        _phases.RegisterDirect(new ActionsPhase());
        _phases.RegisterDirect(new ShopPhase());
        _phases.RegisterDirect(new DateChoicePhase());
        _phases.RegisterDirect(new InPuzzlePhase());
        _phases.RegisterDirect(new PostSoloRemovalPhase());
        _phases.RegisterDirect(new RelicChoicePhase());
        _phases.RegisterDirect(new BossGauntletPhase());
        _phases.RegisterDirect(new RunSummaryPhase());
    }

    private static void RegisterBuiltInShopHandlers()
    {
        _shopOfferHandlers.RegisterDirect(new SmoothieShopOfferHandler());
        _shopOfferHandlers.RegisterDirect(new FoodShopOfferHandler());
        _shopOfferHandlers.RegisterDirect(new DateGiftShopOfferHandler());
        _shopOfferHandlers.RegisterDirect(new PassiveGiftShopOfferHandler());
        _shopOfferHandlers.RegisterDirect(new ReserveMovesShopOfferHandler());
    }

    private static void RegisterBuiltInPassiveGifts()
    {
        _passiveGifts.RegisterDirect(new CoffeePassiveGift());
        _passiveGifts.RegisterDirect(new ShoppingBagPassiveGift());
        _passiveGifts.RegisterDirect(new BonkHammerPassiveGift());
        _passiveGifts.RegisterDirect(new LocketPassiveGift());
        _passiveGifts.RegisterDirect(new GluePassiveGift());
    }

    private static void RegisterBuiltInConsumables()
    {
        _consumables.RegisterDirect(new ReserveBoostFood());
        _consumables.RegisterDirect(new InDateBoostFood());
        _consumables.RegisterDirect(new EasyGoalFood());
        _consumables.RegisterDirect(new StartingSparkFood());
    }

    private static void RegisterBuiltInChallenges()
    {
        _challenges.RegisterDirect(new FourWingsChallenge());
        _challenges.RegisterDirect(new LeanReservesChallenge());
        _challenges.RegisterDirect(new SteepEscalationChallenge());
        _challenges.RegisterDirect(new ShortRestChallenge());
    }

    private static void RegisterBuiltInPhoneTabs()
    {
        _phoneTabs.RegisterDirect(new ShopPhoneTab());
        _phoneTabs.RegisterDirect(new GirlsPhoneTab());
        _phoneTabs.RegisterDirect(new InspectorPhoneTab());
        _phoneTabs.RegisterDirect(new StatsPhoneTab());
    }
}
