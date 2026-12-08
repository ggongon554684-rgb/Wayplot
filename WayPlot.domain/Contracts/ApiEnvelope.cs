using System.Text.Json;
using System.Text.Json.Serialization;
using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts;

/// <summary>
/// The one JSON dialect shared by WayPlot.api and the desktop: camelCase property names and enums as
/// text, so a status never travels as a number and the two sides cannot drift apart.
/// </summary>
public static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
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
