using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.Api.MainTransaction;

/// <summary>
/// ILeadService over WayPlot.api. Sends the same request records the in-process service takes and
/// returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiLeadService(HttpClient http, AuthClient auth) : ILeadService
{
    private const string BaseRoute = "api/v1/leads";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<LeadDto>> AttachContactToParcelAsync(AttachLeadRequest request) =>
        call.SendAsync<LeadDto>(HttpMethod.Post, $"{BaseRoute}/attach", request);

    public Task<ServiceResult<IReadOnlyList<LeadDto>>> ListByParcelAsync(Guid parcelId) =>
        call.SendAsync<IReadOnlyList<LeadDto>>(HttpMethod.Get, $"{BaseRoute}/by-parcel/{parcelId}");

    public Task<ServiceResult<IReadOnlyList<ContactLeadCardDto>>> ListByContactAsync(Guid contactId) =>
        call.SendAsync<IReadOnlyList<ContactLeadCardDto>>(HttpMethod.Get, $"{BaseRoute}/by-contact/{contactId}");

    public Task<ServiceResult<IReadOnlyList<LeadListItem>>> ListAsync(LeadStage? stage, string? search)
    {
        var query = new List<string>();
        if (stage is { } selectedStage)
            query.Add($"stage={Uri.EscapeDataString(selectedStage.ToString())}");
        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search)}");
        var route = query.Count == 0 ? BaseRoute : $"{BaseRoute}?{string.Join("&", query)}";
        return call.SendAsync<IReadOnlyList<LeadListItem>>(HttpMethod.Get, route);
    }

    public Task<ServiceResult<LeadFileDto>> GetFileAsync(Guid leadId) =>
        call.SendAsync<LeadFileDto>(HttpMethod.Get, $"{BaseRoute}/{leadId}/file");

    public Task<ServiceResult<Guid>> AddLeadForContactAsync(
        Guid contactId, Guid parcelId, string? note = null, Guid? assignToStaffId = null) =>
        call.SendAsync<Guid>(
            HttpMethod.Post,
            $"{BaseRoute}/for-contact",
            new AddLeadForContactRequest(contactId, parcelId, note, assignToStaffId));

    public Task<ServiceResult<Guid>> SwitchLotAsync(Guid leadId, Guid newParcelId, string? reason = null) =>
        call.SendAsync<Guid>(
            HttpMethod.Post,
            $"{BaseRoute}/{leadId}/switch-lot",
            new SwitchLotRequest(newParcelId, reason));

    public Task<ServiceResult<PipelineBoardDto>> GetPipelineBoardAsync(PipelineFilter filter) =>
        call.SendAsync<PipelineBoardDto>(HttpMethod.Post, $"{BaseRoute}/board", filter);

    public Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid leadId) =>
        call.SendAsync<IReadOnlyList<LeadMoveOptionDto>>(HttpMethod.Get, $"{BaseRoute}/{leadId}/allowed-moves");

    public Task<ServiceResult<IReadOnlyList<TimelineItemDto>>> GetLeadTimelineAsync(Guid leadId) =>
        call.SendAsync<IReadOnlyList<TimelineItemDto>>(HttpMethod.Get, $"{BaseRoute}/{leadId}/timeline");

    public Task<ServiceResult<bool>> SetAppointmentAsync(Guid leadId, DateTime? localDateTime) =>
        call.SendAsync<bool>(
            HttpMethod.Put,
            $"{BaseRoute}/{leadId}/appointment",
            new SetAppointmentRequest(localDateTime));

    public Task<ServiceResult<bool>> ReassignLeadAsync(Guid leadId, Guid toStaffId, string? note = null) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/{leadId}/reassign",
            new ReassignLeadNoteRequest(toStaffId, note));

    public Task<ServiceResult<bool>> ReassignContactAsync(Guid contactId, Guid toStaffId, bool includeOpenLeads) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{BaseRoute}/reassign-contact",
            new ReassignContactApiRequest(contactId, toStaffId, includeOpenLeads));

    public Task<ServiceResult<ReassignmentSummary>> ReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId) =>
        call.SendAsync<ReassignmentSummary>(
            HttpMethod.Post,
            $"{BaseRoute}/reassign-all",
            new ReassignAllRequest(fromStaffId, toStaffId));

    public Task<ServiceResult<ReassignmentSummary>> PreviewReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId) =>
        call.SendAsync<ReassignmentSummary>(
            HttpMethod.Post,
            $"{BaseRoute}/reassign-all/preview",
            new ReassignAllRequest(fromStaffId, toStaffId));

    public Task<ServiceResult<LeadDto>> MoveStageAsync(MoveStageRequest request) =>
        call.SendAsync<LeadDto>(HttpMethod.Post, $"{BaseRoute}/{request.LeadId}/move-stage", request);
}
