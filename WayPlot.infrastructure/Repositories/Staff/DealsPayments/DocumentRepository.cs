using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.infrastructure.Data;

namespace WayPlot.infrastructure.Repositories.Staff.DealsPayments;
internal sealed class DocumentRepository(TenantDbContext db) : IDocumentRepository
{
    public Task<int> CountForDealAsync(Guid dealId) =>
        db.Documents.CountAsync(document => document.DealId == dealId);

    public Task<int> CountForParcelAsync(Guid parcelId) =>
        db.Documents.CountAsync(document => document.ParcelId == parcelId);

    public Task<IReadOnlyList<DocumentListItem>> ListForDealAsync(Guid dealId) =>
        ListAsync(dealId, null);

    public Task<IReadOnlyList<DocumentListItem>> ListForParcelAsync(Guid parcelId) =>
        ListAsync(null, parcelId);

    public Task<Document?> GetAsync(Guid documentId) =>
        db.Documents.FirstOrDefaultAsync(document => document.Id == documentId);

    public Task<DocumentData?> GetDataAsync(Guid documentId) =>
        db.DocumentData.FirstOrDefaultAsync(data => data.DocumentId == documentId);

    public void Add(Document document) => db.Documents.Add(document);

    public void AddData(DocumentData data) => db.DocumentData.Add(data);

    public void Remove(Document document) => db.Documents.Remove(document);

    private async Task<IReadOnlyList<DocumentListItem>> ListAsync(Guid? dealId, Guid? parcelId)
    {
        IQueryable<Document> documents = db.Documents.AsNoTracking();
        if (dealId is { } targetDealId)
            documents = documents.Where(document => document.DealId == targetDealId);
        else if (parcelId is { } targetParcelId)
            documents = documents.Where(document => document.ParcelId == targetParcelId);
        else
            return [];

        var query =
            from document in documents
            join data in db.DocumentData.AsNoTracking()
                on document.Id equals data.DocumentId into documentData
            from data in documentData.DefaultIfEmpty()
            join staff in db.Staffs.AsNoTracking()
                on document.UploadedByStaffId equals (Guid?)staff.Id into uploaders
            from uploader in uploaders.DefaultIfEmpty()
            orderby document.CreatedAtUtc descending, document.Id descending
            select new DocumentListItem(
                document.Id,
                document.Type,
                document.FileName,
                data == null ? 0 : data.SizeBytes,
                uploader == null ? null : uploader.FullName,
                document.CreatedAtUtc);

        var items = await query.ToListAsync();
        return items.Select(item => item with
        {
            UploadedAtLocal = item.UploadedAtLocal.ToLocalTime()
        }).ToArray();
    }
}
