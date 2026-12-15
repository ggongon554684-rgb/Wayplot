using WayPlot.UI;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Maps;

namespace WayPlot.Tests.DataCollection;

/// <summary>Headless parcel-map rules. No form, WebView2, service or database is used.</summary>
public sealed class ParcelMapTests
{
    [Fact]
    public void Inspector_is_hidden_without_a_selected_parcel()
    {
        Assert.False(ParcelMapPresentation.InspectorVisible(null));
        Assert.True(ParcelMapPresentation.InspectorVisible(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(1100, 96, 120, 280)]
    [InlineData(1100, 96, 356, 356)]
    [InlineData(1100, 96, 2000, 660)]
    [InlineData(720, 96, 400, 294)]
    [InlineData(1920, 96, 2000, 1152)]
    [InlineData(1100, 144, 200, 420)]
    [InlineData(1100, 144, 2000, 464)]
    public void Stored_device_width_is_clamped_to_the_window_and_dpi(
        int windowWidth, int dpi, int storedWidth, int expectedPanelWidth)
    {
        var metrics = ParcelMapPresentation.ClampSplit(windowWidth, 6, dpi, storedWidth);

        Assert.Equal(expectedPanelWidth, metrics.PanelWidth);
        Assert.Equal(windowWidth - 6 - metrics.PanelWidth, metrics.SplitterDistance);
        Assert.True(metrics.MinMapWidth <= metrics.SplitterDistance);
        Assert.True(metrics.PanelWidth >= metrics.EffectiveMinPanelWidth);
        Assert.True(metrics.PanelWidth <= metrics.MaxPanelWidth);
    }

    [Fact]
    public void Clamp_keeps_the_map_usable_when_the_panel_is_dragged_too_wide()
    {
        var metrics = ParcelMapPresentation.ClampSplit(1120, 6, 96, 2000);

        Assert.True(metrics.SplitterDistance >= ParcelMapPresentation.MinMapLogicalWidth);
        Assert.Equal((int)(1120 * ParcelMapPresentation.MaxPanelFraction), metrics.PanelWidth);
    }

    [Theory]
    [InlineData(ParcelStatus.Available, "Available")]
    [InlineData(ParcelStatus.Reserved, "Reserved")]
    [InlineData(ParcelStatus.Sold, "Sold")]
    [InlineData(ParcelStatus.Leased, "Leased")]
    public void Parcel_status_maps_to_the_registered_text(ParcelStatus status, string expected)
    {
        Assert.Equal(expected, ParcelMapPresentation.StatusText(status));
        Assert.Equal(StatusStyleRegistry.ResolveTextColor("ParcelStatus", expected), ParcelMapPresentation.StatusColor(status));
    }

    [Theory]
    [InlineData(ParcelStatus.Sold, true, true)]
    [InlineData(ParcelStatus.Sold, false, false)]
    [InlineData(ParcelStatus.Available, true, false)]
    [InlineData(ParcelStatus.Reserved, true, false)]
    [InlineData(ParcelStatus.Leased, true, false)]
    public void Only_a_sold_and_fully_paid_lot_leaves_the_map(
        ParcelStatus status, bool fullyPaid, bool archived)
    {
        Assert.Equal(archived, ParcelArchiveRules.IsArchived(status, fullyPaid));
    }

    [Fact]
    public void No_selection_mutes_every_inspector_action()
    {
        var denied = RuleResult.Fail("Only Agents and Tenant Admins can edit parcels.");

        var edit = ParcelMapPresentation.EditParcel(false, denied);
        Assert.True(edit.Visible);
        Assert.False(edit.Enabled);
        Assert.Equal(ParcelMapPresentation.SelectParcelReason, edit.Reason);
        Assert.False(ParcelMapPresentation.ArchiveParcel(false, denied).Enabled);
        Assert.False(ParcelMapPresentation.Documents(false, denied).Enabled);
        Assert.False(ParcelMapPresentation.AddPhoto(false, denied, busy: false).Enabled);
    }

    [Fact]
    public void Rule_failure_keeps_the_presenter_reason_before_gating()
    {
        var denied = RuleResult.Fail("Only the Tenant Admin can change parcel prices.");

        var state = ParcelMapPresentation.ChangePrice(true, denied);

        Assert.True(state.Visible);
        Assert.False(state.Enabled);
        Assert.Equal("Only the Tenant Admin can change parcel prices.", state.Reason);
    }

    [Fact]
    public void Read_only_workspace_mutes_mutations_but_allows_documents()
    {
        var readOnly = RuleResult.Fail("This workspace is read-only.");
        var read = RuleResult.Success();

        var edit = ParcelMapPresentation.EditParcel(true, readOnly);
        var documents = ParcelMapPresentation.Documents(true, read);

        Assert.False(edit.Enabled);
        Assert.Equal("This workspace is read-only.", edit.Reason);
        Assert.True(documents.Enabled);
    }

    [Fact]
    public void Busy_photo_operation_mutes_both_photo_actions()
    {
        var allowed = RuleResult.Success();

        var add = ParcelMapPresentation.AddPhoto(true, allowed, busy: true);
        var remove = ParcelMapPresentation.RemovePhoto(true, allowed, busy: true, photoSelected: true);

        Assert.Equal("Wait for the current photo operation to finish.", add.Reason);
        Assert.Equal("Wait for the current photo operation to finish.", remove.Reason);
    }

    [Fact]
    public void Remove_photo_needs_a_selected_photo()
    {
        var state = ParcelMapPresentation.RemovePhoto(
            true, RuleResult.Success(), busy: false, photoSelected: false);

        Assert.True(state.Visible);
        Assert.False(state.Enabled);
        Assert.Equal("Select a photo first.", state.Reason);
    }

    [Fact]
    public void Missing_plot_permission_is_muted_with_the_presenter_reason()
    {
        var state = ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.NewParcel, false, "Only Agents and Tenant Admins can plot parcels.",
            active: false, saving: false, polygon: false, vertexCount: 0);

        Assert.True(state.Visible);
        Assert.False(state.Enabled);
        Assert.Equal("Only Agents and Tenant Admins can plot parcels.", state.Reason);
        Assert.Equal(ButtonKind.Primary, state.Kind);
    }

    [Fact]
    public void Mode_only_toolbar_states_have_no_reason_text()
    {
        var undo = ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.Undo, true, null, active: false, saving: false, polygon: false, vertexCount: 0);
        var finish = ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.Finish, true, null, active: true, saving: false, polygon: true, vertexCount: 1);
        var cancel = ParcelMapPresentation.Toolbar(
            ParcelToolbarAction.Cancel, true, null, active: false, saving: false, polygon: false, vertexCount: 0);

        Assert.True(undo.Visible);
        Assert.False(undo.Enabled);
        Assert.Equal(string.Empty, undo.Reason);
        Assert.False(finish.Enabled);
        Assert.Equal(string.Empty, finish.Reason);
        Assert.False(cancel.Enabled);
        Assert.Equal(string.Empty, cancel.Reason);
    }

    [Fact]
    public void Only_existing_destructive_actions_are_danger()
    {
        Assert.Equal(ButtonKind.Primary, ParcelMapPresentation.KindFor("new-parcel"));
        Assert.Equal(ButtonKind.Danger, ParcelMapPresentation.KindFor("archive"));
        Assert.Equal(ButtonKind.Danger, ParcelMapPresentation.KindFor("archive-owner"));
        Assert.Equal(ButtonKind.Danger, ParcelMapPresentation.KindFor("remove-photo"));
        Assert.Equal(ButtonKind.Secondary, ParcelMapPresentation.KindFor("edit-details"));
        Assert.Equal(ButtonKind.Secondary, ParcelMapPresentation.KindFor("documents"));
    }

    [Fact]
    public void Role_denied_parcel_actions_are_hidden_without_a_reason()
    {
        var allowed = ParcelMapPresentation.EditParcel(true, RuleResult.Success());
        var hidden = ParcelMapPresentation.Gate(false, allowed);

        Assert.True(allowed.Visible);
        Assert.False(hidden.Visible);
        Assert.False(hidden.Enabled);
        Assert.Null(hidden.Reason);
        Assert.Equal(ButtonKind.Secondary, hidden.Kind);
    }

    [Fact]
    public void Read_only_state_keeps_the_action_visible_with_the_presenter_reason()
    {
        const string reason = "This workspace is read-only because the subscription is not active.";
        var muted = ParcelMapPresentation.Gate(
            true,
            ParcelMapPresentation.ChangePrice(true, RuleResult.Fail(reason)));

        Assert.True(muted.Visible);
        Assert.True(muted.Muted);
        Assert.Equal(reason, muted.Reason);
    }

    [Fact]
    public void Busy_photo_actions_stay_visible_but_are_muted()
    {
        var add = ParcelMapPresentation.Gate(
            true, ParcelMapPresentation.AddPhoto(true, RuleResult.Success(), busy: true));
        var remove = ParcelMapPresentation.Gate(
            true, ParcelMapPresentation.RemovePhoto(true, RuleResult.Success(), busy: true, photoSelected: true));

        Assert.True(add.Visible);
        Assert.True(add.Muted);
        Assert.Equal("Wait for the current photo operation to finish.", add.Reason);
        Assert.True(remove.Muted);
        Assert.Equal(ButtonKind.Danger, remove.Kind);
    }

    [Fact]
    public void Action_group_caption_requires_at_least_one_visible_button()
    {
        var muted = ParcelMapPresentation.EditOwner(true, RuleResult.Fail("Read only."));
        var hidden = ParcelMapPresentation.Gate(false, ParcelMapPresentation.ArchiveParcel(true, RuleResult.Success()));

        Assert.True(ParcelMapPresentation.ActionGroupVisible(muted));
        Assert.True(ParcelMapPresentation.ActionGroupVisible(muted, hidden));
        Assert.False(ParcelMapPresentation.ActionGroupVisible(hidden));
        Assert.False(ParcelMapPresentation.ActionGroupVisible([]));
    }

    [Fact]
    public void Photo_strip_row_is_the_thumbnail_plus_eight_logical_pixels()
    {
        Assert.Equal(86, ParcelMapPresentation.PhotoStripLogicalHeight());
        Assert.Equal(54, ParcelMapPresentation.PhotoStripLogicalHeight(46));
        Assert.Equal(78, ParcelMapPresentation.PhotoStripLogicalHeight(78, 0));
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(2, 78, false)]
    [InlineData(6, 182, false)]
    [InlineData(12, 182, true)]
    public void Leads_viewport_caps_at_six_rows_and_only_scrolls_past_six(
        int leadCount,
        int expectedHeight,
        bool expectedScroll)
    {
        var height = ParcelMapPresentation.LeadsViewportHeight(leadCount, 26, 26);

        Assert.Equal(expectedHeight, height);
        Assert.Equal(expectedScroll, ParcelMapPresentation.LeadsNeedScroll(leadCount));
    }

    [Fact]
    public void M5_parcel_status_colors_come_from_theme_tokens()
    {
        Assert.Equal(Theme.Success, ParcelColors.For(ParcelStatus.Available));
        Assert.Equal(Theme.Warning, ParcelColors.For(ParcelStatus.Reserved));
        Assert.Equal(Theme.Danger, ParcelColors.For(ParcelStatus.Sold));
        Assert.Equal(Theme.Viewing, ParcelColors.For(ParcelStatus.Leased));
        Assert.Equal(Theme.TextMuted, ParcelColors.For((ParcelStatus)999));
    }
}
