using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.Presenters.Shell;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Presenters.Shared.DataCollection;

public interface IContactsView
{
    void ShowContacts(IReadOnlyList<PeopleListItemDto> people);
    void ShowStatus(string text, bool isError);
    bool IsDisposed { get; }
    bool IsAssignableAgent(StaffListItem staff);
}

/// <summary>Loads and searches the contact list and saves new contacts. All rules stay in ContactService.</summary>
public sealed class ContactsPresenter(
    IContactsView view,
    IContactService contacts,
    ContactImportService imports,
    ILeadService leads,
    IParcelService parcels,
    IStaffService staff,
    IDealService deals,
    IDocumentService documents,
    ICurrentUser user,
    ITenantFeatures features,
    TenantAccessPolicy access,
    IPipelineStageProvider pipelineStages,
    ICampaignService? campaigns = null,
    IServiceCaseService? serviceCases = null)
{
    private int _latest;

    public bool CanImport => access.CanOperationalWork;
    public bool CanAssignImportedContacts => user.Role == Roles.TenantAdmin;
    public bool CanEditContacts => access.CanOperationalWork;
    public bool CanCapture => access.CanOperationalWork;
    public string CaptureUnavailableReason => access.MutationUnavailableReason;
    public bool IsAdmin => user.Role == Roles.TenantAdmin;
    public bool IsAgent => user.Role == Roles.Agent;
    public bool CanShowDealDocuments => access.IsAgent || access.IsBranchManager;
    public bool CanAttachDealDocuments => access.IsAgent && access.CanOperationalWork;
    public string DealDocumentAddUnavailableReason => access.IsBranchManager
        ? "Branch Managers can view deal documents only."
        : "Only Agents and Tenant Admins can add deal documents.";
    public bool CanAddOrSwitchLeads => access.CanOperationalWork;
    public string LeadMutationUnavailableReason => access.MutationUnavailableReason;
    public bool CanRecordCases => serviceCases is not null && access.CanOperationalWork;
    public bool IsTenantAdmin => user.Role == Roles.TenantAdmin;
    public Guid? CurrentStaffId => user.UserId;
    public bool CanAssignServiceCaseTo(StaffListItem staff) =>
        staff.IsActive && (staff.Role is Roles.TenantAdmin or Roles.Agent);

    /// <summary>FIX2 L4: display names and order for stage choices come only from the configured provider.</summary>
    public IReadOnlyList<PipelineStageInfo> LeadStages => pipelineStages.GetStages();

    /// <summary>The signed-in session and plan flags used by screen-extension slots.</summary>
    public ICurrentUser CurrentUser => user;
    public ITenantFeatures Features => features;

    /// <summary>Only active Agents can receive imported or filtered contacts.</summary>
    public static bool IsAssignableAgentRole(string role) => StaffRolePolicy.IsAssignableAgentRole(role);
    public bool IsAssignableAgent(StaffListItem staff) => IsAssignableAgentRole(staff.Role);

    private IReadOnlySet<PersonKind> _kinds = new HashSet<PersonKind>();
    private Guid? _agentFilter;

    public void SetKindFilter(IReadOnlySet<PersonKind> kinds) => _kinds = kinds;
    public void SetAgentFilter(Guid? staffId) => _agentFilter = staffId;

    /// <summary>notice replaces the usual "N contacts" line (used to show the result of a save).</summary>
    public async Task LoadAsync(string? search = null, string? notice = null)
    {
        var ticket = ++_latest;
        try
        {
            if (view.IsDisposed) return;
            await pipelineStages.EnsureLoadedAsync();
            var result = await contacts.ListPeopleAsync(new PeopleFilter(
                _kinds,
                search,
                IsAdmin ? _agentFilter : null,
                200));
            if (ticket != _latest || view.IsDisposed) return;   // a newer search is running; ignore this older answer

            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message ?? "Could not load contacts.", true);
                return;
            }

            view.ShowContacts(result.Value);
            view.ShowStatus(notice ?? Summary(result.Value.Count, search), false);
        }
        catch (Exception ex)
        {
            WayPlot.UI.Infrastructure.AppLog.Error("ContactsPresenter.LoadAsync", ex);
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not load contacts. Check the database connection and try again.", true);
        }
    }

    public async Task<ServiceResult<IReadOnlyList<StaffListItem>>> ListStaffAsync() =>
        await staff.ListStaffAsync();

    public async Task<ServiceResult<ContactListItem>> GetContactAsync(Guid contactId) =>
        await contacts.GetAsync(contactId);

    public Task<ServiceResult<ContactListItem>> UpdateContactAsync(UpdateContactRequest request) =>
        contacts.UpdateAsync(request);

    public Task<ServiceResult<bool>> ArchiveContactAsync(Guid contactId) =>
        contacts.ArchiveContactAsync(contactId);

    /// <summary>The contact's promo and payment-reminder log, newest first.</summary>
    public async Task<ServiceResult<IReadOnlyList<ContactMessage>>> ListMessagesAsync(Guid contactId) =>
        campaigns is null
            ? ServiceResult<IReadOnlyList<ContactMessage>>.Success(Array.Empty<ContactMessage>())
            : await campaigns.LoadContactMessagesAsync(contactId);

    public async Task<ServiceResult<IReadOnlyList<ContactLeadCardDto>>> ListByContactAsync(Guid contactId) =>
        await leads.ListByContactAsync(contactId);

    public Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListServiceCasesAsync(
        Guid? contactId, Guid? ownerId) =>
        serviceCases?.ListForPartyAsync(contactId, ownerId)
        ?? Task.FromResult(ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<ServiceCaseListItem>> RecordServiceCaseAsync(RecordServiceCaseRequest request) =>
        serviceCases?.RecordAsync(request)
        ?? Task.FromResult(ServiceResult<ServiceCaseListItem>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> StartComplaintReviewAsync(Guid caseId) =>
        serviceCases?.StartReviewAsync(caseId)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> AssignComplaintAsync(Guid caseId, Guid staffId) =>
        serviceCases?.AssignAsync(caseId, staffId)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> ResolveServiceCaseAsync(Guid caseId, string note) =>
        serviceCases?.ResolveAsync(caseId, note)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> ArchiveCaseAsync(Guid caseId, string reason) =>
        serviceCases?.ArchiveCaseAsync(caseId, reason)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<bool>> ReopenServiceCaseAsync(Guid caseId) =>
        serviceCases?.ReopenAsync(caseId)
        ?? Task.FromResult(ServiceResult<bool>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<Guid>> ConvertInquiryToLeadAsync(Guid caseId, Guid parcelId, string? note) =>
        serviceCases?.ConvertInquiryToLeadAsync(caseId, parcelId, note)
        ?? Task.FromResult(ServiceResult<Guid>.Fail("Case handling is unavailable."));

    public async Task<ServiceResult<IReadOnlyList<ParcelDto>>> ListParcelsAsync() =>
        await parcels.ListAsync();

    public async Task<ServiceResult<Guid>> AddLeadAsync(Guid contactId, Guid parcelId, string? note, Guid? agentId) =>
        await leads.AddLeadForContactAsync(contactId, parcelId, note, agentId);

    public async Task<ServiceResult<Guid>> SwitchLotAsync(Guid leadId, Guid parcelId, string? reason) =>
        await leads.SwitchLotAsync(leadId, parcelId, reason);

    public async Task<ServiceResult<IReadOnlyList<DealSummaryDto>>> GetDealSummariesAsync(Guid contactId) =>
        await deals.GetDealSummariesForContactAsync(contactId);

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListDocumentsForDealAsync(Guid dealId)
    {
        try { return await documents.ListForDealAsync(dealId); }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(
                "Could not load deal documents. Reload and try again.");
        }
    }

    public async Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListDocumentsForParcelAsync(Guid parcelId)
    {
        try { return await documents.ListForParcelAsync(parcelId); }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<DocumentListItem>>.Fail(
                "Could not load parcel documents. Reload and try again.");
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

    public async Task<ServiceResult<IReadOnlyList<DealPaymentDto>>> GetPaymentsAsync(Guid dealId) =>
        await deals.GetPaymentsAsync(dealId);

    public async Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid leadId) =>
        await leads.GetAllowedMovesAsync(leadId);

    /// <summary>FIX2 L4: the Contacts detail Move stage action uses the same service path as the parcel dialog.</summary>
    public async Task<ServiceResult<LeadDto>> MoveStageAsync(MoveStageRequest request) =>
        await leads.MoveStageAsync(request);

    public async Task<ServiceResult<IReadOnlyList<DealCandidateItem>>> GetDealCandidatesAsync() =>
        await deals.ListCandidatesAsync();

    public async Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request) =>
        await deals.RequestClosedAsync(request);

    public async Task<ServiceResult<DealListItem>> ConfirmClosedAsync(Guid dealId, ParcelStatus status) =>
        await deals.ConfirmClosedAsync(dealId, status);

    public async Task<ServiceResult<DealListItem>> ReturnRequestAsync(Guid dealId, string? reviewNote = null) =>
        await deals.ReturnRequestAsync(dealId, reviewNote);

    public async Task<ServiceResult<PaymentListItem>> RecordPaymentAsync(RecordPaymentRequest request) =>
        await deals.RecordPaymentAsync(request);

    public async Task<ServiceResult<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId) =>
        await deals.ConfirmPaymentAsync(paymentId);

    public async Task<ServiceResult<PaymentListItem>> ReturnPaymentAsync(Guid paymentId, string? note) =>
        await deals.ReturnPaymentAsync(paymentId, note);

    public async Task<ServiceResult<DealListItem>> CancelDealAsync(Guid dealId, string reason,
        DealMoneyOutcome? outcome, decimal? refundedAmount) =>
        await deals.CancelDealAsync(dealId, reason, outcome, refundedAmount);

    public async Task<ServiceResult<DealListItem>> DefaultDealAsync(Guid dealId, string reason,
        DealMoneyOutcome? outcome, decimal? refundedAmount) =>
        await deals.DefaultDealAsync(dealId, reason, outcome, refundedAmount);

    public async Task<ServiceResult<DealTerminationSummary>> GetTerminationSummaryAsync(Guid dealId) =>
        await deals.GetTerminationSummaryAsync(dealId);

    public async Task RefreshDealStatusesAsync()
    {
        try { await deals.RefreshDealStatusesAsync(); }
        catch (Exception ex) { WayPlot.UI.Infrastructure.AppLog.Error("RefreshDealStatusesAsync", ex); }
    }

    public async Task<ServiceResult<CaptureContactResult>> CaptureAsync(CaptureContactRequest request)
    {
        try
        {
            return await contacts.CaptureAsync(request);
        }
        catch (Exception)
        {
            // For example two people saving the same phone at once: the database refuses the second one.
            return ServiceResult<CaptureContactResult>.Fail("The contact could not be saved. Nothing was changed. Try again.");
        }
    }

    public async Task<ServiceResult<ContactReferralOptions>> GetReferralOptionsAsync()
    {
        try
        {
            return await contacts.ListReferralOptionsAsync();
        }
        catch (Exception)
        {
            return ServiceResult<ContactReferralOptions>.Fail(
                "Could not load referrer choices. Check the database connection and try again.");
        }
    }

    public ServiceResult<IReadOnlyList<ImportCsvColumn>> ReadImportColumns(string csvContent)
    {
        try
        {
            return imports.ReadColumns(csvContent);
        }
        catch (Exception)
        {
            return ServiceResult<IReadOnlyList<ImportCsvColumn>>.Fail("Could not read the CSV file.");
        }
    }

    public async Task<ServiceResult<ContactImportPreview>> PreviewImportAsync(
        string csvContent,
        ContactImportMapping mapping)
    {
        try
        {
            return await imports.PreviewAsync(csvContent, mapping);
        }
        catch (Exception)
        {
            return ServiceResult<ContactImportPreview>.Fail("Could not preview the import. Check the database connection and try again.");
        }
    }

    public async Task<ServiceResult<ContactImportSummary>> ImportCsvAsync(
        string csvContent,
        ContactImportMapping mapping)
    {
        try
        {
            return await imports.ImportAsync(csvContent, mapping);
        }
        catch (Exception)
        {
            return ServiceResult<ContactImportSummary>.Fail("The import could not be completed. Check the database connection and try again.");
        }
    }

    private static string Summary(int count, string? search)
    {
        var searching = !string.IsNullOrWhiteSpace(search);
        if (count == 0)
            return searching ? $"No contacts match \"{search!.Trim()}\"." : "No contacts yet. Use New contact to add one.";
        if (count == 200)
            return "Showing the first 200. Refine the search.";
        var noun = count == 1 ? "1 person" : $"{count} people";
        return searching ? noun + " found" : noun;
    }
}
