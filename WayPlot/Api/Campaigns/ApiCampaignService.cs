using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.Api.Auth;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.Api.Campaigns;

/// <summary>
/// ICampaignService over WayPlot.api. Sends the same draft/version payloads the in-process service
/// takes and returns the same ServiceResult through <see cref="ApiCall"/>.
/// </summary>
public sealed class ApiCampaignService(
    HttpClient http,
    AuthClient auth,
    TenantAccessPolicy access,
    ITenantFeatures features) : ICampaignService
{
    private const string BaseRoute = "api/v1/campaigns";

    private readonly ApiCall call = new(http, auth);

    // Drafting a campaign is Agent work; the Tenant Admin reviews it. Keep this in step with
    // CampaignService.CanWrite, which the in-process graph uses.
    public bool CanWrite => features.Actions && access.CanOperationalWork;

    public bool CanReview => features.Actions && access.IsTenantAdmin;

    public string? WriteUnavailableReason =>
        !features.Actions ? CampaignService.NotInPlanMessage
        : access.OperationalUnavailableReason;

    public string? ReviewUnavailableReason =>
        !features.Actions ? CampaignService.NotInPlanMessage
        : access.IsTenantAdmin ? null
        : "Only a Tenant Admin can approve or reject a campaign.";

    public Task<ServiceResult<IReadOnlyList<CampaignListItem>>> LoadAsync(bool deletedOnly = false) =>
        call.SendAsync<IReadOnlyList<CampaignListItem>>(
            HttpMethod.Get,
            deletedOnly ? $"{BaseRoute}?archivedOnly=true" : BaseRoute);

    public Task<ServiceResult<CampaignDetail>> GetAsync(Guid id) =>
        call.SendAsync<CampaignDetail>(HttpMethod.Get, $"{BaseRoute}/{id}");

    public Task<ServiceResult<CampaignDetail>> CreateDraftAsync(CampaignCreateRequest request) =>
        call.SendAsync<CampaignDetail>(HttpMethod.Post, $"{BaseRoute}/create", request);

    public Task<ServiceResult<CampaignDetail>> SaveCampaignAsync(CampaignDraft draft) =>
        call.SendAsync<CampaignDetail>(HttpMethod.Post, $"{BaseRoute}/save", draft);

    public Task<ServiceResult<CampaignDetail>> SaveAudienceAsync(
        Guid id, CampaignAudienceSaveRequest request) =>
        call.SendAsync<CampaignDetail>(HttpMethod.Post, $"{BaseRoute}/{id}/audience", request);

    public Task<ServiceResult<CampaignResult>> GetResultAsync(Guid id) =>
        call.SendAsync<CampaignResult>(HttpMethod.Get, $"{BaseRoute}/{id}/result");

    public Task<ServiceResult<CampaignDeletionBasis>> GetDeletionBasisAsync(Guid id) =>
        call.SendAsync<CampaignDeletionBasis>(HttpMethod.Get, $"{BaseRoute}/{id}/deletion-basis");

    public Task<ServiceResult<bool>> DeleteAsync(Guid id, CampaignDeleteRequest request) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/delete", request);

    public Task<ServiceResult<IReadOnlyList<CampaignDeletionSummary>>> LoadDeletionReasonsAsync() =>
        call.SendAsync<IReadOnlyList<CampaignDeletionSummary>>(
            HttpMethod.Get, $"{BaseRoute}/deletion-reasons");

    public Task<ServiceResult<CampaignAudiencePreview>> PreviewAudienceAsync(CampaignDraft draft) =>
        call.SendAsync<CampaignAudiencePreview>(HttpMethod.Post, $"{BaseRoute}/preview-audience", draft);

    public Task<ServiceResult<bool>> SubmitAsync(Guid id, int version) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/submit", new CampaignVersionRequest(version));

    public Task<ServiceResult<bool>> ApproveAsync(Guid id, int version) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/approve", new CampaignVersionRequest(version));

    public Task<ServiceResult<bool>> RejectAsync(Guid id, int version, string? note) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/reject", new RejectCampaignRequest(version, note));

    public Task<ServiceResult<CampaignExport>> ExportAsync(Guid id) =>
        call.SendAsync<CampaignExport>(HttpMethod.Post, $"{BaseRoute}/{id}/export");

    public Task<ServiceResult<bool>> MarkSentAsync(Guid id, int version) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/mark-sent", new CampaignVersionRequest(version));

    public Task<ServiceResult<bool>> CancelAsync(Guid id, int version) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/cancel", new CampaignVersionRequest(version));

    public Task<ServiceResult<bool>> ArchiveAsync(Guid id, int version) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{BaseRoute}/{id}/archive", new CampaignVersionRequest(version));

    public Task<ServiceResult<IReadOnlyList<CampaignMessage>>> LoadMessagesAsync(Guid campaignId) =>
        call.SendAsync<IReadOnlyList<CampaignMessage>>(HttpMethod.Get, $"{BaseRoute}/{campaignId}/messages");

    public Task<ServiceResult<IReadOnlyList<ContactMessage>>> LoadContactMessagesAsync(Guid contactId) =>
        call.SendAsync<IReadOnlyList<ContactMessage>>(HttpMethod.Get, $"{BaseRoute}/contacts/{contactId}/messages");

    public Task<ServiceResult<IReadOnlyList<ParcelCampaign>>> LoadParcelCampaignsAsync(Guid parcelId) =>
        call.SendAsync<IReadOnlyList<ParcelCampaign>>(HttpMethod.Get, $"{BaseRoute}/parcels/{parcelId}");
}
