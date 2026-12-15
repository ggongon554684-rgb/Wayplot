using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Admin.DealsPayments;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.UI.Presentation;

namespace WayPlot.Presenters.Shared.DealsPayments;

public interface IDealsView
{
    bool IsDisposed { get; }
    void ShowDeals(IReadOnlyList<DealListItem> deals);
    void ShowPayments(IReadOnlyList<PaymentListItem> payments);
    void ShowStatus(string text, bool isError);
    void ShowPaymentStatus(string text, bool isError);
}

public sealed record ActionAvailability(bool Visible, bool Enabled, string? DisabledReason);

public sealed record DealActionStates(
    ActionAvailability RequestClosed,
    ActionAvailability ConfirmClosed,
    ActionAvailability ReturnRequest,
    ActionAvailability CancelDeal,
    ActionAvailability DefaultDeal,
    ActionAvailability RecordPayment,
    ActionAvailability ConfirmPayment,
    ActionAvailability ReturnPayment,
    ActionAvailability LandownerPayouts,
    ActionAvailability Documents);

public sealed class DealsPresenter(
    IDealsView view,
    IDealService deals,
    ILandownerPayoutService landownerPayouts,
    IDocumentService documents,
    ICurrentUser user,
    IPipelineStageProvider pipelineStages,
    ITenantFeatures? features = null,
    IStaffService? staff = null,
    ICompanyProfileService? companyProfile = null)
{
    private int _latest;
    private int _latestPayments;

    /// <summary>Workspace state only; the role decisions stay in GetActionStates.</summary>
    public bool IsWorkspaceReadOnly => user.ReadOnly && !user.IsSystemOperation;

    public bool IsAdmin => user.Role == Roles.TenantAdmin;
    public bool HasBranching => Features?.Branching == true;

    public Task<ServiceResult<IReadOnlyList<BranchListItem>>> ListBranchesAsync() =>
        staff?.ListBranchesAsync()
        ?? Task.FromResult(ServiceResult<IReadOnlyList<BranchListItem>>.Success(Array.Empty<BranchListItem>()));

    /// <summary>Read by the view only to resolve contribution gates; never used for role decisions.</summary>
    public ICurrentUser CurrentUser => user;

    /// <summary>Slot contributions receive the real workspace flags through ModuleAccess.</summary>
    public ITenantFeatures? Features { get; } = features;

    public DealActionStates GetActionStates(DealListItem? deal, PaymentListItem? payment)
    {
        var isAgent = user.Role == Roles.Agent;
        var isTenantAdmin = user.Role == Roles.TenantAdmin;
        var recordPayment = DealActionPresentation.RecordPaymentForDeal(
            isAgent, IsWorkspaceReadOnly, deal?.Status, deal?.IsConfirmed == false);

        return new DealActionStates(
            ForRole(isAgent, null),
            ForRole(isTenantAdmin, ConfirmClosedDisabledReason(deal)),
            ForRole(isTenantAdmin, ReturnRequestDisabledReason(deal)),
            ForRole(isTenantAdmin, TerminationBlockedReason(deal, "cancel")),
            ForRole(isTenantAdmin, TerminationBlockedReason(deal, "default")),
            new ActionAvailability(recordPayment.Visible, recordPayment.Enabled, recordPayment.Reason),
            ForRole(isTenantAdmin, ConfirmPaymentDisabledReason(deal, payment)),
            ForRole(isTenantAdmin, ReturnPaymentDisabledReason(deal, payment)),
            ForRole(isTenantAdmin, deal is null ? "Select a deal first." : null),
            ForRole(isTenantAdmin, deal is null ? "Select a deal first." : null));
    }

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListDocumentsForDealAsync(Guid dealId)
    {
        try { return await documents.ListForDealAsync(dealId); }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(
                "Could not load deal documents. Reload and try again.");
        }
    }

    public async Task<(IReadOnlyList<DocumentListItem> DealDocs, IReadOnlyList<DocumentListItem> ParcelDocs)> LoadClosingDocumentsAsync(
        Guid dealId)
    {
        try
        {
            var dealDocs = await documents.ListForDealAsync(dealId);
            IReadOnlyList<DocumentListItem> parcelDocs = [];
            var summary = await deals.GetDealSummaryAsync(dealId);
            if (summary.Ok && summary.Value is not null)
            {
                var parcelResult = await documents.ListForParcelAsync(summary.Value.ParcelId);
                if (parcelResult.Ok && parcelResult.Value is not null)
                    parcelDocs = parcelResult.Value;
            }
            return (dealDocs.Ok && dealDocs.Value is not null ? dealDocs.Value : [], parcelDocs);
        }
        catch (Exception)
        {
            return ([], []);
        }
    }

    public async Task<ServiceResult<DocumentListItem>> AddDocumentForDealAsync(AddDealDocumentRequest request)
    {
        try { return await documents.AddForDealAsync(request); }
        catch (Exception)
        {
            return ServiceResult<DocumentListItem>.Fail(
                "Could not add the deal document. Reload and try again.");
        }
    }

    public async Task<ServiceResult<DocumentContent>> OpenDocumentAsync(Guid documentId)
    {
        try { return await documents.OpenAsync(documentId); }
        catch (Exception)
        {
            return ServiceResult<DocumentContent>.Fail(
                "Could not open the document. Reload and try again.");
        }
    }

    public async Task<ServiceResult<bool>> RemoveDocumentAsync(Guid documentId)
    {
        try { return await documents.RemoveAsync(documentId); }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(
                "Could not remove the document. Reload and try again.");
        }
    }

    public async Task LoadAsync(string? notice = null)
    {
        var ticket = ++_latest;
        if (view.IsDisposed) return;
        view.ShowStatus("Loading deals...", false);
        try
        {
            await pipelineStages.EnsureLoadedAsync();
            var result = await deals.ListAsync();
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message, true);
                return;
            }

            view.ShowDeals(result.Value);
            view.ShowStatus(notice ?? Summary(result.Value.Count), false);
        }
        catch (Exception)
        {
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not load deals. Check the database connection and try again.", true);
        }
    }

    public async Task<ServiceResult<IReadOnlyList<DealCandidateItem>>> GetCandidatesAsync()
    {
        try
        {
            return await deals.ListCandidatesAsync();
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<DealCandidateItem>>.Fail(
                "Could not load eligible leads. Check the database connection and try again.");
        }
    }

    public async Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request)
    {
        try
        {
            return await deals.RequestClosedAsync(request);
        }
        catch (Exception)
        {
            return ServiceResult<DealListItem>.Fail(
                "The Closed request could not be submitted. Nothing was confirmed; reload the list and try again.");
        }
    }

    public async Task<ServiceResult<DealListItem>> ConfirmClosedAsync(Guid dealId, ParcelStatus status)
    {
        try
        {
            return await deals.ConfirmClosedAsync(dealId, status);
        }
        catch (Exception)
        {
            return ServiceResult<DealListItem>.Fail(
                "The deal could not be confirmed. Reload the list and try again.");
        }
    }

    public async Task<ServiceResult<DealListItem>> ReturnRequestAsync(Guid dealId, string? reviewNote = null)
    {
        try
        {
            return await deals.ReturnRequestAsync(dealId, reviewNote);
        }
        catch (Exception)
        {
            return ServiceResult<DealListItem>.Fail("The request could not be returned. Reload the list and try again.");
        }
    }

    public async Task<ServiceResult<DealListItem>> CancelDealAsync(
        Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount)
    {
        try
        {
            return await deals.CancelDealAsync(dealId, reason, moneyOutcome, refundedAmount);
        }
        catch (Exception)
        {
            return ServiceResult<DealListItem>.Fail("The deal could not be cancelled. Reload the list and try again.");
        }
    }

    public async Task<ServiceResult<DealListItem>> DefaultDealAsync(
        Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount)
    {
        try
        {
            return await deals.DefaultDealAsync(dealId, reason, moneyOutcome, refundedAmount);
        }
        catch (Exception)
        {
            return ServiceResult<DealListItem>.Fail("The deal could not be defaulted. Reload the list and try again.");
        }
    }

    public async Task<ServiceResult<DealTerminationSummary>> GetTerminationSummaryAsync(Guid dealId)
    {
        try
        {
            return await deals.GetTerminationSummaryAsync(dealId);
        }
        catch (Exception)
        {
            return ServiceResult<DealTerminationSummary>.Fail(
                "The termination summary could not be loaded. Reload the deals list and try again.");
        }
    }

    public async Task LoadPaymentsAsync(Guid dealId)
    {
        var ticket = ++_latestPayments;
        if (view.IsDisposed) return;
        view.ShowPaymentStatus("Loading payments...", false);

        try
        {
            var result = await deals.ListPaymentsAsync(dealId);
            if (ticket != _latestPayments || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowPaymentStatus(result.Message, true);
                return;
            }

            view.ShowPayments(result.Value);
            view.ShowPaymentStatus(
                result.Value.Count == 0
                    ? "No payments recorded for this deal."
                    : result.Value.Count == 1 ? "1 payment" : $"{result.Value.Count} payments",
                false);
        }
        catch (Exception)
        {
            if (ticket == _latestPayments && !view.IsDisposed)
                view.ShowPaymentStatus("Could not load payments. Check the database connection and try again.", true);
        }
    }

    public void ClearPayments(string message)
    {
        _latestPayments++;
        if (view.IsDisposed) return;
        view.ShowPayments(Array.Empty<PaymentListItem>());
        view.ShowPaymentStatus(message, false);
    }

    public async Task<ServiceResult<PaymentListItem>> RecordPaymentAsync(RecordPaymentRequest request)
    {
        try
        {
            return await deals.RecordPaymentAsync(request);
        }
        catch (Exception)
        {
            return ServiceResult<PaymentListItem>.Fail(
                "The payment could not be recorded. Reload and try again.");
        }
    }

    public async Task<ServiceResult<LandownerPayoutsSummary>> ListPayoutsForDealAsync(Guid dealId)
    {
        try
        {
            return await landownerPayouts.ListPayoutsForDealAsync(dealId);
        }
        catch (Exception)
        {
            return ServiceResult<LandownerPayoutsSummary>.Fail(
                "Could not load landowner payouts. Reload and try again.");
        }
    }

    public async Task<ServiceResult<LandownerPayoutListItem>> RecordLandownerPayoutAsync(
        RecordLandownerPayoutRequest request)
    {
        try
        {
            return await landownerPayouts.RecordPayoutAsync(request);
        }
        catch (Exception)
        {
            return ServiceResult<LandownerPayoutListItem>.Fail(
                "The landowner payout could not be recorded. Reload and try again.");
        }
    }

    public async Task<ServiceResult<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId)
    {
        try
        {
            return await deals.ConfirmPaymentAsync(paymentId);
        }
        catch (Exception)
        {
            return ServiceResult<PaymentListItem>.Fail(
                "The payment could not be confirmed. Reload and try again.");
        }
    }

    public async Task<ServiceResult<PaymentListItem>> ReturnPaymentAsync(Guid paymentId, string? note)
    {
        try
        {
            return await deals.ReturnPaymentAsync(paymentId, note);
        }
        catch (Exception)
        {
            return ServiceResult<PaymentListItem>.Fail(
                "The payment could not be returned. Reload and try again.");
        }
    }

    public async Task<ServiceResult<string>> BuildStatementOfAccountAsync(DealListItem deal)
    {
        ArgumentNullException.ThrowIfNull(deal);
        if (!deal.IsConfirmed)
            return ServiceResult<string>.Fail("Confirm the Closed request before exporting a statement of account.");

        try
        {
            var summary = await deals.GetDealSummaryAsync(deal.Id);
            if (!summary.Ok || summary.Value is null)
                return ServiceResult<string>.Fail(summary.Message);

            var payments = await deals.GetPaymentsAsync(deal.Id);
            if (!payments.Ok || payments.Value is null)
                return ServiceResult<string>.Fail(payments.Message);

            string? companyName = null;
            if (companyProfile is not null)
            {
                var profile = await companyProfile.GetAsync();
                if (profile.Ok && profile.Value?.Current is { } current)
                    companyName = current.Name;
            }

            var html = StatementOfAccountBuilder.BuildHtml(
                deal, summary.Value, payments.Value, companyName, DateTime.Now);
            return ServiceResult<string>.Success(html, "Statement of account prepared.");
        }
        catch (Exception)
        {
            return ServiceResult<string>.Fail("The statement of account could not be prepared. Try again.");
        }
    }

    private static string Summary(int count) =>
        count == 0 ? "No deals yet." : count == 1 ? "1 deal" : $"{count} deals";

    private static ActionAvailability ForRole(bool visible, string? disabledReason) =>
        new(visible, visible && disabledReason is null, disabledReason);

    private string? ConfirmClosedDisabledReason(DealListItem? deal)
    {
        if (deal is null) return "Select a deal first.";
        if (deal.Status == DealStatus.Cancelled) return "This deal is cancelled.";
        if (deal.Status == DealStatus.FullyPaid) return "This deal is already fully paid.";
        if (deal.Status == DealStatus.Defaulted) return "A defaulted deal cannot be confirmed.";
        if (deal.IsConfirmed) return "This deal is already confirmed.";
        if (!deal.IsActive) return "This deal is no longer active.";
        if (deal.Status != DealStatus.Current) return "Only current deals can be confirmed.";
        if (!deal.CloseRequested) return "There is no pending Closed request.";
        if (deal.LeadStage != pipelineStages.ClosingStage)
            return $"Only a lead in {pipelineStages.GetDisplayName(pipelineStages.ClosingStage)} can be confirmed as Closed.";
        return null;
    }

    private static string? ReturnRequestDisabledReason(DealListItem? deal)
    {
        if (deal is null) return "Select a deal first.";
        if (deal.IsConfirmed || !deal.IsActive || !deal.CloseRequested || deal.Status != DealStatus.Current)
            return "Only a pending Closed request can be returned.";
        return null;
    }

    private static string? TerminationBlockedReason(DealListItem? deal, string action)
    {
        var actionPast = action == "cancel" ? "cancelled" : "defaulted";
        if (deal is null) return "Select a confirmed deal first.";
        if (deal.Status == DealStatus.FullyPaid)
            return action == "cancel"
                ? "A fully paid deal cannot be cancelled."
                : "A fully paid deal cannot be defaulted.";
        if (deal.Status == DealStatus.Cancelled)
            return "This deal is already Cancelled.";
        if (deal.Status == DealStatus.Defaulted)
            return "This deal is already Defaulted.";
        if (!deal.IsConfirmed || !deal.IsActive
            || deal.Status is not (DealStatus.Current or DealStatus.Overdue))
            return $"Only an active, confirmed Current or Overdue deal can be {actionPast}.";
        if (deal.HasAwaitingPayment)
            return "Confirm or return the pending payments first.";
        return null;
    }

    private static string? ConfirmPaymentDisabledReason(DealListItem? deal, PaymentListItem? payment)
    {
        if (deal is null) return "Select a deal first.";
        if (payment is null) return "Select a payment first.";
        if (payment.DealId != deal.Id) return "Select a payment from this deal.";
        if (payment.Status == PaymentStatus.Confirmed) return "This payment is already confirmed.";
        if (payment.Status == PaymentStatus.Returned) return "This payment was returned.";
        if (deal.Status == DealStatus.FullyPaid) return "This deal is already fully paid.";
        if (deal.Status == DealStatus.Cancelled) return "This deal is cancelled.";
        if (deal.Status == DealStatus.Defaulted) return "A defaulted deal cannot accept payment confirmation.";
        if (deal.Status != DealStatus.Current || !deal.IsActive || !deal.IsConfirmed)
            return "The payment's deal is not active and confirmed.";
        return null;
    }

    private static string? ReturnPaymentDisabledReason(DealListItem? deal, PaymentListItem? payment)
    {
        if (deal is null) return "Select a deal first.";
        if (payment is null) return "Select a payment first.";
        if (payment.DealId != deal.Id) return "Select a payment from this deal.";
        if (payment.Status == PaymentStatus.Confirmed)
        {
            if (deal.Status is DealStatus.Cancelled or DealStatus.Defaulted)
                return "A cancelled or defaulted deal cannot have a payment reversed.";
            return null;
        }
        if (payment.Status == PaymentStatus.Returned) return "This payment was already returned.";
        if (payment.Status != PaymentStatus.AwaitingAdmin) return "Only a payment awaiting review can be returned.";
        return null;
    }
}
