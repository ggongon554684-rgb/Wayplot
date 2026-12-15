using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.api.Controllers.Staff.DataCollection;

/// <summary>
/// The Parcel and Owner endpoints. Deliberately thin: bind the request, call IParcelService, return
/// the envelope. Every business refusal comes back as HTTP 200 with the service's own message; role
/// rules stay in ParcelService through TenantAccessPolicy, not here.
/// </summary>
[ApiController]
[Route("api/v1/parcels")]
[Authorize]
public sealed class ParcelsController(IParcelService parcels, IParcelAdminService parcelAdmin) : ControllerBase
{
    private const string ParcelIdMismatch = "The parcel in the address does not match the parcel in the request.";
    private const string OwnerIdMismatch = "The owner in the address does not match the owner in the request.";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ParcelDto>>> ListAsync() =>
        ServiceResultEnvelope<IReadOnlyList<ParcelDto>>.From(await parcels.ListAsync());

    [HttpGet("{id:guid}")]
    public async Task<ServiceResultEnvelope<ParcelDto>> GetAsync(Guid id) =>
        ServiceResultEnvelope<ParcelDto>.From(await parcels.GetAsync(id));

    [HttpGet("filter-options")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ParcelFilterOption>>> ListFilterOptionsAsync() =>
        ServiceResultEnvelope<IReadOnlyList<ParcelFilterOption>>.From(await parcels.ListFilterOptionsAsync());

    [HttpGet("owners")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<OwnerDto>>> ListOwnersAsync() =>
        ServiceResultEnvelope<IReadOnlyList<OwnerDto>>.From(await parcels.ListOwnersAsync());

    [HttpPost("owners")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<OwnerDto>> CreateOwnerAsync(CreateOwnerRequest request) =>
        ServiceResultEnvelope<OwnerDto>.From(await parcels.CreateOwnerAsync(request));

    [HttpPut("owners/{id:guid}")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<OwnerDto>> UpdateOwnerAsync(Guid id, UpdateOwnerRequest request)
    {
        if (id != request.OwnerId)
            return ServiceResultEnvelope<OwnerDto>.Fail(OwnerIdMismatch);
        return ServiceResultEnvelope<OwnerDto>.From(await parcels.UpdateOwnerAsync(request));
    }

    [HttpDelete("owners/{id:guid}")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ArchiveOwnerAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await parcels.ArchiveOwnerAsync(id));

    [HttpGet("agents")]
    [Authorize(Roles = $"{Roles.TenantAdmin},{Roles.BranchManager}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ParcelAgentOption>>> ListActiveAgentsAsync() =>
        ServiceResultEnvelope<IReadOnlyList<ParcelAgentOption>>.From(await parcels.ListActiveAgentsAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<ParcelDto>> CreateAsync(CreateParcelRequest request) =>
        ServiceResultEnvelope<ParcelDto>.From(await parcels.CreateAsync(request));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Agent)]
    public async Task<ServiceResultEnvelope<ParcelDto>> UpdateAsync(Guid id, UpdateParcelRequest request)
    {
        if (id != request.ParcelId)
            return ServiceResultEnvelope<ParcelDto>.Fail(ParcelIdMismatch);
        return ServiceResultEnvelope<ParcelDto>.From(await parcels.UpdateAsync(request));
    }

    [HttpPatch("{id:guid}/price")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<ParcelDto>> ChangePriceAsync(Guid id, ChangeParcelPriceRequest request)
    {
        if (id != request.ParcelId)
            return ServiceResultEnvelope<ParcelDto>.Fail(ParcelIdMismatch);
        return ServiceResultEnvelope<ParcelDto>.From(await parcelAdmin.ChangePriceAsync(request));
    }

    [HttpPost("{id:guid}/reassign")]
    [Authorize(Roles = $"{Roles.TenantAdmin},{Roles.BranchManager}")]
    public async Task<ServiceResultEnvelope<ParcelDto>> ReassignAsync(Guid id, ReassignParcelRequest request)
    {
        if (id != request.ParcelId)
            return ServiceResultEnvelope<ParcelDto>.Fail(ParcelIdMismatch);
        return ServiceResultEnvelope<ParcelDto>.From(await parcels.ReassignAsync(request));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ArchiveAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await parcelAdmin.ArchiveAsync(id));
}
