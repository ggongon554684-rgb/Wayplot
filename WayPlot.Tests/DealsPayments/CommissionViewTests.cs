using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.DealsPayments;
using WayPlot.Tests.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;
using WayPlot.Views.Shared.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// Headless M7 view checks: the admin bento cards and selection toggle, the agent's own-only
/// layout, per-role action visibility, status/read-only muting and the figure tooltips. No
/// rendering, snapshots or DPI matrices are involved (S16).
/// </summary>
public sealed class CommissionViewTests
{
    [Fact]
    public void Admin_cards_group_by_name_and_clicking_the_selected_card_returns_to_all()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin);
        view.ShowPayouts([
            Payout("Ana", 10m, CommissionStatus.Pending),
            Payout("Company", 20m, CommissionStatus.Approved),
            Payout("Ana", 30m, CommissionStatus.Paid)
        ]);

        var cards = Cards(view);
        Assert.Equal(3, cards.Count);                       // All recipients + two names
        Assert.Equal(CommissionPresentation.AllRecipientsName, cards[0].Tag);
        Assert.True(cards[0].Selected);
        Assert.Equal(3, Grid(view).Rows.Count);

        var ana = cards.Single(item => Equals(item.Tag, "Ana"));
        Activate(ana);
        Assert.True(ana.Selected);
        Assert.False(cards[0].Selected);
        Assert.Equal(2, Grid(view).Rows.Count);             // only Ana's rows
        Assert.Contains(FindControls<Label>(view).Select(item => item.Text), text => text == "Ana");

        Activate(ana);                                      // second click returns to All
        Assert.True(cards[0].Selected);
        Assert.False(ana.Selected);
        Assert.Equal(3, Grid(view).Rows.Count);
    }

    [Fact]
    public void Agent_sees_only_own_tiles_and_list_with_admin_actions_hidden()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.Agent);
        view.ShowPayouts([
            Payout("Self", 10m, CommissionStatus.Pending),
            Payout("Self", 20m, CommissionStatus.Approved),
            Payout("Self", 30m, CommissionStatus.Paid)
        ]);

        Assert.Empty(Cards(view));
        Assert.False(Field<Control>(view, "recipientGrid").Visible);
        Assert.False(Field<SummaryTile>(view, "tilePaid").Visible);
        Assert.Equal(3, Grid(view).Rows.Count);
        Assert.False(Button(view, "btnRules").Visible);
        // Company profile follows the existing permission, which allows Agent reads.
        Assert.True(Button(view, "btnCompanyProfile").Visible);
    }

    [Fact]
    public void Commissions_has_no_payout_mutations_and_a_read_only_grid()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin);
        view.ShowPayouts([Payout("Ana", 10m, CommissionStatus.Pending)]);

        AssertNoField(view, "btnApprove");
        AssertNoField(view, "btnMarkPaid");
        Assert.DoesNotContain(FindControls<System.Windows.Forms.Button>(view),
            button => button.Text is "Approve" or "Mark Paid");

        var grid = Grid(view);
        Assert.True(grid.ReadOnly);
        Assert.False(grid.RowHeadersVisible);
        Assert.Equal(DataGridViewSelectionMode.FullRowSelect, grid.SelectionMode);
    }

    [Fact]
    public void Read_only_workspace_keeps_rules_and_company_profile_read_actions_available()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin, readOnly: true);
        view.ShowPayouts([Payout("Ana", 10m, CommissionStatus.Pending)]);

        // These two are reads on this page; approvals and payouts live in Review.
        Assert.True(Button(view, "btnRules").Enabled);
        Assert.True(Button(view, "btnCompanyProfile").Enabled);
    }

    [Fact]
    public void Figure_tiles_carry_the_inventory_tooltip_definitions()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin);
        AssertNoField(view, "tileCurrent");
        // The duplicate detail tiles were removed; one compact Selected recipient card carries
        // the same totals as rows, so no second pair of tiles is left to drift out of date.
        AssertNoField(view, "tileDetailPending");
        AssertNoField(view, "tileDetailPaid");
        Assert.Equal(CommissionFigures.PendingTooltip, ToolTip(view, Field<SummaryTile>(view, "tilePending")));
        Assert.Equal(CommissionFigures.PaidTooltip, ToolTip(view, Field<SummaryTile>(view, "tilePaid")));
    }

    [Fact]
    public void Tiles_and_cards_show_pending_plus_approved_and_paid_counts()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin);
        view.ShowPayouts([
            Payout("Ana", 10m, CommissionStatus.Pending),
            Payout("Ana", 20m, CommissionStatus.Approved),
            Payout("Ana", 30m, CommissionStatus.Paid),
            Payout("Ana", 99m, CommissionStatus.Cancelled),
            Payout("Ana", 7m, CommissionStatus.PaidNeedsReview)
        ]);

        var pending = Field<SummaryTile>(view, "tilePending");
        var paid = Field<SummaryTile>(view, "tilePaid");
        Assert.Equal("₱30.00", pending.Value);
        Assert.Equal("2 pending", pending.Secondary);
        Assert.Equal("₱30.00", paid.Value);
        Assert.Equal("1 paid · 1 paid — review", paid.Secondary);

        var allCard = Cards(view).Single(item => Equals(item.Tag, CommissionPresentation.AllRecipientsName));
        Assert.Equal("₱30.00", ReadCardValue(allCard, "PaidValue"));
        Assert.Equal("₱30.00", ReadCardValue(allCard, "PendingValue"));
    }

    private static string ReadCardValue(RecipientCardControl card, string property) =>
        (string)card.GetType().GetProperty(property)!.GetValue(card)!;

    private static PayoutListItem Payout(string recipient, decimal amount, CommissionStatus status) =>
        new(Guid.NewGuid(), Guid.NewGuid(), PayoutKind.Commission, "Contact", "Parcel", recipient,
            "Agent", amount, status, new DateTime(2026, 11, 20, 19, 58, 0, DateTimeKind.Utc),
            null, false, null, false, null, null);

    private static CommissionsPresenter PresenterFor(string role, bool readOnly = false) =>
        new(new SilentView(), null!, new FakeCurrentUser(role, Tier.A, readOnly),
            new FakeTenantFeatures(), null!, null!, null!);

    private static DataGridView Grid(CommissionsView view) =>
        Field<ListScreenLayout>(view, "screen").Grid;

    private static List<RecipientCardControl> Cards(CommissionsView view) =>
        FindControls<RecipientCardControl>(view).ToList();

    private static System.Windows.Forms.Button Button(CommissionsView view, string name) =>
        Field<System.Windows.Forms.Button>(view, name);

    private static void Activate(RecipientCardControl card)
    {
        card.GetType().GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(card, [EventArgs.Empty]);
    }

    private static string ToolTip(CommissionsView view, Control control)
    {
        var toolTip = (ToolTip)Field<object>(view, "actionToolTip");
        return toolTip.GetToolTip(control) ?? string.Empty;
    }

    private static void AssertNoField(object target, string field) =>
        Assert.Null(target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic));

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private static T Field<T>(object target, string field)
    {
        var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Field {field} not found on {target.GetType().Name}.");
        return (T)info.GetValue(target)!;
    }

    private static object? Invoke(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(target, args);

    private sealed class SilentView : ICommissionsView
    {
        public bool IsDisposed => false;
        public void ShowPayouts(IReadOnlyList<PayoutListItem> payouts) { }
        public void ShowStatus(string text, bool isError) { }
    }
}
