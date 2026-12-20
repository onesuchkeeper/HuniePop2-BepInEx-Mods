// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.Save
{
    [Serializable]
    public class ModSaveGirl : IModSave<SaveFileGirl>
    {
        private static readonly int _defaultDateGiftSlotCount = 4;

        // the game drops the oldest question when it remembers more than this
        private const int MAX_RECENT_HER_QUESTIONS = 4;

        /// <summary>
        /// How <see cref="LearnedBaggage"/>, <see cref="ReceivedUniques"/>, <see cref="ReceivedShoes"/>,
        /// <see cref="RecentHerQuestions"/> and <see cref="ActiveBaggage"/> are stored.
        /// 0 (also what saves from before this existed deserialize to): the positions in the game's lists were read as
        /// ailment / item / question ids, so the stored ids mean nothing and are ignored.
        /// 1: the positions are translated to the ids of the entries they point at.
        /// </summary>
        private const int CURRENT_INDEX_FORMAT = 1;

        public int IndexFormat;

        public bool PlayerMet;
        public int RelationshipPoints;
        public int RelationshipUpCount;
        public int StaminaFreeze;
        public bool StyleOnDates;

        /// <summary>
        /// The item id of the active baggage. Null when there is none.
        /// </summary>
        public RelativeId? ActiveBaggage;
        public RelativeId HairstyleId = RelativeId.Default;
        public RelativeId OutfitId = RelativeId.Default;

        /// <summary>
        /// Item ids of the learned baggage, in the order they were learned
        /// </summary>
        public List<RelativeId> LearnedBaggage;

        /// <summary>
        /// Item ids
        /// </summary>
        public List<RelativeId> ReceivedUniques;

        /// <summary>
        /// Item ids
        /// </summary>
        public List<RelativeId> ReceivedShoes;

        /// <summary>
        /// Question ids
        /// </summary>
        public List<RelativeId> LearnedFavs;

        /// <summary>
        /// Ids from the girl's <see cref="ExpandedGirlDefinition.HerQuestionIdToIndex"/>, oldest first
        /// </summary>
        public List<RelativeId> RecentHerQuestions;
        public List<RelativeId> UnlockedOutfits;
        public List<RelativeId> UnlockedHairstyles;
        public List<ModSaveInventorySlot> DateGiftSlots;
        public RelativeId BodyId;

        /// <summary>
        /// Copies everything that isn't base game out of the save file girl and leaves only what a game
        /// without mods understands in it.
        /// </summary>
        public void Strip(SaveFileGirl saveFileGirl)
        {
            if (saveFileGirl == null) return;

            PlayerMet = saveFileGirl.playerMet;
            RelationshipPoints = saveFileGirl.relationshipPoints;
            RelationshipUpCount = saveFileGirl.relationshipUpCount;
            StaminaFreeze = saveFileGirl.staminaFreeze;
            StyleOnDates = saveFileGirl.stylesOnDates;

            if (!TryGetGirl(saveFileGirl.girlId, out var girlDef, out var girlExpanded))
            {
                // without the definition none of the positions can be translated, so the lists are left alone
                // instead of guessing
                ModInterface.Log.Warning($"Failed to find the definition for girl runtime {saveFileGirl.girlId}, only plain values were stripped");
                return;
            }

            // The previous lists of these are only used to keep ids the runtime can't resolve. Saves from before
            // IndexFormat 1 stored the wrong ids in them, so they are not carried over.
            var trustPrevious = IndexFormat >= CURRENT_INDEX_FORMAT;

            StripBaggage(saveFileGirl, girlDef, trustPrevious);

            var uniques = IndexedIdLists.Strip(
                saveFileGirl.receivedUniques,
                new ItemListIndexMap(girlDef.uniqueItemDefs),
                "received uniques",
                trustPrevious ? ReceivedUniques : null);
            ReceivedUniques = uniques.Ids;
            saveFileGirl.receivedUniques = uniques.BaseGameIndexes;

            var shoes = IndexedIdLists.Strip(
                saveFileGirl.receivedShoes,
                new ItemListIndexMap(girlDef.shoesItemDefs),
                "received shoes",
                trustPrevious ? ReceivedShoes : null);
            ReceivedShoes = shoes.Ids;
            saveFileGirl.receivedShoes = shoes.BaseGameIndexes;

            var herQuestions = IndexedIdLists.Strip(
                saveFileGirl.recentHerQuestions,
                new IdIndexMapAdapter(girlExpanded.HerQuestionIdToIndex, girlDef.herQuestions?.Count ?? 0),
                "recent her questions",
                trustPrevious ? RecentHerQuestions : null);
            RecentHerQuestions = herQuestions.Ids;
            saveFileGirl.recentHerQuestions = herQuestions.BaseGameIndexes;

            // favorites are question ids in the save file already, see PlayerFileGirl_FavAnswers
            var previousFavs = LearnedFavs;
            LearnedFavs = new List<RelativeId>();
            foreach (var fav in saveFileGirl.learnedFavs ?? new List<int>())
            {
                if (ModInterface.Data.TryGetDataId(GameDataType.Question, fav, out var id))
                {
                    if (!LearnedFavs.Contains(id)) LearnedFavs.Add(id);
                }
                else
                {
                    ModInterface.Log.Warning($"Failed to get favorite for runtime {fav}");
                }
            }
            saveFileGirl.learnedFavs = LearnedFavs.Where(x => x.SourceId == -1).Select(x => x.LocalId).ToList();
            AppendUnresolved(LearnedFavs, previousFavs, id => ModInterface.Data.TryGetRuntimeDataId(GameDataType.Question, id, out int _));

            if (!girlExpanded.HairstyleLookup.TryGetId(saveFileGirl.hairstyleIndex, out HairstyleId))
            {
                HairstyleId = RelativeId.Default;
                saveFileGirl.hairstyleIndex = -1;
            }
            else if (HairstyleId.SourceId != -1)
            {
                saveFileGirl.hairstyleIndex = -1;
            }

            if (!girlExpanded.OutfitLookup.TryGetId(saveFileGirl.outfitIndex, out OutfitId))
            {
                OutfitId = RelativeId.Default;
                saveFileGirl.outfitIndex = -1;
            }
            else if (OutfitId.SourceId != -1)
            {
                saveFileGirl.outfitIndex = -1;
            }

            UnlockedOutfits = StripLookupIds(
                saveFileGirl.unlockedOutfits,
                girlExpanded.OutfitLookup,
                UnlockedOutfits,
                out var keptOutfits);
            saveFileGirl.unlockedOutfits = keptOutfits;

            UnlockedHairstyles = StripLookupIds(
                saveFileGirl.unlockedHairstyles,
                girlExpanded.HairstyleLookup,
                UnlockedHairstyles,
                out var keptHairstyles);
            saveFileGirl.unlockedHairstyles = keptHairstyles;

            // DateGiftSlots
            DateGiftSlots = new List<ModSaveInventorySlot>();
            if (saveFileGirl.dateGiftSlots != null)
            {
                foreach (var slot in saveFileGirl.dateGiftSlots)
                {
                    var saveMod = new ModSaveInventorySlot();
                    saveMod.Strip(slot);
                    DateGiftSlots.Add(saveMod);
                }

                saveFileGirl.dateGiftSlots = saveFileGirl.dateGiftSlots.Take(_defaultDateGiftSlotCount).ToList();
            }

            IndexFormat = CURRENT_INDEX_FORMAT;
        }

        /// <summary>
        /// The active baggage is a position in the learned baggage list, so it can only be translated together with the list.
        /// </summary>
        private void StripBaggage(SaveFileGirl saveFileGirl, GirlDefinition girlDef, bool trustPrevious)
        {
            var learned = saveFileGirl.learnedBaggage ?? new List<int>();
            var stripped = IndexedIdLists.Strip(
                learned,
                new ItemListIndexMap(girlDef.baggageItemDefs),
                "learned baggage",
                trustPrevious ? LearnedBaggage : null);

            // never leave a stale value behind when there is no active baggage
            ActiveBaggage = null;

            // 0 is the value the game starts with. It's what the stripped file gets when the active baggage is
            // a mod's, which a game without mods couldn't show
            var strippedActiveIndex = 0;

            var active = saveFileGirl.activeBaggageIndex;
            if (active >= 0 && active < learned.Count)
            {
                ActiveBaggage = stripped.IdByEntry[active];

                if (stripped.BaseGamePositionByEntry[active] >= 0)
                {
                    // removing the mod entries before it moved it
                    strippedActiveIndex = stripped.BaseGamePositionByEntry[active];
                }
            }

            LearnedBaggage = stripped.Ids;
            saveFileGirl.learnedBaggage = stripped.BaseGameIndexes;
            saveFileGirl.activeBaggageIndex = strippedActiveIndex;
        }

        public void SetData(SaveFileGirl saveFileGirl)
        {
            //Inventory Slots
            if (DateGiftSlots != null)
            {
                if (saveFileGirl.dateGiftSlots == null)
                {
                    saveFileGirl.dateGiftSlots = new List<SaveFileInventorySlot>();
                }

                var existingCount = saveFileGirl.dateGiftSlots.Count;

                for (var i = 0; i < DateGiftSlots.Count; i++)
                {
                    if (i < existingCount)
                    {
                        DateGiftSlots[i].SetData(saveFileGirl.dateGiftSlots[i]);
                    }
                    else
                    {
                        saveFileGirl.dateGiftSlots.Add(DateGiftSlots[i].Convert(i));
                    }
                }
            }

            Inject(saveFileGirl);
        }

        public SaveFileGirl Convert(int runtimeId)
        {
            var save = new SaveFileGirl(runtimeId)
            {
                playerMet = PlayerMet,
                relationshipPoints = RelationshipPoints,
                relationshipUpCount = RelationshipUpCount,
                staminaFreeze = StaminaFreeze,
                stylesOnDates = StyleOnDates,
                learnedBaggage = new List<int>(),
                receivedUniques = new List<int>(),
                receivedShoes = new List<int>(),
                learnedFavs = new List<int>(),
                unlockedHairstyles = new List<int>(),
                unlockedOutfits = new List<int>(),
                recentHerQuestions = new List<int>(),
                dateGiftSlots = new List<SaveFileInventorySlot>()
            };

            if (DateGiftSlots != null)
            {
                var i = 0;
                foreach (var slot in DateGiftSlots)
                {
                    save.dateGiftSlots.Add(slot.Convert(i++));
                }
            }

            Inject(save);

            return save;
        }

        /// <summary>
        /// Puts the mod data into the save file girl. The save file girl holds what the base game save had, as
        /// base game positions for the position based lists, and ends up with runtime positions.
        /// </summary>
        private void Inject(SaveFileGirl save)
        {
            if (!TryGetGirl(save.girlId, out var girlDef, out var girlExpanded))
            {
                ModInterface.Log.Warning($"Failed to find the definition for girl runtime {save.girlId}, mod data was not injected");
                return;
            }

            if (girlExpanded.HairstyleLookup.TryGetIndex(HairstyleId, out var hairstyleIndex))
            {
                save.hairstyleIndex = hairstyleIndex;
            }

            if (girlExpanded.OutfitLookup.TryGetIndex(OutfitId, out var outfitIndex))
            {
                save.outfitIndex = outfitIndex;
            }

            if (save.learnedFavs == null) save.learnedFavs = new List<int>();
            ValidatedSet.SetModIds(ref save.learnedFavs, LearnedFavs, GameDataType.Question);

            save.unlockedOutfits = AddLookupIndexes(save.unlockedOutfits, UnlockedOutfits, girlExpanded.OutfitLookup);
            save.unlockedHairstyles = AddLookupIndexes(save.unlockedHairstyles, UnlockedHairstyles, girlExpanded.HairstyleLookup);

            // Everything stored before IndexFormat 1 is ignored for these, the base game save is all there is. It
            // may hold runtime positions instead of base game positions, which Merge accounts for.
            var legacy = IndexFormat < CURRENT_INDEX_FORMAT;

            InjectBaggage(save, girlDef, legacy);

            int[] unused;

            save.receivedUniques = IndexedIdLists.Merge(
                save.receivedUniques,
                legacy ? null : ReceivedUniques,
                new ItemListIndexMap(girlDef.uniqueItemDefs),
                legacy,
                "received uniques",
                out unused);

            save.receivedShoes = IndexedIdLists.Merge(
                save.receivedShoes,
                legacy ? null : ReceivedShoes,
                new ItemListIndexMap(girlDef.shoesItemDefs),
                legacy,
                "received shoes",
                out unused);

            save.recentHerQuestions = IndexedIdLists.Merge(
                save.recentHerQuestions,
                legacy ? null : RecentHerQuestions,
                new IdIndexMapAdapter(girlExpanded.HerQuestionIdToIndex, girlDef.herQuestions?.Count ?? 0),
                legacy,
                "recent her questions",
                out unused);

            // the merge can hold more than the base game keeps, the game forgets the oldest ones
            while (save.recentHerQuestions.Count > MAX_RECENT_HER_QUESTIONS)
            {
                save.recentHerQuestions.RemoveAt(0);
            }
        }

        private void InjectBaggage(SaveFileGirl save, GirlDefinition girlDef, bool legacy)
        {
            var map = new ItemListIndexMap(girlDef.baggageItemDefs);

            int[] runtimeIndexOfBaseEntry;
            var merged = IndexedIdLists.Merge(
                save.learnedBaggage,
                legacy ? null : LearnedBaggage,
                map,
                legacy,
                "learned baggage",
                out runtimeIndexOfBaseEntry);

            // the base game save's active baggage points into the list it had, find what it pointed at
            var baseActiveRuntimeIndex = -1;
            if (save.activeBaggageIndex >= 0 && save.activeBaggageIndex < runtimeIndexOfBaseEntry.Length)
            {
                baseActiveRuntimeIndex = runtimeIndexOfBaseEntry[save.activeBaggageIndex];
            }

            save.learnedBaggage = merged;
            save.activeBaggageIndex = IndexedIdLists.FindActivePosition(
                merged,
                map,
                legacy ? null : ActiveBaggage,
                baseActiveRuntimeIndex);
        }

        private static bool TryGetGirl(int runtimeId, out GirlDefinition definition, out ExpandedGirlDefinition expansion)
        {
            definition = null;
            expansion = null;

            if (!ModInterface.Data.TryGetDataId(GameDataType.Girl, runtimeId, out var id))
            {
                return false;
            }

            definition = ModInterface.GameData?.GetGirl(id);
            expansion = definition?.GetExpansion();
            return expansion != null;
        }

        /// <summary>
        /// Translates positions in a list with an <see cref="IdIndexMap"/> to ids.
        /// </summary>
        /// <param name="kept">The positions that stay in the base game save</param>
        private static List<RelativeId> StripLookupIds(
            List<int> indexes,
            IdIndexMap lookup,
            List<RelativeId> previous,
            out List<int> kept)
        {
            var ids = new List<RelativeId>();

            foreach (var index in indexes ?? new List<int>())
            {
                if (lookup.TryGetId(index, out var id) && !ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            kept = ids.Where(x => x.SourceId == -1).Select(x => x.LocalId).ToList();

            AppendUnresolved(ids, previous, id => lookup.TryGetIndex(id, out int _));

            return ids;
        }

        /// <summary>
        /// Adds the ids from the previous save that the runtime doesn't know, so saving with a mod disabled
        /// doesn't delete what the mod stored.
        /// </summary>
        private static void AppendUnresolved(List<RelativeId> current, List<RelativeId> previous, Func<RelativeId, bool> resolves)
        {
            if (previous == null) return;

            foreach (var id in previous)
            {
                if (!current.Contains(id) && !resolves(id))
                {
                    current.Add(id);
                }
            }
        }

        private static List<int> AddLookupIndexes(List<int> target, List<RelativeId> ids, IdIndexMap lookup)
        {
            if (target == null) target = new List<int>();

            foreach (var id in ids ?? new List<RelativeId>())
            {
                if (lookup.TryGetIndex(id, out var index) && !target.Contains(index))
                {
                    target.Add(index);
                }
            }

            return target;
        }
    }
}