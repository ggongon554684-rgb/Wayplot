using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Campaigns;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Campaigns;
using WayPlot.domain.Contracts.Common;

namespace WayPlot.api.Controllers.Shared.Campaigns;

/// <summary>
/// Tier B promo campaign lifecycle and message-log endpoints. Deliberately thin: bind the request,
/// call ICampaignService, return the envelope. Role gating refuses wrong JWT roles; tier, consent,
/// ownership, approval, expiry, and version checks stay in CampaignService.
/// </summary>
[ApiController]
[Route("api/v1/campaigns")]
[Authorize(Roles = TenantRoles)]
public sealed class CampaignsController(ICampaignService campaigns) : ControllerBase
{
    private const string TenantRoles = $"{Roles.TenantAdmin},{Roles.BranchManager},{Roles.Agent}";
    private const string MutatorRoles = $"{Roles.TenantAdmin},{Roles.Agent}";

    [HttpGet]
    public async Task<ServiceResultEnvelope<IReadOnlyList<CampaignListItem>>> LoadAsync(
        [FromQuery] bool archivedOnly = false) =>
        ServiceResultEnvelope<IReadOnlyList<CampaignListItem>>.From(await campaigns.LoadAsync(archivedOnly));

    [HttpGet("{id:guid}")]
    public async Task<ServiceResultEnvelope<CampaignDetail>> GetAsync(Guid id) =>
        ServiceResultEnvelope<CampaignDetail>.From(await campaigns.GetAsync(id));

    [HttpPost("create")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<CampaignDetail>> CreateDraftAsync(
        [FromBody] CampaignCreateRequest request) =>
        ServiceResultEnvelope<CampaignDetail>.From(await campaigns.CreateDraftAsync(request));

    /// <summary>The one save path for the editor: campaign, promotions and audience together.</summary>
    [HttpPost("save")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<CampaignDetail>> SaveCampaignAsync(
        [FromBody] CampaignDraft draft) =>
        ServiceResultEnvelope<CampaignDetail>.From(await campaigns.SaveCampaignAsync(draft));

    /// <summary>The audience step on a saved draft: the confirmed filter, stored with today's consent.</summary>
    [HttpPost("{id:guid}/audience")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<CampaignDetail>> SaveAudienceAsync(
        Guid id, [FromBody] CampaignAudienceSaveRequest request) =>
        ServiceResultEnvelope<CampaignDetail>.From(await campaigns.SaveAudienceAsync(id, request));

    [HttpGet("{id:guid}/result")]
    public async Task<ServiceResultEnvelope<CampaignResult>> GetResultAsync(Guid id) =>
        ServiceResultEnvelope<CampaignResult>.From(await campaigns.GetResultAsync(id));

    [HttpGet("{id:guid}/deletion-basis")]
    public async Task<ServiceResultEnvelope<CampaignDeletionBasis>> GetDeletionBasisAsync(Guid id) =>
        ServiceResultEnvelope<CampaignDeletionBasis>.From(await campaigns.GetDeletionBasisAsync(id));

    [HttpPost("{id:guid}/delete")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> DeleteAsync(
        Guid id, [FromBody] CampaignDeleteRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.DeleteAsync(id, request));

    [HttpGet("deletion-reasons")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<CampaignDeletionSummary>>> LoadDeletionReasonsAsync() =>
        ServiceResultEnvelope<IReadOnlyList<CampaignDeletionSummary>>.From(
            await campaigns.LoadDeletionReasonsAsync());

    [HttpPost("preview-audience")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<CampaignAudiencePreview>> PreviewAudienceAsync(
        [FromBody] CampaignDraft draft) =>
        ServiceResultEnvelope<CampaignAudiencePreview>.From(await campaigns.PreviewAudienceAsync(draft));

    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> SubmitAsync(
        Guid id, [FromBody] CampaignVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.SubmitAsync(id, request.Version));

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> ApproveAsync(
        Guid id, [FromBody] CampaignVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.ApproveAsync(id, request.Version));

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = Roles.TenantAdmin)]
    public async Task<ServiceResultEnvelope<bool>> RejectAsync(
        Guid id, [FromBody] RejectCampaignRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.RejectAsync(id, request.Version, request.Note));

    [HttpPost("{id:guid}/export")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<CampaignExport>> ExportAsync(Guid id) =>
        ServiceResultEnvelope<CampaignExport>.From(await campaigns.ExportAsync(id));

    [HttpPost("{id:guid}/mark-sent")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> MarkSentAsync(
        Guid id, [FromBody] CampaignVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.MarkSentAsync(id, request.Version));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> CancelAsync(
        Guid id, [FromBody] CampaignVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.CancelAsync(id, request.Version));

    [HttpPost("{id:guid}/archive")]
    [Authorize(Roles = MutatorRoles)]
    public async Task<ServiceResultEnvelope<bool>> ArchiveAsync(
        Guid id, [FromBody] CampaignVersionRequest request) =>
        ServiceResultEnvelope<bool>.From(await campaigns.ArchiveAsync(id, request.Version));

    [HttpGet("{id:guid}/messages")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<CampaignMessage>>> LoadMessagesAsync(Guid id) =>
        ServiceResultEnvelope<IReadOnlyList<CampaignMessage>>.From(await campaigns.LoadMessagesAsync(id));

    [HttpGet("contacts/{contactId:guid}/messages")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ContactMessage>>> LoadContactMessagesAsync(
        Guid contactId) =>
        ServiceResultEnvelope<IReadOnlyList<ContactMessage>>.From(
            await campaigns.LoadContactMessagesAsync(contactId));

    [HttpGet("parcels/{parcelId:guid}")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<ParcelCampaign>>> LoadParcelCampaignsAsync(
        Guid parcelId) =>
        ServiceResultEnvelope<IReadOnlyList<ParcelCampaign>>.From(
            await campaigns.LoadParcelCampaignsAsync(parcelId));
}
