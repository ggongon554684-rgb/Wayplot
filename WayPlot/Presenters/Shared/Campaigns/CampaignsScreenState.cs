using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Entities;

namespace WayPlot.Presenters.Shared.Campaigns;

/// <summary>What the Show filter on the Campaigns screen is limited to.</summary>
public enum CampaignFilter { Active, Finished, Cancelled, Archived, Deleted }

/// <summary>Whether one toolbar button is drawn, can be pressed, and why not.</summary>
public sealed record CampaignButtonState(bool Visible, bool Enabled, string? Reason)
{
    public static readonly CampaignButtonState Hidden = new(false, false, null);

    public static CampaignButtonState Shown(bool enabled, string? reason = null) => new(true, enabled, reason);
}

/// <summary>
/// The list filter and the toolbar decisions for the Campaigns screen, as data rather than as code in
/// the view. The view reads the answer and applies it; the presenter owns the rule. Keeping it here
/// makes every "who may press what" question testable without a window, and leaves exactly one place
/// that changes when a rule changes.
/// </summary>
public sealed record CampaignsScreenState(
    CampaignButtonState New,
    CampaignButtonState Edit,
    CampaignButtonState Submit,
    CampaignButtonState Approve,
    CampaignButtonState Reject,
    CampaignButtonState Export,
    CampaignButtonState MarkSent,
    CampaignButtonState Cancel,
    CampaignButtonState Delete,
    CampaignButtonState Archive,
    CampaignButtonState Refresh)
{
    /// <summary>The audience step. Muted until a saved draft is selected.</summary>
    public CampaignButtonState Audience { get; init; } = CampaignButtonState.Hidden;
    private const string NoSelection = "Select a campaign first.";
    private const string AgentDeleteOnly = "Agents may delete only their own draft campaigns.";
    private const string AlreadyArchived = "This campaign is already archived.";
    private const string NothingToReview = "Nothing is waiting for approval. Submit the draft first.";

    /// <summary>True when a campaign belongs under the chosen Show filter.</summary>
    public static bool Matches(CampaignListItem campaign, CampaignFilter filter)
    {
        ArgumentNullException.ThrowIfNull(campaign);

        if (campaign.Status == CampaignStatus.Deleted)
            return filter == CampaignFilter.Deleted;
        if (filter == CampaignFilter.Deleted)
            return false;
        if (campaign.IsArchived)
            return filter == CampaignFilter.Archived;

        return filter switch
        {
            CampaignFilter.Finished => campaign.Status is CampaignStatus.Sent or CampaignStatus.Expired,
            CampaignFilter.Cancelled => campaign.Status == CampaignStatus.Cancelled,
            CampaignFilter.Archived => false,
            _ => campaign.Status is not (CampaignStatus.Sent or CampaignStatus.Cancelled or CampaignStatus.Expired)
        };
    }

    /// <summary>
    /// The button set for one selection. A control the role can never use is hidden; a control that is
    /// only inapplicable right now stays visible and muted with the reason in <see cref="CampaignButtonState.Reason"/>.
    /// </summary>
    public static CampaignsScreenState For(
        CampaignListItem? selected, bool canWrite, bool canReview, bool canDeleteAny)
    {
        var isArchived = selected?.IsArchived == true;
        var editable = canWrite && !isArchived;
        var openSelection = selected is not null && !isArchived;

        var deleteReason = selected is null ? NoSelection
            : isArchived ? AlreadyArchived
            : canDeleteAny ? null
            : selected.CanEdit && selected.Status == CampaignStatus.Draft ? null
            : AgentDeleteOnly;

        var audienceReason = selected is null ? NoSelection
            : selected.IsArchived || selected.Status == CampaignStatus.Deleted ? AlreadyArchived
            : canWrite && selected.CanAudience ? null
            : "The audience can only be chosen on a saved draft.";

        return new CampaignsScreenState(
            New: canWrite ? CampaignButtonState.Shown(true) : CampaignButtonState.Hidden,
            Edit: canWrite && !isArchived
                ? CampaignButtonState.Shown(selected?.CanEdit == true, selected is null ? NoSelection : null)
                : CampaignButtonState.Hidden,
            Submit: canWrite && !isArchived
                ? CampaignButtonState.Shown(selected?.CanEdit == true, selected is null ? NoSelection : null)
                : CampaignButtonState.Hidden,
            Approve: canReview && !isArchived
                ? CampaignButtonState.Shown(selected?.CanReview == true, NothingToReview)
                : CampaignButtonState.Hidden,
            Reject: canReview && !isArchived
                ? CampaignButtonState.Shown(selected?.CanReview == true, NothingToReview)
                : CampaignButtonState.Hidden,
            Export: editable
                ? CampaignButtonState.Shown(selected?.CanExport == true, "An approved campaign can be exported.")
                : CampaignButtonState.Hidden,
            MarkSent: editable
                ? CampaignButtonState.Shown(selected?.CanMarkSent == true, "Export an approved campaign first.")
                : CampaignButtonState.Hidden,
            Cancel: editable
                ? CampaignButtonState.Shown(selected?.CanCancel == true, selected is null ? NoSelection : null)
                : CampaignButtonState.Hidden,
            Delete: canWrite
                ? CampaignButtonState.Shown(openSelection && deleteReason is null, deleteReason)
                : CampaignButtonState.Hidden,
            Archive: canWrite && selected?.CanArchive == true
                ? CampaignButtonState.Shown(true)
                : CampaignButtonState.Hidden,
            Refresh: CampaignButtonState.Shown(true))
        {
            Audience = canWrite
                ? CampaignButtonState.Shown(audienceReason is null, audienceReason)
                : CampaignButtonState.Hidden
        };
    }
}
