using System.Reflection;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Tests.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;
using WayPlot.Views.Shared.DataCollection;

namespace WayPlot.Tests.DataCollection;

/// <summary>
/// M3 headless rules: bento shell shape, S6 hidden-versus-muted presentation, the Contacts-only
/// width clamp, and the list/summary behaviour that must survive the restyle.
/// </summary>
public sealed class ContactsM3Tests
{
    [Fact]
    public void Contacts_detail_width_uses_its_own_file_and_keeps_the_original_clamp()
    {
        Assert.Equal("contacts-detail.settings", ContactsDetailPresentation.SettingsFileName);
        Assert.Equal(380, ContactsDetailPresentation.DefaultWidth);

        Assert.Equal(0, ContactsDetailPresentation.ClampWidth(700, 330, 420, 380));
        Assert.Equal(330, ContactsDetailPresentation.ClampWidth(800, 330, 420, 100));
        Assert.Equal(380, ContactsDetailPresentation.ClampWidth(1000, 330, 420, 380));
        Assert.Equal(580, ContactsDetailPresentation.ClampWidth(1000, 330, 420, 900));

        var path = (string)typeof(ContactsView)
            .GetField("DetailWidthPath", BindingFlags.Static | BindingFlags.NonPublic)!
            .GetValue(null)!;
        Assert.EndsWith(Path.Combine("WayPlot", "contacts-detail.settings"), path);
    }

    [Fact]
    public void Role_denied_detail_actions_are_hidden_but_state_denials_stay_muted()
    {
        var hidden = ContactDetailPresentation.ActionVisibility(false, true, null, false, true);
        Assert.False(hidden.Visible);
        Assert.False(hidden.Enabled);
        Assert.Null(hidden.Reason);

        var readOnly = ContactDetailPresentation.ActionVisibility(true, true, null, true, true);
        Assert.True(readOnly.Visible);
        Assert.False(readOnly.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, readOnly.Reason);

        var unavailable = ContactDetailPresentation.ActionVisibility(true, false, "Unavailable here.", false, false);
        Assert.True(unavailable.Visible);
        Assert.False(unavailable.Enabled);
        Assert.Equal("Unavailable here.", unavailable.Reason);
    }

    [Fact]
    public void Contacts_view_has_no_duplicate_in_screen_title()
    {
        using var view = new ContactsView();
        var labels = FindControls<Label>(view);
        Assert.DoesNotContain(labels, label => label.Text == "Contacts");
        Assert.Equal("Contacts", view.Title);
        // P1.3: the filter card has no heading label; the row-count caption lives on the list card.
        Assert.DoesNotContain("Filters", FindControls<Label>(view).Select(label => label.Text));
        Assert.False(string.IsNullOrWhiteSpace(view.SubtitleTextForTest()));
        Assert.Equal("listBody", Control<Label>(view, "listSubtitle").Parent!.Name);
    }

    [Fact]
    public void ShowContacts_keeps_the_summary_and_row_count()
    {
        using var view = new ContactsView();
        var people = BuildPeople(24);

        view.ShowContacts(people);

        var grid = FindControls<DataGridView>(view).Single();
        Assert.Equal(24, grid.RowCount);
        Assert.Equal("24 people", view.SubtitleTextForTest());
    }

    [Fact]
    public void Agent_hides_the_agent_filter_but_keeps_import_and_allowed_actions()
    {
        using var view = new ContactsView();
        view.Presenter = Presenter(Roles.Agent, Tier.A);
        view.ShowContacts(BuildPeople(1));
        PrepareDetail(view, Roles.Agent);

        var combo = FindControls<ComboBox>(view).Single();
        Assert.False(combo.Visible);
        var import = ButtonText(view, "Import CSV");
        Assert.True(import.Visible);
        Assert.True(import.Enabled);
        Assert.True(ButtonText(view, "New contact").Visible);
        Assert.True(ButtonText(view, "New contact").Enabled);
        Assert.False(HasButton(view, "Archive contact"));
        Assert.True(HasButton(view, "Documents"));
        Assert.Equal("Documents — Parcel A", ToolTipText(view, ButtonText(view, "Documents")));
        Assert.True(HasButton(view, "Record payment"));
        Assert.Equal("Record payment — Parcel A", ToolTipText(view, ButtonText(view, "Record payment")));
        Assert.False(HasButton(view, "Cancel deal"));
    }

    [Fact]
    public void Import_csv_is_hidden_only_when_the_presenter_denies_it()
    {
        using var view = new ContactsView();
        var user = new UserWithoutStaffId(Roles.Agent);
        var presenter = new ContactsPresenter(
            null!, null!, null!, null!, null!, null!, null!, null!,
            user, new FakeTenantFeatures(), new TenantAccessPolicy(user), new DefaultPipelineStageProvider());
        view.Presenter = presenter;

        Assert.False(presenter.CanImport);
        Assert.False(ButtonText(view, "Import CSV").Visible);
    }

    [Fact]
    public void Tenant_admin_shows_admin_actions_but_not_role_denied_documents()
    {
        using var view = new ContactsView();
        view.Presenter = Presenter(Roles.TenantAdmin, Tier.A);
        view.ShowContacts(BuildPeople(1));
        PrepareDetail(view, Roles.TenantAdmin);

        var combo = FindControls<ComboBox>(view).Single();
        Assert.True(combo.Visible);
        // Capturing and importing contacts is Agent work, so the Tenant Admin is not offered it.
        Assert.False(ButtonText(view, "Import CSV").Visible);
        Assert.True(HasButton(view, "Archive contact"));
        Assert.False(HasButton(view, "Documents"));
        Assert.True(HasButton(view, "Cancel deal"));
        Assert.Equal("Cancel deal — Parcel A", ToolTipText(view, ButtonText(view, "Cancel deal")));
    }

    [Fact]
    public void Read_only_subscription_keeps_capture_controls_visible_but_muted()
    {
        using var view = new ContactsView();
        view.Presenter = Presenter(Roles.Agent, Tier.A, readOnly: true);

        var newContact = ButtonText(view, "New contact");
        var import = ButtonText(view, "Import CSV");
        Assert.True(newContact.Visible);
        Assert.False(newContact.Enabled);
        Assert.True(import.Visible);
        Assert.False(import.Enabled);
    }

    private static ContactsPresenter Presenter(string role, Tier? tier, bool readOnly = false)
    {
        var user = new FakeCurrentUser(role, tier, readOnly);
        return new ContactsPresenter(
            null!, null!, null!, null!, null!, null!, null!, null!,
            user, new FakeTenantFeatures(), new TenantAccessPolicy(user), new DefaultPipelineStageProvider());
    }

    private static IReadOnlyList<PeopleListItemDto> BuildPeople(int count) =>
        Enumerable.Range(1, count).Select(index => new PeopleListItemDto(
            PersonKind.Client,
            Guid.NewGuid(),
            $"Client {index} with a deliberately long name",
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

    private static void PrepareDetail(ContactsView view, string role)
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

        Control(view, "lblDetailName").Text = person.Name;
        var badge = Control<AvatarBadge>(view, "avatarBadge");
        badge.PersonName = person.Name;
        Control<StatusPill>(view, "clientTagPill").Visible = person.Kind == PersonKind.Client;

        Invoke(view, "ClearDetailContent");
        Invoke(view, "AddContactDetailsSection", person, contact);
        Invoke(view, "AddMoneyBlocks", (object)new[] { deal });
        Invoke(view, "AddLeadHistorySection", (object?)null);
        Invoke(view, "AddParcelsSection", (object?)null);
        Invoke(view, "BuildDetailActions", person);
        _ = role;
    }

    private static System.Windows.Forms.Button ButtonText(Control root, string text) =>
        FindControls<System.Windows.Forms.Button>(root).Single(button => button.Text == text);

    private static bool HasButton(Control root, string text) =>
        FindControls<System.Windows.Forms.Button>(root).Any(button => button.Text == text);

    private static string ToolTipText(ContactsView view, System.Windows.Forms.Button button)
    {
        var toolTip = (ToolTip)typeof(ContactsView)
            .GetField("actionToolTip", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(view)!;
        return toolTip.GetToolTip(button) ?? string.Empty;
    }

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match) yield return match;
            foreach (var nested in FindControls<T>(child)) yield return nested;
        }
    }

    private static T Control<T>(Control root, string name) where T : Control =>
        (T)FindControls<Control>(root).Single(control => control.Name == name);

    private static Control Control(Control root, string name) => Control<Control>(root, name);

    private static void Set(object target, string field, object? value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(target, value);

    private static object? Invoke(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(target, args);

    private sealed class UserWithoutStaffId(string role) : ICurrentUser
    {
        public Guid? UserId => null;
        public string UserName => "no-staff.user";
        public Guid? TenantId => Guid.NewGuid();
        public Guid? BranchId => null;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.A;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }
}

internal static class ContactsM3TestExtensions
{
    internal static string SubtitleTextForTest(this ContactsView view)
    {
        var field = typeof(ContactsView).GetField("screen", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var screen = (ListScreenLayout)field.GetValue(view)!;
        return screen.Subtitle;
    }
}
