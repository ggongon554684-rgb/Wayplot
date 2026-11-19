using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.UI;

namespace WayPlot.Views;

public partial class OwnerDialog : Form
{
    private readonly OwnerDto? _editingOwner;

    public OwnerDialog(OwnerDto? owner = null)
    {
        InitializeComponent();
        _editingOwner = owner;
        if (owner is not null)
        {
            Text = "Edit owner";
            lblTitle.Text = "Edit owner";
            btnSave.Text = "Save changes";
            txtName.Text = owner.Name;
            txtPhone.Text = owner.Phone;
            txtEmail.Text = owner.Email ?? string.Empty;
            chkListingAgreement.Checked = owner.ListingAgreementOnFile;
        }
        BackColor = Theme.Page;
        Font = Theme.Body;
        lblTitle.Font = Theme.Heading;
        lblTitle.ForeColor = Theme.Navy;
        lblError.ForeColor = Color.Firebrick;
        ButtonStyle.Apply(btnSave, primary: true);
        ButtonStyle.Apply(btnCancel, primary: false);
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveOwnerAsync, "Could not save the owner. Try again.");
        btnCancel.Click += (_, _) => Close();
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
            lblError.Text = "Enter the owner's name.";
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
                lblError.Text = result.Message;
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
