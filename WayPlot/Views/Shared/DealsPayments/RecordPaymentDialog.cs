using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.DealsPayments;

public partial class RecordPaymentDialog : DialogBase
{
    private static readonly PaymentMethod[] Methods = Enum.GetValues<PaymentMethod>();
    private readonly FieldRow _errorRow;
    private DealListItem? _deal;
    private decimal? _prefillAmount;

    public RecordPaymentDialog()
    {
        Heading = "Record payment";
        Text = "Record payment";

        lblDeal = new Label { AutoSize = true, Font = Theme.BodyBold, ForeColor = Theme.TextPrimary };
        lblBalance = new Label { AutoSize = true, Font = Theme.Small, ForeColor = Theme.TextMuted };
        dtpPaidAt = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short };
        txtReceipt = new TextBox { Dock = DockStyle.Fill, MaxLength = 50 };
        nudAmount = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Minimum = 0M,
            Maximum = 9999999999999999.99m,
            ThousandsSeparator = true
        };
        cboMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _errorRow = new FieldRow(new Label { AutoSize = true }) { LabelText = "Message" };

        foreach (var method in Methods)
            cboMethod.Items.Add(EnumText.Pretty(method));
        cboMethod.SelectedIndex = 0;

        var section = new FormSection("Payment details");
        section.AddRows([
            new FieldRow(lblDeal) { LabelText = "Selected deal" },
            new FieldRow(lblBalance),
            new FieldRow(dtpPaidAt) { LabelText = "Payment date", Required = true },
            new FieldRow(txtReceipt) { LabelText = "Receipt number" },
            new FieldRow(nudAmount) { LabelText = "Amount (partial payments allowed)", Required = true },
            new FieldRow(cboMethod) { LabelText = "Payment method", Required = true },
            _errorRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // SaveAsync sets OK only after a successful save, so the button itself stays None.
        btnSave = AddFooterButton("Record payment", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the payment. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DealListItem? Deal
    {
        set
        {
            _deal = value;
            if (value is null) return;

            lblDeal.Text = $"{value.ContactName} — {value.ParcelLabel}";
            lblBalance.Text = $"Remaining balance: ₱{value.RemainingBalance.ToString("N2", CultureInfo.InvariantCulture)}";
            nudAmount.Value = Math.Min(value.RemainingBalance, nudAmount.Maximum);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<RecordPaymentRequest, Task<ServiceResult<PaymentListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? PrefillAmount
    {
        get => _prefillAmount;
        set
        {
            _prefillAmount = value;
            if (value is > 0)
                nudAmount.Value = Math.Min(value.Value, nudAmount.Maximum);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<PaymentListItem>? Result { get; private set; }

    private async Task SaveAsync()
    {
        if (_deal is null || SaveHandler is null || cboMethod.SelectedIndex < 0 || cboMethod.SelectedIndex >= Methods.Length)
            return;

        _errorRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            var result = await SaveHandler(new RecordPaymentRequest(
                _deal.Id, nudAmount.Value, dtpPaidAt.Value, Methods[cboMethod.SelectedIndex], txtReceipt.Text));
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
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }
}
