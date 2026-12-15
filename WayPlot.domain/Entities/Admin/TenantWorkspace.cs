using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;

namespace WayPlot.domain.Entities;

/// <summary>Staff row inside a tenant database. UserId is the login in the Master database.</summary>
public class Staff : BaseEntity
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.Agent;
    public bool IsActive { get; set; } = true;
}

public class Branch : SyncEntity
{
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Tier C per-branch commission split. When present for a branch, CompanyPercent + BranchPercent +
/// AgentPercent = 100 overrides the workspace-wide share percentages for deals closed in that branch.
/// </summary>
public class BranchCommissionSplit : SyncEntity
{
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }
    public decimal CompanyPercent { get; set; }
    public decimal BranchPercent { get; set; }
    public decimal AgentPercent { get; set; }
}

/// <summary>Per-tenant rules as key/value: scoring points, reminder periods, pipeline stages, company profile.</summary>
public class Setting : SyncEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

/// <summary>One dismissed reminder/action item per staff member. Normalized out of Settings JSON.</summary>
public class ActionDismissalRecord : SyncEntity
{
    public Guid StaffId { get; set; }
    public Staff? Staff { get; set; }
    public string Signature { get; set; } = string.Empty;
    public DateTime DismissedAtUtc { get; set; }
}

/// <summary>Queue of local changes waiting for the cloud backup. Not syncable itself.</summary>
public class OutboxEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Retrying the same ChangeId must never create a duplicate in the cloud.</summary>
    public Guid ChangeId { get; set; } = Guid.NewGuid();
    public string TableName { get; set; } = string.Empty;
    public Guid RecordId { get; set; }
    public string Operation { get; set; } = "Upsert";
    public string PayloadJson { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public int Attempts { get; set; }
}
