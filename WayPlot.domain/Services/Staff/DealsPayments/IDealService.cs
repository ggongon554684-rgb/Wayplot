using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Contract for deal lifecycle, admin review queue, and payment workflows.
/// Implemented by <see cref="DealService"/> in-process and by ApiDealService over WayPlot.api.
/// </summary>
public interface IDealService
{
    Task<ServiceResult<IReadOnlyList<DealListItem>>> ListAsync();
    Task<ServiceResult<AdminReviewQueue>> GetAdminReviewQueueAsync();
    Task<ServiceResult<DealSummaryDto>> GetDealSummaryAsync(Guid dealId);
    Task<ServiceResult<IReadOnlyList<DealSummaryDto>>> GetDealSummariesForContactAsync(Guid contactId);
    Task<ServiceResult<bool>> RefreshDealStatusesAsync();
    Task<ServiceResult<DealTerminationSummary>> GetTerminationSummaryAsync(Guid dealId);
    Task<ServiceResult<IReadOnlyList<DealCandidateItem>>> ListCandidatesAsync();
    Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request);
    Task<ServiceResult<DealListItem>> ConfirmClosedAsync(Guid dealId, ParcelStatus closingStatus);
    Task<ServiceResult<DealListItem>> ReturnRequestAsync(Guid dealId, string? reviewNote = null);
    Task<ServiceResult<DealListItem>> CancelDealAsync(
        Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount);
    Task<ServiceResult<DealListItem>> DefaultDealAsync(
        Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount);
    Task<ServiceResult<IReadOnlyList<DealPaymentDto>>> GetPaymentsAsync(Guid dealId);
    Task<ServiceResult<IReadOnlyList<PaymentListItem>>> ListPaymentsAsync(Guid dealId);
    Task<ServiceResult<PaymentListItem>> RecordPaymentAsync(RecordPaymentRequest request);
    Task<ServiceResult<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId);
    Task<ServiceResult<PaymentListItem>> ReturnPaymentAsync(Guid paymentId, string? reviewNote);
}
