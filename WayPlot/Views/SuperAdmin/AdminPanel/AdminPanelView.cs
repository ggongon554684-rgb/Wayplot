using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Platform;
using WayPlot.UI;
using WayPlot.domain.Contracts.Platform;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.SuperAdmin.AdminPanel;

/// <summary>
/// The Super Admin's Admin Panel. Four sections over Master data only: overview, registrations,
/// tenants and subscriptions, plans. Every call goes through the API.
/// </summary>
public partial class AdminPanelView : UserControl
{
    private IPlatformAdminService? _service;
    private IReadOnlyList<TenantRegistrationListItem> _registrations = [];
    private IReadOnlyList<TenantSubscriptionRow> _tenants = [];
    private IReadOnlyList<PlanListItem> _plans = [];

    public AdminPanelView()
    {
        InitializeComponent();
        AddColumns();
        ApplyTheme();
        btnRefresh.Click += (_, _) => AsyncUiEvent.Run(this, () => RefreshAsync(), "Could not refresh the Admin Panel.");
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
        gridRegistrations.SelectionChanged += (_, _) => UpdateActions();
        gridTenants.SelectionChanged += (_, _) => UpdateActions();
        gridPlans.SelectionChanged += (_, _) => UpdateActions();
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

    private void AddColumns()
    {
        AddTextColumn(gridRegistrations, "Business", 2);
        AddTextColumn(gridRegistrations, "Contact", 2);
        AddTextColumn(gridRegistrations, "Email", 3);
        AddTextColumn(gridRegistrations, "Phone", 2);
        AddTextColumn(gridRegistrations, "Plan", 2);
        AddTextColumn(gridRegistrations, "Payment reference", 2);
        AddTextColumn(gridRegistrations, "Status", 1);
        AddTextColumn(gridRegistrations, "Submitted", 2);
        AddTextColumn(gridRegistrations, "Note", 3);

        AddTextColumn(gridTenants, "Tenant", 3);
        AddTextColumn(gridTenants, "Plan", 2);
        AddTextColumn(gridTenants, "Tier", 1);
        AddTextColumn(gridTenants, "Tenant status", 1);
        // The applied tenant migration count the Master row already holds; read-only.
        AddTextColumn(gridTenants, "Schema version", 1, rightAlign: true);
        AddTextColumn(gridTenants, "Subscription", 1);
        AddTextColumn(gridTenants, "Paid until", 2);
        AddTextColumn(gridTenants, "Days left", 1);
        AddTextColumn(gridTenants, "Monthly price", 2, rightAlign: true);
        AddTextColumn(gridTenants, "Suspended reason", 3);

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
        foreach (var button in new[] { btnApprove, btnRetry, btnRenew, btnChangePlan, btnReactivate, btnNewPlan })
            ButtonStyle.Apply(button, true);
        foreach (var button in new[] { btnEditPlan, btnTogglePlan, btnResetPassword })
            ButtonStyle.Apply(button, false);
        foreach (var button in new[] { btnReject, btnSuspend })
            ButtonStyle.Apply(button, ButtonKind.Danger);
    }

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
        FillRegistrations();
        FillTenants();
        FillPlans();
        FillOverview(overview.Value);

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

    private void FillRegistrations()
    {
        gridRegistrations.Rows.Clear();
        foreach (var registration in _registrations)
        {
            var index = gridRegistrations.Rows.Add(
                registration.BusinessName,
                registration.ContactName,
                registration.Email,
                registration.Phone,
                registration.PlanName,
                registration.PaymentReference,
                registration.Status.ToString(),
                ShortDate(registration.SubmittedAtUtc),
                registration.ProvisioningNote ?? string.Empty);
            gridRegistrations.Rows[index].Tag = registration;
        }
    }

    private void FillTenants()
    {
        gridTenants.Rows.Clear();
        foreach (var tenant in _tenants)
        {
            var index = gridTenants.Rows.Add(
                tenant.TenantName,
                tenant.PlanName,
                tenant.PlanTier.ToString(),
                tenant.TenantStatus.ToString(),
                tenant.SchemaVersion,
                tenant.SubscriptionStatus?.ToString() ?? "None",
                tenant.ExpiresAtUtc is { } expiry ? ShortDate(expiry) : "Not set",
                tenant.DaysLeft,
                Peso(tenant.MonthlyPrice),
                tenant.SuspendedReason ?? string.Empty);
            gridTenants.Rows[index].Tag = tenant;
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
            RowCount = 2,
            BackColor = Theme.Canvas
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        if (overview is null)
        {
            stack.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "Platform figures are not available.",
                Font = Theme.Body,
                ForeColor = Theme.TextMuted,
                UseMnemonic = false
            }, 0, 0);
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
                Margin = Padding.Empty
            };
            tiles.Controls.Add(Tile("Tenants", overview.TotalTenants.ToString()));
            tiles.Controls.Add(Tile("Pending registrations", overview.PendingRegistrations.ToString()));
            tiles.Controls.Add(Tile("Active subscriptions", overview.ActiveSubscriptions.ToString()));
            tiles.Controls.Add(Tile("Monthly recurring revenue", Peso(overview.MonthlyRecurringRevenue)));
            tiles.Controls.Add(Tile($"Expiring within {PlatformOverviewRules.ExpiringWindowDays} days",
                overview.ExpiringWithin30Days.ToString()));
            tiles.Controls.Add(Tile("Failed provisioning", overview.FailedProvisioning.ToString()));
            tiles.Controls.Add(Tile("Behind latest schema", overview.NotOnLatestSchemaVersion.ToString()));
            stack.Controls.Add(tiles, 0, 0);

            var counts = new DetailSection { Heading = "Tenants", Dock = DockStyle.Top, Margin = Padding.Empty };
            foreach (var count in overview.TenantsByStatus) counts.AddRow($"Status {count.Label}", count.Count.ToString());
            foreach (var count in overview.TenantsByTier) counts.AddRow($"Plan {count.Label}", count.Count.ToString());
            counts.AddRow("Schema check", PlatformAdminService.LatestSchemaRelativeNote);
            if (overview.TenantsByStatus.Count == 0 && overview.TenantsByTier.Count == 0)
                counts.AddRow("Tenants", "No tenants yet.");
            stack.Controls.Add(counts, 0, 1);
        }

        overviewHost.Controls.Add(stack);
        overviewHost.ResumeLayout(true);
    }

    private static SummaryTile Tile(string label, string value, string? secondary = null) => new()
    {
        Label = label,
        Value = value,
        Secondary = secondary ?? string.Empty,
        Margin = new Padding(0, 0, Theme.SpaceMd, Theme.SpaceMd)
    };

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
            result.Value.TenantName,
            result.Value.LoginUsername,
            result.Value.TemporaryPassword,
            result.Value.ExpiresAtUtc,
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
        gridRegistrations.SelectedRows.Count > 0
            ? gridRegistrations.SelectedRows[0].Tag as TenantRegistrationListItem
            : null;

    private TenantSubscriptionRow? SelectedTenant() =>
        gridTenants.SelectedRows.Count > 0
            ? gridTenants.SelectedRows[0].Tag as TenantSubscriptionRow
            : null;

    private PlanListItem? SelectedPlan() =>
        gridPlans.SelectedRows.Count > 0
            ? gridPlans.SelectedRows[0].Tag as PlanListItem
            : null;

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
