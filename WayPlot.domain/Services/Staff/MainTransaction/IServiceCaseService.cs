using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;

namespace WayPlot.domain.Services.Staff.MainTransaction;

/// <summary>
/// The service-case surface Contacts, Pipeline, and Admin Review presenters need, so the same screens
/// can talk to the in-process service or to WayPlot.api.
/// </summary>
public interface IServiceCaseService
{
    Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListForPartyAsync(Guid? contactId, Guid? ownerId);
    Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListOpenComplaintsAsync();
    Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListArchivedCasesAsync();
    Task<ServiceResult<ServiceCaseListItem>> RecordAsync(RecordServiceCaseRequest request);
    Task<ServiceResult<bool>> StartReviewAsync(Guid caseId);
    Task<ServiceResult<bool>> AssignAsync(Guid caseId, Guid staffId);
    Task<ServiceResult<bool>> ResolveAsync(Guid caseId, string? note);
    Task<ServiceResult<bool>> ReopenAsync(Guid caseId);
    Task<ServiceResult<bool>> ArchiveCaseAsync(Guid caseId, string reason);
    Task<ServiceResult<Guid>> ConvertInquiryToLeadAsync(Guid caseId, Guid parcelId, string? note = null);
}
