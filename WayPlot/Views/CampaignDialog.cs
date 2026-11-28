using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.UI;

namespace WayPlot.Views;

/// <summary>
/// The campaign editor. It builds the draft and asks the service for the recipient count; every rule
/// about what may be saved or submitted is the service's.
/// </summary>
public partial class CampaignDialog : Form
{
    private Guid? _id;
    private int _version;

    public CampaignDialog()
    {
        InitializeComponent();
        Text = "Campaign";
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(760, 680);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Surface;

        _channelCombo.Items.AddRange([CampaignChannel.Sms, CampaignChannel.Email]);
        _channelCombo.SelectedIndex = 0;

        _sourceCombo.Items.Add("Any source");
        foreach (var source in Enum.GetValues<LeadSource>())
            _sourceCombo.Items.Add(source);
        _sourceCombo.SelectedIndex = 0;

        _channelCombo.SelectedIndexChanged += (_, _) => ApplyChannel();
        _bodyBox.TextChanged += (_, _) => UpdateCount();
        _previewButton.Click += async (_, _) => await PreviewAsync();
        _okButton.Click += (_, _) => Save();
        _cancelButton.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        ApplyChannel();
    }

    /// <summary>Asks the service for the eligible and removed counts while the editor is open.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<CampaignDraft, Task<ServiceResult<CampaignAudiencePreview>>>? PreviewRequested { get; set; }

    public CampaignDraft? Draft { get; private set; }

    public void LoadNew(IReadOnlyList<ParcelDto> parcels)
    {
        _id = null;
        _version = 0;
        Text = "New campaign";
        _fromPicker.Value = DateTime.Today;
        _toPicker.Value = DateTime.Today.AddDays(30);
        SetParcels(parcels);
        UpdateCount();
    }

    public void LoadDetail(CampaignDetail detail, IReadOnlyList<ParcelDto> parcels)
    {
        _id = detail.Id;
        _version = detail.Version;
        Text = $"Campaign — {detail.Name}";
        _nameBox.Text = detail.Name;
        _offerBox.Text = detail.Offer;
        _fromPicker.Value = detail.ValidFromUtc.ToLocalTime();
        _toPicker.Value = detail.ValidToUtc.ToLocalTime();
        _channelCombo.SelectedItem = detail.Channel;
        _subjectBox.Text = detail.Subject ?? string.Empty;
        _bodyBox.Text = detail.Body;
        SetParcels(parcels);
        _parcelPicker.ExcludeParcelId = null;
        SelectParcel(detail.ParcelId);

        _coldCheck.Checked = detail.Filter.TemperatureList.Contains(LeadTemperature.Cold);
        _warmCheck.Checked = detail.Filter.TemperatureList.Contains(LeadTemperature.Warm);
        _hotCheck.Checked = detail.Filter.TemperatureList.Contains(LeadTemperature.Hot);
        _sourceCombo.SelectedItem = detail.Filter.Source is { } source ? source : "Any source";

        for (var index = 0; index < _parcelList.Items.Count; index++)
        {
            if (_parcelList.Items[index] is ParcelDto parcel)
                _parcelList.SetItemChecked(index, detail.Filter.ParcelIdList.Contains(parcel.Id));
        }

        ApplyChannel();
        UpdateCount();
    }

    private void SetParcels(IReadOnlyList<ParcelDto> parcels)
    {
        _parcelPicker.SetParcels(parcels);
        _parcelList.Items.Clear();
        foreach (var parcel in parcels.OrderBy(parcel => parcel.Label, StringComparer.OrdinalIgnoreCase))
            _parcelList.Items.Add(parcel);
    }

    private void SelectParcel(Guid? parcelId)
    {
        if (parcelId is null) return;
        var parcels = _parcelList.Items.OfType<ParcelDto>().ToList();
        if (!parcels.Any(parcel => parcel.Id == parcelId)) return;
        _parcelPicker.SetParcels(parcels);
    }

    private void ApplyChannel()
    {
        var email = _channelCombo.SelectedItem is CampaignChannel.Email;
        _subjectBox.Enabled = email;
        _subjectLabel.Enabled = email;
        UpdateCount();
    }

    private void UpdateCount()
    {
        var length = _bodyBox.TextLength;
        var sms = _channelCombo.SelectedItem is not CampaignChannel.Email;
        _bodyCount.Text = sms ? $"{length} of 160 characters" : $"{length} characters";
        _bodyCount.ForeColor = sms && length > 160 ? Theme.ErrorText : Theme.TextMuted;
    }

    private CampaignAudienceFilter BuildFilter()
    {
        var temperatures = new List<LeadTemperature>();
        if (_coldCheck.Checked) temperatures.Add(LeadTemperature.Cold);
        if (_warmCheck.Checked) temperatures.Add(LeadTemperature.Warm);
        if (_hotCheck.Checked) temperatures.Add(LeadTemperature.Hot);

        var parcels = _parcelList.CheckedItems.OfType<ParcelDto>().Select(parcel => parcel.Id).ToList();
        var source = _sourceCombo.SelectedItem is LeadSource selected ? selected : (LeadSource?)null;

        return new CampaignAudienceFilter(temperatures, parcels, source);
    }

    private CampaignDraft BuildDraft() => new(
        _id,
        _nameBox.Text.Trim(),
        _parcelPicker.SelectedParcel?.Id,
        _offerBox.Text.Trim(),
        DateTime.SpecifyKind(_fromPicker.Value.Date, DateTimeKind.Local).ToUniversalTime(),
        DateTime.SpecifyKind(_toPicker.Value.Date, DateTimeKind.Local).AddDays(1).AddSeconds(-1).ToUniversalTime(),
        _channelCombo.SelectedItem is CampaignChannel channel ? channel : CampaignChannel.Sms,
        _subjectBox.Text.Trim(),
        _bodyBox.Text,
        BuildFilter(),
        _version);

    private async Task PreviewAsync()
    {
        if (PreviewRequested is null) return;

        var draft = BuildDraft();
        var preview = await PreviewRequested(draft);
        if (IsDisposed) return;

        _previewLabel.Text = preview.Ok && preview.Value is { } value
            ? $"{value.Eligible} eligible, {value.RemovedForNoConsent} removed for no consent"
            : preview.Message;
        _previewLabel.ForeColor = preview.Ok ? Theme.TextMuted : Theme.ErrorText;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_nameBox.Text))
        {
            MessageBox.Show(this, "Give the campaign a name.", "Campaign",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _nameBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(_bodyBox.Text))
        {
            MessageBox.Show(this, "Write the message.", "Campaign",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _bodyBox.Focus();
            return;
        }

        Draft = BuildDraft();
        DialogResult = DialogResult.OK;
        Close();
    }
}
