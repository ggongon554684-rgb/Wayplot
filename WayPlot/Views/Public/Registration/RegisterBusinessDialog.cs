using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.UI;
using WayPlot.Api.Platform;
using WayPlot.domain.Contracts.SuperAdmin.Platform;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Public.Registration;

/// <summary>
/// Public registration dialog opened from the sign-in screen. Loads active plans anonymously from
/// WayPlot.api, submits a TenantRegistrationRequest, and shows a short confirmation on success.
/// Payment proof is reference text only; image upload is deferred.
/// </summary>
public sealed partial class RegisterBusinessDialog : DialogBase
{
    private readonly RegistrationClient? _client;
    private readonly FieldRow _statusRow;
    private bool _loadingPlans;
    private bool _submitting;
    private bool _submitted;

    public RegisterBusinessDialog(RegistrationClient? client = null)
    {
        _client = client;
        InitializeComponent();

        Heading = "Register your business";
        Text = "Register your business";

        txtBusinessName.MaxLength = RegistrationRules.BusinessNameMaxLength;
        txtContactName.MaxLength = RegistrationRules.ContactNameMaxLength;
        txtEmail.MaxLength = RegistrationRules.EmailMaxLength;
        txtPhone.MaxLength = RegistrationRules.PhoneMaxLength;
        txtPaymentReference.MaxLength = RegistrationRules.PaymentReferenceMaxLength;

        var wrapWidth = LogicalToDeviceUnits(420);
        lblPaymentHint.MaximumSize = new Size(wrapWidth, 0);
        lblStatus.MaximumSize = new Size(wrapWidth, 0);

        var businessSection = new FormSection("Business details");
        businessSection.AddRows([
            new FieldRow(txtBusinessName) { LabelText = "Business name", Required = true },
            new FieldRow(txtContactName) { LabelText = "Contact person", Required = true },
            new FieldRow(txtEmail) { LabelText = "Email", Required = true },
            new FieldRow(txtPhone) { LabelText = "Phone", Required = true }
        ]);
        AddSection(businessSection);

        var planHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        planHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        planHost.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        planHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        btnReloadPlans.Margin = new Padding(LogicalToDeviceUnits(Theme.SpaceSm), 0, 0, 0);
        planHost.Controls.Add(cboPlan, 0, 0);
        planHost.Controls.Add(btnReloadPlans, 1, 0);

        _statusRow = new FieldRow(lblStatus) { LabelText = "Status" };
        var planSection = new FormSection("Subscription and payment");
        planSection.AddRows([
            new FieldRow(planHost) { LabelText = "Plan", Required = true },
            new FieldRow(txtPaymentReference) { LabelText = "Payment reference", Required = true },
            new FieldRow(lblPaymentHint) { LabelText = "Payment proof" },
            _statusRow
        ]);
        AddSection(planSection);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        btnSubmit = AddFooterButton("Submit registration", true, DialogResult.None);
        AcceptButton = btnSubmit;
        CancelButton = btnCancel;

        btnReloadPlans.Click += (_, _) =>
            AsyncUiEvent.Run(this, LoadPlansAsync, "Could not load available plans.");
        btnSubmit.Click += (_, _) =>
            AsyncUiEvent.Run(this, SubmitAsync, "Could not submit your registration. Try again.");

        txtBusinessName.TextChanged += (_, _) => UpdateAvailability();
        txtContactName.TextChanged += (_, _) => UpdateAvailability();
        txtEmail.TextChanged += (_, _) => UpdateAvailability();
        txtPhone.TextChanged += (_, _) => UpdateAvailability();
        txtPaymentReference.TextChanged += (_, _) => UpdateAvailability();
        cboPlan.SelectedIndexChanged += (_, _) => UpdateAvailability();

        UpdateAvailability();
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CancellationToken, Task<ServiceResult<IReadOnlyList<PlanListItem>>>>? LoadPlansHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<TenantRegistrationRequest, CancellationToken, Task<ServiceResult<TenantRegistrationSubmitted>>>? SubmitHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TenantRegistrationSubmitted? SubmittedResult { get; private set; }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode) return;
        if (LoadPlansHandler is null && _client is null) return;
        AsyncUiEvent.Run(this, LoadPlansAsync, "Could not load available plans.");
    }

    /// <summary>Populates the plan picker, used both after the API call and in headless tests.</summary>
    public void SetPlans(IEnumerable<PlanListItem> plans)
    {
        ArgumentNullException.ThrowIfNull(plans);
        cboPlan.Items.Clear();
        foreach (var plan in plans.Where(item => item.IsActive))
            cboPlan.Items.Add(new PlanOption(plan));
        cboPlan.SelectedIndex = cboPlan.Items.Count > 0 ? 0 : -1;
        UpdateAvailability();
    }

    private async Task LoadPlansAsync()
    {
        var loader = LoadPlansHandler ?? (_client is null ? null : _client.LoadPlansAsync);
        if (loader is null) return;

        _loadingPlans = true;
        btnReloadPlans.Visible = false;
        _statusRow.ClearError();
        lblStatus.ForeColor = Theme.TextMuted;
        lblStatus.Text = "Loading available plans...";
        UpdateAvailability();

        try
        {
            var result = await loader(CancellationToken.None);
            if (IsDisposed) return;

            if (!result.Ok || result.Value is null)
            {
                cboPlan.Items.Clear();
                lblStatus.Text = string.Empty;
                _statusRow.SetError(result.Message);
                btnReloadPlans.Visible = true;
                return;
            }

            SetPlans(result.Value);
            if (cboPlan.Items.Count == 0)
            {
                lblStatus.Text = string.Empty;
                _statusRow.SetError("No subscription plans are currently available. Contact WayPlot support.");
                btnReloadPlans.Visible = true;
                return;
            }

            lblStatus.ForeColor = Theme.TextMuted;
            lblStatus.Text = "Enter your business details and submit your registration.";
        }
        finally
        {
            if (!IsDisposed)
            {
                _loadingPlans = false;
                UpdateAvailability();
            }
        }
    }

    private async Task SubmitAsync()
    {
        var submitter = SubmitHandler ?? (_client is null ? null : _client.SubmitAsync);
        if (submitter is null || _submitted || _submitting) return;

        _statusRow.ClearError();
        if (cboPlan.SelectedItem is not PlanOption selected)
        {
            _statusRow.SetError("Choose an available plan.");
            return;
        }

        var request = new TenantRegistrationRequest(
            txtBusinessName.Text.Trim(),
            txtContactName.Text.Trim(),
            txtEmail.Text.Trim(),
            txtPhone.Text.Trim(),
            selected.Plan.Id,
            txtPaymentReference.Text.Trim());

        var localCheck = ValidateLocally(request);
        if (!localCheck.Ok)
        {
            _statusRow.SetError(localCheck.Message);
            return;
        }

        _submitting = true;
        lblStatus.ForeColor = Theme.TextMuted;
        lblStatus.Text = "Submitting registration...";
        UpdateAvailability();

        try
        {
            var result = await submitter(request, CancellationToken.None);
            if (IsDisposed) return;

            if (!result.Ok || result.Value is null)
            {
                lblStatus.Text = string.Empty;
                _statusRow.SetError(result.Message);
                return;
            }

            SubmittedResult = result.Value;
            _submitted = true;
            SetInputsReadOnly(true);
            lblStatus.ForeColor = Theme.Positive;
            lblStatus.Text = result.Value.Message;
            btnSubmit.Visible = false;
            btnCancel.Text = "Close";
            btnCancel.Primary = true;
            btnCancel.DialogResult = DialogResult.OK;
            AcceptButton = btnCancel;
        }
        finally
        {
            if (!IsDisposed)
            {
                _submitting = false;
                UpdateAvailability();
            }
        }
    }

    private static RuleResult ValidateLocally(TenantRegistrationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BusinessName))
            return RuleResult.Fail("Enter the business name.");
        if (string.IsNullOrWhiteSpace(request.ContactName))
            return RuleResult.Fail("Enter the contact person's name.");
        if (!RegistrationRules.IsEmail(request.Email))
            return RuleResult.Fail("Enter a valid email address.");
        if (!RegistrationRules.IsPhone(request.Phone))
            return RuleResult.Fail("Enter a valid phone number.");
        if (string.IsNullOrWhiteSpace(request.PaymentReference))
            return RuleResult.Fail("Enter the payment reference.");
        return RuleResult.Success();
    }

    private void SetInputsReadOnly(bool readOnly)
    {
        txtBusinessName.ReadOnly = readOnly;
        txtContactName.ReadOnly = readOnly;
        txtEmail.ReadOnly = readOnly;
        txtPhone.ReadOnly = readOnly;
        txtPaymentReference.ReadOnly = readOnly;
        cboPlan.Enabled = !readOnly;
        btnReloadPlans.Visible = false;
    }

    private void UpdateAvailability()
    {
        if (_submitted)
            return;

        var hasPlan = cboPlan.SelectedItem is PlanOption;
        var hasFields = ValidationRules.IsSatisfied(true, txtBusinessName.Text)
            && ValidationRules.IsSatisfied(true, txtContactName.Text)
            && ValidationRules.IsSatisfied(true, txtEmail.Text)
            && ValidationRules.IsSatisfied(true, txtPhone.Text)
            && ValidationRules.IsSatisfied(true, txtPaymentReference.Text);

        var enabled = !_loadingPlans && !_submitting && hasPlan && hasFields;
        var reason = _loadingPlans ? "Loading available plans."
            : _submitting ? "Submitting registration."
            : !hasPlan ? "Wait for available plans to load."
            : "Fill in every required field first.";

        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnSubmit, true, enabled, reason, ButtonKind.Primary)],
            toolTip);
    }

    private sealed record PlanOption(PlanListItem Plan)
    {
        public override string ToString() =>
            $"{Plan.Name} (Tier {Plan.Tier}) — ₱{Plan.MonthlyPrice.ToString("N2", CultureInfo.GetCultureInfo("en-PH"))}/mo";
    }
}
