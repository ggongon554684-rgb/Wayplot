using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.Api.Auth;
using WayPlot.domain.Common.Security;

namespace WayPlot.Api.Actions;

/// <summary>
/// IActionRulesService over WayPlot.api. Keeps the local CanEdit/EditUnavailableReason UI hints in
/// sync with <see cref="ActionRulesService"/> while the API enforces role, tier, and version checks.
/// </summary>
public sealed class ApiActionRulesService(
    HttpClient http,
    AuthClient auth,
    ICurrentUser user,
    ITenantFeatures features) : IActionRulesService
{
    private const string BaseRoute = "api/v1/actions/rules";

    private readonly ApiCall call = new(http, auth);

    public bool CanEdit => features.Actions && user.Role == Roles.TenantAdmin;

    public string? EditUnavailableReason =>
        !features.Actions ? ActionRulesService.NotInPlanMessage
        : user.Role != Roles.TenantAdmin ? ActionRulesService.NotTenantAdminMessage
        : null;

    public Task<ServiceResult<ActionRulesSnapshot>> GetAsync() =>
        call.SendAsync<ActionRulesSnapshot>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<ActionRulesSnapshot>> SaveAsync(ActionRulesRequest request) =>
        call.SendAsync<ActionRulesSnapshot>(HttpMethod.Put, BaseRoute, request);
}
