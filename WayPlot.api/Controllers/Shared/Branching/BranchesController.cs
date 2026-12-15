using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Services.Staff.Admin;

namespace WayPlot.api.Controllers.Shared.Branching;

/// <summary>
/// Tier C Branching endpoints: branch roster/detail for Tenant Admin and Branch Manager,
/// plus create, rename, deactivate, and per-branch commission splits for Tenant Admin only.
/// </summary>
[ApiController]
[Route("api/v1/branches")]
public sealed class BranchesController(IBranchService branches) : ControllerBase
{
    private const string BranchReaders = Roles.TenantAdmin + "," + Roles.BranchManager;

    [HttpGet]
    [Authorize(Roles = BranchReaders)]
    public async Task<ServiceResultEnvelope<IReadOnlyList<BranchSummaryItem>>> ListAsync() =>
        ServiceResultEnvelope<IReadOnlyList<BranchSummaryItem>>.From(await branches.ListAsync());

    [HttpGet("{id:guid}")]
    [Authorize(Roles = BranchReaders)]
    public async Task<ServiceResultEnvelope<BranchDetailDto>> GetDetailAsync(Guid id) =>
        ServiceResultEnvelope<BranchDetailDto>.From(await branches.GetDetailAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<BranchSummaryItem>> CreateAsync(
        [FromBody] CreateBranchRequest request) =>
        ServiceResultEnvelope<BranchSummaryItem>.From(await branches.CreateAsync(request));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<BranchSummaryItem>> RenameAsync(
        Guid id, [FromBody] RenameBranchRequest request) =>
        ServiceResultEnvelope<BranchSummaryItem>.From(await branches.RenameAsync(id, request));

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> DeactivateAsync(
        Guid id, [FromBody] DeactivateBranchRequest request) =>
        ServiceResultEnvelope<bool>.From(await branches.DeactivateAsync(id, request));

    [HttpPut("{id:guid}/split")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<BranchSummaryItem>> SaveSplitAsync(
        Guid id, [FromBody] SaveBranchSplitRequest request) =>
        ServiceResultEnvelope<BranchSummaryItem>.From(await branches.SaveSplitAsync(id, request));

    [HttpPost("{id:guid}/transfer-parcel")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> TransferParcelBranchAsync(
        Guid id, [FromBody] TransferParcelBranchRequest request) =>
        ServiceResultEnvelope<bool>.From(await branches.TransferParcelBranchAsync(id, request));
}
