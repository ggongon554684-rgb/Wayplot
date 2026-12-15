using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Api.DealsPayments;

/// <summary>
/// ILandownerPayoutService over WayPlot.api. Sends the same request records the in-process service
/// takes and returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiLandownerPayoutService(HttpClient http, AuthClient auth) : ILandownerPayoutService
{
    private const string BaseRoute = "api/v1/landowner-payouts";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<LandownerPayoutsSummary>> ListPayoutsForDealAsync(Guid dealId) =>
        call.SendAsync<LandownerPayoutsSummary>(HttpMethod.Get, $"{BaseRoute}/deals/{dealId}");

    public Task<ServiceResult<LandownerPayoutListItem>> RecordPayoutAsync(RecordLandownerPayoutRequest request) =>
        call.SendAsync<LandownerPayoutListItem>(HttpMethod.Post, $"{BaseRoute}/deals/{request.DealId}", request);
}
