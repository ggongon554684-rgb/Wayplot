using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shell;
using WayPlot.UI.Access;

namespace WayPlot.Tests.UI;

/// <summary>
/// Adapts the Phase 2.1 BuildTabs() characterization to the single ModuleAccess gate. Only the
/// three approved parity exceptions are allowed: intelligence gone, role-denied modules hidden
/// (S6), and null tier hides every tenant module.
/// </summary>
public sealed class ShellVisibilityCharacterizationTests
{
    private static readonly string[] ModuleOrder =
    [
        "parcel-map", "contacts", "pipeline-summary", "deals", "commissions", "intelligence",
        "my-performance", "actions", "campaigns", "branches", "team", "review", "admin-panel"
    ];

    public static TheoryData<string, Tier?> RoleAndTierCases()
    {
        var data = new TheoryData<string, Tier?>();
        foreach (var role in Roles.All)
        foreach (var tier in new Tier?[] { Tier.A, Tier.B, Tier.C, null })
            data.Add(role, tier);
        return data;
    }

    public static TheoryData<string, string[]> DisabledFeatureCases() =>
        new()
        {
            { "DataCollection", ["parcel-map", "contacts", "team"] },
            { "MainTransaction", ["pipeline-summary"] },
            { "DealsPayments", ["deals", "commissions", "review"] },
            { "BusinessIntelligence", ["intelligence"] },
            { "Actions", ["actions", "campaigns"] },
            { "Branching", ["branches"] }
        };

    [Theory]
    [MemberData(nameof(RoleAndTierCases))]
    public void After_gate_visibility_matches_allowed_parity_exceptions(string role, Tier? tier)
    {
        var items = ShellTestData.Presenter(role, tier, new FakeTenantFeatures()).BuildShellItems();

        Assert.Equal(ModuleOrder, items.Select(item => item.Key));

        var expected = ExpectedStates(role, tier);
        foreach (var item in items)
        {
            Assert.Equal(expected[item.Key], item.State);
            if (item.State == ModuleVisibility.Visible)
                Assert.Null(item.Reason);
        }
    }

    /// <summary>
    /// My performance is the Agent's own dashboard. The feature test above runs as a Tenant Admin, where
    /// the module is hidden for its role, so the Agent's own case is checked here.
    /// </summary>
    [Fact]
    public void An_agent_sees_my_performance_unless_the_plan_stops_scoring_leads()
    {
        var visible = ShellTestData.Presenter(Roles.Agent, Tier.B, new FakeTenantFeatures()).BuildShellItems();
        var features = new FakeTenantFeatures { BusinessIntelligence = false };
        var muted = ShellTestData.Presenter(Roles.Agent, Tier.B, features).BuildShellItems();

        var shown = Assert.Single(visible, item => item.Key == "my-performance");
        Assert.Equal(ModuleVisibility.Visible, shown.State);
        Assert.Null(shown.Reason);

        var denied = Assert.Single(muted, item => item.Key == "my-performance");
        Assert.Equal(ModuleVisibility.Muted, denied.State);
        Assert.Equal(ModuleAccess.FeatureDisabledReason, denied.Reason);
    }

    [Theory]
    [MemberData(nameof(DisabledFeatureCases))]
    public void Disabled_plan_feature_mutes_only_its_modules(string feature, string[] expectedMuted)
    {
        var features = new FakeTenantFeatures();
        switch (feature)
        {
            case "DataCollection": features.DataCollection = false; break;
            case "MainTransaction": features.MainTransaction = false; break;
            case "DealsPayments": features.DealsPayments = false; break;
            case "BusinessIntelligence": features.BusinessIntelligence = false; break;
            case "Actions": features.Actions = false; break;
            case "Branching": features.Branching = false; break;
            default: throw new ArgumentOutOfRangeException(nameof(feature), feature, "Unknown feature");
        }

        var items = ShellTestData.Presenter(Roles.TenantAdmin, Tier.C, features).BuildShellItems();

        foreach (var item in items)
        {
            if (expectedMuted.Contains(item.Key))
            {
                Assert.Equal(ModuleVisibility.Muted, item.State);
                Assert.Equal(ModuleAccess.FeatureDisabledReason, item.Reason);
            }
            else if (item.Key is "my-performance" or "admin-panel")
            {
                // Role-denied screens: role denial comes before the plan check, so a Tenant Admin
                // sees them hidden for its role, never muted for a feature.
                Assert.Equal(ModuleVisibility.Hidden, item.State);
                Assert.Equal(ModuleAccess.RoleDeniedReason, item.Reason);
            }
            else
            {
                Assert.Equal(ModuleVisibility.Visible, item.State);
                Assert.Null(item.Reason);
            }
        }
    }

    [Fact]
    public void Registered_modules_carry_their_expected_required_tier()
    {
        Assert.All(ShellTestData.Modules(), module =>
            Assert.Equal(
                module.Key == "branches" ? Tier.C
                : module.Key is "intelligence" or "my-performance" or "actions" or "campaigns" ? Tier.B
                : Tier.A,
                module.RequiredTier));
    }

    [Fact]
    public void Tier_a_hides_business_intelligence_and_tier_b_shows_it()
    {
        var tierA = ShellTestData.Presenter(Roles.TenantAdmin, Tier.A, new FakeTenantFeatures()).BuildShellItems();
        var tierB = ShellTestData.Presenter(Roles.TenantAdmin, Tier.B, new FakeTenantFeatures()).BuildShellItems();

        var hidden = Assert.Single(tierA, item => item.Key == "intelligence");
        Assert.Equal(ModuleVisibility.Hidden, hidden.State);
        Assert.Equal(ModuleAccess.TierTooLowReason, hidden.Reason);

        var shown = Assert.Single(tierB, item => item.Key == "intelligence");
        Assert.Equal(ModuleVisibility.Visible, shown.State);
        Assert.Null(shown.Reason);
    }

    [Theory]
    [InlineData(Roles.TenantAdmin, null, MainShellPresenter.NullTierWorkspaceMessage)]
    [InlineData(Roles.BranchManager, null, MainShellPresenter.NullTierWorkspaceMessage)]
    [InlineData(Roles.Agent, null, MainShellPresenter.NullTierWorkspaceMessage)]
    public void All_hidden_modules_use_the_agreed_empty_message(string role, Tier? tier, string expected)
    {
        var presenter = ShellTestData.Presenter(role, tier, new FakeTenantFeatures());
        var items = presenter.BuildShellItems();

        Assert.All(items, item => Assert.Equal(ModuleVisibility.Hidden, item.State));
        Assert.Equal(expected, presenter.AllHiddenMessage(items));
    }

    [Theory]
    [InlineData(Tier.A)]
    [InlineData(null)]
    public void Super_admin_sees_only_the_admin_panel_and_hides_every_tenant_module(Tier? tier)
    {
        var presenter = ShellTestData.Presenter(Roles.SuperAdmin, tier, new FakeTenantFeatures());
        var items = presenter.BuildShellItems();

        var visible = Assert.Single(items, item => item.State == ModuleVisibility.Visible);
        Assert.Equal("admin-panel", visible.Key);
        Assert.Null(visible.Reason);
        Assert.Null(presenter.AllHiddenMessage(items));
        Assert.All(items.Where(item => item.Key != "admin-panel"), item =>
        {
            Assert.Equal(ModuleVisibility.Hidden, item.State);
            Assert.Equal(ModuleAccess.SuperAdminReason, item.Reason);
        });
    }

    [Fact]
    public void A_mixed_shell_has_no_all_hidden_message()
    {
        var presenter = ShellTestData.Presenter(Roles.Agent, Tier.A, new FakeTenantFeatures());
        var items = presenter.BuildShellItems();

        Assert.Contains(items, item => item.State == ModuleVisibility.Visible);
        Assert.Contains(items, item => item.State == ModuleVisibility.Hidden);
        Assert.Null(presenter.AllHiddenMessage(items));
    }

    private static Dictionary<string, ModuleVisibility> ExpectedStates(string role, Tier? tier)
    {
        if (role == Roles.SuperAdmin)
            return ModuleOrder.ToDictionary(key => key,
                key => key == "admin-panel" ? ModuleVisibility.Visible : ModuleVisibility.Hidden);

        if (tier is null)
            return ModuleOrder.ToDictionary(key => key, _ => ModuleVisibility.Hidden);

        // The Tier B screens (intelligence, My performance and actions) are the only ones whose
        // visibility also depends on the tier. My performance is the Agent's own reduced dashboard,
        // so every other role is denied it by role.
        var tierB = tier is Tier.B or Tier.C;
        var tiered = tierB ? ModuleVisibility.Visible : ModuleVisibility.Hidden;
        var tierC = tier == Tier.C ? ModuleVisibility.Visible : ModuleVisibility.Hidden;

        return role switch
        {
            Roles.TenantAdmin => ModuleOrder.ToDictionary(key => key, key =>
                key is "my-performance" or "admin-panel" ? ModuleVisibility.Hidden
                : key == "branches" ? tierC
                : key is "intelligence" or "actions" or "campaigns" ? tiered
                : ModuleVisibility.Visible),
            Roles.BranchManager => new Dictionary<string, ModuleVisibility>
            {
                ["parcel-map"] = ModuleVisibility.Visible,
                ["contacts"] = ModuleVisibility.Visible,
                ["pipeline-summary"] = ModuleVisibility.Visible,
                ["deals"] = ModuleVisibility.Visible,
                ["commissions"] = ModuleVisibility.Visible,
                ["intelligence"] = tiered,
                ["my-performance"] = ModuleVisibility.Hidden,
                ["actions"] = tiered,
                ["campaigns"] = tiered,
                ["branches"] = tierC,
                // Tier C: the Team screen becomes the Branch Manager's assignment desk.
                ["team"] = ModuleVisibility.Visible,
                ["review"] = ModuleVisibility.Hidden,
                ["admin-panel"] = ModuleVisibility.Hidden
            },
            Roles.Agent => new Dictionary<string, ModuleVisibility>
            {
                ["parcel-map"] = ModuleVisibility.Visible,
                ["contacts"] = ModuleVisibility.Visible,
                ["pipeline-summary"] = ModuleVisibility.Visible,
                ["deals"] = ModuleVisibility.Hidden,
                ["commissions"] = ModuleVisibility.Visible,
                ["intelligence"] = ModuleVisibility.Hidden,
                ["my-performance"] = tiered,
                ["actions"] = tiered,
                ["campaigns"] = tiered,
                ["branches"] = ModuleVisibility.Hidden,
                ["team"] = ModuleVisibility.Hidden,
                ["review"] = ModuleVisibility.Hidden,
                ["admin-panel"] = ModuleVisibility.Hidden
            },
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role")
        };
    }
}
