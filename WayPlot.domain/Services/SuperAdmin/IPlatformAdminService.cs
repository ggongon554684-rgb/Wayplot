using WayPlot.domain.Common;
using WayPlot.domain.Contracts.SuperAdmin;

namespace WayPlot.domain.Services.SuperAdmin;

/// <summary>
/// Creates the first Tenant Admin login for a new tenant, with a cryptographically random
/// temporary password. The plain text exists only in the returned result.
/// </summary>
public interface ITenantLoginProvisioner
{
    Task<ServiceResult<CreatedTenantLogin>> CreateTenantAdminAsync(
        Guid tenantId,
        string businessName,
        CancellationToken ct = default);

    /// <summary>
    /// Sets a new random temporary password on the login approval created for the tenant. The old
    /// password stops working and the new one exists only in the returned result.
    /// </summary>
    Task<ServiceResult<CreatedTenantLogin>> ResetTenantAdminPasswordAsync(
        Guid tenantId,
        string businessName,
        CancellationToken ct = default);
}

public sealed record CreatedTenantLogin(string Username, string TemporaryPassword);

/// <summary>
/// Brings one tenant database up to the current schema. The implementation reuses the same step
/// logic and the same expected-last-migration check as the all-tenant migration.
/// </summary>
public interface ITenantProvisioner
{
    Task<ServiceResult<bool>> ProvisionAsync(Guid tenantId, CancellationToken ct = default);
}

/// <summary>
/// The Admin Panel: tenant registrations, plans, subscriptions and the platform overview. Every
/// method except <see cref="RegisterAsync"/> is for a Super Admin only. No method reads a tenant's
/// customer or money records.
/// </summary>
public interface IPlatformAdminService
{
    /// <summary>Anonymous: the only public method. Refuses a duplicate pending registration.</summary>
    Task<ServiceResult<TenantRegistrationSubmitted>> RegisterAsync(
        TenantRegistrationRequest request, CancellationToken ct = default);

    /// <summary>Anonymous: the active plans the registration form offers. Only name, tier and price.</summary>
    Task<ServiceResult<IReadOnlyList<PlanListItem>>> ListRegistrationPlansAsync();

    Task<ServiceResult<IReadOnlyList<TenantRegistrationListItem>>> ListRegistrationsAsync(
        TenantRegistrationStatus? status = null);

    Task<ServiceResult<TenantRegistrationDetail>> GetRegistrationAsync(Guid registrationId);

    Task<ServiceResult<ApproveRegistrationResult>> ApproveAsync(
        ApproveRegistrationRequest request, CancellationToken ct = default);

    Task<ServiceResult<bool>> RejectAsync(RejectRegistrationRequest request);

    /// <summary>Retries provisioning for a registration that stayed Pending, reusing its database.</summary>
    Task<ServiceResult<ApproveRegistrationResult>> RetryProvisioningAsync(
        Guid registrationId, int paidMonths, CancellationToken ct = default);

    Task<ServiceResult<IReadOnlyList<PlanListItem>>> ListPlansAsync(bool includeInactive);

    Task<ServiceResult<PlanListItem>> SavePlanAsync(PlanSaveRequest request);

    Task<ServiceResult<IReadOnlyList<TenantSubscriptionRow>>> ListTenantsAsync();

    Task<ServiceResult<bool>> RenewAsync(RenewSubscriptionRequest request);

    Task<ServiceResult<bool>> ChangePlanAsync(ChangePlanRequest request);

    Task<ServiceResult<bool>> SuspendAsync(SuspendTenantRequest request);

    Task<ServiceResult<bool>> ReactivateAsync(Guid tenantId);

    /// <summary>
    /// Gives a tenant's Tenant Admin login a new temporary password, for a tenant whose password
    /// was lost. The password is shown once and is never stored in plain text.
    /// </summary>
    Task<ServiceResult<CreatedTenantLogin>> ResetTenantAdminPasswordAsync(
        Guid tenantId, CancellationToken ct = default);

    Task<ServiceResult<PlatformOverview>> GetOverviewAsync();
}
