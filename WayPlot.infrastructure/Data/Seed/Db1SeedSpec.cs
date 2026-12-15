using System.Security.Cryptography;
using System.Text;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.infrastructure.Data.Seed;

/// <summary>Fixed contract for the DB1 development reset: database names, demo logins and expected datasets.</summary>
public static class Db1SeedSpec
{
    public const string LocalDbServer = @"(localdb)\MSSQLLocalDB";

    public static readonly DateTime SeedDateUtc = new(2026, 11, 24, 9, 0, 0, DateTimeKind.Utc);

    public static readonly string[] DatabaseNames =
    [
        "WayPlot_Master",
        "WayPlot_TenantA",
        "WayPlot_TenantB",
        "WayPlot_TenantC"
    ];

    public static readonly LeadStage[] ActiveLeadStages =
    [
        LeadStage.New,
        LeadStage.Contacted,
        LeadStage.Viewing,
        LeadStage.Negotiation,
        LeadStage.Closed,
        LeadStage.Lost
    ];

    public static readonly IReadOnlyList<Db1TenantSeedSpec> Tenants =
    [
        new("A", "Santos Land Brokers", "WayPlot_TenantA", Tier.A,
            ["admin.a"], ["ana.a", "ben.a"], Array.Empty<string>()),
        new("B", "Reyes Realty", "WayPlot_TenantB", Tier.B,
            ["admin.b"], ["ana.b", "ben.b"], Array.Empty<string>()),
        new("C", "Bayside Developers", "WayPlot_TenantC", Tier.C,
            ["admin.c"], ["ana.c", "ben.c"], ["Mandaluyong", "Antipolo"])
    ];

    /// <summary>Deterministic GUID for seeded rows. Stable across resets so tests and demos can refer to ids.</summary>
    public static Guid Id(string tenantKey, string kind, int index)
    {
        var input = $"wayplot-db1/{tenantKey}/{kind}/{index:D3}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        var bytes = hash.AsSpan(0, 16).ToArray();
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes);
    }

    public static Db1TenantSeedSpec ForDatabase(string databaseName) =>
        Tenants.First(t => string.Equals(t.DatabaseName, databaseName, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<Db1TenantSnapshot> ExpectedDatasets() => Tenants.Select(ExpectedDataset).ToList();

    public static Db1TenantSnapshot ExpectedDataset(Db1TenantSeedSpec spec)
    {
        var admin = new Db1StaffSnapshot(Id(spec.Key, "Staff", 0), spec.AdminUsernames[0], "TenantAdmin", 0);
        var agentOne = new Db1StaffSnapshot(Id(spec.Key, "Staff", 1), spec.AgentUsernames[0], "Agent", 8);
        var agentTwo = new Db1StaffSnapshot(Id(spec.Key, "Staff", 2), spec.AgentUsernames[1], "Agent", 0);

        var staff = new List<Db1StaffSnapshot> { admin, agentOne, agentTwo };
        if (spec.Tier == Tier.C)
            staff.Add(new Db1StaffSnapshot(Id(spec.Key, "Staff", 3), "mgr.mandaluyong.c", "BranchManager", 0));

        var leads = new List<Db1LeadSnapshot>();
        foreach (var stage in ActiveLeadStages)
        {
            for (var i = 0; i < 5; i++)
                leads.Add(new Db1LeadSnapshot(stage, stage == LeadStage.Closed,
                    stage == LeadStage.Negotiation && i == 4));
        }

        var discounts = new[] { 0m, 25000m, 50000m, 0m, 100000m, 75000m };
        var downPayments = new[] { 100000m, 150000m, 200000m, 250000m, 120000m, 140000m };
        var deals = new List<Db1DealSnapshot>();

        for (var i = 0; i < 6; i++)
        {
            var status = i switch
            {
                0 or 1 => DealStatus.Current,
                2 => DealStatus.Overdue,
                3 => DealStatus.FullyPaid,
                4 => DealStatus.Cancelled,
                _ => DealStatus.Defaulted
            };
            var confirmed = i != 0;
            var price = 2_800_000m + i * 100_000m;

            var payments = new List<Db1PaymentSnapshot>();
            if (confirmed)
            {
                payments.Add(new Db1PaymentSnapshot(PaymentStatus.Confirmed,
                    i == 3 ? price - discounts[i] : downPayments[i]));
            }

            var commissions = new List<Db1CommissionSnapshot>();
            if (confirmed)
            {
                var agentStatus = i switch
                {
                    2 => CommissionStatus.Approved,
                    3 => CommissionStatus.Paid,
                    4 or 5 => CommissionStatus.Cancelled,
                    _ => CommissionStatus.Pending
                };
                var companyStatus = i switch
                {
                    2 or 3 => CommissionStatus.Paid,
                    4 or 5 => CommissionStatus.Cancelled,
                    _ => CommissionStatus.Pending
                };
                commissions.Add(new Db1CommissionSnapshot(agentStatus, 70_000m, agentOne.StaffId));
                commissions.Add(new Db1CommissionSnapshot(companyStatus, 30_000m, null));
            }

            var parcelStatus = !confirmed
                ? ParcelStatus.Reserved
                : status is DealStatus.Cancelled or DealStatus.Defaulted
                    ? ParcelStatus.Available
                    : ParcelStatus.Sold;

            deals.Add(new Db1DealSnapshot(
                Id(spec.Key, "Deal", i + 1),
                status,
                confirmed,
                status is not (DealStatus.Cancelled or DealStatus.Defaulted),
                price,
                discounts[i],
                20_000m,
                downPayments[i],
                6,
                parcelStatus,
                agentOne.StaffId,
                payments,
                commissions));
        }

        return new Db1TenantSnapshot(
            spec.DatabaseName,
            spec.Tier,
            leads,
            deals,
            staff,
            ReferralBonuses: 1,
            Interactions: 12,
            new Dictionary<string, int>
            {
                ["Staffs"] = staff.Count,
                ["Branches"] = spec.Tier == Tier.C ? 2 : 0,
                ["Owners"] = 3,
                ["Parcels"] = 12,
                ["Contacts"] = 30,
                ["Leads"] = leads.Count,
                ["Deals"] = deals.Count,
                ["Payments"] = deals.Sum(d => d.Payments.Count),
                ["Commissions"] = deals.Sum(d => d.Commissions.Count),
                ["ReferralBonuses"] = 1,
                ["Interactions"] = 12
            });
    }
}

public sealed record Db1TenantSeedSpec(
    string Key,
    string CompanyName,
    string DatabaseName,
    Tier Tier,
    IReadOnlyList<string> AdminUsernames,
    IReadOnlyList<string> AgentUsernames,
    IReadOnlyList<string> BranchNames);

public sealed record Db1LeadSnapshot(LeadStage Stage, bool HasDeal, bool CloseRequested);

public sealed record Db1PaymentSnapshot(PaymentStatus Status, decimal Amount);

public sealed record Db1CommissionSnapshot(CommissionStatus Status, decimal Amount, Guid? RecipientStaffId);

public sealed record Db1DealSnapshot(
    Guid Id,
    DealStatus Status,
    bool IsConfirmed,
    bool IsActive,
    decimal Price,
    decimal Discount,
    decimal ReservationFee,
    decimal DownPayment,
    int InstallmentCount,
    ParcelStatus ParcelStatus,
    Guid AgentStaffId,
    IReadOnlyList<Db1PaymentSnapshot> Payments,
    IReadOnlyList<Db1CommissionSnapshot> Commissions);

public sealed record Db1StaffSnapshot(Guid StaffId, string Username, string Role, int PayoutCount);

public sealed record Db1TenantSnapshot(
    string DatabaseName,
    Tier Tier,
    IReadOnlyList<Db1LeadSnapshot> Leads,
    IReadOnlyList<Db1DealSnapshot> Deals,
    IReadOnlyList<Db1StaffSnapshot> Staff,
    int ReferralBonuses,
    int Interactions,
    IReadOnlyDictionary<string, int> RowCounts);
