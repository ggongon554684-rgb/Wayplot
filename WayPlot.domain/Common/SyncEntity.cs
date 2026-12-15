namespace WayPlot.domain.Common;

/// <summary>
/// Common syncable columns shared by every tenant table: GUID key (offline-safe), audit fields,
/// Version (optimistic concurrency), SyncStatus (cloud backup queue) and IsDeleted (soft delete).
/// Child and workspace-wide tables inherit this directly without a redundant BranchId column.
/// </summary>
public abstract class SyncEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public SyncStatus SyncStatus { get; set; } = SyncStatus.Pending;
    public bool IsDeleted { get; set; }
}
