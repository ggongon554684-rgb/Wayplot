using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.MainTransaction;

namespace WayPlot.api.Controllers.Shared.MainTransaction;

/// <summary>
/// Leads and pipeline-board endpoints. Deliberately thin: bind the request, call ILeadService, return
/// the envelope. Role gating on the controller refuses wrong JWT roles; row scope and lifecycle rules
/// stay in LeadService through TenantAccessPolicy.
/// </summary>
[ApiController]
[Route("api/v1/leads")]
[Authorize(Roles = TenantRoles)]
public sealed class LeadsController(ILeadService leads) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";
    private const string LeadIdMismatch = "The lead in the address does not match the lead in the request.";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<LeadListItem>>> ListAsync(
        [FromQuery] LeadStage? stage = null,
        [FromQuery] string? search = null) =>
        ServiceResultEnvelope<IReadOnlyList<LeadListItem>>.From(await leads.ListAsync(stage, search));

    [HttpGet("by-parcel/{parcelId:guid}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<LeadDto>>> ListByParcelAsync(Guid parcelId) =>
        ServiceResultEnvelope<IReadOnlyList<LeadDto>>.From(await leads.ListByParcelAsync(parcelId));

    [HttpGet("by-contact/{contactId:guid}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ContactLeadCardDto>>> ListByContactAsync(Guid contactId) =>
        ServiceResultEnvelope<IReadOnlyList<ContactLeadCardDto>>.From(await leads.ListByContactAsync(contactId));

    [HttpGet("{id:guid}/file")]
    public async Task<ServiceResultEnvelope<LeadFileDto>> GetFileAsync(Guid id) =>
        ServiceResultEnvelope<LeadFileDto>.From(await leads.GetFileAsync(id));

    [HttpGet("{id:guid}/allowed-moves")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid id) =>
        ServiceResultEnvelope<IReadOnlyList<LeadMoveOptionDto>>.From(await leads.GetAllowedMovesAsync(id));

    [HttpGet("{id:guid}/timeline")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<TimelineItemDto>>> GetTimelineAsync(Guid id) =>
        ServiceResultEnvelope<IReadOnlyList<TimelineItemDto>>.From(await leads.GetLeadTimelineAsync(id));

    [HttpPost("board")]
    public async Task<ServiceResultEnvelope<PipelineBoardDto>> GetPipelineBoardAsync(
        [FromBody] PipelineFilter filter) =>
        ServiceResultEnvelope<PipelineBoardDto>.From(await leads.GetPipelineBoardAsync(filter));

    [HttpPost("attach")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<LeadDto>> AttachAsync([FromBody] AttachLeadRequest request) =>
        ServiceResultEnvelope<LeadDto>.From(await leads.AttachContactToParcelAsync(request));

    [HttpPost("for-contact")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<Guid>> AddForContactAsync(
        [FromBody] AddLeadForContactRequest request) =>
        ServiceResultEnvelope<Guid>.From(await leads.AddLeadForContactAsync(
            request.ContactId, request.ParcelId, request.Note, request.AssignToStaffId));

    [HttpPost("{id:guid}/switch-lot")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<Guid>> SwitchLotAsync(
        Guid id, [FromBody] SwitchLotRequest request) =>
        ServiceResultEnvelope<Guid>.From(await leads.SwitchLotAsync(id, request.NewParcelId, request.Reason));

    [HttpPost("{id:guid}/move-stage")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<LeadDto>> MoveStageAsync(
        Guid id, [FromBody] MoveStageRequest request)
    {
        if (id != request.LeadId)
            return ServiceResultEnvelope<LeadDto>.Fail(LeadIdMismatch);
        return ServiceResultEnvelope<LeadDto>.From(await leads.MoveStageAsync(request));
    }

    [HttpPut("{id:guid}/appointment")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> SetAppointmentAsync(
        Guid id, [FromBody] SetAppointmentRequest request) =>
        ServiceResultEnvelope<bool>.From(await leads.SetAppointmentAsync(id, request.LocalDateTime));

    [HttpPost("{id:guid}/reassign")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ReassignLeadAsync(
        Guid id, [FromBody] ReassignLeadNoteRequest request) =>
        ServiceResultEnvelope<bool>.From(await leads.ReassignLeadAsync(id, request.ToStaffId, request.Note));

    [HttpPost("reassign-contact")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ReassignContactAsync(
        [FromBody] ReassignContactApiRequest request) =>
        ServiceResultEnvelope<bool>.From(await leads.ReassignContactAsync(
            request.ContactId, request.ToStaffId, request.IncludeOpenLeads));

    [HttpPost("reassign-all")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<ReassignmentSummary>> ReassignAllAsync(
        [FromBody] ReassignAllRequest request) =>
        ServiceResultEnvelope<ReassignmentSummary>.From(
            await leads.ReassignAllFromAgentAsync(request.FromStaffId, request.ToStaffId));

    [HttpPost("reassign-all/preview")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<ReassignmentSummary>> PreviewReassignAllAsync(
        [FromBody] ReassignAllRequest request) =>
        ServiceResultEnvelope<ReassignmentSummary>.From(
            await leads.PreviewReassignAllFromAgentAsync(request.FromStaffId, request.ToStaffId));
}
