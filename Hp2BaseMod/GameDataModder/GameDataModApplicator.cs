using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.ModGameData;

namespace Hp2BaseMod;

internal class GameDataModApplicator
{
    public static void ApplyDataMods(GameData gameData,
        GameDefinitionProvider gameDataProvider,
        AssetProvider assetProvider,
        GameDataContext context,
        Dictionary<RelativeId, Dictionary<RelativeId, BodyData>> GirlToBodyToMods,
        Dictionary<RelativeId, Dictionary<RelativeId, Dictionary<RelativeId, List<IDialogLineDataMod>>>> dialogLineModsByIdByDialogTriggerByGirlId)
    {
        var steps = ApplyDataModsSteps(
            gameData,
            gameDataProvider,
            assetProvider,
            context,
            GirlToBodyToMods,
            dialogLineModsByIdByDialogTriggerByGirlId,
            null,
            null,
            0);
        while (steps.MoveNext())
        {
        }
    }

    internal static IEnumerator ApplyDataModsSteps(
        GameData gameData,
        GameDefinitionProvider gameDataProvider,
        AssetProvider assetProvider,
        GameDataContext context,
        Dictionary<RelativeId, Dictionary<RelativeId, BodyData>> GirlToBodyToMods,
        Dictionary<RelativeId, Dictionary<RelativeId, Dictionary<RelativeId, List<IDialogLineDataMod>>>> dialogLineModsByIdByDialogTriggerByGirlId,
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

        using (ModInterface.Log.MakeIndent("applying mod data to game data"))
        {
            onProgress?.Invoke(0.00f, "Applying Ability mods...");
            using (ModInterface.Log.MakeIndent("Abilities"))
            {
                var step = SetDataSteps(context.abilityDataDict, context.abilityDataMods, gameDataProvider, assetProvider, GameDataType.Ability, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.06f, "Applying Ailment mods...");
            using (ModInterface.Log.MakeIndent("Ailments"))
            {
                var step = SetDataSteps(context.ailmentDataDict, context.ailmentDataMods, gameDataProvider, assetProvider, GameDataType.Ailment, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.12f, "Applying Code mods...");
            using (ModInterface.Log.MakeIndent("Codes"))
            {
                var step = SetDataSteps(context.codeDataDict, context.codeDataMods, gameDataProvider, assetProvider, GameDataType.Code, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.18f, "Applying Cutscene mods...");
            using (ModInterface.Log.MakeIndent("Cutscenes"))
            {
                var step = SetDataSteps(context.cutsceneDataDict, context.cutsceneDataMods, gameDataProvider, assetProvider, GameDataType.Cutscene, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.28f, "Applying Dialog Trigger mods...");
            using (ModInterface.Log.MakeIndent("Dialog triggers"))
            {
                var step = SetDataSteps(context.dialogTriggerDataDict, context.dialogTriggerDataMods, gameDataProvider, assetProvider, GameDataType.DialogTrigger, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.35f, "Applying DLC mods...");
            using (ModInterface.Log.MakeIndent("Dlcs"))
            {
                var step = SetDataSteps(context.dlcDataDict, context.dlcDataMods, gameDataProvider, assetProvider, GameDataType.Dlc, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.40f, "Applying Energy mods...");
            using (ModInterface.Log.MakeIndent("Energy"))
            {
                var step = SetDataSteps(context.energyDataDict, context.energyDataMods, gameDataProvider, assetProvider, GameDataType.Energy, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.45f, "Applying Girl mods...");
            using (ModInterface.Log.MakeIndent("Girls"))
            {
                var step = SetDataSteps(context.girlDataDict, context.girlDataMods, gameDataProvider, assetProvider, GameDataType.Girl, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;

                foreach (var girlId_BodyToMods in GirlToBodyToMods)
                {
                    var girl = context.girlDataDict[ModInterface.Data.GetRuntimeDataId(GameDataType.Girl, girlId_BodyToMods.Key)];
                    var expansion = girl.GetExpansion();

                    using (ModInterface.Log.MakeIndent($"Girl {girlId_BodyToMods.Key} - {girl.girlName}"))
                    {
                        using (ModInterface.Log.MakeIndent($"Bodies"))
                        {
                            foreach (var bodyId_Mods in girlId_BodyToMods.Value)
                            {
                                var body = expansion.Bodies.GetOrNew(bodyId_Mods.Key);
                                using (ModInterface.Log.MakeIndent($"Body {bodyId_Mods.Key} - {girl.girlName}"))
                                {
                                    SetSubDefMods(bodyId_Mods.Value.partMods, gameDataProvider, assetProvider, girl, body, body.GetOrNewPart);
                                    if (ShouldYield()) { ResetTimer(); yield return null; }

                                    SetSubDefMods(bodyId_Mods.Value.specialPartMods, gameDataProvider, assetProvider, girl, body, body.GetOrNewSpecialPart);
                                    SetSubDefMods(bodyId_Mods.Value.outfitMods, gameDataProvider, assetProvider, girl, body, (x) => expansion.GetOrNewOutfit(body, x));
                                    if (ShouldYield()) { ResetTimer(); yield return null; }

                                    SetSubDefMods(bodyId_Mods.Value.hairstyleMods, gameDataProvider, assetProvider, girl, body, (x) => expansion.GetOrNewHairstyle(body, x));
                                    SetSubDefMods(bodyId_Mods.Value.expressionMods, gameDataProvider, assetProvider, girl, body, (x) => expansion.GetOrNewExpression(body, x));

                                    foreach (var mod in bodyId_Mods.Value.bodyMods)
                                    {
                                        mod.SetData(body, gameDataProvider, assetProvider, girl);
                                    }
                                }

                                if (ShouldYield()) { ResetTimer(); yield return null; }
                            }
                        }
                    }
                }
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.65f, "Applying Girl Dialog Line mods...");
            using (ModInterface.Log.MakeIndent("girl lines"))
            {
                foreach (var girlId_ModsByIdByDialogTrigger in dialogLineModsByIdByDialogTriggerByGirlId)
                {
                    foreach (var dialogTriggerId_ModsById in girlId_ModsByIdByDialogTrigger.Value)
                    {
                        var dialogTrigger = context.dialogTriggerDataDict[ModInterface.Data.GetRuntimeDataId(GameDataType.DialogTrigger, dialogTriggerId_ModsById.Key)];
                        var dtExpansion = dialogTrigger.GetExpansion();

                        foreach (var lineId_Mods in dialogTriggerId_ModsById.Value)
                        {
                            var line = dtExpansion.GetLineOrNew(dialogTrigger, girlId_ModsByIdByDialogTrigger.Key, lineId_Mods.Key);

                            foreach (var mod in lineId_Mods.Value.OrderBy(x => x.LoadPriority))
                            {
                                mod.SetData(line, gameDataProvider, assetProvider);
                            }
                        }

                        if (ShouldYield()) { ResetTimer(); yield return null; }
                    }
                }
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.75f, "Applying Girl Pair mods...");
            using (ModInterface.Log.MakeIndent("girl pairs"))
            {
                var step = SetDataSteps(context.girlPairDataDict, context.girlPairDataMods, gameDataProvider, assetProvider, GameDataType.GirlPair, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;

                using (ModInterface.Log.MakeIndent("styles"))
                {
                    foreach (var pairMod in context.girlPairDataMods)
                    {
                        if (!ModInterface.Data.TryGetRuntimeDataId(GameDataType.GirlPair, pairMod.Id, out var pairRuntimeId))
                        {
                            throw new Exception($"Failed to find runtime id for pair {pairMod.Id}");
                        }
                        
                        var expansion = context.girlPairDataDict[pairRuntimeId].GetExpansion();
                        expansion.PairStyle = pairMod.GetStyles();
                    }
                }
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.82f, "Applying Item mods...");
            using (ModInterface.Log.MakeIndent("items"))
            {
                var step = SetDataSteps(context.itemDataDict, context.itemDataMods, gameDataProvider, assetProvider, GameDataType.Item, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.88f, "Applying Location mods...");
            using (ModInterface.Log.MakeIndent("locations"))
            {
                var step = SetDataSteps(context.locationDataDict, context.locationDataMods, gameDataProvider, assetProvider, GameDataType.Location, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.92f, "Applying Photo mods...");
            using (ModInterface.Log.MakeIndent("photos"))
            {
                var step = SetDataSteps(context.photoDataDict, context.photoDataMods, gameDataProvider, assetProvider, GameDataType.Photo, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.96f, "Applying Question mods...");
            using (ModInterface.Log.MakeIndent("questions"))
            {
                var step = SetDataSteps(context.questionDataDict, context.questionDataMods, gameDataProvider, assetProvider, GameDataType.Question, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
            if (ShouldYield()) { ResetTimer(); yield return null; }

            onProgress?.Invoke(0.98f, "Applying Token mods...");
            using (ModInterface.Log.MakeIndent("tokens"))
            {
                var step = SetDataSteps(context.tokenDataDict, context.tokenDataMods, gameDataProvider, assetProvider, GameDataType.Token, ShouldYield, ResetTimer);
                while (step.MoveNext()) yield return step.Current;
            }
        }
    }

    private static IEnumerator SetDataSteps<T>(Dictionary<int, T> data,
        IEnumerable<IGameDataMod<T>> mods,
        GameDefinitionProvider gameDataProvider,
        AssetProvider prefabProvider,
        GameDataType type,
        Func<bool> shouldYield,
        Action resetTimer)
    {
        //first split into groups of the same id
        var modsByRuntimeId = new Dictionary<int, List<IGameDataMod<T>>>();
        foreach (var mod in mods)
        {
            var runtimeId = ModInterface.Data.GetRuntimeDataId(type, mod.Id);
            if (!modsByRuntimeId.ContainsKey(runtimeId))
            {
                modsByRuntimeId.Add(runtimeId, new List<IGameDataMod<T>>() { mod });
            }
            else
            {
                modsByRuntimeId[runtimeId].Add(mod);
            }
        }

        // then set the data
        foreach (var entry in modsByRuntimeId)
        {
            if (!data.TryGetValue(entry.Key, out var def))
            {
                throw new Exception($"Definition with runtime id {entry.Key} not found in {type} data dictionary");
            }

            // order by the load priority
            foreach (var mod in entry.Value.OrderBy(x => x.LoadPriority))
            {
                mod.SetData(def, gameDataProvider, prefabProvider);
            }

            if (shouldYield())
            {
                resetTimer();
                yield return null;
            }
        }
    }

    private static void SetSubDefMods<T>(Dictionary<RelativeId, List<IBodySubDataMod<T>>> idToMods,
        GameDefinitionProvider gameData,
        AssetProvider assetProvider,
        GirlDefinition girlDef,
        GirlBodySubDefinition bodyDef,
        Func<RelativeId, T> getTarget)
    {
        using (ModInterface.Log.MakeIndent(typeof(T).Name))
        {
            foreach (var id_mods in idToMods)
            {
                using (ModInterface.Log.MakeIndent())
                {
                    var target = getTarget.Invoke(id_mods.Key);

                    foreach (var mod in id_mods.Value.OrderBy(x => x.LoadPriority))
                    {
                        mod.SetData(target, gameData, assetProvider, girlDef, bodyDef);
                    }
                }
            }
        }
    }
}
