using WayPlot.domain.Common;

namespace WayPlot.domain.Entities;

public class Deal : BaseEntity
{
    public Guid LeadId { get; set; }
    public Lead Lead { get; set; } = null!;
    public Guid ParcelId { get; set; }
    public Parcel Parcel { get; set; } = null!;
    public Guid ContactId { get; set; }
    public Contact Contact { get; set; } = null!;
    public Guid AgentStaffId { get; set; }
    public decimal Price { get; set; }
    public decimal Discount { get; set; }
    public decimal ReservationFee { get; set; }
    public decimal DownPayment { get; set; }
    public bool IsInstallment { get; set; }
    public int InstallmentCount { get; set; }
    public decimal InstallmentAmount { get; set; }
    public int DueDay { get; set; }
    public decimal LatePenaltyPercentPerMonth { get; set; }
    public DealStatus Status { get; set; } = DealStatus.Current;
    /// <summary>True while the deal holds the parcel. A filtered unique index allows only one active deal per parcel.</summary>
    public bool IsActive { get; set; } = true;
    public DateTime? ConfirmedAtUtc { get; set; }
    public Guid? ConfirmedByStaffId { get; set; }
    public string? TerminationReason { get; set; }
    public DealMoneyOutcome? TerminationMoneyOutcome { get; set; }
    public decimal? RefundedAmount { get; set; }
    public DateTime? TerminatedAtUtc { get; set; }
    public Guid? TerminatedByStaffId { get; set; }
    public List<Payment> Payments { get; set; } = [];
    public List<Commission> Commissions { get; set; } = [];
}

public class Payment : SyncEntity
{
    public Guid DealId { get; set; }
    public Deal Deal { get; set; } = null!;
    public DateTime PaidAtUtc { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string ReceiptNo { get; set; } = string.Empty;
    public Guid? RecordedByStaffId { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.AwaitingAdmin;
    public string? ReviewNote { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public Guid? ConfirmedByStaffId { get; set; }
}

public class Commission : SyncEntity
{
    public Guid DealId { get; set; }
    public Deal Deal { get; set; } = null!;
    public CommissionRecipientKind RecipientKind { get; set; } = CommissionRecipientKind.Staff;
    public Guid? RecipientStaffId { get; set; }
    public Staff? RecipientStaff { get; set; }
    public decimal? Rate { get; set; }
    public decimal Amount { get; set; }
    public CommissionStatus Status { get; set; } = CommissionStatus.Pending;
    public DateTime? PaidAtUtc { get; set; }
}

public class ReferralBonus : SyncEntity
{
    public Guid DealId { get; set; }
    public Deal Deal { get; set; } = null!;
    public ReferrerKind ReferrerKind { get; set; } = ReferrerKind.External;
    public Guid? ReferrerContactId { get; set; }
    public Contact? ReferrerContact { get; set; }
    public Guid? ReferrerStaffId { get; set; }
    public Staff? ReferrerStaff { get; set; }
    public Guid? ExternalReferrerId { get; set; }
    public ExternalReferrer? ExternalReferrer { get; set; }
    /// <summary>Intentional historical payout snapshot of the referrer's name at deal creation.</summary>
    public string ReferrerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public CommissionStatus Status { get; set; } = CommissionStatus.Pending;
    public DateTime? PaidAtUtc { get; set; }
}

public class Document : SyncEntity
{
    public Guid? DealId { get; set; }
    public Deal? Deal { get; set; }
    public Guid? ParcelId { get; set; }
    public Parcel? Parcel { get; set; }
    public DocumentType Type { get; set; }
    public string FileName { get; set; } = string.Empty;
    public Guid? UploadedByStaffId { get; set; }
}

public class DocumentData : SyncEntity
{
    public Guid DocumentId { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public byte[] Content { get; set; } = [];
}

public class LandownerPayout : SyncEntity
{
    public Guid DealId { get; set; }
    public Deal Deal { get; set; } = null!;
    public Guid? RecordedByStaffId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAtUtc { get; set; }
    public string Reference { get; set; } = string.Empty;
}

/// <summary>One versioned commission rule configuration. Normalized out of Settings JSON.</summary>
public class CommissionRuleVersionRecord : SyncEntity
{
    public int RuleVersion { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string ChangedBy { get; set; } = string.Empty;
    public CommissionCalculationType CommissionType { get; set; } = CommissionCalculationType.Percent;
    public decimal CommissionAmount { get; set; }
    public decimal AgentSharePercent { get; set; }
    public decimal CompanySharePercent { get; set; }
    public decimal BranchManagerSharePercent { get; set; }
    public CommissionCalculationType ReferralType { get; set; } = CommissionCalculationType.Fixed;
    public decimal ReferralAmount { get; set; }
    public CommissionPayableTiming PayableTiming { get; set; } = CommissionPayableTiming.AfterDownPayment;
    public List<CommissionRuleAgentOverride> AgentOverrides { get; set; } = [];
    public List<CommissionRuleParcelOverride> ParcelOverrides { get; set; } = [];
}

/// <summary>Many-to-many junction between <see cref="CommissionRuleVersionRecord"/> and <see cref="Staff"/>.</summary>
public class CommissionRuleAgentOverride : SyncEntity
{
    public Guid RuleVersionId { get; set; }
    public CommissionRuleVersionRecord? RuleVersion { get; set; }
    public Guid StaffId { get; set; }
    public Staff? Staff { get; set; }
    public CommissionCalculationType CalculationType { get; set; } = CommissionCalculationType.Percent;
    public decimal Amount { get; set; }
}

/// <summary>Many-to-many junction between <see cref="CommissionRuleVersionRecord"/> and <see cref="Parcel"/>.</summary>
public class CommissionRuleParcelOverride : SyncEntity
{
    public Guid RuleVersionId { get; set; }
    public CommissionRuleVersionRecord? RuleVersion { get; set; }
    public Guid ParcelId { get; set; }
    public Parcel? Parcel { get; set; }
    public CommissionCalculationType CalculationType { get; set; } = CommissionCalculationType.Percent;
    public decimal Amount { get; set; }
}
