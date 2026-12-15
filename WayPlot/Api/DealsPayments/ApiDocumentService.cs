using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Api.DealsPayments;

/// <summary>
/// IDocumentService over WayPlot.api. Sends the same request records the in-process service takes
/// and returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiDocumentService(HttpClient http, AuthClient auth) : IDocumentService
{
    private const string BaseRoute = "api/v1/documents";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForDealAsync(Guid dealId) =>
        call.SendAsync<IReadOnlyList<DocumentListItem>>(HttpMethod.Get, $"{BaseRoute}/deals/{dealId}");

    public Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForParcelAsync(Guid parcelId) =>
        call.SendAsync<IReadOnlyList<DocumentListItem>>(HttpMethod.Get, $"{BaseRoute}/parcels/{parcelId}");

    public Task<ServiceResult<DocumentListItem>> AddForDealAsync(AddDealDocumentRequest request) =>
        call.SendAsync<DocumentListItem>(HttpMethod.Post, $"{BaseRoute}/deals/{request.DealId}", request);

    public Task<ServiceResult<DocumentListItem>> AddForParcelAsync(AddParcelDocumentRequest request) =>
        call.SendAsync<DocumentListItem>(HttpMethod.Post, $"{BaseRoute}/parcels/{request.ParcelId}", request);

    public Task<ServiceResult<DocumentContent>> OpenAsync(Guid documentId) =>
        call.SendAsync<DocumentContent>(HttpMethod.Get, $"{BaseRoute}/{documentId}/content");

    public Task<ServiceResult<bool>> RemoveAsync(Guid documentId) =>
        call.SendAsync<bool>(HttpMethod.Delete, $"{BaseRoute}/{documentId}");
}
