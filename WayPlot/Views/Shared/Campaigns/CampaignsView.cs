using System.Text;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.Campaigns;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.Views.Staff.Campaigns;

namespace WayPlot.Views.Shared.Campaigns;

/// <summary>
/// The Campaigns screen. It shows what the service returned and asks it for everything; the only work
/// done here is opening the editor, saving the CSV through a Save dialog, filtering statuses and
/// requesting terminal campaign archives.
/// </summary>
public partial class CampaignsView : UserControl, ICampaignsView
{
    private readonly Dictionary<Guid, CampaignListItem> _rows = [];
    private bool _fittingToolbar;
    private int _detailToken;
    private Dictionary<Guid, string>? _parcelLabels;

    public CampaignsView()
    {
        InitializeComponent();
        _newButton.Click += async (_, _) => await NewAsync();
        _editButton.Click += async (_, _) => await EditAsync();
        _submitButton.Click += async (_, _) => await SubmitAsync();
        _audienceButton.Click += (_, _) => AsyncUiEvent.Run(
            this, AudienceAsync, "Could not save the audience. Try again.");
        _approveButton.Click += async (_, _) => await ApproveAsync();
        _rejectButton.Click += async (_, _) => await RejectAsync();
        _exportButton.Click += async (_, _) => await ExportAsync();
        _markSentButton.Click += async (_, _) => await MarkSentAsync();
        _cancelButton.Click += async (_, _) => await CancelAsync();
        _deleteButton.Click += (_, _) => AsyncUiEvent.Run(
            this, DeleteAsync, "Could not delete the campaign. Try again.");
        _archiveButton.Click += (_, _) => AsyncUiEvent.Run(
            this, ArchiveAsync, "Could not archive the campaign. Try again.");
        _refreshButton.Click += async (_, _) => await RefreshAsync();
        _filterCombo.Items.AddRange(
        [
            new CampaignFilterChoice(CampaignFilter.Active, "Active"),
            new CampaignFilterChoice(CampaignFilter.Finished, "Finished"),
            new CampaignFilterChoice(CampaignFilter.Cancelled, "Cancelled"),
            new CampaignFilterChoice(CampaignFilter.Archived, "Archived"),
            new CampaignFilterChoice(CampaignFilter.Deleted, "Deleted")
        ]);
        _filterCombo.SelectedIndex = 0;
        _filterCombo.SelectedIndexChanged += (_, _) =>
        {
            if (Presenter is null) return;
            AsyncUiEvent.Run(this, RefreshAsync, "Could not filter campaigns. Try again.");
        };
        _list.SelectedIndexChanged += (_, _) =>
        {
            ApplyAvailability();
            AsyncUiEvent.Run(this, ShowDetailAsync, "Could not load the campaign details. Try again.");
        };
        // The last column takes the leftover width, so the list never grows a horizontal scrollbar.
        _list.ClientSizeChanged += (_, _) => FitColumns();
        // The toolbar wraps as the window narrows, so its card is measured rather than fixed.
        _toolbar.ClientSizeChanged += (_, _) => FitToolbar();
        SizeChanged += (_, _) => FitToolbar();
        Load += async (_, _) =>
        {
            await RefreshAsync();
            // A campaign started from the dashboard continues here, after the list is loaded.
            if (_pendingSeed is { } seed)
            {
                _pendingSeed = null;
                await StartFromDashboardAsync(seed);
            }
        };
    }

    private BiCampaignSeed? _pendingSeed;

    /// <summary>
    /// A draft the dashboard asked for. It is applied once, when this screen loads, so the list is
    /// already on screen before the editor opens.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public BiCampaignSeed? PendingCampaignSeed
    {
        get => _pendingSeed;
        set => _pendingSeed = value;
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public CampaignsPresenter? Presenter { get; set; }

    public Guid? SelectedCampaignId =>
        _list.SelectedItems.Count > 0 && _list.SelectedItems[0].Tag is Guid id ? id : null;

    public string? ReviewNote =>
        string.IsNullOrWhiteSpace(_noteBox.Text) ? null : _noteBox.Text.Trim();

    public void ShowCampaigns(IReadOnlyList<CampaignListItem> campaigns)
    {
        _rows.Clear();
        foreach (var campaign in campaigns)
            _rows[campaign.Id] = campaign;

        var selected = SelectedCampaignId;
        var visibleCampaigns = campaigns.Where(MatchesSelectedFilter).ToList();
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var campaign in visibleCampaigns)
        {
            var item = new ListViewItem(campaign.Name) { Tag = campaign.Id };
            item.SubItems.Add(campaign.ParcelLabel ?? "Any parcel");
            item.SubItems.Add(campaign.Channel.ToString());
            item.SubItems.Add(campaign.StatusText);
            item.SubItems.Add(campaign.RecipientCount == 0 ? "—" : campaign.RecipientCount.ToString());
            item.SubItems.Add(campaign.ValidToUtc.ToLocalTime().ToString("d MMM yyyy"));
            item.SubItems.Add(campaign.ReviewNote ?? "—");

            var style = StatusStyleRegistry.Resolve("CampaignStatus", campaign.StatusText);
            item.SubItems[3].BackColor = style.Back;
            item.SubItems[3].ForeColor = style.Text;

            _list.Items.Add(item);
            if (selected == campaign.Id)
                item.Selected = true;
        }

        _list.EndUpdate();
        ApplyAvailability();
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        _statusLabel.Text = text;
        _statusLabel.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    // ---------------------------------------------------------------- detail pane

    /// <summary>
    /// Fills the detail pane with the selected campaign: what it offers, the promotions it includes
    /// and the message it carries. Choosing another row replaces it; nothing selected empties it.
    /// </summary>
    private async Task ShowDetailAsync()
    {
        if (Presenter is null || IsDisposed) return;

        var token = ++_detailToken;
        if (SelectedCampaignId is not { } id)
        {
            ClearDetail();
            _detailCard.Title = "Campaign details";
            return;
        }

        var loaded = await Presenter.GetAsync(id);
        if (IsDisposed || token != _detailToken) return;

        var labels = await ParcelLabelsAsync();
        if (IsDisposed || token != _detailToken) return;

        ClearDetail();
        var detail = loaded.Ok ? loaded.Value : null;
        _detailCard.Title = detail?.Name ?? "Campaign details";
        if (detail is null)
        {
            AddDetailSection("Campaign").AddRow("Details", loaded.Message);
            return;
        }

        var statusText = _rows.TryGetValue(id, out var row) ? row.StatusText : detail.Status.ToString();

        var facts = AddDetailSection("Campaign");
        facts.AddRow("Status", statusText);
        // Why the campaign exists, and which dashboard row started it: the Tenant Admin reads both
        // here before approving. The origin is shown only when the campaign really came from BI.
        facts.AddRow("Reason", string.IsNullOrWhiteSpace(detail.Reason)
            ? "No reason given."
            : detail.Reason);
        if (CampaignOrigin.Describe(detail.OriginKpiKey, detail.OriginRowKey) is { } origin)
            facts.AddRow("From BI", origin);
        facts.AddRow("Parcel", detail.ParcelId is { } parcelId
            ? labels.TryGetValue(parcelId, out var label) ? label : "Parcel no longer shown"
            : "Any parcel");
        facts.AddRow("Channel", EnumText.Pretty(detail.Channel));
        facts.AddRow("Valid from", detail.ValidFromUtc.ToLocalTime().ToString("d MMM yyyy"));
        facts.AddRow("Valid until", detail.ValidToUtc.ToLocalTime().ToString("d MMM yyyy"));
        facts.AddRow("Recipients", detail.RecipientCount switch
        {
            0 => "Not counted yet.",
            1 => "1 recipient",
            _ => $"{detail.RecipientCount} recipients"
        });
        if (!string.IsNullOrWhiteSpace(detail.Offer))
            facts.AddRow("Offer", detail.Offer);
        facts.AddRow("Goal", CampaignGoalRules.Text(detail.Goal));
        if (!string.IsNullOrWhiteSpace(detail.BaselineSnapshot))
            facts.AddRow("Baseline", detail.BaselineSnapshot);
        if (!string.IsNullOrWhiteSpace(detail.MetricsSnapshotAtDelete))
            facts.AddRow("At delete", detail.MetricsSnapshotAtDelete);

        AddDetailSection("Promotions included").AddRow("Included", detail.Promotions.Count == 0
            ? "No promotions selected."
            : string.Join(", ", detail.Promotions));

        var message = AddDetailSection("Message");
        if (!string.IsNullOrWhiteSpace(detail.Subject))
            message.AddRow("Subject", detail.Subject);
        message.AddRow("Text", detail.Body);

        var audience = AddDetailSection("Audience");
        audience.AddRow("Leads", detail.Filter.TemperatureList.Count == 0
            ? "Any temperature"
            : string.Join(", ", detail.Filter.TemperatureList.Select(temperature => EnumText.Pretty(temperature))));
        audience.AddRow("Source", detail.Filter.Source is { } source ? EnumText.Pretty(source) : "Any source");
        audience.AddRow("Parcels", ParcelList(detail.Filter.ParcelIdList, labels));

        if (!string.IsNullOrWhiteSpace(detail.ReviewNote))
            AddDetailSection("Review").AddRow("Note", detail.ReviewNote);

        // The result is computed on demand by the service, never stored, so a corrected payment or a
        // moved lead is reflected the next time somebody looks.
        if (detail.Goal is not null)
        {
            var result = await Presenter.ResultAsync(id);
            if (IsDisposed || token != _detailToken) return;
            var resultSection = AddDetailSection("Result");
            if (result.Ok && result.Value is { } value)
            {
                resultSection.AddRow("Target", CampaignGoalRules.Text(detail.Goal));
                resultSection.AddRow("Baseline", CampaignGoalRules.Value(value.Metric, value.Baseline));
                resultSection.AddRow("Actual", CampaignGoalRules.Value(value.Metric, value.Actual));
                resultSection.AddRow("Outcome", value.Summary);
            }
            else
            {
                resultSection.AddRow("Outcome", result.Message);
            }
        }

        _detailBody.PerformLayout();
    }

    private DetailSection AddDetailSection(string heading)
    {
        var section = new DetailSection
        {
            Heading = heading,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, Theme.SpaceMd)
        };
        _detailBody.Controls.Add(section);
        return section;
    }

    private void ClearDetail()
    {
        foreach (var control in _detailBody.Controls.Cast<Control>().ToList())
        {
            _detailBody.Controls.Remove(control);
            control.Dispose();
        }
    }

    /// <summary>Parcel labels for the audience list, read once instead of on every selection.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> ParcelLabelsAsync()
    {
        if (_parcelLabels is not null) return _parcelLabels;
        if (Presenter is not null)
        {
            var parcels = await Presenter.ParcelsAsync();
            if (parcels.Ok && parcels.Value is not null)
                _parcelLabels = parcels.Value.ToDictionary(parcel => parcel.Id, parcel => parcel.Label);
        }
        return _parcelLabels ?? new Dictionary<Guid, string>();
    }

    /// <summary>Names the audience's parcels, or just counts them when a label is missing.</summary>
    private static string ParcelList(IReadOnlyList<Guid> ids, IReadOnlyDictionary<Guid, string> labels)
    {
        if (ids.Count == 0)
            return "Any parcel";

        if (ids.Any(id => !labels.ContainsKey(id)))
            return ids.Count == 1 ? "1 parcel" : $"{ids.Count} parcels";
        return string.Join(", ", ids.Select(id => labels[id]));
    }

    /// <summary>
    /// Gives the toolbar card exactly the height its wrapped buttons need, so a narrow window
    /// reflows to a second row instead of clipping the buttons it pushed down. The row is the
    /// measured content plus the card's own padding and margin.
    /// </summary>
    private void FitToolbar()
    {
        if (_fittingToolbar || IsDisposed || _toolbar.ClientSize.Width <= 0) return;
        _fittingToolbar = true;
        try
        {
            var content = _toolbar.GetPreferredSize(new Size(_toolbar.ClientSize.Width, 0)).Height;
            var needed = content + _toolbarCard.Padding.Vertical + _toolbarCard.Margin.Vertical;
            if (_content.RowStyles.Count > 0 && Math.Abs(_content.RowStyles[0].Height - needed) > 0.5f)
                _content.RowStyles[0].Height = needed;
        }
        finally
        {
            _fittingToolbar = false;
        }
    }

    /// <summary>
    /// Sizes the review-note column to whatever the other columns leave over, so the table always
    /// fits the card and no horizontal scrollbar appears. A vertical scrollbar narrows the client
    /// area, which raises ClientSizeChanged and brings the last column back into view.
    /// </summary>
    private void FitColumns()
    {
        if (_list.ClientSize.Width <= 0) return;
        var others = _list.Columns.Cast<ColumnHeader>()
            .Where(column => column != colNote)
            .Sum(column => column.Width);
        var available = _list.ClientSize.Width - others - LogicalToDeviceUnits(4);
        var width = Math.Max(LogicalToDeviceUnits(140), available);
        if (colNote.Width != width)
            colNote.Width = width;
    }

    private async Task RefreshAsync()
    {
        if (Presenter is null) return;
        await Presenter.LoadAsync(SelectedFilter is CampaignFilter.Archived or CampaignFilter.Deleted);
        ApplyAvailability();
    }

    private bool MatchesSelectedFilter(CampaignListItem campaign) =>
        CampaignsScreenState.Matches(campaign, SelectedFilter);

    private CampaignFilter SelectedFilter =>
        _filterCombo.SelectedItem is CampaignFilterChoice choice ? choice.Filter : CampaignFilter.Active;

    private void ApplyAvailability()
    {
        if (Presenter is null || IsDisposed) return;

        var selected = SelectedCampaignId is { } id && _rows.TryGetValue(id, out var row) ? row : null;
        // Who may press what is decided in the presenter's screen state, not here; the view only
        // applies the answer and keeps the button styling.
        var state = CampaignsScreenState.For(
            selected, Presenter.CanWrite, Presenter.CanReview, Presenter.CanDeleteAny);

        _noteLabel.Visible = Presenter.CanReview;
        _noteBox.Visible = Presenter.CanReview;

        ButtonStyle.ApplyAvailability(
            [
                Availability(_newButton, state.New, false),
                Availability(_editButton, state.Edit, false),
                Availability(_submitButton, state.Submit, false),
                Availability(_audienceButton, state.Audience, false),
                Availability(_approveButton, state.Approve, ButtonKind.Secondary),
                Availability(_rejectButton, state.Reject, ButtonKind.Secondary),
                Availability(_exportButton, state.Export, false),
                Availability(_markSentButton, state.MarkSent, false),
                Availability(_cancelButton, state.Cancel, false),
                Availability(_deleteButton, state.Delete, ButtonKind.Danger),
                Availability(_archiveButton, state.Archive, ButtonKind.Navy),
                Availability(_refreshButton, state.Refresh, false)
            ],
            _toolTip);
    }

    private static ButtonAvailability Availability(
        Button button, CampaignButtonState state, ButtonKind kind) =>
        new(button, state.Visible, state.Enabled, state.Reason, kind);

    private static ButtonAvailability Availability(
        Button button, CampaignButtonState state, bool primary) =>
        new(button, state.Visible, state.Enabled, state.Reason, primary);

    private async Task NewAsync()
    {
        if (Presenter is null) return;
        var parcels = await Presenter.ParcelsAsync();
        var parcelList = parcels.Ok ? parcels.Value ?? [] : [];

        using var dialog = new CampaignDialog();
        dialog.LoadNew(parcelList);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Draft is null)
            return;

        var saved = await Presenter.SaveAsync(dialog.Draft);
        ShowStatus(saved.Message, !saved.Ok);
        if (saved.Ok && saved.Value is not null)
            await ChooseAudienceForAsync(saved.Value, parcelList);
    }

    private async Task EditAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id)
            return;

        var loaded = await Presenter.GetAsync(id);
        if (!loaded.Ok || loaded.Value is null)
        {
            ShowStatus(loaded.Message, true);
            return;
        }

        var parcels = await Presenter.ParcelsAsync();
        var parcelList = parcels.Ok ? parcels.Value ?? [] : [];
        using var dialog = new CampaignDialog();
        dialog.LoadDetail(loaded.Value, parcelList);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Draft is null)
            return;

        var saved = await Presenter.SaveAsync(dialog.Draft);
        ShowStatus(saved.Message, !saved.Ok);
    }

    /// <summary>
    /// Deletes the selected campaign with the reason the person gives. The service decides who may
    /// delete what; the dialog only collects the reason it requires.
    /// </summary>
    private async Task DeleteAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id
            || !_rows.TryGetValue(id, out var row))
            return;

        var basis = await Presenter.DeletionBasisAsync(id);
        using var dialog = new CampaignDeletionDialog(
            row.Name, basis.Ok ? basis.Value : null);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        await Presenter.DeleteAsync(id, new CampaignDeleteRequest(row.Version, dialog.Reason, dialog.Note));
    }

    /// <summary>
    /// Starts Step 1 pre-filled from a Business Intelligence segment without persisting an orphan
    /// draft first; saving Step 1 flows directly into Step 2 (audience selection) with any matching
    /// segment filter pre-selected.
    /// </summary>
    public async Task StartFromDashboardAsync(BiCampaignSeed seed)
    {
        if (Presenter is null || IsDisposed) return;

        var parcels = await Presenter.ParcelsAsync();
        var parcelList = parcels.Ok ? parcels.Value ?? [] : [];

        using var dialog = new CampaignDialog();
        dialog.LoadFromSeed(seed, parcelList);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Draft is null)
            return;

        var saved = await Presenter.SaveAsync(dialog.Draft);
        ShowStatus(saved.Message, !saved.Ok);
        if (!saved.Ok || saved.Value is null)
            return;

        await ChooseAudienceForAsync(saved.Value, parcelList, SuggestedFilterFromSeed(seed, parcelList));
    }

    /// <summary>
    /// The audience step: opens the dialog on a saved draft and hands the confirmed filter to the
    /// service.
    /// </summary>
    private async Task AudienceAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id)
            return;

        var loaded = await Presenter.GetAsync(id);
        if (!loaded.Ok || loaded.Value is null)
        {
            ShowStatus(loaded.Message, true);
            return;
        }

        var parcels = await Presenter.ParcelsAsync();
        await ChooseAudienceForAsync(loaded.Value, parcels.Ok ? parcels.Value ?? [] : []);
    }

    private async Task ChooseAudienceForAsync(
        CampaignDetail detail,
        IReadOnlyList<ParcelDto> parcels,
        CampaignAudienceFilter? suggestedFilter = null)
    {
        if (Presenter is null || IsDisposed)
            return;

        using var dialog = new CampaignAudienceDialog();
        dialog.Load(detail, parcels, suggestedFilter);
        dialog.PreviewRequested = Presenter.PreviewAsync;
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var saved = await Presenter.SaveAudienceAsync(
            detail.Id, new CampaignAudienceSaveRequest(detail.Version, dialog.Filter));
        ShowStatus(saved.Message, !saved.Ok);
    }

    private static CampaignAudienceFilter? SuggestedFilterFromSeed(
        BiCampaignSeed seed, IReadOnlyList<ParcelDto> parcels)
    {
        var parcelIds = new List<Guid>();
        if (!string.IsNullOrWhiteSpace(seed.SuggestedParcelLabel))
        {
            var matched = parcels.FirstOrDefault(parcel =>
                string.Equals(parcel.Label, seed.SuggestedParcelLabel, StringComparison.OrdinalIgnoreCase));
            if (matched is not null)
                parcelIds.Add(matched.Id);
        }

        return seed.SuggestedSource is null && parcelIds.Count == 0
            ? null
            : new CampaignAudienceFilter(ParcelIds: parcelIds, Source: seed.SuggestedSource);
    }

    private async Task SubmitAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id || !_rows.TryGetValue(id, out var row))
            return;

        await Presenter.SubmitAsync(id, row.Version);
    }

    private async Task ApproveAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id || !_rows.TryGetValue(id, out var row))
            return;

        await Presenter.ApproveAsync(id, row.Version);
    }

    private async Task RejectAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id || !_rows.TryGetValue(id, out var row))
            return;

        await Presenter.RejectAsync(id, row.Version, ReviewNote);
    }

    private async Task ExportAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id)
            return;

        var exported = await Presenter.ExportAsync(id);
        if (!exported.Ok || exported.Value is null)
            return;

        if (exported.Value.Recipients.Count == 0)
        {
            ShowStatus("Nobody in this audience can be messaged right now.", true);
            return;
        }

        using var picker = new SaveFileDialog
        {
            AddExtension = true,
            DefaultExt = "csv",
            FileName = "campaign-audience.csv",
            Filter = "CSV files (*.csv)|*.csv",
            Title = "Save the approved audience"
        };
        if (picker.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            File.WriteAllText(
                picker.FileName,
                CampaignCsv.Build(exported.Value.Recipients),
                new UTF8Encoding(true));
            ShowStatus($"Audience saved to {Path.GetFileName(picker.FileName)}.", false);
        }
        catch (IOException)
        {
            ShowStatus("Could not save the audience file.", true);
        }
        catch (UnauthorizedAccessException)
        {
            ShowStatus("You do not have permission to save the audience file.", true);
        }
    }

    private async Task MarkSentAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id || !_rows.TryGetValue(id, out var row))
            return;

        await Presenter.MarkSentAsync(id, row.Version);
    }

    private async Task CancelAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id || !_rows.TryGetValue(id, out var row))
            return;

        await Presenter.CancelAsync(id, row.Version);
    }

    private async Task ArchiveAsync()
    {
        if (Presenter is null || SelectedCampaignId is not { } id
            || !_rows.TryGetValue(id, out var row) || !row.CanArchive)
            return;

        if (ConfirmationDialog.Show(
                this,
                "Archive campaign",
                $"Archive '{row.Name}'? It will remain available in the Archived filter.",
                "Archive",
                "Keep",
                ButtonKind.Navy) != DialogResult.OK)
            return;

        await Presenter.ArchiveAsync(id, row.Version);
    }

    private sealed record CampaignFilterChoice(CampaignFilter Filter, string Label)
    {
        public override string ToString() => Label;
    }
}
