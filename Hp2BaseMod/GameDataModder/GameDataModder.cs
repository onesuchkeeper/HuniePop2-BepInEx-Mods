// Hp2BaseModdedLoader 2021, by OneSuchKeeper

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo.Interface;
using UnityEngine;

namespace Hp2BaseMod
{
    internal static class GameDataModder
    {
        public static void Mod(GameData gameData, GameDefinitionProvider gameDataProvider)
        {
            var steps = ModSteps(gameData, gameDataProvider, null, null, 0);
            while (steps.MoveNext())
            {
            }
        }

        internal static IEnumerator ModSteps(
            GameData gameData,
            GameDefinitionProvider gameDataProvider,
            Action<float, string> onProgress,
            Stopwatch frameTimer,
            int frameBudgetMs)
        {
            var core = ModStepsCore(gameData, gameDataProvider, onProgress, frameTimer, frameBudgetMs);
            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = core.MoveNext();
                }
                catch (Exception e)
                {
                    ModInterface.Log.Error($"{e}");
                    yield break;
                }

                if (!hasNext)
                {
                    yield break;
                }

                yield return core.Current;
            }
        }

        private static IEnumerator ModStepsCore(
            GameData gameData,
            GameDefinitionProvider gameDataProvider,
            Action<float, string> onProgress,
            Stopwatch frameTimer,
            int frameBudgetMs)
        {
            bool ShouldYield() => frameTimer != null && frameTimer.ElapsedMilliseconds >= frameBudgetMs;
            void ResetTimer()
            {
                if (frameTimer != null)
                {
                    frameTimer.Reset();
                    frameTimer.Start();
                }
            }

            ModInterface.Log.Message($"Loaded data sources: [{string.Join(", ", ModInterface.SaveMeta.SourceGUID_Id.Select(x => $"{x.Key} - {x.Value}"))}]");

            var assetProvider = ModInterface.Assets;
            GameDataContext context = null;

            onProgress?.Invoke(0.05f, "Gathering base GameData...");
            using (ModInterface.Log.MakeIndent("Gathering base GameData"))
            {
                context = DefaultGameDataHandler.CollectDefaultData(gameData, gameDataProvider);
                if (ShouldYield()) { ResetTimer(); yield return null; }

                onProgress?.Invoke(0.10f, "Loading internal assets...");
                using (ModInterface.Log.MakeIndent("loading internal assets"))
                {
                    foreach (var entry in context.abilityDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.cutsceneDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.dialogTriggerDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.energyDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.girlDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.itemDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.locationDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.photoDataDict) assetProvider.Load(entry.Value);
                    foreach (var entry in context.tokenDataDict) assetProvider.Load(entry.Value);
                }

                // these are only referenced in the cutscenes
                assetProvider.PhotosWindow = context.cutsceneDataDict[107].steps[4].windowPrefab;
                assetProvider.KyuButtWindow = context.cutsceneDataDict[167].steps[25].windowPrefab;
                assetProvider.ItemNotifierWindow = context.cutsceneDataDict[171].steps[4].windowPrefab;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            using (ModInterface.Log.MakeIndent("Modifying GameData"))
            {
                onProgress?.Invoke(0.16f, "Gathering mod data...");
                // grab data mods
                ModInterface.Log.Message("grabbing data mods from the mod interface");
                ModInterface.Log.IncreaseIndent();

                context.abilityDataMods = ModInterface.DataMod.AbilityDataMods;
                context.ailmentDataMods = ModInterface.DataMod.AilmentDataMods;
                context.codeDataMods = ModInterface.DataMod.CodeDataMods;
                context.cutsceneDataMods = ModInterface.DataMod.CutsceneDataMods;
                context.dialogTriggerDataMods = ModInterface.DataMod.DialogTriggerDataMods;
                context.dlcDataMods = ModInterface.DataMod.DlcDataMods;
                context.energyDataMods = ModInterface.DataMod.EnergyDataMods;
                context.girlDataMods = ModInterface.DataMod.GirlDataMods;
                context.girlPairDataMods = ModInterface.DataMod.GirlPairDataMods;
                context.itemDataMods = ModInterface.DataMod.ItemDataMods;
                context.locationDataMods = ModInterface.DataMod.LocationDataMods;
                context.photoDataMods = ModInterface.DataMod.PhotoDataMods;
                context.questionDataMods = ModInterface.DataMod.QuestionDataMods;
                context.tokenDataMods = ModInterface.DataMod.TokenDataMods;

                GirlSubDataModder.GatherSubMods(context.girlDataMods, out var GirlToBodyToMods, out var dialogLineModsByIdByDialogTriggerByGirlId);
                ModInterface.Log.DecreaseIndent();
                if (ShouldYield()) { ResetTimer(); yield return null; }

                onProgress?.Invoke(0.22f, "Creating modded definitions...");
                // create and register missing empty mods for used ids, all need to exist before any are setup because they reference one another
                using (ModInterface.Log.MakeIndent("creating data for new ids"))
                {
                    PreProcess(context.abilityDataDict, context.abilityDataMods, GameDataType.Ability, assetProvider);
                    PreProcess(context.ailmentDataDict, context.ailmentDataMods, GameDataType.Ailment, assetProvider);
                    PreProcess(context.codeDataDict, context.codeDataMods, GameDataType.Code, assetProvider);
                    PreProcess(context.cutsceneDataDict, context.cutsceneDataMods, GameDataType.Cutscene, assetProvider);
                    PreProcess(context.dialogTriggerDataDict, context.dialogTriggerDataMods, GameDataType.DialogTrigger, assetProvider);
                    PreProcess(context.dlcDataDict, context.dlcDataMods, GameDataType.Dlc, assetProvider);
                    PreProcess(context.energyDataDict, context.energyDataMods, GameDataType.Energy, assetProvider);
                    PreProcess(context.girlDataDict, context.girlDataMods, GameDataType.Girl, assetProvider);
                    PreProcess(context.girlPairDataDict, context.girlPairDataMods, GameDataType.GirlPair, assetProvider);
                    PreProcess(context.itemDataDict, context.itemDataMods, GameDataType.Item, assetProvider);
                    PreProcess(context.locationDataDict, context.locationDataMods, GameDataType.Location, assetProvider);
                    PreProcess(context.photoDataDict, context.photoDataMods, GameDataType.Photo, assetProvider);
                    PreProcess(context.questionDataDict, context.questionDataMods, GameDataType.Question, assetProvider);
                    PreProcess(context.tokenDataDict, context.tokenDataMods, GameDataType.Token, assetProvider);
                }
                if (ShouldYield()) { ResetTimer(); yield return null; }

                onProgress?.Invoke(0.30f, "Cataloging internal assets...");
                using (ModInterface.Log.MakeIndent("cataloging internal assets"))
                {
                    assetProvider.FulfilInternalAssetRequests();
                }
                if (ShouldYield()) { ResetTimer(); yield return null; }

                var applySteps = GameDataModApplicator.ApplyDataModsSteps(
                    gameData,
                    gameDataProvider,
                    assetProvider,
                    context,
                    GirlToBodyToMods,
                    dialogLineModsByIdByDialogTriggerByGirlId,
                    (subProgress, msg) => onProgress?.Invoke(0.35f + subProgress * 0.55f, msg),
                    frameTimer,
                    frameBudgetMs);
                while (applySteps.MoveNext())
                {
                    yield return applySteps.Current;
                }
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.92f, "Verifying GameData integrity...");
            using (ModInterface.Log.MakeIndent("verifying gamedata integrity"))
            {
                var lailani = gameDataProvider.GetGirl(GirlId.Lailani);

                using (ModInterface.Log.MakeIndent("girls"))
                {
                    var favorites = gameDataProvider.GetDialogTrigger(new RelativeId(-1, 5));

                    foreach (var girl in Game.Data.Girls.GetAll())
                    {
                        using (ModInterface.Log.MakeIndent(girl.girlName))
                        {
                            var girlId = girl.ModId();
                            var girlExp = girl.GetExpansion();
                            girl.badFoodTypes ??= new();
                            if (!girl.badFoodTypes.Any())
                            {
                                girl.badFoodTypes.Add((ItemFoodType)(-1));
                            }

                            if (girl.herQuestions.IsNullOrEmpty())
                            {
                                girl.herQuestions = lailani.herQuestions;
                            }
                            girl.uniqueItemDefs ??= new();
                            girl.shoesItemDefs ??= new();
                            girl.baggageItemDefs ??= new();
                            girlExp.TalkHandler ??= new GirlTalkHandler();

                            //Safeguard until custom affection is fully implemented
                            if (girlExp.FavAffection != null)
                            {
                                if (girlExp.FavAffection.Id == PuzzleAffectionId.Talent) girl.favoriteAffectionType = PuzzleAffectionType.TALENT;
                                if (girlExp.FavAffection.Id == PuzzleAffectionId.Flirtation) girl.favoriteAffectionType = PuzzleAffectionType.FLIRTATION;
                                if (girlExp.FavAffection.Id == PuzzleAffectionId.Romance) girl.favoriteAffectionType = PuzzleAffectionType.ROMANCE;
                                if (girlExp.FavAffection.Id == PuzzleAffectionId.Sexuality) girl.favoriteAffectionType = PuzzleAffectionType.SEXUALITY;
                            }

                            if (girlExp.LeastFavAffection != null)
                            {
                                if (girlExp.LeastFavAffection.Id == PuzzleAffectionId.Talent) girl.leastFavoriteAffectionType = PuzzleAffectionType.TALENT;
                                if (girlExp.LeastFavAffection.Id == PuzzleAffectionId.Flirtation) girl.leastFavoriteAffectionType = PuzzleAffectionType.FLIRTATION;
                                if (girlExp.LeastFavAffection.Id == PuzzleAffectionId.Romance) girl.leastFavoriteAffectionType = PuzzleAffectionType.ROMANCE;
                                if (girlExp.LeastFavAffection.Id == PuzzleAffectionId.Sexuality) girl.leastFavoriteAffectionType = PuzzleAffectionType.SEXUALITY;
                            }
                        }
                    }
                }

                using (ModInterface.Log.MakeIndent("items"))
                {
                    foreach (var item in Game.Data.Items.GetAll())
                    {
                        var expansion = item.GetExpansion();
                        expansion.GiftHandler ??= new NonGiftItemHandler();

                        //Safeguard until custom affection is fully implemented
                        if (expansion.Affection != null)
                        {
#pragma warning disable HP001 // Deprecated member usage
                            if (expansion.Affection.Id == PuzzleAffectionId.Talent) item.affectionType = PuzzleAffectionType.TALENT;
                            if (expansion.Affection.Id == PuzzleAffectionId.Flirtation) item.affectionType = PuzzleAffectionType.FLIRTATION;
                            if (expansion.Affection.Id == PuzzleAffectionId.Romance) item.affectionType = PuzzleAffectionType.ROMANCE;
                            if (expansion.Affection.Id == PuzzleAffectionId.Sexuality) item.affectionType = PuzzleAffectionType.SEXUALITY;
#pragma warning restore HP001 // Deprecated member usage
                        }
                    }
                }

                using (ModInterface.Log.MakeIndent("tokens"))
                {
                    var defaultTokenHandler = gameDataProvider._tokenHandlers[TokenHandlerId.Default];
                    
                    foreach (var token in Game.Data.Tokens.GetAll())
                    {
                        var expansion = token.GetExpansion();
                        expansion.TokenHandler ??= defaultTokenHandler;
                    }
                }

                AssignDefaultDefinitionNames();
            }
        }

        private static void AssignDefaultDefinitionNames()
        {
            void SetIfNumeric(Definition def, string readableName)
            {
                if (def != null
                    && !string.IsNullOrWhiteSpace(readableName)
                    && (string.IsNullOrWhiteSpace(def.name) || def.name == def.id.ToString()))
                {
                    def.name = readableName;
                }
            }

            foreach (var girl in Game.Data.Girls.GetAll()) SetIfNumeric(girl, girl.girlName);
            foreach (var item in Game.Data.Items.GetAll()) SetIfNumeric(item, item.itemName);
            foreach (var loc in Game.Data.Locations.GetAll()) SetIfNumeric(loc, loc.locationName);
            foreach (var question in Game.Data.Questions.GetAll()) SetIfNumeric(question, question.questionName);
            foreach (var pair in Game.Data.GirlPairs.GetAll())
            {
                SetIfNumeric(pair, $"{pair.girlDefinitionOne?.girlName ?? "?"} x {pair.girlDefinitionTwo?.girlName ?? "?"}");
            }
        }

        private static void PreProcess<D>(Dictionary<int, D> dict,
            IEnumerable<IGameDataMod<D>> mods,
            GameDataType type,
            AssetProvider assetProvider)
            where D : Definition, new()
        {
            foreach (var mod in mods)
            {
                var runtimeId = ModInterface.Data.GetRuntimeDataId(type, mod.Id);

                if (!dict.ContainsKey(runtimeId))
                {
                    var newDef = ScriptableObject.CreateInstance<D>();
                    newDef.id = runtimeId;
                    newDef.name = runtimeId.ToString();

                    dict.Add(runtimeId, newDef);
                }

                mod.RequestInternals(assetProvider);
            }
        }
    }
}
