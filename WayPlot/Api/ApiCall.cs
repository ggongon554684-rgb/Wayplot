using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Common;

namespace WayPlot.Api;

/// <summary>
/// One bearer-token call to WayPlot.api, shared by the desktop's API-backed services. It sends the same
/// request records the in-process services take and returns the ServiceResult the server put in the
/// envelope, so business messages come back untouched (a duplicate capture arrives as Ok with
/// MatchedExisting set) and only transport failures are worded here.
/// </summary>
internal sealed class ApiCall(HttpClient http, AuthClient auth)
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(15);

    private const string SessionExpired = "Your session expired. Sign in again.";
    private const string Forbidden = "You do not have permission to do that.";
    private const string Unreachable = "Could not reach the server. Check the connection and try again.";
    private const string Unexpected = "Something went wrong. Try again.";

    /// <summary>Per-request bearer token and 15 second timeout: the shared HttpClient stays untouched.</summary>
    public async Task<ServiceResult<T>> SendAsync<T>(HttpMethod method, string route, object? body = null)
    {
        using var timeout = new CancellationTokenSource(CallTimeout);
        try
        {
            using var message = new HttpRequestMessage(method, route);
            if (body is not null)
                message.Content = JsonContent.Create(body, body.GetType(), options: ApiJson.Options);
            if (auth.Token is { Length: > 0 } token)
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await http.SendAsync(message, timeout.Token);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return ServiceResult<T>.Fail(SessionExpired);
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return ServiceResult<T>.Fail(Forbidden);
            if (response.StatusCode is HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout)
                return ServiceResult<T>.Fail(Unreachable);
            if (!response.IsSuccessStatusCode)
                return ServiceResult<T>.Fail(Unexpected);

            var envelope = await response.Content
                .ReadFromJsonAsync<ServiceResultEnvelope<T>>(ApiJson.Options, timeout.Token);
            return envelope is null
                ? ServiceResult<T>.Fail(Unexpected)
                : envelope.ToResult();
        }
        catch (JsonException)
        {
            return ServiceResult<T>.Fail(Unexpected);
        }
        catch (OperationCanceledException)
        {
            // The per-call timeout, or the HttpClient's own.
            return ServiceResult<T>.Fail(Unreachable);
        }
        catch (HttpRequestException)
        {
            return ServiceResult<T>.Fail(Unreachable);
        }
    }
}
