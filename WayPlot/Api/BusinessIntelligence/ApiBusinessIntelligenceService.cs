using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.Api.Auth;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Api.BusinessIntelligence;

/// <summary>
/// IBusinessIntelligenceService over WayPlot.api. Sends the filter record and returns the same
/// ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiBusinessIntelligenceService(
    HttpClient http,
    AuthClient auth,
    ICurrentUser user) : IBusinessIntelligenceService
{
    private const string BaseRoute = "api/v1/business-intelligence";

    private readonly ApiCall call = new(http, auth);

    public bool IsPersonalScope => user.Role == Roles.Agent;

    public Task<ServiceResult<BiSnapshot>> LoadAsync(BiFilter? filter = null) =>
        call.SendAsync<BiSnapshot>(HttpMethod.Post, $"{BaseRoute}/load", filter ?? BiFilter.Default);
}
