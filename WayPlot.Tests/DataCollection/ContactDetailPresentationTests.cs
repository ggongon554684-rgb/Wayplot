using WayPlot.UI;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.DataCollection;

/// <summary>Headless detail-pane rules. No form is created and no service is called.</summary>
public sealed class ContactDetailPresentationTests
{
    private static readonly (string Parcel, decimal Balance, DateTime? NextDue, string Status) DealOne =
        ("Parcel A", 125000m, new DateTime(2026, 12, 15), "Current");

    private static readonly (string Parcel, decimal Balance, DateTime? NextDue, string Status) DealTwo =
        ("Parcel B", 480000m, null, "Overdue");

    [Fact]
    public void Non_client_has_no_money_blocks()
    {
        Assert.Empty(ContactDetailPresentation.MoneyBlocks(false, [DealOne, DealTwo]));
    }

    [Fact]
    public void Client_with_no_deals_has_no_money_section()
    {
        Assert.Empty(ContactDetailPresentation.MoneyBlocks(true, []));
    }

    [Fact]
    public void Client_with_one_deal_has_one_money_block()
    {
        var blocks = ContactDetailPresentation.MoneyBlocks(true, [DealOne]);

        var block = Assert.Single(blocks);
        Assert.Equal("Parcel A", block.Parcel);
        Assert.Equal("Current", block.Status);
        Assert.Contains("15 Dec 2026", block.NextDue);
    }

    [Fact]
    public void Client_with_two_deals_has_two_money_blocks_in_order()
    {
        var blocks = ContactDetailPresentation.MoneyBlocks(true, [DealOne, DealTwo]);

        Assert.Equal(2, blocks.Count);
        Assert.Equal(new[] { "Parcel A", "Parcel B" }, blocks.Select(block => block.Parcel));
        Assert.Equal(new[] { "Current", "Overdue" }, blocks.Select(block => block.Status));
    }

    [Fact]
    public void Read_only_workspace_mutes_mutations_with_the_existing_reason()
    {
        var state = ContactDetailPresentation.ActionState(true, true, "Only Agents and Tenant Admins can make changes.");

        Assert.False(state.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, state.Reason);
    }

    [Fact]
    public void Role_denied_action_keeps_the_role_reason_when_workspace_is_writable()
    {
        var state = ContactDetailPresentation.ActionState(false, false, "Branch Managers have read-only access.");

        Assert.False(state.Enabled);
        Assert.Equal("Branch Managers have read-only access.", state.Reason);
    }

    [Fact]
    public void Allowed_action_is_enabled_without_a_reason()
    {
        var state = ContactDetailPresentation.ActionState(false, true, "unused");

        Assert.True(state.Enabled);
        Assert.Null(state.Reason);
    }

    [Theory]
    [InlineData("archive", ButtonKind.Danger)]
    [InlineData("cancel-deal", ButtonKind.Danger)]
    [InlineData("default-deal", ButtonKind.Danger)]
    [InlineData("record-payment", ButtonKind.Secondary)]
    public void Destructive_actions_alone_use_danger(string key, ButtonKind expected) =>
        Assert.Equal(expected, ContactDetailPresentation.KindFor(key));

    [Fact]
    public void The_main_action_uses_primary() =>
        Assert.Equal(ButtonKind.Primary, ContactDetailPresentation.KindFor("add-lead", true));
}
