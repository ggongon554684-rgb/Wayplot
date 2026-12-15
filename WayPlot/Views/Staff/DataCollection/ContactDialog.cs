using Microsoft.Data.SqlClient;
using System.ComponentModel;
using System.Data;
using System.Xml.Linq;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Staff.DataCollection;

/// <summary>The New contact dialog. Fields are FieldRows in a FormSection with inline validation,
/// and the actions are themed footer buttons (S5/M8). It checks nothing itself:
/// every rule (name, phone format, consent, duplicates) lives in ContactService, and its message is shown here.</summary>
public partial class ContactDialog : DialogBase
{
    private static readonly LeadSource[] Sources = Enum.GetValues<LeadSource>()
        .Where(source => source != LeadSource.Import)
        .ToArray();
    private static readonly ContactType[] Types = [ContactType.Customer, ContactType.Landowner];
    private ContactReferralOptions _referralOptions = new([], []);
    private readonly ContactListItem? _editingContact;
    private readonly FieldRow _nameRow;
    private readonly FieldRow _sourceRow;
    private readonly FieldRow _typeRow;
    private readonly FieldRow _referrerTypeRow;
    private readonly FieldRow _referrerChoiceRow;
    private readonly FieldRow _referrerNameRow;
    private readonly FieldRow _referrerPhoneRow;
    private readonly FieldRow _noteRow;

    public ContactDialog(ContactListItem? contact = null)
    {
        _editingContact = contact;
        Heading = contact is null ? "New contact" : "Edit contact";
        Text = contact is null ? "New contact" : "Edit contact";

        txtName = NewText(150);
        txtPhone = NewText();
        txtEmail = NewText(200);
        cboSource = NewCombo();
        cboType = NewCombo();
        cboReferrerType = NewCombo();
        cboReferrerChoice = NewCombo();
        txtReferrerName = NewText(150);
        txtReferrerPhone = NewText();
        txtNote = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MinimumSize = new Size(0, LogicalToDeviceUnits(72))
        };
        chkSms = new CheckBox
        {
            AutoSize = true,
            Text = "OK to send SMS (needs a mobile number)",
            UseMnemonic = false
        };
        chkEmail = new CheckBox
        {
            AutoSize = true,
            Text = "OK to send email (needs an email address)",
            UseMnemonic = false
        };

        _nameRow = new FieldRow(txtName) { LabelText = "Full name", Required = true };
        var phoneRow = new FieldRow(txtPhone) { LabelText = "Mobile number (example: 0917 123 4567)" };
        var emailRow = new FieldRow(txtEmail) { LabelText = "Email" };
        _sourceRow = new FieldRow(cboSource) { LabelText = "How they found you" };
        _typeRow = new FieldRow(cboType) { LabelText = "Contact type" };
        _referrerTypeRow = new FieldRow(cboReferrerType) { LabelText = "Referred by (optional)" };
        _referrerChoiceRow = new FieldRow(cboReferrerChoice) { LabelText = "Choose referrer" };
        _referrerNameRow = new FieldRow(txtReferrerName) { LabelText = "Outside referrer's name" };
        _referrerPhoneRow = new FieldRow(txtReferrerPhone) { LabelText = "Outside referrer's mobile number" };
        var smsRow = new FieldRow(chkSms);
        var emailConsentRow = new FieldRow(chkEmail);
        _noteRow = new FieldRow(txtNote) { LabelText = "Note (kept only if this person already exists)" };

        var section = new FormSection("Contact details");
        section.AddRows([
            _nameRow, phoneRow, emailRow, _sourceRow, _typeRow,
            _referrerTypeRow, _referrerChoiceRow, _referrerNameRow, _referrerPhoneRow,
            smsRow, emailConsentRow, _noteRow
        ]);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // DialogResult.None is deliberate: SaveAsync sets OK itself only after the service answers.
        btnSave = AddFooterButton(contact is null ? "Save contact" : "Save changes", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = cancel;

        foreach (var source in Sources) cboSource.Items.Add(EnumText.Pretty(source));
        foreach (var type in Types) cboType.Items.Add(EnumText.Pretty(type));
        cboSource.SelectedIndex = 0;
        cboType.SelectedIndex = Math.Max(0, Array.IndexOf(Types, ContactType.Customer));
        cboReferrerType.Items.AddRange(["None", "Existing contact", "Staff member", "Other person"]);
        cboReferrerType.SelectedIndex = 0;

        cboReferrerType.SelectedIndexChanged += (_, _) => UpdateReferrerControls();
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the contact. Try again.");
        cancel.Click += (_, _) => Close();

        if (contact is not null)
        {
            txtName.Text = contact.FullName;
            txtPhone.Text = contact.Phone ?? string.Empty;
            txtEmail.Text = contact.Email ?? string.Empty;
            chkSms.Checked = contact.ConsentSms;
            chkEmail.Checked = contact.ConsentEmail;
            _sourceRow.Visible = false;
            _typeRow.Visible = false;
            _referrerTypeRow.Visible = false;
            _referrerChoiceRow.Visible = false;
            _referrerNameRow.Visible = false;
            _referrerPhoneRow.Visible = false;
            _noteRow.Visible = false;
            ContentPanel.PerformLayout();
        }

        FitToContent();
    }

    /// <summary>Set by the screen that opens the dialog. The Designer never saves it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CaptureContactRequest, Task<ServiceResult<CaptureContactResult>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<UpdateContactRequest, Task<ServiceResult<ContactListItem>>>? UpdateHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ContactReferralOptions ReferralOptions
    {
        set
        {
            _referralOptions = value;
            UpdateReferrerControls();
        }
    }

    /// <summary>The service's answer after a successful save (including "matched an existing contact").</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<CaptureContactResult>? Result { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<ContactListItem>? UpdatedContact { get; private set; }

    private static TextBox NewText(int maxLength = 0) => new()
    {
        Dock = DockStyle.Fill,
        MaxLength = maxLength
    };

    private static ComboBox NewCombo() => new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private void UpdateReferrerControls()
    {
        if (cboReferrerType.SelectedIndex < 0) return;

        var type = cboReferrerType.SelectedIndex;
        var choices = type == 1 ? _referralOptions.Contacts
            : type == 2 ? _referralOptions.Staff
            : Array.Empty<ReferralChoice>();
        cboReferrerChoice.Items.Clear();
        foreach (var choice in choices)
            cboReferrerChoice.Items.Add(choice);

        var useChoice = type is 1 or 2;
        var useOther = type == 3;
        _referrerChoiceRow.Visible = useChoice;
        _referrerNameRow.Visible = useOther;
        _referrerPhoneRow.Visible = useOther;
        ContentPanel.PerformLayout();
    }

    private async Task SaveAsync()
    {
        if (_editingContact is null && SaveHandler is null
            || _editingContact is not null && UpdateHandler is null)
            return;

        _nameRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            if (_editingContact is { } existing)
            {
                var updateResult = await UpdateHandler!(new UpdateContactRequest(
                    existing.Id,
                    txtName.Text,
                    txtPhone.Text,
                    txtEmail.Text,
                    chkSms.Checked,
                    chkEmail.Checked));
                if (!updateResult.Ok)
                {
                    _nameRow.SetError(updateResult.Message);
                    return;
                }

                UpdatedContact = updateResult;
                DialogResult = DialogResult.OK;
                return;
            }

            Guid? referrerContactId = null;
            Guid? referrerStaffId = null;
            string? referrerName = null;
            string? referrerPhone = null;
            if (cboReferrerType.SelectedIndex == 1 && cboReferrerChoice.SelectedItem is ReferralChoice contact)
                referrerContactId = contact.Id;
            else if (cboReferrerType.SelectedIndex == 2 && cboReferrerChoice.SelectedItem is ReferralChoice staff)
                referrerStaffId = staff.Id;
            else if (cboReferrerType.SelectedIndex == 3)
            {
                referrerName = txtReferrerName.Text;
                referrerPhone = txtReferrerPhone.Text;
            }

            var request = new CaptureContactRequest(
                txtName.Text,
                txtPhone.Text,
                txtEmail.Text,
                Sources[cboSource.SelectedIndex],
                Types[cboType.SelectedIndex],
                chkSms.Checked,
                chkEmail.Checked,
                txtNote.Text,
                ReferrerContactId: referrerContactId,
                ReferrerStaffId: referrerStaffId,
                ReferrerName: referrerName,
                ReferrerPhone: referrerPhone);

            var result = await SaveHandler!(request);
            if (!result.Ok)
            {
                _nameRow.SetError(result.Message);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;   // closes the dialog
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }
}
