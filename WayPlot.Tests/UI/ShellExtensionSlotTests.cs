using System.Reflection;
using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Master;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;
using WayPlot.Views.Shell;

namespace WayPlot.Tests.UI;

/// <summary>Headless checks for the shell navigation and E2 ordered slot APIs.</summary>
public sealed class ShellExtensionSlotTests
{
    [Fact]
    public void Ordered_slot_panel_orders_by_order_then_insertion()
    {
        var panel = new OrderedSlotPanel();
        var third = new Label { Text = "third" };
        var first = new Label { Text = "first" };
        var second = new Label { Text = "second" };

        panel.AddItem(third, 30);
        panel.AddItem(first, 10);
        panel.AddItem(second, 10);

        Assert.Equal(new Control[] { first, second, third }, panel.Controls.Cast<Control>());
    }

    [Fact]
    public void Ordered_slot_panel_moves_an_existing_control_when_its_order_changes()
    {
        var panel = new OrderedSlotPanel();
        var a = new Label { Text = "a" };
        var b = new Label { Text = "b" };
        panel.AddItem(a, 10);
        panel.AddItem(b, 20);

        panel.AddItem(a, 30);

        Assert.Equal(new Control[] { b, a }, panel.Controls.Cast<Control>());
    }

    [Fact]
    public void Ordered_slot_panel_clear_items_removes_without_disposing()
    {
        var panel = new OrderedSlotPanel();
        var item = new Label { Text = "item" };
        panel.AddItem(item);

        panel.ClearItems();

        Assert.Empty(panel.Controls);
        Assert.False(item.IsDisposed);
    }

    [Fact]
    public void Nav_sidebar_build_groups_filters_hidden_and_uses_canonical_order()
    {
        var items = new[]
        {
            new NavItem("admin", "Admin", null, NavSection.Admin, 1, ModuleVisibility.Visible, null),
            new NavItem("hidden", "Hidden", null, NavSection.Main, 1, ModuleVisibility.Hidden, null),
            new NavItem("main", "Main", null, NavSection.Main, 2, ModuleVisibility.Visible, null),
            new NavItem("muted", "Muted", null, NavSection.Main, 3, ModuleVisibility.Muted, "reason")
        };

        var groups = NavSidebar.BuildGroups(items);

        Assert.Equal(new[] { NavSection.Main, NavSection.Admin }, groups.Select(group => group.Section));
        Assert.Equal(new[] { "main", "muted" }, groups[0].Items.Select(item => item.Key));
        Assert.Equal(new[] { "admin" }, groups[1].Items.Select(item => item.Key));
    }

    [Fact]
    public void Nav_sidebar_muted_and_hidden_keys_cannot_be_selected()
    {
        using var sidebar = new NavSidebar();
        sidebar.SetItems(
        [
            new NavItem("visible", "Visible", null, NavSection.Main, 1, ModuleVisibility.Visible, null),
            new NavItem("muted", "Muted", null, NavSection.Main, 2, ModuleVisibility.Muted, "reason"),
            new NavItem("hidden", "Hidden", null, NavSection.Main, 3, ModuleVisibility.Hidden, null)
        ], "visible");

        Assert.Equal("visible", sidebar.SelectedKey);
        sidebar.SelectKey("muted");
        Assert.Equal("visible", sidebar.SelectedKey);
        sidebar.SelectKey("hidden");
        Assert.Equal("visible", sidebar.SelectedKey);
    }

    [Fact]
    public void Main_shell_slot_apis_route_to_the_requested_ordered_panel()
    {
        var presenter = ShellTestData.Presenter(Roles.TenantAdmin, Tier.A, new FakeTenantFeatures());
        using var shell = new MainShell(presenter);

        var topRight = Field<OrderedSlotPanel>(shell, "_topBarRight");
        var statusLeft = Field<OrderedSlotPanel>(shell, "_statusLeft");
        var statusRight = Field<OrderedSlotPanel>(shell, "_statusRight");
        topRight.ClearItems();
        statusLeft.ClearItems();
        statusRight.ClearItems();

        var topEarly = new Label { Text = "top early" };
        var topLate = new Label { Text = "top late" };
        shell.AddTopBarItem(topLate, 20);
        shell.AddTopBarItem(topEarly, 10);

        var statusEarly = new Label { Text = "status early" };
        var statusLate = new Label { Text = "status late" };
        shell.AddStatusItem(ShellStatusSide.Right, statusLate, 20);
        shell.AddStatusItem(ShellStatusSide.Right, statusEarly, 10);
        var leftOnly = new Label { Text = "left" };
        shell.AddStatusItem(ShellStatusSide.Left, leftOnly);

        Assert.Equal(new Control[] { topEarly, topLate }, topRight.Controls.Cast<Control>());
        Assert.Equal(new Control[] { statusEarly, statusLate }, statusRight.Controls.Cast<Control>());
        Assert.Equal(new Control[] { leftOnly }, statusLeft.Controls.Cast<Control>());
    }

    [Fact]
    public void Read_only_banner_keeps_its_existing_text_and_row_state()
    {
        using var readOnlyShell = new MainShell(
            ShellTestData.Presenter(Roles.TenantAdmin, Tier.A, new FakeTenantFeatures(), readOnly: true));
        using var normalShell = new MainShell(
            ShellTestData.Presenter(Roles.TenantAdmin, Tier.A, new FakeTenantFeatures()));

        var banner = Field<Label>(readOnlyShell, "_readOnly");
        var root = Field<TableLayoutPanel>(readOnlyShell, "_root");
        var normalRoot = Field<TableLayoutPanel>(normalShell, "_root");

        Assert.Equal("Read-only workspace: subscription not active.", banner.Text);
        Assert.True(root.RowStyles[1].Height > 0);
        Assert.Equal(0F, normalRoot.RowStyles[1].Height);
    }

    private static T Field<T>(MainShell shell, string name) where T : Control =>
        (T)typeof(MainShell).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(shell)!;
}
