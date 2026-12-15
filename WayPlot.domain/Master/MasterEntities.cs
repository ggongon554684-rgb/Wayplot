using WayPlot.domain.Common;

namespace WayPlot.domain.Master;

public class Plan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public Tier Tier { get; set; }
    public decimal MonthlyPrice { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    /// <summary>Workspace provisioning lifecycle (Provisioning, Active, Failed). Billing suspension lives on Subscription.Status.</summary>
    public TenantStatus Status { get; set; } = TenantStatus.Provisioning;
    public string ServerName { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public int SchemaVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Tenant? Tenant { get; set; }
    public Guid PlanId { get; set; }
    public Plan? Plan { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    /// <summary>Why the subscription was suspended. Empty otherwise.</summary>
    public string? SuspendedReason { get; set; }
}

/// <summary>
/// A public request for a WayPlot workspace. The Super Admin approves or rejects it; approval
/// creates the tenant, its database, its subscription and its first Tenant Admin login.
/// </summary>
public class TenantRegistration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string BusinessName { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public Guid PlanId { get; set; }
    public Plan? Plan { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    /// <summary>The uploaded payment receipt picture. Null when none was provided.</summary>
    public byte[]? PaymentProofImage { get; set; }
    public string? PaymentProofFileName { get; set; }
    public string? PaymentProofContentType { get; set; }
    public TenantRegistrationStatus Status { get; set; } = TenantRegistrationStatus.Pending;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? TenantId { get; set; }
    public Tenant? Tenant { get; set; }
    /// <summary>What went wrong while provisioning, so a retry has context.</summary>
    public string? ProvisioningNote { get; set; }
}
