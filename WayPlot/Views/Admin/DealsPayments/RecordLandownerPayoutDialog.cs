using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI;
using WayPlot.domain.Contracts.Admin.DealsPayments;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.DealsPayments;

public partial class RecordLandownerPayoutDialog : DialogBase
{
    private static readonly CultureInfo PhilippineCulture = CultureInfo.GetCultureInfo("en-PH");
    private readonly FieldRow _errorRow;
    private DealListItem? _deal;

    public RecordLandownerPayoutDialog()
    {
        Heading = "Record landowner payout";
        Text = "Record landowner payout";

        lblDeal = new Label { AutoSize = true, Font = Theme.Small, ForeColor = Theme.TextMuted };
        lblOwner = new Label { AutoSize = true, Font = Theme.BodyBold, ForeColor = Theme.TextPrimary };
        lblRemaining = new Label { AutoSize = true, Font = Theme.BodyBold, ForeColor = Theme.TextPrimary };
        dtpPaidDate = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short };
        nudAmount = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Minimum = 0M,
            Maximum = LandownerPayoutRules.MaximumAmount,
            ThousandsSeparator = true
        };
        txtReference = new TextBox { Dock = DockStyle.Fill, MaxLength = 100 };
        _errorRow = new FieldRow(new Label { AutoSize = true }) { LabelText = "Message" };

        dtpPaidDate.Value = DateTime.Today;
        dtpPaidDate.MaxDate = DateTime.Today;

        var section = new FormSection("Payout details");
        section.AddRows([
            new FieldRow(lblDeal) { LabelText = "Selected deal" },
            new FieldRow(lblOwner) { LabelText = "Landowner" },
            new FieldRow(lblRemaining),
            new FieldRow(dtpPaidDate) { LabelText = "Paid date", Required = true },
            new FieldRow(nudAmount) { LabelText = "Amount", Required = true },
            new FieldRow(txtReference) { LabelText = "Reference (required, maximum 100 characters)", Required = true },
            _errorRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // SaveAsync sets OK only after a successful save, so the button itself stays None.
        btnSave = AddFooterButton("Record payout", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Click += (_, _) =>
            AsyncUiEvent.Run(this, SaveAsync, "Could not record the landowner payout. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DealListItem? Deal
    {
        set
        {
            _deal = value;
            if (value is not null)
                lblDeal.Text = $"{value.ContactName} — {value.ParcelLabel}";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? OwnerName
    {
        set => lblOwner.Text = value ?? "Landowner";
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal RemainingPayable
    {
        set
        {
            var maximum = Math.Min(Math.Max(0, value), LandownerPayoutRules.MaximumAmount);
            nudAmount.Maximum = maximum;
            nudAmount.Value = maximum;
            lblRemaining.Text = $"Remaining payable: ₱{value.ToString("N2", PhilippineCulture)}";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<RecordLandownerPayoutRequest, Task<ServiceResult<LandownerPayoutListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<LandownerPayoutListItem>? Result { get; private set; }

    private async Task SaveAsync()
    {
        if (_deal is null || SaveHandler is null)
            return;

        _errorRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            var result = await SaveHandler(new RecordLandownerPayoutRequest(
                _deal.Id, nudAmount.Value, dtpPaidDate.Value, txtReference.Text));
            if (IsDisposed) return;
            if (!result.Ok)
            {
                _errorRow.SetError(result.Message);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;
        }
        finally
        {
            if (!IsDisposed && DialogResult != DialogResult.OK)
                btnSave.Enabled = true;
        }
    }
}
