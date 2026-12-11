using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.api.Controllers.Shared.DataCollection;

/// <summary>
/// Parcel photo endpoints. Deliberately thin: bind the request, call IParcelPhotoService, return
/// the envelope. Role gating refuses wrong JWT roles; JPEG signature, size, count, and parcel edit
/// permissions stay in ParcelPhotoService through TenantAccessPolicy.
/// </summary>
[ApiController]
[Route("api/v1/parcel-photos")]
[Authorize(Roles = TenantRoles)]
public sealed class ParcelPhotosController(IParcelPhotoService photos) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";

    [HttpGet("parcels/{parcelId:guid}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ParcelPhotoThumbnailDto>>> ListPhotosAsync(
        Guid parcelId, CancellationToken cancellationToken) =>
        ServiceResultEnvelope<IReadOnlyList<ParcelPhotoThumbnailDto>>.From(
            await photos.ListPhotosAsync(parcelId, cancellationToken));

    [HttpPost("parcels/{parcelId:guid}")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<ParcelPhotoThumbnailDto>> AddPhotoAsync(
        Guid parcelId, [FromBody] AddParcelPhotoRequest request, CancellationToken cancellationToken) =>
        ServiceResultEnvelope<ParcelPhotoThumbnailDto>.From(
            await photos.AddPhotoAsync(
                parcelId, request.FileName, request.ProcessedBytes, request.ThumbnailBytes, cancellationToken));

    [HttpDelete("parcels/{parcelId:guid}/{photoId:guid}")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> RemovePhotoAsync(
        Guid parcelId, Guid photoId, CancellationToken cancellationToken) =>
        ServiceResultEnvelope<bool>.From(await photos.RemovePhotoAsync(parcelId, photoId, cancellationToken));

    [HttpGet("{photoId:guid}/image")]
    public async Task<ServiceResultEnvelope<ParcelPhotoImageDto>> GetPhotoImageAsync(
        Guid photoId, CancellationToken cancellationToken) =>
        ServiceResultEnvelope<ParcelPhotoImageDto>.From(
            await photos.GetPhotoImageAsync(photoId, cancellationToken));
}
