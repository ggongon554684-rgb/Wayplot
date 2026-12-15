using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.Api.DataCollection;

/// <summary>
/// IParcelPhotoService over WayPlot.api. Sends processed JPEG and thumbnail payloads as JSON
/// base64 through <see cref="ApiCall"/> and returns the same ServiceResult as the in-process service.
/// </summary>
public sealed class ApiParcelPhotoService(HttpClient http, AuthClient auth) : IParcelPhotoService
{
    private const string BaseRoute = "api/v1/parcel-photos";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<IReadOnlyList<ParcelPhotoThumbnailDto>>> ListPhotosAsync(
        Guid parcelId, CancellationToken cancellationToken = default) =>
        call.SendAsync<IReadOnlyList<ParcelPhotoThumbnailDto>>(HttpMethod.Get, $"{BaseRoute}/parcels/{parcelId}");

    public Task<ServiceResult<ParcelPhotoThumbnailDto>> AddPhotoAsync(
        Guid parcelId,
        string fileName,
        byte[] processedBytes,
        byte[] thumbnailBytes,
        CancellationToken cancellationToken = default) =>
        call.SendAsync<ParcelPhotoThumbnailDto>(
            HttpMethod.Post,
            $"{BaseRoute}/parcels/{parcelId}",
            new AddParcelPhotoRequest(fileName, processedBytes, thumbnailBytes));

    public Task<ServiceResult<bool>> RemovePhotoAsync(
        Guid parcelId, Guid photoId, CancellationToken cancellationToken = default) =>
        call.SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/parcels/{parcelId}/{photoId}");

    public Task<ServiceResult<ParcelPhotoImageDto>> GetPhotoImageAsync(
        Guid photoId, CancellationToken cancellationToken = default) =>
        call.SendAsync<ParcelPhotoImageDto>(HttpMethod.Get, $"{BaseRoute}/{photoId}/image");
}
