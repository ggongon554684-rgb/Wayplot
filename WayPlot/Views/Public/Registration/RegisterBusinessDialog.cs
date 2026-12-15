using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using WayPlot.domain.Common;
using WayPlot.domain.Services.SuperAdmin;
using WayPlot.UI;
using WayPlot.Api.Platform;
using WayPlot.domain.Contracts.SuperAdmin;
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
    private readonly Panel _proofPreviewHost;
    private byte[]? _paymentProofBytes;
    private string? _paymentProofFileName;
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
        var planDetailsWrapWidth = LogicalToDeviceUnits(400);
        lblPlanSummary.MaximumSize = new Size(planDetailsWrapWidth, 0);
        lblPlanBilling.MaximumSize = new Size(planDetailsWrapWidth, 0);
        lblPlanFeatures.MaximumSize = new Size(planDetailsWrapWidth, 0);

        pnlPlanDetails.Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceMd));
        pnlPlanDetails.Margin = Padding.Empty;
        var planDetailsStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.SurfaceAlt,
            Margin = Padding.Empty
        };
        planDetailsStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        planDetailsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        planDetailsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        planDetailsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lblPlanSummary.Margin = Padding.Empty;
        lblPlanBilling.Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceXs), 0, 0);
        lblPlanFeatures.Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0);
        planDetailsStack.Controls.Add(lblPlanSummary, 0, 0);
        planDetailsStack.Controls.Add(lblPlanBilling, 0, 1);
        planDetailsStack.Controls.Add(lblPlanFeatures, 0, 2);
        pnlPlanDetails.Controls.Add(planDetailsStack);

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

        _proofPreviewHost = new Panel
        {
            Dock = DockStyle.Fill,
            Height = LogicalToDeviceUnits(140),
            Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceSm)),
            BackColor = Theme.SurfaceAlt,
            Visible = false,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(Theme.SpaceMd), 0)
        };
        _proofPreviewHost.Controls.Add(picPaymentProof);

        var proofButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        btnUploadPicture.Margin = Padding.Empty;
        btnRemovePicture.Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0);
        proofButtons.Controls.Add(btnUploadPicture);
        proofButtons.Controls.Add(btnRemovePicture);

        var proofHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        proofHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        proofHost.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        proofHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        proofHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        proofHost.Controls.Add(_proofPreviewHost, 0, 0);
        proofHost.Controls.Add(proofButtons, 1, 0);
        proofHost.Controls.Add(lblPaymentProof, 0, 1);
        proofHost.SetColumnSpan(lblPaymentProof, 2);
        lblPaymentProof.Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0);

        _statusRow = new FieldRow(lblStatus) { LabelText = "Status" };
        var planSection = new FormSection("Subscription and payment");
        planSection.AddRows([
            new FieldRow(planHost) { LabelText = "Plan", Required = true },
            new FieldRow(pnlPlanDetails) { LabelText = "Included" },
            new FieldRow(txtPaymentReference) { LabelText = "Payment reference", Required = true },
            new FieldRow(lblPaymentHint) { LabelText = "Payment proof" },
            new FieldRow(proofHost) { LabelText = "Picture" },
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
        btnUploadPicture.Click += (_, _) => ChoosePaymentProof();
        btnRemovePicture.Click += (_, _) => ClearPaymentProof();

        txtBusinessName.TextChanged += (_, _) => UpdateAvailability();
        txtContactName.TextChanged += (_, _) => UpdateAvailability();
        txtEmail.TextChanged += (_, _) => UpdateAvailability();
        txtPhone.TextChanged += (_, _) => UpdateAvailability();
        txtPaymentReference.TextChanged += (_, _) => UpdateAvailability();
        cboPlan.SelectedIndexChanged += (_, _) =>
        {
            UpdatePlanSummary();
            UpdateAvailability();
        };

        UpdatePlanSummary();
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
        UpdatePlanSummary();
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
            txtPaymentReference.Text.Trim(),
            _paymentProofBytes,
            _paymentProofFileName);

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
        return RegistrationRules.ValidatePaymentProof(request.PaymentProofImage);
    }

    /// <summary>Reads the chosen receipt picture, checks it and shows a preview.</summary>
    private void ChoosePaymentProof()
    {
        using var picker = new OpenFileDialog
        {
            Title = "Choose payment proof picture",
            Filter = "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
            CheckFileExists = true,
            Multiselect = false
        };
        if (picker.ShowDialog(this) != DialogResult.OK) return;

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(picker.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _statusRow.SetError("Could not read that picture. Choose another file.");
            return;
        }

        SetPaymentProof(bytes, Path.GetFileName(picker.FileName));
    }

    /// <summary>Applies a receipt picture to the form. Used by the picker and by headless tests.</summary>
    public bool SetPaymentProof(byte[] bytes, string? fileName)
    {
        var validation = RegistrationRules.ValidatePaymentProof(bytes);
        if (!validation.Ok)
        {
            _statusRow.SetError(validation.Message);
            return false;
        }

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var image = Image.FromStream(stream);
            var preview = new Bitmap(image);
            picPaymentProof.Image?.Dispose();
            picPaymentProof.Image = preview;
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException)
        {
            _statusRow.SetError("That file is not a valid picture.");
            return false;
        }

        _paymentProofBytes = bytes;
        _paymentProofFileName = string.IsNullOrWhiteSpace(fileName) ? "payment-proof" : fileName.Trim();
        _statusRow.ClearError();
        lblPaymentProof.ForeColor = Theme.TextPrimary;
        lblPaymentProof.Text = $"{_paymentProofFileName} ({Math.Max(1, bytes.Length / 1024)} KB)";
        _proofPreviewHost.Visible = true;
        btnRemovePicture.Visible = !_submitted;
        FitToContent();
        UpdateAvailability();
        return true;
    }

    private void ClearPaymentProof()
    {
        _paymentProofBytes = null;
        _paymentProofFileName = null;
        picPaymentProof.Image?.Dispose();
        picPaymentProof.Image = null;
        _proofPreviewHost.Visible = false;
        btnRemovePicture.Visible = false;
        lblPaymentProof.ForeColor = Theme.TextMuted;
        lblPaymentProof.Text = "PNG or JPEG, up to 2 MB.";
        FitToContent();
        UpdateAvailability();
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
        btnUploadPicture.Enabled = !readOnly;
        btnRemovePicture.Visible = !readOnly && _paymentProofBytes is not null;
    }

    private void UpdatePlanSummary()
    {
        if (cboPlan.SelectedItem is not PlanOption selected)
        {
            lblPlanSummary.Text = "Choose a plan to see pricing and included features.";
            lblPlanBilling.Visible = false;
            lblPlanFeatures.Visible = false;
            FitToContent();
            return;
        }

        var plan = selected.Plan;
        var price = plan.MonthlyPrice.ToString("N2", CultureInfo.GetCultureInfo("en-PH"));
        lblPlanSummary.Text = $"{plan.Name} (Tier {plan.Tier}) — ₱{price} / month";
        lblPlanBilling.Text = PlanFeatureCatalog.FormatBillingBreakdown(plan.MonthlyPrice);
        lblPlanBilling.Visible = true;

        var details = PlanFeatureCatalog.Describe(plan.Tier);
        var bullets = string.Join(Environment.NewLine, details.IncludedFeatures.Select(feature => "• " + feature));
        lblPlanFeatures.Text = details.HigherTierNote is null
            ? $"{details.Tagline}{Environment.NewLine}{bullets}"
            : $"{details.Tagline}{Environment.NewLine}{bullets}{Environment.NewLine}{Environment.NewLine}{details.HigherTierNote}";
        lblPlanFeatures.Visible = true;
        FitToContent();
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
