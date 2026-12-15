using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.SuperAdmin.Platform;

namespace WayPlot.Api.Platform;

/// <summary>
/// The two anonymous calls the registration form makes: the plans it may choose and the request it
/// submits. No token is needed, so it is usable from the sign-in screen.
/// </summary>
public sealed class RegistrationClient(HttpClient http)
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(15);
    private const string Route = "api/v1/registrations";
    private const string Unreachable = "Could not reach the server. Check the connection and try again.";
    private const string RateLimited = "Too many registration requests. Wait a few minutes and try again.";

    public async Task<ServiceResult<IReadOnlyList<PlanListItem>>> LoadPlansAsync(CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);
        try
        {
            using var response = await http.GetAsync($"{Route}/plans", timeout.Token);
            if (!response.IsSuccessStatusCode)
                return ServiceResult<IReadOnlyList<PlanListItem>>.Fail(Unreachable);
            var envelope = await response.Content.ReadFromJsonAsync<ServiceResultEnvelope<IReadOnlyList<PlanListItem>>>(
                ApiJson.Options, timeout.Token);
            return envelope is null
                ? ServiceResult<IReadOnlyList<PlanListItem>>.Fail(Unreachable)
                : envelope.ToResult();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            return ServiceResult<IReadOnlyList<PlanListItem>>.Fail(Unreachable);
        }
    }

    public async Task<ServiceResult<TenantRegistrationSubmitted>> SubmitAsync(
        TenantRegistrationRequest request, CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);
        try
        {
            using var response = await http.PostAsJsonAsync(Route, request, ApiJson.Options, timeout.Token);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return ServiceResult<TenantRegistrationSubmitted>.Fail(RateLimited);
            if (!response.IsSuccessStatusCode)
                return ServiceResult<TenantRegistrationSubmitted>.Fail(Unreachable);
            var envelope = await response.Content
                .ReadFromJsonAsync<ServiceResultEnvelope<TenantRegistrationSubmitted>>(ApiJson.Options, timeout.Token);
            return envelope is null
                ? ServiceResult<TenantRegistrationSubmitted>.Fail(Unreachable)
                : envelope.ToResult();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            return ServiceResult<TenantRegistrationSubmitted>.Fail(Unreachable);
        }
    }
}
