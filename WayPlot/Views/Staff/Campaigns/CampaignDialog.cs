using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;

namespace WayPlot.Views.Staff.Campaigns;

/// <summary>
/// Step 1 of creating or editing a campaign: setup, offer, promotions, message, reason, and goal.
/// Audience targeting lives solely in <see cref="CampaignAudienceDialog"/> so neither screen duplicates controls.
/// </summary>
public partial class CampaignDialog : Form
{
    private Guid? _id;
    private int _version;
    private string? _originKpiKey;
    private string? _originRowKey;
    private CampaignAudienceFilter _filter = CampaignAudienceFilter.Everyone;
    private bool _deferAudience = true;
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

        BuildPromotions();
        BuildGoalChoices();

        _channelCombo.SelectedIndexChanged += (_, _) => ApplyChannel();
        _bodyBox.TextChanged += (_, _) => UpdateCount();
        _okButton.Click += (_, _) => Save();
        _cancelButton.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        ApplyChannel();
    }

    public CampaignDraft? Draft { get; private set; }

    public void LoadNew(IReadOnlyList<ParcelDto> parcels)
    {
        _id = null;
        _version = 0;
        _originKpiKey = null;
        _originRowKey = null;
        _filter = CampaignAudienceFilter.Everyone;
        _deferAudience = true;
        _nameBox.Clear();
        _offerBox.Clear();
        _subjectBox.Clear();
        _bodyBox.Clear();
        _reasonBox.Clear();
        Text = "New campaign";
        _okButton.Text = "Next: Choose audience";
        _fromPicker.Value = DateTime.Today;
        _toPicker.Value = DateTime.Today.AddDays(30);
        ResetPromotions();
        LoadGoal(null);
        SetParcels(parcels);
        UpdateCount();
    }

    /// <summary>
    /// Pre-fills Step 1 directly from a Business Intelligence segment without persisting an orphan
    /// draft first; nothing is saved until the agent finishes Step 1.
    /// </summary>
    public void LoadFromSeed(BiCampaignSeed seed, IReadOnlyList<ParcelDto> parcels)
    {
        ArgumentNullException.ThrowIfNull(seed);

        LoadNew(parcels);
        Text = $"New campaign — {seed.Title}";
        _nameBox.Text = seed.SuggestedName;
        _reasonBox.Text = seed.Note;
        _originKpiKey = seed.KpiKey;
        _originRowKey = seed.RowKey;
    }

    public void LoadDetail(CampaignDetail detail, IReadOnlyList<ParcelDto> parcels)
    {
        _id = detail.Id;
        _version = detail.Version;
        _filter = detail.Filter;
        _deferAudience = !detail.AudienceFilterSet;
        Text = $"Campaign — {detail.Name}";
        _okButton.Text = "Save draft";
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

        ApplyChannel();
        UpdateCount();
    }

    private void SetParcels(IReadOnlyList<ParcelDto> parcels)
    {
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
        _filter,
        _version,
        BuildPromotionsList(),
        _reasonBox.Text.Trim(),
        _originKpiKey,
        _originRowKey,
        BuildGoal(),
        DeferAudience: _deferAudience);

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
