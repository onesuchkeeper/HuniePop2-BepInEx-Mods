using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hp2BaseMod.GameDataInfo;

/// <summary>
/// Read-only view of an <see cref="IdIndexMap"/>.
/// </summary>
public interface IReadOnlyIdIndexMap
{
    IEnumerable<RelativeId> Ids { get; }
    IEnumerable<int> Indexes { get; }
    bool TryGetIndex(RelativeId id, out int index);
    bool TryGetId(int index, out RelativeId id);
}

/// <summary>
/// Manages assigning ids to collection indexes.
/// </summary>
[JsonConverter(typeof(IdIndexMap.JsonConverter))]
public class IdIndexMap : IReadOnlyIdIndexMap
{
    public IEnumerable<RelativeId> Ids => _idToIndex.Keys;
    public IEnumerable<int> Indexes => _indexToId.Keys;

    private int _indexOffset;
    private Dictionary<RelativeId, int> _idToIndex = new();
    private Dictionary<int, RelativeId> _indexToId = new();

    public IdIndexMap()
    {
        _indexOffset = 0;
    }

    /// <param name="indexOffset">Starting index for new ids.</param>
    /// <exception cref="ArgumentException">If offset is less than zero.</exception>
    public IdIndexMap(int indexOffset)
    {
        if (indexOffset < 0) throw new ArgumentException(nameof(indexOffset));

        _indexOffset = indexOffset;
    }

    public int this[RelativeId id] => GetIndex(id);

    public int GetIndex(RelativeId id)
    {
        if (id == RelativeId.Default) return -1;

        if (!_idToIndex.TryGetValue(id, out var index))
        {
            index = GetNextIndex();
            _idToIndex.Add(id, index);
            _indexToId.Add(index, id);
        }

        return index;
    }

    public bool TryGetIndex(RelativeId id, out int index)
        => _idToIndex.TryGetValue(id, out index);

    public RelativeId this[int index] => GetId(index);

    public RelativeId GetId(int index) => index < _indexOffset
        ? RelativeId.Default
        : _indexToId[index];

    public bool TryGetId(int index, out RelativeId id)
        => _indexToId.TryGetValue(index, out id);

    private int GetNextIndex()
    {
        int index = _indexOffset;

        while (_indexToId.ContainsKey(index))
        {
            if (index == int.MaxValue)
                throw new InvalidOperationException("No available indexes.");

            index++;
        }

        return index;
    }

    /// <summary>
    /// Initializes the map with a range of id-index pairs.
    /// </summary>
    internal void MapRelativeIdRange(
        int count,
        int startingIndex = 0,
        int idOffset = 0)
    {
        for (int i = startingIndex; i < startingIndex + count; i++)
        {
            var id = new RelativeId(-1, i + idOffset);
            AddMapping(id, i);
        }
    }

    /// <summary>
    /// Force-adds a specific id-index mapping.
    /// </summary>
    internal void ForceMap(RelativeId id, int index)
    {
        // Preserve the original force-mapping behavior.
        _idToIndex[id] = index;
        _indexToId[index] = id;
    }

    private void AddMapping(RelativeId id, int index)
    {
        if (_idToIndex.ContainsKey(id))
            throw new ArgumentException($"Duplicate RelativeId: {id}");

        if (_indexToId.ContainsKey(index))
            throw new ArgumentException($"Duplicate index: {index}");

        _idToIndex.Add(id, index);
        _indexToId.Add(index, id);
    }

    public override string ToString()
        => $"[{string.Join(", ", _idToIndex.Select(x => $"({x.Key}, {x.Value})"))}]";

    /// <summary>
    /// Newtonsoft JSON converter for IdIndexMap.
    /// Serializes only RelativeId-to-index mappings.
    /// </summary>
    public sealed class JsonConverter : Newtonsoft.Json.JsonConverter<IdIndexMap>
    {
        public override void WriteJson(
            JsonWriter writer,
            IdIndexMap value,
            JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            writer.WriteStartObject();

            writer.WritePropertyName("indexOffset");
            writer.WriteValue(value._indexOffset);

            writer.WritePropertyName("mappings");
            writer.WriteStartArray();

            foreach (var pair in value._idToIndex)
            {
                writer.WriteStartObject();

                writer.WritePropertyName("id");
                writer.WriteValue(pair.Key.ToString());

                writer.WritePropertyName("index");
                writer.WriteValue(pair.Value);

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        public override IdIndexMap ReadJson(
            JsonReader reader,
            Type objectType,
            IdIndexMap existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            JObject root;

            try
            {
                root = JObject.Load(reader);
            }
            catch (Exception ex)
            {
                throw new JsonSerializationException(
                    "Invalid IdIndexMap JSON.", ex);
            }

            var offsetToken = root["indexOffset"];

            if (offsetToken == null ||
                offsetToken.Type != JTokenType.Integer)
            {
                throw new JsonSerializationException(
                    "IdIndexMap is missing a valid indexOffset.");
            }

            int indexOffset;

            try
            {
                indexOffset = offsetToken.Value<int>();
            }
            catch (Exception ex)
            {
                throw new JsonSerializationException(
                    "Invalid IdIndexMap indexOffset.", ex);
            }

            if (indexOffset < 0)
            {
                throw new JsonSerializationException(
                    $"Invalid indexOffset: {indexOffset}.");
            }

            var mappingsToken = root["mappings"];

            if (mappingsToken is not JArray mappings)
            {
                throw new JsonSerializationException(
                    "IdIndexMap is missing a valid mappings array.");
            }

            var map = new IdIndexMap(indexOffset);

            foreach (var token in mappings)
            {
                if (token is not JObject entry)
                {
                    throw new JsonSerializationException(
                        "IdIndexMap mapping entries must be objects.");
                }

                var idToken = entry["id"];

                if (idToken?.Type != JTokenType.String)
                {
                    throw new JsonSerializationException(
                        "IdIndexMap mapping is missing a valid id.");
                }

                var idString = idToken.Value<string>();

                if (!RelativeId.TryParse(idString, out var id))
                {
                    throw new JsonSerializationException(
                        $"Invalid RelativeId: '{idString}'.");
                }

                var indexToken = entry["index"];

                if (indexToken?.Type != JTokenType.Integer)
                {
                    throw new JsonSerializationException(
                        $"Mapping for {id} is missing a valid index.");
                }

                int index;

                try
                {
                    index = indexToken.Value<int>();
                }
                catch (Exception ex)
                {
                    throw new JsonSerializationException(
                        $"Invalid index for RelativeId {id}.", ex);
                }

                if (index < indexOffset)
                {
                    throw new JsonSerializationException(
                        $"Index {index} is below indexOffset {indexOffset}.");
                }

                try
                {
                    map.AddMapping(id, index);
                }
                catch (ArgumentException ex)
                {
                    throw new JsonSerializationException(
                        $"Duplicate mapping in IdIndexMap: {ex.Message}", ex);
                }
            }

            return map;
        }
    }
}