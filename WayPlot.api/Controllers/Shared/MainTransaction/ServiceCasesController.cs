using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.api.Controllers.Shared.MainTransaction;

/// <summary>
/// ServiceCase (Inquiry, Complaint, Feedback) endpoints. Deliberately thin: bind the request, call
/// IServiceCaseService, return the envelope. Role gating on the controller refuses wrong JWT roles;
/// row scope, subject-hiding, and workflow rules stay in ServiceCaseService through TenantAccessPolicy.
/// </summary>
[ApiController]
[Route("api/v1/service-cases")]
[Authorize(Roles = TenantRoles)]
public sealed class ServiceCasesController(IServiceCaseService serviceCases) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    // Resolving an inquiry or feedback is Agent work; a complaint resolves through the Tenant Admin rule.
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";

    [HttpGet("party")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ServiceCaseListItem>>> ListForPartyAsync(
        [FromQuery] Guid? contactId = null,
        [FromQuery] Guid? ownerId = null) =>
        ServiceResultEnvelope<IReadOnlyList<ServiceCaseListItem>>.From(
            await serviceCases.ListForPartyAsync(contactId, ownerId));

    [HttpGet("open-complaints")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ServiceCaseListItem>>> ListOpenComplaintsAsync() =>
        ServiceResultEnvelope<IReadOnlyList<ServiceCaseListItem>>.From(
            await serviceCases.ListOpenComplaintsAsync());

    [HttpGet("archived")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ServiceCaseListItem>>> ListArchivedCasesAsync() =>
        ServiceResultEnvelope<IReadOnlyList<ServiceCaseListItem>>.From(
            await serviceCases.ListArchivedCasesAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<ServiceCaseListItem>> RecordAsync(
        [FromBody] RecordServiceCaseRequest request) =>
        ServiceResultEnvelope<ServiceCaseListItem>.From(await serviceCases.RecordAsync(request));

    [HttpPost("{id:guid}/start-review")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> StartReviewAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await serviceCases.StartReviewAsync(id));

    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> AssignAsync(
        Guid id, [FromBody] AssignServiceCaseRequest request) =>
        ServiceResultEnvelope<bool>.From(await serviceCases.AssignAsync(id, request.StaffId));

    [HttpPost("{id:guid}/resolve")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> ResolveAsync(
        Guid id, [FromBody] ResolveServiceCaseRequest request) =>
        ServiceResultEnvelope<bool>.From(await serviceCases.ResolveAsync(id, request.Note));

    [HttpPost("{id:guid}/reopen")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ReopenAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await serviceCases.ReopenAsync(id));

    [HttpPost("{id:guid}/archive")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ArchiveAsync(
        Guid id, [FromBody] ArchiveServiceCaseRequest request) =>
        ServiceResultEnvelope<bool>.From(await serviceCases.ArchiveCaseAsync(id, request.Reason));

    [HttpPost("{id:guid}/convert-to-lead")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<Guid>> ConvertInquiryToLeadAsync(
        Guid id, [FromBody] ConvertInquiryToLeadRequest request) =>
        ServiceResultEnvelope<Guid>.From(
            await serviceCases.ConvertInquiryToLeadAsync(id, request.ParcelId, request.Note));
}
