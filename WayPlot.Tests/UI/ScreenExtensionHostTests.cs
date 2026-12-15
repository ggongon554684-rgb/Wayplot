using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Presenters.Shared.MainTransaction;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.DataCollection;
using WayPlot.Views.Shared.MainTransaction;

namespace WayPlot.Tests.UI;

[CollectionDefinition("Screen extensions", DisableParallelization = true)]
public sealed class ScreenExtensionCollection;

/// <summary>
/// S15: every hosted slot renders a fake contribution, hides role-denied contributions, mutes
/// feature-denied contributions with a reason, keeps S14 layout assertions green, and adds no
/// control when the registry is empty. The fakes exist only in these tests.
/// </summary>
[Collection("Screen extensions")]
public sealed class ScreenExtensionHostTests : IDisposable
{
    private const string Reason = ModuleAccess.FeatureDisabledReason;
    private const string ContactSectionTag = "contact-detail-section-extension";
    private const string ParcelSectionTag = "parcel-detail-section-extension";

    public ScreenExtensionHostTests() => ScreenExtensions.Reset();
    public void Dispose() => ScreenExtensions.Reset();

    [Fact]
    public void Contacts_filters_host_renders_hides_mutes_and_leaves_no_gap()
    {
        using var view = new ContactsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ContactsFilters;
        Register(slot, Visible(), () => new FilterContribution("EXT filter", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);

        var screen = Field<object>(view, "screen");
        var panel = (FlowLayoutPanel)screen.GetType()
            .GetProperty("FiltersPanel")!.GetValue(screen)!;
        var button = Button(panel, "EXT filter");
        Assert.True(button.Visible);
        Assert.True(button.Enabled);
        AssertFillsCell(panel, button);

        ReRegister(slot, HiddenByRole(), () => new FilterContribution("EXT filter", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.Agent);
        Assert.DoesNotContain("EXT filter", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));

        ReRegister(slot, MutedByFeature(), () => new FilterContribution("EXT filter", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = Button(panel, "EXT filter");
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, ToolTipText(view, "actionToolTip", muted));
        AssertFillsCell(panel, muted);

        ScreenExtensions.Reset();
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        Assert.DoesNotContain("EXT filter", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));
    }

    [Fact]
    public void Contacts_actions_host_renders_hides_mutes_and_leaves_no_gap()
    {
        using var view = new ContactsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ContactsActions;
        Register(slot, Visible(), () => new ActionContribution("EXT action", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);

        var screen = Field<object>(view, "screen");
        var panel = (FlowLayoutPanel)screen.GetType()
            .GetProperty("ActionsPanel")!.GetValue(screen)!;
        var button = Button(panel, "EXT action");
        Assert.True(button.Visible);
        Assert.True(button.Enabled);
        AssertFillsCell(panel, button);

        ReRegister(slot, HiddenByRole(), () => new ActionContribution("EXT action", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.Agent);
        Assert.DoesNotContain("EXT action", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));

        ReRegister(slot, MutedByFeature(), () => new ActionContribution("EXT action", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = Button(panel, "EXT action");
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, ToolTipText(view, "actionToolTip", muted));
        AssertFillsCell(panel, muted);

        ScreenExtensions.Reset();
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        Assert.DoesNotContain("EXT action", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));
    }

    [Fact]
    public void Contacts_columns_host_renders_hides_mutes_and_restores_the_grid()
    {
        using var view = new ContactsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ContactsColumns;
        Register(slot, Visible(), () => new ColumnContribution("EXT column", 80, _ => "value"));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        view.ShowContacts(BuildPeople(2));

        var grid = FindControls<DataGridView>(view).Single();
        var baselineColumns = grid.Columns.Count;
        Assert.Equal("EXT column", grid.Columns.Cast<DataGridViewColumn>().Single(item => item.HeaderText == "EXT column").HeaderText);

        ReRegister(slot, HiddenByRole(), () => new ColumnContribution("EXT column", 80, _ => "value"));
        view.Presenter = ContactsPresenterFor(Roles.Agent);
        Assert.DoesNotContain(grid.Columns.Cast<DataGridViewColumn>(), item => item.HeaderText == "EXT column");

        ReRegister(slot, MutedByFeature(), () => new ColumnContribution("EXT column", 80, _ => "value"));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = grid.Columns.Cast<DataGridViewColumn>().Single(item => item.HeaderText == "EXT column");
        Assert.Equal(Reason, muted.HeaderCell.ToolTipText);

        ScreenExtensions.Reset();
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        Assert.Equal(baselineColumns - 1, grid.Columns.Count);
    }

    [Fact]
    public void Contact_detail_sections_host_renders_hides_mutes_and_adds_no_empty_row()
    {
        using var view = new ContactsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ContactDetailSections;
        Register(slot, Visible(), () => new SectionContribution(_ => new Panel { Name = "EXT section" }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        PrepareDetail(view);

        var body = Field<TableLayoutPanel>(view, "detailBody");
        var host = FindControls<Control>(view).Single(item => Equals(item.Tag, ContactSectionTag));
        Assert.NotNull(host.Parent);
        Assert.True(host.Enabled);
        Assert.NotNull(FindControls<Control>(host).Single(item => item.Name == "EXT section"));
        AssertFillsCell(body, host);

        ReRegister(slot, HiddenByRole(), () => new SectionContribution(_ => new Panel { Name = "EXT section" }));
        view.Presenter = ContactsPresenterFor(Roles.Agent);
        PrepareDetail(view);
        Assert.DoesNotContain(FindControls<Control>(view), item => Equals(item.Tag, ContactSectionTag));

        ReRegister(slot, MutedByFeature(), () => new SectionContribution(_ => new Panel { Name = "EXT section" }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        PrepareDetail(view);
        var mutedHost = FindControls<Control>(view).Single(item => Equals(item.Tag, ContactSectionTag));
        Assert.NotNull(mutedHost.Parent);
        Assert.False(mutedHost.Enabled);
        Assert.Contains(Reason, FindControls<Label>(mutedHost).Select(item => item.Text));
        Assert.Contains(Reason, ToolTipText(view, "actionToolTip", mutedHost));

        ScreenExtensions.Reset();
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        PrepareDetail(view);
        Assert.DoesNotContain(FindControls<Control>(view), item => Equals(item.Tag, ContactSectionTag));
    }

    [Fact]
    public void Contact_detail_actions_host_renders_hides_mutes_and_adds_no_button()
    {
        using var view = new ContactsView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ContactDetailActions;
        Register(slot, Visible(), () => new ActionContribution("EXT detail action", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        PrepareDetail(view);

        var button = Button(view, "EXT detail action");
        Assert.NotNull(button.Parent);
        Assert.True(button.Enabled);
        AssertFillsCell(button.Parent!, button);

        ReRegister(slot, HiddenByRole(), () => new ActionContribution("EXT detail action", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.Agent);
        PrepareDetail(view);
        Assert.DoesNotContain("EXT detail action", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));

        ReRegister(slot, MutedByFeature(), () => new ActionContribution("EXT detail action", () => { }));
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin, dataCollection: false);
        PrepareDetail(view);
        var muted = Button(view, "EXT detail action");
        Assert.NotNull(muted.Parent);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, ToolTipText(view, "actionToolTip", muted));

        ScreenExtensions.Reset();
        view.Presenter = ContactsPresenterFor(Roles.TenantAdmin);
        PrepareDetail(view);
        Assert.DoesNotContain("EXT detail action", FindControls<System.Windows.Forms.Button>(view).Select(item => item.Text));
    }

    [Fact]
    public void Pipeline_filters_host_renders_hides_mutes_and_restores_the_filter_row()
    {
        using var view = new PipelineSummaryView { Size = new Size(1366, 768) };
        var slot = SlotKeys.PipelineFilters;
        var panel = Field<FlowLayoutPanel>(view, "pnlFilters");
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        var baseline = panel.Controls.Count;
        ScreenExtensions.Reset();

        Register(slot, Visible(), () => new FilterContribution("EXT pipeline filter", () => { }));
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        var button = Button(panel, "EXT pipeline filter");
        Assert.True(button.Visible);
        Assert.True(button.Enabled);
        AssertFillsCell(panel, button);

        ReRegister(slot, HiddenByRole(), () => new FilterContribution("EXT pipeline filter", () => { }));
        view.Presenter = PipelinePresenterFor(Roles.Agent);
        Assert.DoesNotContain("EXT pipeline filter", FindControls<System.Windows.Forms.Button>(panel).Select(item => item.Text));

        ReRegister(slot, MutedByFeature(), () => new FilterContribution("EXT pipeline filter", () => { }));
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = Button(panel, "EXT pipeline filter");
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, ToolTipText(view, "_tooltip", muted));

        ScreenExtensions.Reset();
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        Assert.Equal(baseline, panel.Controls.Count);
    }

    [Fact]
    public void Pipeline_badges_host_renders_hides_mutes_and_keeps_the_22px_pill()
    {
        using var view = new PipelineSummaryView { Size = new Size(1366, 768) };
        var slot = SlotKeys.PipelineCardBadges;
        Register(slot, Visible(), () => new BadgeContribution("Extension", "EXT"));
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        view.ShowSummary(Board());

        var pill = FindControls<StatusPill>(view).First(item => item.AccessibleName == "EXT");
        Assert.True(pill.Visible);
        Assert.True(pill.Enabled);
        Assert.Equal(22, pill.Height);

        ReRegister(slot, HiddenByRole(), () => new BadgeContribution("Extension", "EXT"));
        view.Presenter = PipelinePresenterFor(Roles.Agent);
        view.ShowSummary(Board());
        Assert.DoesNotContain(FindControls<StatusPill>(view), item => item.AccessibleName == "EXT");

        ReRegister(slot, MutedByFeature(), () => new BadgeContribution("Extension", "EXT"));
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin, dataCollection: false);
        view.ShowSummary(Board());
        var muted = FindControls<StatusPill>(view).First(item => item.AccessibleName?.StartsWith("EXT:", StringComparison.Ordinal) == true);
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, muted.AccessibleName);
        Assert.Equal(22, muted.Height);

        ScreenExtensions.Reset();
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        view.ShowSummary(Board());
        Assert.DoesNotContain(FindControls<StatusPill>(view), item => item.AccessibleName == "EXT");
    }

    [Fact]
    public void Pipeline_tiles_host_renders_hides_mutes_and_restores_four_tiles()
    {
        using var view = new PipelineSummaryView { Size = new Size(1366, 768) };
        var slot = SlotKeys.PipelineTiles;
        Register(slot, Visible(), () => new TileContribution("EXT tile", () => "7"));
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        view.ShowSummary(Board());

        var grid = Field<TableLayoutPanel>(view, "tileGrid");
        var tile = FindControls<SummaryTile>(grid).Single(item => item.Name == "extensionTile1");
        Assert.True(tile.Visible);
        Assert.True(tile.Enabled);
        Assert.Equal("7", tile.Value);
        Assert.Equal(96, tile.Height);
        AssertFillsCell(grid, tile);

        ReRegister(slot, HiddenByRole(), () => new TileContribution("EXT tile", () => "7"));
        view.Presenter = PipelinePresenterFor(Roles.Agent);
        view.ShowSummary(Board());
        Assert.Equal(4, FindControls<SummaryTile>(grid).Count());

        ReRegister(slot, MutedByFeature(), () => new TileContribution("EXT tile", () => "7"));
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin, dataCollection: false);
        view.ShowSummary(Board());
        var muted = FindControls<SummaryTile>(grid).Single(item => item.Name == "extensionTile1");
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, muted.AccessibleName);
        Assert.Contains(Reason, muted.Secondary);
        Assert.Equal(96, muted.Height);

        ScreenExtensions.Reset();
        view.Presenter = PipelinePresenterFor(Roles.TenantAdmin);
        view.ShowSummary(Board());
        Assert.Equal(4, FindControls<SummaryTile>(grid).Count());
    }

    [Fact]
    public void Parcel_toolbar_host_renders_hides_mutes_and_passes_the_selected_parcel_id()
    {
        using var view = new ParcelMapView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ParcelMapToolbar;
        Guid clicked = Guid.Empty;
        var parcelId = Guid.NewGuid();
        Register(slot, Visible(), () => new RecordActionContribution("EXT map action", id => clicked = id));
        view.Presenter = ParcelPresenterFor(Roles.TenantAdmin);
        Set(view, "_currentParcelId", parcelId);

        var toolbar = Field<FlowLayoutPanel>(view, "mapToolbar");
        var button = Button(toolbar, "EXT map action");
        Assert.True(button.Visible);
        Assert.True(button.Enabled);
        AssertFillsCell(toolbar, button);
        button.PerformClick();
        Assert.Equal(parcelId, clicked);

        ReRegister(slot, HiddenByRole(), () => new RecordActionContribution("EXT map action", _ => { }));
        view.Presenter = ParcelPresenterFor(Roles.Agent);
        Assert.DoesNotContain("EXT map action", FindControls<System.Windows.Forms.Button>(toolbar).Select(item => item.Text));

        ReRegister(slot, MutedByFeature(), () => new RecordActionContribution("EXT map action", _ => { }));
        view.Presenter = ParcelPresenterFor(Roles.TenantAdmin, dataCollection: false);
        var muted = Button(toolbar, "EXT map action");
        Assert.True(muted.Visible);
        Assert.False(muted.Enabled);
        Assert.Contains(Reason, ToolTipText(view, "_actionToolTip", muted));

        ScreenExtensions.Reset();
        view.Presenter = ParcelPresenterFor(Roles.TenantAdmin);
        Assert.DoesNotContain("EXT map action", FindControls<System.Windows.Forms.Button>(toolbar).Select(item => item.Text));
        Assert.False(toolbar.Visible);
    }

    [Fact]
    public void Parcel_detail_sections_host_renders_hides_mutes_and_restores_seven_rows()
    {
        using var view = new ParcelMapView { Size = new Size(1366, 768) };
        var slot = SlotKeys.ParcelDetailSections;
        Register(slot, Visible(), () => new SectionContribution(_ => new Panel { Name = "EXT parcel section" }));
        view.Presenter = ParcelPresenterFor(Roles.TenantAdmin);
        var parcelId = Guid.NewGuid();
        Set(view, "_currentParcelId", parcelId);
        Invoke(view, "ApplyDetailExtensionSections", parcelId);

        var layout = Field<TableLayoutPanel>(view, "detailsLayout");
        Assert.Equal(8, layout.RowCount);
        var host = FindControls<Control>(view).Single(item => Equals(item.Tag, ParcelSectionTag));
        Assert.NotNull(host.Parent);
        Assert.True(host.Enabled);
        Assert.NotNull(FindControls<Control>(host).Single(item => item.Name == "EXT parcel section"));
        AssertFillsCell(layout, host);

        ReRegister(slot, HiddenByRole(), () => new SectionContribution(_ => new Panel { Name = "EXT parcel section" }));
        view.Presenter = ParcelPresenterFor(Roles.Agent);
        Invoke(view, "ApplyDetailExtensionSections", parcelId);
        Assert.Equal(7, layout.RowCount);
        Assert.DoesNotContain(FindControls<Control>(view), item => Equals(item.Tag, ParcelSectionTag));

        ReRegister(slot, MutedByFeature(), () => new SectionContribution(_ => new Panel { Name = "EXT parcel section" }));
        view.Presenter = ParcelPresenterFor(Roles.TenantAdmin, dataCollection: false);
        Invoke(view, "ApplyDetailExtensionSections", parcelId);
        var mutedHost = FindControls<Control>(view).Single(item => Equals(item.Tag, ParcelSectionTag));
        Assert.NotNull(mutedHost.Parent);
        Assert.False(mutedHost.Enabled);
        Assert.Contains(Reason, FindControls<Label>(mutedHost).Select(item => item.Text));
        Assert.Contains(Reason, ToolTipText(view, "_actionToolTip", mutedHost));

        ScreenExtensions.Reset();
        view.Presenter = ParcelPresenterFor(Roles.TenantAdmin);
        Invoke(view, "ApplyDetailExtensionSections", parcelId);
        Assert.Equal(7, layout.RowCount);
        Assert.DoesNotContain(FindControls<Control>(view), item => Equals(item.Tag, ParcelSectionTag));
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

    private static ContactsPresenter ContactsPresenterFor(string role, bool dataCollection = true)
    {
        var user = new FakeCurrentUser(role, Tier.A);
        return new ContactsPresenter(
            null!, null!, null!, null!, null!, null!, null!, null!,
            user, Features(dataCollection), new TenantAccessPolicy(user), new DefaultPipelineStageProvider());
    }

    private static PipelineSummaryPresenter PipelinePresenterFor(string role, bool dataCollection = true)
    {
        var user = new FakeCurrentUser(role, Tier.A);
        var features = Features(dataCollection);
        // Only CanEditScoringRules and EditUnavailableReason are read here; they touch the user and the
        // plan flags, never the unit of work, so the unused collaborators stay unset.
        var scoringRules = new WayPlot.domain.Services.Staff.BusinessIntelligence.LeadScoringRulesService(
            null!, user, new TenantAccessPolicy(user), null!, features, null!);
        return new PipelineSummaryPresenter(
            null!, null!, null!, null!, null!, scoringRules, user, features);
    }

    private static ParcelMapPresenter ParcelPresenterFor(string role, bool dataCollection = true)
    {
        var user = new FakeCurrentUser(role, Tier.A);
        return new ParcelMapPresenter(
            null!, null!, null!, null!, null!, null!, null!, null!,
            new TenantAccessPolicy(user), user, Features(dataCollection));
    }

    private static FakeTenantFeatures Features(bool dataCollection) =>
        new() { DataCollection = dataCollection };

    private static PipelineBoardDto Board()
    {
        var lead = new LeadCardDto(
            Guid.NewGuid(), Guid.NewGuid(), "Extension lead", Guid.NewGuid(), "Parcel A",
            "Agent One", LeadStage.Contacted, "Contacted", 1, DateTime.UtcNow,
            false, null);
        return new PipelineBoardDto([
            new PipelineColumnDto("contacted", "Contacted", 1, [lead])
        ]);
    }

    private static IReadOnlyList<PeopleListItemDto> BuildPeople(int count) =>
        Enumerable.Range(1, count).Select(index => new PeopleListItemDto(
            PersonKind.Client,
            Guid.NewGuid(),
            $"Client {index}",
            "0917 000 0000",
            $"client{index}@example.test",
            "Agent One",
            1,
            2,
            12500m,
            1,
            Guid.NewGuid(),
            false,
            Guid.NewGuid())).ToList();

    private static void PrepareDetail(ContactsView view)
    {
        var person = BuildPeople(1)[0];
        var contactId = person.ContactId!.Value;
        var contact = new ContactListItem(
            contactId, person.Name, person.Phone, person.Email,
            LeadSource.Referral, ContactType.Client, true, true);
        var deal = new DealSummaryDto(
            Guid.NewGuid(), contactId, Guid.NewGuid(), "Parcel A", null, DealStatus.Current,
            100000m, 40000m, 0m, 60000m, 40m, DateTime.Today.AddDays(7), 5000m,
            0m, 0, 8, 12, 2m, false, "Agent One", null, null, null, null);
        var lead = new ContactLeadCardDto(
            Guid.NewGuid(), Guid.NewGuid(), "Parcel B", LeadStage.Contacted,
            "Contacted", "Agent One", DateTime.UtcNow);

        Set(view, "_selectedPerson", person);
        Set(view, "_selectedPersonId", person.Id);
        Set(view, "_selectedContactId", contactId);
        Set(view, "_selectedContact", contact);
        Set(view, "_detailDeals", new[] { deal });
        Set(view, "_detailLeads", new[] { lead });
        Set(view, "_detailParcels", Array.Empty<ParcelDto>());

        Invoke(view, "ClearDetailContent");
        Invoke(view, "AddContactDetailsSection", person, contact);
        Invoke(view, "AddMoneyBlocks", (object)new[] { deal });
        Invoke(view, "AddLeadHistorySection", (object?)null);
        Invoke(view, "AddParcelsSection", (object?)null);
        Invoke(view, "AddDetailExtensionSections", contactId);
        Invoke(view, "BuildDetailActions", person);
    }

    private static System.Windows.Forms.Button Button(Control root, string text) =>
        FindControls<System.Windows.Forms.Button>(root).Single(item => item.Text == text);

    private static string ToolTipText(object view, string toolTipField, Control control)
    {
        var toolTip = (ToolTip)Field<object>(view, toolTipField);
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

    private static void Set(object target, string field, object? value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(target, value);

    private static object? Invoke(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(target, args);
}
