using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.Common;

public partial class CompanyProfileDialog : DialogBase
{
    private readonly FieldRow _errorRow;
    private CompanyProfileVersion? _current;

    public CompanyProfileDialog()
    {
        Heading = "Company profile";
        Text = "Company profile";
        // The dialog is reached from the account menu as well as the Team screen, so the heading
        // says what the details are for instead of only naming the feature.

        txtName = new TextBox { Dock = DockStyle.Fill, MaxLength = 150 };
        txtContactNumbers = new TextBox { Dock = DockStyle.Fill, MaxLength = 200 };
        txtEmail = new TextBox { Dock = DockStyle.Fill, MaxLength = 254 };
        txtAddress = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MaxLength = 500,
            MinimumSize = new Size(0, LogicalToDeviceUnits(96))
        };
        lblVersion = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted
        };
        _errorRow = new FieldRow(new Label { AutoSize = true }) { LabelText = "Message" };

        var section = new FormSection("Company details");
        section.AddRows([
            new FieldRow(new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                MaximumSize = new Size(LogicalToDeviceUnits(520), 0),
                Text = "These details appear on the documents and CSV files this workspace produces.",
                UseMnemonic = false
            }),
            new FieldRow(txtName) { LabelText = "Company name", Required = true },
            new FieldRow(txtContactNumbers) { LabelText = "Contact numbers" },
            new FieldRow(txtEmail) { LabelText = "Email" },
            new FieldRow(txtAddress) { LabelText = "Address shown on documents" },
            new FieldRow(lblVersion) { LabelText = "Saved version" },
            _errorRow
        ]);
        AddSection(section);

        toolTip = new ToolTip();
        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // The save result sets DialogResult.OK itself, so the button keeps DialogResult.None.
        btnSave = AddFooterButton("Save profile", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Click += (_, _) =>
            AsyncUiEvent.Run(this, SaveAsync, "The company profile could not be saved. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CompanyProfileSnapshot Profile
    {
        set
        {
            _current = value.Current;
            if (_current is not { } current)
            {
                lblVersion.Text = "Not saved yet (version 0).";
                return;
            }
            txtName.Text = current.Name;
            txtContactNumbers.Text = current.ContactNumbers;
            txtEmail.Text = current.Email;
            txtAddress.Text = current.Address;
            lblVersion.Text = $"Version {current.Version}; last changed by {current.ChangedBy} " +
                $"on {current.ChangedAtUtc.ToLocalTime():g}.";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsReadOnly
    {
        set
        {
            txtName.ReadOnly = value;
            txtContactNumbers.ReadOnly = value;
            txtEmail.ReadOnly = value;
            txtAddress.ReadOnly = value;
            ButtonStyle.ApplyAvailability(
                [new(btnSave, true, !value,
                    value ? "Only a Tenant Admin can save the company profile." : null, true)],
                toolTip);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CompanyProfileRequest, Task<ServiceResult<CompanyProfileSnapshot>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<CompanyProfileSnapshot>? Result { get; private set; }

    private async Task SaveAsync()
    {
        if (SaveHandler is null) return;
        btnSave.Enabled = false;
        _errorRow.ClearError();
        try
        {
            var result = await SaveHandler(new CompanyProfileRequest(
                txtName.Text,
                txtContactNumbers.Text,
                txtEmail.Text,
                txtAddress.Text,
                _current?.Version ?? 0));
            Result = result;
            if (IsDisposed) return;
            if (!result.Ok)
            {
                _errorRow.SetError(result.Message);
                return;
            }
            DialogResult = DialogResult.OK;
        }
        catch (Exception)
        {
            if (!IsDisposed)
                _errorRow.SetError("The company profile could not be saved. Reload and try again.");
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }
}
