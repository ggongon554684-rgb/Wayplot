using WayPlot.domain.Common;
using WayPlot.domain.Events;

namespace WayPlot.domain.Contracts.SuperAdmin;

/// <summary>What a business sends to ask for a workspace. Anonymous: no token is needed.</summary>
public sealed record TenantRegistrationRequest(
    string BusinessName,
    string ContactName,
    string Email,
    string Phone,
    Guid PlanId,
    string PaymentReference,
    byte[]? PaymentProofImage = null,
    string? PaymentProofFileName = null);

/// <summary>What the business sees after submitting. It never names another registration.</summary>
public sealed record TenantRegistrationSubmitted(Guid RegistrationId, string Message);

/// <summary>One registration as the Admin Panel lists it. No customer or money data is involved.</summary>
public sealed record TenantRegistrationListItem(
    Guid Id,
    string BusinessName,
    string ContactName,
    string Email,
    string Phone,
    string PlanName,
    Tier? PlanTier,
    string PaymentReference,
    TenantRegistrationStatus Status,
    DateTime SubmittedAtUtc,
    string? ProvisioningNote,
    Guid? TenantId)
{
    public bool HasPaymentProof { get; init; }
}

/// <summary>Full detail of one registration, shown to the Super Admin in a dialog.</summary>
public sealed record TenantRegistrationDetail(
    Guid Id,
    string BusinessName,
    string ContactName,
    string Email,
    string Phone,
    string PlanName,
    Tier? PlanTier,
    string PaymentReference,
    TenantRegistrationStatus Status,
    DateTime SubmittedAtUtc,
    DateTime? ReviewedAtUtc,
    string? RejectionReason,
    string? ProvisioningNote,
    Guid? TenantId,
    string? TenantName,
    byte[]? PaymentProofImage,
    string? PaymentProofFileName,
    string? PaymentProofContentType);

/// <summary>
/// The Super Admin confirms the payment and says how many months were paid. The reference must
/// match the one the business gave, so approval cannot be granted for a different payment.
/// </summary>
public sealed record ApproveRegistrationRequest(
    Guid RegistrationId,
    bool PaymentConfirmed,
    string PaymentReference,
    int PaidMonths);

/// <summary>
/// The first Tenant Admin login. The temporary password is shown once and is never stored in
/// plain text, so it exists only in this result.
/// </summary>
public sealed record ApproveRegistrationResult(
    Guid RegistrationId,
    Guid TenantId,
    string TenantName,
    string LoginUsername,
    string TemporaryPassword,
    DateTime ExpiresAtUtc);

public sealed record RejectRegistrationRequest(Guid RegistrationId, string Reason);

public sealed record PlanListItem(Guid Id, string Name, Tier Tier, decimal MonthlyPrice, bool IsActive);

/// <summary>Creates a plan when <see cref="Id"/> is null, otherwise edits that plan.</summary>
public sealed record PlanSaveRequest(Guid? Id, string Name, Tier Tier, decimal MonthlyPrice, bool IsActive);

/// <summary>One tenant with the facts the subscription screen needs.</summary>
public sealed record TenantSubscriptionRow(
    Guid TenantId,
    string TenantName,
    Guid PlanId,
    string PlanName,
    Tier PlanTier,
    TenantStatus TenantStatus,
    SubscriptionStatus? SubscriptionStatus,
    DateTime? ExpiresAtUtc,
    int DaysLeft,
    decimal MonthlyPrice,
    string? SuspendedReason,
    int SchemaVersion);

public sealed record RenewSubscriptionRequest(Guid TenantId, int PaidMonths, string PaymentReference);

/// <summary>Upgrade or downgrade: the old subscription is closed as Replaced and a new one starts.</summary>
public sealed record ChangePlanRequest(Guid TenantId, Guid PlanId, int PaidMonths, string PaymentReference);

public sealed record SuspendTenantRequest(Guid TenantId, string Reason);

/// <summary>One labelled count on the platform overview.</summary>
public sealed record PlatformCount(string Label, int Count);

/// <summary>
/// Platform numbers. Every figure comes from Master tables only: the platform never reads a
/// tenant's customers or money records.
/// </summary>
public sealed record PlatformOverview(
    int TotalTenants,
    IReadOnlyList<PlatformCount> TenantsByStatus,
    IReadOnlyList<PlatformCount> TenantsByTier,
    int PendingRegistrations,
    int ActiveSubscriptions,
    decimal MonthlyRecurringRevenue,
    int ExpiringWithin30Days,
    int FailedProvisioning,
    int NotOnLatestSchemaVersion)
{
    public int LatestSchemaVersion { get; init; }
}
