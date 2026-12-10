namespace WayPlot.domain.Common;

public enum Tier { A = 1, B = 2, C = 3 }
public enum TenantStatus { Provisioning, Active, Suspended, Failed }
public enum SubscriptionStatus { Active, Suspended, Expired }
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
/// <summary>The approval flow a promo campaign moves through. Rejected returns to Draft with a note.</summary>
public enum CampaignStatus { Draft, PendingApproval, Approved, Rejected, Sent, Cancelled, Expired }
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
