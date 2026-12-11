using System.Text.Json;
using System.Text.Json.Serialization;
using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Common;

/// <summary>
/// The one JSON dialect shared by WayPlot.api and the desktop: camelCase property names and enums as
/// text, so a status never travels as a number and the two sides cannot drift apart.
/// </summary>
public static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(), new ReadOnlySetJsonConverterFactory() }
    };

    /// <summary>Copies this dialect onto another options object, so ASP.NET Core's MVC serializer
    /// writes what the desktop client reads: camelCase and enums as text.</summary>
    public static void ApplyTo(JsonSerializerOptions target)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.PropertyNamingPolicy = Options.PropertyNamingPolicy;
        target.DictionaryKeyPolicy = Options.DictionaryKeyPolicy;
        target.PropertyNameCaseInsensitive = Options.PropertyNameCaseInsensitive;
        target.NumberHandling = Options.NumberHandling;
        foreach (var converter in Options.Converters)
        {
            if (!target.Converters.Any(existing => existing.GetType() == converter.GetType()))
                target.Converters.Add(converter);
        }
    }
}

/// <summary>
/// Lets System.Text.Json build a set from a JSON array. A filter travels as
/// <c>"kinds":["Customer","Landowner"]</c> and comes back as the same set; nothing else changes,
/// because this matches only <see cref="IReadOnlySet{T}"/> and leaves lists, dictionaries and arrays
/// to the converters that already handle them. Elements are read and written through the caller's
/// options, so the string enum converter still decides how an enum appears.
/// </summary>
public sealed class ReadOnlySetJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType &&
        typeToConvert.GetGenericTypeDefinition() == typeof(IReadOnlySet<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var elementType = typeToConvert.GetGenericArguments()[0];
        return (JsonConverter)Activator.CreateInstance(
            typeof(ReadOnlySetJsonConverter<>).MakeGenericType(elementType))!;
    }

    private sealed class ReadOnlySetJsonConverter<T> : JsonConverter<IReadOnlySet<T>>
    {
        public override IReadOnlySet<T>? Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            // A null or absent member stays null; only an array is a set.
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException(
                    $"Expected a JSON array for a set of {typeof(T).Name}, found {reader.TokenType}.");

            var set = new HashSet<T>();
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                var item = JsonSerializer.Deserialize<T>(ref reader, options);
                if (item is not null)
                    set.Add(item);
            }

            return set;
        }

        public override void Write(
            Utf8JsonWriter writer, IReadOnlySet<T> value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteStartArray();
            foreach (var item in value)
                JsonSerializer.Serialize(writer, item, options);
            writer.WriteEndArray();
        }
    }
}

/// <summary>
/// A <see cref="ServiceResult{T}"/> on the wire. Business outcomes — success or a refusal such as a
/// duplicate label — are always HTTP 200 carrying this envelope, with the service's own message
/// untouched. HTTP status codes are reserved for transport problems (401 no or expired session,
/// 500 unexpected), so a refusal never has to be reconstructed from a status code.
/// </summary>
public sealed record ServiceResultEnvelope<T>(bool Ok, string Message, T? Value)
{
    public static ServiceResultEnvelope<T> From(ServiceResult<T> result) =>
        new(result.Ok, result.Message, result.Value);

    public static ServiceResultEnvelope<T> Fail(string message) => new(false, message, default);

    public ServiceResult<T> ToResult() =>
        Ok ? ServiceResult<T>.Success(Value!, Message) : ServiceResult<T>.Fail(Message);
}
