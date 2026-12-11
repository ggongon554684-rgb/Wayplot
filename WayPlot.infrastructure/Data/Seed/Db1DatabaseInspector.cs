using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.infrastructure.Data.Seed;

/// <summary>Reads a tenant database into the DB1 snapshot used by the invariant checks.</summary>
public static class Db1DatabaseInspector
{
    private static readonly string[] Tables =
    [
        "Staffs", "Branches", "Settings", "ActionDismissals", "Outbox", "Owners", "Parcels",
        "Utilities", "ParcelUtilities", "ParcelPhotos", "ParcelPhotoData",
        "Contacts", "ExternalReferrers", "ContactReferrals", "DuplicateInquiries",
        "Leads", "Interactions", "StageHistories", "Deals", "Payments",
        "Commissions", "CommissionRuleVersions", "CommissionRuleAgentOverrides", "CommissionRuleParcelOverrides",
        "ReferralBonuses", "Documents", "DocumentData", "LandownerPayouts",
        "Campaigns", "CampaignFilterParcels", "CampaignFilterTemperatures",
        "CampaignPromotions", "CampaignAudience", "MessageLogs", "ServiceCases"
    ];

    public static async Task<Db1TenantSnapshot> ReadAsync(
        TenantDbContext db,
        Db1TenantSeedSpec spec,
        CancellationToken ct = default)
    {
        var leads = await db.Leads.AsNoTracking().IgnoreQueryFilters().ToListAsync(ct);
        var deals = await db.Deals.AsNoTracking().IgnoreQueryFilters()
            .Include(d => d.Payments)
            .Include(d => d.Commissions)
            .Include(d => d.Parcel)
            .ToListAsync(ct);
        var staff = await db.Staffs.AsNoTracking().IgnoreQueryFilters().ToListAsync(ct);
        var bonuses = await db.ReferralBonuses.AsNoTracking().IgnoreQueryFilters().ToListAsync(ct);
        var interactions = await db.Interactions.AsNoTracking().IgnoreQueryFilters().CountAsync(ct);
        var counts = await ReadRowCountsAsync(db, ct);

        var dealByLead = deals.ToDictionary(d => d.LeadId);
        var leadSnapshots = leads
            .Select(l => new Db1LeadSnapshot(l.Stage, dealByLead.ContainsKey(l.Id), l.CloseRequested))
            .ToList();

        var payoutCounts = new Dictionary<Guid, int>();
        foreach (var payout in deals.SelectMany(d => d.Commissions).Where(p => p.RecipientStaffId.HasValue))
        {
            var id = payout.RecipientStaffId!.Value;
            payoutCounts[id] = payoutCounts.GetValueOrDefault(id) + 1;
        }

        foreach (var bonus in bonuses.Where(b => b.ReferrerStaffId.HasValue))
        {
            var id = bonus.ReferrerStaffId!.Value;
            payoutCounts[id] = payoutCounts.GetValueOrDefault(id) + 1;
        }

        return new Db1TenantSnapshot(
            spec.DatabaseName,
            spec.Tier,
            leadSnapshots,
            deals.Select(d => new Db1DealSnapshot(
                d.Id,
                d.Status,
                d.ConfirmedAtUtc.HasValue,
                d.IsActive,
                d.Price,
                d.Discount,
                d.ReservationFee,
                d.DownPayment,
                d.InstallmentCount,
                d.Parcel?.Status ?? ParcelStatus.Available,
                d.AgentStaffId,
                d.Payments.Select(p => new Db1PaymentSnapshot(p.Status, p.Amount)).ToList(),
                d.Commissions.Select(p => new Db1CommissionSnapshot(p.Status, p.Amount, p.RecipientStaffId)).ToList()))
                .ToList(),
            staff.Select(p => new Db1StaffSnapshot(p.Id, p.Username, p.Role, payoutCounts.GetValueOrDefault(p.Id)))
                .ToList(),
            bonuses.Count,
            interactions,
            counts);
    }

    public static async Task<IReadOnlyDictionary<string, int>> ReadRowCountsAsync(
        TenantDbContext db,
        CancellationToken ct = default)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in Tables)
        {
            var sql = $"SELECT COUNT(*) AS [Value] FROM [{table}]";
            result[table] = await db.Database.SqlQueryRaw<int>(sql, Array.Empty<object>()).SingleAsync(ct);
        }

        return result;
    }
}
