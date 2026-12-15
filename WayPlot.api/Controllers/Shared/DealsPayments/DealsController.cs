using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.api.Controllers.Shared.DealsPayments;

/// <summary>
/// Deals, payments, and admin deal-review queue endpoints. Deliberately thin: bind the request, call
/// IDealService, return the envelope. Role gating on the controller refuses wrong JWT roles; row
/// scope, concurrency tokens, and lifecycle rules stay in DealService through TenantAccessPolicy.
/// </summary>
[ApiController]
[Route("api/v1/deals")]
[Authorize(Roles = TenantRoles)]
public sealed class DealsController(IDealService deals) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string DealIdMismatch = "The deal in the address does not match the deal in the request.";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<DealListItem>>> ListAsync() =>
        ServiceResultEnvelope<IReadOnlyList<DealListItem>>.From(await deals.ListAsync());

    [HttpGet("admin-review-queue")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<AdminReviewQueue>> GetAdminReviewQueueAsync() =>
        ServiceResultEnvelope<AdminReviewQueue>.From(await deals.GetAdminReviewQueueAsync());

    [HttpGet("{id:guid}/summary")]
    public async Task<ServiceResultEnvelope<DealSummaryDto>> GetDealSummaryAsync(Guid id) =>
        ServiceResultEnvelope<DealSummaryDto>.From(await deals.GetDealSummaryAsync(id));

    [HttpGet("by-contact/{contactId:guid}/summaries")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<DealSummaryDto>>> GetDealSummariesForContactAsync(
        Guid contactId) =>
        ServiceResultEnvelope<IReadOnlyList<DealSummaryDto>>.From(
            await deals.GetDealSummariesForContactAsync(contactId));

    [HttpPost("refresh-statuses")]
    public async Task<ServiceResultEnvelope<bool>> RefreshDealStatusesAsync() =>
        ServiceResultEnvelope<bool>.From(await deals.RefreshDealStatusesAsync());

    [HttpGet("{id:guid}/termination-summary")]
    public async Task<ServiceResultEnvelope<DealTerminationSummary>> GetTerminationSummaryAsync(Guid id) =>
        ServiceResultEnvelope<DealTerminationSummary>.From(await deals.GetTerminationSummaryAsync(id));

    [HttpGet("candidates")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<IReadOnlyList<DealCandidateItem>>> ListCandidatesAsync() =>
        ServiceResultEnvelope<IReadOnlyList<DealCandidateItem>>.From(await deals.ListCandidatesAsync());

    [HttpPost("request-closed")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<DealListItem>> RequestClosedAsync(
        [FromBody] CreateDealRequest request) =>
        ServiceResultEnvelope<DealListItem>.From(await deals.RequestClosedAsync(request));

    [HttpPost("{id:guid}/confirm-closed")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<DealListItem>> ConfirmClosedAsync(
        Guid id, [FromBody] ConfirmClosedDealRequest request) =>
        ServiceResultEnvelope<DealListItem>.From(await deals.ConfirmClosedAsync(id, request.ClosingStatus));

    [HttpPost("{id:guid}/return-request")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<DealListItem>> ReturnRequestAsync(
        Guid id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)]
        ReturnDealRequestApiRequest? request = null) =>
        ServiceResultEnvelope<DealListItem>.From(await deals.ReturnRequestAsync(id, request?.ReviewNote));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<DealListItem>> CancelDealAsync(
        Guid id, [FromBody] TerminateDealApiRequest request) =>
        ServiceResultEnvelope<DealListItem>.From(
            await deals.CancelDealAsync(id, request.Reason, request.MoneyOutcome, request.RefundedAmount));

    [HttpPost("{id:guid}/default")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<DealListItem>> DefaultDealAsync(
        Guid id, [FromBody] TerminateDealApiRequest request) =>
        ServiceResultEnvelope<DealListItem>.From(
            await deals.DefaultDealAsync(id, request.Reason, request.MoneyOutcome, request.RefundedAmount));

    [HttpGet("{id:guid}/payments/details")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<DealPaymentDto>>> GetPaymentsAsync(Guid id) =>
        ServiceResultEnvelope<IReadOnlyList<DealPaymentDto>>.From(await deals.GetPaymentsAsync(id));

    [HttpGet("{id:guid}/payments")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<PaymentListItem>>> ListPaymentsAsync(Guid id) =>
        ServiceResultEnvelope<IReadOnlyList<PaymentListItem>>.From(await deals.ListPaymentsAsync(id));

    [HttpPost("{id:guid}/payments")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<PaymentListItem>> RecordPaymentAsync(
        Guid id, [FromBody] RecordPaymentRequest request)
    {
        if (id != request.DealId)
            return ServiceResultEnvelope<PaymentListItem>.Fail(DealIdMismatch);
        return ServiceResultEnvelope<PaymentListItem>.From(await deals.RecordPaymentAsync(request));
    }

    [HttpPost("payments/{paymentId:guid}/confirm")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId) =>
        ServiceResultEnvelope<PaymentListItem>.From(await deals.ConfirmPaymentAsync(paymentId));

    [HttpPost("payments/{paymentId:guid}/return")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<PaymentListItem>> ReturnPaymentAsync(
        Guid paymentId, [FromBody] ReturnPaymentApiRequest request) =>
        ServiceResultEnvelope<PaymentListItem>.From(
            await deals.ReturnPaymentAsync(paymentId, request.ReviewNote));
}
