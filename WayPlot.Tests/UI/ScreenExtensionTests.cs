using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.UI.Access;

namespace WayPlot.Tests.UI;

/// <summary>Headless checks of the screen-extension registry and the shared gate. No form is shown.</summary>
[Collection("Screen extensions")]
public sealed class ScreenExtensionTests : IDisposable
{
    public ScreenExtensionTests() => ScreenExtensions.Reset();
    public void Dispose() => ScreenExtensions.Reset();

    [Fact]
    public void Higher_tier_contribution_is_absent_for_tier_a_and_present_at_its_tier()
    {
        ScreenExtensions.Register(SlotKeys.ContactsActions, AccessRequirement.Create(Tier.B), 1,
            () => new ActionContribution("Tier B action", () => { }));

        var tierA = ScreenExtensions.Resolve(SlotKeys.ContactsActions, User(Roles.TenantAdmin, Tier.A));
        var tierB = ScreenExtensions.Resolve(SlotKeys.ContactsActions, User(Roles.TenantAdmin, Tier.B));

        Assert.Empty(tierA);
        var contribution = Assert.Single(tierB);
        Assert.Equal(ModuleVisibility.Visible, contribution.Visibility);
        Assert.IsType<ActionContribution>(contribution.Factory());
    }

    [Fact]
    public void Role_restricted_contribution_is_hidden_and_absent()
    {
        ScreenExtensions.Register(SlotKeys.ContactsFilters,
            AccessRequirement.Create(Tier.A, null, Roles.TenantAdmin), 1,
            () => new FilterContribution("Admin filter", () => { }));

        // S6: role-denied is Hidden, and Hidden contributions are never returned by Resolve.
        Assert.Empty(ScreenExtensions.Resolve(
            SlotKeys.ContactsFilters, User(Roles.Agent, Tier.A), new FakeTenantFeatures()));
    }

    [Fact]
    public void Disabled_feature_contribution_is_muted_with_the_shared_reason()
    {
        ScreenExtensions.Register(SlotKeys.ContactsColumns,
            AccessRequirement.Create(Tier.A, features => features.DataCollection), 1,
            () => new ColumnContribution("Extra", 80, _ => string.Empty));

        var result = Assert.Single(ScreenExtensions.Resolve(
            SlotKeys.ContactsColumns,
            User(Roles.TenantAdmin, Tier.A),
            new FakeTenantFeatures { DataCollection = false }));

        Assert.Equal(ModuleVisibility.Muted, result.Visibility);
        Assert.Equal(ModuleAccess.FeatureDisabledReason, result.Reason);
    }

    [Fact]
    public void Resolve_returns_contributions_in_order()
    {
        RegisterAction(20);
        RegisterAction(10);
        RegisterAction(15);

        var results = ScreenExtensions.Resolve(SlotKeys.ContactsActions, User(Roles.TenantAdmin, Tier.A));

        Assert.Equal(new[] { 10, 15, 20 }, results.Select(item => item.Order));
        Assert.Equal(new[] { "action-10", "action-15", "action-20" },
            results.Select(item => ((ActionContribution)item.Factory()).Text));
    }

    [Fact]
    public void Empty_registry_returns_nothing_for_every_slot_key()
    {
        var keys = new[]
        {
            SlotKeys.ContactsFilters, SlotKeys.ContactsActions, SlotKeys.ContactsColumns,
            SlotKeys.ContactDetailSections, SlotKeys.ContactDetailActions,
            SlotKeys.PipelineFilters, SlotKeys.PipelineCardBadges,
            SlotKeys.PipelineTiles, SlotKeys.ParcelMapToolbar, SlotKeys.ParcelDetailSections,
            SlotKeys.DealsActions, SlotKeys.DealDetailSections,
            SlotKeys.DealsFilters, SlotKeys.CommissionsFilters, SlotKeys.CommissionsTiles
        };

        foreach (var key in keys)
            Assert.Empty(ScreenExtensions.Resolve(key, User(Roles.TenantAdmin, Tier.C), new FakeTenantFeatures()));
    }

    [Fact]
    public void Superadmin_and_null_tier_get_no_contributions()
    {
        RegisterAction(1);

        Assert.Empty(ScreenExtensions.Resolve(SlotKeys.ContactsActions, User(Roles.SuperAdmin, Tier.C)));
        Assert.Empty(ScreenExtensions.Resolve(SlotKeys.ContactsActions, User(Roles.TenantAdmin, null)));
    }

    private static void RegisterAction(int order) =>
        ScreenExtensions.Register(SlotKeys.ContactsActions, AccessRequirement.Create(Tier.A), order,
            () => new ActionContribution($"action-{order}", () => { }));

    private static FakeCurrentUser User(string role, Tier? tier) => new(role, tier);
}
