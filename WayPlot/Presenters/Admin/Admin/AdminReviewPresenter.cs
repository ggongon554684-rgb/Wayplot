using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Presenters.Admin.Admin;

public sealed record AdminReviewData(
    IReadOnlyList<(DealListItem Deal, DealSummaryDto Summary)> ClosedRequests,
    IReadOnlyList<ReviewPaymentListItem> PendingPayments,
    IReadOnlyList<PayoutListItem> UnpaidPayouts,
    IReadOnlyList<ServiceCaseListItem> OpenComplaints,
    IReadOnlyList<ServiceCaseListItem> ArchivedCases);

public sealed class AdminReviewPresenter(
    IDealService deals,
    ICommissionService commissions,
    IPipelineStageProvider pipelineStages,
    IServiceCaseService? serviceCases = null,
    IStaffService? staff = null,
    IDocumentService? documents = null)
{
    public async Task<ServiceResult<AdminReviewData>> LoadAsync()
    {
        try
        {
            await pipelineStages.EnsureLoadedAsync();
            var queue = await deals.GetAdminReviewQueueAsync();
            if (!queue.Ok || queue.Value is null)
                return ServiceResult<AdminReviewData>.Fail(queue.Message);
            var payoutResult = await commissions.ListAsync();
            if (!payoutResult.Ok || payoutResult.Value is null)
                return ServiceResult<AdminReviewData>.Fail(payoutResult.Message);
            var complaints = serviceCases is null
                ? ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Success(Array.Empty<ServiceCaseListItem>())
                : await serviceCases.ListOpenComplaintsAsync();
            if (!complaints.Ok || complaints.Value is null)
                return ServiceResult<AdminReviewData>.Fail(complaints.Message);
            var archived = serviceCases is null
                ? ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Success([])
                : await serviceCases.ListArchivedCasesAsync();
            // The audit list is extra: a role that may not read it still gets the queue.
            var archivedCases = archived.Ok && archived.Value is not null ? archived.Value : [];

            var closed = new List<(DealListItem Deal, DealSummaryDto Summary)>();
            foreach (var deal in queue.Value.ClosedRequests)
            {
                var summary = await deals.GetDealSummaryAsync(deal.Id);
                if (!summary.Ok || summary.Value is null)
                    return ServiceResult<AdminReviewData>.Fail(summary.Message);
                closed.Add((deal, summary.Value));
            }

            var payouts = payoutResult.Value
                .Where(item => item.Status is CommissionStatus.Pending or CommissionStatus.Approved)
                .ToList();
            return ServiceResult<AdminReviewData>.Success(new AdminReviewData(
                closed, queue.Value.PaymentsAwaitingConfirmation, payouts, complaints.Value, archivedCases));
        }
        catch (Exception)
        {
            return ServiceResult<AdminReviewData>.Fail(
                "The review queue could not be loaded. Check the connection and try again.");
        }
    }

    public async Task<ServiceResult<DealListItem>> ConfirmClosedAsync(Guid dealId, ParcelStatus status)
    {
        try { return await deals.ConfirmClosedAsync(dealId, status); }
        catch (Exception) { return ServiceResult<DealListItem>.Fail("The request could not be confirmed. Reload and try again."); }
    }

    public async Task<ServiceResult<DealListItem>> ReturnClosedAsync(Guid dealId, string? reviewNote = null)
    {
        try { return await deals.ReturnRequestAsync(dealId, reviewNote); }
        catch (Exception) { return ServiceResult<DealListItem>.Fail("The request could not be returned. Reload and try again."); }
    }

    public async Task<ServiceResult<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId)
    {
        try { return await deals.ConfirmPaymentAsync(paymentId); }
        catch (Exception) { return ServiceResult<PaymentListItem>.Fail("The payment could not be confirmed. Reload and try again."); }
    }

    public async Task<ServiceResult<PaymentListItem>> ReturnPaymentAsync(Guid paymentId, string? note)
    {
        try { return await deals.ReturnPaymentAsync(paymentId, note); }
        catch (Exception) { return ServiceResult<PaymentListItem>.Fail("The payment could not be returned. Reload and try again."); }
    }

    public async Task<ServiceResult<bool>> ApproveAsync(PayoutListItem payout)
    {
        try { return await commissions.ApproveAsync(payout.Kind, payout.Id); }
        catch (Exception) { return ServiceResult<bool>.Fail("The payout could not be approved. Reload and try again."); }
    }

    public async Task<ServiceResult<bool>> MarkPaidAsync(PayoutListItem payout)
    {
        try { return await commissions.MarkPaidAsync(payout.Kind, payout.Id); }
        catch (Exception) { return ServiceResult<bool>.Fail("The payout could not be marked Paid. Reload and try again."); }
    }

    public async Task<ServiceResult<IReadOnlyList<DealPaymentDto>>> GetPaymentsAsync(Guid dealId)
    {
        try { return await deals.GetPaymentsAsync(dealId); }
        catch (Exception) { return ServiceResult<IReadOnlyList<DealPaymentDto>>.Fail("Payments could not be loaded."); }
    }

    public string StageDisplayName(LeadStage stage) => pipelineStages.GetDisplayName(stage);

    public Task<ServiceResult<IReadOnlyList<StaffListItem>>> ListStaffAsync() =>
        staff?.ListStaffAsync()
        ?? Task.FromResult(ServiceResult<IReadOnlyList<StaffListItem>>.Fail("Staff list is unavailable."));

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListDocumentsForDealAsync(Guid dealId)
    {
        if (documents is null)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail("Document service is unavailable.");
        try { return await documents.ListForDealAsync(dealId); }
        catch (Exception) { return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail("Could not load deal documents."); }
    }

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListDocumentsForParcelAsync(Guid parcelId)
    {
        if (documents is null)
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail("Document service is unavailable.");
        try { return await documents.ListForParcelAsync(parcelId); }
        catch (Exception) { return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail("Could not load parcel documents."); }
    }

    public async Task<ServiceResult<DocumentContent>> OpenDocumentAsync(Guid documentId)
    {
        if (documents is null)
            return ServiceResult<DocumentContent>.Fail("Document service is unavailable.");
        try { return await documents.OpenAsync(documentId); }
        catch (Exception) { return ServiceResult<DocumentContent>.Fail("Could not open the document."); }
    }

    public static bool CanAssignComplaintTo(StaffListItem staff) =>
        staff.IsActive && (staff.Role is Roles.TenantAdmin or Roles.Agent);

    public Task<ServiceResult<bool>> StartComplaintReviewAsync(Guid caseId) =>
        serviceCases?.StartReviewAsync(caseId)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> AssignComplaintAsync(Guid caseId, Guid staffId) =>
        serviceCases?.AssignAsync(caseId, staffId)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> ResolveComplaintAsync(Guid caseId, string note) =>
        serviceCases?.ResolveAsync(caseId, note)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));
}
