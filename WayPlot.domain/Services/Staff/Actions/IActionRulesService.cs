using WayPlot.domain.Common;

namespace WayPlot.domain.Services.Staff.Actions;

/// <summary>
/// Contract for reading and saving the Tier B reminder periods.
/// Implemented by <see cref="ActionRulesService"/> in-process and by ApiActionRulesService over WayPlot.api.
/// </summary>
public interface IActionRulesService
{
    bool CanEdit { get; }
    string? EditUnavailableReason { get; }
    Task<ServiceResult<ActionRulesSnapshot>> GetAsync();
    Task<ServiceResult<ActionRulesSnapshot>> SaveAsync(ActionRulesRequest request);
}
