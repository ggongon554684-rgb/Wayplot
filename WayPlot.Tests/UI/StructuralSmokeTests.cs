using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.Shell;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Maps;
using WayPlot.Views.Admin.Admin;
using WayPlot.Views.Auth;
using WayPlot.Views.Public.Registration;
using WayPlot.Views.Shared.BusinessIntelligence;
using WayPlot.Views.Shared.Campaigns;
using WayPlot.Views.Shared.Common;
using WayPlot.Views.Shared.DataCollection;
using WayPlot.Views.Shared.DealsPayments;
using WayPlot.Views.Shared.MainTransaction;
using WayPlot.Views.Shell;
using WayPlot.Views.SuperAdmin.AdminPanel;

namespace WayPlot.Tests.UI;

/// <summary>
/// S17: cheap structural smoke tests for every registered screen and every concrete dialog. No
/// rendering, no DPI simulation and no PNGs (S16). These replace the one-off DesignerScaleTests.
/// </summary>
public sealed class StructuralSmokeTests
{
    private static readonly Lazy<IReadOnlyList<(string Key, Func<Control> Factory)>> Screens =
        new(BuildScreens);

    private static readonly Lazy<IReadOnlyList<Type>> Dialogs = new(BuildDialogs);

    public static IEnumerable<object[]> ScreenCases() =>
        Screens.Value.Select(item => new object[] { item.Key, item.Factory });

    public static IEnumerable<object[]> DialogCases() =>
        Dialogs.Value.Select(type => new object[] { type.FullName ?? type.Name, type });

    [Theory]
    [MemberData(nameof(ScreenCases))]
    public void Registered_screen_passes_structural_smoke_checks(string key, Func<Control> factory)
    {
        AssertSmoke($"screen:{key}", factory);
    }

    [Theory]
    [MemberData(nameof(DialogCases))]
    public void Dialog_passes_structural_smoke_checks(string name, Type type)
    {
        AssertSmoke($"dialog:{name}", () => (Control)Construct(type));
    }

    [Fact]
    public void Smoke_coverage_includes_every_registered_module_and_expected_dialogs()
    {
        var keys = Screens.Value.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var expected in new[] { "parcel-map", "contacts", "pipeline-summary", "deals",
                     "commissions", "intelligence", "branches", "team", "review", "admin-panel" })
            Assert.Contains(expected, keys);

        var names = Dialogs.Value.Select(type => type.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var expected in new[] { "LoginForm", "RegisterBusinessDialog", "ApproveRegistrationDialog",
                     "SubscriptionDialog", "PlanDialog", "CredentialsDialog", "BranchNameDialog", "TransferParcelBranchDialog", "AddLeadDialog", "ContactDialog",
                     "ContactImportDialog", "DocumentsDialog", "PipelineStagesDialog", "CommissionRulesDialog",
                     "CompanyProfileDialog", "TerminateDealDialog", "ChangePriceDialog", "ConfirmClosedDialog",
                     "AttachLeadDialog", "CreateDealDialog", "LandownerPayoutsDialog", "LeadFileDialog",
                     "LogInteractionDialog", "OwnerDialog", "ParcelDialog", "MoveStageDialog",
                     "PhotoViewerDialog", "RecordLandownerPayoutDialog", "ReassignDialog", "RecordPaymentDialog",
                     "ReturnPaymentDialog", "SwitchLotDialog", "ServiceCaseDialog",
                     "ConfirmationDialog", "ReasonDialog" })
            Assert.Contains(expected, names);
    }

    [Fact]
    public void Service_case_dialog_has_selected_defaults_and_a_content_sized_form()
    {
        using var dialog = new ServiceCaseDialog();
        var controls = Descendants(dialog).ToList();
        var kind = Assert.Single(controls.OfType<ComboBox>(), item => item.Name == "cboKind");
        var channel = Assert.Single(controls.OfType<ComboBox>(), item => item.Name == "cboChannel");
        var layout = Assert.Single(controls.OfType<TableLayoutPanel>(), item => item.Name == "layout");

        Assert.True(kind.SelectedIndex >= 0);
        Assert.True(channel.SelectedIndex >= 0);
        Assert.True(layout.AutoSize);
        Assert.Equal(DockStyle.Top, layout.Dock);
        dialog.PerformLayout();
        Assert.True(layout.Height > 320, $"case dialog field stack was only {layout.Height}px tall");
    }

    [Fact]
    public void Service_case_card_grows_to_show_its_summary_and_resolution()
    {
        using var view = new ContactsView();
        var serviceCase = new ServiceCaseListItem(
            Guid.NewGuid(), ServiceCaseKind.Complaint, ServiceCaseStatus.Resolved,
            Guid.NewGuid(), "Customer", null, null, null, null, null, null,
            InteractionChannel.Call, DateTime.UtcNow, 2,
            "The customer could not reach the office.", "They called twice.",
            null, Guid.NewGuid(), null, null, "The agent called the customer back.",
            DateTime.UtcNow, Guid.NewGuid(), 1);
        var method = typeof(ContactsView).GetMethod("CreateServiceCaseCard",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        using var card = Assert.IsType<Card>(method.Invoke(view, [serviceCase]));
        card.Width = 420;
        card.PerformLayout();

        Assert.True(card.Content.AutoSize);
        Assert.Equal(DockStyle.Top, card.Content.Dock);
        Assert.True(card.Content.Height > 100, $"case card content was only {card.Content.Height}px tall");
        Assert.True(card.Height > 140, $"case card was only {card.Height}px tall");
    }

    [Fact]
    public void Campaign_filter_separates_active_finished_cancelled_and_archived_rows()
    {
        using var view = new CampaignsView();
        var controls = Descendants(view).ToList();
        var filter = Assert.Single(controls.OfType<ComboBox>(), item => item.Name == "_filterCombo");
        var matches = typeof(CampaignsView).GetMethod(
            "MatchesSelectedFilter", BindingFlags.Instance | BindingFlags.NonPublic)!;

        bool IsVisible(int index, CampaignListItem row)
        {
            filter.SelectedIndex = index;
            return (bool)matches.Invoke(view, [row])!;
        }

        var draft = CampaignRow(CampaignStatus.Draft);
        var sent = CampaignRow(CampaignStatus.Sent);
        var cancelled = CampaignRow(CampaignStatus.Cancelled);
        var archived = CampaignRow(CampaignStatus.Sent, isArchived: true);

        Assert.True(IsVisible(0, draft));
        Assert.False(IsVisible(0, sent));
        Assert.True(IsVisible(1, sent));
        Assert.True(IsVisible(2, cancelled));
        Assert.True(IsVisible(3, archived));
        Assert.False(IsVisible(1, archived));
    }

    [Fact]
    public void Primary_actions_use_the_navy_button_palette()
    {
        using var button = new StyledButton { Kind = ButtonKind.Primary };

        Assert.Equal(Theme.Navy, button.BackColor);
        Assert.Equal(Theme.Navy, button.FlatAppearance.BorderColor);
        Assert.Equal(Theme.SidebarActive, button.FlatAppearance.MouseOverBackColor);

        var palette = (Color[])typeof(BiChartControl)
            .GetField("Palette", BindingFlags.Static | BindingFlags.NonPublic)!
            .GetValue(null)!;
        Assert.Equal(palette.Length, palette.Distinct().Count());
    }

    [Fact]
    public void Team_admin_reassignment_actions_use_navy_primary_buttons()
    {
        using var view = new TeamAdminView();
        var buttons = Descendants(view).OfType<StyledButton>().ToList();
        var selected = Assert.Single(buttons, button => button.Text == "Reassign selected record");
        var all = Assert.Single(buttons, button => button.Text == "Reassign all from Agent");

        Assert.Equal(Theme.Navy, selected.BackColor);
        Assert.Equal(Theme.Navy, all.BackColor);
    }

    [Fact]
    public void Customer_satisfaction_is_a_donut_in_the_chart_grid_with_clickable_case_categories()
    {
        var caseChart = new BiChart(
            "service-cases", "Customer satisfaction", "Cases and resolution rate.",
            BiChartKind.StackedColumn, ["Inquiry", "Complaint", "Feedback"],
            [
                new BiSeries("Open", [1m, 0m, 0m]),
                new BiSeries("In review", [0m, 1m, 0m]),
                new BiSeries("Resolved", [0m, 1m, 3m])
            ],
            IsMoney: false);
        var snapshot = new BiSnapshot(
            BiFilter.Default, "Dashboard loaded.", [], [], [caseChart], [], []);
        using var view = new BusinessIntelligenceView();
        view.ShowDashboard(snapshot);

        var chartControl = Assert.Single(Descendants(view).OfType<BiChartControl>());
        Assert.Equal(BiChartKind.Donut, chartControl.Chart!.Kind);
        Assert.Equal([1m, 2m, 3m], chartControl.Chart.Series[0].Values);

        var host = (TableLayoutPanel)typeof(BusinessIntelligenceView)
            .GetField("_chartsHost", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(view)!;
        var card = Assert.IsType<Card>(chartControl.Parent!.Parent);
        Assert.Equal(1, host.GetColumnSpan(card));
        Assert.Equal(SizeType.Absolute, host.RowStyles[0].SizeType);
        Assert.InRange(host.RowStyles[0].Height, 200f, 300f);
        Assert.Equal(0, BiChartControl.DonutSliceAt(
            new Point(125, 100), new PointF(100, 100), 50, 0, [1m, 1m, 1m]));
    }

    private static void AssertSmoke(string name, Func<Control> factory)
    {
        Control control;
        try
        {
            control = factory();
        }
        catch (Exception ex)
        {
            throw new Xunit.Sdk.XunitException($"{name}: construction threw {ex.GetType().Name}: {ex.Message}");
        }
        using (control)
        {
            Assert.True(control.Controls.Count > 0, $"{name}: no child control - root layout may never be attached");
            if (control is ContainerControl container && container.AutoScaleMode == AutoScaleMode.Dpi)
                Assert.Equal(new SizeF(96F, 96F), container.AutoScaleDimensions);

            foreach (var leaf in Descendants(control))
            {
                var collapsed = leaf.Size == new Size(150, 150)
                    && leaf.Dock == DockStyle.None
                    && leaf.Anchor == (AnchorStyles.Top | AnchorStyles.Left);
                Assert.False(collapsed,
                    $"{name}: {leaf.GetType().Name} '{leaf.Name}' is left at 150x150 with default Dock/Anchor");
            }

            control.Size = new Size(1100, 700);
            control.PerformLayout();
            foreach (Control child in control.Controls)
            {
                Assert.InRange(child.Left, -1, control.ClientSize.Width + 1);
                Assert.InRange(child.Right, -1, control.ClientSize.Width + 1);
            }
        }
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child))
                yield return nested;
        }
    }

    private static CampaignListItem CampaignRow(CampaignStatus status, bool isArchived = false) =>
        new(Guid.NewGuid(), "Campaign", null, CampaignChannel.Sms, status, 0,
            DateTime.UtcNow, DateTime.UtcNow, null, null,
            isArchived ? "Archived" : status.ToString(), 1,
            false, false, false, false, false, isArchived, false);

    private static IReadOnlyList<(string Key, Func<Control> Factory)> BuildScreens()
    {
        var services = BuildServices();
        return AppModules.Build(services, MapTileOptions.Default)
            .Select(module => (module.Key, (Func<Control>)module.Factory))
            .ToList();
    }

    private static IReadOnlyList<Type> BuildDialogs() =>
        typeof(AppModules).Assembly.GetTypes()
            .Where(type => typeof(Form).IsAssignableFrom(type)
                && type.IsPublic
                && !type.IsAbstract
                && !type.ContainsGenericParameters
                && type != typeof(MainShell))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();

    private static object Construct(Type type)
    {
        var constructor = type.GetConstructors()
            .OrderBy(info => info.GetParameters().Length)
            .First();
        var arguments = constructor.GetParameters().Select(DefaultArgument).ToArray();
        try
        {
            return constructor.Invoke(arguments);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    private static object? DefaultArgument(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue) return parameter.DefaultValue;
        var type = parameter.ParameterType;
        if (type == typeof(string)) return string.Empty;
        if (type.IsValueType) return Activator.CreateInstance(type);
        if (TryCreateEmptyCollection(type, out var empty)) return empty;
        if (type.IsInterface || type.IsAbstract || typeof(Delegate).IsAssignableFrom(type)) return null;
        var instance = RuntimeHelpers.GetUninitializedObject(type);
        FillCollections(instance);
        return instance;
    }

    /// <summary>
    /// Fake DTOs/records created without running their constructor still need non-null collection
    /// properties; dialog constructors enumerate them while building their rows.
    /// </summary>
    private static void FillCollections(object instance)
    {
        foreach (var property in instance.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanWrite || property.GetIndexParameters().Length != 0) continue;
            if (!TryCreateEmptyCollection(property.PropertyType, out var empty)) continue;
            try { property.SetValue(instance, empty); }
            catch (ArgumentException) { /* incompatible collection shape; leave the default */ }
        }
    }

    private static bool TryCreateEmptyCollection(Type type, out object? empty)
    {
        if (type == typeof(string))
        {
            empty = null;
            return false;
        }
        if (type.IsArray)
        {
            empty = Array.CreateInstance(type.GetElementType()!, 0);
            return true;
        }
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            var arguments = type.GetGenericArguments();
            if ((definition == typeof(IReadOnlyList<>) || definition == typeof(IReadOnlyCollection<>)
                 || definition == typeof(IEnumerable<>) || definition == typeof(IList<>)
                 || definition == typeof(List<>) || definition == typeof(ICollection<>))
                && arguments.Length == 1)
            {
                empty = Array.CreateInstance(arguments[0], 0);
                return true;
            }
            if ((definition == typeof(IReadOnlyDictionary<,>) || definition == typeof(IDictionary<,>)
                 || definition == typeof(Dictionary<,>)) && arguments.Length == 2)
            {
                empty = Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(arguments));
                return true;
            }
        }
        empty = null;
        return false;
    }

    private static IServiceProvider BuildServices()
    {
        var user = new FakeCurrentUser(Roles.TenantAdmin, Tier.A);
        var features = new FakeTenantFeatures();
        var access = new TenantAccessPolicy(user);
        var services = new Dictionary<Type, object>
        {
            [typeof(ICurrentUser)] = user,
            [typeof(ITenantFeatures)] = features,
            [typeof(TenantAccessPolicy)] = access,
            [typeof(IPipelineStageProvider)] = new DefaultPipelineStageProvider(),
            // These two answer CanEdit straight into a screen's toolbar while the screen is constructed,
            // so they need their real collaborators rather than an uninitialized instance.
            [typeof(WayPlot.domain.Services.Staff.Actions.ActionRulesService)] =
                new WayPlot.domain.Services.Staff.Actions.ActionRulesService(null!, user, access, null!, features, null!),
            [typeof(WayPlot.domain.Services.Staff.BusinessIntelligence.LeadScoringRulesService)] =
                new WayPlot.domain.Services.Staff.BusinessIntelligence.LeadScoringRulesService(null!, user, access, null!, features, null!),
            [typeof(BranchService)] =
                new BranchService(null!, user, access, features, null!, null!)
        };
        foreach (var type in new[]
        {
            typeof(ParcelService), typeof(ParcelAdminService), typeof(LeadService), typeof(ContactService),
            typeof(InteractionService), typeof(ParcelPhotoService), typeof(DocumentService),
            typeof(ServiceCaseService),
            typeof(ContactImportService), typeof(StaffService), typeof(DealService),
            typeof(PipelineConfigService), typeof(LandownerPayoutService), typeof(CommissionService),
            typeof(CompanyProfileService), typeof(BusinessIntelligenceService),
            typeof(WayPlot.domain.Services.Staff.Actions.ActionInboxService),
            typeof(WayPlot.domain.Services.Staff.Campaigns.CampaignService),
            typeof(WayPlot.domain.Services.Staff.Campaigns.MessageService),
            typeof(WayPlot.domain.Services.Staff.Campaigns.CampaignScoringRules),
            typeof(PlatformAdminService)
        })
            services[type] = RuntimeHelpers.GetUninitializedObject(type);
        // Presenters resolve the interfaces, so the same stand-in answers both names.
        services[typeof(IParcelService)] = services[typeof(ParcelService)];
        services[typeof(IParcelAdminService)] = services[typeof(ParcelAdminService)];
        services[typeof(IContactService)] = services[typeof(ContactService)];
        services[typeof(ILeadService)] = services[typeof(LeadService)];
        services[typeof(IPipelineConfigService)] = services[typeof(PipelineConfigService)];
        services[typeof(WayPlot.domain.Services.Staff.BusinessIntelligence.ILeadScoringRulesService)] =
            services[typeof(WayPlot.domain.Services.Staff.BusinessIntelligence.LeadScoringRulesService)];
        services[typeof(IInteractionService)] = services[typeof(InteractionService)];
        services[typeof(IServiceCaseService)] = services[typeof(ServiceCaseService)];
        services[typeof(IDealService)] = services[typeof(DealService)];
        services[typeof(ICommissionService)] = services[typeof(CommissionService)];
        services[typeof(ILandownerPayoutService)] = services[typeof(LandownerPayoutService)];
        services[typeof(IDocumentService)] = services[typeof(DocumentService)];
        services[typeof(IStaffService)] = services[typeof(StaffService)];
        services[typeof(IBranchService)] = services[typeof(BranchService)];
        services[typeof(ICompanyProfileService)] = services[typeof(CompanyProfileService)];
        services[typeof(IBusinessIntelligenceService)] = services[typeof(BusinessIntelligenceService)];
        services[typeof(WayPlot.domain.Services.Staff.Actions.IActionInboxService)] =
            services[typeof(WayPlot.domain.Services.Staff.Actions.ActionInboxService)];
        services[typeof(WayPlot.domain.Services.Staff.Actions.IActionRulesService)] =
            services[typeof(WayPlot.domain.Services.Staff.Actions.ActionRulesService)];
        services[typeof(WayPlot.domain.Services.Staff.Campaigns.IMessageService)] =
            services[typeof(WayPlot.domain.Services.Staff.Campaigns.MessageService)];
        services[typeof(WayPlot.domain.Services.Staff.Campaigns.ICampaignService)] =
            services[typeof(WayPlot.domain.Services.Staff.Campaigns.CampaignService)];
        services[typeof(IParcelPhotoService)] = services[typeof(ParcelPhotoService)];
        services[typeof(IPlatformAdminService)] = services[typeof(PlatformAdminService)];
        return new DictionaryServices(services);
    }

    private sealed class DictionaryServices(IReadOnlyDictionary<Type, object> values) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            values.TryGetValue(serviceType, out var value) ? value : null;
    }
}
