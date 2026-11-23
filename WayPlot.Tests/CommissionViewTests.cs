using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.DataCollection;
using WayPlot.Presenters;
using WayPlot.UI;
using WayPlot.Views;
using Xunit;

namespace WayPlot.Tests;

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
        Assert.False(Button(view, "btnApprove").Visible);
        Assert.False(Button(view, "btnMarkPaid").Visible);
        // Company profile follows the existing permission, which allows Agent reads.
        Assert.True(Button(view, "btnCompanyProfile").Visible);
    }

    [Fact]
    public void Approve_and_mark_paid_follow_selection_and_payout_status()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin);
        var pending = Payout("Ana", 10m, CommissionStatus.Pending);
        var approved = Payout("Ana", 20m, CommissionStatus.Approved, canMarkPaid: true);
        view.ShowPayouts([pending, approved]);

        var approve = Button(view, "btnApprove");
        var markPaid = Button(view, "btnMarkPaid");

        // A freshly bound grid auto-selects its first row; clear it to check the no-selection rule.
        Grid(view).CurrentCell = null;
        Invoke(view, "UpdateActions");
        Assert.True(approve.Visible);
        Assert.False(approve.Enabled);
        Assert.Contains("Select a payout first.", DisabledReason(approve));
        Assert.False(markPaid.Enabled);

        SelectRow(view, 0);
        Assert.True(approve.Enabled);
        Assert.False(markPaid.Enabled);
        Assert.Contains("Only an approved payout can be marked Paid.", DisabledReason(markPaid));

        SelectRow(view, 1);
        Assert.False(approve.Enabled);
        Assert.Contains("Only a pending payout can be approved.", DisabledReason(approve));
        Assert.True(markPaid.Enabled);
    }

    [Fact]
    public void Read_only_workspace_mutes_mutations_but_not_read_actions()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin, readOnly: true);
        view.ShowPayouts([Payout("Ana", 10m, CommissionStatus.Pending)]);
        SelectRow(view, 0);

        var approve = Button(view, "btnApprove");
        Assert.True(approve.Visible);
        Assert.False(approve.Enabled);
        Assert.Contains(TenantAccessPolicy.ReadOnlyWorkspaceMessage, DisabledReason(approve));
        Assert.True(Button(view, "btnMarkPaid").Visible);
        Assert.False(Button(view, "btnMarkPaid").Enabled);

        // Commission rules and Company profile are reads here and stay available.
        Assert.True(Button(view, "btnRules").Enabled);
        Assert.True(Button(view, "btnCompanyProfile").Enabled);
    }

    [Fact]
    public void Figure_tiles_carry_the_inventory_tooltip_definitions()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        view.Presenter = PresenterFor(Roles.TenantAdmin);
        Assert.Equal(CommissionFigures.PendingTooltip, ToolTip(view, Field<SummaryTile>(view, "tilePending")));
        Assert.Equal(CommissionFigures.CurrentTooltip, ToolTip(view, Field<SummaryTile>(view, "tileCurrent")));
        Assert.Equal(CommissionFigures.PaidTooltip, ToolTip(view, Field<SummaryTile>(view, "tilePaid")));
    }

    private static PayoutListItem Payout(
        string recipient, decimal amount, CommissionStatus status, bool canMarkPaid = false) =>
        new(Guid.NewGuid(), Guid.NewGuid(), PayoutKind.Commission, "Contact", "Parcel", recipient,
            "Agent", amount, status, new DateTime(2026, 11, 20, 19, 58, 0, DateTimeKind.Utc),
            null, false, null, canMarkPaid, null, null);

    private static CommissionsPresenter PresenterFor(string role, bool readOnly = false) =>
        new(new SilentView(), null!, new FakeCurrentUser(role, Tier.A, readOnly),
            new FakeTenantFeatures(), null!, null!, null!);

    private static DataGridView Grid(CommissionsView view) =>
        Field<ListScreenLayout>(view, "screen").Grid;

    private static List<RecipientCardControl> Cards(CommissionsView view) =>
        FindControls<RecipientCardControl>(view).ToList();

    private static System.Windows.Forms.Button Button(CommissionsView view, string name) =>
        Field<System.Windows.Forms.Button>(view, name);

    private static void SelectRow(CommissionsView view, int row)
    {
        var grid = Grid(view);
        grid.CurrentCell = grid.Rows[row].Cells[0];
        Invoke(view, "UpdateActions");
    }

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

    /// <summary>
    /// StyledButton keeps a disabled button's reason in a per-parent hover tracker so the tooltip
    /// can appear even though a disabled button gets no mouse events. Read that stored reason here.
    /// </summary>
    private static string DisabledReason(System.Windows.Forms.Button button)
    {
        if (button.Parent is null) return string.Empty;
        var table = typeof(StyledButton)
            .GetField("DisabledToolTipTrackers", BindingFlags.Static | BindingFlags.NonPublic)!
            .GetValue(null)!;
        object?[] args = [button.Parent, null];
        var found = (bool)table.GetType().GetMethod("TryGetValue")!.Invoke(table, args)!;
        if (!found || args[1] is not { } tracker) return string.Empty;
        var reasons = (System.Collections.IDictionary)tracker.GetType()
            .GetField("_reasons", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(tracker)!;
        return reasons.Contains(button) ? reasons[button]?.ToString() ?? string.Empty : string.Empty;
    }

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
