// Hp2BaseMod 2021, By OneSuchKeeper

using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.Utility
{
    /// <summary>
    /// Dictates the way a data mod is loaded into an existing data instance.
    /// replace: assigns the value to that of the mod if the mod's value isn't null. For collections assigns the elements, not the collection itself.
    /// append: appends the mod's value to the collection. If the collection is null assigns it instead.
    /// prepend: prepends the mod's value to the collection. If the collection is null assigns it instead.
    /// assignNull: if the value is nullable, assigns the value to that of the mod even if the mod's value is null. Will not assign null to value types.
    /// </summary>
    public enum InsertStyle
    {
        assignNull,
        append,
        prepend,
        replace
    }

    /// <summary>
    /// Sets value to target given proper conditions
    /// </summary>
    public static class ValidatedSet
    {
        public static void SetValue<T>(ref T target, T value, InsertStyle style)
        {
            if (value != null || style == InsertStyle.assignNull)
            {
                target = value;
            }
        }

        public static void SetDictValues<Tk, Tv>(ref Dictionary<Tk, Tv> target, Dictionary<Tk, Tv> value, InsertStyle style)
        {
            if (value == null)
            {
                if (style == InsertStyle.assignNull)
                {
                    target = null;
                }
            }
            else
            {
                foreach (var entry in value)
                {
                    target[entry.Key] = entry.Value;
                }
            }
        }

        public static void SetValue(ref int target, IdIndexMap lookup, RelativeId value, InsertStyle style)
        {
            target = lookup[value];
        }

        public static void SetValue(ref int target, IdIndexMap lookup, RelativeId? value)
            => SetValue(ref target, lookup, value, ModInterface.Log);

        internal static void SetValue(ref int target, IdIndexMap lookup, RelativeId? value, ILogger log)
        {
            try
            {
                if (value.HasValue)
                {
                    target = lookup[value.Value];
                }
            }
            catch (Exception e)
            {
                log.Error($"Threw setting value from lookup. value: \"{value}\"", e);
            }
        }

        public static void SetValue<T>(ref T target, T? value)
            where T : struct
        {
            if (value.HasValue)
            {
                target = value.Value;
            }
        }

        public static void SetValue<T>(ref T? target, T? value, InsertStyle style)
            where T : struct
        {
            if (value.HasValue || style == InsertStyle.assignNull)
            {
                target = value;
            }
        }

        public static void SetValue<T>(ref T target, IGameDefinitionInfo<T> info, InsertStyle style, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            if (info == null)
            {
                // don't do it if it's not nullable
                var type = typeof(T);
                if (style == InsertStyle.assignNull && (!type.IsValueType || Nullable.GetUnderlyingType(type) != null))
                {
                    target = default;
                }
            }
            else
            {
                info.SetData(ref target, gameData, assetProvider, style);
            }
        }

        public static void SetListValue<T>(ref List<T> target, IEnumerable<T?> value, InsertStyle style)
            where T : struct
        {
            if (target == null || style == InsertStyle.assignNull)
            {
                target = value?.Select(x => x.HasValue ? x.Value : default(T)).ToList();
            }
            else if (value != null)
            {
                switch (style)
                {
                    case InsertStyle.append:
                        target = target.Concat(value?.Select(x => x.HasValue ? x.Value : default(T))).ToList();
                        break;
                    case InsertStyle.prepend:
                        target = value?.Select(x => x.HasValue ? x.Value : default(T)).Concat(target).ToList();
                        break;
                    case InsertStyle.replace:
                        var valueIt = value.GetEnumerator();
                        var targetIt = target.GetEnumerator();
                        var result = new List<T>();

                        while (targetIt.MoveNext())
                        {
                            if (valueIt.MoveNext() && valueIt.Current.HasValue)
                            {
                                result.Add(valueIt.Current.Value);
                            }
                            else
                            {
                                result.Add(targetIt.Current);
                            }
                        }

                        while (valueIt.MoveNext())
                        {
                            result.Add(valueIt.Current.HasValue ? valueIt.Current.Value : default(T));
                        }

                        target = result;
                        break;
                }
            }
        }

        public static void SetListValue<T>(ref List<T> target, IEnumerable<T> value, InsertStyle style)
        {
            if (target == null || style == InsertStyle.assignNull)
            {
                target = value?.ToList();
            }
            else if (value != null)
            {
                switch (style)
                {
                    case InsertStyle.append:
                        target = target.Concat(value).ToList();
                        break;
                    case InsertStyle.prepend:
                        target = value.Concat(target).ToList();
                        break;
                    case InsertStyle.replace:
                        var valueIt = value.GetEnumerator();
                        var targetIt = target.GetEnumerator();
                        var result = new List<T>();

                        while (targetIt.MoveNext())
                        {
                            if (valueIt.MoveNext() && valueIt.Current != null)
                            {
                                result.Add(valueIt.Current);
                            }
                            else
                            {
                                result.Add(targetIt.Current);
                            }
                        }

                        while (valueIt.MoveNext())
                        {
                            result.Add(valueIt.Current);
                        }

                        target = result;
                        break;
                }
            }
        }

        public static void SetListValue<T>(ref List<T> target, IEnumerable<IGameDefinitionInfo<T>> value, InsertStyle style, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            var converted = value?.Select(x =>
            {
                var newEntry = default(T);
                x?.SetData(ref newEntry, gameData, assetProvider, style);
                return newEntry;
            });

            SetListValue(ref target, converted, style);
        }

        public static void SetModIds(ref List<int> saveFileIds, List<RelativeId> relativeIds, GameDataType gameDataType)
            => SetModIds(ref saveFileIds, relativeIds, gameDataType, ModInterface.Data, ModInterface.Log);

        internal static void SetModIds(ref List<int> saveFileIds, List<RelativeId> relativeIds, GameDataType gameDataType, ModData data, ILogger log)
        {
            if (relativeIds != null)
            {
                foreach (var relativeId in relativeIds)
                {
                    if (data.TryGetRuntimeDataId(gameDataType, relativeId, out var runtimeId))
                    {
                        saveFileIds.Add(runtimeId);
                    }
                    else
                    {
                        log.Warning($"Id {relativeId} not present in the runtime, skipping");
                    }
                }

                saveFileIds = saveFileIds.Distinct().ToList();
            }
        }

        public static bool TrySetFromRelativeId(ref int id, GameDataType gameDataType, RelativeId? relativeId)
            => TrySetFromRelativeId(ref id, gameDataType, relativeId, ModInterface.Data, ModInterface.Log);

        internal static bool TrySetFromRelativeId(ref int id, GameDataType gameDataType, RelativeId? relativeId, ModData data, ILogger log)
        {
            if (relativeId != null)
            {
                return TrySetFromRelativeId(ref id, gameDataType, relativeId.Value, data, log);
            }

            return false;
        }

        public static bool TrySetFromRelativeId(ref int id, GameDataType gameDataType, RelativeId relativeId)
            => TrySetFromRelativeId(ref id, gameDataType, relativeId, ModInterface.Data, ModInterface.Log);

        internal static bool TrySetFromRelativeId(ref int id, GameDataType gameDataType, RelativeId relativeId, ModData data, ILogger log)
        {
            if (data.TryGetRuntimeDataId(gameDataType, relativeId, out var runtimeId))
            {
                id = runtimeId;
                return true;
            }
            log.Warning($"Failed to find runtime for {Enum.GetName(typeof(GameDataType), gameDataType)} {relativeId}");
            return false;
        }
    }
}
