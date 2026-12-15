using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Staff.DataCollection;

public partial class OwnerDialog : DialogBase
{
    private readonly OwnerDto? _editingOwner;
    private readonly FieldRow _nameRow;

    public OwnerDialog(OwnerDto? owner = null)
    {
        _editingOwner = owner;
        Heading = owner is null ? "New owner" : "Edit owner";
        Text = owner is null ? "Owner" : "Edit owner";

        txtName = new TextBox { Dock = DockStyle.Fill };
        txtPhone = new TextBox { Dock = DockStyle.Fill };
        txtEmail = new TextBox { Dock = DockStyle.Fill };
        chkListingAgreement = new CheckBox
        {
            AutoSize = true,
            Text = "Listing agreement on file",
            UseMnemonic = false
        };

        _nameRow = new FieldRow(txtName) { LabelText = "Name", Required = true };
        var section = new FormSection("Owner details");
        section.AddRows([
            _nameRow,
            new FieldRow(txtPhone) { LabelText = "Phone" },
            new FieldRow(txtEmail) { LabelText = "Email" },
            new FieldRow(chkListingAgreement)
        ]);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.None);
        // DialogResult.None: SaveOwnerAsync sets OK itself only after the service answers.
        btnSave = AddFooterButton(owner is null ? "Save owner" : "Save changes", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = cancel;
        cancel.Click += (_, _) => Close();

        if (owner is not null)
        {
            txtName.Text = owner.Name;
            txtPhone.Text = owner.Phone;
            txtEmail.Text = owner.Email ?? string.Empty;
            chkListingAgreement.Checked = owner.ListingAgreementOnFile;
        }

        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveOwnerAsync, "Could not save the owner. Try again.");
        cancel.Click += (_, _) => Close();
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CreateOwnerRequest? OwnerRequest { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<UpdateOwnerRequest, Task<ServiceResult<OwnerDto>>>? UpdateHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<OwnerDto>? UpdatedOwner { get; private set; }

    private async Task SaveOwnerAsync()
    {
        var name = txtName.Text.Trim();
        if (name.Length == 0)
        {
            _nameRow.SetError("Enter the owner's name.");
            return;
        }

        if (_editingOwner is { } existing)
        {
            if (UpdateHandler is null) return;
            var result = await UpdateHandler(new UpdateOwnerRequest(
                existing.Id,
                name,
                txtPhone.Text.Trim(),
                txtEmail.Text.Trim(),
                chkListingAgreement.Checked));
            if (!result.Ok)
            {
                _nameRow.SetError(result.Message);
                return;
            }

            UpdatedOwner = result;
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        OwnerRequest = new CreateOwnerRequest(
            name,
            txtPhone.Text.Trim(),
            txtEmail.Text.Trim(),
            chkListingAgreement.Checked);
        DialogResult = DialogResult.OK;
        Close();
    }
}
