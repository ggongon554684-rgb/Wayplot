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
    Task<ServiceResult<CampaignDetail>> SaveDraftAsync(CampaignDraft draft);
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
