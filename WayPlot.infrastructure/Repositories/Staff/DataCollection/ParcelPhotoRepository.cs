using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DataCollection;
internal sealed class ParcelPhotoRepository(TenantDbContext db) : IParcelPhotoRepository
{
    public Task<int> CountByParcelAsync(Guid parcelId, CancellationToken cancellationToken = default) =>
        db.ParcelPhotos.CountAsync(photo => photo.ParcelId == parcelId, cancellationToken);

    public async Task<IReadOnlyList<ParcelPhotoThumbnailDto>> ListByParcelAsync(
        Guid parcelId,
        CancellationToken cancellationToken = default) =>
        await (from photo in db.ParcelPhotos.AsNoTracking()
               join data in db.ParcelPhotoData.AsNoTracking() on photo.Id equals data.ParcelPhotoId
               where photo.ParcelId == parcelId
               orderby photo.CreatedAtUtc, photo.Id
               select new ParcelPhotoThumbnailDto(photo.Id, photo.FileName, data.SizeBytes, data.ThumbnailBytes))
            .ToListAsync(cancellationToken);

    public Task<ParcelPhoto?> GetAsync(Guid photoId, CancellationToken cancellationToken = default) =>
        db.ParcelPhotos.FirstOrDefaultAsync(photo => photo.Id == photoId, cancellationToken);

    public Task<ParcelPhotoImageDto?> GetImageAsync(Guid photoId, CancellationToken cancellationToken = default) =>
        (from photo in db.ParcelPhotos.AsNoTracking()
         join data in db.ParcelPhotoData.AsNoTracking() on photo.Id equals data.ParcelPhotoId
         where photo.Id == photoId
         select new ParcelPhotoImageDto(photo.FileName, data.ContentType, data.ImageBytes))
        .FirstOrDefaultAsync(cancellationToken);

    public void Add(ParcelPhoto photo) => db.ParcelPhotos.Add(photo);

    public void AddData(ParcelPhotoData data) => db.ParcelPhotoData.Add(data);

    public void Remove(ParcelPhoto photo) => db.ParcelPhotos.Remove(photo);

    public Task<int> DeleteDataAsync(Guid photoId, CancellationToken cancellationToken = default) =>
        db.ParcelPhotoData.Where(data => data.ParcelPhotoId == photoId).ExecuteDeleteAsync(cancellationToken);
}
