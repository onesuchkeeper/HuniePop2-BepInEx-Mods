// Hp2BaseMod 2026, By OneSuchKeeper

namespace Hp2BaseMod.Commands;

/// <summary>
/// Registers all built-in commands provided by Hp2BaseMod.
/// </summary>
public static class DefaultCommands
{
    /// <summary>
    /// Registers every built-in <see cref="ICommand"/> into <see cref="ModInterface"/>.
    /// </summary>
    public static void RegisterAll()
    {
        // Meta & Crypto
        ModInterface.AddCommand(new HelpCommand());
        ModInterface.AddCommand(new CommandsCommand());
        ModInterface.AddCommand(new EchoCommand());
        ModInterface.AddCommand(new BatchCommand());
        ModInterface.AddCommand(new DecryptCommand());
        ModInterface.AddCommand(new SteamDecryptCommand());
        ModInterface.AddCommand(new EncryptCommand());
        ModInterface.AddCommand(new HashCommand());
        ModInterface.AddCommand(new SteamIdCommand());
        ModInterface.AddCommand(new IfSteamCommand());

        // Inventory & Items
        ModInterface.AddCommand(new GiveItemCommand());
        ModInterface.AddCommand(new RemoveItemCommand());
        ModInterface.AddCommand(new ClearInventoryCommand());
        ModInterface.AddCommand(new GiveFruitCommand());
        ModInterface.AddCommand(new GiveUniqueCommand());
        ModInterface.AddCommand(new GiveShoesCommand());
        ModInterface.AddCommand(new GiveDateGiftCommand());
        ModInterface.AddCommand(new RestockStoreCommand());

        // Progression & Levels
        ModInterface.AddCommand(new GainLevelCommand());
        ModInterface.AddCommand(new AddExpCommand());
        ModInterface.AddCommand(new AddWingsCommand());
        ModInterface.AddCommand(new SetStoryProgressCommand());
        ModInterface.AddCommand(new SetDaytimeCommand());
        ModInterface.AddCommand(new SetFlagCommand());
        ModInterface.AddCommand(new UnlockCodeCommand());
        ModInterface.AddCommand(new UnlockAchievementCommand());
        ModInterface.AddCommand(new SaveGameCommand());
        ModInterface.AddCommand(new CompleteAllCommand());

        // Girls & Styles
        ModInterface.AddCommand(new MeetGirlCommand());
        ModInterface.AddCommand(new SetGirlRelationshipCommand());
        ModInterface.AddCommand(new SetPairRelationshipCommand());
        ModInterface.AddCommand(new LearnFavCommand());
        ModInterface.AddCommand(new LearnBaggageCommand());
        ModInterface.AddCommand(new UnlockStyleCommand());
        ModInterface.AddCommand(new SetStyleCommand());
        ModInterface.AddCommand(new SetBodyCommand());
        ModInterface.AddCommand(new SetExpressionCommand());

        // Puzzle
        ModInterface.AddCommand(new PuzzleResourceCommand());
        ModInterface.AddCommand(new WinRoundCommand());
        ModInterface.AddCommand(new ReviveGirlsCommand());
        ModInterface.AddCommand(new SetFocusCommand());
        ModInterface.AddCommand(new AddAilmentCommand());
        ModInterface.AddCommand(new ExcludeTokenCommand());
        ModInterface.AddCommand(new SetStaminaFreezeCommand());

        // Location & Presentation
        ModInterface.AddCommand(new TravelCommand());
        ModInterface.AddCommand(new RestockFinderCommand());
        ModInterface.AddCommand(new PlayCutsceneCommand());
        ModInterface.AddCommand(new SayCommand());
        ModInterface.AddCommand(new DialogTriggerCommand());
        ModInterface.AddCommand(new NotifyCommand());
        ModInterface.AddCommand(new SetVolumeCommand());
        ModInterface.AddCommand(new InfoPopupCommand());
        ModInterface.AddCommand(new WarningPopupCommand());
        ModInterface.AddCommand(new ErrorPopupCommand());
        ModInterface.AddCommand(new PlayGreetingCommand());
    }
}
