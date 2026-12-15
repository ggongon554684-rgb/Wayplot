using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Staff.DealsPayments;

public partial class CreateDealDialog : DialogBase
{
    private IReadOnlyList<DealCandidateItem> _candidates = [];
    private readonly FieldRow _leadRow;
    private readonly FieldRow _priceRow;
    private readonly FieldRow _installmentRow;
    private readonly FieldRow _dueDayRow;

    public CreateDealDialog()
    {
        Heading = "Request Closed";
        Text = "Request Closed";

        cboLead = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cboPaymentPlan = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        nudPrice = NewMoneyInput();
        nudDiscount = NewMoneyInput();
        nudReservationFee = NewMoneyInput();
        nudDownPayment = NewMoneyInput();
        nudLatePenalty = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Minimum = 0M,
            Maximum = 100M,
            Increment = 0.5M
        };
        nudInstallmentCount = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1M,
            Maximum = 120M,
            Value = 12M
        };
        nudDueDay = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1M,
            Maximum = 31M,
            Value = 1M
        };

        _leadRow = new FieldRow(cboLead) { LabelText = "Eligible lead", Required = true };
        _priceRow = new FieldRow(nudPrice) { LabelText = "Final deal price", Required = true };
        _installmentRow = new FieldRow(nudInstallmentCount) { LabelText = "Number of installments", Required = true };
        _dueDayRow = new FieldRow(nudDueDay) { LabelText = "Monthly due day", Required = true };

        var section = new FormSection("Deal details");
        section.AddRows([
            _leadRow,
            new FieldRow(nudDiscount) { LabelText = "Discount" },
            new FieldRow(nudReservationFee) { LabelText = "Reservation fee" },
            new FieldRow(nudDownPayment) { LabelText = "Down payment amount" },
            new FieldRow(nudLatePenalty) { LabelText = "Late penalty (% per month)" },
            new FieldRow(cboPaymentPlan) { LabelText = "Payment plan", Required = true },
            _installmentRow,
            _dueDayRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        btnSave = AddFooterButton("Request Closed", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        cboLead.SelectedIndexChanged += (_, _) => SelectCandidate();
        cboPaymentPlan.SelectedIndexChanged += (_, _) => UpdatePlanFields();
        cboPaymentPlan.Items.AddRange(["Full payment", "Installment plan"]);
        cboPaymentPlan.SelectedIndex = 0;
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the deal. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<DealCandidateItem> Candidates
    {
        set
        {
            _candidates = value;
            cboLead.Items.Clear();
            foreach (var candidate in _candidates)
                cboLead.Items.Add($"{candidate.ContactName} — {candidate.ParcelLabel}");
            cboLead.SelectedIndex = _candidates.Count == 0 ? -1 : 0;
            _leadRow.LabelText = _candidates.Count == 0
                ? "Eligible lead"
                : $"{_candidates[0].ClosingStageName} lead";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CreateDealRequest, Task<ServiceResult<DealListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<DealListItem>? Result { get; private set; }

    private static NumericUpDown NewMoneyInput() => new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Maximum = 9999999999999999.99m,
        ThousandsSeparator = true
    };

    private void SelectCandidate()
    {
        if (cboLead.SelectedIndex < 0 || cboLead.SelectedIndex >= _candidates.Count) return;
        var candidate = _candidates[cboLead.SelectedIndex];
        var defaultPrice = candidate.OfferAmount is > 0 ? candidate.OfferAmount.Value : candidate.ParcelPrice;
        nudPrice.Value = Math.Clamp(defaultPrice, nudPrice.Minimum, nudPrice.Maximum);
        nudDiscount.Value = 0;
        nudReservationFee.Value = Math.Clamp(candidate.ReservationFee, nudReservationFee.Minimum, nudReservationFee.Maximum);
        nudDownPayment.Value = 0;
        UpdatePlanFields();
    }

    private void UpdatePlanFields()
    {
        var installment = cboPaymentPlan.SelectedIndex == 1;
        _installmentRow.Visible = nudInstallmentCount.Visible = installment;
        _dueDayRow.Visible = nudDueDay.Visible = installment;
    }

    private async Task SaveAsync()
    {
        if (SaveHandler is null || cboLead.SelectedIndex < 0 || cboLead.SelectedIndex >= _candidates.Count)
            return;

        _leadRow.ClearError();
        _priceRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            var candidate = _candidates[cboLead.SelectedIndex];
            var result = await SaveHandler(new CreateDealRequest(
                candidate.LeadId,
                nudPrice.Value,
                nudDiscount.Value,
                nudReservationFee.Value,
                nudDownPayment.Value,
                cboPaymentPlan.SelectedIndex == 1,
                cboPaymentPlan.SelectedIndex == 1 ? decimal.ToInt32(nudInstallmentCount.Value) : 0,
                cboPaymentPlan.SelectedIndex == 1 ? decimal.ToInt32(nudDueDay.Value) : 1,
                nudLatePenalty.Value));
            if (IsDisposed) return;
            if (!result.Ok)
            {
                _leadRow.SetError(result.Message);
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
