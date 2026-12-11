using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.DealsPayments;

namespace WayPlot.api.Controllers.Shared.DealsPayments;

/// <summary>
/// Deal and parcel document attachment endpoints. Deliberately thin: bind the request, call
/// IDocumentService, return the envelope. Role gating refuses wrong JWT roles; file signature, size,
/// count, and deal/parcel scope checks stay in DocumentService through TenantAccessPolicy.
/// </summary>
[ApiController]
[Route("api/v1/documents")]
[Authorize(Roles = TenantRoles)]
public sealed class DocumentsController(IDocumentService documents) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";
    private const string DealIdMismatch = "The deal in the address does not match the deal in the request.";
    private const string ParcelIdMismatch = "The parcel in the address does not match the parcel in the request.";

    [HttpGet("deals/{dealId:guid}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<DocumentListItem>>> ListForDealAsync(Guid dealId) =>
        ServiceResultEnvelope<IReadOnlyList<DocumentListItem>>.From(await documents.ListForDealAsync(dealId));

    [HttpGet("parcels/{parcelId:guid}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<DocumentListItem>>> ListForParcelAsync(Guid parcelId) =>
        ServiceResultEnvelope<IReadOnlyList<DocumentListItem>>.From(await documents.ListForParcelAsync(parcelId));

    [HttpPost("deals/{dealId:guid}")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<DocumentListItem>> AddForDealAsync(
        Guid dealId, [FromBody] AddDealDocumentRequest request)
    {
        if (dealId != request.DealId)
            return ServiceResultEnvelope<DocumentListItem>.Fail(DealIdMismatch);
        return ServiceResultEnvelope<DocumentListItem>.From(await documents.AddForDealAsync(request));
    }

    [HttpPost("parcels/{parcelId:guid}")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<DocumentListItem>> AddForParcelAsync(
        Guid parcelId, [FromBody] AddParcelDocumentRequest request)
    {
        if (parcelId != request.ParcelId)
            return ServiceResultEnvelope<DocumentListItem>.Fail(ParcelIdMismatch);
        return ServiceResultEnvelope<DocumentListItem>.From(await documents.AddForParcelAsync(request));
    }

    [HttpGet("{id:guid}/content")]
    public async Task<ServiceResultEnvelope<DocumentContent>> OpenAsync(Guid id) =>
        ServiceResultEnvelope<DocumentContent>.From(await documents.OpenAsync(id));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> RemoveAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await documents.RemoveAsync(id));
}
