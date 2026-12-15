using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Presenters.Shared.MainTransaction;

public interface IPipelineView
{
    bool IsDisposed { get; }
    void ShowBoard(PipelineBoardDto board);
    void ShowStatus(string text, bool isError);
}

public sealed class PipelinePresenter(
    IPipelineView view,
    ILeadService leads,
    IInteractionService interactions,
    IParcelService parcels,
    IDealService deals,
    IStaffService staff,
    IPipelineStageProvider stages,
    IPipelineConfigService pipelineConfig,
    ICurrentUser user,
    TenantAccessPolicy access,
    IServiceCaseService? serviceCases = null)
{
    private int _latest;

    public bool IsAdmin => user.Role == Roles.TenantAdmin;
    public bool CanMutate => access.CanOperationalWork;
    public bool CanActOnLeads => (user.Role is Roles.Agent or Roles.TenantAdmin) && user.UserId is not null;
    public bool CanSendContactMessages => CanActOnLeads;
    public bool CanManageViewingDates => CanActOnLeads && !user.ReadOnly;
    public bool CanRecordCases =>
        access.CanOperationalWork && serviceCases is not null && (!user.ReadOnly || user.IsSystemOperation);
    public string MutationUnavailableReason => access.MutationUnavailableReason;
    public IReadOnlyList<PipelineStageInfo> Stages => stages.GetStages();
    public LeadStage ClosingStage => stages.ClosingStage;
    public string StageDisplayName(LeadStage stage) => stages.GetDisplayName(stage);

    public async Task LoadAsync(PipelineFilter filter)
    {
        var ticket = ++_latest;
        if (view.IsDisposed) return;
        view.ShowStatus("Loading pipeline...", false);
        try
        {
            var result = await leads.GetPipelineBoardAsync(filter);
            if (ticket != _latest || view.IsDisposed) return;
            WayPlot.UI.Infrastructure.AppLog.Info("PipelinePresenter.LoadAsync: ok=" + result.Ok +
                ", columns=" + (result.Value?.Columns.Count ?? -1) +
                ", cards=" + (result.Value?.Columns.Sum(column => column.Cards.Count) ?? -1));
            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message, true);
                return;
            }
            view.ShowBoard(result.Value);
            view.ShowStatus("", false);
        }
        catch (Exception ex)
        {
            WayPlot.UI.Infrastructure.AppLog.Error("PipelinePresenter.LoadAsync", ex);
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not load the pipeline. Try again.", true);
        }
    }

    public Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> AllowedMovesAsync(Guid leadId) =>
        leads.GetAllowedMovesAsync(leadId);

    public Task<ServiceResult<LeadDto>> MoveAsync(MoveStageRequest request) =>
        leads.MoveStageAsync(request);

    public Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid leadId) =>
        leads.GetAllowedMovesAsync(leadId);

    public Task<ServiceResult<IReadOnlyList<DealCandidateItem>>> DealCandidatesAsync() =>
        deals.ListCandidatesAsync();

    public Task<ServiceResult<Guid>> SwitchLotAsync(Guid leadId, Guid parcelId, string? reason) =>
        leads.SwitchLotAsync(leadId, parcelId, reason);

    public Task<ServiceResult<IReadOnlyList<TimelineItemDto>>> TimelineAsync(Guid leadId) =>
        leads.GetLeadTimelineAsync(leadId);

    public Task<ServiceResult<LeadFileDto>> LeadFileAsync(Guid leadId) =>
        leads.GetFileAsync(leadId);

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ParcelsAsync() =>
        parcels.ListAsync();

    public Task<ServiceResult<IReadOnlyList<ParcelFilterOption>>> ParcelFilterOptionsAsync() =>
        parcels.ListFilterOptionsAsync();

    public Task<ServiceResult<IReadOnlyList<StaffListItem>>> StaffAsync() =>
        staff.ListStaffAsync();

    public Task<ServiceResult<IReadOnlyList<LeadListItem>>> SearchLeadsAsync(string? search) =>
        leads.ListAsync(null, search);

    public Task<ServiceResult<InteractionListItem>> LogAsync(LogInteractionRequest request) =>
        interactions.LogAsync(request);

    public Task<ServiceResult<string>> GetContactChannelAsync(Guid leadId, InteractionChannel channel) =>
        interactions.GetContactChannelAsync(leadId, channel);

    public Task<ServiceResult<bool>> SetAppointmentAsync(Guid leadId, DateTime? localDateTime) =>
        leads.SetAppointmentAsync(leadId, localDateTime);

    public Task<ServiceResult<ServiceCaseListItem>> RecordServiceCaseAsync(RecordServiceCaseRequest request) =>
        serviceCases?.RecordAsync(request)
        ?? Task.FromResult(ServiceResult<ServiceCaseListItem>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request) =>
        deals.RequestClosedAsync(request);

    public Task<ServiceResult<PipelineStageAdminSnapshot>> GetPipelineStagesForAdminAsync() =>
        pipelineConfig.GetAllForAdminAsync();

    public Task<ServiceResult<PipelineStageConfigSnapshot>> SavePipelineStagesAsync(PipelineStageSaveRequest request) =>
        pipelineConfig.SaveAsync(request);
}
