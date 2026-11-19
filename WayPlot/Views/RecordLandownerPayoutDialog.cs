using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.MainTransaction;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

public partial class RecordLandownerPayoutDialog : Form
{
    private static readonly CultureInfo PhilippineCulture = CultureInfo.GetCultureInfo("en-PH");
    private DealListItem? _deal;

    public RecordLandownerPayoutDialog()
    {
        InitializeComponent();
        ApplyTheme();
        dtpPaidDate.Value = DateTime.Today;
        dtpPaidDate.MaxDate = DateTime.Today;
        nudAmount.Maximum = LandownerPayoutRules.MaximumAmount;
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not record the landowner payout. Try again.");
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
        lblRemaining.Font = Theme.BodyBold;
        lblRemaining.ForeColor = Theme.Text;
        lblPaidDate.Font = Theme.Small;
        lblPaidDate.ForeColor = Theme.Muted;
        lblAmount.Font = Theme.Small;
        lblAmount.ForeColor = Theme.Muted;
        lblReference.Font = Theme.Small;
        lblReference.ForeColor = Theme.Muted;
        lblError.ForeColor = ColorTranslator.FromHtml("#8F2A1B");
        dtpPaidDate.Font = Theme.Body;
        nudAmount.Font = Theme.Body;
        txtReference.Font = Theme.Body;
        ButtonStyle.Apply(btnSave, primary: true);
        ButtonStyle.Apply(btnCancel, primary: false);
    }

    private async Task SaveAsync()
    {
        if (_deal is null || SaveHandler is null)
            return;

        lblError.Visible = false;
        btnSave.Enabled = false;
        try
        {
            var result = await SaveHandler(new RecordLandownerPayoutRequest(
                _deal.Id, nudAmount.Value, dtpPaidDate.Value, txtReference.Text));
            if (IsDisposed) return;
            if (!result.Ok)
            {
                lblError.Text = result.Message;
                lblError.Visible = true;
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
