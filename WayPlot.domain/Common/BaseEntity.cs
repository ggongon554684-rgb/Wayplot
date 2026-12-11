namespace WayPlot.domain.Common;

/// <summary>
/// Base class for the seven branch-owned tenant root tables (Staff, Parcel, Contact, Lead, Deal,
/// Campaign, ServiceCase). Adds <see cref="BranchId"/> (FK to Branches) on top of <see cref="SyncEntity"/>.
/// </summary>
public abstract class BaseEntity : SyncEntity
{
    public Guid? BranchId { get; set; }
}
