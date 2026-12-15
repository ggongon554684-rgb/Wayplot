using WayPlot.domain.Entities;

namespace WayPlot.domain.Common;

public enum Tier { A = 1, B = 2, C = 3 }
public enum TenantStatus { Provisioning, Active, Suspended, Failed }
/// <summary><see cref="Replaced"/> is appended so a closed-out subscription keeps its row and
/// every stored text value keeps its meaning.</summary>
public enum SubscriptionStatus { Active, Suspended, Expired, Replaced }
public enum SyncStatus { Pending, Synced, Conflict }
public enum ParcelStatus { Available, Reserved, Sold, Leased }
public enum ContactType { Customer, Landowner, Client }
public enum PersonKind { Customer, Client, Landowner }
public enum DealType { Sale, Lease }
public enum LeadSource { Signboard, WalkIn, PhoneCall, Facebook, Referral, Other, Import }
public enum LeadStage { New, Contacted, Viewing, Negotiation, Closed, Lost, Custom1, Custom2, Custom3, Custom4 }
public enum InteractionType { Inquiry, Complaint, Feedback }
public enum InteractionChannel { Call, Sms, Email, WalkIn, Viewing, Note }
/// <summary>
/// Who made contact on a logged Call, SMS or Email. <see cref="Unknown"/> is what every row logged before
/// this field existed carries, so those rows still count as replies and no lead changes band.
/// <see cref="NotApplicable"/> is stored on Walk-in, Viewing and Note rows, which have no direction.
/// </summary>
public enum InteractionDirection { Unknown, CustomerToUs, UsToCustomer, NotApplicable }
/// <summary>
/// The approval flow a promo campaign moves through. Rejected returns to Draft with a note.
/// <see cref="Deleted"/> is appended last so every stored text value keeps its meaning: a deleted
/// campaign keeps its status instead of becoming invisible to the dashboard's soft-delete filter.
/// </summary>
public enum CampaignStatus { Draft, PendingApproval, Approved, Rejected, Sent, Cancelled, Expired, Deleted }

/// <summary>
/// What a campaign promises to move. Every member is a figure the dashboard already computes for a
/// parcel, so a goal can never ask for a number BI does not report. Appended only.
/// </summary>
public enum CampaignGoalMetric
{
    /// <summary>The dashboard's "Inquiries by region" count for the parcel's leads.</summary>
    LeadsOnParcel,
    /// <summary>The dashboard's "Open leads" count for the parcel's leads.</summary>
    OpenLeadsOnParcel,
    /// <summary>The dashboard's "Closed value" deals for the parcel.</summary>
    ClosedDealsOnParcel,
    /// <summary>The dashboard's "Collected" payments for the parcel.</summary>
    CollectedOnParcel,
    /// <summary>The dashboard's "Pipeline value" for the parcel.</summary>
    PipelineValueOnParcel
}

/// <summary>
/// Why a selected person was not messaged at send time. The audience row is kept with this reason, so
/// the audit trail says who dropped out and why. Appended only.
/// </summary>
public enum CampaignAudienceExclusion { ConsentWithdrawn, ContactArchived }
/// <summary>The only channels a campaign can use, because consent is stored per channel.</summary>
public enum CampaignChannel { Sms, Email }
/// <summary>What one row of the message log is about.</summary>
public enum MessageKind { Promo, PaymentReminder }
/// <summary>Where a prepared message stands. Exported means it is in the hand-off file, not that it was sent.</summary>
public enum MessageLogStatus { Exported, Sent, Skipped, Failed }
public enum ComplaintStatus { Open, Resolved }
public enum DealStatus { Current, Overdue, FullyPaid, Cancelled, Defaulted }
public enum DealMoneyOutcome { Refunded, PartlyRefunded, Kept }
public enum PaymentStatus { AwaitingAdmin, Confirmed, Returned }
public enum PaymentMethod { Cash, BankTransfer, GCash }
public enum CommissionStatus { Pending, Approved, Paid, Cancelled, PaidNeedsReview }
public enum CommissionCalculationType { Fixed, Percent }
public enum CommissionPayableTiming { OnConfirmation, AfterDownPayment }
public enum PayoutKind { Commission, ReferralBonus, LandownerPayout }
public enum DocumentType { Contract, DeedOfSale, Title, TaxDeclaration, BuyerId, Receipt }
public enum ServiceCaseKind { Inquiry, Complaint, Feedback }
public enum ServiceCaseStatus { Open, InReview, Resolved }
/// <summary>
/// Why a campaign was deleted. A delete always carries one, so the business intelligence report can
/// say why campaigns stop instead of only that they stopped. <see cref="Other"/> needs a note.
/// Appended after the existing members so every stored text value keeps its meaning.
/// </summary>
public enum CampaignDeletionReason
{
    NoResponse,
    NoLeadsGenerated,
    LotNoLongerAvailable,
    PriceOrOfferChanged,
    WrongAudience,
    SentInError,
    Other
}

/// <summary>Tier B lead-scoring band. Computed on read and never stored, so it needs no column.</summary>
public enum LeadTemperature { Cold, Warm, Hot }

/// <summary>Where a public tenant registration stands. Appended only; stored as text.</summary>
public enum TenantRegistrationStatus { Pending, Approved, Rejected }

/// <summary>Discriminates the exclusive referrer target on ContactReferrals and ReferralBonuses. Stored as text.</summary>
public enum ReferrerKind { Contact, Staff, External }

/// <summary>Discriminates whether a Commission row belongs to a Staff member or to the Company. Stored as text.</summary>
public enum CommissionRecipientKind { Staff, Company }
