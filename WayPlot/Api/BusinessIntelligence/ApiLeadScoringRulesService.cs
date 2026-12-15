using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.Api.Auth;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Api.BusinessIntelligence;

/// <summary>ILeadScoringRulesService over WayPlot.api through <see cref="ApiCall"/>.</summary>
public sealed class ApiLeadScoringRulesService(
    HttpClient http,
    AuthClient auth,
    ICurrentUser user,
    ITenantFeatures features) : ILeadScoringRulesService
{
    private const string Route = "api/v1/pipeline/config/scoring-rules";

    private readonly ApiCall call = new(http, auth);

    public bool CanEdit => features.BusinessIntelligence && user.Role == Roles.TenantAdmin;

    public string? EditUnavailableReason =>
        !features.BusinessIntelligence ? LeadScoringRulesService.NotInPlanMessage
        : user.Role != Roles.TenantAdmin ? LeadScoringRulesService.NotTenantAdminMessage
        : null;

    public Task<ServiceResult<LeadScoringRulesSnapshot>> GetAsync() =>
        call.SendAsync<LeadScoringRulesSnapshot>(HttpMethod.Get, Route);

    public Task<ServiceResult<LeadScoringRulesSnapshot>> SaveAsync(LeadScoringRulesRequest request) =>
        call.SendAsync<LeadScoringRulesSnapshot>(HttpMethod.Put, Route, request);
}
