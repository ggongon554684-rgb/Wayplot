using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.api.Controllers.Shared.BusinessIntelligence;

/// <summary>
/// Tier B Business Intelligence and Agent My Performance endpoint. Deliberately thin: bind the
/// filter, call IBusinessIntelligenceService, return the envelope. Role gating refuses SuperAdmin;
/// personal Agent scope enforcement, branch scoping, and case redaction stay in the domain service.
/// </summary>
[ApiController]
[Route("api/v1/business-intelligence")]
[Authorize(Roles = TenantRoles)]
public sealed class BusinessIntelligenceController(IBusinessIntelligenceService bi) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";

    [HttpPost("load")]
    public async Task<ServiceResultEnvelope<BiSnapshot>> LoadAsync([FromBody] BiFilter? filter = null) =>
        ServiceResultEnvelope<BiSnapshot>.From(await bi.LoadAsync(filter));
}
