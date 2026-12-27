using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;

namespace Cheat;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
public partial class Plugin : Hp2BaseModPlugin
{
    private const string GENERAL_CONFIG_CAT = "general";

    public static RelativeId CheatAilmentId => _cheatAilmentId;
    private static RelativeId _cheatAilmentId;

    public static ConfigEntry<bool> UnlockAllStyles => _unlockAllStyles;
    private static ConfigEntry<bool> _unlockAllStyles;

    public static ConfigEntry<bool> MeetAllGirls => _meetAllGirls;
    private static ConfigEntry<bool> _meetAllGirls;

    public static ConfigEntry<bool> LearnAllFavorites => _learnAllFavorites;
    private static ConfigEntry<bool> _learnAllFavorites;

    public static ConfigEntry<bool> LearnAllBaggage => _learnAllBaggage;
    private static ConfigEntry<bool> _learnAllBaggage;

    public static ConfigEntry<int> FruitCount => _fruitCount;
    private static ConfigEntry<int> _fruitCount;

    public static ConfigEntry<int> DateAffection => _dateAffection;
    private static ConfigEntry<int> _dateAffection;

    public static ConfigEntry<int> DateMoves => _dateMoves;
    private static ConfigEntry<int> _dateMoves;

    public static ConfigEntry<int> DateStamina => _dateStamina;
    private static ConfigEntry<int> _dateStamina;

    public static ConfigEntry<int> DatePassion => _datePassion;
    private static ConfigEntry<int> _datePassion;

    public static ConfigEntry<int> DateSentiment => _dateSentiment;
    private static ConfigEntry<int> _dateSentiment;

    public static ConfigEntry<int> BonusRoundAffection => _bonusRoundAffection;
    private static ConfigEntry<int> _bonusRoundAffection;

    public static ConfigEntry<bool> TalkStamina => _talkStamina;
    private static ConfigEntry<bool> _talkStamina;

    public static ConfigEntry<bool> EnableDebugLogging => _enableDebugLogging;
    private static ConfigEntry<bool> _enableDebugLogging;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        base.Awake();

        _unlockAllStyles = Config.Bind(GENERAL_CONFIG_CAT, nameof(UnlockAllStyles), false, "If true unlocks every style for every girl on startup.");
        _meetAllGirls = Config.Bind(GENERAL_CONFIG_CAT, nameof(MeetAllGirls), false, "If true sets all girls to have been met on startup.");
        _learnAllFavorites = Config.Bind(GENERAL_CONFIG_CAT, nameof(LearnAllFavorites), false, "If true learns the favorites of all girls on startup.");
        _learnAllBaggage = Config.Bind(GENERAL_CONFIG_CAT, nameof(LearnAllBaggage), false, "If true learns the baggages of all girls on startup.");

        _fruitCount = Config.Bind(GENERAL_CONFIG_CAT, nameof(FruitCount), -1, "If value is greater than -1, sets all fruit counts to that value on startup.");

        _dateAffection = Config.Bind(GENERAL_CONFIG_CAT, nameof(DateAffection), 0, "Affection added to every token match during dates.");
        _dateMoves = Config.Bind(GENERAL_CONFIG_CAT, nameof(DateMoves), 0, "Moves added to every token match during dates.");
        _dateStamina = Config.Bind(GENERAL_CONFIG_CAT, nameof(DateStamina), 0, "Stamina added to every token match during dates.");
        _dateSentiment = Config.Bind(GENERAL_CONFIG_CAT, nameof(DateSentiment), 0, "Sentiment added to every token match during dates.");
        _datePassion = Config.Bind(GENERAL_CONFIG_CAT, nameof(DatePassion), 0, "Passion added to every token match during dates.");

        _bonusRoundAffection = Config.Bind(GENERAL_CONFIG_CAT, nameof(BonusRoundAffection), 0, "If true during bonus rounds every token match earns additional affection.");

        _talkStamina = Config.Bind(GENERAL_CONFIG_CAT, nameof(TalkStamina), false, "If true talking will set stamina to max.");
        _enableDebugLogging = Config.Bind(GENERAL_CONFIG_CAT, nameof(EnableDebugLogging), false, "If true enables ModInterface debug logging.");

        ModInterface.Log.ShowDebug = _enableDebugLogging.Value;
        ModInterface.Events.PreLoadPlayerFile += On_PreLoadPlayerFile;

        // Register custom scripted cheat ailment
        _cheatAilmentId = new RelativeId(this.ModId, 0);

        ModInterface.Events.PrePuzzleStart += On_PrePuzzleStart;
        ModInterface.Events.PreTalkWith += On_PreTalkWith;
    }

    protected override void OnLoading()
    {
        ModInterface.Log.Message("Registering Cheat ailment data mod...");
        ModInterface.DataMod.AddDataMod(new AilmentDataMod(_cheatAilmentId, InsertStyle.append)
        {
            ScriptedAilmentFactory = (ailment) => new CheatAilment()
        });
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreLoadPlayerFile -= On_PreLoadPlayerFile;
        ModInterface.Events.PrePuzzleStart -= On_PrePuzzleStart;
        ModInterface.Events.PreTalkWith -= On_PreTalkWith;
    }

    private void On_PrePuzzleStart(UiPuzzleGrid _)
        => Game.Session.Ailment.GetExpansion().AddGlobal(CheatAilmentId);

    private void On_PreTalkWith(TalkManager _, int __)
    {
        if (TalkStamina.Value && Game.Session.Puzzle.puzzleStatus != null)
        {
            var status = Game.Session.Puzzle.puzzleStatus;
            if (status.girlStatusLeft != null) status.girlStatusLeft.stamina = 6;
            if (status.girlStatusRight != null) status.girlStatusRight.stamina = 6;
        }
    }

    private void On_PreLoadPlayerFile(PlayerFile file)
    {
        using (ModInterface.Log.MakeIndent("Activating Cheats"))
        {
            if (MeetAllGirls.Value)
            {
                ModInterface.Log.Message(nameof(MeetAllGirls));
                foreach (var girl in Game.Data.Girls.GetAllBySpecial(false))
                {
                    file.GetPlayerFileGirl(girl).playerMet = true;
                }
            }

            if (UnlockAllStyles.Value)
            {
                ModInterface.Log.Message(nameof(UnlockAllStyles));
                foreach (var fileGirl in file.girls)
                {
                    var expansion = fileGirl.girlDefinition.GetExpansion();

                    foreach (var body in expansion.Bodies.Values)
                    {
                        foreach (var outfit in expansion.OutfitLookup.Indexes)
                        {
                            fileGirl.UnlockOutfit(outfit);
                        }

                        foreach (var index in expansion.HairstyleLookup.Indexes)
                        {
                            fileGirl.UnlockHairstyle(index);
                        }
                    }
                }
            }

            if (LearnAllFavorites.Value)
            {
                ModInterface.Log.Message(nameof(LearnAllFavorites));
                foreach (var fileGirl in file.girls)
                {
                    var expansion = fileGirl.girlDefinition.GetExpansion();

                    foreach (var question in expansion.FavQuestionIdToAnswerId.Keys.Select(ModInterface.GameData.GetQuestion))
                    {
                        fileGirl.LearnFavAnswer(question);
                    }
                }
            }

            if (LearnAllBaggage.Value)
            {
                ModInterface.Log.Message(nameof(LearnAllBaggage));
                foreach (var fileGirl in file.girls)
                {
                    var learnedBaggage = fileGirl.GetLearnedBaggage();
                    if (learnedBaggage == null) continue;
                    learnedBaggage.Clear();
                    learnedBaggage.AddRange(Enumerable.Range(0, fileGirl.girlDefinition.baggageItemDefs.Count()));
                }
            }

            if (FruitCount.Value > -1)
            {
                ModInterface.Log.Message(nameof(FruitCount));

                var fruitTypeCount = ModInterface.Data.GetIds(GameDataType.Fruit).Count();
                for (int i = 0; i < fruitTypeCount; i++)
                {
                    file.fruitCounts[i] = FruitCount.Value;
                }
            }
        }
    }
}