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
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// S15: the two M7 commission slots render a fake contribution in the right host, hide
/// role-denied contributions, mute feature-denied contributions with
/// ModuleAccess.FeatureDisabledReason, stamp each contribution with the Guid.Empty sentinel (the
/// commissions list has no single record id), and leave no control or layout gap after
/// ScreenExtensions.Reset(). Uses the shared "Screen extensions" collection already defined by
/// ScreenExtensionHostTests.
/// </summary>
[Collection("Screen extensions")]
public sealed class CommissionSlotHostTests : IDisposable
{
    private const string Reason = ModuleAccess.FeatureDisabledReason;

    public CommissionSlotHostTests() => ScreenExtensions.Reset();
    public void Dispose() => ScreenExtensions.Reset();

    [Fact]
    public void Commissions_filters_host_renders_hides_mutes_and_passes_empty_guid()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.CommissionsFilters;
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);
        var panel = FiltersPanel(view);
        var baseline = panel.Controls.Count;
        ScreenExtensions.Reset();

        var clicked = false;
        Register(slot, Visible(), () => new FilterContribution("EXT commission filter", () => clicked = true));
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);

        var button = Button(panel, "EXT commission filter");
        Assert.True(button.Visible);
        Assert.True(button.Enabled);
        Assert.Equal("listFilters", panel.Name);
        Assert.Equal(Guid.Empty, button.Tag);
        AssertFillsCell(panel, button);
        button.PerformClick();
        Assert.True(clicked);

        ReRegister(slot, HiddenByRole(), () => new FilterContribution("EXT commission filter", () => { }));
        view.Presenter = CommissionsPresenterFor(Roles.Agent);
        Assert.DoesNotContain("EXT commission filter", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));
        Assert.Equal(baseline, panel.Controls.Count);

        ReRegister(slot, MutedByFeature(), () => new FilterContribution("EXT commission filter", () => { }));
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = Button(panel, "EXT commission filter");
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Equal(Guid.Empty, muted.Tag);
        Assert.Contains(Reason, ToolTipText(view, muted));
        AssertFillsCell(panel, muted);

        ScreenExtensions.Reset();
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);
        Assert.DoesNotContain("EXT commission filter", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));
        Assert.Equal(baseline, panel.Controls.Count);
    }

    [Fact]
    public void Commissions_tiles_host_renders_hides_mutes_and_passes_empty_guid()
    {
        using var view = new CommissionsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.CommissionsTiles;
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);
        var tiles = Field<TableLayoutPanel>(view, "tiles");
        var baseline = tiles.Controls.Count;
        var baselineColumns = tiles.ColumnCount;
        ScreenExtensions.Reset();

        Register(slot, Visible(), () => new TileContribution("EXT commission tile", () => "EXT value"));
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);

        var tile = FindControls<SummaryTile>(view).Single(item => item.Label == "EXT commission tile");
        Assert.Equal("EXT value", tile.Value);
        Assert.True(tile.Enabled);
        Assert.Equal(Guid.Empty, tile.Tag);
        Assert.Equal(baseline + 1, tiles.Controls.Count);
        Assert.Equal(baselineColumns + 1, tiles.ColumnCount);

        ReRegister(slot, HiddenByRole(), () => new TileContribution("EXT commission tile", () => "EXT value"));
        view.Presenter = CommissionsPresenterFor(Roles.Agent);
        Assert.DoesNotContain(FindControls<SummaryTile>(view), item => item.Label == "EXT commission tile");

        ReRegister(slot, MutedByFeature(), () => new TileContribution("EXT commission tile", () => "EXT value"));
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = FindControls<SummaryTile>(view).Single(item => item.Label == "EXT commission tile");
        Assert.False(muted.Enabled);
        Assert.Equal("—", muted.Value);
        Assert.Equal(Guid.Empty, muted.Tag);
        Assert.Contains(Reason, ToolTipText(view, muted));
        Assert.Contains(Reason, muted.AccessibleName ?? string.Empty);

        ScreenExtensions.Reset();
        view.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);
        Assert.DoesNotContain(FindControls<SummaryTile>(view), item => item.Label == "EXT commission tile");
        Assert.Equal(baseline, tiles.Controls.Count);
        Assert.Equal(baselineColumns, tiles.ColumnCount);
    }

    [Fact]
    public void Payout_grid_shows_the_approve_action_only_to_a_tenant_admin()
    {
        using var adminView = new CommissionsView { Size = new Size(1366, 768) };
        adminView.Presenter = CommissionsPresenterFor(Roles.TenantAdmin);

        var action = ActionColumn(adminView);
        Assert.Equal("Action", action.HeaderText);
        Assert.True(action.Visible);

        using var agentView = new CommissionsView { Size = new Size(1366, 768) };
        agentView.Presenter = CommissionsPresenterFor(Roles.Agent);
        Assert.False(ActionColumn(agentView).Visible);
    }

    private static DataGridViewColumn ActionColumn(CommissionsView view)
    {
        var screen = Field<object>(view, "screen");
        var grid = (DataGridView)screen.GetType().GetProperty("Grid")!.GetValue(screen)!;
        return grid.Columns["colAction"];
    }

    private static AccessRequirement Visible() => AccessRequirement.Create(Tier.A);
    private static AccessRequirement HiddenByRole() => AccessRequirement.Create(Tier.A, null, Roles.TenantAdmin);
    private static AccessRequirement MutedByFeature() => AccessRequirement.Create(Tier.A, features => features.DataCollection);

    private static void Register<T>(string slot, AccessRequirement requirement, Func<T> factory)
        where T : ScreenExtensionContribution =>
        ScreenExtensions.Register(slot, requirement, 1, factory);

    private static void ReRegister<T>(string slot, AccessRequirement requirement, Func<T> factory)
        where T : ScreenExtensionContribution
    {
        ScreenExtensions.Reset();
        Register(slot, requirement, factory);
    }

    private static CommissionsPresenter CommissionsPresenterFor(string role, bool dataCollection = true)
    {
        var user = new FakeCurrentUser(role, Tier.A);
        var features = new FakeTenantFeatures { DataCollection = dataCollection };
        return new CommissionsPresenter(new SilentCommissionsView(), null!, user, features, null!, null!, null!);
    }

    private static FlowLayoutPanel FiltersPanel(CommissionsView view)
    {
        var screen = Field<object>(view, "screen");
        return (FlowLayoutPanel)screen.GetType().GetProperty("FiltersPanel")!.GetValue(screen)!;
    }

    private static System.Windows.Forms.Button Button(Control root, string text) =>
        FindControls<System.Windows.Forms.Button>(root).Single(item => item.Text == text);

    private static string ToolTipText(CommissionsView view, Control control)
    {
        var toolTip = (ToolTip)Field<object>(view, "actionToolTip");
        return toolTip.GetToolTip(control) ?? string.Empty;
    }

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private static void AssertFillsCell(Control cell, Control child)
    {
        Assert.True(child.Width > 0 && child.Height > 0,
            $"{child.Name} has an empty bounds in {cell.Name}.");
        Assert.True(child.Left >= 0 && child.Top >= 0 &&
                    child.Right <= cell.ClientSize.Width + 1 && child.Bottom <= cell.ClientSize.Height + 1,
            $"{child.Name} {child.Bounds} does not fit {cell.Name} {cell.ClientSize}.");
    }

    private static T Field<T>(object target, string field, bool required = true)
    {
        var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info is null)
        {
            if (required) throw new InvalidOperationException($"Field {field} not found on {target.GetType().Name}.");
            return default!;
        }
        return (T)info.GetValue(target)!;
    }

    /// <summary>The presenter's own view is a no-op; the view under test is a real CommissionsView.</summary>
    private sealed class SilentCommissionsView : ICommissionsView
    {
        public bool IsDisposed => false;
        public void ShowPayouts(IReadOnlyList<PayoutListItem> payouts) { }
        public void ShowStatus(string text, bool isError) { }
    }
}
