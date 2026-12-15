using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Admin.DealsPayments;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.DealsPayments;

public partial class LandownerPayoutsDialog : DialogBase
{
    private static readonly CultureInfo PhilippineCulture = CultureInfo.GetCultureInfo("en-PH");
    private DealListItem? _deal;
    private LandownerPayoutsSummary? _summary;
    private readonly FieldRow _statusRow;

    public LandownerPayoutsDialog()
    {
        components = new System.ComponentModel.Container();
        actionToolTip = new ToolTip(components);
        Heading = "Landowner payouts";
        Text = "Landowner payouts";

        lblDeal = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = "Selected deal",
            UseMnemonic = false
        };
        lblOwner = new Label
        {
            AutoSize = true,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            Text = "Landowner",
            UseMnemonic = false
        };
        lblSummary = new Label
        {
            AutoSize = true,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            Text = "Loading payout totals...",
            MaximumSize = new Size(LogicalToDeviceUnits(620), 0),
            UseMnemonic = false
        };

        colOwner = new ColumnHeader { Text = "Landowner" };
        colDate = new ColumnHeader { Text = "Paid date" };
        colAmount = new ColumnHeader { Text = "Amount" };
        colReference = new ColumnHeader { Text = "Reference" };
        colRecordedBy = new ColumnHeader { Text = "Recorded by" };
        listPayouts = new ListView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            FullRowSelect = true,
            HideSelection = false,
            UseCompatibleStateImageBehavior = false,
            View = View.Details,
            Font = Theme.Body,
            BackColor = Theme.Surface,
            ForeColor = Theme.TextPrimary,
            MinimumSize = new Size(0, LogicalToDeviceUnits(240))
        };
        listPayouts.Columns.AddRange([colOwner, colDate, colAmount, colReference, colRecordedBy]);
        lblStatus = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = " ",
            UseMnemonic = false
        };
        _statusRow = new FieldRow(lblStatus) { LabelText = "Status" };

        var section = new FormSection("Payout history");
        section.AddRows([
            new FieldRow(lblDeal) { LabelText = "Deal" },
            new FieldRow(lblOwner) { LabelText = "Owner" },
            new FieldRow(lblSummary) { LabelText = "Totals" },
            new FieldRow(listPayouts) { LabelText = "Payouts" },
            _statusRow
        ]);
        AddSection(section);

        btnClose = AddFooterButton("Close", false, DialogResult.Cancel);
        btnRecordPayout = AddFooterButton("Record payout", true, DialogResult.None);
        AcceptButton = btnRecordPayout;
        CancelButton = btnClose;

        btnRecordPayout.Click += (_, _) => AsyncUiEvent.Run(this, RecordPayoutAsync, "Could not record the landowner payout. Try again.");
        listPayouts.Resize += (_, _) => FitColumns();
        FitColumns();
        SetRecordAvailability(false, "Select a deal to view payout totals.");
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
    public Func<Guid, Task<ServiceResult<LandownerPayoutsSummary>>>? LoadHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<RecordLandownerPayoutRequest, Task<ServiceResult<LandownerPayoutListItem>>>? RecordHandler { get; set; }

    public async Task LoadAsync()
    {
        if (_deal is null || LoadHandler is null)
        {
            ShowStatus("Select a deal to view its landowner payouts.", true);
            SetRecordAvailability(false, "Payout totals are unavailable.");
            return;
        }

        var result = await LoadHandler(_deal.Id);
        if (IsDisposed) return;
        if (!result.Ok || result.Value is not { } summary)
        {
            _summary = null;
            listPayouts.Items.Clear();
            lblOwner.Text = "Landowner";
            lblSummary.Text = "Payout totals could not be loaded.";
            ShowStatus(result.Message, true);
            SetRecordAvailability(false, "Payout totals could not be loaded.");
            return;
        }

        _summary = summary;
        lblOwner.Text = summary.OwnerName;
        lblSummary.Text =
            $"Confirmed received: {Peso(summary.ConfirmedPaidReceived)}    " +
            $"Paid out: {Peso(summary.TotalPaidOut)}    " +
            $"Remaining payable: {Peso(summary.RemainingPayable)}";

        listPayouts.BeginUpdate();
        listPayouts.Items.Clear();
        foreach (var payout in summary.Payouts)
        {
            var item = new ListViewItem(payout.OwnerName);
            item.SubItems.Add(payout.PaidAtLocal.ToString("d", PhilippineCulture));
            item.SubItems.Add(Peso(payout.Amount));
            item.SubItems.Add(payout.Reference);
            item.SubItems.Add(payout.RecordedByName ?? "—");
            listPayouts.Items.Add(item);
        }
        listPayouts.EndUpdate();
        FitColumns();
        SetRecordAvailability(summary.CanRecord, summary.RecordDisabledReason);
        ShowStatus(
            summary.Payouts.Count == 0
                ? "No landowner payouts recorded for this deal."
                : summary.Payouts.Count == 1 ? "1 landowner payout" : $"{summary.Payouts.Count} landowner payouts",
            false);
    }

    private async Task RecordPayoutAsync()
    {
        var deal = _deal;
        var summary = _summary;
        if (deal is null || summary is null || !summary.CanRecord || RecordHandler is null) return;

        using var dialog = new RecordLandownerPayoutDialog
        {
            Deal = deal,
            OwnerName = summary.OwnerName,
            RemainingPayable = summary.RemainingPayable,
            SaveHandler = RecordHandler
        };
        if (dialog.ShowDialog(this) != DialogResult.OK
            || dialog.Result is not { Ok: true } result)
            return;

        await LoadAsync();
        if (!IsDisposed)
            ShowStatus(result.Message, false);
    }

    private void SetRecordAvailability(bool enabled, string? reason) =>
        ButtonStyle.ApplyAvailability(
        [
            new(btnRecordPayout, true, enabled, reason, true),
            new(btnClose, true, true, null, false)
        ], actionToolTip);

    private void ShowStatus(string text, bool isError)
    {
        _statusRow.ClearError();
        if (isError)
        {
            lblStatus.Text = string.Empty;
            _statusRow.SetError(text);
        }
        else
        {
            lblStatus.Text = text;
        }
    }

    private void FitColumns()
    {
        colOwner.Width = LogicalToDeviceUnits(150);
        colDate.Width = LogicalToDeviceUnits(110);
        colAmount.Width = LogicalToDeviceUnits(125);
        colReference.Width = LogicalToDeviceUnits(180);
        colRecordedBy.Width = Math.Max(0, listPayouts.ClientSize.Width
            - SystemInformation.VerticalScrollBarWidth - colOwner.Width - colDate.Width - colAmount.Width - colReference.Width);
    }

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", PhilippineCulture);
}
