using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Actions;

namespace WayPlot.Api.Actions;

/// <summary>
/// IActionInboxService over WayPlot.api. Keeps the local dismiss-permission check in sync with
/// <see cref="TenantAccessPolicy"/> for UI muting while the API enforces the same rule on every call.
/// </summary>
public sealed class ApiActionInboxService(
    HttpClient http,
    AuthClient auth,
    TenantAccessPolicy access) : IActionInboxService
{
    private const string BaseRoute = "api/v1/actions/inbox";

    private readonly ApiCall call = new(http, auth);

    public RuleResult DismissPermission() => access.RequireDataMutation("dismiss a reminder");

    public Task<ServiceResult<ActionInbox>> LoadAsync() =>
        call.SendAsync<ActionInbox>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<bool>> DismissAsync(string? signature) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/dismiss", new ActionSignatureRequest(signature));

    public Task<ServiceResult<bool>> RestoreAsync(string signature) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/restore", new ActionSignatureRequest(signature));
}
