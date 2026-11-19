using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

public partial class LandownerPayoutsDialog : Form
{
    private static readonly CultureInfo PhilippineCulture = CultureInfo.GetCultureInfo("en-PH");
    private DealListItem? _deal;
    private LandownerPayoutsSummary? _summary;

    public LandownerPayoutsDialog()
    {
        InitializeComponent();
        ApplyTheme();
        btnRecordPayout.Click += (_, _) => AsyncUiEvent.Run(this, RecordPayoutAsync, "Could not record the landowner payout. Try again.");
        listPayouts.Resize += (_, _) => FitColumns();
        FitColumns();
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

    private void ApplyTheme()
    {
        BackColor = Theme.Page;
        Font = Theme.Body;
        lblTitle.Font = Theme.Heading;
        lblTitle.ForeColor = Theme.Navy;
        lblDeal.Font = Theme.Small;
        lblDeal.ForeColor = Theme.Muted;
        lblOwner.Font = Theme.BodyBold;
        lblOwner.ForeColor = Theme.Text;
        lblSummary.Font = Theme.BodyBold;
        lblSummary.ForeColor = Theme.Text;
        lblStatus.Font = Theme.Small;
        lblStatus.ForeColor = Theme.Muted;
        listPayouts.Font = Theme.Body;
        listPayouts.BackColor = Theme.Surface;
        listPayouts.ForeColor = Theme.Text;
        ButtonStyle.ApplyAvailability(
        [
            new(btnRecordPayout, true, false, "Select a deal to view payout totals.", true),
            new(btnClose, true, true, null, false)
        ], actionToolTip);
    }

    private void SetRecordAvailability(bool enabled, string? reason) =>
        ButtonStyle.ApplyAvailability(
        [
            new(btnRecordPayout, true, enabled, reason, true),
            new(btnClose, true, true, null, false)
        ], actionToolTip);

    private void ShowStatus(string text, bool isError)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? ColorTranslator.FromHtml("#8F2A1B") : Theme.Muted;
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
