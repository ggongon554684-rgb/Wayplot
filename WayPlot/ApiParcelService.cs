using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot;

/// <summary>
/// IParcelService over WayPlot.api. It sends the same request records the in-process service takes and
/// returns the same ServiceResult, so the presenter cannot tell the difference. Business messages come
/// back from the server untouched; only transport failures get a message authored here.
/// </summary>
public sealed class ApiParcelService(HttpClient http, AuthClient auth) : IParcelService
{
    private const string BaseRoute = "api/v1/parcels";
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(15);

    private const string SessionExpired = "Your session expired. Sign in again.";
    private const string Unreachable = "Could not reach the server. Check the connection and try again.";
    private const string Unexpected = "Something went wrong. Try again.";

    public Task<ServiceResult<OwnerDto>> CreateOwnerAsync(CreateOwnerRequest request) =>
        SendAsync<OwnerDto>(HttpMethod.Post, $"{BaseRoute}/owners", request);

    public Task<ServiceResult<OwnerDto>> UpdateOwnerAsync(UpdateOwnerRequest request) =>
        SendAsync<OwnerDto>(HttpMethod.Put, $"{BaseRoute}/owners/{request.OwnerId}", request);

    public Task<ServiceResult<bool>> ArchiveOwnerAsync(Guid ownerId) =>
        SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/owners/{ownerId}");

    public Task<ServiceResult<IReadOnlyList<OwnerDto>>> ListOwnersAsync() =>
        SendAsync<IReadOnlyList<OwnerDto>>(HttpMethod.Get, $"{BaseRoute}/owners");

    public Task<ServiceResult<IReadOnlyList<ParcelAgentOption>>> ListActiveAgentsAsync() =>
        SendAsync<IReadOnlyList<ParcelAgentOption>>(HttpMethod.Get, $"{BaseRoute}/agents");

    public Task<ServiceResult<ParcelDto>> CreateAsync(CreateParcelRequest request) =>
        SendAsync<ParcelDto>(HttpMethod.Post, BaseRoute, request);

    public Task<ServiceResult<ParcelDto>> UpdateAsync(UpdateParcelRequest request) =>
        SendAsync<ParcelDto>(HttpMethod.Put, $"{BaseRoute}/{request.ParcelId}", request);

    public Task<ServiceResult<ParcelDto>> ChangePriceAsync(ChangeParcelPriceRequest request) =>
        SendAsync<ParcelDto>(HttpMethod.Patch, $"{BaseRoute}/{request.ParcelId}/price", request);

    public Task<ServiceResult<ParcelDto>> ReassignAsync(ReassignParcelRequest request) =>
        SendAsync<ParcelDto>(HttpMethod.Post, $"{BaseRoute}/{request.ParcelId}/reassign", request);

    public Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId) =>
        SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/{parcelId}");

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ListAsync() =>
        SendAsync<IReadOnlyList<ParcelDto>>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<IReadOnlyList<ParcelFilterOption>>> ListFilterOptionsAsync() =>
        SendAsync<IReadOnlyList<ParcelFilterOption>>(HttpMethod.Get, $"{BaseRoute}/filter-options");

    public Task<ServiceResult<ParcelDto>> GetAsync(Guid id) =>
        SendAsync<ParcelDto>(HttpMethod.Get, $"{BaseRoute}/{id}");

    /// <summary>Per-request bearer token and 15 second timeout: the shared HttpClient stays untouched.</summary>
    private async Task<ServiceResult<T>> SendAsync<T>(HttpMethod method, string route, object? body = null)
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
            // The per-call timeout, or the caller's token.
            return ServiceResult<T>.Fail(Unreachable);
        }
        catch (HttpRequestException)
        {
            return ServiceResult<T>.Fail(Unreachable);
        }
    }
}
