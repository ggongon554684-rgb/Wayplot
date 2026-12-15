using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Admin.DealsPayments;

public sealed record TerminateDealDialogResult(
    string Reason,
    DealMoneyOutcome MoneyOutcome,
    decimal? RefundedAmount);

public partial class TerminateDealDialog : DialogBase
{
    private readonly DealTerminationSummary _summary;
    private readonly FieldRow _payoutsRow;
    private readonly FieldRow _outcomeRow;
    private readonly FieldRow _refundRow;
    private readonly FieldRow _reasonRow;

    public TerminateDealDialog(bool defaulted, DealTerminationSummary summary)
    {
        _summary = summary;
        var title = defaulted ? "Default deal" : "Cancel deal";
        Heading = title;

        lblPaidTotal = new Label
        {
            AutoSize = true,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            Text = $"Confirmed payments: {Peso(summary.ConfirmedPaymentsTotal)}",
            UseMnemonic = false
        };
        lblLandownerPayouts = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.Warning,
            Text = string.Empty,
            UseMnemonic = false,
            Visible = false
        };
        if (summary.LandownerPayoutsPaid > 0)
            lblLandownerPayouts.Text = $"Warning: landowner payouts already paid: {Peso(summary.LandownerPayoutsPaid)}.";
        lblLandownerPayouts.Visible = summary.LandownerPayoutsPaid > 0;
        lblEffects = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(480), 0),
            Text =
                $"The parcel returns to Available. {summary.UnpaidPayoutCount} unpaid commission(s) or referral bonus(es) will be cancelled. " +
                $"{summary.PaidPayoutCount} paid commission(s) or referral bonus(es) will be flagged for review.",
            UseMnemonic = false
        };

        outcomeLayout = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        rdoRefunded = new RadioButton { AutoSize = true, Font = Theme.Body, Text = "Refunded in full" };
        rdoPartlyRefunded = new RadioButton { AutoSize = true, Font = Theme.Body, Text = "Partly refunded" };
        rdoKept = new RadioButton { AutoSize = true, Font = Theme.Body, Text = "Kept" };
        outcomeLayout.Controls.Add(rdoRefunded);
        outcomeLayout.Controls.Add(rdoPartlyRefunded);
        outcomeLayout.Controls.Add(rdoKept);
        outcomeGroup = new GroupBox
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ForeColor = Theme.TextPrimary,
            MinimumSize = new Size(0, LogicalToDeviceUnits(Theme.ControlHeight * 3 + Theme.SpaceLg)),
            Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceMd)),
            Text = "Money already paid"
        };
        outcomeGroup.Controls.Add(outcomeLayout);

        nudRefundAmount = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Maximum = summary.ConfirmedPaymentsTotal,
            ThousandsSeparator = true,
            Font = Theme.Body,
            Enabled = false
        };
        txtReason = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            MaxLength = 500,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MinimumSize = new Size(0, LogicalToDeviceUnits(88))
        };

        _payoutsRow = new FieldRow(lblLandownerPayouts) { LabelText = string.Empty };
        _payoutsRow.Visible = lblLandownerPayouts.Visible;
        _outcomeRow = new FieldRow(outcomeGroup) { LabelText = string.Empty };
        _refundRow = new FieldRow(nudRefundAmount) { LabelText = "Refund amount", Enabled = false };
        _reasonRow = new FieldRow(txtReason) { LabelText = "Reason (required, maximum 500 characters)", Required = true };

        var section = new FormSection("Deal termination");
        section.AddRows([
            new FieldRow(lblPaidTotal) { LabelText = string.Empty },
            _payoutsRow,
            _outcomeRow,
            _refundRow,
            _reasonRow,
            new FieldRow(lblEffects) { LabelText = string.Empty }
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        btnSave = AddFooterButton(title, true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        rdoRefunded.CheckedChanged += (_, _) => UpdateRefundAmount();
        rdoPartlyRefunded.CheckedChanged += (_, _) => UpdateRefundAmount();
        rdoKept.CheckedChanged += (_, _) => UpdateRefundAmount();
        btnSave.Click += (_, _) => Save();
        FitToContent();
    }

    public TerminateDealDialogResult? Result { get; private set; }

    private void UpdateRefundAmount()
    {
        var partial = rdoPartlyRefunded.Checked;
        _refundRow.Enabled = partial;
        nudRefundAmount.Enabled = partial;
    }

    private void Save()
    {
        ClearErrors();
        var reason = txtReason.Text.Trim();
        if (reason.Length == 0)
        {
            ShowError(_reasonRow, "Enter a reason.");
            return;
        }
        if (reason.Length > 500)
        {
            ShowError(_reasonRow, "The reason cannot exceed 500 characters.");
            return;
        }

        DealMoneyOutcome outcome;
        if (rdoRefunded.Checked)
            outcome = DealMoneyOutcome.Refunded;
        else if (rdoPartlyRefunded.Checked)
            outcome = DealMoneyOutcome.PartlyRefunded;
        else if (rdoKept.Checked)
            outcome = DealMoneyOutcome.Kept;
        else
        {
            ShowError(_outcomeRow, "Choose what should happen to money already paid.");
            return;
        }

        decimal? refundAmount = null;
        if (outcome == DealMoneyOutcome.PartlyRefunded)
        {
            if (nudRefundAmount.Value <= 0 || nudRefundAmount.Value >= _summary.ConfirmedPaymentsTotal)
            {
                ShowError(_refundRow, "A partial refund must be greater than zero and less than the confirmed payments total.");
                return;
            }
            refundAmount = nudRefundAmount.Value;
        }

        Result = new TerminateDealDialogResult(reason, outcome, refundAmount);
        DialogResult = DialogResult.OK;
    }

    private void ClearErrors()
    {
        _reasonRow.ClearError();
        _outcomeRow.ClearError();
        _refundRow.ClearError();
    }

    private void ShowError(FieldRow row, string message)
    {
        ClearErrors();
        row.SetError(message);
    }

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.InvariantCulture);
}
