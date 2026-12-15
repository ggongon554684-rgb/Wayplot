using WayPlot.domain.Common;

namespace WayPlot.domain.Entities;

public class ServiceCase : BaseEntity
{
    public ServiceCaseKind Kind { get; set; }
    public ServiceCaseStatus Status { get; set; } = ServiceCaseStatus.Open;
    public Guid? ContactId { get; set; }
    public Contact? Contact { get; set; }
    public Guid? OwnerId { get; set; }
    public Owner? Owner { get; set; }
    public Guid? LeadId { get; set; }
    public Lead? Lead { get; set; }
    public Guid? ParcelId { get; set; }
    public Parcel? Parcel { get; set; }
    public Guid? DealId { get; set; }
    public Deal? Deal { get; set; }
    public InteractionChannel Channel { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? Details { get; set; }
    public int? Rating { get; set; }
    public Guid RecordedByStaffId { get; set; }
    public Guid? AssignedToStaffId { get; set; }
    public Guid? SubjectStaffId { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public Guid? ResolvedByStaffId { get; set; }

    /// <summary>
    /// When a Tenant Admin archived this case. Archived rows stay in the table with the reason that
    /// cleared them, so the history survives, but every case list and the complaints queue skip them.
    /// </summary>
    public DateTime? ArchivedAtUtc { get; set; }
    public Guid? ArchivedByStaffId { get; set; }
    public string? ArchiveReason { get; set; }
}
