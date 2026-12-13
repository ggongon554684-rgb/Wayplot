using WayPlot.infrastructure.Data.Seed;
using Xunit;

namespace WayPlot.Tests.Common;

/// <summary>
/// LIVE-FIX L1. Demo seeding runs only for the three seeded demo tenants. A tenant created by
/// registration approval has a Tenant Admin and no Agent, so it never seeds and never reports a
/// seed that stopped; its workspace opens empty and usable.
/// </summary>
public sealed class DemoSeedPolicyTests
{
    private const string RegisteredTenantDatabase = "WayPlot_qa_test_realty_4f356c6b";

    [Theory]
    [InlineData("WayPlot_TenantA")]
    [InlineData("WayPlot_TenantB")]
    [InlineData("WayPlot_TenantC")]
    [InlineData("wayplot_tenantb")]
    public void The_three_seeded_demo_tenants_still_seed(string databaseName)
    {
        Assert.True(DemoSeedPolicy.ShouldSeed(databaseName));
        Assert.True(DemoSeedPolicy.IsDemoTenant(databaseName));
    }

    [Theory]
    [InlineData(RegisteredTenantDatabase)]
    [InlineData("WayPlot_TenantB_restore")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void A_tenant_created_by_registration_approval_does_not_seed(string? databaseName)
    {
        Assert.False(DemoSeedPolicy.ShouldSeed(databaseName));
        Assert.False(DemoSeedPolicy.IsDemoTenant(databaseName));
    }

    [Fact]
    public void A_failed_seed_stopped_mark_is_read_as_a_seed_that_never_ran()
    {
        // A failure or a crash leaves InProgress behind. Reading it as "no seed yet" is what lets
        // the next sign-in try again, so the tenant is never locked out of its workspace.
        Assert.Null(DemoSeedPolicy.UsableState(DemoSeedPolicy.InProgress));
        Assert.Equal(DemoSeedPolicy.Complete, DemoSeedPolicy.UsableState(DemoSeedPolicy.Complete));
        Assert.Null(DemoSeedPolicy.UsableState(null));
    }
}
