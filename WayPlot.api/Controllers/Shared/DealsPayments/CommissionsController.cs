using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.api.Controllers.Shared.DealsPayments;

/// <summary>
/// Commission rules and commission/referral bonus payout endpoints. Deliberately thin: bind the
/// request, call ICommissionService, return the envelope. Role gating refuses wrong JWT roles; row
/// scope, payable timing, and rule versioning stay in CommissionService.
/// </summary>
[ApiController]
[Route("api/v1/commissions")]
[Authorize(Roles = TenantRoles)]
public sealed class CommissionsController(ICommissionService commissions) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<PayoutListItem>>> ListAsync() =>
        ServiceResultEnvelope<IReadOnlyList<PayoutListItem>>.From(await commissions.ListAsync());

    [HttpGet("rules")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<CommissionRulesSnapshot>> GetRulesAsync() =>
        ServiceResultEnvelope<CommissionRulesSnapshot>.From(await commissions.GetRulesAsync());

    [HttpPut("rules")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<CommissionRulesSnapshot>> SaveRulesAsync(
        [FromBody] CommissionRulesRequest request) =>
        ServiceResultEnvelope<CommissionRulesSnapshot>.From(await commissions.SaveRulesAsync(request));

    [HttpPost("{kind}/{id:guid}/approve")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ApproveAsync(PayoutKind kind, Guid id) =>
        ServiceResultEnvelope<bool>.From(await commissions.ApproveAsync(kind, id));

    [HttpPost("{kind}/{id:guid}/mark-paid")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> MarkPaidAsync(PayoutKind kind, Guid id) =>
        ServiceResultEnvelope<bool>.From(await commissions.MarkPaidAsync(kind, id));
}
