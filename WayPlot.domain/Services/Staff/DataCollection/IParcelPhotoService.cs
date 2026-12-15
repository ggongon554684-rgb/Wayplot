using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;

namespace WayPlot.domain.Services.Staff.DataCollection;

/// <summary>
/// Contract for parcel photo thumbnails, full-resolution images, uploads, and removals.
/// Implemented by <see cref="ParcelPhotoService"/> in-process and by ApiParcelPhotoService over WayPlot.api.
/// </summary>
public interface IParcelPhotoService
{
    Task<ServiceResult<IReadOnlyList<ParcelPhotoThumbnailDto>>> ListPhotosAsync(
        Guid parcelId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ParcelPhotoThumbnailDto>> AddPhotoAsync(
        Guid parcelId,
        string fileName,
        byte[] processedBytes,
        byte[] thumbnailBytes,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> RemovePhotoAsync(
        Guid parcelId,
        Guid photoId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ParcelPhotoImageDto>> GetPhotoImageAsync(
        Guid photoId,
        CancellationToken cancellationToken = default);
}
