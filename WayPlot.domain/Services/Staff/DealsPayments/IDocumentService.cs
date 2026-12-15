using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Contract for deal and parcel document attachments.
/// Implemented by <see cref="DocumentService"/> in-process and by ApiDocumentService over WayPlot.api.
/// </summary>
public interface IDocumentService
{
    Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForDealAsync(Guid dealId);
    Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForParcelAsync(Guid parcelId);
    Task<ServiceResult<DocumentListItem>> AddForDealAsync(AddDealDocumentRequest request);
    Task<ServiceResult<DocumentListItem>> AddForParcelAsync(AddParcelDocumentRequest request);
    Task<ServiceResult<DocumentContent>> OpenAsync(Guid documentId);
    Task<ServiceResult<bool>> RemoveAsync(Guid documentId);
}
