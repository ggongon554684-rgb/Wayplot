using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.SuperAdmin;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Repositories.SuperAdmin;

namespace WayPlot.domain.Services.SuperAdmin;

/// <summary>
/// The Admin Panel rules. Every method except <see cref="RegisterAsync"/> refuses every role but
/// Super Admin. Approval creates the tenant, provisions its database, creates its subscription and
/// its first Tenant Admin login in that order, and marks the registration Approved only after the
/// tenant is Active.
/// </summary>
public sealed class PlatformAdminService(
    IPlatformUnitOfWorkFactory uowFactory,
    ITenantProvisioner provisioner,
    ITenantLoginProvisioner loginProvisioner,
    ICurrentUser user,
    IClock clock,
    string tenantServerName,
    int? expectedLatestSchemaVersion = null) : IPlatformAdminService
{
    public const string SuperAdminOnly = "Only a Super Admin can use the Admin Panel.";
    public const string LatestSchemaRelativeNote =
        "A tenant is behind when its schema version is below the latest schema version.";

    public async Task<ServiceResult<TenantRegistrationSubmitted>> RegisterAsync(
        TenantRegistrationRequest request, CancellationToken ct = default)
    {
        if (request is null)
            return ServiceResult<TenantRegistrationSubmitted>.Fail("Enter the business details.");

        await using var uow = uowFactory.Create();
        var plan = await uow.Plans.GetAsync(request.PlanId);
        var validation = RegistrationRules.Validate(request, plan);
        if (!validation.Ok)
            return ServiceResult<TenantRegistrationSubmitted>.Fail(validation.Message);

        var email = request.Email.Trim().ToLowerInvariant();
        // The refusal wording is the same for a duplicate and for a soft failure, so it never
        // says whether another business already registered with this address.
        if (await uow.Registrations.HasPendingAsync(email))
            return ServiceResult<TenantRegistrationSubmitted>.Fail(RegistrationRules.DuplicateMessage);

        var proof = request.PaymentProofImage is { Length: > 0 } ? request.PaymentProofImage : null;
        var proofContentType = RegistrationRules.DetectPaymentProofContentType(proof);
        var registration = new TenantRegistration
        {
            BusinessName = request.BusinessName.Trim(),
            ContactName = request.ContactName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            PlanId = plan!.Id,
            PaymentReference = request.PaymentReference.Trim(),
            PaymentProofImage = proof,
            PaymentProofContentType = proofContentType,
            PaymentProofFileName = proof is null
                ? null
                : RegistrationRules.NormalizePaymentProofFileName(request.PaymentProofFileName, proofContentType),
            Status = TenantRegistrationStatus.Pending,
            SubmittedAtUtc = clock.UtcNow
        };
        await uow.ExecuteInTransactionAsync(async () =>
        {
            uow.Registrations.Add(registration);
            await uow.SaveAsync();
        });

        return ServiceResult<TenantRegistrationSubmitted>.Success(
            new TenantRegistrationSubmitted(registration.Id,
                "Your request was received. We will contact you after we check the payment."),
            "Your request was received.");
    }

    /// <summary>The registration form's plan list. It exposes no tenant or money data.</summary>
    public async Task<ServiceResult<IReadOnlyList<PlanListItem>>> ListRegistrationPlansAsync()
    {
        await using var uow = uowFactory.Create();
        var plans = await uow.Plans.ListAsync(includeInactive: false);
        return ServiceResult<IReadOnlyList<PlanListItem>>.Success(plans
            .Select(plan => new PlanListItem(plan.Id, plan.Name, plan.Tier, plan.MonthlyPrice, plan.IsActive))
            .ToList());
    }

    public async Task<ServiceResult<IReadOnlyList<TenantRegistrationListItem>>> ListRegistrationsAsync(
        TenantRegistrationStatus? status = null)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<IReadOnlyList<TenantRegistrationListItem>>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var registrations = await uow.Registrations.ListAsync(status);
        var plans = await uow.Plans.ListAsync(includeInactive: true);
        var plansById = plans.ToDictionary(plan => plan.Id);

        var items = registrations
            .OrderBy(registration => registration.Status == TenantRegistrationStatus.Pending ? 0 : 1)
            .ThenByDescending(registration => registration.SubmittedAtUtc)
            .Select(registration =>
            {
                plansById.TryGetValue(registration.PlanId, out var plan);
                return new TenantRegistrationListItem(
                    registration.Id,
                    registration.BusinessName,
                    registration.ContactName,
                    registration.Email,
                    registration.Phone,
                    plan?.Name ?? "Plan removed",
                    plan?.Tier,
                    registration.PaymentReference,
                    registration.Status,
                    registration.SubmittedAtUtc,
                    registration.ProvisioningNote,
                    registration.TenantId)
                {
                    HasPaymentProof = registration.PaymentProofImage is { Length: > 0 }
                };
            })
            .ToList();
        return ServiceResult<IReadOnlyList<TenantRegistrationListItem>>.Success(items);
    }

    public async Task<ServiceResult<TenantRegistrationDetail>> GetRegistrationAsync(Guid registrationId)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<TenantRegistrationDetail>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var registration = await uow.Registrations.GetAsync(registrationId);
        if (registration is null)
            return ServiceResult<TenantRegistrationDetail>.Fail("That registration was not found.");
        var plan = await uow.Plans.GetAsync(registration.PlanId);
        var tenant = registration.TenantId is { } tenantId ? await uow.Tenants.GetAsync(tenantId) : null;
        var detail = new TenantRegistrationDetail(
            registration.Id,
            registration.BusinessName,
            registration.ContactName,
            registration.Email,
            registration.Phone,
            plan?.Name ?? "Plan removed",
            plan?.Tier,
            registration.PaymentReference,
            registration.Status,
            registration.SubmittedAtUtc,
            registration.ReviewedAtUtc,
            registration.RejectionReason,
            registration.ProvisioningNote,
            registration.TenantId,
            tenant?.Name,
            registration.PaymentProofImage,
            registration.PaymentProofFileName,
            registration.PaymentProofContentType);
        return ServiceResult<TenantRegistrationDetail>.Success(detail);
    }

    public async Task<ServiceResult<ApproveRegistrationResult>> ApproveAsync(
        ApproveRegistrationRequest request, CancellationToken ct = default)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<ApproveRegistrationResult>.Fail(permission.Message);
        if (request is null)
            return ServiceResult<ApproveRegistrationResult>.Fail("Enter the approval details.");
        if (!request.PaymentConfirmed)
            return ServiceResult<ApproveRegistrationResult>.Fail(
                "Confirm that the payment was received before approving.");
        var monthsRule = SubscriptionRules.ValidatePaidMonths(request.PaidMonths);
        if (!monthsRule.Ok)
            return ServiceResult<ApproveRegistrationResult>.Fail(monthsRule.Message);
        var referenceRule = SubscriptionRules.ValidatePaymentReference(request.PaymentReference);
        if (!referenceRule.Ok)
            return ServiceResult<ApproveRegistrationResult>.Fail(referenceRule.Message);
        if (string.IsNullOrWhiteSpace(tenantServerName))
            return ServiceResult<ApproveRegistrationResult>.Fail(
                "The tenant database server is not configured.");

        await using var uow = uowFactory.Create();
        var registration = await uow.Registrations.GetAsync(request.RegistrationId);
        if (registration is null)
            return ServiceResult<ApproveRegistrationResult>.Fail("That registration was not found.");
        if (registration.Status != TenantRegistrationStatus.Pending)
            return ServiceResult<ApproveRegistrationResult>.Fail("That registration was already reviewed.");
        if (!string.Equals(
                registration.PaymentReference.Trim(),
                request.PaymentReference.Trim(),
                StringComparison.OrdinalIgnoreCase))
            return ServiceResult<ApproveRegistrationResult>.Fail(
                "The payment reference does not match the one the business gave.");

        var plan = await uow.Plans.GetAsync(registration.PlanId);
        if (plan is null)
            return ServiceResult<ApproveRegistrationResult>.Fail(
                "The plan on this registration no longer exists. Edit the plan or reject the registration.");

        // A retry reuses the database the earlier attempt created, so no second tenant is made.
        Tenant? tenant = registration.TenantId is { } existingTenantId
            ? await uow.Tenants.GetAsync(existingTenantId)
            : null;
        if (tenant is null)
        {
            var databaseName = TenantProvisioningRules.DatabaseName(registration.BusinessName, registration.Id);
            if (!TenantProvisioningRules.IsValidDatabaseName(databaseName))
                return ServiceResult<ApproveRegistrationResult>.Fail(
                    "Could not create a valid SQL database identifier for this business name.");
            if (await uow.Tenants.DatabaseNameExistsAsync(databaseName))
                return ServiceResult<ApproveRegistrationResult>.Fail(
                    "The tenant database name is already in use. Retry the approval.");

            tenant = new Tenant
            {
                Name = registration.BusinessName,
                Status = TenantStatus.Provisioning,
                ServerName = tenantServerName.Trim(),
                DatabaseName = databaseName,
                CreatedAtUtc = clock.UtcNow
            };
            await uow.ExecuteInTransactionAsync(async () =>
            {
                uow.Tenants.Add(tenant);
                registration.TenantId = tenant.Id;
                await uow.SaveAsync();
            });
        }
        else if (tenant.Status == TenantStatus.Active)
        {
            return ServiceResult<ApproveRegistrationResult>.Fail("This tenant is already active.");
        }
        else
        {
            await uow.ExecuteInTransactionAsync(async () =>
            {
                tenant.Status = TenantStatus.Provisioning;
                await uow.SaveAsync();
            });
        }

        var provisioned = await provisioner.ProvisionAsync(tenant.Id, ct);
        if (!provisioned.Ok)
        {
            await MarkProvisioningFailureAsync(tenant.Id, registration.Id, provisioned.Message);
            return ServiceResult<ApproveRegistrationResult>.Fail(
                $"Provisioning failed, so the tenant stays Failed and the registration stays Pending. {provisioned.Message}");
        }

        return await CompleteApprovalAsync(tenant.Id, registration.Id, plan.Id, months: request.PaidMonths,
            paymentReference: request.PaymentReference.Trim(), ct);
    }

    public async Task<ServiceResult<ApproveRegistrationResult>> RetryProvisioningAsync(
        Guid registrationId, int paidMonths, CancellationToken ct = default)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<ApproveRegistrationResult>.Fail(permission.Message);
        var monthsRule = SubscriptionRules.ValidatePaidMonths(paidMonths);
        if (!monthsRule.Ok)
            return ServiceResult<ApproveRegistrationResult>.Fail(monthsRule.Message);

        await using var uow = uowFactory.Create();
        var registration = await uow.Registrations.GetAsync(registrationId);
        if (registration is null)
            return ServiceResult<ApproveRegistrationResult>.Fail("That registration was not found.");
        if (registration.Status != TenantRegistrationStatus.Pending)
            return ServiceResult<ApproveRegistrationResult>.Fail("That registration was already reviewed.");
        if (registration.TenantId is not { } tenantId)
            return ServiceResult<ApproveRegistrationResult>.Fail(
                "This registration has no tenant yet. Approve it instead of retrying.");

        var tenant = await uow.Tenants.GetAsync(tenantId);
        if (tenant is null)
            return ServiceResult<ApproveRegistrationResult>.Fail("The tenant for this registration was not found.");
        if (tenant.Status == TenantStatus.Active)
            return ServiceResult<ApproveRegistrationResult>.Fail("This tenant is already active.");
        var plan = await uow.Plans.GetAsync(registration.PlanId);
        if (plan is null)
            return ServiceResult<ApproveRegistrationResult>.Fail("The plan for this registration was not found.");

        await uow.ExecuteInTransactionAsync(async () =>
        {
            tenant.Status = TenantStatus.Provisioning;
            await uow.SaveAsync();
        });

        var provisioned = await provisioner.ProvisionAsync(tenant.Id, ct);
        if (!provisioned.Ok)
        {
            await MarkProvisioningFailureAsync(tenant.Id, registration.Id, provisioned.Message);
            return ServiceResult<ApproveRegistrationResult>.Fail(
                $"Provisioning failed again. {provisioned.Message}");
        }

        return await CompleteApprovalAsync(tenant.Id, registration.Id, plan.Id, paidMonths,
            registration.PaymentReference.Trim(), ct);
    }

    public async Task<ServiceResult<bool>> RejectAsync(RejectRegistrationRequest request)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        if (request is null)
            return ServiceResult<bool>.Fail("Enter the reason for rejecting this registration.");

        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length == 0)
            return ServiceResult<bool>.Fail("Enter the reason for rejecting this registration.");
        if (reason.Length > 500)
            return ServiceResult<bool>.Fail("The reason can be at most 500 characters.");

        await using var uow = uowFactory.Create();
        var registration = await uow.Registrations.GetAsync(request.RegistrationId);
        if (registration is null)
            return ServiceResult<bool>.Fail("That registration was not found.");
        if (registration.Status != TenantRegistrationStatus.Pending)
            return ServiceResult<bool>.Fail("That registration was already reviewed.");

        await uow.ExecuteInTransactionAsync(async () =>
        {
            registration.Status = TenantRegistrationStatus.Rejected;
            registration.RejectionReason = reason;
            registration.ReviewedByUserId = user.UserId;
            registration.ReviewedAtUtc = clock.UtcNow;
            await uow.SaveAsync();
        });
        return ServiceResult<bool>.Success(true, "The registration was rejected.");
    }

    public async Task<ServiceResult<IReadOnlyList<PlanListItem>>> ListPlansAsync(bool includeInactive)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<IReadOnlyList<PlanListItem>>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var plans = await uow.Plans.ListAsync(includeInactive);
        return ServiceResult<IReadOnlyList<PlanListItem>>.Success(plans
            .OrderBy(plan => plan.Tier)
            .ThenBy(plan => plan.Name)
            .Select(plan => new PlanListItem(plan.Id, plan.Name, plan.Tier, plan.MonthlyPrice, plan.IsActive))
            .ToList());
    }

    public async Task<ServiceResult<PlanListItem>> SavePlanAsync(PlanSaveRequest request)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<PlanListItem>.Fail(permission.Message);
        var validation = PlanRules.Validate(request);
        if (!validation.Ok)
            return ServiceResult<PlanListItem>.Fail(validation.Message);

        await using var uow = uowFactory.Create();
        var name = request.Name.Trim();
        if (await uow.Plans.NameExistsAsync(name, request.Id))
            return ServiceResult<PlanListItem>.Fail($"A plan named {name} already exists.");

        Plan? plan = null;
        if (request.Id is { } id)
        {
            plan = await uow.Plans.GetAsync(id);
            if (plan is null)
                return ServiceResult<PlanListItem>.Fail("That plan was not found.");
        }

        await uow.ExecuteInTransactionAsync(async () =>
        {
            if (plan is null)
            {
                plan = new Plan();
                uow.Plans.Add(plan);
            }

            plan.Name = name;
            plan.Tier = request.Tier;
            plan.MonthlyPrice = request.MonthlyPrice;
            plan.IsActive = request.IsActive;
            await uow.SaveAsync();
        });

        return ServiceResult<PlanListItem>.Success(
            new PlanListItem(plan!.Id, plan.Name, plan.Tier, plan.MonthlyPrice, plan.IsActive),
            "Plan saved.");
    }

    public async Task<ServiceResult<IReadOnlyList<TenantSubscriptionRow>>> ListTenantsAsync()
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<IReadOnlyList<TenantSubscriptionRow>>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var tenants = (await uow.Tenants.ListAsync()).OrderBy(tenant => tenant.Name).ToList();
        var plans = (await uow.Plans.ListAsync(includeInactive: true)).ToDictionary(plan => plan.Id);
        var subscriptions = await uow.Subscriptions.ListAsync();
        var pendingRegPlans = (await uow.Registrations.ListAsync(TenantRegistrationStatus.Pending))
            .Where(reg => reg.TenantId.HasValue)
            .GroupBy(reg => reg.TenantId!.Value)
            .ToDictionary(group => group.Key, group => group.First().PlanId);
        var now = clock.UtcNow;

        var rows = tenants.Select(tenant =>
        {
            var latest = SelectCurrentSubscription(subscriptions.Where(subscription => subscription.TenantId == tenant.Id));
            var planId = latest?.PlanId ?? (pendingRegPlans.TryGetValue(tenant.Id, out var pendingPlanId) ? pendingPlanId : Guid.Empty);
            plans.TryGetValue(planId, out var plan);
            var daysLeft = latest is null
                ? 0
                : Math.Max(0, (int)Math.Ceiling((latest.ExpiresAtUtc - now).TotalDays));
            return new TenantSubscriptionRow(
                tenant.Id,
                tenant.Name,
                planId,
                plan?.Name ?? "Plan removed",
                plan?.Tier ?? Tier.A,
                tenant.Status,
                latest?.Status,
                latest?.ExpiresAtUtc,
                daysLeft,
                plan?.MonthlyPrice ?? 0m,
                latest?.SuspendedReason,
                tenant.SchemaVersion);
        }).ToList();

        return ServiceResult<IReadOnlyList<TenantSubscriptionRow>>.Success(rows);
    }

    public async Task<ServiceResult<bool>> RenewAsync(RenewSubscriptionRequest request)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        if (request is null)
            return ServiceResult<bool>.Fail("Enter the renewal details.");
        var monthsRule = SubscriptionRules.ValidatePaidMonths(request.PaidMonths);
        if (!monthsRule.Ok)
            return ServiceResult<bool>.Fail(monthsRule.Message);
        var referenceRule = SubscriptionRules.ValidatePaymentReference(request.PaymentReference);
        if (!referenceRule.Ok)
            return ServiceResult<bool>.Fail(referenceRule.Message);

        await using var uow = uowFactory.Create();
        var tenant = await uow.Tenants.GetAsync(request.TenantId);
        if (tenant is null)
            return ServiceResult<bool>.Fail("That tenant was not found.");
        if (tenant.Status is TenantStatus.Provisioning or TenantStatus.Failed)
            return ServiceResult<bool>.Fail("This tenant is not active yet.");

        var tenantSubscriptions = await uow.Subscriptions.ListForTenantAsync(tenant.Id);
        var current = SelectCurrentSubscription(tenantSubscriptions);
        if (tenant.Status == TenantStatus.Suspended || current?.Status == SubscriptionStatus.Suspended)
            return ServiceResult<bool>.Fail("Reactivate this tenant before renewing its subscription.");

        var subscription = await uow.Subscriptions.GetActiveAsync(tenant.Id)
            ?? tenantSubscriptions
                .OrderByDescending(candidate => candidate.StartsAtUtc)
                .ThenByDescending(candidate => candidate.Id)
                .FirstOrDefault(candidate => candidate.Status == SubscriptionStatus.Expired);
        if (subscription is null)
            return ServiceResult<bool>.Fail(
                "This tenant has no active subscription. Use Change plan to start one.");

        await uow.ExecuteInTransactionAsync(async () =>
        {
            var start = subscription.ExpiresAtUtc > clock.UtcNow ? subscription.ExpiresAtUtc : clock.UtcNow;
            subscription.ExpiresAtUtc = SubscriptionRules.Expiry(start, request.PaidMonths);
            subscription.PaymentReference = request.PaymentReference.Trim();
            subscription.Status = SubscriptionStatus.Active;
            subscription.SuspendedReason = null;
            await uow.SaveAsync();
        });
        return ServiceResult<bool>.Success(true, "The subscription was renewed.");
    }

    public async Task<ServiceResult<bool>> ChangePlanAsync(ChangePlanRequest request)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        if (request is null)
            return ServiceResult<bool>.Fail("Enter the plan change details.");
        var monthsRule = SubscriptionRules.ValidatePaidMonths(request.PaidMonths);
        if (!monthsRule.Ok)
            return ServiceResult<bool>.Fail(monthsRule.Message);
        var referenceRule = SubscriptionRules.ValidatePaymentReference(request.PaymentReference);
        if (!referenceRule.Ok)
            return ServiceResult<bool>.Fail(referenceRule.Message);

        await using var uow = uowFactory.Create();
        var tenant = await uow.Tenants.GetAsync(request.TenantId);
        if (tenant is null)
            return ServiceResult<bool>.Fail("That tenant was not found.");
        if (tenant.Status is TenantStatus.Provisioning or TenantStatus.Failed)
            return ServiceResult<bool>.Fail("This tenant is not active yet.");
        var plan = await uow.Plans.GetAsync(request.PlanId);
        if (plan is null)
            return ServiceResult<bool>.Fail("Choose an existing plan.");
        if (!plan.IsActive)
            return ServiceResult<bool>.Fail("That plan is inactive, so no new subscription can use it.");

        var current = await uow.Subscriptions.GetActiveAsync(tenant.Id)
            ?? (await uow.Subscriptions.ListForTenantAsync(tenant.Id))
                .OrderByDescending(candidate => candidate.StartsAtUtc)
                .ThenByDescending(candidate => candidate.Id)
                .FirstOrDefault(candidate => candidate.Status != SubscriptionStatus.Replaced);
        if (current is { Status: SubscriptionStatus.Active } && current.PlanId == plan.Id)
            return ServiceResult<bool>.Fail(
                "The tenant is already on that plan. Use Renew to extend the paid period.");

        var start = clock.UtcNow;
        var expiry = SubscriptionRules.Expiry(start, request.PaidMonths);
        var isSuspended = tenant.Status == TenantStatus.Suspended || current?.Status == SubscriptionStatus.Suspended;
        var suspendedReason = isSuspended ? current?.SuspendedReason : null;

        await uow.ExecuteInTransactionAsync(async () =>
        {
            if (current is not null)
            {
                // History is kept: the old row is closed as Replaced, never deleted. Flush the UPDATE
                // first so SQL Server clears UX_Subscriptions_OneActivePerTenant before the INSERT.
                current.Status = SubscriptionStatus.Replaced;
                current.SuspendedReason = null;
                if (current.ExpiresAtUtc > start) current.ExpiresAtUtc = start;
                await uow.SaveAsync();
            }

            uow.Subscriptions.Add(new Subscription
            {
                TenantId = tenant.Id,
                PlanId = plan.Id,
                Status = isSuspended
                    ? SubscriptionStatus.Suspended
                    : SubscriptionStatus.Active,
                StartsAtUtc = start,
                ExpiresAtUtc = expiry,
                PaymentReference = request.PaymentReference.Trim(),
                SuspendedReason = suspendedReason
            });
            await uow.SaveAsync();
        });
        return ServiceResult<bool>.Success(true,
            "The plan changed. The new tier applies at the tenant's next sign-in.");
    }

    public async Task<ServiceResult<bool>> SuspendAsync(SuspendTenantRequest request)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);
        if (request is null)
            return ServiceResult<bool>.Fail("Enter the reason for suspending this tenant.");
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length == 0)
            return ServiceResult<bool>.Fail("Enter the reason for suspending this tenant.");
        if (reason.Length > 500)
            return ServiceResult<bool>.Fail("The reason can be at most 500 characters.");

        await using var uow = uowFactory.Create();
        var tenant = await uow.Tenants.GetAsync(request.TenantId);
        if (tenant is null)
            return ServiceResult<bool>.Fail("That tenant was not found.");
        if (tenant.Status == TenantStatus.Provisioning)
            return ServiceResult<bool>.Fail("A tenant that is still provisioning cannot be suspended.");

        var subscription = await uow.Subscriptions.GetActiveAsync(tenant.Id)
            ?? (await uow.Subscriptions.ListForTenantAsync(tenant.Id))
                .OrderByDescending(candidate => candidate.StartsAtUtc)
                .ThenByDescending(candidate => candidate.Id)
                .FirstOrDefault(candidate => candidate.Status != SubscriptionStatus.Replaced);
        if (subscription is null)
            return ServiceResult<bool>.Fail("This tenant has no subscription to suspend.");
        if (subscription.Status == SubscriptionStatus.Suspended)
            return ServiceResult<bool>.Fail("This tenant is already suspended.");

        await uow.ExecuteInTransactionAsync(async () =>
        {
            subscription.Status = SubscriptionStatus.Suspended;
            subscription.SuspendedReason = reason;
            await uow.SaveAsync();
        });
        return ServiceResult<bool>.Success(true, "The tenant was suspended. Its workspace is now read-only.");
    }

    public async Task<ServiceResult<bool>> ReactivateAsync(Guid tenantId)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var tenant = await uow.Tenants.GetAsync(tenantId);
        if (tenant is null)
            return ServiceResult<bool>.Fail("That tenant was not found.");
        if (tenant.Status == TenantStatus.Provisioning)
            return ServiceResult<bool>.Fail("This tenant is still provisioning. Retry the registration instead.");

        var latest = SelectCurrentSubscription(await uow.Subscriptions.ListForTenantAsync(tenant.Id));
        var isSuspended = latest is { Status: SubscriptionStatus.Suspended } || tenant.Status == TenantStatus.Suspended;
        var isFailed = tenant.Status == TenantStatus.Failed;
        if (!isSuspended && !isFailed)
            return ServiceResult<bool>.Fail("This tenant is already active.");

        await uow.ExecuteInTransactionAsync(async () =>
        {
            if (tenant.Status != TenantStatus.Active)
                tenant.Status = TenantStatus.Active;
            if (latest is { Status: SubscriptionStatus.Suspended })
            {
                latest.Status = SubscriptionStatus.Active;
                latest.SuspendedReason = null;
            }
            await uow.SaveAsync();
        });
        return ServiceResult<bool>.Success(true, latest?.ExpiresAtUtc is { } expiry && expiry < clock.UtcNow
            ? "The tenant was reactivated, but its paid period has ended, so it stays read-only until it is renewed."
            : "The tenant was reactivated.");
    }

    public async Task<ServiceResult<CreatedTenantLogin>> ResetTenantAdminPasswordAsync(
        Guid tenantId, CancellationToken ct = default)
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<CreatedTenantLogin>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var tenant = await uow.Tenants.GetAsync(tenantId);
        if (tenant is null)
            return ServiceResult<CreatedTenantLogin>.Fail("That tenant was not found.");
        if (tenant.Status == TenantStatus.Provisioning)
            return ServiceResult<CreatedTenantLogin>.Fail(
                "This tenant is still provisioning. Retry the registration instead.");

        // Only the Master login changes; no tenant database is opened and no record is touched.
        var reset = await loginProvisioner.ResetTenantAdminPasswordAsync(tenant.Id, tenant.Name, ct);
        if (!reset.Ok || reset.Value is null)
            return ServiceResult<CreatedTenantLogin>.Fail(reset.Message);
        return ServiceResult<CreatedTenantLogin>.Success(reset.Value,
            "The new password is ready. It is shown once; hand it over now.");
    }

    public async Task<ServiceResult<PlatformOverview>> GetOverviewAsync()
    {
        var permission = RequireSuperAdmin();
        if (!permission.Ok)
            return ServiceResult<PlatformOverview>.Fail(permission.Message);

        await using var uow = uowFactory.Create();
        var tenants = await uow.Tenants.ListAsync();
        var plans = (await uow.Plans.ListAsync(includeInactive: true)).ToDictionary(plan => plan.Id);
        var subscriptions = await uow.Subscriptions.ListAsync();
        var registrations = await uow.Registrations.ListAsync(TenantRegistrationStatus.Pending);
        var now = clock.UtcNow;

        var currentByTenant = tenants.ToDictionary(
            tenant => tenant.Id,
            tenant => SelectCurrentSubscription(subscriptions.Where(subscription => subscription.TenantId == tenant.Id)));
        var pendingRegPlanByTenant = registrations
            .Where(reg => reg.TenantId.HasValue)
            .GroupBy(reg => reg.TenantId!.Value)
            .ToDictionary(group => group.Key, group => group.First().PlanId);

        TenantStatus EffectiveStatus(Tenant tenant) =>
            tenant.Status == TenantStatus.Active && currentByTenant[tenant.Id]?.Status == SubscriptionStatus.Suspended
                ? TenantStatus.Suspended
                : tenant.Status;

        Guid? CurrentPlanId(Tenant tenant) =>
            currentByTenant[tenant.Id]?.PlanId
            ?? (pendingRegPlanByTenant.TryGetValue(tenant.Id, out var pendingPlanId) ? pendingPlanId : null);

        var byStatus = Enum.GetValues<TenantStatus>()
            .Select(status => new PlatformCount(status.ToString(), tenants.Count(tenant => EffectiveStatus(tenant) == status)))
            .ToList();
        var byTier = Enum.GetValues<Tier>()
            .Select(tier => new PlatformCount(
                $"Tier {tier}",
                tenants.Count(tenant => CurrentPlanId(tenant) is { } planId
                    && plans.TryGetValue(planId, out var plan) && plan.Tier == tier)))
            .ToList();

        var latestSchema = expectedLatestSchemaVersion is > 0
            ? expectedLatestSchemaVersion.Value
            : tenants.Count == 0 ? 0 : tenants.Max(tenant => tenant.SchemaVersion);
        var overview = new PlatformOverview(
            TotalTenants: tenants.Count,
            TenantsByStatus: byStatus,
            TenantsByTier: byTier,
            PendingRegistrations: registrations.Count,
            ActiveSubscriptions: subscriptions.Count(subscription =>
                subscription.Status == SubscriptionStatus.Active && subscription.ExpiresAtUtc >= now),
            MonthlyRecurringRevenue: PlatformOverviewRules.MonthlyRecurringRevenue(subscriptions, plans, now),
            ExpiringWithin30Days: PlatformOverviewRules.ExpiringSoon(subscriptions, now),
            FailedProvisioning: tenants.Count(tenant => tenant.Status == TenantStatus.Failed),
            NotOnLatestSchemaVersion: tenants.Count(tenant => tenant.SchemaVersion < latestSchema))
        {
            LatestSchemaVersion = latestSchema
        };

        return ServiceResult<PlatformOverview>.Success(overview);
    }

    /// <summary>
    /// The last Master write of an approval. It runs in one transaction, so a failure leaves no
    /// subscription, no login and no Approved registration behind.
    /// </summary>
    private async Task<ServiceResult<ApproveRegistrationResult>> CompleteApprovalAsync(
        Guid tenantId, Guid registrationId, Guid planId, int months, string paymentReference,
        CancellationToken ct)
    {
        var now = clock.UtcNow;
        var expiry = SubscriptionRules.Expiry(now, months);
        var outcome = ServiceResult<ApproveRegistrationResult>.Fail(
            "The tenant could not be completed. Retry the provisioning.");

        try
        {
            await using var uow = uowFactory.Create();
            var tenant = await uow.Tenants.GetAsync(tenantId);
            var registration = await uow.Registrations.GetAsync(registrationId);
            if (tenant is null || registration is null)
                return ServiceResult<ApproveRegistrationResult>.Fail(
                    "The tenant or its registration disappeared during approval.");

            await uow.ExecuteInTransactionAsync(async () =>
            {
                uow.Subscriptions.Add(new Subscription
                {
                    TenantId = tenant.Id,
                    PlanId = planId,
                    Status = SubscriptionStatus.Active,
                    StartsAtUtc = now,
                    ExpiresAtUtc = expiry,
                    PaymentReference = paymentReference
                });

                var login = await loginProvisioner.CreateTenantAdminAsync(tenant.Id, tenant.Name, ct);
                if (!login.Ok)
                    throw new PlatformApprovalException(login.Message);

                tenant.Status = TenantStatus.Active;
                registration.Status = TenantRegistrationStatus.Approved;
                registration.ReviewedByUserId = user.UserId;
                registration.ReviewedAtUtc = now;
                registration.ProvisioningNote = null;
                await uow.SaveAsync();

                outcome = ServiceResult<ApproveRegistrationResult>.Success(
                    new ApproveRegistrationResult(
                        registration.Id,
                        tenant.Id,
                        tenant.Name,
                        login.Value!.Username,
                        login.Value.TemporaryPassword,
                        expiry),
                    "The tenant is active. Hand the login details over once; the password is not shown again.");
            });
        }
        catch (PlatformApprovalException ex)
        {
            await MarkProvisioningFailureAsync(tenantId, registrationId, ex.Message);
            return ServiceResult<ApproveRegistrationResult>.Fail(
                $"The login could not be created, so nothing was kept. {ex.Message}");
        }
        catch (Exception ex)
        {
            await MarkProvisioningFailureAsync(tenantId, registrationId, ex.Message);
            return ServiceResult<ApproveRegistrationResult>.Fail(
                "Approval failed, so nothing was kept. Retry the provisioning.");
        }

        return outcome;
    }

    /// <summary>Sets the tenant Failed and returns the registration to Pending with a note.</summary>
    private async Task MarkProvisioningFailureAsync(Guid tenantId, Guid registrationId, string note)
    {
        await using var uow = uowFactory.Create();
        var tenant = await uow.Tenants.GetAsync(tenantId);
        var registration = await uow.Registrations.GetAsync(registrationId);
        await uow.ExecuteInTransactionAsync(async () =>
        {
            if (tenant is not null) tenant.Status = TenantStatus.Failed;
            if (registration is not null)
            {
                registration.Status = TenantRegistrationStatus.Pending;
                registration.ProvisioningNote = note.Length > 500 ? note[..500] : note;
            }
            await uow.SaveAsync();
        });
    }

    private static Subscription? SelectCurrentSubscription(IEnumerable<Subscription> subscriptions) =>
        subscriptions
            .OrderBy(subscription => subscription.Status == SubscriptionStatus.Replaced ? 1 : 0)
            .ThenByDescending(subscription => subscription.StartsAtUtc)
            .ThenByDescending(subscription => subscription.Id)
            .FirstOrDefault();

    private RuleResult RequireSuperAdmin() =>
        user.Role == Roles.SuperAdmin
            ? RuleResult.Success()
            : RuleResult.Fail(SuperAdminOnly);
}

/// <summary>Rolls the approval transaction back when the login cannot be created.</summary>
public sealed class PlatformApprovalException(string message) : Exception(message);
