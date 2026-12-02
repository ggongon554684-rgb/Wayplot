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
}
