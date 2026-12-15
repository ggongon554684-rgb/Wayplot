using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Api.DealsPayments;

/// <summary>
/// ICommissionService over WayPlot.api. Sends the same request records the in-process service takes
/// and returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiCommissionService(HttpClient http, AuthClient auth) : ICommissionService
{
    private const string BaseRoute = "api/v1/commissions";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<CommissionRulesSnapshot>> GetRulesAsync() =>
        call.SendAsync<CommissionRulesSnapshot>(HttpMethod.Get, $"{BaseRoute}/rules");

    public Task<ServiceResult<CommissionRulesSnapshot>> SaveRulesAsync(CommissionRulesRequest request) =>
        call.SendAsync<CommissionRulesSnapshot>(HttpMethod.Put, $"{BaseRoute}/rules", request);

    public Task<ServiceResult<IReadOnlyList<PayoutListItem>>> ListAsync() =>
        call.SendAsync<IReadOnlyList<PayoutListItem>>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<bool>> ApproveAsync(PayoutKind kind, Guid payoutId) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{Uri.EscapeDataString(kind.ToString())}/{payoutId}/approve");

    public Task<ServiceResult<bool>> MarkPaidAsync(PayoutKind kind, Guid payoutId) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{Uri.EscapeDataString(kind.ToString())}/{payoutId}/mark-paid");
}
