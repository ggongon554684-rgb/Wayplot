using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.SuperAdmin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.SuperAdmin;
using WayPlot.domain.Events;
using WayPlot.domain.Master;

namespace WayPlot.api.Controllers.SuperAdmin;

/// <summary>
/// The Admin Panel. Deliberately thin: bind the request, call IPlatformAdminService, return the
/// envelope. The role attribute refuses every tenant role; the service refuses them again and
/// touches Master tables only, never a tenant's customer or money records.
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = Roles.SuperAdmin)]
public sealed class AdminPanelController(IPlatformAdminService platform) : ControllerBase
{
    [HttpGet("registrations")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<TenantRegistrationListItem>>> ListRegistrationsAsync(
        [FromQuery] TenantRegistrationStatus? status = null) =>
        ServiceResultEnvelope<IReadOnlyList<TenantRegistrationListItem>>.From(
            await platform.ListRegistrationsAsync(status));

    [HttpGet("registrations/{id:guid}")]
    public async Task<ServiceResultEnvelope<TenantRegistrationDetail>> GetRegistrationAsync(Guid id) =>
        ServiceResultEnvelope<TenantRegistrationDetail>.From(await platform.GetRegistrationAsync(id));

    [HttpPost("registrations/{id:guid}/approve")]
    public async Task<ServiceResultEnvelope<ApproveRegistrationResult>> ApproveAsync(
        Guid id, [FromBody] ApproveRegistrationInput input) =>
        ServiceResultEnvelope<ApproveRegistrationResult>.From(await platform.ApproveAsync(
            new ApproveRegistrationRequest(id, input.PaymentConfirmed, input.PaymentReference, input.PaidMonths)));

    [HttpPost("registrations/{id:guid}/reject")]
    public async Task<ServiceResultEnvelope<bool>> RejectAsync(
        Guid id, [FromBody] RejectRegistrationInput input) =>
        ServiceResultEnvelope<bool>.From(await platform.RejectAsync(
            new RejectRegistrationRequest(id, input.Reason)));

    [HttpPost("registrations/{id:guid}/retry")]
    public async Task<ServiceResultEnvelope<ApproveRegistrationResult>> RetryAsync(
        Guid id, [FromBody] RetryProvisioningInput input) =>
        ServiceResultEnvelope<ApproveRegistrationResult>.From(
            await platform.RetryProvisioningAsync(id, input.PaidMonths));

    [HttpGet("plans")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<PlanListItem>>> ListPlansAsync(
        [FromQuery] bool includeInactive = true) =>
        ServiceResultEnvelope<IReadOnlyList<PlanListItem>>.From(
            await platform.ListPlansAsync(includeInactive));

    [HttpPost("plans")]
    public async Task<ServiceResultEnvelope<PlanListItem>> SavePlanAsync([FromBody] PlanSaveRequest request) =>
        ServiceResultEnvelope<PlanListItem>.From(await platform.SavePlanAsync(request));

    [HttpGet("tenants")]
    public async Task<ServiceResultEnvelope<IReadOnlyList<TenantSubscriptionRow>>> ListTenantsAsync() =>
        ServiceResultEnvelope<IReadOnlyList<TenantSubscriptionRow>>.From(await platform.ListTenantsAsync());

    [HttpPost("tenants/{id:guid}/renew")]
    public async Task<ServiceResultEnvelope<bool>> RenewAsync(
        Guid id, [FromBody] RenewSubscriptionInput input) =>
        ServiceResultEnvelope<bool>.From(await platform.RenewAsync(
            new RenewSubscriptionRequest(id, input.PaidMonths, input.PaymentReference)));

    [HttpPost("tenants/{id:guid}/plan")]
    public async Task<ServiceResultEnvelope<bool>> ChangePlanAsync(
        Guid id, [FromBody] ChangePlanInput input) =>
        ServiceResultEnvelope<bool>.From(await platform.ChangePlanAsync(
            new ChangePlanRequest(id, input.PlanId, input.PaidMonths, input.PaymentReference)));

    [HttpPost("tenants/{id:guid}/suspend")]
    public async Task<ServiceResultEnvelope<bool>> SuspendAsync(
        Guid id, [FromBody] SuspendTenantInput input) =>
        ServiceResultEnvelope<bool>.From(await platform.SuspendAsync(
            new SuspendTenantRequest(id, input.Reason)));

    [HttpPost("tenants/{id:guid}/reactivate")]
    public async Task<ServiceResultEnvelope<bool>> ReactivateAsync(Guid id) =>
        ServiceResultEnvelope<bool>.From(await platform.ReactivateAsync(id));

    /// <summary>A new one-time password for the tenant's Tenant Admin login.</summary>
    [HttpPost("tenants/{id:guid}/reset-admin-password")]
    public async Task<ServiceResultEnvelope<CreatedTenantLogin>> ResetAdminPasswordAsync(Guid id) =>
        ServiceResultEnvelope<CreatedTenantLogin>.From(
            await platform.ResetTenantAdminPasswordAsync(id));

    [HttpGet("overview")]
    public async Task<ServiceResultEnvelope<PlatformOverview>> OverviewAsync() =>
        ServiceResultEnvelope<PlatformOverview>.From(await platform.GetOverviewAsync());

    /// <summary>The body of an approve call. The id comes from the route, never from the body.</summary>
    public sealed record ApproveRegistrationInput(
        bool PaymentConfirmed, string PaymentReference, int PaidMonths);

    public sealed record RejectRegistrationInput(string Reason);

    public sealed record RetryProvisioningInput(int PaidMonths);

    public sealed record RenewSubscriptionInput(int PaidMonths, string PaymentReference);

    public sealed record ChangePlanInput(Guid PlanId, int PaidMonths, string PaymentReference);

    public sealed record SuspendTenantInput(string Reason);
}
