using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.SuperAdmin.Platform;

namespace WayPlot.api.Controllers.Public.Registration;

/// <summary>
/// The only anonymous endpoints in the API: a business asks for a workspace, and reads the plans
/// it can choose. Nothing here touches a tenant database.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/registrations")]
public sealed class RegistrationsController(IPlatformAdminService platform) : ControllerBase
{
    public const string RateLimitPolicy = "registration";

    [HttpGet("plans")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<PlanListItem>>> ListPlansAsync() =>
        ServiceResultEnvelope<IReadOnlyList<PlanListItem>>.From(await platform.ListRegistrationPlansAsync());

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<ServiceResultEnvelope<TenantRegistrationSubmitted>> SubmitAsync(
        [FromBody] TenantRegistrationRequest request) =>
        ServiceResultEnvelope<TenantRegistrationSubmitted>.From(await platform.RegisterAsync(request));
}
