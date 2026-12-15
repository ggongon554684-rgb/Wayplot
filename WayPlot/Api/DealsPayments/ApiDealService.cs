using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Api.DealsPayments;

/// <summary>
/// IDealService over WayPlot.api. Sends the same request records the in-process service takes and
/// returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiDealService(HttpClient http, AuthClient auth) : IDealService
{
    private const string BaseRoute = "api/v1/deals";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<IReadOnlyList<DealListItem>>> ListAsync() =>
        call.SendAsync<IReadOnlyList<DealListItem>>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<AdminReviewQueue>> GetAdminReviewQueueAsync() =>
        call.SendAsync<AdminReviewQueue>(HttpMethod.Get, $"{BaseRoute}/admin-review-queue");

    public Task<ServiceResult<DealSummaryDto>> GetDealSummaryAsync(Guid dealId) =>
        call.SendAsync<DealSummaryDto>(HttpMethod.Get, $"{BaseRoute}/{dealId}/summary");

    public Task<ServiceResult<IReadOnlyList<DealSummaryDto>>> GetDealSummariesForContactAsync(Guid contactId) =>
        call.SendAsync<IReadOnlyList<DealSummaryDto>>(
            HttpMethod.Get, $"{BaseRoute}/by-contact/{contactId}/summaries");

    public Task<ServiceResult<bool>> RefreshDealStatusesAsync() =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/refresh-statuses");

    public Task<ServiceResult<DealTerminationSummary>> GetTerminationSummaryAsync(Guid dealId) =>
        call.SendAsync<DealTerminationSummary>(HttpMethod.Get, $"{BaseRoute}/{dealId}/termination-summary");

    public Task<ServiceResult<IReadOnlyList<DealCandidateItem>>> ListCandidatesAsync() =>
        call.SendAsync<IReadOnlyList<DealCandidateItem>>(HttpMethod.Get, $"{BaseRoute}/candidates");

    public Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request) =>
        call.SendAsync<DealListItem>(HttpMethod.Post, $"{BaseRoute}/request-closed", request);

    public Task<ServiceResult<DealListItem>> ConfirmClosedAsync(Guid dealId, ParcelStatus closingStatus) =>
        call.SendAsync<DealListItem>(
            HttpMethod.Post,
            $"{BaseRoute}/{dealId}/confirm-closed",
            new ConfirmClosedDealRequest(closingStatus));

    public Task<ServiceResult<DealListItem>> ReturnRequestAsync(Guid dealId, string? reviewNote = null) =>
        call.SendAsync<DealListItem>(
            HttpMethod.Post,
            $"{BaseRoute}/{dealId}/return-request",
            new ReturnDealRequestApiRequest(reviewNote));

    public Task<ServiceResult<DealListItem>> CancelDealAsync(
        Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount) =>
        call.SendAsync<DealListItem>(
            HttpMethod.Post,
            $"{BaseRoute}/{dealId}/cancel",
            new TerminateDealApiRequest(reason, moneyOutcome, refundedAmount));

    public Task<ServiceResult<DealListItem>> DefaultDealAsync(
        Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount) =>
        call.SendAsync<DealListItem>(
            HttpMethod.Post,
            $"{BaseRoute}/{dealId}/default",
            new TerminateDealApiRequest(reason, moneyOutcome, refundedAmount));

    public Task<ServiceResult<IReadOnlyList<DealPaymentDto>>> GetPaymentsAsync(Guid dealId) =>
        call.SendAsync<IReadOnlyList<DealPaymentDto>>(HttpMethod.Get, $"{BaseRoute}/{dealId}/payments/details");

    public Task<ServiceResult<IReadOnlyList<PaymentListItem>>> ListPaymentsAsync(Guid dealId) =>
        call.SendAsync<IReadOnlyList<PaymentListItem>>(HttpMethod.Get, $"{BaseRoute}/{dealId}/payments");

    public Task<ServiceResult<PaymentListItem>> RecordPaymentAsync(RecordPaymentRequest request) =>
        call.SendAsync<PaymentListItem>(HttpMethod.Post, $"{BaseRoute}/{request.DealId}/payments", request);

    public Task<ServiceResult<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId) =>
        call.SendAsync<PaymentListItem>(HttpMethod.Post, $"{BaseRoute}/payments/{paymentId}/confirm");

    public Task<ServiceResult<PaymentListItem>> ReturnPaymentAsync(Guid paymentId, string? reviewNote) =>
        call.SendAsync<PaymentListItem>(
            HttpMethod.Post,
            $"{BaseRoute}/payments/{paymentId}/return",
            new ReturnPaymentApiRequest(reviewNote));
}
