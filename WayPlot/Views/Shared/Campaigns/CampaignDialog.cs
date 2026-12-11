using WayPlot.domain.Common;
using WayPlot.domain.Services.Campaigns;
using WayPlot.UI;
using WayPlot.domain.Contracts.Campaigns;
using WayPlot.domain.Contracts.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.Views.Shared.Campaigns;

/// <summary>
/// The campaign editor. It builds the draft and asks the service for the recipient count; every rule
/// about what may be saved or submitted is the service's.
/// </summary>
public partial class CampaignDialog : Form
{
    private Guid? _id;
    private int _version;
    private string? _originKpiKey;
    private string? _originRowKey;
    private readonly List<CheckBox> _promoChecks = [];

    /// <summary>The promotions a campaign usually offers. The admin can tick these or add their own.</summary>
    private static readonly string[] PromoPresets =
    [
        "Free cleaning",
        "Free site visit",
        "Price discount",
        "Reservation fee waived",
        "Flexible payment terms"
    ];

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

        BuildPromotions();
        BuildGoalChoices();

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
        _reasonBox.Clear();
        Text = "New campaign";
        _fromPicker.Value = DateTime.Today;
        _toPicker.Value = DateTime.Today.AddDays(30);
        ResetPromotions();
        LoadGoal(null);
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
        _reasonBox.Text = detail.Reason;
        _originKpiKey = detail.OriginKpiKey;
        _originRowKey = detail.OriginRowKey;
        _fromPicker.Value = detail.ValidFromUtc.ToLocalTime();
        _toPicker.Value = detail.ValidToUtc.ToLocalTime();
        _channelCombo.SelectedItem = detail.Channel;
        _subjectBox.Text = detail.Subject ?? string.Empty;
        _bodyBox.Text = detail.Body;
        SetParcels(parcels);
        _parcelPicker.ExcludeParcelId = null;

        LoadPromotions(detail.Promotions);
        LoadGoal(detail.Goal);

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
        _version,
        BuildPromotionsList(),
        _reasonBox.Text.Trim(),
        _originKpiKey,
        _originRowKey,
        BuildGoal());

    // ---------------------------------------------------------------- promotion checklist

    private void BuildPromotions()
    {
        foreach (var preset in PromoPresets)
            AddPromotion(preset, isChecked: false);

        _promoAddButton.Click += (_, _) => AddCustomPromotion();
        _promoAddBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            AddCustomPromotion();
        };
    }

    private CheckBox AddPromotion(string text, bool isChecked)
    {
        var check = new CheckBox
        {
            Text = text,
            AutoSize = true,
            Checked = isChecked,
            Font = Theme.Small,
            ForeColor = Theme.TextPrimary,
            UseMnemonic = false,
            Margin = new Padding(0, 0, Theme.SpaceMd, Theme.SpaceXs)
        };
        _promoRow.Controls.Add(check);
        _promoChecks.Add(check);
        return check;
    }

    private void AddCustomPromotion()
    {
        var text = _promoAddBox.Text.Trim();
        if (text.Length == 0) return;

        var existing = _promoChecks.FirstOrDefault(check =>
            string.Equals(check.Text, text, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            existing.Checked = true;
            existing.Focus();
        }
        else
        {
            AddPromotion(text, isChecked: true).Focus();
        }
        _promoAddBox.Clear();
    }

    /// <summary>Unchecks every promotion and drops the ones this admin typed for a previous campaign.</summary>
    private void ResetPromotions()
    {
        foreach (var check in _promoChecks)
            check.Checked = false;

        for (var index = _promoChecks.Count - 1; index >= 0; index--)
        {
            var check = _promoChecks[index];
            if (PromoPresets.Contains(check.Text, StringComparer.OrdinalIgnoreCase)) continue;
            _promoRow.Controls.Remove(check);
            check.Dispose();
            _promoChecks.RemoveAt(index);
        }
    }

    private void LoadPromotions(IReadOnlyList<string>? promotions)
    {
        ResetPromotions();
        foreach (var promotion in promotions ?? [])
        {
            var existing = _promoChecks.FirstOrDefault(check =>
                string.Equals(check.Text, promotion, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                existing.Checked = true;
                continue;
            }
            AddPromotion(promotion, isChecked: true);
        }
    }

    private IReadOnlyList<string> BuildPromotionsList() =>
        _promoChecks.Where(check => check.Checked).Select(check => check.Text).ToList();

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

    // ---------------------------------------------------------------- goal

    /// <summary>
    /// The metric list, with "No goal" first. Only figures the dashboard already reports are offered,
    /// so the result can always be explained with the dashboard's own words.
    /// </summary>
    private void BuildGoalChoices()
    {
        _goalMetricCombo.Items.Add("No goal");
        foreach (var metric in CampaignGoalRules.Metrics)
            _goalMetricCombo.Items.Add(new MetricChoice(metric));
        _goalMetricCombo.SelectedIndex = 0;
        _goalTargetBox.Value = 0;
    }

    private void LoadGoal(CampaignGoal? goal)
    {
        if (goal is null)
        {
            _goalMetricCombo.SelectedIndex = 0;
            _goalTargetBox.Value = 0;
            _goalWindowBox.Value = 14;
            return;
        }

        for (var index = 1; index < _goalMetricCombo.Items.Count; index++)
        {
            if (_goalMetricCombo.Items[index] is MetricChoice choice && choice.Metric == goal.Metric)
            {
                _goalMetricCombo.SelectedIndex = index;
                break;
            }
        }
        _goalTargetBox.Value = Math.Clamp(goal.Target, _goalTargetBox.Minimum, _goalTargetBox.Maximum);
        _goalWindowBox.Value = Math.Clamp(goal.WindowDays, 1, 365);
    }

    private CampaignGoal? BuildGoal() =>
        _goalMetricCombo.SelectedItem is MetricChoice choice && _goalTargetBox.Value > 0
            ? new CampaignGoal(choice.Metric, _goalTargetBox.Value, (int)_goalWindowBox.Value)
            : null;

    private sealed record MetricChoice(CampaignGoalMetric Metric)
    {
        public override string ToString() => CampaignGoalRules.Text(Metric);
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

        // The message is not required to keep a draft: a campaign starts with its name and reason,
        // and the service refuses to submit it until the message is written.
        if (string.IsNullOrWhiteSpace(_reasonBox.Text))
        {
            MessageBox.Show(this, "Say why this campaign exists.", "Campaign",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _reasonBox.Focus();
            return;
        }

        Draft = BuildDraft();
        DialogResult = DialogResult.OK;
        Close();
    }
}
