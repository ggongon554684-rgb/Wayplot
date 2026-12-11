using WayPlot.domain.Common;
using WayPlot.infrastructure.Data.Seed;
using Xunit;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.Tests.Common;

public class Db1InvariantTests
{
    [Fact]
    public void Deterministic_ids_are_stable_and_unique()
    {
        var first = Db1SeedSpec.Id("A", "Parcel", 1);
        var second = Db1SeedSpec.Id("A", "Parcel", 1);

        Assert.Equal(first, second);
        Assert.NotEqual(first, Db1SeedSpec.Id("A", "Parcel", 2));
        Assert.NotEqual(first, Db1SeedSpec.Id("B", "Parcel", 1));
        Assert.NotEqual(Guid.Empty, first);
    }

    [Fact]
    public void Spec_names_exactly_the_allowed_databases_and_demo_logins()
    {
        Assert.Equal(
            ["WayPlot_Master", "WayPlot_TenantA", "WayPlot_TenantB", "WayPlot_TenantC"],
            Db1SeedSpec.DatabaseNames);

        var logins = new List<string> { "superadmin" };
        foreach (var tenant in Db1SeedSpec.Tenants)
        {
            logins.AddRange(tenant.AdminUsernames);
            logins.AddRange(tenant.AgentUsernames);
        }
        logins.Add("mgr.mandaluyong.c");

        Assert.Equal(
            ["admin.a", "admin.b", "admin.c", "ana.a", "ana.b", "ana.c", "ben.a", "ben.b", "ben.c",
                "mgr.mandaluyong.c", "superadmin"],
            logins.OrderBy(u => u, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Every_expected_dataset_satisfies_the_db1_invariants()
    {
        foreach (var tenant in Db1SeedSpec.Tenants)
        {
            var failures = Db1SeedInvariants.Check(Db1SeedSpec.ExpectedDataset(tenant));
            Assert.True(failures.Count == 0, string.Join(" | ", failures));
        }
    }

    [Fact]
    public void Invariants_detect_a_missing_stage_and_a_missing_deal_status()
    {
        var spec = Db1SeedSpec.Tenants[0];
        var data = Db1SeedSpec.ExpectedDataset(spec) with
        {
            Leads = dataWithoutStage(spec),
            Deals = []
        };

        var failures = Db1SeedInvariants.Check(data);

        Assert.Contains(failures, f => f.Contains("no lead in active stage Closed", StringComparison.Ordinal));
        Assert.Contains(failures, f => f.Contains("no deal in status Current", StringComparison.Ordinal));
    }

    [Fact]
    public void Expected_leads_cover_each_active_stage_five_times()
    {
        foreach (var tenant in Db1SeedSpec.Tenants)
        {
            var data = Db1SeedSpec.ExpectedDataset(tenant);
            foreach (var stage in Db1SeedSpec.ActiveLeadStages)
                Assert.Equal(5, data.Leads.Count(l => l.Stage == stage));
        }
    }

    private static IReadOnlyList<Db1LeadSnapshot> dataWithoutStage(Db1TenantSeedSpec spec) =>
        Db1SeedSpec.ExpectedDataset(spec).Leads
            .Where(l => l.Stage != LeadStage.Closed)
            .ToList();
}
