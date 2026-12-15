using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure.Data;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Repositories.Staff.Campaigns;

namespace WayPlot.infrastructure.Repositories.Staff.Campaigns;

internal sealed class CampaignRepository(TenantDbContext db) : ICampaignRepository
{
    public Task<Campaign?> GetAsync(
        Guid id, TenantDataScope? scope = null, bool includeArchived = false)
    {
        IQueryable<Campaign> query = includeArchived
            ? db.Campaigns.IgnoreQueryFilters()
            : db.Campaigns;
        return ApplyScope(query.Include(campaign => campaign.Parcel)
                    .Include(campaign => campaign.Promotions)
                    .Include(campaign => campaign.FilterParcels)
                    .Include(campaign => campaign.FilterTemperatures)
                    .Include(campaign => campaign.Audience), scope)
            .FirstOrDefaultAsync(campaign => campaign.Id == id);
    }

    public async Task<IReadOnlyList<Campaign>> ListAsync(
        TenantDataScope? scope = null, bool archivedOnly = false)
    {
        // A deleted campaign keeps its row and its Status, so the soft-delete filter does not hide it
        // from the dashboard. The working list leaves those rows out and the deleted list shows them
        // alone; an old archived row (IsDeleted) still appears in the deleted list.
        IQueryable<Campaign> query = archivedOnly
            ? db.Campaigns.Where(campaign => campaign.Status == CampaignStatus.Deleted || campaign.IsDeleted)
            : db.Campaigns.Where(campaign => campaign.Status != CampaignStatus.Deleted);
        return await ApplyScope(query.AsNoTracking()
                    .Include(campaign => campaign.Parcel)
                    .Include(campaign => campaign.Promotions)
                    .Include(campaign => campaign.FilterParcels)
                    .Include(campaign => campaign.FilterTemperatures)
                    .Include(campaign => campaign.Audience),
                scope)
            .OrderByDescending(campaign => campaign.UpdatedAtUtc)
            .Take(500)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Campaign>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
        await ApplyScope(db.Campaigns.AsNoTracking()
                .Include(campaign => campaign.Parcel)
                .Include(campaign => campaign.Promotions)
                .Include(campaign => campaign.FilterParcels)
                .Include(campaign => campaign.FilterTemperatures)
                .Include(campaign => campaign.Audience), scope)
            .Where(campaign => campaign.ParcelId == parcelId
                || campaign.FilterParcels.Any(fp => fp.ParcelId == parcelId))
            .OrderByDescending(campaign => campaign.UpdatedAtUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<Campaign>> ListDeletedAsync(TenantDataScope? scope = null) =>
        await ApplyScope(db.Campaigns
                    .Where(campaign => (campaign.Status == CampaignStatus.Deleted || campaign.IsDeleted)
                        && campaign.DeletionReason != null)
                    .AsNoTracking(),
                scope)
            .OrderByDescending(campaign => campaign.DeletedAtUtc)
            .Take(500)
            .ToListAsync();

    /// <summary>Tracked rows, so a new audience can replace the old one in the same save.</summary>
    public async Task<IReadOnlyList<CampaignAudienceMember>> ListAudienceAsync(Guid campaignId) =>
        await db.CampaignAudienceMembers
            .Include(member => member.Contact)
            .Where(member => member.CampaignId == campaignId)
            .OrderBy(member => member.ContactId)
            .ToListAsync();

    public void AddAudience(CampaignAudienceMember member) => db.CampaignAudienceMembers.Add(member);

    public void RemoveAudience(CampaignAudienceMember member) => db.CampaignAudienceMembers.Remove(member);

    /// <summary>Tracked rows, so a saved campaign can replace its set in the same transaction.</summary>
    public async Task<IReadOnlyList<CampaignPromotion>> ListPromotionsAsync(Guid campaignId) =>
        await db.CampaignPromotions
            .Where(promotion => promotion.CampaignId == campaignId)
            .OrderBy(promotion => promotion.Label)
            .ToListAsync();

    public void AddPromotion(CampaignPromotion promotion) => db.CampaignPromotions.Add(promotion);

    public void RemovePromotion(CampaignPromotion promotion) => db.CampaignPromotions.Remove(promotion);

    public async Task<IReadOnlyList<CampaignFilterParcel>> ListFilterParcelsAsync(Guid campaignId) =>
        await db.CampaignFilterParcels
            .Where(item => item.CampaignId == campaignId)
            .OrderBy(item => item.ParcelId)
            .ToListAsync();

    public void AddFilterParcel(CampaignFilterParcel item) => db.CampaignFilterParcels.Add(item);

    public void RemoveFilterParcel(CampaignFilterParcel item) => db.CampaignFilterParcels.Remove(item);

    public async Task<IReadOnlyList<CampaignFilterTemperature>> ListFilterTemperaturesAsync(Guid campaignId) =>
        await db.CampaignFilterTemperatures
            .Where(item => item.CampaignId == campaignId)
            .OrderBy(item => item.Temperature)
            .ToListAsync();

    public void AddFilterTemperature(CampaignFilterTemperature item) => db.CampaignFilterTemperatures.Add(item);

    public void RemoveFilterTemperature(CampaignFilterTemperature item) => db.CampaignFilterTemperatures.Remove(item);

    public void Add(Campaign campaign) => db.Campaigns.Add(campaign);

    /// <summary>An Agent sees only campaigns they created; a Branch Manager only their branch's.</summary>
    private IQueryable<Campaign> ApplyScope(IQueryable<Campaign> query, TenantDataScope? scope) =>
        scope?.Kind switch
        {
            TenantDataScopeKind.Agent when scope.Value.StaffId is { } staffId =>
                query.Where(campaign => campaign.CreatedByStaffId == staffId),
            TenantDataScopeKind.Branch when scope.Value.BranchId is { } branchId =>
                query.Where(campaign => campaign.BranchId == branchId
                    || db.Staffs.Any(staff => staff.Id == campaign.CreatedByStaffId && staff.BranchId == branchId)),
            _ => query
        };
}

/// <summary>
/// The message log. Reads follow the same scope as the campaign they belong to; the writes are always
/// rows the services built after checking consent themselves.
/// </summary>
internal sealed class MessageLogRepository(TenantDbContext db) : IMessageLogRepository
{
    public async Task<IReadOnlyList<MessageLog>> ListByCampaignAsync(
        Guid campaignId, TenantDataScope? scope = null) =>
        await ApplyScope(db.MessageLogs.AsNoTracking()
                .Include(log => log.Contact)
                .Include(log => log.Campaign), scope)
            .Where(log => log.CampaignId == campaignId)
            .OrderBy(log => log.QueuedAtUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<MessageLog>> ListByContactAsync(
        Guid contactId, TenantDataScope? scope = null) =>
        await ApplyScope(db.MessageLogs.AsNoTracking()
                .Include(log => log.Campaign), scope)
            .Where(log => log.ContactId == contactId)
            .OrderByDescending(log => log.QueuedAtUtc)
            .Take(50)
            .ToListAsync();

    public Task<bool> ExistsAsync(Guid campaignId, Guid contactId) =>
        db.MessageLogs.AnyAsync(log => log.CampaignId == campaignId && log.ContactId == contactId);

    public void Add(MessageLog log) => db.MessageLogs.Add(log);

    private IQueryable<MessageLog> ApplyScope(IQueryable<MessageLog> query, TenantDataScope? scope) =>
        scope?.Kind switch
        {
            TenantDataScopeKind.Agent when scope.Value.StaffId is { } staffId => query.Where(log =>
                (log.CampaignId != null && db.Campaigns.Any(campaign =>
                    campaign.Id == log.CampaignId && campaign.CreatedByStaffId == staffId))
                || db.Leads.Any(lead => lead.ContactId == log.ContactId && lead.AssignedStaffId == staffId)),
            TenantDataScopeKind.Branch when scope.Value.BranchId is { } branchId => query.Where(log =>
                (log.CampaignId != null && db.Campaigns.Any(campaign =>
                    campaign.Id == log.CampaignId && campaign.BranchId == branchId))
                || db.Leads.Any(lead => lead.ContactId == log.ContactId && lead.BranchId == branchId)),
            _ => query
        };
}
