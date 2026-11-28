using System.Text;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.Campaigns;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

/// <summary>
/// The Campaigns screen. It shows what the service returned and asks it for everything; the only work
/// done here is opening the editor, saving the CSV through a Save dialog and painting the status chips.
/// </summary>
public partial class CampaignsView : UserControl, ICampaignsView
{
    private readonly Dictionary<Guid, CampaignListItem> _rows = [];

    public CampaignsView()
    {
        InitializeComponent();
        _newButton.Click += async (_, _) => await NewAsync();
        _editButton.Click += async (_, _) => await EditAsync();
        _submitButton.Click += async (_, _) => await SubmitAsync();
        _approveButton.Click += async (_, _) => await ApproveAsync();
        _rejectButton.Click += async (_, _) => await RejectAsync();
        _exportButton.Click += async (_, _) => await ExportAsync();
        _markSentButton.Click += async (_, _) => await MarkSentAsync();
        _cancelButton.Click += async (_, _) => await CancelAsync();
        _refreshButton.Click += async (_, _) => await RefreshAsync();
        _list.SelectedIndexChanged += (_, _) => ApplyAvailability();
        Load += async (_, _) => await RefreshAsync();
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
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var campaign in campaigns)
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

    private async Task RefreshAsync()
    {
        if (Presenter is null) return;
        await Presenter.LoadAsync();
        ApplyAvailability();
    }

    private void ApplyAvailability()
    {
        if (Presenter is null || IsDisposed) return;

        var selected = SelectedCampaignId is { } id && _rows.TryGetValue(id, out var row) ? row : null;
        _noteBox.Enabled = Presenter.CanReview;
        var canWrite = Presenter.CanWrite;
        var writeReason = Presenter.WriteUnavailableReason;
        var noSelection = "Select a campaign first.";

        ButtonStyle.ApplyAvailability(
            [
                new ButtonAvailability(_newButton, true, canWrite, writeReason, false),
                new ButtonAvailability(_editButton, true, canWrite && selected?.CanEdit == true,
                    canWrite ? noSelection : writeReason, false),
                new ButtonAvailability(_submitButton, true, selected?.CanEdit == true && canWrite,
                    canWrite ? noSelection : writeReason, false),
                new ButtonAvailability(_approveButton, true, Presenter.CanReview && selected?.CanReview == true,
                    Presenter.CanReview ? "Nothing is waiting for approval." : "Only a Tenant Admin can approve a campaign.",
                    ButtonKind.Secondary),
                new ButtonAvailability(_rejectButton, true, Presenter.CanReview && selected?.CanReview == true,
                    Presenter.CanReview ? "Nothing is waiting for approval." : "Only a Tenant Admin can reject a campaign.",
                    ButtonKind.Secondary),
                new ButtonAvailability(_exportButton, true, canWrite && selected?.CanExport == true,
                    canWrite ? "An approved campaign can be exported." : writeReason, false),
                new ButtonAvailability(_markSentButton, true, canWrite && selected?.CanMarkSent == true,
                    canWrite ? "Export an approved campaign first." : writeReason, false),
                new ButtonAvailability(_cancelButton, true, canWrite && selected?.CanCancel == true,
                    canWrite ? noSelection : writeReason, false),
                new ButtonAvailability(_refreshButton, true, true, null, false)
            ],
            _toolTip);
    }

    private async Task NewAsync()
    {
        if (Presenter is null) return;
        var parcels = await Presenter.ParcelsAsync();
        using var dialog = new CampaignDialog();
        dialog.LoadNew(parcels.Ok ? parcels.Value ?? [] : []);
        dialog.PreviewRequested = Presenter.PreviewAsync;
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Draft is null)
            return;

        var saved = await Presenter.SaveAsync(dialog.Draft);
        ShowStatus(saved.Message, !saved.Ok);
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
        using var dialog = new CampaignDialog();
        dialog.LoadDetail(loaded.Value, parcels.Ok ? parcels.Value ?? [] : []);
        dialog.PreviewRequested = Presenter.PreviewAsync;
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Draft is null)
            return;

        var saved = await Presenter.SaveAsync(dialog.Draft);
        ShowStatus(saved.Message, !saved.Ok);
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
}
