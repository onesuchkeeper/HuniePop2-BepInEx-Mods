using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hp2BaseMod.Serialization;

/// <summary>
/// Newtonsoft.Json converter for <see cref="RelativeId"/> and <see cref="RelativeId?"/> that:
/// - On write: normalizes runtime source IDs to assumed source IDs and records assumedId -> modGuid in <see cref="DataDocument{T}.Sources"/>.
/// - On read: remaps assumed source IDs to the real runtime source IDs resolved from <see cref="DataDocument{T}.Sources"/>.
/// </summary>
public sealed class RelativeIdJsonConverter : JsonConverter
{
    private readonly bool _isWriting;
    private readonly ISourceIdResolver _resolver;
    private readonly IDictionary<int, string> _sourcesOut;
    private readonly Dictionary<int, int> _runtimeToAssumed = new();
    private readonly IReadOnlyDictionary<int, int> _assumedToReal;
    private int _nextAssumedId;

    private RelativeIdJsonConverter(
        ISourceIdResolver resolver,
        IDictionary<int, string> sourcesOut)
    {
        _isWriting = true;
        _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        _sourcesOut = sourcesOut ?? throw new ArgumentNullException(nameof(sourcesOut));
    }

    private RelativeIdJsonConverter(IReadOnlyDictionary<int, int> assumedToReal)
    {
        _isWriting = false;
        _assumedToReal = assumedToReal ?? throw new ArgumentNullException(nameof(assumedToReal));
    }

    public static RelativeIdJsonConverter ForWriting(ISourceIdResolver resolver, IDictionary<int, string> sourcesOut)
        => new(resolver, sourcesOut);

    public static RelativeIdJsonConverter ForReading(IReadOnlyDictionary<int, int> assumedToReal)
        => new(assumedToReal);

    public override bool CanConvert(Type objectType)
        => objectType == typeof(RelativeId) || objectType == typeof(RelativeId?);

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (!_isWriting)
        {
            throw new InvalidOperationException("Converter is configured for reading only.");
        }

        if (value == null)
        {
            writer.WriteNull();
            return;
        }

        var id = (RelativeId)value;
        var assumedSourceId = GetOrAssignAssumedSourceId(id.SourceId);
        writer.WriteValue($"{assumedSourceId}.{id.LocalId}");
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        if (_isWriting)
        {
            throw new InvalidOperationException("Converter is configured for writing only.");
        }

        if (reader.TokenType == JsonToken.Null)
        {
            if (objectType == typeof(RelativeId?))
            {
                return null;
            }

            return RelativeId.Default;
        }

        int assumedSourceId;
        int localId;

        if (reader.TokenType == JsonToken.String)
        {
            var str = reader.Value as string;
            if (!RelativeId.TryParse(str, out var parsed))
            {
                throw new JsonSerializationException($"Invalid RelativeId string '{str}'. Expected '<sourceId>.<localId>'.");
            }

            assumedSourceId = parsed.SourceId;
            localId = parsed.LocalId;
        }
        else if (reader.TokenType == JsonToken.StartObject)
        {
            var obj = JObject.Load(reader);
            assumedSourceId = obj.Value<int>("SourceId");
            localId = obj.Value<int>("LocalId");
        }
        else
        {
            throw new JsonSerializationException($"Unexpected token {reader.TokenType} when reading RelativeId.");
        }

        if (_assumedToReal.TryGetValue(assumedSourceId, out var realSourceId))
        {
            return new RelativeId(realSourceId, localId);
        }

        if (assumedSourceId == -1)
        {
            return new RelativeId(-1, localId);
        }

        throw new JsonSerializationException(
            $"RelativeId '{assumedSourceId}.{localId}' references assumed source ID {assumedSourceId}, which is missing from Sources map.");
    }

    private int GetOrAssignAssumedSourceId(int runtimeSourceId)
    {
        if (_runtimeToAssumed.TryGetValue(runtimeSourceId, out var existing))
        {
            return existing;
        }

        var guid = _resolver.GetSourceGuid(runtimeSourceId);
        int assumedId;

        if (runtimeSourceId == -1 || string.Equals(guid, "HP2", StringComparison.OrdinalIgnoreCase))
        {
            assumedId = -1;
        }
        else
        {
            assumedId = _nextAssumedId++;
        }

        _runtimeToAssumed[runtimeSourceId] = assumedId;
        _sourcesOut[assumedId] = guid;
        return assumedId;
    }
}
