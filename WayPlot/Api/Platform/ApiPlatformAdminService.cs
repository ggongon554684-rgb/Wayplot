using WayPlot.domain.Common;
using WayPlot.domain.Services.SuperAdmin;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.SuperAdmin;
using WayPlot.domain.Events;
using WayPlot.domain.Master;

namespace WayPlot.Api.Platform;

/// <summary>
/// IPlatformAdminService over WayPlot.api. The Admin Panel always goes through the API: the
/// desktop never receives or holds a Master connection string, so there is no direct-database mode.
/// </summary>
public sealed class ApiPlatformAdminService(HttpClient http, AuthClient auth) : IPlatformAdminService
{
    private const string AdminRoute = "api/v1/admin";
    private const string PublicRoute = "api/v1/registrations";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<TenantRegistrationSubmitted>> RegisterAsync(
        TenantRegistrationRequest request, CancellationToken ct = default) =>
        call.SendAsync<TenantRegistrationSubmitted>(HttpMethod.Post, PublicRoute, request);

    public Task<ServiceResult<IReadOnlyList<PlanListItem>>> ListRegistrationPlansAsync() =>
        call.SendAsync<IReadOnlyList<PlanListItem>>(HttpMethod.Get, $"{PublicRoute}/plans");

    public Task<ServiceResult<IReadOnlyList<TenantRegistrationListItem>>> ListRegistrationsAsync(
        TenantRegistrationStatus? status = null) =>
        call.SendAsync<IReadOnlyList<TenantRegistrationListItem>>(
            HttpMethod.Get,
            status is null ? $"{AdminRoute}/registrations" : $"{AdminRoute}/registrations?status={status}");

    public Task<ServiceResult<TenantRegistrationDetail>> GetRegistrationAsync(Guid registrationId) =>
        call.SendAsync<TenantRegistrationDetail>(
            HttpMethod.Get, $"{AdminRoute}/registrations/{registrationId}");

    public Task<ServiceResult<ApproveRegistrationResult>> ApproveAsync(
        ApproveRegistrationRequest request, CancellationToken ct = default) =>
        call.SendAsync<ApproveRegistrationResult>(
            HttpMethod.Post,
            $"{AdminRoute}/registrations/{request.RegistrationId}/approve",
            new
            {
                request.PaymentConfirmed,
                request.PaymentReference,
                request.PaidMonths
            });

    public Task<ServiceResult<bool>> RejectAsync(RejectRegistrationRequest request) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{AdminRoute}/registrations/{request.RegistrationId}/reject",
            new { request.Reason });

    public Task<ServiceResult<ApproveRegistrationResult>> RetryProvisioningAsync(
        Guid registrationId, int paidMonths, CancellationToken ct = default) =>
        call.SendAsync<ApproveRegistrationResult>(
            HttpMethod.Post,
            $"{AdminRoute}/registrations/{registrationId}/retry",
            new { PaidMonths = paidMonths });

    public Task<ServiceResult<IReadOnlyList<PlanListItem>>> ListPlansAsync(bool includeInactive) =>
        call.SendAsync<IReadOnlyList<PlanListItem>>(
            HttpMethod.Get, $"{AdminRoute}/plans?includeInactive={includeInactive}");

    public Task<ServiceResult<PlanListItem>> SavePlanAsync(PlanSaveRequest request) =>
        call.SendAsync<PlanListItem>(HttpMethod.Post, $"{AdminRoute}/plans", request);

    public Task<ServiceResult<IReadOnlyList<TenantSubscriptionRow>>> ListTenantsAsync() =>
        call.SendAsync<IReadOnlyList<TenantSubscriptionRow>>(HttpMethod.Get, $"{AdminRoute}/tenants");

    public Task<ServiceResult<bool>> RenewAsync(RenewSubscriptionRequest request) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{AdminRoute}/tenants/{request.TenantId}/renew",
            new { request.PaidMonths, request.PaymentReference });

    public Task<ServiceResult<bool>> ChangePlanAsync(ChangePlanRequest request) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{AdminRoute}/tenants/{request.TenantId}/plan",
            new { request.PlanId, request.PaidMonths, request.PaymentReference });

    public Task<ServiceResult<bool>> SuspendAsync(SuspendTenantRequest request) =>
        call.SendAsync<bool>(
            HttpMethod.Post,
            $"{AdminRoute}/tenants/{request.TenantId}/suspend",
            new { request.Reason });

    public Task<ServiceResult<bool>> ReactivateAsync(Guid tenantId) =>
        call.SendAsync<bool>(HttpMethod.Post, $"{AdminRoute}/tenants/{tenantId}/reactivate");

    public Task<ServiceResult<CreatedTenantLogin>> ResetTenantAdminPasswordAsync(
        Guid tenantId, CancellationToken ct = default) =>
        call.SendAsync<CreatedTenantLogin>(
            HttpMethod.Post, $"{AdminRoute}/tenants/{tenantId}/reset-admin-password");

    public Task<ServiceResult<PlatformOverview>> GetOverviewAsync() =>
        call.SendAsync<PlatformOverview>(HttpMethod.Get, $"{AdminRoute}/overview");
}
