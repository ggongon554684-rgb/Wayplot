using WayPlot.domain.Common;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// The lead scoring rules surface PipelineSummaryPresenter needs, so the same screen can talk to the
/// in-process service or to WayPlot.api.
/// </summary>
public interface ILeadScoringRulesService
{
    bool CanEdit { get; }
    string? EditUnavailableReason { get; }
    Task<ServiceResult<LeadScoringRulesSnapshot>> GetAsync();
    Task<ServiceResult<LeadScoringRulesSnapshot>> SaveAsync(LeadScoringRulesRequest request);
}
