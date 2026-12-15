using WayPlot.domain.Common;

namespace WayPlot.domain.Entities;

/// <summary>
/// A promotional campaign. The audience is stored as the filter that produced it, never as a list of
/// people, so every export and every count re-checks consent at the moment it runs.
/// </summary>
public class Campaign : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid? ParcelId { get; set; }
    public Parcel? Parcel { get; set; }
    public string Offer { get; set; } = string.Empty;
    /// <summary>
    /// The promotions the campaign includes ("Free cleaning", "Price discount"), one row each in
    /// <see cref="CampaignPromotion"/>. The offer runs for ValidFromUtc..ValidToUtc; individual promos
    /// carry no date of their own.
    /// </summary>
    public ICollection<CampaignPromotion> Promotions { get; set; } = [];
    public DateTime ValidFromUtc { get; set; }
    public DateTime ValidToUtc { get; set; }
    public CampaignChannel Channel { get; set; } = CampaignChannel.Sms;
    /// <summary>Email only. Null for SMS.</summary>
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    /// <summary>True once the audience phase has been saved at least once.</summary>
    public bool AudienceFilterSet { get; set; }
    /// <summary>Optional lead-source audience filter, normalized out of the old AudienceJson.</summary>
    public LeadSource? AudienceFilterSource { get; set; }
    /// <summary>Many-to-many audience filter targeting one or more parcels.</summary>
    public ICollection<CampaignFilterParcel> FilterParcels { get; set; } = [];
    /// <summary>Optional lead-temperature audience filter rows.</summary>
    public ICollection<CampaignFilterTemperature> FilterTemperatures { get; set; } = [];
    /// <summary>Saved audience snapshot rows for this campaign.</summary>
    public ICollection<CampaignAudienceMember> Audience { get; set; } = [];
    /// <summary>Why this campaign exists. Required from the first draft, before any audience is chosen.</summary>
    public string Reason { get; set; } = string.Empty;
    /// <summary>The dashboard card a campaign was started from, when it was started from one.</summary>
    public string? OriginKpiKey { get; set; }
    /// <summary>The drilldown row a campaign was started from, when it was started from one.</summary>
    public string? OriginRowKey { get; set; }
    /// <summary>
    /// What the campaign promises to move, and by how much inside how many days after it is sent.
    /// Null when nobody set a goal; a campaign without one cannot show a result.
    /// </summary>
    public CampaignGoalMetric? GoalMetric { get; set; }
    public decimal? GoalTarget { get; set; }
    public int? GoalWindowDays { get; set; }
    /// <summary>
    /// What the dashboard said about the parcel and the goal metric when the campaign was created,
    /// with the date. Text only: it is an audit record of the numbers a person was looking at.
    /// </summary>
    public string? BaselineSnapshot { get; set; }
    /// <summary>The baseline as a number, so the result can compare it without reading the text.</summary>
    public decimal? BaselineMeasure { get; set; }
    /// <summary>The BI numbers shown when the campaign was deleted, kept as the audit record.</summary>
    public string? MetricsSnapshotAtDelete { get; set; }
    /// <summary>
    /// Why the campaign was deleted. A deleted campaign keeps this, so the dashboard can report the
    /// reasons and never has to guess. Null while the campaign is not deleted.
    /// </summary>
    public CampaignDeletionReason? DeletionReason { get; set; }
    public string? DeletionNote { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public Guid? DeletedByStaffId { get; set; }
    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public Guid? SubmittedByStaffId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByStaffId { get; set; }
    public DateTime? MarkedSentAtUtc { get; set; }
    public Guid? MarkedSentByStaffId { get; set; }
    public Guid CreatedByStaffId { get; set; }
}

/// <summary>Many-to-many junction between <see cref="Campaign"/> and <see cref="Parcel"/> for audience targeting.</summary>
public class CampaignFilterParcel : SyncEntity
{
    public Guid CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public Guid ParcelId { get; set; }
    public Parcel? Parcel { get; set; }
}

/// <summary>One selected lead-temperature band in a campaign's audience filter.</summary>
public class CampaignFilterTemperature : SyncEntity
{
    public Guid CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public LeadTemperature Temperature { get; set; }
}

/// <summary>
/// One promotion a campaign includes. A row per label is the normalized form of the old JSON array:
/// the label is stored once, and a campaign can be read, counted and filtered by promotion in SQL.
/// </summary>
public class CampaignPromotion : SyncEntity
{
    public Guid CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public string Label { get; set; } = string.Empty;
}

/// <summary>
/// One person the campaign was aimed at, with the consent that was true when the audience was
/// chosen. The row is a snapshot for reporting; every export still re-reads consent, so a person who
/// withdraws it is never messaged because an old row says yes. Table name: CampaignAudience.
/// </summary>
public class CampaignAudienceMember : SyncEntity
{
    public Guid CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public Guid ContactId { get; set; }
    public Contact? Contact { get; set; }
    /// <summary>Consent for each channel at the moment the person was selected, per channel.</summary>
    public bool ConsentSmsAtSelection { get; set; }
    public bool ConsentEmailAtSelection { get; set; }
    /// <summary>When the person was put into the audience.</summary>
    public DateTime SelectedAtUtc { get; set; }
    /// <summary>
    /// Why this person was not messaged, when the send step dropped them. Null while the row still
    /// counts as a recipient. The snapshot is history; the send always re-reads consent.
    /// </summary>
    public CampaignAudienceExclusion? ExcludedReason { get; set; }
}

/// <summary>
/// One message prepared for one person. It records what the app handed off and what a person says
/// happened, and it deliberately is not an <see cref="Interaction"/>: a promo is not customer activity,
/// so it must never touch a lead score or reset the quiet-lead clock.
/// </summary>
public class MessageLog : SyncEntity
{
    public MessageKind Kind { get; set; }
    public Guid? CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public Guid ContactId { get; set; }
    public Contact? Contact { get; set; }
    public Guid? DealId { get; set; }
    public CampaignChannel Channel { get; set; }
    /// <summary>The phone number or email address the message was prepared for.</summary>
    public string Address { get; set; } = string.Empty;
    public MessageLogStatus Status { get; set; }
    public string? Reason { get; set; }
    public DateTime QueuedAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    /// <summary>How it left the app, for example "manual". Null while it has not been sent.</summary>
    public string? SentVia { get; set; }
}
