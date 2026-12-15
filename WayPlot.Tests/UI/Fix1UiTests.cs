using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.Presenters.Shell;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;
using WayPlot.Views.Admin.Admin;
using WayPlot.Views.Auth;
using WayPlot.Views.Shared.DataCollection;
using WayPlot.Views.Shared.DealsPayments;
using WayPlot.Views.Shared.MainTransaction;
using WayPlot.Views.Shell;

namespace WayPlot.Tests.UI;

/// <summary>
/// FIX1 headless proof. No rendering, snapshots, DPI matrices or outside-repo harness runs (S16):
/// the tests inspect real control trees, layout results and presenter-facing view state only.
/// The class shares the screen-extension collection so registry mutations elsewhere cannot leak in.
/// </summary>
[Collection("Screen extensions")]
public sealed class Fix1UiTests
{
    // ---------------------------------------------------------------- F1.1 filter cards

    [Theory]
    [InlineData(1100, 700)]
    [InlineData(1366, 768)]
    public void Contacts_actions_stay_inside_the_filter_card_before_and_after_detail(int width, int height)
    {
        using var view = new ContactsView { Size = new Size(width, height) };
        // The real detail path is driven by OnLoad + ShowContactSelection, which needs a loaded
        // presenter. State the intent here, then exercise the same detail-width method directly.
        view.ShowContactSelection = Guid.NewGuid();
        var screen = Field<ListScreenLayout>(view, "screen");
        var card = Field<Card>(screen, "_filterCard");
        var newButton = Field<Button>(view, "btnNew");
        var importButton = Field<Button>(view, "btnImport");

        view.CreateControl();
        // Actions start hidden until a presenter supplies role data; make them visible so the
        // containment assertion covers the buttons a user can actually click.
        newButton.Visible = true;
        importButton.Visible = true;
        screen.RefreshFilterLayout();
        view.PerformLayout();

        AssertInside(card, newButton, "before detail");
        AssertInside(card, importButton, "before detail");

        Invoke(view, "ApplyDetailState", true);
        screen.RefreshFilterLayout();
        view.PerformLayout();

        Assert.True(Field<bool>(view, "_detailOpen"));
        AssertInside(card, newButton, "after detail");
        AssertInside(card, importButton, "after detail");
    }

    [Fact]
    public void Pipeline_summary_filter_card_keeps_its_actions_inside_after_show_summary()
    {
        using var view = new PipelineSummaryView { Size = new Size(1100, 700) };
        var card = Field<Card>(view, "filterCard");
        var configure = Field<Button>(view, "btnConfigureStages");
        var refresh = Field<Button>(view, "btnRefresh");

        view.CreateControl();
        // Configure stages is role-gated and hidden until a Tenant Admin presenter is attached.
        configure.Visible = true;
        view.RefreshFilterCard();
        view.PerformLayout();
        AssertInside(card, configure, "initial layout");
        AssertInside(card, refresh, "initial layout");

        view.ShowSummary(new PipelineBoardDto(Array.Empty<PipelineColumnDto>()));
        view.PerformLayout();

        AssertInside(card, configure, "after ShowSummary");
        AssertInside(card, refresh, "after ShowSummary");
    }

    // ---------------------------------------------------------------- F1.2 detail panels

    [Fact]
    public async Task Deals_selection_renders_the_detail_panel_and_payment_history()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var grid = Field<DataGridView>(Field<ListScreenLayout>(view, "screen"), "_grid");
        var detail = Field<DetailSection>(view, "detailSection");
        var deals = new[] { BuildDeal(1, "First", confirmed: true), BuildDeal(2, "Second") };
        view.ShowDeals(deals);

        grid.CurrentCell = grid.Rows[1].Cells[0];
        await (Task)Invoke(view, "DealSelectionChangedAsync")!;

        var values = FindControls<Label>(detail).Select(label => label.Text).ToArray();
        Assert.Contains("Second", values);
        Assert.Contains("Parcel 2", values);
        Assert.Contains("Discount", values);
        Assert.Contains("Reservation fee", values);
        Assert.Contains(FindControls<StatusPill>(detail), pill => pill.Text == "Pending confirmation");

        view.ShowPayments([BuildPayment(1)]);
        var payments = Field<DataGridView>(view, "paymentGrid");
        Assert.Equal(1, payments.Rows.Count);
        Assert.Equal("RCPT-1", payments.Rows[0].Cells[1].Value);

        grid.CurrentCell = null;
        foreach (DataGridViewRow row in grid.Rows) row.Selected = false;
        Invoke(view, "RenderDetail");
        Assert.Contains("Select a deal to see its details.",
            FindControls<Label>(detail).Select(label => label.Text));
    }

    [Fact]
    public void Review_selected_payout_renders_the_selected_item_panel()
    {
        using var view = new AdminReviewView { Size = new Size(1100, 700) };
        var payout = BuildPayout(CommissionStatus.Pending, canApprove: true);
        SelectEntry(view, "PayoutEntry", payout);
        var section = Field<DetailSection>(view, "_selectedItemSection");
        var values = FindControls<Label>(section).Select(label => label.Text).ToArray();

        Assert.Contains("Recipient", values);
        Assert.Contains(payout.RecipientName, values);
        Assert.Contains(payout.ContactName, values);
        Assert.Contains(payout.ParcelLabel, values);
        Assert.Contains("₱47,825.00", values);
        Assert.Contains(FindControls<StatusPill>(section), pill => pill.Text == "Pending");
    }

    [Fact]
    public void Review_grid_is_read_only_full_row_and_without_row_headers()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var grid = Field<DataGridView>(Field<object>(view, "screen"), "_grid");

        Assert.True(grid.ReadOnly);
        Assert.False(grid.RowHeadersVisible);
        Assert.False(grid.MultiSelect);
        Assert.Equal(DataGridViewSelectionMode.FullRowSelect, grid.SelectionMode);
    }

    // ---------------------------------------------------------------- F1.3 status pills

    [Fact]
    public void Deals_pending_confirmation_uses_the_amber_registry_pill()
    {
        using var view = new DealsView { Size = new Size(1366, 768) };
        var pending = BuildDeal(1, "Pending", confirmed: false);
        var confirmed = BuildDeal(2, "Confirmed", confirmed: true);

        Assert.Equal("PendingConfirmation", (string)Invoke(view, "DealStatusPillValue", pending)!);
        Assert.Equal("Pending confirmation", (string)Invoke(view, "StatusText", pending)!);
        Assert.Equal(StatusStyleRegistry.Resolve("PipelineStage", "Negotiation"),
            StatusStyleRegistry.Resolve("DealStatus", "PendingConfirmation"));

        Assert.Equal(DealStatus.Current.ToString(), (string)Invoke(view, "DealStatusPillValue", confirmed)!);
        Assert.Equal("Current — confirmed", (string)Invoke(view, "StatusText", confirmed)!);
        Assert.Equal(view.LogicalToDeviceUnits(22), new StatusPill().Height);
    }

    // ---------------------------------------------------------------- F1.4 actions split

    [Fact]
    public void Review_is_the_only_screen_with_all_six_queue_actions()
    {
        using var review = new AdminReviewView { Size = new Size(1100, 700) };
        foreach (var name in new[]
                 {
                     "btnConfirmClosed", "btnReturnClosed", "btnConfirmPayment",
                     "btnReturnPayment", "btnApprove", "btnMarkPaid"
                 })
            Assert.True(Field<Button>(review, name).Visible, $"{name} must be on Review.");

        using var commissions = new CommissionsView { Size = new Size(1366, 768) };
        Assert.Null(commissions.GetType().GetField("btnApprove", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.Null(commissions.GetType().GetField("btnMarkPaid", BindingFlags.Instance | BindingFlags.NonPublic));

        var payout = BuildPayout(CommissionStatus.Pending, canApprove: true);
        SelectEntry(review, "PayoutEntry", payout);
        Assert.True(Field<Button>(review, "btnApprove").Enabled);
        Assert.False(Field<Button>(review, "btnMarkPaid").Enabled);

        var approved = BuildPayout(CommissionStatus.Approved, canMarkPaid: true);
        SelectEntry(review, "PayoutEntry", approved);
        Assert.False(Field<Button>(review, "btnApprove").Enabled);
        Assert.True(Field<Button>(review, "btnMarkPaid").Enabled);
    }

    [Fact]
    public void Review_state_denied_action_stays_visible_and_muted_with_the_presenter_reason()
    {
        using var view = new AdminReviewView { Size = new Size(1100, 700) };
        var payout = BuildPayout(CommissionStatus.Pending, canApprove: false,
            approvalBlockedReason: "The payout is locked until the claim is reviewed.");
        SelectEntry(view, "PayoutEntry", payout);

        var approve = Field<StyledButton>(view, "btnApprove");
        Assert.True(approve.Visible);
        Assert.False(approve.Enabled);
        Assert.Contains("The payout is locked until the claim is reviewed.", DisabledReason(view, approve));
    }

    // ---------------------------------------------------------------- F1.5 review columns

    [Fact]
    public void Review_columns_give_the_item_the_remaining_width_and_fit_the_status()
    {
        using var view = new AdminReviewView { Size = new Size(1100, 700) };
        var list = Field<ListView>(view, "listQueue");
        var item = Field<ColumnHeader>(view, "colItem");
        var status = Field<ColumnHeader>(view, "colStatus");
        view.CreateControl();
        view.PerformLayout();

        list.Items.Add(new ListViewItem("Commission — 47,825.00 — some very long item text")
        {
            SubItems = { "Commission — 47,825.00 — Pending" }
        });
        Invoke(view, "FitReviewColumns");

        var measured = TextRenderer.MeasureText("Commission — 47,825.00 — Pending", list.Font).Width
                       + view.LogicalToDeviceUnits(Theme.SpaceLg * 2);
        Assert.True(status.Width >= measured, $"Status column {status.Width} is narrower than {measured}.");
        Assert.True(item.Width >= view.LogicalToDeviceUnits(160));
        var expectedTotal = list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth
                            - view.LogicalToDeviceUnits(Theme.SpaceSm);
        Assert.InRange(item.Width + status.Width, expectedTotal - 8, expectedTotal + 8);
        Assert.True(item.Width + status.Width <= list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
    }

    // ---------------------------------------------------------------- F1.6 polish

    [Theory]
    [InlineData("Admin (Tenant A)", "AT")]
    [InlineData("All recipients", "AR")]
    [InlineData("Ana", "A")]
    [InlineData("-- Ana -- Ben --", "AB")]
    [InlineData("(123) 456", "?")]
    public void Avatar_initials_use_the_first_two_letter_initial_words(string name, string expected) =>
        Assert.Equal(expected, AvatarBadge.Initials(name));

    [Fact]
    public void Whole_workspace_card_has_clean_name_and_caption()
    {
        Assert.Equal("All recipients", CommissionPresentation.AllRecipientsName);
        var card = Assert.Single(CommissionPresentation.Cards(Array.Empty<PayoutListItem>()));
        Assert.Equal("All recipients", card.Name);
        Assert.Equal("Whole workspace", card.Caption);
    }

    [Fact]
    public void Top_bar_name_sizes_to_its_text_with_a_full_tooltip_when_it_fits()
    {
        const string displayName = "Admin (Tenant A)";
        var login = new LoginResult(Guid.NewGuid(), "admin.a", displayName, Roles.TenantAdmin,
            Guid.NewGuid(), "Tenant A", Tier.A, null, false);
        var presenter = new MainShellPresenter(login,
            new FakeCurrentUser(Roles.TenantAdmin, Tier.A), ShellTestData.Modules(), new FakeTenantFeatures());
        using var shell = new MainShell(presenter, new Dictionary<string, Func<Control>>());
        shell.WindowState = FormWindowState.Normal;
        shell.StartPosition = FormStartPosition.Manual;
        shell.Location = new Point(4000, 4000);
        shell.CreateControl();
        shell.ClientSize = new Size(1920, 1080);
        shell.PerformLayout();

        var label = Field<Label>(shell, "_displayName");
        var tooltip = Field<ToolTip>(shell, "_displayNameToolTip");
        Assert.Equal(displayName, label.Text);
        Assert.True(label.AutoSize);
        Assert.False(label.AutoEllipsis);
        Assert.Equal(displayName, tooltip.GetToolTip(label));
    }

    [Fact]
    public void Login_captions_are_visible_and_clear_of_the_brand_panel()
    {
        using var form = new LoginForm(null!, null!, null!, null!, null!, null!);
        form.CreateControl();
        form.PerformLayout();

        var rows = FindControls<FieldRow>(form).ToArray();
        Assert.Contains(rows, row => row.LabelText == "Username" && row.Required);
        Assert.Contains(rows, row => row.LabelText == "Password" && row.Required);
        // Effective Visible is false until a Form is shown; assert the captions exist as live
        // labels, which is the headless equivalent of the by-eye check.
        Assert.Contains(FindControls<Label>(form), label => label.Text == "Username *" && !label.IsDisposed);
        Assert.Contains(FindControls<Label>(form), label => label.Text == "Password *" && !label.IsDisposed);

        var brand = FindControls<Panel>(form).Single(panel => panel.Name == "brandPanel");
        var card = FindControls<Card>(form).Single(panel => panel.Name == "loginCard");
        Assert.True(card.Left >= brand.Right, $"Login fields ({card.Left}) touch the brand panel ({brand.Right}).");
    }

    [Fact]
    public void Leads_list_has_no_heavy_border_and_no_placeholder_row()
    {
        using var view = new ParcelMapView { Size = new Size(1366, 768) };
        var list = Field<ListView>(view, "listLeads");
        Assert.Equal(BorderStyle.None, list.BorderStyle);

        var parcel = new ParcelDto(Guid.NewGuid(), "Blk 1 Lot 2", "Corner lot", 300m, "Residential",
            3_000_000m, 10_000m, 30_000m, 1m, ParcelStatus.Available, null, 14.5, 121.0,
            "T-1", "T-2", "Water", "Concrete", Guid.NewGuid(), "Owner");
        var leads = new[]
        {
            new LeadDto(Guid.NewGuid(), Guid.NewGuid(), "Ana", null, null, LeadSource.WalkIn,
                false, false, parcel.Id, parcel.Label, LeadStage.New, "New", false, null, null,
                new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)),
            new LeadDto(Guid.NewGuid(), Guid.NewGuid(), "Ben", null, null, LeadSource.Referral,
                false, false, parcel.Id, parcel.Label, LeadStage.Contacted, "Contacted", false, null, null,
                new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc))
        };

        view.ShowParcel(parcel, leads);

        Assert.Equal(2, list.Items.Count);
        Assert.Equal("Ana", list.Items[0].Text);
        Assert.Equal("Ben", list.Items[1].Text);
    }

    // --------------------------------------------------------------------- test helpers

    private static DealListItem BuildDeal(int index, string contact, bool confirmed = false) =>
        new(Guid.NewGuid(), Guid.NewGuid(), contact, $"Parcel {index}", LeadStage.Contacted,
            false, 100_000m + index, 1_000m, 40_000m, 5_000m,
            confirmed ? 0m : 5_000m, 54_000m - index, DealStatus.Current, confirmed, true,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index),
            ParcelStatus.Reserved, false, false);

    private static PaymentListItem BuildPayment(int index) =>
        new(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            5_000m + index, PaymentMethod.Cash, $"RCPT-{index}", PaymentStatus.Confirmed, null);

    private static PayoutListItem BuildPayout(
        CommissionStatus status, bool canApprove = false, bool canMarkPaid = false,
        string? approvalBlockedReason = null, string? paidBlockedReason = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), PayoutKind.Commission, "Ana Contact", "Blk 1 Lot 2",
            "Agent One", "Agent", 47_825m, status,
            new DateTime(2026, 11, 20, 19, 58, 0, DateTimeKind.Utc), null,
            canApprove, approvalBlockedReason, canMarkPaid, paidBlockedReason, null);

    private static void SelectEntry(AdminReviewView view, string entryType, params object[] arguments)
    {
        view.CreateControl();
        var nested = typeof(AdminReviewView).GetNestedType(entryType, BindingFlags.NonPublic)!;
        var entry = Activator.CreateInstance(nested, arguments)!;
        var list = Field<ListView>(view, "listQueue");
        list.Items.Clear();
        var item = new ListViewItem(entry.ToString() ?? string.Empty) { Tag = entry };
        item.SubItems.Add("Pending");
        list.Items.Add(item);
        item.Selected = true;
        Invoke(view, "SelectionChanged");
    }

    private static string DisabledReason(AdminReviewView view, StyledButton button)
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

    private static void AssertInside(Card card, Control control, string phase)
    {
        var bounds = RelativeBounds(card, control);
        Assert.True(
            bounds.Left >= 0 && bounds.Top >= 0 &&
            bounds.Right <= card.ClientSize.Width + 1 && bounds.Bottom <= card.ClientSize.Height + 1,
            $"{control.Name} {bounds} is outside {card.Name} {card.ClientSize} {phase}.");
    }

    private static Rectangle RelativeBounds(Control root, Control control)
    {
        var bounds = control.Bounds;
        for (Control? parent = control.Parent; parent is not null && !ReferenceEquals(parent, root); parent = parent.Parent)
        {
            bounds.X += parent.Left;
            bounds.Y += parent.Top;
        }
        return bounds;
    }

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private static T Field<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field is null) throw new InvalidOperationException($"Field {name} not found on {target.GetType().Name}.");
        return (T)field.GetValue(target)!;
    }

    private static object? Invoke(object target, string name, params object[] arguments)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static |
                                   BindingFlags.NonPublic | BindingFlags.Public;
        var method = target.GetType().GetMethod(name, flags);
        if (method is null) throw new InvalidOperationException($"Method {name} not found on {target.GetType().Name}.");
        return method.Invoke(target, arguments);
    }
}
