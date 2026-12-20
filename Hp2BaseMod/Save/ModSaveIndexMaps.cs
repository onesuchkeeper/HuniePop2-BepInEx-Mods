// Hp2BaseMod 2026, By OneSuchKeeper

using System.Collections.Generic;
using Hp2BaseMod.GameDataInfo;

namespace Hp2BaseMod.Save
{
    /// <summary>
    /// Several lists in <see cref="SaveFileGirl"/> (learned baggage, received uniques, received shoes, recent her
    /// questions) don't hold ids, they hold positions in a list on the girl's definition, for example
    /// <c>girlDef.baggageItemDefs[learnedBaggage[i]]</c>. Mods add entries to those definition lists, so the
    /// positions shift whenever the mod set changes. This maps a position to a stable <see cref="RelativeId"/> and back.
    /// </summary>
    internal interface IIndexIdMap
    {
        /// <summary>
        /// The number of entries in the runtime list
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Position in the runtime list -> the id of the entry there
        /// </summary>
        bool TryGetId(int runtimeIndex, out RelativeId id);

        /// <summary>
        /// Id -> position in the runtime list
        /// </summary>
        bool TryGetRuntimeIndex(RelativeId id, out int runtimeIndex);

        /// <summary>
        /// Position in the runtime list -> the position the same entry has in a game without mods.
        /// False when the entry is not part of the base game.
        /// </summary>
        bool TryGetBaseGameIndex(int runtimeIndex, out int baseGameIndex);

        /// <summary>
        /// Position in a game without mods -> position in the runtime list
        /// </summary>
        bool TryGetRuntimeIndexFromBaseGame(int baseGameIndex, out int runtimeIndex);
    }

    /// <summary>
    /// Map for a list of <see cref="ItemDefinition"/>s (baggage, uniques, shoes).
    /// The base game position of an entry is its position among the base game entries, which stays correct no
    /// matter where mods insert their own.
    /// </summary>
    internal sealed class ItemListIndexMap : IIndexIdMap
    {
        private readonly RelativeId?[] _ids;
        private readonly Dictionary<RelativeId, int> _idToIndex = new Dictionary<RelativeId, int>();
        private readonly List<int> _baseGameRuntimeIndexes = new List<int>();
        private readonly Dictionary<int, int> _runtimeToBaseGame = new Dictionary<int, int>();

        public int Count => _ids.Length;

        public ItemListIndexMap(IReadOnlyList<ItemDefinition> definitions)
            : this(definitions, ModInterface.Data)
        {
        }

        internal ItemListIndexMap(IReadOnlyList<ItemDefinition> definitions, ModData modData)
        {
            _ids = new RelativeId?[definitions?.Count ?? 0];

            for (var i = 0; i < _ids.Length; i++)
            {
                var definition = definitions[i];

                if (definition is null
                    || !modData.TryGetDataId(GameDataType.Item, definition.id, out var id))
                {
                    continue;
                }

                _ids[i] = id;

                if (!_idToIndex.ContainsKey(id))
                {
                    _idToIndex.Add(id, i);
                }

                if (id.SourceId == -1)
                {
                    _runtimeToBaseGame[i] = _baseGameRuntimeIndexes.Count;
                    _baseGameRuntimeIndexes.Add(i);
                }
            }
        }

        public bool TryGetId(int runtimeIndex, out RelativeId id)
        {
            if (runtimeIndex >= 0 && runtimeIndex < _ids.Length && _ids[runtimeIndex].HasValue)
            {
                id = _ids[runtimeIndex].Value;
                return true;
            }

            id = RelativeId.Default;
            return false;
        }

        public bool TryGetRuntimeIndex(RelativeId id, out int runtimeIndex)
            => _idToIndex.TryGetValue(id, out runtimeIndex);

        public bool TryGetBaseGameIndex(int runtimeIndex, out int baseGameIndex)
            => _runtimeToBaseGame.TryGetValue(runtimeIndex, out baseGameIndex);

        public bool TryGetRuntimeIndexFromBaseGame(int baseGameIndex, out int runtimeIndex)
        {
            if (baseGameIndex >= 0 && baseGameIndex < _baseGameRuntimeIndexes.Count)
            {
                runtimeIndex = _baseGameRuntimeIndexes[baseGameIndex];
                return true;
            }

            runtimeIndex = -1;
            return false;
        }
    }

    /// <summary>
    /// Map for lists that already have an <see cref="IdIndexMap"/> (her questions). Base game entries are mapped
    /// as (-1, position), so the local id of a base game entry is its base game position.
    /// </summary>
    internal sealed class IdIndexMapAdapter : IIndexIdMap
    {
        private readonly IdIndexMap _map;

        public int Count { get; }

        public IdIndexMapAdapter(IdIndexMap map, int count)
        {
            _map = map ?? new IdIndexMap();
            Count = count;
        }

        public bool TryGetId(int runtimeIndex, out RelativeId id)
        {
            if (runtimeIndex >= 0 && runtimeIndex < Count && _map.TryGetId(runtimeIndex, out id))
            {
                return true;
            }

            id = RelativeId.Default;
            return false;
        }

        public bool TryGetRuntimeIndex(RelativeId id, out int runtimeIndex)
            => _map.TryGetIndex(id, out runtimeIndex) && runtimeIndex >= 0 && runtimeIndex < Count;

        public bool TryGetBaseGameIndex(int runtimeIndex, out int baseGameIndex)
        {
            if (TryGetId(runtimeIndex, out var id) && id.SourceId == -1)
            {
                baseGameIndex = id.LocalId;
                return true;
            }

            baseGameIndex = -1;
            return false;
        }

        public bool TryGetRuntimeIndexFromBaseGame(int baseGameIndex, out int runtimeIndex)
            => TryGetRuntimeIndex(new RelativeId(-1, baseGameIndex), out runtimeIndex);
    }

    /// <summary>
    /// The result of splitting a runtime index list in the part that is stored in the mod save and the part that stays
    /// in the base game save.
    /// </summary>
    internal sealed class StrippedIndexList
    {
        /// <summary>
        /// Every entry that could be identified, in order. Followed by ids from the previous save that this runtime
        /// can't resolve, so a disabled mod doesn't lose its data.
        /// </summary>
        public readonly List<RelativeId> Ids = new List<RelativeId>();

        /// <summary>
        /// The entries that are part of the base game, as base game positions, in order.
        /// </summary>
        public readonly List<int> BaseGameIndexes = new List<int>();

        /// <summary>
        /// For each entry of the input list, the id it was identified as. Null when the entry was dropped.
        /// </summary>
        public readonly RelativeId?[] IdByEntry;

        /// <summary>
        /// For each entry of the input list, its position in <see cref="BaseGameIndexes"/>. -1 when the entry
        /// does not stay in the base game save.
        /// </summary>
        public readonly int[] BaseGamePositionByEntry;

        public StrippedIndexList(int entryCount)
        {
            IdByEntry = new RelativeId?[entryCount];
            BaseGamePositionByEntry = new int[entryCount];

            for (var i = 0; i < entryCount; i++)
            {
                BaseGamePositionByEntry[i] = -1;
            }
        }
    }

    internal static class IndexedIdLists
    {
        /// <summary>
        /// Splits a list of runtime positions. Invalid and duplicate entries are dropped.
        /// </summary>
        /// <param name="runtimeIndexes">The list from the save file</param>
        /// <param name="map">Maps the list's positions to ids</param>
        /// <param name="label">Used for logging</param>
        /// <param name="previous">The ids stored by the previous save, or null to not keep any</param>
        public static StrippedIndexList Strip(
            IList<int> runtimeIndexes,
            IIndexIdMap map,
            string label,
            IList<RelativeId> previous)
            => Strip(runtimeIndexes, map, label, previous, ModInterface.Log);

        public static StrippedIndexList Strip(
            IList<int> runtimeIndexes,
            IIndexIdMap map,
            string label,
            IList<RelativeId> previous,
            ILogger log)
        {
            var count = runtimeIndexes?.Count ?? 0;
            var result = new StrippedIndexList(count);
            var seen = new HashSet<RelativeId>();
            var dropped = 0;

            for (var i = 0; i < count; i++)
            {
                if (!map.TryGetId(runtimeIndexes[i], out var id) || id == RelativeId.Default)
                {
                    dropped++;
                    continue;
                }

                if (!seen.Add(id))
                {
                    // already learned, the game doesn't allow duplicates
                    continue;
                }

                result.IdByEntry[i] = id;
                result.Ids.Add(id);

                if (map.TryGetBaseGameIndex(runtimeIndexes[i], out var baseGameIndex))
                {
                    result.BaseGamePositionByEntry[i] = result.BaseGameIndexes.Count;
                    result.BaseGameIndexes.Add(baseGameIndex);
                }
            }

            var kept = 0;
            if (previous != null)
            {
                foreach (var id in previous)
                {
                    if (!seen.Contains(id) && !map.TryGetRuntimeIndex(id, out var unused))
                    {
                        seen.Add(id);
                        result.Ids.Add(id);
                        kept++;
                    }
                }
            }

            if (dropped > 0)
            {
                log.SaveChange($"Dropped {dropped} entries of {label} that don't point at anything");
            }

            if (kept > 0)
            {
                log.Message($"Kept {kept} entries of {label} that aren't in the runtime");
            }

            return result;
        }

        /// <summary>
        /// Builds the runtime list from the stored ids and the base game save. The stored order wins since it knows
        /// the mod entries, entries that only the base game save knows are added after.
        /// </summary>
        /// <param name="baseGameIndexes">The list in the base game save, as base game positions</param>
        /// <param name="stored">The ids from the mod save, or null if there are none or they can't be trusted</param>
        /// <param name="map">Maps the list's positions to ids</param>
        /// <param name="legacy">
        /// The base game save was written before the mod stripped lists correctly. Its values can be runtime
        /// positions rather than base game positions, so positions that don't exist in the base game are tried as runtime positions
        /// </param>
        /// <param name="label">Used for logging</param>
        /// <param name="runtimeIndexOfBaseEntry">For each entry of baseGameIndexes, the runtime position, -1 if it has none</param>
        public static List<int> Merge(
            IList<int> baseGameIndexes,
            IList<RelativeId> stored,
            IIndexIdMap map,
            bool legacy,
            string label,
            out int[] runtimeIndexOfBaseEntry)
            => Merge(baseGameIndexes, stored, map, legacy, label, out runtimeIndexOfBaseEntry, ModInterface.Log);

        public static List<int> Merge(
            IList<int> baseGameIndexes,
            IList<RelativeId> stored,
            IIndexIdMap map,
            bool legacy,
            string label,
            out int[] runtimeIndexOfBaseEntry,
            ILogger log)
        {
            var baseCount = baseGameIndexes?.Count ?? 0;
            runtimeIndexOfBaseEntry = new int[baseCount];

            var result = new List<int>();
            var present = new HashSet<int>();
            var unresolved = 0;

            for (var i = 0; i < baseCount; i++)
            {
                var baseGameIndex = baseGameIndexes[i];
                int runtimeIndex;

                if (map.TryGetRuntimeIndexFromBaseGame(baseGameIndex, out runtimeIndex))
                {
                    runtimeIndexOfBaseEntry[i] = runtimeIndex;
                }
                else if (legacy && baseGameIndex >= 0 && baseGameIndex < map.Count)
                {
                    runtimeIndexOfBaseEntry[i] = baseGameIndex;
                }
                else
                {
                    runtimeIndexOfBaseEntry[i] = -1;
                    unresolved++;
                }
            }

            if (stored != null)
            {
                foreach (var id in stored)
                {
                    if (!map.TryGetRuntimeIndex(id, out var runtimeIndex))
                    {
                        // not in the runtime, the mod that defines it is probably disabled
                        continue;
                    }

                    if (present.Add(runtimeIndex))
                    {
                        result.Add(runtimeIndex);
                    }
                }
            }

            foreach (var runtimeIndex in runtimeIndexOfBaseEntry)
            {
                if (runtimeIndex >= 0 && present.Add(runtimeIndex))
                {
                    result.Add(runtimeIndex);
                }
            }

            if (unresolved > 0)
            {
                log.SaveChange($"Dropped {unresolved} entries of {label} from the save that don't exist in the runtime");
            }

            return result;
        }

        /// <summary>
        /// Finds the position of the active entry in the merged list.
        /// Tries the stored active id first, then the entry the base game save pointed at.
        /// </summary>
        public static int FindActivePosition(
            IList<int> merged,
            IIndexIdMap map,
            RelativeId? activeId,
            int baseActiveRuntimeIndex)
        {
            if (activeId.HasValue
                && map.TryGetRuntimeIndex(activeId.Value, out var activeRuntimeIndex))
            {
                var position = merged.IndexOf(activeRuntimeIndex);
                if (position >= 0) return position;
            }

            if (baseActiveRuntimeIndex >= 0)
            {
                var position = merged.IndexOf(baseActiveRuntimeIndex);
                if (position >= 0) return position;
            }

            // 0 is what the game starts with
            return 0;
        }
    }
}