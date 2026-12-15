using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Staff.Campaigns;

/// <summary>
/// The audience step on a saved draft. The agent confirms or edits the filter, asks the service for
/// the count, and saves. The service removes anybody without consent for the campaign's channel and
/// stores the people it kept; the dialog itself decides nothing about who may be messaged.
/// </summary>
public sealed class CampaignAudienceDialog : DialogBase
{
    private readonly CheckBox _cold = new() { Text = "Cold", AutoSize = true };
    private readonly CheckBox _warm = new() { Text = "Warm", AutoSize = true };
    private readonly CheckBox _hot = new() { Text = "Hot", AutoSize = true };
    private readonly ComboBox _source = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly CheckedListBox _parcels = new()
    {
        CheckOnClick = true,
        Height = 120,
        Dock = DockStyle.Top,
        DisplayMember = "Label"
    };
    private readonly StyledButton _count;
    private readonly StyledButton _save;
    private readonly Label _hint = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted
    };
    private readonly Label _countLabel = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        Margin = new Padding(Theme.SpaceMd, 9, 0, 0)
    };
    private readonly ToolTip _tip = new();

    private CampaignDetail? _detail;

    public CampaignAudienceDialog()
    {
        Heading = "Choose the audience";

        _hint.Text = "Anyone without consent for the campaign's channel is left out, and the count "
            + "says how many that was. The audience is saved with each person's consent at this moment.";
        _hint.MaximumSize = new Size(LogicalToDeviceUnits(520), 0);

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Theme.Surface
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < 5; row++)
            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles[4] = new RowStyle(SizeType.Percent, 100F);

        var temperatures = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        temperatures.Controls.Add(_cold);
        temperatures.Controls.Add(_warm);
        temperatures.Controls.Add(_hot);
        temperatures.Controls.Add(_source);

        var countRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Top };

        host.Controls.Add(_hint, 0, 0);
        host.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Lead temperature and source",
            ForeColor = Theme.TextMuted,
            Font = Theme.Small
        }, 0, 1);
        host.Controls.Add(temperatures, 0, 2);
        host.Controls.Add(_parcels, 0, 3);
        host.Controls.Add(countRow, 0, 4);
        ContentPanel.Controls.Add(host);

        _count = AddFooterButton("Count recipients", false, DialogResult.None);
        _save = AddFooterButton("Save audience", true, DialogResult.None);
        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        CancelButton = cancel;

        _count.Click += (_, _) => AsyncUiEvent.Run(
            this, CountAsync, "Could not count the audience. Try again.");
        _save.Click += (_, _) => Save();
        _source.Items.Add("Any source");
        foreach (var source in Enum.GetValues<LeadSource>())
            _source.Items.Add(source);
        _source.SelectedIndex = 0;
        countRow.Controls.Add(_count);
        countRow.Controls.Add(_countLabel);

        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(_count, true, true, null, false)], _tip);
    }

    /// <summary>Asks the service for the eligible and removed counts while the dialog is open.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<CampaignDraft, Task<ServiceResult<CampaignAudiencePreview>>>? PreviewRequested { get; set; }

    /// <summary>The filter the agent confirmed.</summary>
    public CampaignAudienceFilter Filter { get; private set; } = CampaignAudienceFilter.Everyone;

    /// <summary>
    /// Loads a saved draft with the filter it already stores, or a suggested BI segment filter
    /// when no audience has been saved yet.
    /// </summary>
    public new void Load(
        CampaignDetail detail,
        IReadOnlyList<ParcelDto> parcels,
        CampaignAudienceFilter? suggestedFilter = null)
    {
        ArgumentNullException.ThrowIfNull(detail);

        _detail = detail;
        Heading = $"Audience — {detail.Name}";

        var useSuggestion = !detail.AudienceFilterSet && suggestedFilter is not null;
        var filter = useSuggestion ? suggestedFilter! : detail.Filter;

        _cold.Checked = filter.TemperatureList.Contains(LeadTemperature.Cold);
        _warm.Checked = filter.TemperatureList.Contains(LeadTemperature.Warm);
        _hot.Checked = filter.TemperatureList.Contains(LeadTemperature.Hot);
        _source.SelectedItem = filter.Source is { } source ? source : "Any source";

        _parcels.Items.Clear();
        foreach (var parcel in parcels.OrderBy(parcel => parcel.Label, StringComparer.OrdinalIgnoreCase))
            _parcels.Items.Add(parcel);
        for (var index = 0; index < _parcels.Items.Count; index++)
        {
            if (_parcels.Items[index] is ParcelDto parcel && filter.ParcelIdList.Contains(parcel.Id))
                _parcels.SetItemChecked(index, true);
        }

        _countLabel.Text = useSuggestion
            ? "Suggested from Business Intelligence — click Count recipients to preview."
            : detail.RecipientCount == 0
                ? "No audience saved yet."
                : $"{detail.RecipientCount} recipient{(detail.RecipientCount == 1 ? string.Empty : "s")} saved.";
    }

    private CampaignAudienceFilter BuildFilter()
    {
        var temperatures = new List<LeadTemperature>();
        if (_cold.Checked) temperatures.Add(LeadTemperature.Cold);
        if (_warm.Checked) temperatures.Add(LeadTemperature.Warm);
        if (_hot.Checked) temperatures.Add(LeadTemperature.Hot);

        var parcels = _parcels.CheckedItems.OfType<ParcelDto>().Select(parcel => parcel.Id).ToList();
        var source = _source.SelectedItem is LeadSource selected ? selected : (LeadSource?)null;

        return new CampaignAudienceFilter(temperatures, parcels, source);
    }

    private CampaignDraft BuildDraft() => new(
        _detail?.Id,
        _detail?.Name ?? string.Empty,
        _detail?.ParcelId,
        _detail?.Offer ?? string.Empty,
        _detail?.ValidFromUtc ?? DateTime.UtcNow,
        _detail?.ValidToUtc ?? DateTime.UtcNow,
        _detail?.Channel ?? CampaignChannel.Sms,
        _detail?.Subject,
        _detail?.Body ?? string.Empty,
        BuildFilter(),
        _detail?.Version ?? 0);

    private async Task CountAsync()
    {
        if (PreviewRequested is null) return;

        var preview = await PreviewRequested(BuildDraft());
        if (IsDisposed) return;

        _countLabel.Text = preview.Ok && preview.Value is { } value
            ? $"{value.Eligible} recipient{(value.Eligible == 1 ? string.Empty : "s")}, "
              + $"{value.RemovedForNoConsent} removed for no consent"
            : preview.Message;
        _countLabel.ForeColor = preview.Ok ? Theme.TextMuted : Theme.ErrorText;
    }

    private void Save()
    {
        Filter = BuildFilter();
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }
}
