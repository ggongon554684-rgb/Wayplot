using WayPlot.domain.Common;
using WayPlot.domain.Contracts;

namespace WayPlot.domain.Services.Campaigns;

/// <summary>
/// Contract for Tier B promo campaigns and campaign/contact/parcel message logs.
/// Implemented by <see cref="CampaignService"/> in-process and by ApiCampaignService over WayPlot.api.
/// </summary>
public interface ICampaignService
{
    bool CanWrite { get; }
    bool CanReview { get; }
    string? WriteUnavailableReason { get; }
    string? ReviewUnavailableReason { get; }

    Task<ServiceResult<IReadOnlyList<CampaignListItem>>> LoadAsync(bool archivedOnly = false);
    Task<ServiceResult<CampaignDetail>> GetAsync(Guid id);
    /// <summary>Starts a campaign as a draft: a name, a reason and a channel. No audience yet.</summary>
    Task<ServiceResult<CampaignDetail>> CreateDraftAsync(CampaignCreateRequest request);
    /// <summary>
    /// The one save path: writes the campaign, its promotions and its audience in one transaction.
    /// </summary>
    Task<ServiceResult<CampaignDetail>> SaveCampaignAsync(CampaignDraft draft);

    /// <summary>Chooses the audience after the draft and stores the consent snapshot it was chosen on.</summary>
    Task<ServiceResult<CampaignDetail>> SelectAudienceAsync(Guid id, CampaignAudienceSelection selection);

    /// <summary>Deletes a campaign with the reason a person gave. The row stays, so the dashboard can count it.</summary>
    Task<ServiceResult<bool>> DeleteAsync(Guid id, CampaignDeleteRequest request);

    /// <summary>Deleted campaigns counted by reason, for the dashboard.</summary>
    Task<ServiceResult<IReadOnlyList<CampaignDeletionSummary>>> LoadDeletionReasonsAsync();
    Task<ServiceResult<CampaignAudiencePreview>> PreviewAudienceAsync(CampaignDraft draft);
    Task<ServiceResult<bool>> SubmitAsync(Guid id, int version);
    Task<ServiceResult<bool>> ApproveAsync(Guid id, int version);
    Task<ServiceResult<bool>> RejectAsync(Guid id, int version, string? note);
    Task<ServiceResult<CampaignExport>> ExportAsync(Guid id);
    Task<ServiceResult<bool>> MarkSentAsync(Guid id, int version);
    Task<ServiceResult<bool>> CancelAsync(Guid id, int version);
    Task<ServiceResult<bool>> ArchiveAsync(Guid id, int version);
    Task<ServiceResult<IReadOnlyList<CampaignMessage>>> LoadMessagesAsync(Guid campaignId);
    Task<ServiceResult<IReadOnlyList<ContactMessage>>> LoadContactMessagesAsync(Guid contactId);
    Task<ServiceResult<IReadOnlyList<ParcelCampaign>>> LoadParcelCampaignsAsync(Guid parcelId);
}
