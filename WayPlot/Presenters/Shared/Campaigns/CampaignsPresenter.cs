using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DataCollection;

namespace WayPlot.Presenters.Shared.Campaigns;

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

    /// <summary>True when this session may delete any campaign, which is a Tenant Admin's rule.</summary>
    public bool CanDeleteAny => campaigns.CanReview;

    public string? WriteUnavailableReason => campaigns.WriteUnavailableReason;

    public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ParcelsAsync() => parcels.ListAsync();

    public async Task LoadAsync(bool deletedOnly = false)
    {
        var ticket = ++_latest;
        var loaded = await campaigns.LoadAsync(deletedOnly);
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

    /// <summary>Starts a campaign as a draft, with the reason and the dashboard card it came from.</summary>
    public async Task<ServiceResult<CampaignDetail>> CreateDraftAsync(CampaignCreateRequest request)
    {
        var created = await campaigns.CreateDraftAsync(request);
        await AfterWriteAsync(created.Ok, created.Message);
        return created;
    }

    public async Task DeleteAsync(Guid id, CampaignDeleteRequest request) =>
        await AfterWriteAsync(await campaigns.DeleteAsync(id, request));

    public Task<ServiceResult<IReadOnlyList<CampaignDeletionSummary>>> DeletionReasonsAsync() =>
        campaigns.LoadDeletionReasonsAsync();

    /// <summary>
    /// Saves the editor in one service call. The service writes the campaign, its promotions and its
    /// audience in one transaction, so a draft can never be stored without the audience it saved with.
    /// </summary>
    public async Task<ServiceResult<CampaignDetail>> SaveAsync(CampaignDraft draft)
    {
        var saved = await campaigns.SaveCampaignAsync(draft);
        await AfterWriteAsync(saved.Ok, saved.Message);
        return saved;
    }

    public Task<ServiceResult<CampaignAudiencePreview>> PreviewAsync(CampaignDraft draft) =>
        campaigns.PreviewAudienceAsync(draft);

    /// <summary>The audience step on a saved draft: the confirmed filter, stored with today's consent.</summary>
    public async Task<ServiceResult<CampaignDetail>> SaveAudienceAsync(
        Guid id, CampaignAudienceSaveRequest request)
    {
        var saved = await campaigns.SaveAudienceAsync(id, request);
        await AfterWriteAsync(saved.Ok, saved.Message);
        return saved;
    }

    /// <summary>The goal measured after the send. Null when the campaign has no goal or was not sent.</summary>
    public Task<ServiceResult<CampaignResult>> ResultAsync(Guid id) => campaigns.GetResultAsync(id);

    /// <summary>The numbers and the suggested reason the delete dialog shows.</summary>
    public Task<ServiceResult<CampaignDeletionBasis>> DeletionBasisAsync(Guid id) =>
        campaigns.GetDeletionBasisAsync(id);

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
