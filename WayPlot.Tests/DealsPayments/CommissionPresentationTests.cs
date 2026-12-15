using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// Headless coverage of the M7 commission card figures, recipient grouping and action states.
/// No WinForms control is created.
/// </summary>
public sealed class CommissionPresentationTests
{
    private static PayoutListItem Row(string name, string role, decimal amount, CommissionStatus status) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            PayoutKind.Commission,
            "Contact",
            "Parcel",
            name,
            role,
            amount,
            status,
            DateTime.UtcNow,
            null,
            false,
            null,
            false,
            null,
            null);

    [Fact]
    public void Figures_with_mixed_statuses_returns_exact_totals()
    {
        var rows = new[]
        {
            Row("A", "Agent", 10.50m, CommissionStatus.Pending),
            Row("B", "Agent", 5.25m, CommissionStatus.Pending),
            Row("C", "Company", 100m, CommissionStatus.Approved),
            Row("D", "Referral", 40.75m, CommissionStatus.Paid),
            Row("E", "Agent", 999m, CommissionStatus.Cancelled),
            Row("F", "Agent", 12m, CommissionStatus.PaidNeedsReview)
        };

        var figures = CommissionPresentation.Figures(rows);

        Assert.Equal(3, figures.PendingCount);
        Assert.Equal(115.75m, figures.PendingSum);
        Assert.Equal(1, figures.PaidCount);
        Assert.Equal(40.75m, figures.PaidSum);
        Assert.Equal(1, figures.PaidNeedsReviewCount);
        Assert.Equal(6, figures.RowCount);
    }

    [Fact]
    public void Cancelled_is_excluded_and_paid_needs_review_is_counted_separately()
    {
        var rows = new[]
        {
            Row("A", "Agent", 500m, CommissionStatus.Cancelled),
            Row("B", "Agent", 20m, CommissionStatus.PaidNeedsReview),
            Row("C", "Agent", 30m, CommissionStatus.Approved),
            Row("D", "Agent", 75m, CommissionStatus.Cancelled)
        };

        var figures = CommissionPresentation.Figures(rows);

        Assert.Equal(1, figures.PendingCount);
        Assert.Equal(30m, figures.PendingSum);
        Assert.Equal(0, figures.PaidCount);
        Assert.Equal(0m, figures.PaidSum);
        Assert.Equal(1, figures.PaidNeedsReviewCount);
        Assert.Equal(4, figures.RowCount);
    }

    [Fact]
    public void Figures_with_no_rows_returns_zeroes()
    {
        var figures = CommissionPresentation.Figures(Array.Empty<PayoutListItem>());

        Assert.Equal(new CommissionFigures(0, 0m, 0, 0m, 0, 0), figures);
    }

    [Fact]
    public void Cards_returns_all_recipients_first_then_groups_in_first_seen_order()
    {
        var rows = new[]
        {
            Row("Zoe", "Agent", 10.50m, CommissionStatus.Pending),
            Row("Ann", "Referral", 20m, CommissionStatus.Approved),
            Row("Zoe", "Company", 30m, CommissionStatus.Paid),
            Row("Bob", "Other", 40m, CommissionStatus.PaidNeedsReview),
            Row("Zoe", "Company", 5.25m, CommissionStatus.Approved),
            Row("Ann", "Referral", 15m, CommissionStatus.Cancelled)
        };

        var cards = CommissionPresentation.Cards(rows);

        Assert.Equal(4, cards.Count);
        Assert.Equal(
            new[] { CommissionPresentation.AllRecipientsName, "Zoe", "Ann", "Bob" },
            cards.Select(card => card.Name));

        var all = cards[0];
        Assert.Equal("Whole workspace", all.Caption);
        Assert.Equal(rows, all.Rows);
        Assert.Equal(new CommissionFigures(3, 35.75m, 1, 30m, 1, 6), all.Figures);

        var zoe = cards[1];
        Assert.Equal("Company", zoe.Caption);
        Assert.Equal(new[] { rows[0], rows[2], rows[4] }, zoe.Rows);
        Assert.Equal(new CommissionFigures(2, 15.75m, 1, 30m, 0, 3), zoe.Figures);

        var ann = cards[2];
        Assert.Equal("Referral", ann.Caption);
        Assert.Equal(new[] { rows[1], rows[5] }, ann.Rows);
        Assert.Equal(new CommissionFigures(1, 20m, 0, 0m, 0, 2), ann.Figures);

        var bob = cards[3];
        Assert.Equal("Agent", bob.Caption);
        Assert.Equal(new[] { rows[3] }, bob.Rows);
        Assert.Equal(new CommissionFigures(0, 0m, 0, 0m, 1, 1), bob.Figures);
    }

    [Fact]
    public void Cards_caption_breaks_role_ties_with_the_first_rows_role()
    {
        var rows = new[]
        {
            Row("Tie", "Agent", 1m, CommissionStatus.Approved),
            Row("Tie", "Referral", 2m, CommissionStatus.Approved),
            Row("Tie2", "Company", 3m, CommissionStatus.Approved),
            Row("Tie2", "Referral", 4m, CommissionStatus.Approved)
        };

        var cards = CommissionPresentation.Cards(rows);

        Assert.Equal("Agent", cards.Single(card => card.Name == "Tie").Caption);
        Assert.Equal("Company", cards.Single(card => card.Name == "Tie2").Caption);
    }

    [Fact]
    public void Cards_with_no_rows_returns_only_the_all_recipients_card()
    {
        var cards = CommissionPresentation.Cards(Array.Empty<PayoutListItem>());

        Assert.Single(cards);
        Assert.Equal(CommissionPresentation.AllRecipientsName, cards[0].Name);
        Assert.Equal("Whole workspace", cards[0].Caption);
        Assert.Empty(cards[0].Rows);
        Assert.Equal(0, cards[0].Figures.RowCount);
    }

    [Theory]
    [InlineData("Company", "Company")]
    [InlineData("Referral", "Referral")]
    [InlineData("Agent", "Agent")]
    [InlineData("", "Agent")]
    [InlineData("Staff", "Agent")]
    public void CaptionFor_maps_known_roles_and_defaults_to_agent(string role, string expected)
    {
        Assert.Equal(expected, CommissionPresentation.CaptionFor(role));
    }

    [Fact]
    public void CaptionFor_is_null_safe()
    {
        Assert.Equal("Agent", CommissionPresentation.CaptionFor(null!));
    }

    [Fact]
    public void Apply_role_denial_hides_without_a_reason()
    {
        var view = CommissionActionPresentation.Apply(
            roleAllowed: false, allowed: true, reason: "Role denied.",
            workspaceReadOnly: false, mutation: true);

        Assert.False(view.Visible);
        Assert.False(view.Enabled);
        Assert.Null(view.Reason);

        var viaHelper = CommissionActionPresentation.Approve(false, true, "Role denied.", false);
        Assert.False(viaHelper.Visible);
        Assert.Null(viaHelper.Reason);
    }

    [Fact]
    public void Apply_read_only_mutation_is_muted_with_the_shared_reason()
    {
        var view = CommissionActionPresentation.Apply(
            roleAllowed: true, allowed: true, reason: null,
            workspaceReadOnly: true, mutation: true);

        Assert.True(view.Visible);
        Assert.False(view.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, view.Reason);
    }

    [Fact]
    public void Apply_read_only_non_mutation_stays_enabled()
    {
        var view = CommissionActionPresentation.Apply(
            roleAllowed: true, allowed: true, reason: null,
            workspaceReadOnly: true, mutation: false);

        Assert.True(view.Visible);
        Assert.True(view.Enabled);
        Assert.Null(view.Reason);
    }

    [Fact]
    public void Apply_state_denial_stays_visible_muted_with_its_own_reason()
    {
        var view = CommissionActionPresentation.Apply(
            roleAllowed: true, allowed: false, reason: "Select a payout first.",
            workspaceReadOnly: false, mutation: true);

        Assert.True(view.Visible);
        Assert.False(view.Enabled);
        Assert.Equal("Select a payout first.", view.Reason);
    }

    [Fact]
    public void Apply_allowed_action_has_no_reason()
    {
        var view = CommissionActionPresentation.Apply(
            roleAllowed: true, allowed: true, reason: "supplied by the presenter",
            workspaceReadOnly: false, mutation: true);

        Assert.True(view.Visible);
        Assert.True(view.Enabled);
        Assert.Null(view.Reason);
    }

    [Fact]
    public void Helpers_forward_the_read_only_mutation_flags()
    {
        var mutations = new[]
        {
            CommissionActionPresentation.Approve(true, true, null, true),
            CommissionActionPresentation.MarkPaid(true, true, null, true)
        };
        Assert.All(mutations, view =>
        {
            Assert.True(view.Visible);
            Assert.False(view.Enabled);
            Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, view.Reason);
        });

        var nonMutations = new[]
        {
            CommissionActionPresentation.ManageRules(true, true, null, true),
            CommissionActionPresentation.CompanyProfile(true, true, null, true)
        };
        Assert.All(nonMutations, view =>
        {
            Assert.True(view.Visible);
            Assert.True(view.Enabled);
            Assert.Null(view.Reason);
        });

        var stateDenial = CommissionActionPresentation.MarkPaid(true, false, "Already paid.", false);
        Assert.True(stateDenial.Visible);
        Assert.False(stateDenial.Enabled);
        Assert.Equal("Already paid.", stateDenial.Reason);
    }

    [Fact]
    public void Figure_tooltip_constants_are_non_empty()
    {
        Assert.False(string.IsNullOrWhiteSpace(CommissionFigures.PendingTooltip));
        Assert.False(string.IsNullOrWhiteSpace(CommissionFigures.PaidTooltip));
    }
}
