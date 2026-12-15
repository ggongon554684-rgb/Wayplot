using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.Views.Shared.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// M6 headless view tests for the rebuilt DealsView. No Presenter is set and no service is called:
/// ShowDeals/ShowPayments are invoked directly on a sized, never-shown control.
/// </summary>
public sealed class DealsM6Tests
{
    [Fact]
    public void Title_is_reported_by_IScreenView_and_not_duplicated_inside_the_view()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };

        Assert.Equal("Deals & payments", ((IScreenView)view).Title);
        Assert.Equal("Deals & payments", view.Title);
        Assert.DoesNotContain(FindControls<Label>(view), label => label.Text == "Deals & payments");

        // The fields the new view relies on must all be present with their intended types.
        Assert.IsType<ListScreenLayout>(Field<object>(view, "screen"));
        Assert.IsType<DataGridView>(Field<object>(view, "paymentGrid"));
        Assert.IsType<Card>(Field<object>(view, "detailCard"));
        Assert.IsType<TableLayoutPanel>(Field<object>(view, "tiles"));
        Assert.IsType<SummaryTile>(Field<object>(view, "tileOpen"));
        Assert.IsType<SummaryTile>(Field<object>(view, "tileOverdue"));
        Assert.IsType<SummaryTile>(Field<object>(view, "tilePaid"));
        Assert.IsType<Label>(Field<object>(view, "lblPayments"));
        Assert.IsType<ToolTip>(Field<object>(view, "actionToolTip"));
    }

    [Fact]
    public void No_deals_shows_the_empty_state_and_an_empty_grid()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var screen = Field<ListScreenLayout>(view, "screen");

        view.ShowDeals(Array.Empty<DealListItem>());

        Assert.Equal(ViewState.Empty, screen.State);
        Assert.Equal(0, screen.Grid.RowCount);
        Assert.Equal("0", Field<SummaryTile>(view, "tileOpen").Value);
    }

    [Fact]
    public void One_deal_shows_content_and_one_bound_row()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var screen = Field<ListScreenLayout>(view, "screen");
        var deal = BuildDeal(1);

        view.ShowDeals([deal]);

        Assert.Equal(ViewState.Content, screen.State);
        Assert.Equal(1, screen.Grid.RowCount);
        Assert.Same(deal, screen.Grid.Rows[0].Tag);
        Assert.Equal(deal.ContactName, screen.Grid.Rows[0].Cells[0].Value);
    }

    [Fact]
    public void Two_hundred_deals_show_content_and_all_two_hundred_rows()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var screen = Field<ListScreenLayout>(view, "screen");
        var deals = Enumerable.Range(1, 200).Select(index => BuildDeal(index)).ToList();

        view.ShowDeals(deals);

        Assert.Equal(ViewState.Content, screen.State);
        Assert.Equal(200, screen.Grid.RowCount);
        Assert.Same(deals[199], screen.Grid.Rows[199].Tag);
    }

    [Fact]
    public void Summary_tiles_derive_open_overdue_and_fully_paid_counts()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var tiles = Field<TableLayoutPanel>(view, "tiles");
        var deals = new[]
        {
            BuildDeal(1, DealStatus.Current),
            BuildDeal(2, DealStatus.Current),
            BuildDeal(3, DealStatus.Overdue),
            BuildDeal(4, DealStatus.FullyPaid),
            BuildDeal(5, DealStatus.Cancelled)
        };

        view.ShowDeals(deals);

        Assert.Equal(3, tiles.Controls.Count);
        Assert.Equal("3", Field<SummaryTile>(view, "tileOpen").Value);
        Assert.Equal("1", Field<SummaryTile>(view, "tileOverdue").Value);
        Assert.Equal("1", Field<SummaryTile>(view, "tilePaid").Value);
    }

    [Fact]
    public void Show_payments_populates_the_payment_grid_and_keeps_its_heading()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var grid = Field<DataGridView>(view, "paymentGrid");
        var payments = new[]
        {
            BuildPayment(1, PaymentStatus.Confirmed),
            BuildPayment(2, PaymentStatus.AwaitingAdmin),
            BuildPayment(3, PaymentStatus.Returned)
        };

        view.ShowPayments(payments);

        Assert.Equal("Payments", Field<Label>(view, "lblPayments").Text);
        Assert.Equal(3, grid.RowCount);
        Assert.Same(payments[0], grid.Rows[0].Tag);
        Assert.Equal(payments[1].ReceiptNo, grid.Rows[1].Cells[1].Value);
    }

    /// <summary>
    /// Equivalent of an orphaned-designer-control check: every private Control field declared by
    /// the designer partial must be non-null and reachable through Parent links to the view root,
    /// and the view itself may not host a loose un-docked control. This catches a control that was
    /// constructed but never added to the layout (the M6 "unused field" failure mode) without
    /// depending on exact Location values, which are DPI-dependent.
    /// </summary>
    [Fact]
    public void Designer_has_no_unattached_or_orphaned_controls()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };

        var fields = typeof(DealsView)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => field.DeclaringType == typeof(DealsView)
                            && typeof(Control).IsAssignableFrom(field.FieldType))
            .ToList();

        Assert.NotEmpty(fields);
        foreach (var field in fields)
        {
            var control = Assert.IsAssignableFrom<Control>(field.GetValue(view));
            Assert.True(ReachesView(control, view), $"Designer field {field.Name} is not in the view's control tree.");
        }

        foreach (Control child in view.Controls)
            Assert.NotEqual(DockStyle.None, child.Dock);
    }

    private static DealListItem BuildDeal(
        int index,
        DealStatus status = DealStatus.Current,
        bool confirmed = false) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            $"Contact {index}",
            $"Parcel {index}",
            LeadStage.Contacted,
            false,
            100000m + index,
            0m,
            40000m,
            5000m,
            0m,
            60000m,
            status,
            confirmed,
            true,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index),
            ParcelStatus.Reserved,
            false,
            false);

    private static PaymentListItem BuildPayment(int index, PaymentStatus status) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index),
            5000m + index,
            PaymentMethod.Cash,
            $"RCPT-{index}",
            status,
            null);

    private static bool ReachesView(Control control, Control root)
    {
        for (Control? current = control; current is not null; current = current.Parent)
            if (ReferenceEquals(current, root)) return true;
        return false;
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
        var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info is null) throw new InvalidOperationException($"Field {field} not found on {target.GetType().Name}.");
        return (T)info.GetValue(target)!;
    }
}
