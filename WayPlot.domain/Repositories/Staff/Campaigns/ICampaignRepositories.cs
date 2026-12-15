using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Staff.Campaigns;
/// <summary>Promo campaigns. Every read takes the caller's scope so a campaign never leaves its owner.</summary>
public interface ICampaignRepository
{
    Task<Campaign?> GetAsync(Guid id, TenantDataScope? scope = null, bool includeArchived = false);
    Task<IReadOnlyList<Campaign>> ListAsync(TenantDataScope? scope = null, bool archivedOnly = false);
    Task<IReadOnlyList<Campaign>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null);

    /// <summary>
    /// Deleted campaigns with the reason a person gave. The working lists hide these rows, so the
    /// dashboard reads them through this one method.
    /// </summary>
    Task<IReadOnlyList<Campaign>> ListDeletedAsync(TenantDataScope? scope = null);

    /// <summary>The audience rows stored for one campaign, newest consent snapshot first.</summary>
    Task<IReadOnlyList<CampaignAudienceMember>> ListAudienceAsync(Guid campaignId);
    void AddAudience(CampaignAudienceMember member);
    void RemoveAudience(CampaignAudienceMember member);

    /// <summary>The promotions a campaign includes, one row per label.</summary>
    Task<IReadOnlyList<CampaignPromotion>> ListPromotionsAsync(Guid campaignId);
    void AddPromotion(CampaignPromotion promotion);
    void RemovePromotion(CampaignPromotion promotion);

    /// <summary>Normalized audience filter parcels (M:N Campaign &lt;-&gt; Parcel).</summary>
    Task<IReadOnlyList<CampaignFilterParcel>> ListFilterParcelsAsync(Guid campaignId);
    void AddFilterParcel(CampaignFilterParcel item);
    void RemoveFilterParcel(CampaignFilterParcel item);

    /// <summary>Normalized audience filter lead temperatures.</summary>
    Task<IReadOnlyList<CampaignFilterTemperature>> ListFilterTemperaturesAsync(Guid campaignId);
    void AddFilterTemperature(CampaignFilterTemperature item);
    void RemoveFilterTemperature(CampaignFilterTemperature item);

    void Add(Campaign campaign);
}

/// <summary>The message log: what the app prepared and what a person says happened.</summary>
public interface IMessageLogRepository
{
    Task<IReadOnlyList<MessageLog>> ListByCampaignAsync(Guid campaignId, TenantDataScope? scope = null);
    Task<IReadOnlyList<MessageLog>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null);
    Task<bool> ExistsAsync(Guid campaignId, Guid contactId);
    void Add(MessageLog log);
}
