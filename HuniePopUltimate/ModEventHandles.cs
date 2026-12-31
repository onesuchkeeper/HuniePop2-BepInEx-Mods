using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx.Bootstrap;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace HuniePopUltimate;

public static class ModEventHandles
{
    internal static IEnumerator On_PreDataModsSteps(Action<string> setStatus, Stopwatch frameTimer, int frameBudgetMs)
    {
        if (!Plugin.IsReady)
        {
            yield break;
        }

        var nudeOutfitPart = Chainloader.PluginInfos.ContainsKey(Plugin.REPEAT_THREESOME_GUID)
            ? new GirlPartDataMod(new RelativeId(ModInterface.GetSourceId(Plugin.REPEAT_THREESOME_GUID), 0), InsertStyle.replace)
            {
                PartType = GirlPartType.OUTFIT,
                PartName = "nudeOutfit",
                X = 0,
                Y = 0,
                SpriteInfo = new SpriteInfoInternal("EmptySprite")
            }
            : null;

        var singleDateId = ModInterface.GetSourceId(Plugin.SINGLE_DATE_GUID);

        if (!(ModInterface.TryGetInterModValue(singleDateId, "AddGirlDatePhotos", out Action<RelativeId, IEnumerable<(RelativeId, float)>> m_AddGirlDatePhotos)
                && ModInterface.TryGetInterModValue(singleDateId, "AddGirlSexPhotos", out Action<RelativeId, IEnumerable<(RelativeId, RelativeId)>> m_AddGirlSexPhotos)
                && ModInterface.TryGetInterModValue(singleDateId, "SetGirlCharm", out Action<RelativeId, Sprite> m_SetCharmSprite)
                && ModInterface.TryGetInterModValue(singleDateId, "RegisterCharmAnimation", out Action<float, float, Func<Sequence, (RectTransform transform, bool dir, RelativeId girlId), bool>, HashSet<RelativeId>> m_RegisterCharmAnimation)))
        {
            m_AddGirlDatePhotos = null;
            m_AddGirlSexPhotos = null;
            m_SetCharmSprite = null;
            m_RegisterCharmAnimation = null;
        }
        else
        {
            ModInterface.Log.Message("HuniePopUltimate: Registering SingleDate charm animations...");
            SingleDateCharmAnimation.AddCharmAnimations(m_RegisterCharmAnimation);
        }

        ModInterface.Log.Message("HuniePopUltimate: Loading HuniePop assembly (this may take a bit)...");
        setStatus?.Invoke("HuniePopUltimate: Loading HuniePop assembly...");
        yield return null;
        frameTimer?.Restart();

        HpExtraction hpExtraction = null;
        try
        {
            hpExtraction = new HpExtraction(Plugin.PConfig.HuniePopDir.Value, m_AddGirlDatePhotos, m_AddGirlSexPhotos, m_SetCharmSprite, nudeOutfitPart, Plugin.AssetBundle);
        }
        catch (Exception e)
        {
            ModInterface.Log.Error(e.Message + Environment.NewLine + e.StackTrace);
            yield break;
        }

        using (ModInterface.Log.MakeIndent("HuniePopUltimate: Assembly loaded, beginning import:"))
        {
            var extractSteps = hpExtraction.ExtractSteps(Path.Combine(Plugin.ROOT_DIR, "audio.pcmx"), setStatus, frameTimer, frameBudgetMs);
            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = extractSteps.MoveNext();
                }
                catch (Exception e)
                {
                    ModInterface.Log.Error(e.Message + Environment.NewLine + e.StackTrace);
                    yield break;
                }

                if (!hasNext)
                {
                    break;
                }

                yield return extractSteps.Current;
            }
        }

        if (ModInterface.TryGetInterModValue(singleDateId, "AddSexLocationBlackList", out Action<RelativeId, IEnumerable<RelativeId>> m_AddSexLocationBlackList)
            && ModInterface.TryGetInterModValue(singleDateId, "SetCutsceneSuccessAttracted", out Action<RelativeId, RelativeId> m_SetCutsceneSuccessAttracted)
            && ModInterface.TryGetInterModValue(singleDateId, "SetBonusRoundSuccessCutscene", out Action<RelativeId, RelativeId> m_SetBonusRoundSuccessCutscene)
            && ModInterface.TryGetInterModValue(singleDateId, "MakeSexPhotoCutsceneStep", out Func<IGameDefinitionInfo<CutsceneStepSubDefinition>> m_MakeSexPhotoCutsceneStep))
        {
            ModInterface.Log.Message("HuniePopUltimate: Configuring SingleDate compatibility pairs and cutscenes...");
            setStatus?.Invoke("HuniePopUltimate: Configuring SingleDate pairs...");
            Plugin.HasSingleDate = true;

            PreSexCutscene.AddDataMods();
            PostSexCutscene.AddDataMods();
            CutsceneFileManager.LoadFromDirectory(Path.Combine(Plugin.ROOT_DIR, "Cutscenes"));
            BonusRoundSuccessCutscene.AddDataMods(m_MakeSexPhotoCutsceneStep.Invoke());

            var defaultPhoto = new RelativeId(singleDateId, 0);
            var singleDateNobodyId = Plugin.SingleDateNobodyId;

            void AddPairMod(ClockDaytimeType sexTime, RelativeId girlId, RelativeId pairId)
            {
                var meetingLoc = new RelativeId(-1, 1 + (girlId.LocalId % 8));
                var introCutsceneId = new RelativeId(singleDateId, 0);
                if (hpExtraction.SingleDatePairData.TryGetValue(girlId, out var pairData))
                {
                    meetingLoc = pairData.MeetingLocation;
                    introCutsceneId = pairData.MeetingCutscene.Id;
                    ModInterface.DataMod.AddDataMod(pairData.MeetingCutscene);
                }
                else
                {
                    ModInterface.Log.Error($"failed to find intro for {girlId}");
                }

                ModInterface.DataMod.AddDataMod(new GirlPairDataMod(pairId, InsertStyle.assignNull, 1)
                {
                    Name = $"HPU_SingleDate_{Girls.IdToName(girlId)}",
                    GirlDefinitionOneID = singleDateNobodyId,
                    GirlDefinitionTwoID = girlId,
                    SpecialPair = false,
                    PhotoDefinitionID = defaultPhoto,
                    IntroductionPair = false,
                    IntroSidesFlipped = false,
                    HasMeetingStyleOne = false,
                    HasMeetingStyleTwo = false,
                    MeetingLocationDefinitionID = meetingLoc,
                    SexDayTime = sexTime,
                    SexLocationDefinitionID = null,
                    Styles = new PairStyleInfo()
                    {
                        SexGirlTwo = new GirlStyleInfo(RelativeId.Default)
                    },

                    BonusSuccessCutsceneDefinitionID = Cutscenes.BonusRoundSuccess,
                    AttractSuccessCutsceneDefinitionID = Cutscenes.SuccessAttracted,
                    SuccessCutsceneDefinitionID = new RelativeId(singleDateId, 4),

                    IntroRelationshipCutsceneDefinitionID = introCutsceneId,
                    AttractRelationshipCutsceneDefinitionID = new RelativeId(singleDateId, 1),
                    PreSexRelationshipCutsceneDefinitionID = Cutscenes.PreSex,
                    PostSexRelationshipCutsceneDefinitionID = Cutscenes.PostSex,
                });

                m_AddSexLocationBlackList(girlId, Plugin.SexLocs);
                m_SetCutsceneSuccessAttracted(girlId, Cutscenes.SuccessAttracted);
                m_SetBonusRoundSuccessCutscene(girlId, Cutscenes.BonusRoundSuccess);
            }

            foreach (var girl in new RelativeId[]
            {
                Girls.Tiffany,
                Girls.Aiko,
                Girls.Kyanna,
                Girls.Audrey,
                Girls.Nikki,
                Girls.Beli,
                Girls.Celeste,
                Girls.Venus
            })
            {
                AddPairMod(ClockDaytimeType.NIGHT, girl, girl);
            }

            AddPairMod(ClockDaytimeType.EVENING, Girls.Momo, Girls.Momo);

            Pairs._kyuSingleDate = new RelativeId(Plugin.ModId, Hp2BaseMod.GirlId.Kyu.LocalId);
            Pairs._jessieSingleDate = new RelativeId(singleDateId, Hp2BaseMod.GirlId.Jessie.LocalId);
            Pairs._lolaSingleDate = new RelativeId(singleDateId, Hp2BaseMod.GirlId.Lola.LocalId);

            AddPairMod(ClockDaytimeType.NIGHT, Hp2BaseMod.GirlId.Lola, Pairs.LolaSingleDate);
            AddPairMod(ClockDaytimeType.NIGHT, Hp2BaseMod.GirlId.Jessie, Pairs.JessieSingleDate);
            AddPairMod(ClockDaytimeType.NIGHT, Hp2BaseMod.GirlId.Kyu, Pairs.KyuSingleDate);
        }
    }

    /// <summary>
    /// Adds "Weird Thing" for Celeste to shop
    /// Removes secret girl items from store until they are unlocked
    /// </summary>
    internal static void On_PopulateStoreProducts(StoreProductsPopulateArgs args)
    {
        var playerFile = Game.Persistence.playerFile;

        var celesteDef = ModInterface.GameData.GetGirl(Girls.Celeste);
        var celesteSave = playerFile.GetPlayerFileGirl(celesteDef);
        if (!celesteSave.playerMet)
        {
            args.ItemCategories[ItemTypeId.Unique].Pool.RemoveAll(x => Items.Celeste.IsUniqueItem(x.Value.Core.ModId()));
            args.ItemCategories[ItemTypeId.Shoe].Pool.RemoveAll(x => Items.Celeste.IsShoeItem(x.Value.Core.ModId()));

            if (!(Plugin.HasSingleDate && Chainloader.PluginInfos.ContainsKey("OSK.BepInEx.RogueDate"))
                && UnityEngine.Random.Range(0, 5) == 0
                && !playerFile.IsItemInInventory(ModInterface.GameData.GetItem(Items.WeirdThing), false))
            {
                var category = new Hp2BaseMod.Elements.Category<ExpandedItemDefinition>()
                {
                    Priority = -1,
                    TargetCount = 1,
                    Pool = new()
                };

                category.Pool.Add(new Hp2BaseMod.Elements.Category<ExpandedItemDefinition>.Entry(ModInterface.GameData.GetItem(Items.WeirdThing).GetExpansion(), 1));
                args.ItemCategories[new RelativeId(Plugin.ModId, 0)] = category;
            }
        }

        var kyuDef = ModInterface.GameData.GetGirl(Hp2BaseMod.GirlId.Kyu);
        var kyuSave = playerFile.GetPlayerFileGirl(kyuDef);
        if (!kyuSave.playerMet)
        {
            args.ItemCategories[ItemTypeId.Unique].Pool.RemoveAll(x => Items.Kyu.IsUniqueItem(x.Value.Core.ModId()));
            args.ItemCategories[ItemTypeId.Shoe].Pool.RemoveAll(x => Items.Kyu.IsShoeItem(x.Value.Core.ModId()));
        }

        var momoDef = ModInterface.GameData.GetGirl(Girls.Momo);
        var momoSave = playerFile.GetPlayerFileGirl(momoDef);
        if (!momoSave.playerMet)
        {
            args.ItemCategories[ItemTypeId.Unique].Pool.RemoveAll(x => Items.Momo.IsUniqueItem(x.Value.Core.ModId()));
            args.ItemCategories[ItemTypeId.Shoe].Pool.RemoveAll(x => Items.Momo.IsShoeItem(x.Value.Core.ModId()));
        }

        var venusDef = ModInterface.GameData.GetGirl(Girls.Venus);
        var venusSave = playerFile.GetPlayerFileGirl(venusDef);
        if (!venusSave.playerMet)
        {
            args.ItemCategories[ItemTypeId.Unique].Pool.RemoveAll(x => Items.Venus.IsUniqueItem(x.Value.Core.ModId()));
            args.ItemCategories[ItemTypeId.Shoe].Pool.RemoveAll(x => Items.Venus.IsShoeItem(x.Value.Core.ModId()));
        }
    }

    internal static void On_FinderSlotsPopulate(FinderSlotPopulateEventArgs args)
    {
        var time = (ClockDaytimeType)((Game.Persistence.playerFile.daytimeElapsed+1) % 4);

        switch (time)
        {
            case ClockDaytimeType.MORNING:
                args.RemoveGirlFromAllPools(Girls.Celeste);
                if (UnityEngine.Random.Range(0, 10) > 2) args.RemoveGirlFromAllPools(Girls.Audrey);
                break;
            case ClockDaytimeType.AFTERNOON:
                args.RemoveGirlFromAllPools(Girls.Celeste);
                if (UnityEngine.Random.Range(0, 10) > 2) args.RemoveGirlFromAllPools(Girls.Momo);
                break;
            case ClockDaytimeType.EVENING:
                if (UnityEngine.Random.Range(0, 10) > 2) args.RemoveGirlFromAllPools(Girls.Momo);
                break;
            case ClockDaytimeType.NIGHT:
                break;
        }
    }

    internal static void On_RequestUnlockedPhotos(RequestUnlockedPhotosEventArgs args)
    {
        args.UnlockedPhotos ??= new();

        foreach ((int baseId, int count) in Photos.BonusIdRanges)
        {
            for (int i = 0; i < count; i++)
            {
                args.UnlockedPhotos.Add(ModInterface.GameData.GetPhoto(new RelativeId(Plugin.ModId, baseId + i)));
            }
        }

        if (Plugin.HasThankYouPhoto) args.UnlockedPhotos.Add(ModInterface.GameData.GetPhoto(Photos.ThankYou));

        if (Plugin.PConfig.UnlockPhotos.Value)
        {
            for (int i = 0; i < Photos.Count; i++)
            {
                args.UnlockedPhotos.Add(ModInterface.GameData.GetPhoto(new RelativeId(Plugin.ModId, i)));
            }
        }
    }

    internal static void On_PreLoadPlayerFile(PlayerFile file)
    {
        Plugin.GameStarted = true;

        if (Plugin.PConfig.UnlockStyles.Value)
        {
            using (ModInterface.Log.MakeIndent())
            {
                foreach (var fileGirl in file.girls)
                {
                    var expansion = fileGirl.girlDefinition.GetExpansion();

                    foreach (var outfitId in expansion.OutfitLookup.Ids.Where(x => x.SourceId == Plugin.ModId))
                    {
                        fileGirl.UnlockOutfit(expansion.OutfitLookup[outfitId]);
                    }

                    foreach (var hairstyleId in expansion.HairstyleLookup.Ids.Where(x => x.SourceId == Plugin.ModId))
                    {
                        fileGirl.UnlockHairstyle(expansion.HairstyleLookup[hairstyleId]);
                    }
                }
            }
        }

        // if the player has already met Lola from single date, then the meeting loop won't ever get started
        // ideally I'd make a backup cutscene for this case, but I don't have voice acting...
        // so just un-meet her I guess. She will keep her exp, you just gotta do her cutscene again
        var lolaSaveFile = file.girls.FirstOrDefault(x
            => ModInterface.Data.GetDataId(GameDataType.Girl, x.girlDefinition.id) == Hp2BaseMod.GirlId.Lola);

        if (lolaSaveFile != null
            && !lolaSaveFile.playerMet)
        {
            file.metGirlPairs.Remove(ModInterface.GameData.GetGirlPair(Pairs.LolaSingleDate));
        }
    }

    internal static void On_SaveFileReset(int fileIndex)
    {
        if (!Plugin.IsReady)
        {
            return;
        }

        var hp1BodyId = new RelativeId(Plugin.ModId, 0);
        var modSaveFile = ModInterface.Save.GetFile(fileIndex);

        void TrySetHp1Body(RelativeId girlId, bool enabled)
        {
            if (!enabled) return;

            var girl = ModInterface.GameData?.GetGirl(girlId);
            if (girl?.GetExpansion()?.Bodies.ContainsKey(hp1BodyId) == true)
            {
                modSaveFile.GetGirl(girlId).BodyId = hp1BodyId;
            }
        }

        TrySetHp1Body(Hp2BaseMod.GirlId.Kyu, Plugin.PConfig.StartWithHp1KyuBody.Value);
        TrySetHp1Body(Hp2BaseMod.GirlId.Lola, Plugin.PConfig.StartWithHp1LolaBody.Value);
        TrySetHp1Body(Hp2BaseMod.GirlId.Jessie, Plugin.PConfig.StartWithHp1JessieBody.Value);
    }
}
