using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Staff.Campaigns;

/// <summary>
/// Who a campaign is for. It is stored on the campaign and re-applied at every count, export and send,
/// so consent is always read at the moment it matters instead of being frozen into a list of people.
/// </summary>
public sealed record CampaignAudienceFilter(
    IReadOnlyList<LeadTemperature>? Temperatures = null,
    IReadOnlyList<Guid>? ParcelIds = null,
    LeadSource? Source = null)
{
    public static readonly CampaignAudienceFilter Everyone = new();

    public IReadOnlyList<LeadTemperature> TemperatureList => Temperatures ?? [];

    public IReadOnlyList<Guid> ParcelIdList => ParcelIds ?? [];
}

/// <summary>Counts only. Removed people are a number here and never a name.</summary>
public sealed record CampaignAudiencePreview(int Eligible, int RemovedForNoConsent, int Matched);

/// <summary>
/// What the campaign promises to move and when. Every metric is one the dashboard already computes,
/// so the result can always be read in the dashboard's own words.
/// </summary>
public sealed record CampaignGoal(CampaignGoalMetric Metric, decimal Target, int WindowDays);

/// <summary>
/// The goal measured after the send, against the baseline stored when the goal was set. Computed on
/// demand and never stored, so it always reflects the records as they are now.
/// </summary>
public sealed record CampaignResult(
    CampaignGoalMetric Metric,
    decimal Baseline,
    decimal Actual,
    bool TargetMet,
    DateTime FromUtc,
    DateTime ToUtc,
    string Summary);

/// <summary>
/// The numbers the delete dialog shows beside the reasons, and the reason those numbers suggest. The
/// person still chooses; this only preselects.
/// </summary>
public sealed record CampaignDeletionBasis(
    string CampaignName,
    string StatusText,
    int RecipientCount,
    int ExportedCount,
    int SentCount,
    int RepliesAfterSend,
    int LeadsAfterSend,
    string ParcelStatusText,
    CampaignDeletionReason? SuggestedReason,
    string MetricsSnapshot);

/// <summary>The audience step: the filter the agent confirmed, with the version they loaded.</summary>
public sealed record CampaignAudienceSaveRequest(int Version, CampaignAudienceFilter Filter);

/// <summary>One row of the export file: a name and the address for the campaign's channel, nothing else.</summary>
public sealed record CampaignRecipient(Guid ContactId, string Name, string Address);

/// <summary>The exact rows written to the hand-off file, taken from the log rather than re-queried.</summary>
public sealed record CampaignExport(IReadOnlyList<CampaignRecipient> Recipients, int Added);

/// <summary>What the campaign editor saves. <paramref name="Version"/> is the row token the editor loaded.</summary>
public sealed record CampaignDraft(
    Guid? Id,
    string Name,
    Guid? ParcelId,
    string Offer,
    DateTime ValidFromUtc,
    DateTime ValidToUtc,
    CampaignChannel Channel,
    string? Subject,
    string Body,
    CampaignAudienceFilter Filter,
    int Version = 0,
    IReadOnlyList<string>? Promotions = null,
    string Reason = "",
    string? OriginKpiKey = null,
    string? OriginRowKey = null,
    CampaignGoal? Goal = null,
    bool DeferAudience = false);

/// <summary>
/// The first step of a campaign: a name, why it exists and how it would reach people. An audience is
/// chosen later, so a draft can be written before anybody is selected.
/// </summary>
public sealed record CampaignCreateRequest(
    string Name,
    string Reason,
    CampaignChannel Channel,
    string? Offer = null,
    Guid? ParcelId = null,
    DateTime? ValidFromUtc = null,
    DateTime? ValidToUtc = null,
    string? OriginKpiKey = null,
    string? OriginRowKey = null,
    CampaignGoal? Goal = null,
    bool DeferAudience = false);

/// <summary>A delete always says why. <see cref="CampaignDeletionReason.Other"/> needs a note.</summary>
public sealed record CampaignDeleteRequest(
    int Version,
    CampaignDeletionReason Reason,
    string? Note = null);

/// <summary>
/// One person the campaign was aimed at, with the consent that was true when the audience was chosen.
/// Names and addresses are shown on the campaign screen only.
/// </summary>
public sealed record CampaignAudienceMemberRow(
    Guid ContactId,
    string Name,
    string Address,
    DateTime ConsentSnapshotAtUtc);

/// <summary>Deleted campaigns counted by the reason a person gave, for the dashboard.</summary>
public sealed record CampaignDeletionSummary(CampaignDeletionReason Reason, string Text, int Count);

/// <summary>One row of the campaign list, with the buttons this session may use already decided.</summary>
public sealed record CampaignListItem(
    Guid Id,
    string Name,
    string? ParcelLabel,
    CampaignChannel Channel,
    CampaignStatus Status,
    int RecipientCount,
    DateTime ValidFromUtc,
    DateTime ValidToUtc,
    DateTime? SubmittedAtUtc,
    string? ReviewNote,
    string StatusText,
    int Version,
    bool CanEdit,
    bool CanReview,
    bool CanExport,
    bool CanMarkSent,
    bool CanCancel,
    bool IsArchived = false,
    bool CanArchive = false,
    string Reason = "",
    string? DeletionReasonText = null,
    string GoalText = "",
    bool CanAudience = false,
    bool CanDelete = false);

/// <summary>A campaign loaded for editing, with its audience filter back in typed form.</summary>
public sealed record CampaignDetail(
    Guid Id,
    string Name,
    Guid? ParcelId,
    string Offer,
    DateTime ValidFromUtc,
    DateTime ValidToUtc,
    CampaignChannel Channel,
    string? Subject,
    string Body,
    CampaignAudienceFilter Filter,
    CampaignStatus Status,
    string? ReviewNote,
    int RecipientCount,
    int Version,
    IReadOnlyList<string> Promotions,
    bool IsArchived = false,
    string Reason = "",
    string? OriginKpiKey = null,
    string? OriginRowKey = null,
    CampaignDeletionReason? DeletionReason = null,
    string? DeletionNote = null,
    IReadOnlyList<CampaignAudienceMemberRow>? Audience = null,
    CampaignGoal? Goal = null,
    string? BaselineSnapshot = null,
    DateTime? DeletedAtUtc = null,
    string? MetricsSnapshotAtDelete = null,
    bool AudienceFilterSet = false);

/// <summary>The text a person copies for a payment reminder. The app prepares it and never sends it.</summary>
public sealed record PaymentReminderText(Guid DealId, Guid ContactId, string Address, string Text);

/// <summary>
/// A campaign as the parcel it names shows it: either the lot the offer features, or a lot listed in
/// the audience. It carries only what the parcel screen prints, never the audience itself.
/// </summary>
public sealed record ParcelCampaign(
    string Name,
    string StatusText,
    IReadOnlyList<string> Promotions,
    DateTime ValidFromUtc,
    DateTime ValidToUtc,
    CampaignChannel Channel,
    int RecipientCount,
    bool IsFeaturedParcel);

/// <summary>One entry of the short "Messages" list on a contact.</summary>
public sealed record ContactMessage(
    Guid Id,
    MessageKind Kind,
    CampaignChannel Channel,
    MessageLogStatus Status,
    DateTime QueuedAtUtc,
    DateTime? SentAtUtc,
    string? CampaignName,
    string? Reason);

/// <summary>A row of the message log a campaign's own screen shows.</summary>
public sealed record CampaignMessage(
    Guid Id,
    string ContactName,
    string Address,
    MessageLogStatus Status,
    string? Reason,
    DateTime QueuedAtUtc,
    DateTime? SentAtUtc);
