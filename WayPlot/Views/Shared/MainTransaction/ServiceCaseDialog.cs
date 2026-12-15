using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.MainTransaction;

public sealed record ServiceCaseDialogOption(
    Guid? Id, string Label, Guid? LeadId = null, Guid? ParcelId = null)
{
    public override string ToString() => Label;
}

public partial class ServiceCaseDialog : DialogBase
{
    private readonly StyledButton _save;
    private readonly StyledButton _cancel;
    private readonly FieldRow _errorRow;
    private readonly ToolTip _toolTip = new();
    private Guid? _contactId;
    private Guid? _ownerId;

    public ServiceCaseDialog()
    {
        InitializeComponent();
        Heading = "Record case";
        txtSummary.MinimumSize = new Size(0, LogicalToDeviceUnits(Theme.ControlHeight));
        txtDetails.MinimumSize = new Size(0, LogicalToDeviceUnits(120));
        dtpOccurredAt.Format = DateTimePickerFormat.Custom;
        dtpOccurredAt.CustomFormat = "yyyy-MM-dd HH:mm";
        dtpOccurredAt.ShowUpDown = true;
        dtpOccurredAt.Value = DateTime.Now;
        // The row only carries validation text, so it stays out of the way until something fails.
        _errorRow = new FieldRow(new Label { AutoSize = true })
        {
            LabelText = "Message",
            Visible = false
        };
        layout.RowCount++;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_errorRow, 0, layout.RowCount - 1);
        layout.SetColumnSpan(_errorRow, 2);

        foreach (var kind in Enum.GetValues<ServiceCaseKind>())
            cboKind.Items.Add(new CaseKindOption(kind, EnumText.Pretty(kind)));
        foreach (var channel in Enum.GetValues<InteractionChannel>())
            cboChannel.Items.Add(new CaseChannelOption(channel, EnumText.Pretty(channel)));
        cboKind.SelectedIndex = 0;
        cboChannel.SelectedIndex = 0;
        cboRating.Items.Add(new RatingOption(null, "No rating"));
        for (var rating = 1; rating <= 5; rating++)
            cboRating.Items.Add(new RatingOption(rating, rating.ToString()));
        cboRating.SelectedIndex = 0;

        cboKind.SelectedIndexChanged += (_, _) => UpdateKindFields();
        UpdateKindFields();
        _cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _save = AddFooterButton("Record case", true, DialogResult.None);
        _save.Click += (_, _) => AsyncUiEvent.Run(
            this, SaveAsync, "Could not record the case. Try again.");
        AcceptButton = _save;
        CancelButton = _cancel;
        ButtonStyle.Apply(_save, true);
        FitToContent();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _toolTip.Dispose();
        base.Dispose(disposing);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<RecordServiceCaseRequest, Task<ServiceResult<ServiceCaseListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<ServiceCaseListItem>? Result { get; private set; }

    public void Configure(
        Guid? contactId,
        Guid? ownerId,
        IReadOnlyList<ServiceCaseDialogOption> leads,
        IReadOnlyList<ServiceCaseDialogOption> parcels,
        IReadOnlyList<ServiceCaseDialogOption> deals,
        IReadOnlyList<ServiceCaseDialogOption> staff,
        Guid? initialLeadId = null,
        Guid? initialParcelId = null,
        ServiceCaseKind? initialKind = null)
    {
        _contactId = contactId;
        _ownerId = ownerId;
        FillOptions(cboLead, "No lead", leads, initialLeadId);
        FillOptions(cboParcel, "No parcel", parcels, initialParcelId);
        FillOptions(cboDeal, "No deal", deals, null);
        FillOptions(cboSubjectStaff, "Not specified", staff, null);
        SetAvailability(cboLead, contactId is not null, "A lead can be selected only for a contact.");
        SetAvailability(cboDeal, contactId is not null, "A deal can be selected only for a contact.");
        SetAvailability(cboParcel, contactId is not null || ownerId is not null,
            "Choose a contact or landowner first.");

        // The Contacts screen opens this dialog from a "Record complaint" or "Record feedback" button,
        // so the kind is already chosen; the combo still lets it be changed.
        if (initialKind is { } kind)
        {
            var index = Array.FindIndex(Enum.GetValues<ServiceCaseKind>(), value => value == kind);
            if (index >= 0) cboKind.SelectedIndex = index;
        }
    }

    private static void FillOptions(
        ComboBox combo, string emptyLabel, IReadOnlyList<ServiceCaseDialogOption> options, Guid? selectedId)
    {
        combo.Items.Clear();
        combo.Items.Add(new ServiceCaseDialogOption(null, emptyLabel));
        foreach (var option in options)
            combo.Items.Add(option);
        combo.SelectedIndex = 0;
        if (selectedId is { } id)
            for (var index = 1; index < combo.Items.Count; index++)
                if (combo.Items[index] is ServiceCaseDialogOption item && item.Id == id)
                {
                    combo.SelectedIndex = index;
                    break;
                }
    }

    private void UpdateKindFields()
    {
        var kind = (cboKind.SelectedItem as CaseKindOption)?.Kind;
        var isFeedback = kind == ServiceCaseKind.Feedback;
        var isComplaint = kind == ServiceCaseKind.Complaint;
        SetAvailability(cboRating, isFeedback, "Rating is available for Feedback.");
        SetAvailability(cboSubjectStaff, isComplaint, "Choose Complaint to name a staff member.");
        if (!isFeedback && cboRating.Items.Count > 0) cboRating.SelectedIndex = 0;
        if (!isComplaint && cboSubjectStaff.Items.Count > 0) cboSubjectStaff.SelectedIndex = 0;
    }

    private void SetAvailability(Control control, bool enabled, string reason)
    {
        control.Enabled = enabled;
        control.ForeColor = enabled ? Theme.TextPrimary : Theme.DisabledText;
        control.BackColor = enabled ? Theme.Surface : Theme.DisabledBack;
        _toolTip.SetToolTip(control, enabled ? null : reason);
    }

    private async Task SaveAsync()
    {
        if (SaveHandler is null)
        {
            ShowError("Case recording is unavailable.");
            return;
        }
        if (cboKind.SelectedItem is not CaseKindOption kind
            || cboChannel.SelectedItem is not CaseChannelOption channel)
        {
            ShowError("Choose a kind and channel.");
            return;
        }
        var selectedLead = Selected(cboLead);
        var selectedParcel = Selected(cboParcel);
        var selectedDeal = Selected(cboDeal);
        var rating = (cboRating.SelectedItem as RatingOption)?.Rating;
        var request = new RecordServiceCaseRequest(
            kind.Kind,
            _contactId,
            _ownerId,
            selectedLead?.Id ?? selectedDeal?.LeadId,
            selectedParcel?.Id ?? selectedDeal?.ParcelId ?? selectedLead?.ParcelId,
            selectedDeal?.Id,
            channel.Channel,
            dtpOccurredAt.Value.ToUniversalTime(),
            txtSummary.Text,
            txtDetails.Text,
            rating,
            kind.Kind == ServiceCaseKind.Complaint ? Selected(cboSubjectStaff)?.Id : null);
        ClearError();
        _save.Enabled = false;
        try
        {
            var result = await SaveHandler(request);
            if (IsDisposed) return;
            if (!result.Ok)
            {
                ShowError(result.Message);
                return;
            }
            Result = result;
            DialogResult = DialogResult.OK;
        }
        finally
        {
            if (!IsDisposed) _save.Enabled = true;
        }
    }

    private void ShowError(string message)
    {
        _errorRow.SetError(message);
        _errorRow.Visible = true;
        FitToContent();
    }

    private void ClearError()
    {
        _errorRow.ClearError();
        _errorRow.Visible = false;
    }

    private static ServiceCaseDialogOption? Selected(ComboBox combo) =>
        combo.SelectedItem is ServiceCaseDialogOption { Id: not null } option ? option : null;

    private sealed record RatingOption(int? Rating, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record CaseKindOption(ServiceCaseKind Kind, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record CaseChannelOption(InteractionChannel Channel, string Label)
    {
        public override string ToString() => Label;
    }
}
