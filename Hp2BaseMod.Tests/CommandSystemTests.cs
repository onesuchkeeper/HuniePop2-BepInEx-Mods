// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Hp2BaseMod.Commands;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class CommandSystemTests
{
    private static readonly FieldInfo f_cachedPtr = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_gamePersistence = typeof(Game).GetField("_persistence", BindingFlags.Static | BindingFlags.NonPublic);
    private static readonly FieldInfo f_persistenceData = typeof(GamePersistence).GetField("_playerData", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_persistenceIndex = typeof(GamePersistence).GetField("_loadedFileIndex", BindingFlags.Instance | BindingFlags.NonPublic);

    private static int _nextUnityPtr = 100;

    private static T CreateUnityDef<T>() where T : UnityEngine.Object
    {
        var obj = TestFixtures.CreateUninitialized<T>();
        f_cachedPtr.SetValue(obj, new IntPtr(_nextUnityPtr++));
        return obj;
    }

    private static readonly FieldInfo f_girlDict = typeof(GirlData).GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_itemDict = typeof(ItemData).GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_pairDict = typeof(GirlPairData).GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_codeDict = typeof(CodeData).GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_dtDict = typeof(DialogTriggerData).GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo f_girlData = typeof(GameData).GetField("_girlData", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_itemData = typeof(GameData).GetField("_itemData", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_girlPairData = typeof(GameData).GetField("_girlPairData", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_codeData = typeof(GameData).GetField("_codeData", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_dtData = typeof(GameData).GetField("_dialogTriggerData", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo f_fruitCounts = typeof(PlayerFile).GetField("_fruitCounts", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_affectionLevelExps = typeof(PlayerFile).GetField("_affectionLevelExps", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo f_learnedBaggage = typeof(PlayerFileGirl).GetField("_learnedBaggage", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_receivedUniques = typeof(PlayerFileGirl).GetField("_receivedUniques", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_receivedShoes = typeof(PlayerFileGirl).GetField("_receivedShoes", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_learnedFavs = typeof(PlayerFileGirl).GetField("_learnedFavs", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_unlockedHairstyles = typeof(PlayerFileGirl).GetField("_unlockedHairstyles", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_unlockedOutfits = typeof(PlayerFileGirl).GetField("_unlockedOutfits", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_recentHerQuestions = typeof(PlayerFileGirl).GetField("_recentHerQuestions", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo f_dateGiftSlots = typeof(PlayerFileGirl).GetField("_dateGiftSlots", BindingFlags.Instance | BindingFlags.NonPublic);

    private sealed class TestFixtureData
    {
        public GameData GameData;
        public PlayerFile PlayerFile;
        public PlayerData PlayerData;
        public GirlDefinition Lola;
        public GirlDefinition Abia;
        public GirlPairDefinition Pair;
        public ItemDefinition Orchid;
        public ItemDefinition Baggage;
        public ItemDefinition UniqueGift;
        public ItemDefinition Shoes;
        public ItemDefinition DateGift;
        public CodeDefinition Code;
    }

    private static TestFixtureData SetupEnvironment()
    {
        ModInterface.ResetForTesting();
        DefaultCommands.RegisterAll();

        var gameData = TestFixtures.CreateUninitialized<GameData>();
        var girlData = TestFixtures.CreateUninitialized<GirlData>();
        var itemData = TestFixtures.CreateUninitialized<ItemData>();
        var pairData = TestFixtures.CreateUninitialized<GirlPairData>();
        var codeData = TestFixtures.CreateUninitialized<CodeData>();
        var dtData = TestFixtures.CreateUninitialized<DialogTriggerData>();

        var girls = new Dictionary<int, GirlDefinition>();
        var items = new Dictionary<int, ItemDefinition>();
        var pairs = new Dictionary<int, GirlPairDefinition>();
        var codes = new Dictionary<int, CodeDefinition>();
        var dialogTriggers = new Dictionary<int, DialogTriggerDefinition>();

        f_girlDict.SetValue(girlData, girls);
        f_itemDict.SetValue(itemData, items);
        f_pairDict.SetValue(pairData, pairs);
        f_codeDict.SetValue(codeData, codes);
        f_dtDict.SetValue(dtData, dialogTriggers);

        f_girlData.SetValue(gameData, girlData);
        f_itemData.SetValue(gameData, itemData);
        f_girlPairData.SetValue(gameData, pairData);
        f_codeData.SetValue(gameData, codeData);
        f_dtData.SetValue(gameData, dtData);

        var orchid = CreateUnityDef<ItemDefinition>();
        orchid.id = 1;
        orchid.itemName = "Blue Orchid";
        orchid.itemType = ItemType.DATE_GIFT;

        var baggage = CreateUnityDef<ItemDefinition>();
        baggage.id = 2;
        baggage.itemName = "Busy Schedule";
        baggage.itemType = ItemType.BAGGAGE;

        var uniqueGift = CreateUnityDef<ItemDefinition>();
        uniqueGift.id = 3;
        uniqueGift.itemName = "Gin";
        uniqueGift.itemType = ItemType.UNIQUE_GIFT;

        var shoes = CreateUnityDef<ItemDefinition>();
        shoes.id = 4;
        shoes.itemName = "Girly Pumps";
        shoes.itemType = ItemType.SHOES;

        var dateGift = CreateUnityDef<ItemDefinition>();
        dateGift.id = 5;
        dateGift.itemName = "Magic Wand";
        dateGift.itemType = ItemType.DATE_GIFT;

        items[1] = orchid;
        items[2] = baggage;
        items[3] = uniqueGift;
        items[4] = shoes;
        items[5] = dateGift;

        for (var i = 1; i <= 5; i++)
        {
            ModInterface.Data.RegisterDefaultData(GameDataType.Item, i);
        }

        var lola = CreateUnityDef<GirlDefinition>();
        lola.id = 1;
        lola.girlName = "Lola";
        lola.girlNickName = "Lola";
        lola.dialogTriggerTab = EditorDialogTriggerTab.LOLA;
        lola.voiceVolume = 0.85f;
        lola.specialCharacter = false;
        lola.baggageItemDefs = new List<ItemDefinition> { baggage };
        lola.uniqueItemDefs = new List<ItemDefinition> { uniqueGift };
        lola.shoesItemDefs = new List<ItemDefinition> { shoes };
        lola.hairstyles = new List<GirlHairstyleSubDefinition>
        {
            new GirlHairstyleSubDefinition(),
            new GirlHairstyleSubDefinition(),
        };
        lola.outfits = new List<GirlOutfitSubDefinition>
        {
            new GirlOutfitSubDefinition(),
            new GirlOutfitSubDefinition(),
        };

        var abia = CreateUnityDef<GirlDefinition>();
        abia.id = 11;
        abia.girlName = "Abia";
        abia.girlNickName = "Abia";
        abia.dialogTriggerTab = EditorDialogTriggerTab.ABIA;
        abia.voiceVolume = 0.9f;
        abia.specialCharacter = false;
        abia.baggageItemDefs = new List<ItemDefinition>();
        abia.uniqueItemDefs = new List<ItemDefinition>();
        abia.shoesItemDefs = new List<ItemDefinition>();
        abia.hairstyles = new List<GirlHairstyleSubDefinition> { new GirlHairstyleSubDefinition() };
        abia.outfits = new List<GirlOutfitSubDefinition> { new GirlOutfitSubDefinition() };

        girls[1] = lola;
        girls[11] = abia;
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 1);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 11);

        var pair = CreateUnityDef<GirlPairDefinition>();
        pair.id = 1;
        pair.girlDefinitionOne = lola;
        pair.girlDefinitionTwo = abia;
        pair.specialPair = false;
        pairs[1] = pair;
        ModInterface.Data.RegisterDefaultData(GameDataType.GirlPair, 1);

        var code = CreateUnityDef<CodeDefinition>();
        code.id = 13;
        code.codeHash = "SECRET_HASH_13";
        code.codeType = CodeType.UNLOCK;
        codes[13] = code;
        ModInterface.Data.RegisterDefaultData(GameDataType.Code, 13);

        var provider = new GameDefinitionProvider(
            gameData,
            new Dictionary<RelativeId, IItemStoreHandler>(),
            new Dictionary<RelativeId, IItemGiftHandler>(),
            new Dictionary<RelativeId, IAffection>(),
            new Dictionary<RelativeId, IPuzzleResource>(),
            new Dictionary<RelativeId, ITokenHandler>(),
            new Dictionary<RelativeId, IPuzzleStatusGirlState>(),
            new Dictionary<RelativeId, UiDollSpecialEffect>(),
            new GameStateFactoryRegistry(),
            new Dictionary<RelativeId, IPuzzleStateFactory>(),
            new List<IExpInfo>());
        ModInterface.SetGameDataForTesting(provider);

        var playerFile = CreateUninitializedPlayerFile();
        playerFile.girls.Add(CreateUninitializedPlayerFileGirl(lola));
        playerFile.girls.Add(CreateUninitializedPlayerFileGirl(abia));
        playerFile.girlPairs.Add(CreateUninitializedPlayerFileGirlPair(pair));

        var playerData = new PlayerData();
        playerData.files.Add(playerFile);

        var persistence = TestFixtures.CreateUninitialized<GamePersistence>();
        f_persistenceData.SetValue(persistence, playerData);
        f_persistenceIndex.SetValue(persistence, 0);
        f_gamePersistence.SetValue(null, persistence);

        CommandContext.PlayerFileProvider = () => playerFile;
        CommandContext.PlayerDataProvider = () => playerData;

        return new TestFixtureData
        {
            GameData = gameData,
            PlayerFile = playerFile,
            PlayerData = playerData,
            Lola = lola,
            Abia = abia,
            Pair = pair,
            Orchid = orchid,
            Baggage = baggage,
            UniqueGift = uniqueGift,
            Shoes = shoes,
            DateGift = dateGift,
            Code = code,
        };
    }

    private static PlayerFile CreateUninitializedPlayerFile()
    {
        var pf = TestFixtures.CreateUninitialized<PlayerFile>();
        f_fruitCounts.SetValue(pf, new int[4]);
        f_affectionLevelExps.SetValue(pf, new int[4]);
        pf.girls = new List<PlayerFileGirl>();
        pf.girlPairs = new List<PlayerFileGirlPair>();
        pf.metGirlPairs = new List<GirlPairDefinition>();
        pf.completedGirlPairs = new List<GirlPairDefinition>();
        pf.finderSlots = new List<PlayerFileFinderSlot>();
        pf.inventorySlots = new List<PlayerFileInventorySlot>();
        pf.storeProducts = new List<PlayerFileStoreProduct>();
        pf.flags = new List<PlayerFileFlag>();
        return pf;
    }

    private static PlayerFileGirl CreateUninitializedPlayerFileGirl(GirlDefinition girl)
    {
        var pfg = TestFixtures.CreateUninitialized<PlayerFileGirl>();
        pfg.girlDefinition = girl;
        f_learnedBaggage.SetValue(pfg, new List<int>());
        f_receivedUniques.SetValue(pfg, new List<int>());
        f_receivedShoes.SetValue(pfg, new List<int>());
        f_learnedFavs.SetValue(pfg, new List<int>());
        f_unlockedHairstyles.SetValue(pfg, new List<int>());
        f_unlockedOutfits.SetValue(pfg, new List<int>());
        f_recentHerQuestions.SetValue(pfg, new List<int>());
        f_dateGiftSlots.SetValue(pfg, new List<PlayerFileInventorySlot>());
        return pfg;
    }

    private static PlayerFileGirlPair CreateUninitializedPlayerFileGirlPair(GirlPairDefinition pair)
    {
        var pfgp = TestFixtures.CreateUninitialized<PlayerFileGirlPair>();
        pfgp.girlPairDefinition = pair;
        pfgp.relationshipType = GirlPairRelationshipType.UNKNOWN;
        typeof(PlayerFileGirlPair).GetField("_learnedFavs", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pfgp, new List<int>());
        typeof(PlayerFileGirlPair).GetField("_recentFavQuestions", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pfgp, new List<int>());
        return pfgp;
    }

    [Fact]
    public void CommandCrypto_EncryptAndTryDecrypt_RoundTripsAndSurvivesUppercase()
    {
        const string key = "76561198012345678";
        const string command = "batch \"give_item \\\"Blue Orchid\\\" 2\" \"gain_level talent 1\"";

        var encryptedA = CommandCrypto.Encrypt(command, key);
        var encryptedB = CommandCrypto.Encrypt(command, key);

        Assert.NotEqual(encryptedA, encryptedB);
        Assert.Equal(encryptedA.ToUpperInvariant(), encryptedA);

        Assert.True(CommandCrypto.TryDecrypt(encryptedA, key, out var decrypted));
        Assert.Equal(command, decrypted);

        // Phone uppercasing compatibility
        Assert.True(CommandCrypto.TryDecrypt(encryptedA.ToLowerInvariant(), key, out var decryptedLower));
        Assert.Equal(command, decryptedLower);

        // Wrong key or tampered payload fails authentication cleanly
        Assert.False(CommandCrypto.TryDecrypt(encryptedA, "76561198099999999", out _));
        var tampered = (encryptedA[0] == 'A' ? 'B' : 'A') + encryptedA.Substring(1);
        Assert.False(CommandCrypto.TryDecrypt(tampered, key, out _));
        Assert.False(CommandCrypto.TryDecrypt("NOT_VALID_BASE32!", key, out _));
    }

    [Fact]
    public void CommandCrypto_HashSha256_AndMatchesSha256_WorkWithSalt()
    {
        var hash = CommandCrypto.HashSha256("76561198012345678", "my_salt");
        Assert.Equal(64, hash.Length);
        Assert.True(CommandCrypto.MatchesSha256("76561198012345678", hash.ToLowerInvariant(), "my_salt"));
        Assert.False(CommandCrypto.MatchesSha256("76561198012345678", hash, "other_salt"));
        Assert.False(CommandCrypto.MatchesSha256("76561198000000000", hash, "my_salt"));
    }

    [Fact]
    public void CommandParser_ParsesQuotedAndSlashCommandLines()
    {
        Assert.True(CommandParser.ParseCommandLine("/give_item \"Blue Orchid\" 3", out var name, out var args));
        Assert.Equal("give_item", name);
        Assert.Equal(new[] { "Blue Orchid", "3" }, args);

        Assert.True(CommandParser.ParseCommandLine("  /echo \"hello \\\"world\\\"\"  ", out name, out args));
        Assert.Equal("echo", name);
        Assert.Equal(new[] { "hello \"world\"" }, args);

        Assert.False(CommandParser.ParseCommandLine("/", out _, out _));
        Assert.False(CommandParser.ParseCommandLine("   ", out _, out _));
    }

    [Fact]
    public void CommandsAndEcho_AreCaseInsensitive_AndListAllCommands()
    {
        SetupEnvironment();

        Assert.True(ModInterface.TryExecuteCommandLine("commands", out var listResult));
        Assert.Contains("batch", listResult);
        Assert.Contains("decrypt", listResult);
        Assert.Contains("give_item", listResult);

        Assert.True(ModInterface.TryExecuteCommandLine("/commands decrypt", out var filteredResult));
        Assert.Contains("steam_decrypt", filteredResult);
        Assert.DoesNotContain("give_item", filteredResult);

        Assert.True(ModInterface.TryExecuteCommandLine("/help ECHO", out var helpEcho));
        Assert.Contains("Repeats", helpEcho);

        Assert.True(ModInterface.TryExecuteCommand("Echo", new[] { "hi", "there" }, out var echoOut));
        Assert.Equal("hi there", echoOut);
    }

    [Fact]
    public void BatchCommand_RunsQuotedAndSemicolonLists_AndGuardsRecursion()
    {
        var env = SetupEnvironment();

        Assert.True(ModInterface.TryExecuteCommandLine(
            "/batch \"give_fruit talent 5\" \"set_flag vip 42\"",
            out var batchResult));
        Assert.Contains("Ran 2/2", batchResult);
        Assert.Equal(5, env.PlayerFile.GetFruitCount(PuzzleAffectionType.TALENT));
        Assert.Equal(42, env.PlayerFile.GetFlagValue("vip"));

        Assert.True(ModInterface.TryExecuteCommandLine(
            "/batch give_fruit romance 3 ; set_story 7",
            out _));
        Assert.Equal(3, env.PlayerFile.GetFruitCount(PuzzleAffectionType.ROMANCE));
        Assert.Equal(7, env.PlayerFile.storyProgress);

        // Stop on error by default
        Assert.False(ModInterface.TryExecuteCommandLine(
            "/batch \"nonexistent_cmd\" \"set_flag should_not_run 1\"",
            out _));
        Assert.Equal(-1, env.PlayerFile.GetFlagValue("should_not_run"));

        // Continue on error with -c
        Assert.False(ModInterface.TryExecuteCommandLine(
            "/batch -c \"nonexistent_cmd\" \"set_flag should_run 1\"",
            out _));
        Assert.Equal(1, env.PlayerFile.GetFlagValue("should_run"));

        // Recursion depth guard (>16 nested invocations)
        var nested = "echo ok";
        for (var i = 0; i < 18; i++)
        {
            nested = $"batch \"{nested.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
        }

        Assert.False(ModInterface.TryExecuteCommandLine(nested, out var depthError));
        Assert.Contains("recursion depth", depthError);
    }

    [Fact]
    public void Decrypt_And_SteamIdCommands_WorkEndToEnd()
    {
        var env = SetupEnvironment();
        const ulong targetSteamId = 76561198012345678UL;
        const string salt = "easter_salt";

        var plainCmd = "batch \"give_item \\\"Blue Orchid\\\" 2\" \"gain_level talent 2\" \"set_flag unlocked_secret 1\"";
        var key = CommandCrypto.BuildSteamKey(targetSteamId, salt);
        var encrypted = CommandCrypto.Encrypt(plainCmd, key);

        // Direct decrypt command with explicit key
        Assert.True(ModInterface.TryExecuteCommandLine($"/decrypt {key} {encrypted}", out var decryptOut));
        Assert.Contains("Ran 3/3", decryptOut);
        Assert.Equal(2, env.PlayerFile.GetInventoryItemCount(env.Orchid, false));
        Assert.Equal(3, env.PlayerFile.GetAffectionLevel(PuzzleAffectionType.TALENT));
        Assert.Equal(1, env.PlayerFile.GetFlagValue("unlocked_secret"));

        // Wrong key fails
        Assert.False(ModInterface.TryExecuteCommandLine($"/decrypt WRONG_KEY {encrypted}", out _));

        // Steam-ID-keyed execution: wrong Steam ID fails
        CommandCrypto.SteamIdOverrideForTesting = () => 76561198099999999UL;
        Assert.False(ModInterface.TryExecuteCommandLine($"/steam_decrypt {encrypted} {salt}", out _));

        // Matching Steam ID succeeds
        var secondEncrypted = CommandCrypto.Encrypt("give_fruit sexuality 9", key);
        CommandCrypto.SteamIdOverrideForTesting = () => targetSteamId;
        Assert.True(ModInterface.TryExecuteCommandLine($"/steam_decrypt {secondEncrypted} {salt}", out _));
        Assert.Equal(9, env.PlayerFile.GetFruitCount(PuzzleAffectionType.SEXUALITY));

        // steam_id & if_steam
        Assert.True(ModInterface.TryExecuteCommandLine("/steam_id", out var steamIdOut));
        Assert.Contains(targetSteamId.ToString(), steamIdOut);

        var hash = CommandCrypto.HashSha256(targetSteamId.ToString(), salt);
        Assert.True(ModInterface.TryExecuteCommandLine($"/if_steam {hash} salt:{salt} set_flag matched 7", out _));
        Assert.Equal(7, env.PlayerFile.GetFlagValue("matched"));

        CommandCrypto.SteamIdOverrideForTesting = () => 76561198000000001UL;
        Assert.False(ModInterface.TryExecuteCommandLine($"/if_steam {hash} salt:{salt} set_flag matched 99", out _));
        Assert.Equal(7, env.PlayerFile.GetFlagValue("matched"));
    }

    [Fact]
    public void GameplayCommands_ModifyItemsLevelsGirlsPairsAndFlags()
    {
        var env = SetupEnvironment();

        // Inventory commands
        Assert.True(ModInterface.TryExecuteCommandLine("/give_item -1.1 3", out _));
        Assert.Equal(3, env.PlayerFile.GetInventoryItemCount(env.Orchid, false));
        Assert.True(ModInterface.TryExecuteCommandLine("/remove_item blue_orchid 2", out _));
        Assert.Equal(1, env.PlayerFile.GetInventoryItemCount(env.Orchid, false));
        Assert.True(ModInterface.TryExecuteCommandLine("/clear_inventory", out _));
        Assert.Equal(0, env.PlayerFile.GetInventoryItemCount(env.Orchid, false));

        // Date gift, unique, shoes
        Assert.True(ModInterface.TryExecuteCommandLine("/give_date_gift lola \"Magic Wand\" 2", out _));
        Assert.Equal(env.DateGift, env.PlayerFile.GetPlayerFileGirl(env.Lola).GetPlayerFileDateGiftSlot(2).itemDefinition);

        Assert.True(ModInterface.TryExecuteCommandLine("/give_unique lola * --force", out _));
        Assert.True(env.PlayerFile.GetPlayerFileGirl(env.Lola).HasUnique(env.UniqueGift));
        Assert.True(ModInterface.TryExecuteCommandLine("/give_shoes lola \"Girly Pumps\" --force", out _));
        Assert.True(env.PlayerFile.GetPlayerFileGirl(env.Lola).HasShoes(env.Shoes));

        // Levels & EXP
        Assert.True(ModInterface.TryExecuteCommandLine("/gain_level flirtation 2", out _));
        Assert.Equal(3, env.PlayerFile.GetAffectionLevel(PuzzleAffectionType.FLIRTATION));
        Assert.True(ModInterface.TryExecuteCommandLine("/add_exp romance 6", out _));
        Assert.Equal(2, env.PlayerFile.GetAffectionLevel(PuzzleAffectionType.ROMANCE));

        // Girls, pairs, styles, stamina freeze, daytime, code
        Assert.True(ModInterface.TryExecuteCommandLine("/meet_girl * true", out _));
        Assert.True(env.PlayerFile.GetPlayerFileGirl(env.Lola).playerMet);
        Assert.True(env.PlayerFile.GetPlayerFileGirl(env.Abia).playerMet);

        Assert.True(ModInterface.TryExecuteCommandLine("/set_girl_rel lola 50 3", out _));
        Assert.Equal(50, env.PlayerFile.GetPlayerFileGirl(env.Lola).relationshipPoints);
        Assert.Equal(3, env.PlayerFile.GetPlayerFileGirl(env.Lola).relationshipUpCount);

        Assert.True(ModInterface.TryExecuteCommandLine("/set_pair_rel lola+abia lovers", out _));
        Assert.Equal(GirlPairRelationshipType.LOVERS, env.PlayerFile.GetPlayerFileGirlPair(env.Pair).relationshipType);
        Assert.Contains(env.Pair, env.PlayerFile.completedGirlPairs);

        Assert.True(ModInterface.TryExecuteCommandLine("/unlock_style lola both 1", out _));
        Assert.True(env.PlayerFile.GetPlayerFileGirl(env.Lola).IsHairstyleUnlocked(1));
        Assert.True(env.PlayerFile.GetPlayerFileGirl(env.Lola).IsOutfitUnlocked(1));

        Assert.True(ModInterface.TryExecuteCommandLine("/set_stamina_freeze lola 6", out _));
        Assert.Equal(6, env.PlayerFile.GetPlayerFileGirl(env.Lola).staminaFreeze);

        Assert.True(ModInterface.TryExecuteCommandLine("/set_daytime evening", out _));
        Assert.Equal((int)ClockDaytimeType.EVENING, env.PlayerFile.daytimeElapsed % 4);

        Assert.True(ModInterface.TryExecuteCommandLine("/unlock_code 13 on", out _));
        Assert.Contains(env.Code, env.PlayerData.unlockedCodes);
        Assert.True(ModInterface.TryExecuteCommandLine("/unlock_code SECRET_HASH_13 toggle", out _));
        Assert.DoesNotContain(env.Code, env.PlayerData.unlockedCodes);
    }

    [Fact]
    public void SteamCommandRegistry_RegistersMultipleCommands_AndExecutesOnceOnStartup()
    {
        var env = SetupEnvironment();
        const ulong targetSteamId = 76561198012345678UL;
        const ulong otherSteamId = 76561198099999999UL;
        var targetMd5 = MD5Utility.Encrypt(targetSteamId.ToString());

        var encryptedOne = CommandCrypto.Encrypt("set_flag steam_reg_one 11", targetSteamId.ToString());
        var encryptedTwo = CommandCrypto.Encrypt("set_flag steam_reg_two 22", targetSteamId.ToString());
        var encryptedWrongKey = CommandCrypto.Encrypt("set_flag steam_reg_bad 99", otherSteamId.ToString());

        // Case-insensitive MD5 hash support + multiple registrations per hash
        ModInterface.RegisterSteamCommand(targetMd5.ToLowerInvariant(), encryptedWrongKey);
        ModInterface.RegisterSteamCommand(targetMd5, encryptedOne);
        ModInterface.SteamCommands.Register(targetMd5, encryptedTwo);

        Assert.True(ModInterface.SteamCommands.ContainsHash(targetMd5));
        Assert.True(ModInterface.SteamCommands.TryGetEncryptedCommands(targetMd5, out var registered));
        Assert.Equal(3, registered.Count);

        // No Steam ID -> executes nothing
        CommandCrypto.SteamIdOverrideForTesting = () => null;
        Assert.Equal(0, ModInterface.SteamCommands.ExecuteForCurrentSteamId());
        Assert.Equal(-1, env.PlayerFile.GetFlagValue("steam_reg_one"));

        // Different Steam ID -> executes nothing
        CommandCrypto.SteamIdOverrideForTesting = () => otherSteamId;
        Assert.Equal(0, ModInterface.SteamCommands.ExecuteForCurrentSteamId());
        Assert.Equal(-1, env.PlayerFile.GetFlagValue("steam_reg_one"));

        // Matching Steam ID -> decrypts and runs valid commands, skips invalid key cleanly, and runs once on startup
        CommandCrypto.SteamIdOverrideForTesting = () => targetSteamId;
        ModInterface.ExecuteStartupSteamCommands();
        Assert.Equal(-1, env.PlayerFile.GetFlagValue("steam_reg_bad"));
        Assert.Equal(11, env.PlayerFile.GetFlagValue("steam_reg_one"));
        Assert.Equal(22, env.PlayerFile.GetFlagValue("steam_reg_two"));

        // Reset flag and confirm one-shot startup guard does not re-execute
        env.PlayerFile.SetFlagValue("steam_reg_one", 0);
        ModInterface.ExecuteStartupSteamCommands();
        Assert.Equal(0, env.PlayerFile.GetFlagValue("steam_reg_one"));
    }

    [Fact]
    public void InfoPopup_And_PlayGreeting_Commands_WorkAloneAndViaEncryptedBatch()
    {
        var env = SetupEnvironment();

        // Populate GreetingMorning dialog trigger with a clip for Lola (tab 1)
        var dt = CreateUnityDef<DialogTriggerDefinition>();
        dt.id = DialogTriggerId.GreetingMorning.LocalId;
        dt.dialogLineSets = new List<DialogTriggerLineSet>
        {
            new DialogTriggerLineSet(), // index 0: default
            new DialogTriggerLineSet(), // index 1: Lola
        };
        var lolaClip = CreateUnityDef<UnityEngine.AudioClip>();
        dt.dialogLineSets[1].dialogLines.Add(new DialogLine
        {
            dialogText = "Good morning!",
            audioClip = lolaClip,
        });

        var dtData = (DialogTriggerData)f_dtData.GetValue(env.GameData);
        var dtDict = (Dictionary<int, DialogTriggerDefinition>)f_dtDict.GetValue(dtData);
        dtDict[dt.id] = dt;
        ModInterface.Data.RegisterDefaultData(GameDataType.DialogTrigger, dt.id);

        string shownMessage = null;
        string shownTitle = null;
        CommandContext.InfoPopupAction = (msg, title) =>
        {
            shownMessage = msg;
            shownTitle = title;
        };

        UnityEngine.AudioClip playedClip = null;
        float playedVolume = 0f;
        CommandContext.PlayVoiceAction = (clip, volume) =>
        {
            playedClip = clip;
            playedVolume = volume;
        };

        const ulong targetSteamId = 76561198012345678UL;
        var hash = MD5Utility.Encrypt(targetSteamId.ToString());
        var encryptedBatch = CommandCrypto.Encrypt(
            "batch \"info_popup \\\"Hello World\\\"\" \"play_greeting\"",
            targetSteamId.ToString());

        ModInterface.RegisterSteamCommand(hash, encryptedBatch);
        CommandCrypto.SteamIdOverrideForTesting = () => targetSteamId;

        ModInterface.ExecuteStartupSteamCommands();

        Assert.Equal("Hello World", shownMessage);
        Assert.Equal("INFORMATION", shownTitle);
        Assert.Same(lolaClip, playedClip);
        Assert.Equal(env.Lola.voiceVolume, playedVolume);

        // Missing message fails cleanly
        Assert.False(ModInterface.TryExecuteCommandLine("/info_popup", out _));

        // Explicit girl lookup works and missing girl fails cleanly
        playedClip = null;
        Assert.True(ModInterface.TryExecuteCommandLine("/play_greeting lola", out _));
        Assert.Same(lolaClip, playedClip);
        Assert.False(ModInterface.TryExecuteCommandLine("/play_greeting abia", out _));

        // Uppercase command & argument casing (as typed in the Cellphone Code App) works identically
        playedClip = null;
        shownMessage = null;
        Assert.True(ModInterface.TryExecuteCommandLine("/PLAY_GREETING LOLA", out _));
        Assert.Same(lolaClip, playedClip);
        Assert.True(ModInterface.TryExecuteCommandLine("/INFO_POPUP \"HELLO WORLD\"", out _));
        Assert.Equal("HELLO WORLD", shownMessage);
        Assert.True(ModInterface.TryExecuteCommandLine("/HELP PLAY_GREETING", out var helpText));
        Assert.Contains("play_greeting", helpText);

        // Warning popup command
        string warningMsg = null;
        string warningTitle = null;
        CommandContext.WarningPopupAction = (msg, title) =>
        {
            warningMsg = msg;
            warningTitle = title;
        };
        Assert.True(ModInterface.TryExecuteCommandLine("/WARNING_POPUP Check this", out _));
        Assert.Equal("Check this", warningMsg);
        Assert.Equal("WARNING", warningTitle);
        Assert.False(ModInterface.TryExecuteCommandLine("/warning_popup", out _));

        // Error popup command
        string errorMsg = null;
        string errorTitle = null;
        CommandContext.ErrorPopupAction = (msg, title) =>
        {
            errorMsg = msg;
            errorTitle = title;
        };
        Assert.True(ModInterface.TryExecuteCommandLine("/ERROR_POPUP Something broke", out _));
        Assert.Equal("Something broke", errorMsg);
        Assert.Equal("ERROR", errorTitle);
        Assert.False(ModInterface.TryExecuteCommandLine("/error_popup", out _));
    }

    [Fact]
    public void SteamCommandRegistry_LoadsSingleAndArrayEntriesFromJson()
    {
        var env = SetupEnvironment();
        const ulong targetSteamId = 76561198012345678UL;
        var hash = MD5Utility.Encrypt(targetSteamId.ToString());
        var encOne = CommandCrypto.Encrypt("set_flag json_cmd_1 7", targetSteamId.ToString());
        var encTwo = CommandCrypto.Encrypt("set_flag json_cmd_2 8", targetSteamId.ToString());
        var encThree = CommandCrypto.Encrypt("set_flag json_cmd_3 9", targetSteamId.ToString());

        var tempFile = Path.Combine(Path.GetTempPath(), $"steam_cmds_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(tempFile, $@"{{
  ""{hash}"": ""{encOne}"",
  ""{hash.ToLowerInvariant()}"": [ ""{encTwo}"", ""{encThree}"" ]
}}");

            ModInterface.SteamCommands.LoadFromFile(tempFile);
            CommandCrypto.SteamIdOverrideForTesting = () => targetSteamId;
            ModInterface.ExecuteStartupSteamCommands();

            Assert.Equal(7, env.PlayerFile.GetFlagValue("json_cmd_1"));
            Assert.Equal(8, env.PlayerFile.GetFlagValue("json_cmd_2"));
            Assert.Equal(9, env.PlayerFile.GetFlagValue("json_cmd_3"));
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void UiCellphoneAppCodePatch_HasRequiredHarmonyPatchAttributes()
    {
        var classAttrs = typeof(UiCellphoneAppCodePatch).GetCustomAttributes<HarmonyPatch>(false).ToArray();
        Assert.Contains(classAttrs, a => a.info.declaringType == typeof(UiCellphoneAppCode));

        var prefix = typeof(UiCellphoneAppCodePatch).GetMethod(nameof(UiCellphoneAppCodePatch.OnSubmitButtonPressed_Prefix));
        Assert.NotNull(prefix);
        var prefixAttrs = prefix.GetCustomAttributes<HarmonyPatch>(false).ToArray();
        Assert.Contains(prefixAttrs, a => a.info.methodName == "OnSubmitButtonPressed");
        Assert.NotEmpty(prefix.GetCustomAttributes<HarmonyPrefix>(false));

        var postfix = typeof(UiCellphoneAppCodePatch).GetMethod(nameof(UiCellphoneAppCodePatch.Postfix));
        Assert.NotNull(postfix);
        var postfixAttrs = postfix.GetCustomAttributes<HarmonyPatch>(false).ToArray();
        Assert.Contains(postfixAttrs, a => a.info.methodName == "OnSubmitButtonPressed");
        Assert.NotEmpty(postfix.GetCustomAttributes<HarmonyPostfix>(false));
    }
}
