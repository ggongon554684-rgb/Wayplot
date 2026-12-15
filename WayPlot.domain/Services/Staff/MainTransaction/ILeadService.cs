using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Staff.MainTransaction;

namespace WayPlot.domain.Services.Staff.MainTransaction;

/// <summary>
/// The lead and pipeline-board surface desktop presenters need, so the same screens can talk to the
/// in-process service or to WayPlot.api. Mirrors <see cref="LeadService"/> exactly: same names,
/// parameters and return types, and the same ServiceResult messages.
/// </summary>
public interface ILeadService
{
    Task<ServiceResult<LeadDto>> AttachContactToParcelAsync(AttachLeadRequest request);
    Task<ServiceResult<IReadOnlyList<LeadDto>>> ListByParcelAsync(Guid parcelId);
    Task<ServiceResult<IReadOnlyList<ContactLeadCardDto>>> ListByContactAsync(Guid contactId);
    Task<ServiceResult<IReadOnlyList<LeadListItem>>> ListAsync(LeadStage? stage, string? search);
    Task<ServiceResult<LeadFileDto>> GetFileAsync(Guid leadId);
    Task<ServiceResult<Guid>> AddLeadForContactAsync(
        Guid contactId, Guid parcelId, string? note = null, Guid? assignToStaffId = null);
    Task<ServiceResult<Guid>> SwitchLotAsync(Guid leadId, Guid newParcelId, string? reason = null);
    Task<ServiceResult<PipelineBoardDto>> GetPipelineBoardAsync(PipelineFilter filter);
    Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid leadId);
    Task<ServiceResult<IReadOnlyList<TimelineItemDto>>> GetLeadTimelineAsync(Guid leadId);
    Task<ServiceResult<bool>> SetAppointmentAsync(Guid leadId, DateTime? localDateTime);
    Task<ServiceResult<bool>> ReassignLeadAsync(Guid leadId, Guid toStaffId, string? note = null);
    Task<ServiceResult<bool>> ReassignContactAsync(Guid contactId, Guid toStaffId, bool includeOpenLeads);
    Task<ServiceResult<ReassignmentSummary>> ReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId);
    Task<ServiceResult<ReassignmentSummary>> PreviewReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId);
    Task<ServiceResult<LeadDto>> MoveStageAsync(MoveStageRequest request);
}
