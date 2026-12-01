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
    /// The promotions the campaign includes ("Free cleaning", "Price discount"), as a JSON array of
    /// short labels. The offer runs for ValidFromUtc..ValidToUtc; individual promos carry no date.
    /// </summary>
    public string PromotionsJson { get; set; } = "[]";
    public DateTime ValidFromUtc { get; set; }
    public DateTime ValidToUtc { get; set; }
    public CampaignChannel Channel { get; set; } = CampaignChannel.Sms;
    /// <summary>Email only. Null for SMS.</summary>
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    /// <summary>The audience filter, as JSON. Names and addresses are never stored here.</summary>
    public string AudienceJson { get; set; } = string.Empty;
    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public Guid? SubmittedByStaffId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByStaffId { get; set; }
    /// <summary>How many recipients the audience held when the campaign was submitted.</summary>
    public int RecipientCount { get; set; }
    public DateTime? MarkedSentAtUtc { get; set; }
    public Guid? MarkedSentByStaffId { get; set; }
    public Guid CreatedByStaffId { get; set; }
}

/// <summary>
/// One message prepared for one person. It records what the app handed off and what a person says
/// happened, and it deliberately is not an <see cref="Interaction"/>: a promo is not customer activity,
/// so it must never touch a lead score or reset the quiet-lead clock.
/// </summary>
public class MessageLog : BaseEntity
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
