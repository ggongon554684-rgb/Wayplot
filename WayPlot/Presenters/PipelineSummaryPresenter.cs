using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Admin;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot.Presenters;

public interface IPipelineSummaryView
{
    bool IsDisposed { get; }
    void ShowSummary(PipelineBoardDto board);
    void ShowStatus(string text, bool isError);
}

/// <summary>
/// Read-only view of where leads currently sit in the pipeline, plus access to stage configuration
/// for Tenant Admins. Stage names and order come from the configured IPipelineStageProvider via
/// LeadService; this presenter never interprets LeadStage values itself.
/// </summary>
public sealed class PipelineSummaryPresenter(
    IPipelineSummaryView view,
    LeadService leads,
    ParcelService parcels,
    StaffService staff,
    PipelineConfigService pipelineConfig,
    ICurrentUser user)
{
    private int _latest;

    public bool IsAdmin => user.Role == Roles.TenantAdmin;

    public async Task LoadAsync(PipelineFilter filter)
    {
        var ticket = ++_latest;
        if (view.IsDisposed) return;
        view.ShowStatus("Loading pipeline summary...", false);
        try
        {
            var result = await leads.GetPipelineBoardAsync(filter);
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowStatus(result.Message, true);
                return;
            }

            view.ShowSummary(result.Value);
            view.ShowStatus("", false);
        }
        catch (Exception ex)
        {
            WayPlot.UI.AppLog.Error("PipelineSummaryPresenter.LoadAsync", ex);
            if (ticket == _latest && !view.IsDisposed)
                view.ShowStatus("Could not load the pipeline summary. Try again.", true);
        }
    }

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ParcelsAsync() => parcels.ListAsync();

    public Task<ServiceResult<IReadOnlyList<StaffListItem>>> StaffAsync() => staff.ListStaffAsync();

    public Task<ServiceResult<PipelineStageAdminSnapshot>> GetPipelineStagesForAdminAsync() =>
        pipelineConfig.GetAllForAdminAsync();

    public Task<ServiceResult<PipelineStageConfigSnapshot>> SavePipelineStagesAsync(PipelineStageSaveRequest request) =>
        pipelineConfig.SaveAsync(request);
}
