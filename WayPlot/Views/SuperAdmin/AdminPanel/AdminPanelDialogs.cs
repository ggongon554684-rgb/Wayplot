using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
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

namespace WayPlot.Views.SuperAdmin.AdminPanel;

/// <summary>
/// Approval needs a payment check, so the Super Admin confirms the payment, re-enters the
/// reference and chooses the paid months before the tenant is created.
/// </summary>
public sealed class ApproveRegistrationDialog : DialogBase
{
    private readonly CheckBox _paymentConfirmed = new()
    {
        Text = "Payment received",
        AutoSize = true,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary,
        UseMnemonic = false
    };
    private readonly TextBox _reference = new() { Dock = DockStyle.Fill, Font = Theme.Body };
    private readonly ComboBox _months = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.Body
    };
    private readonly StyledButton _confirm;
    private readonly ToolTip _tip = new();

    public ApproveRegistrationDialog(string businessName, string paymentReference, bool retryOnly = false)
    {
        Heading = retryOnly ? "Retry provisioning" : "Approve registration";
        Text = Heading;
        _reference.Text = paymentReference;
        _reference.ReadOnly = retryOnly;
        _paymentConfirmed.Checked = retryOnly;
        _paymentConfirmed.Visible = !retryOnly;

        foreach (var months in SubscriptionRules.AllowedPaidMonths) _months.Items.Add(months);
        _months.SelectedIndex = 0;

        var section = new FormSection("Review");
        section.AddRows(
        [
            new FieldRow(new Label
            {
                Text = businessName,
                AutoSize = true,
                Font = Theme.BodyBold,
                ForeColor = Theme.TextPrimary,
                UseMnemonic = false
            })
            { LabelText = "Business" },
            new FieldRow(_reference) { LabelText = "Payment reference", Required = !retryOnly },
            new FieldRow(_months) { LabelText = "Paid months", Required = true }
        ]);
        AddSection(section);

        if (!retryOnly)
        {
            var paymentSection = new FormSection("Payment check");
            paymentSection.AddRow(new FieldRow(_paymentConfirmed) { LabelText = "Received" });
            AddSection(paymentSection);
        }

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _confirm = AddFooterButton(retryOnly ? "Retry" : "Approve", true, DialogResult.None);
        _confirm.Click += (_, _) => Confirm();
        CancelButton = cancel;

        _reference.TextChanged += (_, _) => UpdateAvailability();
        _paymentConfirmed.CheckedChanged += (_, _) => UpdateAvailability();
        UpdateAvailability();
        FitToContent();
    }

    public string PaymentReference => _reference.Text.Trim();

    public int PaidMonths => _months.SelectedItem is int months ? months : 1;

    public bool PaymentConfirmed => _paymentConfirmed.Checked;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DialogResult Result { get; private set; } = DialogResult.Cancel;

    private void Confirm()
    {
        if (!ValidationRules.IsSatisfied(true, _reference.Text)) return;
        if (_paymentConfirmed.Visible && !_paymentConfirmed.Checked) return;
        Result = DialogResult.OK;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdateAvailability()
    {
        var referenceOk = ValidationRules.IsSatisfied(true, _reference.Text);
        var paymentOk = !_paymentConfirmed.Visible || _paymentConfirmed.Checked;
        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(_confirm, true, referenceOk && paymentOk,
                !paymentOk ? "Confirm that the payment was received."
                    : "Enter the payment reference.", true)
        ], _tip);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Renew, or change plan. Both need the paid months and the payment reference.</summary>
public sealed class SubscriptionDialog : DialogBase
{
    private readonly ComboBox _months = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.Body
    };
    private readonly TextBox _reference = new() { Dock = DockStyle.Fill, Font = Theme.Body };
    private readonly ComboBox? _plans;
    private readonly StyledButton _confirm;
    private readonly ToolTip _tip = new();

    public SubscriptionDialog(
        string heading, IReadOnlyList<PlanListItem>? plans, PlanListItem? currentPlan)
    {
        Heading = heading;
        Text = heading;
        foreach (var months in SubscriptionRules.AllowedPaidMonths) _months.Items.Add(months);
        _months.SelectedIndex = 0;

        var rows = new List<FieldRow>();
        if (plans is not null)
        {
            _plans = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Theme.Body
            };
            foreach (var plan in plans.Where(plan => plan.IsActive))
                _plans.Items.Add(new PlanChoice(plan));
            if (_plans.Items.Count == 0)
            {
                _plans.SelectedIndex = -1;
            }
            else if (currentPlan is null)
            {
                _plans.SelectedIndex = 0;
            }
            else
            {
                var currentIndex = _plans.Items.Cast<PlanChoice>()
                    .ToList().FindIndex(choice => choice.Plan.Id == currentPlan.Id);
                _plans.SelectedIndex = currentIndex >= 0 ? currentIndex : 0;
            }
            _plans.SelectedIndexChanged += (_, _) => UpdateAvailability();
            rows.Add(new FieldRow(_plans) { LabelText = "Plan", Required = true });
        }

        rows.Add(new FieldRow(_months) { LabelText = "Paid months", Required = true });
        rows.Add(new FieldRow(_reference) { LabelText = "Payment reference", Required = true });
        var section = new FormSection("Subscription");
        section.AddRows(rows);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _confirm = AddFooterButton("Save", true, DialogResult.None);
        _confirm.Click += (_, _) => Confirm();
        CancelButton = cancel;

        _reference.TextChanged += (_, _) => UpdateAvailability();
        UpdateAvailability();
        FitToContent();
    }

    public int PaidMonths => _months.SelectedItem is int months ? months : 1;

    public string PaymentReference => _reference.Text.Trim();

    public Guid? SelectedPlanId => _plans?.SelectedItem is PlanChoice choice ? choice.Plan.Id : null;

    private void Confirm()
    {
        if (!ValidationRules.IsSatisfied(true, _reference.Text)) return;
        if (_plans is not null && _plans.SelectedItem is not PlanChoice) return;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdateAvailability()
    {
        var referenceOk = ValidationRules.IsSatisfied(true, _reference.Text);
        var planOk = _plans is null || _plans.SelectedItem is PlanChoice;
        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(_confirm, true, referenceOk && planOk,
                !planOk ? "No active plan is available." : "Enter the payment reference.", true)
        ], _tip);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>A plan row in the combo box, shown by name and price.</summary>
    private sealed record PlanChoice(PlanListItem Plan)
    {
        public override string ToString() => $"{Plan.Name} — {Plan.MonthlyPrice:N2} per month";
    }
}

/// <summary>Create or edit a plan.</summary>
public sealed class PlanDialog : DialogBase
{
    private readonly TextBox _name = new() { Dock = DockStyle.Fill, Font = Theme.Body };
    private readonly ComboBox _tier = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.Body
    };
    private readonly NumericUpDown _price = new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Maximum = 1_000_000m,
        ThousandsSeparator = true,
        Font = Theme.Body
    };
    private readonly CheckBox _active = new()
    {
        Text = "Active",
        AutoSize = true,
        Font = Theme.Body,
        Checked = true,
        UseMnemonic = false
    };
    private readonly StyledButton _save;
    private readonly ToolTip _tip = new();

    public PlanDialog(PlanListItem? existing)
    {
        Heading = existing is null ? "New plan" : "Edit plan";
        Text = Heading;
        PlanName = existing?.Name ?? string.Empty;
        _name.Text = PlanName;
        _price.Value = Math.Clamp(existing?.MonthlyPrice ?? 0m, 0m, _price.Maximum);
        _active.Checked = existing?.IsActive ?? true;

        foreach (var tier in Enum.GetValues<Tier>()) _tier.Items.Add(tier);
        var selectedTier = existing is not null && Enum.IsDefined(existing.Tier) ? existing.Tier : Tier.A;
        _tier.SelectedItem = selectedTier;

        var section = new FormSection("Plan");
        section.AddRows(
        [
            new FieldRow(_name) { LabelText = "Name", Required = true },
            new FieldRow(_tier) { LabelText = "Tier", Required = true },
            new FieldRow(_price) { LabelText = "Monthly price", Required = true },
            new FieldRow(_active) { LabelText = "Availability" }
        ]);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _save = AddFooterButton("Save", true, DialogResult.None);
        _save.Click += (_, _) => Confirm();
        CancelButton = cancel;

        _name.TextChanged += (_, _) => UpdateAvailability();
        UpdateAvailability();
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? PlanId { get; init; }

    public string PlanName { get; private set; } = string.Empty;

    public Tier SelectedTier => _tier.SelectedItem is Tier tier ? tier : Tier.A;

    public decimal MonthlyPrice => _price.Value;

    public bool IsActive => _active.Checked;

    private void Confirm()
    {
        if (!ValidationRules.IsSatisfied(true, _name.Text)) return;
        PlanName = _name.Text.Trim();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdateAvailability()
    {
        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(_save, true, ValidationRules.IsSatisfied(true, _name.Text),
                "Enter a plan name.", true)
        ], _tip);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Shows the new login once. The password is not stored anywhere in the app.</summary>
public sealed class CredentialsDialog : DialogBase
{
    public CredentialsDialog(string tenantName, string username, string temporaryPassword,
        DateTime? expiresAtUtc, string heading = "Tenant created")
    {
        Heading = heading;
        Text = heading;
        var usernameBox = ReadOnlyBox(username);
        var passwordBox = ReadOnlyBox(temporaryPassword);

        var section = new FormSection("Hand over once");
        var rows = new List<FieldRow>
        {
            new(new Label
            {
                Text = tenantName,
                AutoSize = true,
                Font = Theme.BodyBold,
                ForeColor = Theme.TextPrimary,
                UseMnemonic = false
            })
            { LabelText = "Tenant" },
            new(usernameBox) { LabelText = "Username" },
            new(passwordBox) { LabelText = "Temporary password" }
        };
        // A reset changes no subscription, so that row is left out there instead of reading "Not set".
        if (expiresAtUtc is { } expiry)
        {
            rows.Add(new FieldRow(new Label
            {
                Text = expiry.ToLocalTime().ToString("MMM d, yyyy"),
                AutoSize = true,
                Font = Theme.Body,
                ForeColor = Theme.TextPrimary
            })
            { LabelText = "Paid until" });
        }
        rows.Add(new FieldRow(new Label
        {
            Text = "This password is shown only once. The Tenant Admin can change it after sign-in: click the name in the top bar, then Change password.",
            AutoSize = true,
            MaximumSize = new Size(LogicalToDeviceUnits(360), 0),
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            UseMnemonic = false
        })
        { LabelText = "Note" });
        section.AddRows(rows);
        AddSection(section);

        var copy = AddFooterButton("Copy", false, DialogResult.None);
        copy.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText($"Username: {username}{Environment.NewLine}Password: {temporaryPassword}");
            }
            catch (ExternalException)
            {
                // The clipboard can be locked by another app; the text is still on screen.
            }
        };
        var close = AddFooterButton("Close", true, DialogResult.OK);
        AcceptButton = close;
        FitToContent();
    }

    private TextBox ReadOnlyBox(string value) => new()
    {
        Dock = DockStyle.Fill,
        Font = Theme.Body,
        ReadOnly = true,
        Text = value
    };
}

/// <summary>
/// Full detail of one tenant registration, including the uploaded payment proof picture.
/// Read-only: actions stay on the Admin Panel list.
/// </summary>
public sealed class RegistrationDetailsDialog : DialogBase
{
    private Bitmap? _preview;

    public RegistrationDetailsDialog(TenantRegistrationDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);
        Heading = $"Registration: {detail.BusinessName}";
        Text = Heading;
        var wrapWidth = LogicalToDeviceUnits(420);

        var business = new FormSection("Business details");
        business.AddRows(
        [
            DetailRow("Business", detail.BusinessName, bold: true),
            DetailRow("Contact person", detail.ContactName),
            DetailRow("Email", detail.Email),
            DetailRow("Phone", detail.Phone),
            DetailRow("Plan", detail.PlanTier is { } tier
                ? $"{detail.PlanName} (Tier {tier})"
                : detail.PlanName),
            DetailRow("Payment reference", detail.PaymentReference),
            DetailRow("Status", detail.Status.ToString()),
            DetailRow("Submitted", detail.SubmittedAtUtc.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture))
        ]);
        AddSection(business);

        var review = new FormSection("Review");
        var reviewRows = new List<FieldRow>
        {
            DetailRow("Reviewed", detail.ReviewedAtUtc is { } reviewedAt
                ? reviewedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture)
                : "Not reviewed yet")
        };
        if (!string.IsNullOrWhiteSpace(detail.RejectionReason))
            reviewRows.Add(DetailRow("Rejection reason", detail.RejectionReason, wrapWidth));
        if (!string.IsNullOrWhiteSpace(detail.ProvisioningNote))
            reviewRows.Add(DetailRow("Provisioning note", detail.ProvisioningNote, wrapWidth));
        reviewRows.Add(DetailRow("Tenant", detail.TenantName
            ?? detail.TenantId?.ToString() ?? "No tenant yet"));
        review.AddRows(reviewRows);
        AddSection(review);

        var proof = new FormSection("Payment proof picture");
        if (detail.PaymentProofImage is { Length: > 0 } bytes)
        {
            var fileName = string.IsNullOrWhiteSpace(detail.PaymentProofFileName)
                ? "payment-proof"
                : detail.PaymentProofFileName;
            var preview = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Theme.SurfaceAlt,
                Height = LogicalToDeviceUnits(240),
                TabStop = false
            };
            try
            {
                using var stream = new MemoryStream(bytes, writable: false);
                using var image = Image.FromStream(stream);
                _preview = new Bitmap(image);
                preview.Image = _preview;
            }
            catch (Exception ex) when (ex is ArgumentException or ExternalException)
            {
                _preview = null;
            }

            if (_preview is null)
            {
                proof.AddRow(DetailRow("Picture", "The uploaded picture cannot be shown.", wrapWidth));
            }
            else
            {
                var host = new Panel
                {
                    Dock = DockStyle.Fill,
                    Height = LogicalToDeviceUnits(240),
                    Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceSm)),
                    BackColor = Theme.SurfaceAlt
                };
                host.Controls.Add(preview);
                proof.AddRow(new FieldRow(host) { LabelText = "Picture" });
                proof.AddRow(DetailRow("File", $"{fileName} ({Math.Max(1, bytes.Length / 1024)} KB)"));
            }
        }
        else
        {
            proof.AddRow(DetailRow("Picture", "No payment proof picture was uploaded."));
        }
        AddSection(proof);

        var close = AddFooterButton("Close", true, DialogResult.OK);
        AcceptButton = close;
        CancelButton = close;
        FitToContent();
    }

    private static FieldRow DetailRow(string label, string value, int? wrapWidth = null, bool bold = false) =>
        new(new Label
        {
            Text = value,
            AutoSize = true,
            MaximumSize = wrapWidth is { } width ? new Size(width, 0) : Size.Empty,
            Font = bold ? Theme.BodyBold : Theme.Body,
            ForeColor = Theme.TextPrimary,
            UseMnemonic = false
        })
        { LabelText = label };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _preview?.Dispose();
            _preview = null;
        }
        base.Dispose(disposing);
    }
}
