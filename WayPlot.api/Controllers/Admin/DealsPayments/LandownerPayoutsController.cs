using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Admin.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Admin.DealsPayments;

namespace WayPlot.api.Controllers.Admin.DealsPayments;

/// <summary>
/// Tenant Admin landowner payout endpoints. Deliberately thin: bind the request, call
/// ILandownerPayoutService, return the envelope. Landowner payouts are Tenant Admin only.
/// </summary>
[ApiController]
[Route("api/v1/landowner-payouts")]
[Authorize(Roles = Roles.TenantAdmin)]
public sealed class LandownerPayoutsController(ILandownerPayoutService payouts) : ControllerBase
{
    private const string DealIdMismatch = "The deal in the address does not match the deal in the request.";

    [HttpGet("deals/{dealId:guid}")]
    public async Task<ServiceResultEnvelope<LandownerPayoutsSummary>> ListPayoutsForDealAsync(Guid dealId) =>
        ServiceResultEnvelope<LandownerPayoutsSummary>.From(await payouts.ListPayoutsForDealAsync(dealId));

    [HttpPost("deals/{dealId:guid}")]
    public async Task<ServiceResultEnvelope<LandownerPayoutListItem>> RecordPayoutAsync(
        Guid dealId, [FromBody] RecordLandownerPayoutRequest request)
    {
        if (dealId != request.DealId)
            return ServiceResultEnvelope<LandownerPayoutListItem>.Fail(DealIdMismatch);
        return ServiceResultEnvelope<LandownerPayoutListItem>.From(await payouts.RecordPayoutAsync(request));
    }
}
