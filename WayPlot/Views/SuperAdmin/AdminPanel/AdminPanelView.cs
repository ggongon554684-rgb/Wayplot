using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Services.SuperAdmin;
using WayPlot.UI;
using WayPlot.domain.Contracts.SuperAdmin;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.SuperAdmin.AdminPanel;

/// <summary>
/// The Super Admin's Admin Panel. Five sections over Master data only: overview, registrations,
/// tenants, subscriptions and plans. Every call goes through the API. The KPI tiles and graph
/// bars use the same filter logic as the filter fields.
/// </summary>
public partial class AdminPanelView : UserControl
{
    private const string FilterActive = "active";
    private const string FilterExpiring = "expiring";
    private const string FilterSuspended = "suspended";
    private const string FilterExpired = "expired";
    private const string FilterReplaced = "replaced";
    private const string FilterNone = "none";
    private const string FilterBehindSchema = "behind";

    private IPlatformAdminService? _service;
    private IReadOnlyList<TenantRegistrationListItem> _registrations = [];
    private IReadOnlyList<TenantSubscriptionRow> _tenants = [];
    private IReadOnlyList<PlanListItem> _plans = [];
    private PlatformOverview? _overview;
    private bool _updatingFilters;

    public AdminPanelView()
    {
        InitializeComponent();
        AddColumns();
        ApplyTheme();
        PopulateStaticFilters();
        WireEvents();
        UpdateSectionButtons();
        UpdateActions();
    }

    /// <summary>The Admin Panel always talks to WayPlot.api; there is no direct-database mode.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IPlatformAdminService? Service
    {
        get => _service;
        set
        {
            _service = value;
            UpdateActions();
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode || _service is null) return;
        AsyncUiEvent.Run(this, () => RefreshAsync(), "The Admin Panel could not be loaded.");
    }

    private void WireEvents()
    {
        btnRefresh.Click += (_, _) => AsyncUiEvent.Run(this, () => RefreshAsync(), "Could not refresh the Admin Panel.");
        btnViewRegistration.Click += (_, _) => AsyncUiEvent.Run(this, ViewRegistrationAsync, "Could not load the registration details.");
        btnApprove.Click += (_, _) => AsyncUiEvent.Run(this, ApproveAsync, "Could not approve the registration.");
        btnReject.Click += (_, _) => AsyncUiEvent.Run(this, RejectAsync, "Could not reject the registration.");
        btnRetry.Click += (_, _) => AsyncUiEvent.Run(this, RetryAsync, "Could not retry provisioning.");
        btnRenew.Click += (_, _) => AsyncUiEvent.Run(this, RenewAsync, "Could not renew the subscription.");
        btnChangePlan.Click += (_, _) => AsyncUiEvent.Run(this, ChangePlanAsync, "Could not change the plan.");
        btnSuspend.Click += (_, _) => AsyncUiEvent.Run(this, SuspendAsync, "Could not suspend the tenant.");
        btnReactivate.Click += (_, _) => AsyncUiEvent.Run(this, ReactivateAsync, "Could not reactivate the tenant.");
        btnResetPassword.Click += (_, _) => AsyncUiEvent.Run(this, ResetPasswordAsync, "Could not reset the password.");
        btnNewPlan.Click += (_, _) => AsyncUiEvent.Run(this, NewPlanAsync, "Could not create the plan.");
        btnEditPlan.Click += (_, _) => AsyncUiEvent.Run(this, EditPlanAsync, "Could not save the plan.");
        btnTogglePlan.Click += (_, _) => AsyncUiEvent.Run(this, TogglePlanAsync, "Could not change the plan.");

        btnNavOverview.Click += (_, _) => SelectTab(tabOverview);
        btnNavRegistrations.Click += (_, _) => SelectTab(tabRegistrations);
        btnNavTenants.Click += (_, _) => SelectTab(tabTenants);
        btnNavSubscriptions.Click += (_, _) => SelectTab(tabSubscriptions);
        btnNavPlans.Click += (_, _) => SelectTab(tabPlans);

        txtRegistrationSearch.TextChanged += (_, _) => ApplyRegistrationFilter();
        cboRegistrationStatus.SelectedIndexChanged += (_, _) => ApplyRegistrationFilter();
        cboRegistrationPlan.SelectedIndexChanged += (_, _) => ApplyRegistrationFilter();

        txtTenantSearch.TextChanged += (_, _) => ApplyTenantFilter();
        cboTenantStatus.SelectedIndexChanged += (_, _) => ApplyTenantFilter();
        cboTenantTier.SelectedIndexChanged += (_, _) => ApplyTenantFilter();
        cboTenantPlan.SelectedIndexChanged += (_, _) => ApplyTenantFilter();
        cboTenantSchema.SelectedIndexChanged += (_, _) => ApplyTenantFilter();

        txtSubscriptionSearch.TextChanged += (_, _) => ApplySubscriptionFilter();
        cboSubscriptionStatus.SelectedIndexChanged += (_, _) => ApplySubscriptionFilter();
        cboSubscriptionTier.SelectedIndexChanged += (_, _) => ApplySubscriptionFilter();
        cboSubscriptionPlan.SelectedIndexChanged += (_, _) => ApplySubscriptionFilter();

        gridRegistrations.SelectionChanged += (_, _) => UpdateActions();
        gridRegistrations.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                AsyncUiEvent.Run(this, ViewRegistrationAsync, "Could not load the registration details.");
        };
        gridTenants.SelectionChanged += (_, _) => UpdateActions();
        gridSubscriptions.SelectionChanged += (_, _) => UpdateActions();
        gridPlans.SelectionChanged += (_, _) => UpdateActions();
        tabs.SelectedIndexChanged += (_, _) =>
        {
            UpdateSectionButtons();
            UpdateActions();
        };
    }

    private void AddColumns()
    {
        AddTextColumn(gridRegistrations, "Business", 3);
        AddTextColumn(gridRegistrations, "Contact", 2);
        AddTextColumn(gridRegistrations, "Email", 3);
        AddTextColumn(gridRegistrations, "Phone", 2);
        AddTextColumn(gridRegistrations, "Plan", 2);
        AddTextColumn(gridRegistrations, "Payment reference", 2);
        AddTextColumn(gridRegistrations, "Picture", 1);
        AddTextColumn(gridRegistrations, "Status", 2);
        AddTextColumn(gridRegistrations, "Submitted", 2);
        AddTextColumn(gridRegistrations, "Note", 2);

        AddTextColumn(gridTenants, "Tenant", 3);
        AddTextColumn(gridTenants, "Plan", 2);
        AddTextColumn(gridTenants, "Tier", 1);
        AddTextColumn(gridTenants, "Tenant status", 1);
        // The applied tenant migration count the Master row already holds; read-only.
        AddTextColumn(gridTenants, "Schema version", 1, rightAlign: true);

        AddTextColumn(gridSubscriptions, "Tenant", 3);
        AddTextColumn(gridSubscriptions, "Plan", 2);
        AddTextColumn(gridSubscriptions, "Tier", 1);
        AddTextColumn(gridSubscriptions, "Subscription", 2);
        AddTextColumn(gridSubscriptions, "Paid until", 2);
        AddTextColumn(gridSubscriptions, "Days left", 1, rightAlign: true);
        AddTextColumn(gridSubscriptions, "Monthly price", 2, rightAlign: true);
        AddTextColumn(gridSubscriptions, "Suspended reason", 3);

        AddTextColumn(gridPlans, "Name", 3);
        AddTextColumn(gridPlans, "Tier", 1);
        AddTextColumn(gridPlans, "Monthly price", 2, rightAlign: true);
        AddTextColumn(gridPlans, "Active", 1);
    }

    private static void AddTextColumn(DataGridView grid, string header, float fillWeight, bool rightAlign = false)
    {
        var column = new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            FillWeight = fillWeight,
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        // Fill mode squeezes a low-weight column until its header is unreadable (the Schema
        // version header drew as "...ma"). A minimum width keeps every header whole; the grid
        // scrolls sideways when the columns no longer fit.
        column.MinimumWidth = TextRenderer.MeasureText(header, grid.Font).Width + 18;
        if (rightAlign)
        {
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        grid.Columns.Add(column);
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        lblStatus.Font = Theme.Small;
        lblStatus.ForeColor = Theme.TextMuted;
        tabs.Font = Theme.Body;
        ButtonStyle.Apply(btnRefresh, true);
        ButtonStyle.Apply(btnViewRegistration, false);
        foreach (var button in new[] { btnApprove, btnRetry, btnRenew, btnChangePlan, btnReactivate, btnNewPlan })
            ButtonStyle.Apply(button, true);
        foreach (var button in new[] { btnEditPlan, btnTogglePlan, btnResetPassword })
            ButtonStyle.Apply(button, false);
        foreach (var button in new[] { btnReject, btnSuspend })
            ButtonStyle.Apply(button, ButtonKind.Danger);
    }

    private void PopulateStaticFilters()
    {
        _updatingFilters = true;
        try
        {
            PopulateChoice(cboRegistrationStatus, "All statuses",
                Enum.GetValues<TenantRegistrationStatus>().Select(status => new FilterChoice(status.ToString(), status.ToString())));
            PopulateChoice(cboTenantStatus, "All statuses",
                Enum.GetValues<TenantStatus>().Select(status => new FilterChoice(status.ToString(), status.ToString())));
            PopulateChoice(cboTenantTier, "All tiers",
                Enum.GetValues<Tier>().Select(tier => new FilterChoice($"Tier {tier}", tier.ToString())));
            PopulateChoice(cboTenantSchema, "All versions", [new FilterChoice("Behind latest schema", FilterBehindSchema)]);
            PopulateChoice(cboSubscriptionStatus, "All subscriptions",
            [
                new FilterChoice("Active", FilterActive),
                new FilterChoice($"Expiring within {PlatformOverviewRules.ExpiringWindowDays} days", FilterExpiring),
                new FilterChoice("Suspended", FilterSuspended),
                new FilterChoice("Expired", FilterExpired),
                new FilterChoice("Replaced", FilterReplaced),
                new FilterChoice("None", FilterNone)
            ]);
            PopulateChoice(cboSubscriptionTier, "All tiers",
                Enum.GetValues<Tier>().Select(tier => new FilterChoice($"Tier {tier}", tier.ToString())));
        }
        finally
        {
            _updatingFilters = false;
        }
    }

    private void PopulatePlanFilters()
    {
        var previousRegistration = SelectedFilterValue(cboRegistrationPlan);
        var previousTenant = SelectedFilterValue(cboTenantPlan);
        var previousSubscription = SelectedFilterValue(cboSubscriptionPlan);
        var planNames = _plans.Select(plan => plan.Name)
            .Concat(_registrations.Select(registration => registration.PlanName))
            .Concat(_tenants.Select(tenant => tenant.PlanName))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(name => new FilterChoice(name, name))
            .ToList();

        _updatingFilters = true;
        try
        {
            PopulateChoice(cboRegistrationPlan, "All plans", planNames, previousRegistration);
            PopulateChoice(cboTenantPlan, "All plans", planNames, previousTenant);
            PopulateChoice(cboSubscriptionPlan, "All plans", planNames, previousSubscription);
        }
        finally
        {
            _updatingFilters = false;
        }
    }

    private static void PopulateChoice(ComboBox combo, string allLabel, IEnumerable<FilterChoice> choices, string? selected = null)
    {
        combo.Items.Clear();
        combo.Items.Add(new FilterChoice(allLabel, null));
        foreach (var choice in choices) combo.Items.Add(choice);
        var index = 0;
        if (selected is not null)
        {
            for (var i = 1; i < combo.Items.Count; i++)
            {
                if (combo.Items[i] is FilterChoice choice && choice.Value == selected)
                {
                    index = i;
                    break;
                }
            }
        }
        combo.SelectedIndex = index;
    }

    private static void SetFilterValue(ComboBox combo, string? value)
    {
        var index = 0;
        for (var i = 1; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is FilterChoice choice && choice.Value == value)
            {
                index = i;
                break;
            }
        }
        combo.SelectedIndex = index;
    }

    private static string? SelectedFilterValue(ComboBox combo) =>
        combo.SelectedItem is FilterChoice choice ? choice.Value : null;

    private static TEnum? ParseEnum<TEnum>(string? value) where TEnum : struct, Enum =>
        value is not null && Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;

    private async Task RefreshAsync()
    {
        if (_service is null) return;
        ShowStatus("Loading platform data...", false);

        var registrations = await _service.ListRegistrationsAsync();
        var tenants = await _service.ListTenantsAsync();
        var plans = await _service.ListPlansAsync(includeInactive: true);
        var overview = await _service.GetOverviewAsync();
        if (IsDisposed) return;

        _registrations = registrations.Value ?? [];
        _tenants = tenants.Value ?? [];
        _plans = plans.Value ?? [];
        _overview = overview.Value;
        PopulatePlanFilters();
        ApplyRegistrationFilter();
        ApplyTenantFilter();
        ApplySubscriptionFilter();
        FillPlans();
        FillOverview(_overview);

        string? failure = !registrations.Ok ? registrations.Message
            : !tenants.Ok ? tenants.Message
            : !plans.Ok ? plans.Message
            : !overview.Ok ? overview.Message
            : null;
        ShowStatus(failure is null
            ? $"{_registrations.Count(registration => registration.Status == TenantRegistrationStatus.Pending)} "
              + $"pending registration(s), {_tenants.Count} tenant(s), {_plans.Count} plan(s)."
            : failure, failure is not null);
        UpdateActions();
    }

    private sealed record FilterChoice(string Label, string? Value)
    {
        public override string ToString() => Label;
    }

    private void ApplyRegistrationFilter()
    {
        if (_updatingFilters) return;
        var filter = new RegistrationFilter(
            txtRegistrationSearch.Text,
            ParseEnum<TenantRegistrationStatus>(SelectedFilterValue(cboRegistrationStatus)),
            SelectedFilterValue(cboRegistrationPlan));
        FillRegistrations(_registrations.Where(registration => PlatformFilters.Matches(registration, filter)));
    }

    private void ApplyTenantFilter()
    {
        if (_updatingFilters) return;
        var latest = _overview?.LatestSchemaVersion ?? 0;
        if (latest <= 0 && _tenants.Count > 0) latest = _tenants.Max(tenant => tenant.SchemaVersion);
        var filter = new TenantFilter(
            txtTenantSearch.Text,
            ParseEnum<TenantStatus>(SelectedFilterValue(cboTenantStatus)),
            ParseEnum<Tier>(SelectedFilterValue(cboTenantTier)),
            SelectedFilterValue(cboTenantPlan),
            SelectedFilterValue(cboTenantSchema) == FilterBehindSchema,
            latest);
        FillTenants(_tenants.Where(tenant => PlatformFilters.Matches(tenant, filter)));
    }

    private void ApplySubscriptionFilter()
    {
        if (_updatingFilters) return;
        var status = SelectedFilterValue(cboSubscriptionStatus) switch
        {
            FilterActive => SubscriptionStatusFilter.Active,
            FilterExpiring => SubscriptionStatusFilter.ExpiringSoon,
            FilterSuspended => SubscriptionStatusFilter.Suspended,
            FilterExpired => SubscriptionStatusFilter.Expired,
            FilterReplaced => SubscriptionStatusFilter.Replaced,
            FilterNone => SubscriptionStatusFilter.None,
            _ => SubscriptionStatusFilter.All
        };
        var filter = new SubscriptionFilter(
            txtSubscriptionSearch.Text,
            status,
            ParseEnum<Tier>(SelectedFilterValue(cboSubscriptionTier)),
            SelectedFilterValue(cboSubscriptionPlan),
            DateTime.UtcNow);
        FillSubscriptions(_tenants.Where(tenant => PlatformFilters.Matches(tenant, filter)));
    }

    private void FillRegistrations(IEnumerable<TenantRegistrationListItem> registrations)
    {
        gridRegistrations.Rows.Clear();
        foreach (var registration in registrations)
        {
            var index = gridRegistrations.Rows.Add(
                registration.BusinessName,
                registration.ContactName,
                registration.Email,
                registration.Phone,
                registration.PlanName,
                registration.PaymentReference,
                registration.HasPaymentProof ? "Yes" : "No",
                registration.Status.ToString(),
                ShortDate(registration.SubmittedAtUtc),
                registration.ProvisioningNote ?? string.Empty);
            gridRegistrations.Rows[index].Tag = registration;
        }
        UpdateActions();
    }

    private void FillTenants(IEnumerable<TenantSubscriptionRow> tenants)
    {
        gridTenants.Rows.Clear();
        foreach (var tenant in tenants)
        {
            var index = gridTenants.Rows.Add(
                tenant.TenantName,
                tenant.PlanName,
                tenant.PlanTier.ToString(),
                PlatformFilters.EffectiveTenantStatus(tenant).ToString(),
                tenant.SchemaVersion);
            gridTenants.Rows[index].Tag = tenant;
        }
        UpdateActions();
    }

    private void FillSubscriptions(IEnumerable<TenantSubscriptionRow> tenants)
    {
        gridSubscriptions.Rows.Clear();
        foreach (var tenant in tenants)
        {
            var index = gridSubscriptions.Rows.Add(
                tenant.TenantName,
                tenant.PlanName,
                tenant.PlanTier.ToString(),
                tenant.SubscriptionStatus?.ToString() ?? "None",
                tenant.ExpiresAtUtc is { } expiry ? ShortDate(expiry) : "Not set",
                tenant.DaysLeft,
                Peso(tenant.MonthlyPrice),
                tenant.SuspendedReason ?? string.Empty);
            gridSubscriptions.Rows[index].Tag = tenant;
        }
    }

    private void FillPlans()
    {
        gridPlans.Rows.Clear();
        foreach (var plan in _plans)
        {
            var index = gridPlans.Rows.Add(
                plan.Name, plan.Tier.ToString(), Peso(plan.MonthlyPrice), plan.IsActive ? "Yes" : "No");
            gridPlans.Rows[index].Tag = plan;
        }
    }

    /// <summary>Platform figures only. No tenant customer or money record is read.</summary>
    private void FillOverview(PlatformOverview? overview)
    {
        overviewHost.SuspendLayout();
        foreach (Control old in overviewHost.Controls.Cast<Control>().ToList())
        {
            overviewHost.Controls.Remove(old);
            old.Dispose();
        }

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Canvas,
            Margin = Padding.Empty
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < 3; row++) stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var hint = new Label
        {
            AutoSize = true,
            Text = "Click a summary tile or a graph bar to open the matching filtered list.",
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            UseMnemonic = false,
            Margin = new Padding(0, 0, 0, Theme.SpaceMd)
        };
        stack.Controls.Add(hint, 0, 0);

        if (overview is null)
        {
            stack.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "Platform figures are not available.",
                Font = Theme.Body,
                ForeColor = Theme.TextMuted,
                UseMnemonic = false
            }, 0, 1);
            stack.Controls.Add(new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = Theme.Canvas }, 0, 2);
        }
        else
        {
            var tiles = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                BackColor = Theme.Canvas,
                Margin = new Padding(0, 0, 0, Theme.SpaceSm)
            };
            tiles.Controls.Add(ClickableTile("Tenants", overview.TotalTenants.ToString(),
                "Show all tenants.", () => DrillDownTenants(null)));
            tiles.Controls.Add(ClickableTile("Pending registrations", overview.PendingRegistrations.ToString(),
                "Show pending registrations.", () => DrillDownRegistrations(TenantRegistrationStatus.Pending)));
            tiles.Controls.Add(ClickableTile("Active subscriptions", overview.ActiveSubscriptions.ToString(),
                "Show active subscriptions.", () => DrillDownSubscriptions(SubscriptionStatusFilter.Active)));
            tiles.Controls.Add(ClickableTile("Monthly recurring revenue", Peso(overview.MonthlyRecurringRevenue),
                "Show the active subscriptions in the monthly recurring revenue.", () => DrillDownSubscriptions(SubscriptionStatusFilter.Active),
                compactValue: true));
            tiles.Controls.Add(ClickableTile($"Expiring within {PlatformOverviewRules.ExpiringWindowDays} days",
                overview.ExpiringWithin30Days.ToString(),
                "Show subscriptions that expire within 30 days.", () => DrillDownSubscriptions(SubscriptionStatusFilter.ExpiringSoon)));
            tiles.Controls.Add(ClickableTile("Failed provisioning", overview.FailedProvisioning.ToString(),
                "Show failed tenants.", () => DrillDownTenants(TenantStatus.Failed)));
            tiles.Controls.Add(ClickableTile("Behind latest schema", overview.NotOnLatestSchemaVersion.ToString(),
                "Show tenants behind the latest schema version.", () => DrillDownTenantsBehindSchema()));
            stack.Controls.Add(tiles, 0, 1);

            var graphs = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Theme.Canvas,
                Margin = Padding.Empty
            };
            graphs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            graphs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            for (var row = 0; row < 2; row++) graphs.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            graphs.Controls.Add(BuildBarCard("Tenants by status",
                overview.TenantsByStatus.Select(count => (
                    count.Label,
                    count.Count,
                    Action: (Action)(() =>
                    {
                        if (Enum.TryParse<TenantStatus>(count.Label, out var status))
                            DrillDownTenants(status);
                        else
                            DrillDownTenants(null);
                    }))).ToList(), new Padding(0, 0, Theme.SpaceMd, Theme.SpaceMd)), 0, 0);

            graphs.Controls.Add(BuildBarCard("Tenants by plan tier",
                overview.TenantsByTier.Select(count => (
                    count.Label,
                    count.Count,
                    Action: (Action)(() =>
                    {
                        var tierText = count.Label.StartsWith("Tier ", StringComparison.OrdinalIgnoreCase)
                            ? count.Label[5..].Trim()
                            : count.Label;
                        if (Enum.TryParse<Tier>(tierText, ignoreCase: true, out var tier) && Enum.IsDefined(tier))
                            DrillDownTenantsTier(tier);
                        else
                            DrillDownTenants(null);
                    }))).ToList(), new Padding(0, 0, 0, Theme.SpaceMd)), 1, 0);

            graphs.Controls.Add(BuildBarCard("Registrations by status",
                Enum.GetValues<TenantRegistrationStatus>().Select(status => (
                    status.ToString(),
                    _registrations.Count(registration => registration.Status == status),
                    Action: (Action)(() => DrillDownRegistrations(status)))).ToList(),
                new Padding(0, 0, Theme.SpaceMd, 0)), 0, 1);

            var now = DateTime.UtcNow;
            graphs.Controls.Add(BuildBarCard("Subscriptions by status",
            [
                ("Active", _tenants.Count(row => PlatformFilters.MatchesSubscriptionStatus(row, SubscriptionStatusFilter.Active, now)),
                    () => DrillDownSubscriptions(SubscriptionStatusFilter.Active)),
                ($"Expiring in {PlatformOverviewRules.ExpiringWindowDays} days",
                    _tenants.Count(row => PlatformFilters.MatchesSubscriptionStatus(row, SubscriptionStatusFilter.ExpiringSoon, now)),
                    () => DrillDownSubscriptions(SubscriptionStatusFilter.ExpiringSoon)),
                ("Suspended", _tenants.Count(row => PlatformFilters.MatchesSubscriptionStatus(row, SubscriptionStatusFilter.Suspended, now)),
                    () => DrillDownSubscriptions(SubscriptionStatusFilter.Suspended)),
                ("Expired", _tenants.Count(row => PlatformFilters.MatchesSubscriptionStatus(row, SubscriptionStatusFilter.Expired, now)),
                    () => DrillDownSubscriptions(SubscriptionStatusFilter.Expired)),
                ("Replaced", _tenants.Count(row => PlatformFilters.MatchesSubscriptionStatus(row, SubscriptionStatusFilter.Replaced, now)),
                    () => DrillDownSubscriptions(SubscriptionStatusFilter.Replaced)),
                ("None", _tenants.Count(row => PlatformFilters.MatchesSubscriptionStatus(row, SubscriptionStatusFilter.None, now)),
                    () => DrillDownSubscriptions(SubscriptionStatusFilter.None))
            ], new Padding(0)), 1, 1);

            stack.Controls.Add(graphs, 0, 2);
        }

        overviewHost.Controls.Add(stack);
        overviewHost.ResumeLayout(true);
    }

    private SummaryTile ClickableTile(string label, string value, string toolTip, Action onClick, bool compactValue = false)
    {
        var tile = new SummaryTile
        {
            Label = label,
            Value = value,
            Margin = new Padding(0, 0, Theme.SpaceMd, Theme.SpaceMd)
        };
        if (compactValue)
        {
            tile.ValueFont = Theme.Title;
            tile.MinimumSize = new Size(tile.LogicalToDeviceUnits(210), tile.LogicalToDeviceUnits(96));
        }
        WireClick(tile, onClick);
        actionToolTip.SetToolTip(tile, toolTip);
        return tile;
    }

    private void WireClick(Control control, Action onClick)
    {
        control.Cursor = Cursors.Hand;
        control.Click += (_, _) => onClick();
        foreach (Control child in control.Controls)
            WireClick(child, onClick);
    }

    private Card BuildBarCard(string heading, IReadOnlyList<(string Label, int Count, Action OnClick)> items, Padding margin)
    {
        var card = new Card
        {
            Title = heading,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = margin
        };
        card.Content.Dock = DockStyle.Top;
        card.Content.AutoSize = true;
        card.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = Math.Max(1, items.Count),
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        if (items.Count == 0)
        {
            host.RowCount = 1;
            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            host.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "No data yet.",
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                UseMnemonic = false
            }, 0, 0);
        }
        else
        {
            var max = Math.Max(1, items.Max(item => item.Count));
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                var bar = new string('█', BarLength(item.Count, max)) + new string('·', 10 - BarLength(item.Count, max));
                var button = new StyledButton
                {
                    Text = $"{item.Label}   {item.Count}   {bar}",
                    Kind = ButtonKind.Secondary,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoSize = false,
                    Dock = DockStyle.Fill,
                    Height = LogicalToDeviceUnits(Theme.ControlHeight),
                    Margin = new Padding(0, 0, 0, Theme.SpaceSm),
                    TabStop = true
                };
                button.Click += (_, _) => item.OnClick();
                actionToolTip.SetToolTip(button, $"Show {item.Label} ({item.Count}).");
                host.Controls.Add(button, 0, index);
            }
        }

        card.Content.Controls.Add(host);
        return card;
    }

    private static int BarLength(int count, int max)
    {
        if (count <= 0) return 0;
        return Math.Clamp((int)Math.Round(count * 10.0 / max), 1, 10);
    }

    private void SelectTab(TabPage page)
    {
        if (tabs.SelectedTab != page) tabs.SelectedTab = page;
        UpdateSectionButtons();
        UpdateActions();
    }

    private void UpdateSectionButtons()
    {
        var active = tabs.SelectedTab;
        btnNavOverview.Kind = active == tabOverview ? ButtonKind.Primary : ButtonKind.Secondary;
        btnNavRegistrations.Kind = active == tabRegistrations ? ButtonKind.Primary : ButtonKind.Secondary;
        btnNavTenants.Kind = active == tabTenants ? ButtonKind.Primary : ButtonKind.Secondary;
        btnNavSubscriptions.Kind = active == tabSubscriptions ? ButtonKind.Primary : ButtonKind.Secondary;
        btnNavPlans.Kind = active == tabPlans ? ButtonKind.Primary : ButtonKind.Secondary;
    }

    private void DrillDownRegistrations(TenantRegistrationStatus? status)
    {
        SelectTab(tabRegistrations);
        _updatingFilters = true;
        try
        {
            txtRegistrationSearch.Text = string.Empty;
            SetFilterValue(cboRegistrationStatus, status?.ToString());
            SetFilterValue(cboRegistrationPlan, null);
        }
        finally
        {
            _updatingFilters = false;
        }
        ApplyRegistrationFilter();
    }

    private void DrillDownTenants(TenantStatus? status)
    {
        SelectTab(tabTenants);
        _updatingFilters = true;
        try
        {
            txtTenantSearch.Text = string.Empty;
            SetFilterValue(cboTenantStatus, status?.ToString());
            SetFilterValue(cboTenantTier, null);
            SetFilterValue(cboTenantPlan, null);
            SetFilterValue(cboTenantSchema, null);
        }
        finally
        {
            _updatingFilters = false;
        }
        ApplyTenantFilter();
    }

    private void DrillDownTenantsTier(Tier tier)
    {
        SelectTab(tabTenants);
        _updatingFilters = true;
        try
        {
            txtTenantSearch.Text = string.Empty;
            SetFilterValue(cboTenantStatus, null);
            SetFilterValue(cboTenantTier, tier.ToString());
            SetFilterValue(cboTenantPlan, null);
            SetFilterValue(cboTenantSchema, null);
        }
        finally
        {
            _updatingFilters = false;
        }
        ApplyTenantFilter();
    }

    private void DrillDownTenantsBehindSchema()
    {
        SelectTab(tabTenants);
        _updatingFilters = true;
        try
        {
            txtTenantSearch.Text = string.Empty;
            SetFilterValue(cboTenantStatus, null);
            SetFilterValue(cboTenantTier, null);
            SetFilterValue(cboTenantPlan, null);
            SetFilterValue(cboTenantSchema, FilterBehindSchema);
        }
        finally
        {
            _updatingFilters = false;
        }
        ApplyTenantFilter();
    }

    private void DrillDownSubscriptions(SubscriptionStatusFilter status)
    {
        SelectTab(tabSubscriptions);
        var value = status switch
        {
            SubscriptionStatusFilter.Active => FilterActive,
            SubscriptionStatusFilter.ExpiringSoon => FilterExpiring,
            SubscriptionStatusFilter.Suspended => FilterSuspended,
            SubscriptionStatusFilter.Expired => FilterExpired,
            SubscriptionStatusFilter.Replaced => FilterReplaced,
            SubscriptionStatusFilter.None => FilterNone,
            _ => null
        };
        _updatingFilters = true;
        try
        {
            txtSubscriptionSearch.Text = string.Empty;
            SetFilterValue(cboSubscriptionStatus, value);
            SetFilterValue(cboSubscriptionTier, null);
            SetFilterValue(cboSubscriptionPlan, null);
        }
        finally
        {
            _updatingFilters = false;
        }
        ApplySubscriptionFilter();
    }

    private async Task ViewRegistrationAsync()
    {
        if (_service is null || SelectedRegistration() is not { } registration) return;
        ShowStatus("Loading registration details...", false);
        var result = await _service.GetRegistrationAsync(registration.Id);
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            return;
        }

        ShowStatus($"Showing details for {registration.BusinessName}.", false);
        using var dialog = new RegistrationDetailsDialog(result.Value);
        dialog.ShowDialog(FindForm());
    }

    private async Task ApproveAsync()
    {
        if (_service is null || SelectedRegistration() is not { } registration) return;
        using var dialog = new ApproveRegistrationDialog(
            registration.BusinessName, registration.PaymentReference);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result != DialogResult.OK) return;

        var result = await _service.ApproveAsync(new ApproveRegistrationRequest(
            registration.Id, dialog.PaymentConfirmed, dialog.PaymentReference, dialog.PaidMonths));
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            await RefreshAsync();
            return;
        }

        ShowStatus(result.Message, false);
        using var credentials = new CredentialsDialog(
            result.Value.TenantName,
            result.Value.LoginUsername,
            result.Value.TemporaryPassword,
            result.Value.ExpiresAtUtc);
        credentials.ShowDialog(FindForm());
        await RefreshAsync();
    }

    private async Task RejectAsync()
    {
        if (_service is null || SelectedRegistration() is not { } registration) return;
        var (dialogResult, reason) = ReasonDialog.Show(
            FindForm(),
            "Reject registration",
            $"Reject the registration from {registration.BusinessName}? The reason is required.",
            true, "Reject", "Cancel");
        if (dialogResult != DialogResult.OK) return;

        var result = await _service.RejectAsync(new RejectRegistrationRequest(registration.Id, reason));
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    private async Task RetryAsync()
    {
        if (_service is null || SelectedRegistration() is not { } registration) return;
        using var dialog = new ApproveRegistrationDialog(
            registration.BusinessName, registration.PaymentReference, retryOnly: true);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result != DialogResult.OK) return;

        var result = await _service.RetryProvisioningAsync(registration.Id, dialog.PaidMonths);
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            await RefreshAsync();
            return;
        }

        ShowStatus(result.Message, false);
        using var credentials = new CredentialsDialog(
            result.Value.TenantName,
            result.Value.LoginUsername,
            result.Value.TemporaryPassword,
            result.Value.ExpiresAtUtc);
        credentials.ShowDialog(FindForm());
        await RefreshAsync();
    }

    private async Task RenewAsync()
    {
        if (_service is null || SelectedTenant() is not { } tenant) return;
        using var dialog = new SubscriptionDialog("Renew subscription", null, null);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        var result = await _service.RenewAsync(
            new RenewSubscriptionRequest(tenant.TenantId, dialog.PaidMonths, dialog.PaymentReference));
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    private async Task ChangePlanAsync()
    {
        if (_service is null || SelectedTenant() is not { } tenant) return;
        var current = _plans.FirstOrDefault(plan => plan.Id == tenant.PlanId);
        using var dialog = new SubscriptionDialog("Change plan", _plans, current);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        if (dialog.SelectedPlanId is not { } planId || planId == tenant.PlanId)
        {
            ShowStatus("Choose a different plan.", true);
            return;
        }

        var result = await _service.ChangePlanAsync(
            new ChangePlanRequest(tenant.TenantId, planId, dialog.PaidMonths, dialog.PaymentReference));
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    private async Task SuspendAsync()
    {
        if (_service is null || SelectedTenant() is not { } tenant) return;
        var (dialogResult, reason) = ReasonDialog.Show(
            FindForm(),
            "Suspend tenant",
            $"Suspend {tenant.TenantName}? Its workspace becomes read-only. The reason is required.",
            true, "Suspend", "Cancel");
        if (dialogResult != DialogResult.OK) return;

        var result = await _service.SuspendAsync(new SuspendTenantRequest(tenant.TenantId, reason));
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    private async Task ReactivateAsync()
    {
        if (_service is null || SelectedTenant() is not { } tenant) return;
        if (MessageBox.Show(
                FindForm(),
                $"Reactivate {tenant.TenantName}?",
                "Reactivate tenant",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var result = await _service.ReactivateAsync(tenant.TenantId);
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    /// <summary>
    /// A lost password cannot be read back, so a new one is made and shown once. Only the Master
    /// login changes; the tenant's own records are not touched.
    /// </summary>
    private async Task ResetPasswordAsync()
    {
        if (_service is null || SelectedTenant() is not { } tenant) return;
        if (MessageBox.Show(
                FindForm(),
                $"Give the Tenant Admin of {tenant.TenantName} a new temporary password?{Environment.NewLine}"
                + "The old password stops working at once.",
                "Reset password",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var result = await _service.ResetTenantAdminPasswordAsync(tenant.TenantId);
        if (IsDisposed) return;
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            return;
        }

        ShowStatus(result.Message, false);
        using var credentials = new CredentialsDialog(
            tenant.TenantName,
            result.Value.Username,
            result.Value.TemporaryPassword,
            null,
            "Password reset");
        credentials.ShowDialog(FindForm());
    }

    private async Task NewPlanAsync()
    {
        if (_service is null) return;
        using var dialog = new PlanDialog(null);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await SavePlanAsync(dialog, null);
    }

    private async Task EditPlanAsync()
    {
        if (_service is null || SelectedPlan() is not { } plan) return;
        using var dialog = new PlanDialog(plan) { PlanId = plan.Id };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await SavePlanAsync(dialog, plan.Id);
    }

    private async Task TogglePlanAsync()
    {
        if (_service is null || SelectedPlan() is not { } plan) return;
        var result = await _service.SavePlanAsync(
            new PlanSaveRequest(plan.Id, plan.Name, plan.Tier, plan.MonthlyPrice, !plan.IsActive));
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    private async Task SavePlanAsync(PlanDialog dialog, Guid? planId)
    {
        if (_service is null) return;
        var result = await _service.SavePlanAsync(new PlanSaveRequest(
            planId, dialog.PlanName, dialog.SelectedTier, dialog.MonthlyPrice, dialog.IsActive));
        if (IsDisposed) return;
        ShowStatus(result.Message, !result.Ok);
        await RefreshAsync();
    }

    private TenantRegistrationListItem? SelectedRegistration() =>
        SelectedRow<TenantRegistrationListItem>(gridRegistrations);

    private TenantSubscriptionRow? SelectedTenant()
    {
        if (tabs.SelectedTab == tabSubscriptions)
            return SelectedRow<TenantSubscriptionRow>(gridSubscriptions);
        return SelectedRow<TenantSubscriptionRow>(gridTenants);
    }

    private PlanListItem? SelectedPlan() => SelectedRow<PlanListItem>(gridPlans);

    private static T? SelectedRow<T>(DataGridView grid) where T : class =>
        grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as T : null;

    /// <summary>
    /// A rejected action stays visible and muted, with a tooltip that says why. Nothing here is
    /// hidden: this screen exists only for the Super Admin.
    /// </summary>
    private void UpdateActions()
    {
        var registration = SelectedRegistration();
        var pending = registration is { Status: TenantRegistrationStatus.Pending };
        var tenant = SelectedTenant();
        var plan = SelectedPlan();
        var isSuspended = tenant is { SubscriptionStatus: SubscriptionStatus.Suspended }
            || tenant is { TenantStatus: TenantStatus.Suspended };
        var canRenew = tenant is { TenantStatus: TenantStatus.Active }
            && !isSuspended
            && tenant.SubscriptionStatus is SubscriptionStatus.Active or SubscriptionStatus.Expired;
        var canChangePlan = tenant is { TenantStatus: TenantStatus.Active or TenantStatus.Suspended };
        var canSuspend = tenant is { TenantStatus: not TenantStatus.Provisioning }
            && !isSuspended
            && tenant.SubscriptionStatus is not null;
        var canReactivate = isSuspended || tenant is { TenantStatus: TenantStatus.Failed };
        var canResetPassword = tenant is { TenantStatus: TenantStatus.Active or TenantStatus.Suspended };

        ButtonStyle.ApplyAvailability(
        [
            new(btnViewRegistration, true, registration is not null,
                registration is null ? "Select a registration." : null, ButtonKind.Secondary),
            new(btnApprove, true, pending,
                registration is null ? "Select a registration." : "Only a pending registration can be approved.", ButtonKind.Primary),
            new(btnReject, true, pending,
                registration is null ? "Select a registration." : "Only a pending registration can be rejected.", ButtonKind.Danger),
            new(btnRetry, true, pending && registration?.TenantId is not null,
                registration is null ? "Select a registration."
                    : registration.TenantId is null ? "Approve the registration first: it has no tenant yet."
                    : "Only a pending registration can be retried.", ButtonKind.Secondary),
            new(btnRenew, true, canRenew,
                tenant is null ? "Select a tenant."
                    : isSuspended ? "Reactivate this tenant before renewing."
                    : tenant.TenantStatus != TenantStatus.Active ? "Only an active tenant can be renewed."
                    : "This tenant has no active subscription. Use Change plan.", ButtonKind.Primary),
            new(btnChangePlan, true, canChangePlan,
                tenant is null ? "Select a tenant." : "This tenant is not active yet.", ButtonKind.Primary),
            new(btnSuspend, true, canSuspend,
                tenant is null ? "Select a tenant."
                    : isSuspended ? "This tenant is already suspended."
                    : tenant.TenantStatus == TenantStatus.Provisioning ? "A tenant that is still provisioning cannot be suspended."
                    : "This tenant has no subscription to suspend.", ButtonKind.Danger),
            new(btnReactivate, true, canReactivate,
                tenant is null ? "Select a tenant." : "Only a suspended or failed tenant can be reactivated.", ButtonKind.Primary),
            new(btnResetPassword, true, canResetPassword,
                tenant is null ? "Select a tenant."
                    : "Only a tenant with an active workspace can have its password reset.", ButtonKind.Secondary),
            new(btnEditPlan, true, plan is not null, plan is null ? "Select a plan." : null, ButtonKind.Secondary),
            new(btnTogglePlan, true, plan is not null, plan is null ? "Select a plan." : null, ButtonKind.Secondary)
        ], actionToolTip);

        if (plan is not null) btnTogglePlan.Text = plan.IsActive ? "Deactivate" : "Activate";
    }

    private void ShowStatus(string message, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = message;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.GetCultureInfo("en-PH"));

    private static string ShortDate(DateTime value) =>
        value.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture);
}
