using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.Admin;

namespace WayPlot.api.Controllers.Shared.CompanyProfile;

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
