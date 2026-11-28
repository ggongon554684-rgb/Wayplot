using WayPlot.domain.Common;
using WayPlot.Presenters;
using WayPlot.UI;
using Xunit;

namespace WayPlot.Tests;

/// <summary>
/// Adapts the Phase 2.1 BuildTabs() characterization to the single ModuleAccess gate. Only the
/// three approved parity exceptions are allowed: intelligence gone, role-denied modules hidden
/// (S6), and null tier hides every tenant module.
/// </summary>
public sealed class ShellVisibilityCharacterizationTests
{
    private static readonly string[] ModuleOrder =
    [
        "parcel-map", "contacts", "pipeline-summary", "deals", "commissions", "intelligence", "actions",
        "team", "review"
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
            { "Actions", ["actions"] },
            { "Branching", [] }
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

        var items = ShellTestData.Presenter(Roles.TenantAdmin, Tier.B, features).BuildShellItems();

        foreach (var item in items)
        {
            if (expectedMuted.Contains(item.Key))
            {
                Assert.Equal(ModuleVisibility.Muted, item.State);
                Assert.Equal(ModuleAccess.FeatureDisabledReason, item.Reason);
            }
            else
            {
                Assert.Equal(ModuleVisibility.Visible, item.State);
                Assert.Null(item.Reason);
            }
        }
    }

    [Fact]
    public void Only_tier_a_modules_and_the_two_tier_b_modules_are_registered()
    {
        Assert.All(ShellTestData.Modules(), module =>
            Assert.Equal(module.Key is "intelligence" or "actions" ? Tier.B : Tier.A, module.RequiredTier));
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
    [InlineData(Roles.SuperAdmin, Tier.A, MainShellPresenter.SuperAdminWorkspaceMessage)]
    [InlineData(Roles.SuperAdmin, null, MainShellPresenter.SuperAdminWorkspaceMessage)]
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
        if (tier is null || role == Roles.SuperAdmin)
            return ModuleOrder.ToDictionary(key => key, _ => ModuleVisibility.Hidden);

        // The two Tier B screens (intelligence and actions) are the only ones whose visibility
        // also depends on the tier.
        var tierB = tier is Tier.B or Tier.C;
        var tiered = tierB ? ModuleVisibility.Visible : ModuleVisibility.Hidden;

        return role switch
        {
            Roles.TenantAdmin => ModuleOrder.ToDictionary(key => key, key =>
                key is "intelligence" or "actions" ? tiered : ModuleVisibility.Visible),
            Roles.BranchManager => new Dictionary<string, ModuleVisibility>
            {
                ["parcel-map"] = ModuleVisibility.Visible,
                ["contacts"] = ModuleVisibility.Visible,
                ["pipeline-summary"] = ModuleVisibility.Visible,
                ["deals"] = ModuleVisibility.Visible,
                ["commissions"] = ModuleVisibility.Visible,
                ["intelligence"] = tiered,
                ["actions"] = tiered,
                ["team"] = ModuleVisibility.Hidden,
                ["review"] = ModuleVisibility.Hidden
            },
            Roles.Agent => new Dictionary<string, ModuleVisibility>
            {
                ["parcel-map"] = ModuleVisibility.Visible,
                ["contacts"] = ModuleVisibility.Visible,
                ["pipeline-summary"] = ModuleVisibility.Visible,
                ["deals"] = ModuleVisibility.Hidden,
                ["commissions"] = ModuleVisibility.Visible,
                ["intelligence"] = ModuleVisibility.Hidden,
                ["actions"] = tiered,
                ["team"] = ModuleVisibility.Hidden,
                ["review"] = ModuleVisibility.Hidden
            },
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role")
        };
    }
}
