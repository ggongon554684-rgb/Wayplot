using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.Campaigns;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot.Presenters;

public interface ICampaignsView
{
    bool IsDisposed { get; }

    /// <summary>The campaign the user has selected, or null.</summary>
    Guid? SelectedCampaignId { get; }

    /// <summary>The note typed for a rejection. Null when the box is empty.</summary>
    string? ReviewNote { get; }

    void ShowCampaigns(IReadOnlyList<CampaignListItem> campaigns);
    void ShowStatus(string text, bool isError);
}

/// <summary>
/// Drives the Tier B Campaigns screen. Every rule — who may edit, what may be submitted, when an
/// export is allowed — lives in <see cref="CampaignService"/>; the presenter only guards against
/// out-of-order loads and puts the service's own sentence on screen.
/// </summary>
public sealed class CampaignsPresenter(
    ICampaignsView view,
    ICampaignService campaigns,
    IParcelService parcels)
{
    private int _latest;
    private IReadOnlyList<CampaignListItem> _rows = [];

    public bool CanWrite => campaigns.CanWrite;

    public bool CanReview => campaigns.CanReview;

    public string? WriteUnavailableReason => campaigns.WriteUnavailableReason;

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ParcelsAsync() => parcels.ListAsync();

    public async Task LoadAsync(bool archivedOnly = false)
    {
        var ticket = ++_latest;
        var loaded = await campaigns.LoadAsync(archivedOnly);
        if (view.IsDisposed || ticket != _latest)
            return;

        if (!loaded.Ok || loaded.Value is null)
        {
            _rows = [];
            view.ShowCampaigns(_rows);
            view.ShowStatus(loaded.Message, true);
            return;
        }

        _rows = loaded.Value;
        view.ShowCampaigns(_rows);
        view.ShowStatus(loaded.Message, false);
    }

    public Task<ServiceResult<CampaignDetail>> GetAsync(Guid id) => campaigns.GetAsync(id);

    public async Task<ServiceResult<CampaignDetail>> SaveAsync(CampaignDraft draft)
    {
        var saved = await campaigns.SaveDraftAsync(draft);
        await AfterWriteAsync(saved.Ok, saved.Message);
        return saved;
    }

    public Task<ServiceResult<CampaignAudiencePreview>> PreviewAsync(CampaignDraft draft) =>
        campaigns.PreviewAudienceAsync(draft);

    public async Task SubmitAsync(Guid id, int version) =>
        await AfterWriteAsync(await campaigns.SubmitAsync(id, version));

    public async Task ApproveAsync(Guid id, int version) =>
        await AfterWriteAsync(await campaigns.ApproveAsync(id, version));

    public async Task RejectAsync(Guid id, int version, string? note) =>
        await AfterWriteAsync(await campaigns.RejectAsync(id, version, note));

    public async Task<ServiceResult<CampaignExport>> ExportAsync(Guid id)
    {
        var exported = await campaigns.ExportAsync(id);
        await AfterWriteAsync(exported.Ok, exported.Message);
        return exported;
    }

    public async Task MarkSentAsync(Guid id, int version) =>
        await AfterWriteAsync(await campaigns.MarkSentAsync(id, version));

    public async Task CancelAsync(Guid id, int version) =>
        await AfterWriteAsync(await campaigns.CancelAsync(id, version));

    public async Task ArchiveAsync(Guid id, int version) =>
        await AfterWriteAsync(await campaigns.ArchiveAsync(id, version));

    private async Task AfterWriteAsync(ServiceResult<bool> result)
    {
        if (view.IsDisposed) return;
        view.ShowStatus(result.Message, !result.Ok);
        if (result.Ok)
            await LoadAsync();
    }

    private async Task AfterWriteAsync(bool ok, string message)
    {
        if (view.IsDisposed) return;
        view.ShowStatus(message, !ok);
        if (ok)
            await LoadAsync();
    }
}
