using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// Headless S6 parity for the shared deal-action presentation. The action keys and kind
/// expectations mirror the 3B table in docs/UI_INVENTORY.md section 13, with the S6 update:
/// a role denial hides the control (no reason), while a read-only workspace mutes mutations
/// with the existing shared reason and leaves navigation actions enabled.
/// </summary>
public sealed class DealActionPresentationTests
{
    [Fact]
    public void Role_denied_action_is_hidden_and_has_no_reason()
    {
        var view = DealActionPresentation.Apply(
            roleAllowed: false, allowed: true, reason: "Role denied.",
            workspaceReadOnly: false, mutation: true, ButtonKind.Danger);

        Assert.False(view.Visible);
        Assert.False(view.Enabled);
        Assert.Null(view.Reason);
        Assert.Equal(ButtonKind.Danger, view.Kind);

        var viaHelper = DealActionPresentation.RequestClosed(false, true, "Role denied.", false);
        Assert.False(viaHelper.Visible);
        Assert.Null(viaHelper.Reason);
    }

    [Fact]
    public void Read_only_workspace_mutes_every_mutation_helper_with_the_shared_reason()
    {
        var mutations = new (string Key, Func<bool, bool, string?, bool, DealActionView> Apply)[]
        {
            ("request-closed", DealActionPresentation.RequestClosed),
            ("record-payment", DealActionPresentation.RecordPayment),
            ("confirm-request", DealActionPresentation.ConfirmClosed),
            ("return-request", DealActionPresentation.ReturnRequest),
            ("cancel-deal", DealActionPresentation.CancelDeal),
            ("default-deal", DealActionPresentation.DefaultDeal),
            ("confirm-payment", DealActionPresentation.ConfirmPayment),
            ("return-payment", DealActionPresentation.ReturnPayment),
            ("landowner-payouts", DealActionPresentation.LandownerPayouts)
        };

        Assert.Equal(9, mutations.Length);
        foreach (var (key, apply) in mutations)
        {
            var view = apply(true, true, null, true);
            Assert.True(view.Visible, key);
            Assert.False(view.Enabled, key);
            Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, view.Reason);
        }
    }

    [Fact]
    public void Read_only_workspace_leaves_non_mutation_helpers_enabled()
    {
        var navigation = new (string Key, Func<bool, bool, string?, bool, DealActionView> Apply)[]
        {
            ("deal-documents", DealActionPresentation.Documents),
            ("deal-map", DealActionPresentation.ShowMap),
            ("payments", DealActionPresentation.Payments)
        };

        foreach (var (key, apply) in navigation)
        {
            var view = apply(true, true, null, true);
            Assert.True(view.Visible, key);
            Assert.True(view.Enabled, key);
            Assert.Null(view.Reason);

            // Workflow reasons still mute these keys; read-only must not replace them.
            var denied = apply(true, false, "Select a deal first.", true);
            Assert.True(denied.Visible, key);
            Assert.False(denied.Enabled, key);
            Assert.Equal("Select a deal first.", denied.Reason);
        }
    }

    [Fact]
    public void Workflow_state_denial_stays_visible_muted_with_its_own_reason()
    {
        var view = DealActionPresentation.Apply(
            roleAllowed: true, allowed: false, reason: "Select a payment first.",
            workspaceReadOnly: false, mutation: true, ButtonKind.Secondary);

        Assert.True(view.Visible);
        Assert.False(view.Enabled);
        Assert.Equal("Select a payment first.", view.Reason);

        var viaHelper = DealActionPresentation.ConfirmPayment(true, false, "Payment is not awaiting approval.", false);
        Assert.True(viaHelper.Visible);
        Assert.False(viaHelper.Enabled);
        Assert.Equal("Payment is not awaiting approval.", viaHelper.Reason);
    }

    [Fact]
    public void Read_only_reason_overrides_a_workflow_denial_for_mutations()
    {
        var view = DealActionPresentation.RecordPayment(true, false, "Deal is not Current.", true);

        Assert.True(view.Visible);
        Assert.False(view.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, view.Reason);
    }

    [Fact]
    public void Allowed_action_is_enabled_and_has_no_reason()
    {
        var view = DealActionPresentation.Apply(
            roleAllowed: true, allowed: true, reason: "supplied by the presenter",
            workspaceReadOnly: false, mutation: true, ButtonKind.Secondary);

        Assert.True(view.Visible);
        Assert.True(view.Enabled);
        Assert.Null(view.Reason);
    }

    [Theory]
    [InlineData("archive", ButtonKind.Danger)]
    [InlineData("cancel-deal", ButtonKind.Danger)]
    [InlineData("default-deal", ButtonKind.Danger)]
    [InlineData("request-closed", ButtonKind.Secondary)]
    [InlineData("record-payment", ButtonKind.Secondary)]
    [InlineData("confirm-request", ButtonKind.Secondary)]
    [InlineData("return-request", ButtonKind.Secondary)]
    [InlineData("cancel-request", ButtonKind.Secondary)]
    [InlineData("deal-map", ButtonKind.Secondary)]
    [InlineData("deal-documents", ButtonKind.Secondary)]
    [InlineData("payments", ButtonKind.Secondary)]
    [InlineData("confirm-payment", ButtonKind.Secondary)]
    [InlineData("return-payment", ButtonKind.Secondary)]
    [InlineData("landowner-payouts", ButtonKind.Secondary)]
    [InlineData("not-an-action", ButtonKind.Secondary)]
    public void Danger_is_limited_to_archive_cancel_deal_and_default_deal(string key, ButtonKind expected)
    {
        Assert.Equal(expected, DealActionPresentation.KindFor(key));
    }

    [Fact]
    public void Helpers_keep_the_kinds_from_the_three_b_table()
    {
        Assert.Equal(ButtonKind.Danger, DealActionPresentation.CancelDeal(true, true, null, false).Kind);
        Assert.Equal(ButtonKind.Danger, DealActionPresentation.DefaultDeal(true, true, null, false).Kind);

        var secondary = new[]
        {
            DealActionPresentation.RequestClosed(true, true, null, false),
            DealActionPresentation.RecordPayment(true, true, null, false),
            DealActionPresentation.ConfirmClosed(true, true, null, false),
            DealActionPresentation.ReturnRequest(true, true, null, false),
            DealActionPresentation.ConfirmPayment(true, true, null, false),
            DealActionPresentation.ReturnPayment(true, true, null, false),
            DealActionPresentation.LandownerPayouts(true, true, null, false),
            DealActionPresentation.Documents(true, true, null, false),
            DealActionPresentation.ShowMap(true, true, null, false),
            DealActionPresentation.Payments(true, true, null, false)
        };

        Assert.All(secondary, view => Assert.Equal(ButtonKind.Secondary, view.Kind));
    }
}
