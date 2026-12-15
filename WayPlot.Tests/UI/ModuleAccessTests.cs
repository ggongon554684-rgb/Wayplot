using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.UI.Access;

namespace WayPlot.Tests.UI;

/// <summary>Direct E5 checks of the single visibility gate. No screen or service is involved.</summary>
public sealed class ModuleAccessTests
{
    [Fact]
    public void Visible_when_tier_role_and_feature_are_allowed()
    {
        var result = ModuleAccess.Evaluate(Descriptor(), User(Roles.TenantAdmin, Tier.A), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Visible, result.Visibility);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Hidden_for_superadmin_even_when_tier_and_role_would_allow()
    {
        var result = ModuleAccess.Evaluate(Descriptor(), User(Roles.SuperAdmin, Tier.C), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Hidden, result.Visibility);
        Assert.Equal(ModuleAccess.SuperAdminReason, result.Reason);
    }

    [Fact]
    public void Hidden_for_null_tier()
    {
        var result = ModuleAccess.Evaluate(Descriptor(), User(Roles.TenantAdmin, null), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Hidden, result.Visibility);
        Assert.Equal(ModuleAccess.NullTierReason, result.Reason);
    }

    [Fact]
    public void Hidden_when_tier_is_below_the_descriptor_requirement()
    {
        var result = ModuleAccess.Evaluate(
            Descriptor(requiredTier: Tier.B), User(Roles.TenantAdmin, Tier.A), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Hidden, result.Visibility);
        Assert.Equal(ModuleAccess.TierTooLowReason, result.Reason);
    }

    [Fact]
    public void Hidden_when_role_is_not_allowed()
    {
        var result = ModuleAccess.Evaluate(
            Descriptor(allowedRole: Roles.TenantAdmin), User(Roles.Agent, Tier.A), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Hidden, result.Visibility);
        Assert.Equal(ModuleAccess.RoleDeniedReason, result.Reason);
    }

    [Fact]
    public void Muted_with_reason_when_plan_feature_is_disabled()
    {
        var features = new FakeTenantFeatures { DataCollection = false };
        var result = ModuleAccess.Evaluate(
            Descriptor(feature: f => f.DataCollection), User(Roles.TenantAdmin, Tier.A), features);

        Assert.Equal(ModuleVisibility.Muted, result.Visibility);
        Assert.Equal(ModuleAccess.FeatureDisabledReason, result.Reason);
    }

    [Fact]
    public void Visible_when_plan_feature_is_enabled()
    {
        var result = ModuleAccess.Evaluate(
            Descriptor(feature: f => f.DataCollection), User(Roles.TenantAdmin, Tier.A), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Visible, result.Visibility);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Role_denial_is_reported_before_a_disabled_feature()
    {
        var features = new FakeTenantFeatures { DataCollection = false };
        var result = ModuleAccess.Evaluate(
            Descriptor(allowedRole: Roles.TenantAdmin, feature: f => f.DataCollection),
            User(Roles.Agent, Tier.A),
            features);

        Assert.Equal(ModuleVisibility.Hidden, result.Visibility);
        Assert.Equal(ModuleAccess.RoleDeniedReason, result.Reason);
    }

    [Fact]
    public void Platform_only_module_is_visible_to_superadmin_even_with_null_tier()
    {
        var descriptor = Descriptor(allowedRole: Roles.SuperAdmin).WithPlatformOnly();
        var result = ModuleAccess.Evaluate(descriptor, User(Roles.SuperAdmin, null), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Visible, result.Visibility);
        Assert.Null(result.Reason);
    }

    [Theory]
    [InlineData(Roles.TenantAdmin)]
    [InlineData(Roles.BranchManager)]
    [InlineData(Roles.Agent)]
    public void Platform_only_module_is_hidden_for_every_tenant_role(string role)
    {
        var descriptor = Descriptor(allowedRole: Roles.SuperAdmin).WithPlatformOnly();
        var result = ModuleAccess.Evaluate(descriptor, User(role, Tier.C), new FakeTenantFeatures());

        Assert.Equal(ModuleVisibility.Hidden, result.Visibility);
        Assert.Equal(ModuleAccess.RoleDeniedReason, result.Reason);
    }

    private static AppModuleDescriptor Descriptor(
        Tier requiredTier = Tier.A,
        string allowedRole = Roles.TenantAdmin,
        Func<ITenantFeatures, bool>? feature = null) =>
        AppModuleDescriptor.Create(
            "module", "Module", NavSection.Main, 1, requiredTier,
            () => new System.Windows.Forms.Panel(), allowedRole).WithFeature(feature);

    private static FakeCurrentUser User(string role, Tier? tier) => new(role, tier);
}
