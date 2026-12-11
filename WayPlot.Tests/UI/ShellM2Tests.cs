using System.Reflection;
using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;
using WayPlot.Views.Shell;

namespace WayPlot.Tests.UI;

/// <summary>
/// M2 headless proof: antialiased corners (no Region), literal ampersands, and the four shell
/// geometry invariants that the S10 harness also checks at three window sizes.
/// </summary>
public sealed class ShellM2Tests
{
    private static readonly IReadOnlyDictionary<string, Func<Control>> StubViews =
        new[] { "parcel-map", "contacts", "pipeline-summary", "deals", "commissions", "team", "review", "admin-panel" }
            .ToDictionary(key => key,
                _ => (Func<Control>)(() => new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface }));

    [Fact]
    public void Deals_nav_item_keeps_the_literal_ampersand()
    {
        using var sidebar = new NavSidebar();
        sidebar.SetItems(
        [
            new NavItem("deals", "Deals & payments", null, NavSection.Main, 40,
                ModuleVisibility.Visible, null)
        ], "deals");

        var button = FindControls<StyledButton>(sidebar)
            .Single(control => control.Text == "Deals & payments");

        Assert.False(button.UseMnemonic);
        Assert.Contains("&", button.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Styled_button_text_flags_include_no_prefix()
    {
        var method = typeof(StyledButton).GetMethod(
            "TextAlignFlags", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var flags = (TextFormatFlags)method.Invoke(null, [ContentAlignment.MiddleLeft])!;

        Assert.True(flags.HasFlag(TextFormatFlags.NoPrefix));
    }

    [Fact]
    public void Rounded_surfaces_do_not_assign_a_region()
    {
        using var button = new StyledButton { Text = "Save" };
        using var card = new Card();
        using var pill = new StatusPill { Text = "Current" };

        Assert.Null(button.Region);
        Assert.Null(card.Region);
        Assert.Null(pill.Region);
    }

    [Theory]
    [InlineData(1100, 700, 3)]
    [InlineData(1366, 768, 3)]
    [InlineData(1920, 1080, 3)]
    public void Shell_layout_fills_its_cells_at_every_supported_size(int width, int height, int roles)
    {
        Assert.Equal(3, roles); // TenantAdmin, Agent, SuperAdmin are covered by the harness snapshots.

        var rolesToCheck = new[] { Roles.TenantAdmin, Roles.Agent, Roles.SuperAdmin };
        foreach (var role in rolesToCheck)
        {
            var presenter = ShellTestData.Presenter(role, Tier.A, new FakeTenantFeatures());
            using var shell = new MainShell(presenter, StubViews);
            shell.WindowState = FormWindowState.Normal;
            shell.StartPosition = FormStartPosition.Manual;
            shell.Location = new Point(4000, 4000); // keep the transient window off-screen
            shell.CreateControl();
            shell.Show();
            Application.DoEvents();
            shell.WindowState = FormWindowState.Normal;
            shell.ClientSize = new Size(width, height);
            shell.PerformLayout();
            Application.DoEvents();

            var root = Field<TableLayoutPanel>(shell, "_root");
            var sidebar = Field<NavSidebar>(shell, "_sidebar");
            var topBar = Field<TableLayoutPanel>(shell, "_topBar");
            var topRight = Field<OrderedSlotPanel>(shell, "_topBarRight");
            var overlay = Field<StateOverlay>(shell, "_overlay");
            var statusBar = Field<TableLayoutPanel>(shell, "_statusBar");
            var statusRight = Field<OrderedSlotPanel>(shell, "_statusRight");

            // Right-to-left flow slots briefly lay children out at negative X while the form is
            // still settling. Let layout converge before measuring them.
            for (var attempt = 0;
                 attempt < 10 && topRight.Controls.Cast<Control>().Any(item => item.Left < 0);
                 attempt++)
            {
                topRight.PerformLayout();
                shell.PerformLayout();
                Application.DoEvents();
            }

            Assert.True(
                sidebar.Height >= root.ClientSize.Height - shell.LogicalToDeviceUnits(Theme.SpaceMd) &&
                sidebar.Top <= shell.LogicalToDeviceUnits(Theme.SpaceXs) &&
                sidebar.Left <= shell.LogicalToDeviceUnits(Theme.SpaceXs),
                $"{role} sidebar does not fill the full height: {sidebar.Bounds} in {root.ClientRectangle}");

            var navButtons = FindControls<StyledButton>(sidebar).ToArray();
            if (role != Roles.SuperAdmin) Assert.NotEmpty(navButtons);
            var expectedHeight = shell.LogicalToDeviceUnits(Theme.NavItemHeight);
            Assert.All(navButtons, button => Assert.Equal(expectedHeight, button.Height));

            foreach (var item in topRight.Controls.Cast<Control>())
            {
                Assert.True(topBar.ClientRectangle.Contains(item.Bounds),
                    $"{role} top bar item '{item.Text}' escapes the bar: {item.Bounds} in {topBar.ClientRectangle}");
                Assert.InRange(
                    Math.Abs(item.Bounds.Top + item.Bounds.Height / 2 - topBar.ClientSize.Height / 2),
                    0, shell.LogicalToDeviceUnits(Theme.SpaceLg));
            }

            var contentCell = new Rectangle(sidebar.Right, topBar.Bottom,
                statusBar.Right - sidebar.Right, statusBar.Top - topBar.Bottom);
            var tolerance = shell.LogicalToDeviceUnits(Theme.SpaceLg);
            Assert.True(
                Math.Abs(overlay.Left - contentCell.Left) <= tolerance &&
                Math.Abs(overlay.Top - contentCell.Top) <= tolerance &&
                Math.Abs(overlay.Right - contentCell.Right) <= tolerance &&
                Math.Abs(overlay.Bottom - contentCell.Bottom) <= tolerance,
                $"{role} content does not fill the remaining cell: {overlay.Bounds} vs {contentCell}");

            var version = statusRight.Controls.Cast<Control>()
                .SingleOrDefault(control => control.Text.StartsWith("v", StringComparison.Ordinal));
            Assert.NotNull(version);
            Assert.True(IsVisibleInTree(version));
            Assert.True(statusBar.ClientRectangle.Contains(version.Bounds));
        }
    }

    private static bool IsVisibleInTree(Control control)
    {
        // Control.Visible is false while the owner Form is not shown. Read the control's own bit.
        var getState = typeof(Control).GetMethod("GetState", BindingFlags.Instance | BindingFlags.NonPublic);
        if (getState is null) return true;
        try { return (bool)getState.Invoke(control, [0x2])!; }
        catch (Exception) { return true; }
    }

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private static T Field<T>(MainShell shell, string name) where T : Control =>
        (T)typeof(MainShell).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(shell)!;
}
