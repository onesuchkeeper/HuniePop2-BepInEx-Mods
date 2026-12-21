using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Hp2BaseMod.Serialization;

/// <summary>
/// Serializes and deserializes <see cref="DataDocument{T}"/> JSON files with automatic
/// <see cref="Hp2BaseMod.RelativeId"/> source mapping and runtime remapping.
/// </summary>
public static class DataSerializer
{
    public static string Serialize<T>(
        T data,
        ISourceIdResolver resolver = null,
        Formatting formatting = Formatting.Indented)
    {
        resolver ??= ModInterfaceSourceIdResolver.Instance;

        var sources = new Dictionary<int, string>();
        var serializer = CreateSerializer(RelativeIdJsonConverter.ForWriting(resolver, sources));

        var dataToken = data == null
            ? JValue.CreateNull()
            : JToken.FromObject(data, serializer);

        var root = new JObject
        {
            [nameof(DataDocument<T>.Sources)] = JObject.FromObject(sources),
            [nameof(DataDocument<T>.Data)] = dataToken
        };

        return root.ToString(formatting);
    }

    public static DataDocument<T> DeserializeDocument<T>(
        string json,
        ISourceIdResolver resolver = null)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("JSON content cannot be null or empty.", nameof(json));
        }

        resolver ??= ModInterfaceSourceIdResolver.Instance;

        var root = JObject.Parse(json);
        var sourcesToken = root[nameof(DataDocument<T>.Sources)];
        var sources = sourcesToken != null
            ? sourcesToken.ToObject<Dictionary<int, string>>() ?? new Dictionary<int, string>()
            : new Dictionary<int, string>();

        var assumedToReal = new Dictionary<int, int>();
        foreach (var kvp in sources)
        {
            assumedToReal[kvp.Key] = resolver.GetSourceId(kvp.Value);
        }

        var serializer = CreateSerializer(RelativeIdJsonConverter.ForReading(assumedToReal));
        var dataToken = root[nameof(DataDocument<T>.Data)];
        var data = dataToken != null && dataToken.Type != JTokenType.Null
            ? dataToken.ToObject<T>(serializer)
            : default;

        return new DataDocument<T>
        {
            Sources = sources,
            Data = data
        };
    }

    public static T Deserialize<T>(string json, ISourceIdResolver resolver = null)
        => DeserializeDocument<T>(json, resolver).Data;

    private static JsonSerializer CreateSerializer(RelativeIdJsonConverter relativeIdConverter)
    {
        var settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented
        };
        settings.Converters.Add(relativeIdConverter);
        settings.Converters.Add(new StringEnumConverter());
        return JsonSerializer.Create(settings);
    }
}
