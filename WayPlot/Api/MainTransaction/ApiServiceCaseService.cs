using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.Api.MainTransaction;

/// <summary>IServiceCaseService over WayPlot.api through <see cref="ApiCall"/>.</summary>
public sealed class ApiServiceCaseService(HttpClient http, AuthClient auth) : IServiceCaseService
{
    private const string BaseRoute = "api/v1/service-cases";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListForPartyAsync(
        Guid? contactId, Guid? ownerId)
    {
        var query = new List<string>();
        if (contactId is { } selectedContactId)
            query.Add($"contactId={selectedContactId}");
        if (ownerId is { } selectedOwnerId)
            query.Add($"ownerId={selectedOwnerId}");
        var route = query.Count == 0 ? $"{BaseRoute}/party" : $"{BaseRoute}/party?{string.Join("&", query)}";
        return call.SendAsync<IReadOnlyList<ServiceCaseListItem>>(HttpMethod.Get, route);
    }

    public Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListOpenComplaintsAsync() =>
        call.SendAsync<IReadOnlyList<ServiceCaseListItem>>(HttpMethod.Get, $"{BaseRoute}/open-complaints");

    public Task<ServiceResult<IReadOnlyList<ServiceCaseListItem>>> ListArchivedCasesAsync() =>
        call.SendAsync<IReadOnlyList<ServiceCaseListItem>>(HttpMethod.Get, $"{BaseRoute}/archived");

    public Task<ServiceResult<ServiceCaseListItem>> RecordAsync(RecordServiceCaseRequest request) =>
        call.SendAsync<ServiceCaseListItem>(HttpMethod.Post, BaseRoute, request);

    public Task<ServiceResult<bool>> StartReviewAsync(Guid caseId) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{caseId}/start-review");

    public Task<ServiceResult<bool>> AssignAsync(Guid caseId, Guid staffId) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/{caseId}/assign",
            new AssignServiceCaseRequest(staffId));

    public Task<ServiceResult<bool>> ResolveAsync(Guid caseId, string? note) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/{caseId}/resolve",
            new ResolveServiceCaseRequest(note));

    public Task<ServiceResult<bool>> ReopenAsync(Guid caseId) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{caseId}/reopen");

    public Task<ServiceResult<bool>> ArchiveCaseAsync(Guid caseId, string reason) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/{caseId}/archive",
            new ArchiveServiceCaseRequest(reason));

    public Task<ServiceResult<Guid>> ConvertInquiryToLeadAsync(
        Guid caseId, Guid parcelId, string? note = null) =>
        call.SendAsync<Guid>(
            HttpMethod.Post,
            $"{BaseRoute}/{caseId}/convert-to-lead",
            new ConvertInquiryToLeadRequest(parcelId, note));
}
