using WayPlot.domain.Common;

namespace WayPlot.domain.Services.Staff.Actions;

/// <summary>
/// Contract for the Tier B reminder inbox.
/// Implemented by <see cref="ActionInboxService"/> in-process and by ApiActionInboxService over WayPlot.api.
/// </summary>
public interface IActionInboxService
{
    RuleResult DismissPermission();
    Task<ServiceResult<ActionInbox>> LoadAsync();
    Task<ServiceResult<bool>> DismissAsync(string? signature);
    Task<ServiceResult<bool>> RestoreAsync(string signature);
}
