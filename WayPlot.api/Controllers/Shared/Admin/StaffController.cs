using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;

namespace WayPlot.api.Controllers.Shared.Admin;

/// <summary>
/// Team, staff, and branch administration endpoints. Deliberately thin: bind the request, call
/// IStaffService, return the envelope. Role gating on the controller refuses wrong JWT roles;
/// last-admin, self-deactivation, open-work, concurrency, and branch-scope rules stay in StaffService.
/// </summary>
[ApiController]
[Route("api/v1/staff")]
[Authorize(Roles = StaffReadRoles)]
public sealed class StaffController(IStaffService staff) : ControllerBase
{
    private const string StaffReadRoles = $"{Roles.TenantAdmin},{Roles.BranchManager}";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<StaffListItem>>> ListStaffAsync() =>
        ServiceResultEnvelope<IReadOnlyList<StaffListItem>>.From(await staff.ListStaffAsync());

    [HttpGet("branches")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<IReadOnlyList<BranchListItem>>> ListBranchesAsync() =>
        ServiceResultEnvelope<IReadOnlyList<BranchListItem>>.From(await staff.ListBranchesAsync());

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> DeactivateAsync(
        Guid id, [FromBody] StaffVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await staff.DeactivateAsync(id, request.ExpectedVersion));

    [HttpPost("{id:guid}/reactivate")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ReactivateAsync(
        Guid id, [FromBody] StaffVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await staff.ReactivateAsync(id, request.ExpectedVersion));

    [HttpPut("{id:guid}/branch")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ChangeBranchAsync(
        Guid id, [FromBody] ChangeStaffBranchRequest request) =>
        ServiceResultEnvelope<bool>.From(
            await staff.ChangeBranchAsync(id, request.BranchId, request.ExpectedVersion));
}
