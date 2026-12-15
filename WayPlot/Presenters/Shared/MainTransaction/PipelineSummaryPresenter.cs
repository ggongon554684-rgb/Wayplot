using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Presenters.Shell;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Presenters.Shared.MainTransaction;

public interface IPipelineSummaryView
{
    bool IsDisposed { get; }
    void ShowSummary(PipelineBoardDto board);
    void ShowStatus(string text, bool isError);
    void ShowLoading(string message);
    void ShowError(string message);
    bool IsAgentFilterable(StaffListItem staff);
}

/// <summary>
/// Read-only view of where leads currently sit in the pipeline, plus access to stage configuration
/// for Tenant Admins. Stage names and order come from the configured IPipelineStageProvider via
/// LeadService; this presenter never interprets LeadStage values itself.
/// </summary>
public sealed class PipelineSummaryPresenter(
    IPipelineSummaryView view,
    ILeadService leads,
    IParcelService parcels,
    IStaffService staff,
    IPipelineConfigService pipelineConfig,
    ILeadScoringRulesService scoringRules,
    ICurrentUser user,
    ITenantFeatures? features = null,
    IServiceCaseService? serviceCases = null)
{
    private int _latest;

    public bool IsAdmin => user.Role == Roles.TenantAdmin;
    public bool HasBranching => features?.Branching == true;
    public bool IsReadOnly => user.ReadOnly;
    public bool CanConfigureStages => IsAdmin && !user.ReadOnly;
    public string ConfigureStagesUnavailableReason => user.ReadOnly
        ? TenantAccessPolicy.ReadOnlyWorkspaceMessage
        : "Only a Tenant Admin can change pipeline stages.";

    /// <summary>The scoring table is a Tenant Admin edit on a plan that scores leads.</summary>
    public bool CanEditScoringRules => scoringRules.CanEdit;

    public string? EditScoringRulesUnavailableReason => scoringRules.EditUnavailableReason;
    public bool CanSeeCaseAction =>
        serviceCases is not null && user.UserId is not null
        && (user.Role is Roles.Agent or Roles.TenantAdmin);
    public bool CanRecordCases => CanSeeCaseAction && !user.ReadOnly;
    public string CaseActionUnavailableReason => user.ReadOnly
        ? TenantAccessPolicy.ReadOnlyWorkspaceMessage
        : "Only Agents and Tenant Admins can record cases.";

    public bool CanAssignServiceCaseTo(StaffListItem staff) =>
        staff.IsActive && (staff.Role is Roles.Agent or Roles.TenantAdmin);

    public Task<ServiceResult<LeadScoringRulesSnapshot>> GetScoringRulesAsync() =>
        scoringRules.GetAsync();

    public Task<ServiceResult<LeadScoringRulesSnapshot>> SaveScoringRulesAsync(
        LeadScoringRulesRequest request) => scoringRules.SaveAsync(request);

    /// <summary>The signed-in session and plan flags used by screen-extension slots.</summary>
    public ICurrentUser CurrentUser => user;
    public ITenantFeatures? Features => features;

    /// <summary>Only active Agents can be chosen in the agent filter.</summary>
    public static bool IsAgentFilterableRole(string role) => StaffRolePolicy.IsAssignableAgentRole(role);
    public bool IsAgentFilterable(StaffListItem staff) => IsAgentFilterableRole(staff.Role);

    public async Task LoadAsync(PipelineFilter filter)
    {
        var ticket = ++_latest;
        if (view.IsDisposed) return;
        view.ShowLoading("Loading pipeline summary...");
        try
        {
            var result = await leads.GetPipelineBoardAsync(filter);
            if (ticket != _latest || view.IsDisposed) return;
            if (!result.Ok || result.Value is null)
            {
                view.ShowError(result.Message);
                return;
            }

            view.ShowSummary(result.Value);
            view.ShowStatus(string.Empty, false);
        }
        catch (Exception ex)
        {
            WayPlot.UI.Infrastructure.AppLog.Error("PipelineSummaryPresenter.LoadAsync", ex);
            if (ticket == _latest && !view.IsDisposed)
                view.ShowError("Could not load the pipeline summary. Try again.");
        }
    }

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ParcelsAsync() => parcels.ListAsync();

    public Task<ServiceResult<IReadOnlyList<StaffListItem>>> StaffAsync() => staff.ListStaffAsync();

    public Task<ServiceResult<IReadOnlyList<BranchListItem>>> BranchesAsync() => staff.ListBranchesAsync();

    public Task<ServiceResult<ServiceCaseListItem>> RecordServiceCaseAsync(RecordServiceCaseRequest request) =>
        serviceCases?.RecordAsync(request)
        ?? Task.FromResult(ServiceResult<ServiceCaseListItem>.Fail("Case handling is unavailable."));

    public Task<ServiceResult<PipelineStageAdminSnapshot>> GetPipelineStagesForAdminAsync() =>
        pipelineConfig.GetAllForAdminAsync();

    public Task<ServiceResult<PipelineStageConfigSnapshot>> SavePipelineStagesAsync(PipelineStageSaveRequest request) =>
        pipelineConfig.SaveAsync(request);
}
