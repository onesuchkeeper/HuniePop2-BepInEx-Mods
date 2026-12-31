using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.ModGameData;

namespace Hp2BaseMod;
#pragma warning disable HP001 // Deprecated member usage
internal static class DefaultGameDataHandler
{
    // in game this info is stored in the location manager which isn't instantiated at this point
    // I don't love it but for now I'll just copy it here
    private static Dictionary<int, ClockDaytimeType> _locationIdToDateTime = new Dictionary<int, ClockDaytimeType>(){
        {9, ClockDaytimeType.MORNING},
        {10, ClockDaytimeType.MORNING},
        {11, ClockDaytimeType.MORNING},
        {12, ClockDaytimeType.AFTERNOON},
        {13, ClockDaytimeType.AFTERNOON},
        {14, ClockDaytimeType.AFTERNOON},
        {15, ClockDaytimeType.EVENING},
        {16, ClockDaytimeType.EVENING},
        {17, ClockDaytimeType.EVENING},
        {18, ClockDaytimeType.NIGHT},
        {19, ClockDaytimeType.NIGHT},
        {20, ClockDaytimeType.NIGHT},
    };

    private static HashSet<int> _specialDateLocationIds = new HashSet<int>(){
        23, //outer space
        26, //airplane bathroom
    };

    public static GameDataContext CollectDefaultData(GameData gameData, GameDefinitionProvider gameDefinitionProvider)
    {
        //grab dicts
        var abilityDataDict = GetDataDict<AbilityDefinition>(gameData, typeof(AbilityData), "_abilityData");
        var ailmentDataDict = GetDataDict<AilmentDefinition>(gameData, typeof(AilmentData), "_ailmentData");
        var codeDataDict = GetDataDict<CodeDefinition>(gameData, typeof(CodeData), "_codeData");
        var cutsceneDataDict = GetDataDict<CutsceneDefinition>(gameData, typeof(CutsceneData), "_cutsceneData");
        var dialogTriggerDataDict = GetDataDict<DialogTriggerDefinition>(gameData, typeof(DialogTriggerData), "_dialogTriggerData");
        var dlcDataDict = GetDataDict<DlcDefinition>(gameData, typeof(DlcData), "_dlcData");
        var energyDataDict = GetDataDict<EnergyDefinition>(gameData, typeof(EnergyData), "_energyData");
        var girlDataDict = GetDataDict<GirlDefinition>(gameData, typeof(GirlData), "_girlData");
        var girlPairDataDict = GetDataDict<GirlPairDefinition>(gameData, typeof(GirlPairData), "_girlPairData");
        var itemDataDict = GetDataDict<ItemDefinition>(gameData, typeof(ItemData), "_itemData");
        var locationDataDict = GetDataDict<LocationDefinition>(gameData, typeof(LocationData), "_locationData");
        var photoDataDict = GetDataDict<PhotoDefinition>(gameData, typeof(PhotoData), "_photoData");
        var questionDataDict = GetDataDict<QuestionDefinition>(gameData, typeof(QuestionData), "_questionData");
        var tokenDataDict = GetDataDict<TokenDefinition>(gameData, typeof(TokenData), "_tokenData");
        var puzzleResources = gameDefinitionProvider._puzzleResources ?? throw new Exception("Puzzle Resources");
        var tokenHandlers = gameDefinitionProvider._tokenHandlers ?? throw new Exception("Token Handlers");
        var dollSpecialEffects = gameDefinitionProvider._dollSpecialEffects;
        var affections = gameDefinitionProvider._affections;
        var itemGiftHandlers = gameDefinitionProvider._itemGiftHandlers;
        var itemStoreHandlers = gameDefinitionProvider._itemStoreHandlers;
        var gameStates = gameDefinitionProvider._gameStates;
        var puzzleStates = gameDefinitionProvider._puzzleStates;
        var puzzleTypes = gameDefinitionProvider._puzzleTypes;

        // register default sub data
        using (ModInterface.Log.MakeIndent("registering default sub data"))
        {
            using (ModInterface.Log.MakeIndent("Game State"))
            {
                gameStates.Register(GameStateId.Hub, new GameStateHub.Factory());
                gameStates.Register(GameStateId.Puzzle, new GameStatePuzzle.Factory());
                gameStates.Register(GameStateId.Sim, new GameStateSim.Factory());
                gameStates.Register(GameStateId.Special, new GameStateSpecial.Factory());
                gameStates.Register(GameStateId.Title, new GameStateTitle.Factory());
                gameStates.Register(GameStateId.Loading, new GameStateLoading.Factory());
            }

            using (ModInterface.Log.MakeIndent("Puzzle State"))
            {
                void RegisterDefaultPuzzleType(RelativeId id, IPuzzleStateFactory factory, PuzzleTypeDescriptor descriptor)
                {
                    descriptor.Id = id;
                    puzzleStates[id] = factory;
                    puzzleTypes[id] = descriptor;
                }

                RegisterDefaultPuzzleType(PuzzleStateId.Normal, new PuzzleStateNormal.Factory(), new PuzzleTypeDescriptor
                {
                    Name = "Normal Date",
                    Description = "Standard date with any 2 characters (optional pair metadata).",
                    InputRequirement = PuzzleInputRequirement.TwoGirls
                });

                RegisterDefaultPuzzleType(PuzzleStateId.Boss, new PuzzleStateBoss.Factory(), new PuzzleTypeDescriptor
                {
                    Name = "Boss Date",
                    Description = "Multi-round gauntlet ending with a boss bonus round.",
                    InputRequirement = PuzzleInputRequirement.ManyPairs,
                    MinPairs = 2
                });

                RegisterDefaultPuzzleType(PuzzleStateId.Nonstop, new PuzzleStateNonstop.Factory(), new PuzzleTypeDescriptor
                {
                    Name = "Non-Stop",
                    Description = "Endless multi-round date drawing random pairings from a character pool.",
                    InputRequirement = PuzzleInputRequirement.GirlPool,
                    MinGirls = 2
                });

                RegisterDefaultPuzzleType(PuzzleStateId.Tutorial, new PuzzleStateTutorial.Factory(), new PuzzleTypeDescriptor
                {
                    Name = "Tutorial",
                    Description = "Scripted tutorial date (Lola & Kyu, default 9x7 grid).",
                    InputRequirement = PuzzleInputRequirement.None,
                    SupportsBaggage = false,
                    SupportsInventoryItems = false,
                    SupportsRelationshipStatus = false,
                    SupportsGridSize = false
                });
            }

            using (ModInterface.Log.MakeIndent("Affection"))
            {
                affections[PuzzleAffectionId.Talent] = new Affection(PuzzleAffectionId.Talent, "TALENT", FruitId.Talent, [
                    new RelativeId(-1, 1),
                    new RelativeId(-1, 2),
                    new RelativeId(-1, 3),
                    new RelativeId(-1, 4),
                    new RelativeId(-1, 5),
                ]);
                affections[PuzzleAffectionId.Flirtation] = new Affection(PuzzleAffectionId.Flirtation, "FLIRTATION", FruitId.Flirtation, [
                    new RelativeId(-1, 6),
                    new RelativeId(-1, 7),
                    new RelativeId(-1, 8),
                    new RelativeId(-1, 9),
                    new RelativeId(-1, 10),
                ]);
                affections[PuzzleAffectionId.Romance] = new Affection(PuzzleAffectionId.Romance, "ROMANCE", FruitId.Romance, [
                    new RelativeId(-1, 11),
                    new RelativeId(-1, 12),
                    new RelativeId(-1, 13),
                    new RelativeId(-1, 14),
                    new RelativeId(-1, 15),
                ]);
                affections[PuzzleAffectionId.Sexuality] = new Affection(PuzzleAffectionId.Sexuality, "SEXUALITY", FruitId.Sexuality, [
                    new RelativeId(-1, 16),
                    new RelativeId(-1, 17),
                    new RelativeId(-1, 18),
                    new RelativeId(-1, 19),
                    new RelativeId(-1, 20),
                ]);
            }

            using (ModInterface.Log.MakeIndent("Item Handlers"))
            {
                itemGiftHandlers[ItemGiftHandlerId.SmoothieFlirtation] = new SmoothieItemHandler(PuzzleAffectionId.Flirtation);
                itemGiftHandlers[ItemGiftHandlerId.SmoothieRomance] = new SmoothieItemHandler(PuzzleAffectionId.Romance);
                itemGiftHandlers[ItemGiftHandlerId.SmoothieSexuality] = new SmoothieItemHandler(PuzzleAffectionId.Sexuality);
                itemGiftHandlers[ItemGiftHandlerId.SmoothieTalent] = new SmoothieItemHandler(PuzzleAffectionId.Talent);
                itemGiftHandlers[ItemGiftHandlerId.DateGift] = new DateGiftItemHandler();
                itemGiftHandlers[ItemGiftHandlerId.Food] = new FoodItemHandler();
                itemGiftHandlers[ItemGiftHandlerId.StaminaFood] = new StaminaFoodItemHandler();
                itemGiftHandlers[ItemGiftHandlerId.Shoes] = new ShoesItemHandler();
                itemGiftHandlers[ItemGiftHandlerId.Uniques] = new UniqueItemHandler();
                itemGiftHandlers[ItemGiftHandlerId.Misc] = new MiscItemHandler();

                itemStoreHandlers[ItemTypeId.DateGift] = new DateGiftStoreHandler();
                itemStoreHandlers[ItemTypeId.Food] = new FoodStoreHandler();
                itemStoreHandlers[ItemTypeId.Shoe] = new ShoeItemStoreHandler();
                itemStoreHandlers[ItemTypeId.Smoothie] = new SmoothieStoreHandler();
                itemStoreHandlers[ItemTypeId.Unique] = new UniqueItemStoreHandler();
                itemStoreHandlers[ItemTypeId.Misc] = new MiscItemStoreHandler();
            }

            using (ModInterface.Log.MakeIndent("Puzzle Status Girl States"))
            {
                var puzzleGirlStates = gameDefinitionProvider._puzzleStatusGirlStates;
                puzzleGirlStates[PuzzleStatusGirlStateId.Normal] = new NormalGirlState();
                puzzleGirlStates[PuzzleStatusGirlStateId.Upset] = new UpsetGirlState();
                puzzleGirlStates[PuzzleStatusGirlStateId.Exhausted] = new ExhaustedGirlState();
            }

            using (ModInterface.Log.MakeIndent("girls"))
            {
                var herQuestionsDt = dialogTriggerDataDict[DialogTriggerId.HerQuestion.LocalId];
                var herQuestionsDtExp = herQuestionsDt.GetExpansion();
                var herQuestionsGoodRespDt = dialogTriggerDataDict[DialogTriggerId.HerQuestionGoodResponse.LocalId];
                var herQuestionsGoodRespDtExp = herQuestionsGoodRespDt.GetExpansion();
                var herQuestionsBadRespDt = dialogTriggerDataDict[DialogTriggerId.HerQuestionBadResponse.LocalId];
                var herQuestionsBadRespDtExp = herQuestionsBadRespDt.GetExpansion();

                var dateGreetingDt = dialogTriggerDataDict[DialogTriggerId.DateGreeting.LocalId];
                var dateGreetingDtExp = dateGreetingDt.GetExpansion();

                ExpandedGirlDefinition.DialogTriggerIndexes.MapRelativeIdRange(girlDataDict.Count, 1);

                foreach (var girl in girlDataDict.Values)
                {
                    using (ModInterface.Log.MakeIndent($"runtime id: {girl.id}, Name: {girl.girlName}, DialogTriggerTab: {girl.dialogTriggerTab}"))
                    {
                        void defaultStyleExpansion(ExpandedStyleDefinition expansion, int index)
                        {
                            expansion.IsNSFW = false;
                            expansion.IsPurchased = index > 6;
                            expansion.IsCodeUnlocked = index == 6;
                        }

                        var id = new RelativeId(-1, girl.id);
                        var expansion = girl.GetExpansion();

                        switch (girl.favoriteAffectionType)
                        {
                            case PuzzleAffectionType.TALENT:
                                expansion.FavAffection = affections[PuzzleAffectionId.Talent];
                                break;
                            case PuzzleAffectionType.FLIRTATION:
                                expansion.FavAffection = affections[PuzzleAffectionId.Flirtation];
                                break;
                            case PuzzleAffectionType.ROMANCE:
                                expansion.FavAffection = affections[PuzzleAffectionId.Romance];
                                break;
                            case PuzzleAffectionType.SEXUALITY:
                                expansion.FavAffection = affections[PuzzleAffectionId.Sexuality];
                                break;
                        }

                        switch (girl.leastFavoriteAffectionType)
                        {
                            case PuzzleAffectionType.TALENT:
                                expansion.LeastFavAffection = affections[PuzzleAffectionId.Talent];
                                break;
                            case PuzzleAffectionType.FLIRTATION:
                                expansion.LeastFavAffection = affections[PuzzleAffectionId.Flirtation];
                                break;
                            case PuzzleAffectionType.ROMANCE:
                                expansion.LeastFavAffection = affections[PuzzleAffectionId.Romance];
                                break;
                            case PuzzleAffectionType.SEXUALITY:
                                expansion.LeastFavAffection = affections[PuzzleAffectionId.Sexuality];
                                break;
                        }

                        if (id == GirlId.Zoey)
                        {
                            expansion.TalkHandler = new TelepathGirlTalkHandler();
                        }
                        else
                        {
                            expansion.TalkHandler = new GirlTalkHandler();
                        }

                        var body = new GirlBodySubDefinition(girl)
                        {
                            BodyName = "HuniePop 2",
                            LocationIdToOutfitId = new() {
                                {LocationId.MassageSpa, new GirlStyleInfo(StyleId.Relaxing)},
                                {LocationId.Aquarium, new GirlStyleInfo(StyleId.Activity)},
                                {LocationId.SecludedCabana, new GirlStyleInfo(StyleId.Relaxing)},
                                {LocationId.PoolsideBar, new GirlStyleInfo(StyleId.Water)},
                                {LocationId.GolfCourse, new GirlStyleInfo(StyleId.Activity)},
                                {LocationId.CruiseShip, new GirlStyleInfo(StyleId.Water)},
                                {LocationId.RooftopLounge, new GirlStyleInfo(StyleId.Romantic)},
                                {LocationId.Casino, new GirlStyleInfo(StyleId.Party)},
                                {LocationId.PrivateTable, new GirlStyleInfo(StyleId.Romantic)},
                                {LocationId.SecretGrotto, new GirlStyleInfo(StyleId.Water)},
                                {LocationId.RoyalSuite, new GirlStyleInfo(StyleId.Sexy)},
                                {LocationId.AirplaneBathroom, new GirlStyleInfo(StyleId.Activity)},
                                {LocationId.OuterSpace, new GirlStyleInfo(StyleId.Sexy)},
                            }
                        };
                        expansion.Bodies.Add(new RelativeId(-1, 0), body);

                        body.PartLookup.MapRelativeIdRange(girl.parts.Count);
                        body.SpecialPartLookup.MapRelativeIdRange(girl.specialParts.Count);

                        expansion.ExpressionLookup.MapRelativeIdRange(girl.expressions.Count);
                        expansion.HairstyleLookup.MapRelativeIdRange(girl.hairstyles.Count);
                        expansion.OutfitLookup.MapRelativeIdRange(girl.outfits.Count);

                        int i = 0;
                        var hairShowingSpecials = new List<RelativeId>();
                        foreach (var hairstyle in girl.hairstyles)
                        {
                            var hairstyleId = expansion.HairstyleLookup[i];
                            var hairstyleExpansion = hairstyle.GetExpansion();
                            defaultStyleExpansion(hairstyleExpansion, i++);

                            if (!hairstyle.hideSpecials)
                            {
                                hairShowingSpecials.Add(hairstyleId);
                            }
                        }

                        i = 0;
                        girl.outfits.ForEach(x => defaultStyleExpansion(x.GetExpansion(), i++));

                        if (id == GirlId.Kyu)
                        {
                            body.BackPos = girl.specialEffectOffset;
                            dollSpecialEffects[SpecialPartId.KyuWingId] = girl.specialEffectPrefab;
                        }
                        else
                        {
                            if (id == GirlId.Moxie)
                            {
                                dollSpecialEffects[SpecialPartId.MoxieWingId] = girl.specialEffectPrefab;
                            }
                            else if (id == GirlId.Jewn)
                            {
                                dollSpecialEffects[SpecialPartId.JewnWingId] = girl.specialEffectPrefab;
                            }

                            body.HeadPos = girl.specialEffectOffset;
                        }

                        foreach (var part in girl.specialParts)
                        {
                            part.GetExpansion().RequiredHairstyles = hairShowingSpecials.ToList();
                        }

                        for (i = 0; i < girl.favAnswers.Count; i++)
                        {
                            expansion.FavQuestionIdToAnswerId[new RelativeId(-1, i + 1)] = new RelativeId(-1, girl.favAnswers[i]);
                        }

                        var herQuestionsSet = herQuestionsDtExp.GetLineSetOrNew(herQuestionsDt, id);
                        var herQuestionsGoodRespSet = herQuestionsGoodRespDtExp.GetLineSetOrNew(herQuestionsGoodRespDt, id);
                        var herQuestionsBadRespSet = herQuestionsBadRespDtExp.GetLineSetOrNew(herQuestionsBadRespDt, id);
                        var dateGreetingSet = dateGreetingDtExp.GetLineSetOrNew(dateGreetingDt, id);

                        expansion.HerQuestionIdToIndex.MapRelativeIdRange(herQuestionsSet.dialogLines.Count);
                        expansion.HerQuestionGoodResponseIdToDtIndex.MapRelativeIdRange(herQuestionsGoodRespSet.dialogLines.Count);
                        expansion.HerQuestionBadResponseIdToDtIndex.MapRelativeIdRange(herQuestionsBadRespSet.dialogLines.Count);
                        expansion.DateGreetingLocIdToDtIndex.MapRelativeIdRange(dateGreetingSet.dialogLines.Count, 0, 9);
                        // MainScene LocationManager.dateLocationDefs orders StripClub (19) before SecretGrotto (18) at indices 9 and 10.
                        if (dateGreetingSet.dialogLines.Count > 10)
                        {
                            expansion.DateGreetingLocIdToDtIndex.ForceMap(LocationId.StripClub, 9);
                            expansion.DateGreetingLocIdToDtIndex.ForceMap(LocationId.SecretGrotto, 10);
                        }
                    }
                }
            }

            using (ModInterface.Log.MakeIndent("pairs"))
            {
                foreach (var def in girlPairDataDict.Values) def.GetExpansion().PairStyle = new PairStyleInfo(def);
            }

            using (ModInterface.Log.MakeIndent("locations"))
            {
                foreach (var def in locationDataDict.Values)
                {
                    ProcessLocationBundleList(def.arriveBundleList);
                    ProcessLocationBundleList(def.departBundleList);

                    var expansion = def.GetExpansion();
                    var locationId = new RelativeId(-1, def.id);

                    if (_specialDateLocationIds.Contains(def.id))
                    {
                        expansion.DefaultStyle = new RelativeId(-1, (int)def.dateGirlStyleType);
                        expansion.StaticBackground = true;
                    }
                    else if (LocationId.NormalDateLocIds.Contains(locationId))
                    {
                        expansion.DefaultStyle = new RelativeId(-1, (int)def.dateGirlStyleType);
                        expansion.StaticBackground = true;
                        expansion.AllowNormal = true;
                        expansion.PostBoss = false;
                        expansion.AllowNonStop = true;
                    }
                    else if (LocationId.SimLocIds.Contains(locationId))
                    {
                        expansion.AllowSim = true;
                    }

                    if (_locationIdToDateTime.TryGetValue(def.id, out var time))
                    {
                        expansion.DateTimes ??= new List<ClockDaytimeType>();
                        expansion.DateTimes.Add(time);
                    }
                }
            }

            using (ModInterface.Log.MakeIndent("Questions"))
            {
                ExpandedQuestionDefinition.DialogTriggerIndexes.MapRelativeIdRange(questionDataDict.Count, 0, 1);

                foreach (var id_def in questionDataDict)
                {
                    var expansion = id_def.Value.GetExpansion();
                    expansion.AnswerLookup.MapRelativeIdRange(id_def.Value.questionAnswers.Count);
                }
            }

            using (ModInterface.Log.MakeIndent("Items"))
            {
                foreach (var item in itemDataDict.Values)
                {
                    var expansion = item.GetExpansion();

                    if (item.storeSectionPreference || item.itemType == ItemType.FRUIT)
                    {
                        switch (item.affectionType)
                        {
                            case PuzzleAffectionType.TALENT:
                                expansion.Affection = affections[PuzzleAffectionId.Talent];
                                break;
                            case PuzzleAffectionType.FLIRTATION:
                                expansion.Affection = affections[PuzzleAffectionId.Flirtation];
                                break;
                            case PuzzleAffectionType.ROMANCE:
                                expansion.Affection = affections[PuzzleAffectionId.Romance];
                                break;
                            case PuzzleAffectionType.SEXUALITY:
                                expansion.Affection = affections[PuzzleAffectionId.Sexuality];
                                break;
                        }
                    }

                    switch (item.itemType)
                    {
                        case ItemType.DATE_GIFT:
                            expansion.StoreHandler = itemStoreHandlers[ItemTypeId.DateGift];
                            expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.DateGift];
                            item.storeCost = 6;
                            expansion.CategoryPrefix = "Date Gift";
                            expansion.IsPerishable = false;
                            break;
                        case ItemType.SMOOTHIE:
                            expansion.StoreHandler = itemStoreHandlers[ItemTypeId.Smoothie];
                            switch (item.affectionType)
                            {
                                case PuzzleAffectionType.TALENT:
                                    expansion.Affection = affections[PuzzleAffectionId.Talent];
                                    expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.SmoothieTalent];
                                    break;
                                case PuzzleAffectionType.FLIRTATION:
                                    expansion.Affection = affections[PuzzleAffectionId.Flirtation];
                                    expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.SmoothieFlirtation];
                                    break;
                                case PuzzleAffectionType.ROMANCE:
                                    expansion.Affection = affections[PuzzleAffectionId.Romance];
                                    expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.SmoothieRomance];
                                    break;
                                case PuzzleAffectionType.SEXUALITY:
                                    expansion.Affection = affections[PuzzleAffectionId.Sexuality];
                                    expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.SmoothieSexuality];
                                    break;
                            }
                            
                            item.storeCost = 5;
                            item.storeSectionPreference = true;
                            expansion.CategoryPrefix = "Smoothie";
                            expansion.IsPerishable = true;
                            break;
                        case ItemType.SHOES:
                            expansion.StoreHandler = itemStoreHandlers[ItemTypeId.Shoe];
                            expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.Shoes];
                            item.storeCost = 4;
                            item.storeSectionPreference = true;
                            expansion.CategoryPrefix = "Shoes";
                            expansion.IsPerishable = false;
                            break;
                        case ItemType.UNIQUE_GIFT:
                            expansion.StoreHandler = itemStoreHandlers[ItemTypeId.Unique];
                            expansion.GiftHandler = itemGiftHandlers[ItemGiftHandlerId.Uniques];
                            item.storeCost = 4;
                            item.storeSectionPreference = true;
                            expansion.CategoryPrefix = "Unique Gift";
                            expansion.IsPerishable = false;
                            break;
                        case ItemType.FOOD:
                            expansion.StoreHandler = itemStoreHandlers[ItemTypeId.Food];
                            expansion.GiftHandler = item.noStaminaCost 
                                ? itemGiftHandlers[ItemGiftHandlerId.StaminaFood]
                                : itemGiftHandlers[ItemGiftHandlerId.Food];
                            expansion.CategoryPrefix = "Food";
                            expansion.IsPerishable = false;
                            break;
                    }
                }
            }

            using (ModInterface.Log.MakeIndent("Puzzle Resources"))
            {
                var flirtation = gameDefinitionProvider.GetToken(TokenId.AffectionFlirtation);
                puzzleResources[PuzzleResourceId.AffectionFlirtation] = new PuzzleResourceAffection(flirtation.resourceName, flirtation.resourceSign, PuzzleResourceId.AffectionFlirtation, PuzzleAffectionId.Flirtation);

                var romance = gameDefinitionProvider.GetToken(TokenId.AffectionRomance);
                puzzleResources[PuzzleResourceId.AffectionRomance] = new PuzzleResourceAffection(romance.resourceName, romance.resourceSign, PuzzleResourceId.AffectionRomance, PuzzleAffectionId.Romance);

                var sexuality = gameDefinitionProvider.GetToken(TokenId.AffectionSexuality);
                puzzleResources[PuzzleResourceId.AffectionSexuality] = new PuzzleResourceAffection(sexuality.resourceName, sexuality.resourceSign, PuzzleResourceId.AffectionSexuality, PuzzleAffectionId.Sexuality);

                var talent = gameDefinitionProvider.GetToken(TokenId.AffectionTalent);
                puzzleResources[PuzzleResourceId.AffectionTalent] = new PuzzleResourceAffection(talent.resourceName, talent.resourceSign, PuzzleResourceId.AffectionTalent, PuzzleAffectionId.Talent);
                
                var joy = gameDefinitionProvider.GetToken(TokenId.Joy);
                puzzleResources[PuzzleResourceId.Moves] = new PuzzleResourceMoves(joy.resourceName, joy.resourceSign);

                var stamina = gameDefinitionProvider.GetToken(TokenId.Stamina);
                puzzleResources[PuzzleResourceId.Stamina] = new PuzzleResourceStamina(stamina.resourceName, stamina.resourceSign);

                var passion = gameDefinitionProvider.GetToken(TokenId.Passion);
                puzzleResources[PuzzleResourceId.Passion] = new PuzzleResourcePassion(passion.resourceName, passion.resourceSign);

                var sentiment = gameDefinitionProvider.GetToken(TokenId.Sentiment);
                puzzleResources[PuzzleResourceId.Sentiment] = new PuzzleResourceSentiment(sentiment.resourceName, sentiment.resourceSign);

                var broken = gameDefinitionProvider.GetToken(TokenId.Broken);
                puzzleResources[PuzzleResourceId.Broken] = new PuzzleResourceBroken(broken.resourceName, broken.resourceSign);
            }

            using (ModInterface.Log.MakeIndent("Token Handlers"))
            {
                var defaultHandler = new BaseTokenHandler();
                tokenHandlers[TokenHandlerId.Default] = defaultHandler;

                var staminaHandler = new TokenStaminaHandler();
                tokenHandlers[TokenHandlerId.Stamina] = staminaHandler;

                var movesHandler = new TokenMovesHandler();
                tokenHandlers[TokenHandlerId.Moves] = movesHandler;
            }

            using (ModInterface.Log.MakeIndent("Tokens"))
            {
                foreach (var token in tokenDataDict.Values)
                {
                    token.GetExpansion().InitInternalDefinition(puzzleResources, tokenHandlers);
                }
            }
        }
    
        return new GameDataContext()
        {
            abilityDataDict = abilityDataDict,
            ailmentDataDict = ailmentDataDict,
            codeDataDict = codeDataDict,
            cutsceneDataDict = cutsceneDataDict,
            dialogTriggerDataDict = dialogTriggerDataDict,
            dlcDataDict = dlcDataDict,
            energyDataDict = energyDataDict,
            girlDataDict = girlDataDict,
            girlPairDataDict = girlPairDataDict,
            itemDataDict = itemDataDict,
            locationDataDict = locationDataDict,
            photoDataDict = photoDataDict,
            questionDataDict = questionDataDict,
            tokenDataDict = tokenDataDict,
            puzzleResources = puzzleResources,
            dollSpecialEffects = dollSpecialEffects
        };
    }

    private static LogicActionChangeState ToChangeState(LogicAction logicAction)
    {
        var targetLoc = logicAction.locationDefinition;
        var targetStatePayload = ResolveGameStatePayload(new RelativeId(-1, targetLoc.id));
        return new LogicActionChangeState(targetStatePayload);
    }

    private static void ProcessLocationBundleList(List<LogicBundle> bundleList)
    {
        if (bundleList == null) return;

        foreach (var bundle in bundleList)
        {
            if (bundle?.actions == null) continue;
            if (bundle.actions.Count == 0) continue;

            var i = 1;
            var firstAction = bundle.actions.First();

            if (firstAction.type == LogicActionType.TRAVEL_TO)
            {
                bundle.actions.Insert(0, ToChangeState(firstAction));
                i = 2;
            }

            for (; i < bundle.actions.Count; i++)
            {
                var action = bundle.actions[i];
                if (action == null) continue;

                if (action.type == LogicActionType.TRAVEL_TO)
                {
                    bundle.actions.Insert(i, ToChangeState(action));
                    i++; // Advance index past the newly inserted action
                }
            }
        }
    }

    private static Dictionary<int, T> GetDataDict<T>(GameData gameData, Type dataType, string dataName)
                => AccessTools.DeclaredField(dataType, "_definitions")
                              .GetValue(AccessTools.DeclaredField(typeof(GameData), dataName)
                              .GetValue(gameData)) as Dictionary<int, T>;

    /// <summary>
    /// The state the base game's logic means when it sends the player to one of the base game's locations. These locations are
    /// all known, so each is answered by its id.
    /// </summary>
    private static IGameStatePayload ResolveGameStatePayload(RelativeId locationId)
    {
        if (locationId == LocationId.OuterSpace) return new GameStatePuzzle.Payload(PuzzleStateId.Boss);
        if (locationId == LocationId.AirplaneBathroom) return new GameStatePuzzle.Payload(PuzzleStateId.Tutorial);
        if (locationId == LocationId.HotelRoom) return new GameStateHub.Payload();
        if (LocationId.SimLocIds.Contains(locationId)) return new GameStateSim.Payload(RelativeId.Default);
        if (LocationId.SpecialLocIds.Contains(locationId)) return new GameStateSpecial.Payload();

        throw new Exception($"No game state is known for the base game location {locationId}");
    }
}