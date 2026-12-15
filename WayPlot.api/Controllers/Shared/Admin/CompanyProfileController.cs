using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Common;

namespace WayPlot.api.Controllers.Shared.Admin;

/// <summary>
/// Workspace company profile (letterhead) endpoints. Readable by all tenant staff roles and editable
/// only by a Tenant Admin. Validation and version checks stay in CompanyProfileService.
/// </summary>
[ApiController]
[Route("api/v1/company-profile")]
[Authorize(Roles = TenantRoles)]
public sealed class CompanyProfileController(ICompanyProfileService companyProfile) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";

    [HttpGet]
    public async Task<ServiceResultEnvelope<CompanyProfileSnapshot>> GetAsync() =>
        ServiceResultEnvelope<CompanyProfileSnapshot>.From(await companyProfile.GetAsync());

    [HttpPut]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<CompanyProfileSnapshot>> SaveAsync(
        [FromBody] CompanyProfileRequest request) =>
        ServiceResultEnvelope<CompanyProfileSnapshot>.From(await companyProfile.SaveAsync(request));
}
