using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.api.Controllers.Public;
using WayPlot.api.Controllers.SuperAdmin;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff;
using WayPlot.domain.Services.SuperAdmin;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Tenancy;
using WayPlot.UI;
using Xunit;
using WayPlot.Api.Auth;
using WayPlot.Api.Platform;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff;
using WayPlot.domain.Contracts.SuperAdmin;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.SuperAdmin;
using WayPlot.Tests.UI;
using WayPlot.Views.Auth;
using WayPlot.Views.Public.Registration;

namespace WayPlot.Tests.Platform;

/// <summary>
/// Run SA1 tests: fake Master repositories and fake provisioner covering registration validation,
/// duplicate refusal, approval and retry, rejection, plan rules, subscription transitions, one active
/// subscription enforcement, read-only policy, platform overview, role authorization, EF Master model
/// invariants, desktop API clients, and RegisterBusinessDialog.
/// </summary>
public sealed class PlatformAdminTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);

    // ---- 1. Registration validation & duplicate refusal ----------------------------------------

    [Fact]
    public async Task Register_validates_fields_active_plan_and_refuses_duplicate_pending_generically()
    {
        var harness = new PlatformHarness(role: string.Empty);
        var activePlan = harness.SeedPlan("Starter A", Tier.A, 1500m, isActive: true);
        var inactivePlan = harness.SeedPlan("Legacy A", Tier.A, 900m, isActive: false);

        var blankName = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest(" ", "Maria", "maria@example.com", "09171234567", activePlan.Id, "REF-1"));
        Assert.False(blankName.Ok);

        var badEmail = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Mabuhay Land", "Maria", "not an@email.com", "09171234567", activePlan.Id, "REF-1"));
        Assert.False(badEmail.Ok);

        var badPhone = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Mabuhay Land", "Maria", "maria@example.com", "123", activePlan.Id, "REF-1"));
        Assert.False(badPhone.Ok);

        var blankRef = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Mabuhay Land", "Maria", "maria@example.com", "09171234567", activePlan.Id, " "));
        Assert.False(blankRef.Ok);

        var inactive = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Mabuhay Land", "Maria", "maria@example.com", "09171234567", inactivePlan.Id, "REF-1"));
        Assert.False(inactive.Ok);

        // Public plan listing exposes only active plans.
        var publicPlans = await harness.Service.ListRegistrationPlansAsync();
        Assert.True(publicPlans.Ok);
        Assert.Single(publicPlans.Value!, item => item.Id == activePlan.Id);

        // Happy path.
        var submitted = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Mabuhay Land", "Maria Reyes", " Maria@Example.com ", "+63 917-123-4567", activePlan.Id, "GCASH-1001"));
        Assert.True(submitted.Ok);
        Assert.NotEqual(Guid.Empty, submitted.Value!.RegistrationId);
        var stored = Assert.Single(harness.Store.Registrations);
        Assert.Equal("maria@example.com", stored.Email);
        Assert.Equal(TenantRegistrationStatus.Pending, stored.Status);

        // Duplicate pending for same email (different casing) gets the generic refusal message.
        var duplicate = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Other Land", "Juan", "MARIA@example.com", "09179998888", activePlan.Id, "GCASH-1002"));
        Assert.False(duplicate.Ok);
        Assert.Equal(RegistrationRules.DuplicateMessage, duplicate.Message);
        Assert.Single(harness.Store.Registrations);

        // Once rejected, the same email may submit again.
        harness.SetRole(Roles.SuperAdmin);
        var rejected = await harness.Service.RejectAsync(new RejectRegistrationRequest(stored.Id, "Unclear reference"));
        Assert.True(rejected.Ok);

        harness.SetRole(string.Empty);
        var resubmitted = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("Mabuhay Land", "Maria Reyes", "maria@example.com", "09171234567", activePlan.Id, "GCASH-1003"));
        Assert.True(resubmitted.Ok);
        Assert.Equal(2, harness.Store.Registrations.Count);
    }

    // ---- 2. Approve happy path -----------------------------------------------------------------

    [Fact]
    public async Task Approve_runs_ordered_steps_and_marks_approved_only_after_tenant_is_active()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Tier B", Tier.B, 3000m, isActive: true);
        var reg = harness.SeedRegistration("Green Valley Estates!", "ana@green.test", plan.Id, "PAY-2026-01");

        // Guard rails: confirmation required, months in {1,3,6,12}, reference must match.
        var unconfirmed = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, false, "PAY-2026-01", 3));
        Assert.False(unconfirmed.Ok);

        var badMonths = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, true, "PAY-2026-01", 2));
        Assert.False(badMonths.Ok);

        var mismatchRef = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, true, "WRONG-REF", 3));
        Assert.False(mismatchRef.Ok);

        TenantStatus? statusAtProvision = null;
        TenantRegistrationStatus? regStatusAtProvision = null;
        harness.Provisioner.OnProvision = tenant =>
        {
            statusAtProvision = tenant.Status;
            regStatusAtProvision = harness.Store.Registrations.Single(r => r.Id == reg.Id).Status;
            tenant.SchemaVersion = 16;
            return ServiceResult<bool>.Success(true);
        };

        var approved = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, true, "pay-2026-01", 6));
        Assert.True(approved.Ok, approved.Message);
        Assert.NotNull(approved.Value);

        // During provisioning, tenant was Provisioning and registration was still Pending.
        Assert.Equal(TenantStatus.Provisioning, statusAtProvision);
        Assert.Equal(TenantRegistrationStatus.Pending, regStatusAtProvision);

        // After approval, tenant is Active with safe SQL identifier DatabaseName; expiry lives on Subscription (M-01).
        var tenant = Assert.Single(harness.Store.Tenants);
        Assert.Equal(TenantStatus.Active, tenant.Status);
        Assert.Equal("TestSqlServer", tenant.ServerName);
        Assert.True(TenantProvisioningRules.IsValidDatabaseName(tenant.DatabaseName));
        Assert.StartsWith("WayPlot_green_valley_estates_", tenant.DatabaseName);

        // Subscription created Active with matching period & reference.
        var subscription = Assert.Single(harness.Store.Subscriptions);
        Assert.Equal(tenant.Id, subscription.TenantId);
        Assert.Equal(plan.Id, subscription.PlanId);
        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.Equal(Now, subscription.StartsAtUtc);
        Assert.Equal(Now.AddMonths(6), subscription.ExpiresAtUtc);
        Assert.Equal("pay-2026-01", subscription.PaymentReference);

        // Registration became Approved only after tenant Active; temporary password returned once, never stored.
        var updatedReg = harness.Store.Registrations.Single(r => r.Id == reg.Id);
        Assert.Equal(TenantRegistrationStatus.Approved, updatedReg.Status);
        Assert.Equal(tenant.Id, updatedReg.TenantId);
        Assert.Equal(harness.User.UserId, updatedReg.ReviewedByUserId);
        Assert.Equal(Now, updatedReg.ReviewedAtUtc);
        Assert.Null(updatedReg.ProvisioningNote);
        Assert.False(string.IsNullOrWhiteSpace(approved.Value!.LoginUsername));
        Assert.False(string.IsNullOrWhiteSpace(approved.Value.TemporaryPassword));
        Assert.DoesNotContain(approved.Value.TemporaryPassword, updatedReg.ProvisioningNote ?? string.Empty);

        // Cannot approve a second time.
        var second = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, true, "PAY-2026-01", 6));
        Assert.False(second.Ok);
    }

    // ---- 3. Provisioning failure & retry + transaction rollback on login failure ---------------

    [Fact]
    public async Task Provisioning_failure_sets_tenant_failed_keeps_registration_pending_and_retry_reuses_database()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var reg = harness.SeedRegistration("Sunrise Realty", "owner@sunrise.test", plan.Id, "REF-55");

        harness.Provisioner.OnProvision = _ => ServiceResult<bool>.Fail("SQL timeout during migration.");

        var first = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, true, "REF-55", 3));
        Assert.False(first.Ok);

        var failedTenant = Assert.Single(harness.Store.Tenants);
        var failedDatabaseName = failedTenant.DatabaseName;
        Assert.Equal(TenantStatus.Failed, failedTenant.Status);
        Assert.Empty(harness.Store.Subscriptions);
        Assert.Equal(0, harness.LoginProvisioner.CallCount);

        var pendingReg = harness.Store.Registrations.Single(r => r.Id == reg.Id);
        Assert.Equal(TenantRegistrationStatus.Pending, pendingReg.Status);
        Assert.Equal(failedTenant.Id, pendingReg.TenantId);
        Assert.Contains("SQL timeout", pendingReg.ProvisioningNote);

        // Retry succeeds and reuses the exact same Tenant and DatabaseName.
        harness.Provisioner.OnProvision = tenant =>
        {
            tenant.SchemaVersion = 16;
            return ServiceResult<bool>.Success(true);
        };

        var retried = await harness.Service.RetryProvisioningAsync(reg.Id, 3);
        Assert.True(retried.Ok, retried.Message);
        var sameTenant = Assert.Single(harness.Store.Tenants);
        Assert.Equal(failedTenant.Id, sameTenant.Id);
        Assert.Equal(failedDatabaseName, sameTenant.DatabaseName);
        Assert.Equal(TenantStatus.Active, sameTenant.Status);
        Assert.Single(harness.Store.Subscriptions);
        Assert.Equal(TenantRegistrationStatus.Approved, harness.Store.Registrations.Single(r => r.Id == reg.Id).Status);
        Assert.Null(harness.Store.Registrations.Single(r => r.Id == reg.Id).ProvisioningNote);
    }

    [Fact]
    public async Task Login_creation_failure_rolls_back_subscription_and_keeps_registration_pending_for_retry()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var reg = harness.SeedRegistration("Rollback Realty", "rb@test.com", plan.Id, "REF-RB");

        harness.LoginProvisioner.NextResult = ServiceResult<CreatedTenantLogin>.Fail("Identity store unavailable.");

        var failed = await harness.Service.ApproveAsync(
            new ApproveRegistrationRequest(reg.Id, true, "REF-RB", 1));
        Assert.False(failed.Ok);

        // Transaction rolled back: no subscription kept, tenant is Failed, registration stays Pending.
        Assert.Empty(harness.Store.Subscriptions);
        var tenant = Assert.Single(harness.Store.Tenants);
        Assert.Equal(TenantStatus.Failed, tenant.Status);
        var pending = harness.Store.Registrations.Single(r => r.Id == reg.Id);
        Assert.Equal(TenantRegistrationStatus.Pending, pending.Status);
        Assert.Contains("Identity store unavailable", pending.ProvisioningNote);

        // Retry after Identity recovers completes cleanly on the same tenant.
        harness.LoginProvisioner.NextResult = null;
        var retried = await harness.Service.RetryProvisioningAsync(reg.Id, 1);
        Assert.True(retried.Ok, retried.Message);
        Assert.Single(harness.Store.Tenants);
        Assert.Single(harness.Store.Subscriptions);
        Assert.Equal(TenantStatus.Active, harness.Store.Tenants.Single().Status);
        Assert.Equal(TenantRegistrationStatus.Approved, harness.Store.Registrations.Single().Status);
    }

    // ---- 4. Reject needs a reason --------------------------------------------------------------

    [Fact]
    public async Task Reject_requires_reason_under_500_chars_and_creates_nothing()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var reg = harness.SeedRegistration("Declined Co", "no@declined.test", plan.Id, "REF-NO");

        Assert.False((await harness.Service.RejectAsync(new RejectRegistrationRequest(reg.Id, " "))).Ok);
        Assert.False((await harness.Service.RejectAsync(new RejectRegistrationRequest(reg.Id, new string('x', 501)))).Ok);

        var rejected = await harness.Service.RejectAsync(new RejectRegistrationRequest(reg.Id, "Payment could not be verified."));
        Assert.True(rejected.Ok);

        var updated = harness.Store.Registrations.Single(r => r.Id == reg.Id);
        Assert.Equal(TenantRegistrationStatus.Rejected, updated.Status);
        Assert.Equal("Payment could not be verified.", updated.RejectionReason);
        Assert.Equal(harness.User.UserId, updated.ReviewedByUserId);
        Assert.Equal(Now, updated.ReviewedAtUtc);
        Assert.Empty(harness.Store.Tenants);
        Assert.Empty(harness.Store.Subscriptions);
    }

    // ---- 5. Plan rules -------------------------------------------------------------------------

    [Fact]
    public async Task Plans_enforce_validation_unique_names_and_safe_deactivation()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);

        Assert.False((await harness.Service.SavePlanAsync(new PlanSaveRequest(null, "", Tier.A, 1000m, true))).Ok);
        Assert.False((await harness.Service.SavePlanAsync(new PlanSaveRequest(null, new string('A', 51), Tier.A, 1000m, true))).Ok);
        Assert.False((await harness.Service.SavePlanAsync(new PlanSaveRequest(null, "Neg", Tier.A, -1m, true))).Ok);
        Assert.False((await harness.Service.SavePlanAsync(new PlanSaveRequest(null, "BadTier", (Tier)99, 1000m, true))).Ok);

        var created = await harness.Service.SavePlanAsync(new PlanSaveRequest(null, "Starter", Tier.A, 0m, true));
        Assert.True(created.Ok);
        Assert.Equal(0m, created.Value!.MonthlyPrice);

        var duplicateName = await harness.Service.SavePlanAsync(new PlanSaveRequest(null, "starter", Tier.B, 3000m, true));
        Assert.False(duplicateName.Ok);

        // Attach an existing tenant to Starter, then deactivate Starter.
        var tenant = harness.SeedActiveTenant("Existing Tenant", created.Value.Id, Now.AddDays(60));
        var deactivated = await harness.Service.SavePlanAsync(
            new PlanSaveRequest(created.Value.Id, "Starter", Tier.A, 1500m, false));
        Assert.True(deactivated.Ok);
        Assert.False(deactivated.Value!.IsActive);

        // Existing tenant keeps its subscription plan and remains Active.
        Assert.Equal(created.Value.Id, harness.LatestSubscription(tenant.Id)!.PlanId);
        Assert.Equal(TenantStatus.Active, harness.Store.Tenants.Single(t => t.Id == tenant.Id).Status);

        // Deactivated plan cannot be chosen by new registrations or plan changes.
        var regOnInactive = await harness.Service.RegisterAsync(
            new TenantRegistrationRequest("New Biz", "Bob", "bob@new.test", "09170001111", created.Value.Id, "REF-1"));
        Assert.False(regOnInactive.Ok);
    }

    // ---- 6 & 7. Subscription transitions & one-active-subscription invariant -------------------

    [Fact]
    public async Task Subscription_transitions_keep_history_and_enforce_one_active_subscription()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var tierA = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var tierB = harness.SeedPlan("Tier B", Tier.B, 3000m, isActive: true);
        var tierC = harness.SeedPlan("Tier C", Tier.C, 5000m, isActive: true);
        var tenant = harness.SeedActiveTenant("Horizon Realty", tierA.Id, Now.AddDays(20));

        // Renew extends from current unexpired expiry on Subscription (single source of truth).
        var renewed = await harness.Service.RenewAsync(new RenewSubscriptionRequest(tenant.Id, 3, "RENEW-1"));
        Assert.True(renewed.Ok, renewed.Message);
        Assert.Equal(Now.AddDays(20).AddMonths(3), harness.LatestSubscription(tenant.Id)!.ExpiresAtUtc);
        Assert.Equal(1, harness.Store.Subscriptions.Count(s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Active));

        // Upgrade Tier A -> Tier B: closes old as Replaced (never deleted), opens new Active subscription on Tier B.
        var upgraded = await harness.Service.ChangePlanAsync(new ChangePlanRequest(tenant.Id, tierB.Id, 6, "UPG-1"));
        Assert.True(upgraded.Ok, upgraded.Message);
        Assert.Equal(tierB.Id, harness.LatestSubscription(tenant.Id)!.PlanId);
        Assert.Equal(Now.AddMonths(6), harness.LatestSubscription(tenant.Id)!.ExpiresAtUtc);
        Assert.Equal(2, harness.Store.Subscriptions.Count(s => s.TenantId == tenant.Id));
        Assert.Single(harness.Store.Subscriptions, s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Replaced);
        Assert.Single(harness.Store.Subscriptions, s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Active);

        // Changing to the same active plan is refused (use Renew instead).
        var samePlan = await harness.Service.ChangePlanAsync(new ChangePlanRequest(tenant.Id, tierB.Id, 1, "SAME"));
        Assert.False(samePlan.Ok);

        // Downgrade Tier B -> Tier A (then upgrade to C): still keeps every row, at most one Active.
        var downgraded = await harness.Service.ChangePlanAsync(new ChangePlanRequest(tenant.Id, tierA.Id, 1, "DOWN-1"));
        Assert.True(downgraded.Ok, downgraded.Message);
        Assert.Equal(tierA.Id, harness.LatestSubscription(tenant.Id)!.PlanId);
        Assert.Equal(3, harness.Store.Subscriptions.Count(s => s.TenantId == tenant.Id));
        Assert.Equal(2, harness.Store.Subscriptions.Count(s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Replaced));
        Assert.Single(harness.Store.Subscriptions, s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Active);

        // Suspend requires a reason and marks the subscription Suspended (Tenant.Status stays Active — single source of truth).
        Assert.False((await harness.Service.SuspendAsync(new SuspendTenantRequest(tenant.Id, ""))).Ok);
        var suspended = await harness.Service.SuspendAsync(new SuspendTenantRequest(tenant.Id, "Unpaid invoice"));
        Assert.True(suspended.Ok, suspended.Message);
        Assert.Equal(TenantStatus.Active, tenant.Status);
        var latestAfterSuspend = harness.LatestSubscription(tenant.Id)!;
        Assert.Equal(SubscriptionStatus.Suspended, latestAfterSuspend.Status);
        Assert.Equal("Unpaid invoice", latestAfterSuspend.SuspendedReason);

        // Renewing while suspended is refused.
        Assert.False((await harness.Service.RenewAsync(new RenewSubscriptionRequest(tenant.Id, 1, "RENEW-SUSP"))).Ok);

        // Reactivate restores BOTH tenant and subscription to Active and clears SuspendedReason.
        var reactivated = await harness.Service.ReactivateAsync(tenant.Id);
        Assert.True(reactivated.Ok, reactivated.Message);
        Assert.Equal(TenantStatus.Active, tenant.Status);
        var latestAfterReactivate = harness.LatestSubscription(tenant.Id)!;
        Assert.Equal(SubscriptionStatus.Active, latestAfterReactivate.Status);
        Assert.Null(latestAfterReactivate.SuspendedReason);

        // Upgrade to Tier C after reactivation still maintains at most one Active subscription.
        var toC = await harness.Service.ChangePlanAsync(new ChangePlanRequest(tenant.Id, tierC.Id, 12, "UPG-C"));
        Assert.True(toC.Ok, toC.Message);
        Assert.Equal(4, harness.Store.Subscriptions.Count(s => s.TenantId == tenant.Id));
        Assert.Single(harness.Store.Subscriptions, s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Active);
    }

    [Fact]
    public void One_active_subscription_constraint_is_enforced_in_master_model_and_fake_store()
    {
        // 1. Real EF MasterDbContext model declares UX_Subscriptions_OneActivePerTenant + TEXT enums.
        var options = new DbContextOptionsBuilder<MasterDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master_ModelTest;Trusted_Connection=True")
            .Options;
        using var db = new MasterDbContext(options);

        var subEntity = db.Model.FindEntityType(typeof(Subscription))!;
        var uniqueIndex = subEntity.GetIndexes()
            .Single(index => index.GetDatabaseName() == "UX_Subscriptions_OneActivePerTenant");
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal("[Status] = N'Active'", uniqueIndex.GetFilter());
        Assert.Contains(subEntity.GetIndexes(), index => index.GetDatabaseName() == "IX_Subscriptions_TenantId");

        var planEntity = db.Model.FindEntityType(typeof(Plan))!;
        Assert.Contains(planEntity.GetIndexes(), index => index.IsUnique && index.Properties.Any(p => p.Name == nameof(Plan.Name)));

        var regEntity = db.Model.FindEntityType(typeof(TenantRegistration))!;
        Assert.Equal("TenantRegistrations", regEntity.GetTableName());
        Assert.Equal("nvarchar(30)", regEntity.FindProperty(nameof(TenantRegistration.Status))!.GetColumnType());
        Assert.Equal("nvarchar(30)", subEntity.FindProperty(nameof(Subscription.Status))!.GetColumnType());
        Assert.Equal("nvarchar(500)", subEntity.FindProperty(nameof(Subscription.SuspendedReason))!.GetColumnType());

        // 2. Tenant migration pin matches latest tenant migration.
        var expectedPin = (string)typeof(TenantMigrator)
            .GetField("ExpectedLastMigration", BindingFlags.Static | BindingFlags.NonPublic)!
            .GetValue(null)!;
        Assert.Equal("20261211150109_AddBranchCommissionSplits", expectedPin);
        Assert.True(TenantMigrator.LatestSchemaVersion > 0);
    }

    // ---- 8. Expiry and suspension lead to read-only --------------------------------------------

    [Fact]
    public async Task Suspension_and_expiry_make_tenant_read_only_and_reactivate_or_renew_restores_access()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var tenant = harness.SeedActiveTenant("Coastal Lots", plan.Id, Now.AddDays(10));

        bool ComputeReadOnly()
        {
            var latest = harness.LatestSubscription(tenant.Id);
            return TenantReadOnlyPolicy.IsReadOnly(
                tenant.Status, latest?.Status, latest?.ExpiresAtUtc, harness.Clock.UtcNow);
        }

        Assert.False(ComputeReadOnly());

        // Suspended -> read-only.
        Assert.True((await harness.Service.SuspendAsync(new SuspendTenantRequest(tenant.Id, "Policy hold"))).Ok);
        Assert.True(ComputeReadOnly());

        // Reactivated while still unexpired -> writable again.
        Assert.True((await harness.Service.ReactivateAsync(tenant.Id)).Ok);
        Assert.False(ComputeReadOnly());

        // Advance clock past expiry -> read-only.
        harness.Clock.UtcNow = Now.AddDays(11);
        Assert.True(ComputeReadOnly());

        // Renew extends from current time -> writable again.
        Assert.True((await harness.Service.RenewAsync(new RenewSubscriptionRequest(tenant.Id, 1, "RENEW-EXP"))).Ok);
        Assert.False(ComputeReadOnly());
    }

    // ---- 9. Platform overview numbers ----------------------------------------------------------

    [Fact]
    public async Task Overview_aggregates_master_figures_only_with_30_day_expiring_window_and_schema_check()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin, expectedLatestSchemaVersion: 16);
        var planA = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var planB = harness.SeedPlan("Tier B", Tier.B, 3000m, isActive: true);
        var planC = harness.SeedPlan("Tier C", Tier.C, 5000m, isActive: true);

        // Active, expiring in 15 days (within 30-day window), latest schema 16.
        harness.SeedActiveTenant("Alpha", planA.Id, Now.AddDays(15), schemaVersion: 16);
        // Active, expiring in 60 days (outside 30-day window), behind schema (15).
        harness.SeedActiveTenant("Beta", planB.Id, Now.AddDays(60), schemaVersion: 15);
        // Active tenant whose subscription expired yesterday -> not counted in active subs or MRR.
        harness.SeedActiveTenant("Gamma Expired", planC.Id, Now.AddDays(-1), schemaVersion: 16);
        // Suspended tenant (would expire in 10 days if active) -> excluded from active subs, MRR, and expiring soon.
        var suspended = harness.SeedActiveTenant("Delta Suspended", planB.Id, Now.AddDays(10), schemaVersion: 14);
        Assert.True((await harness.Service.SuspendAsync(new SuspendTenantRequest(suspended.Id, "Hold"))).Ok);
        // Failed provisioning tenant linked to a pending registration (carries its requested Tier A plan).
        var failedTenant = new Tenant
        {
            Name = "Epsilon Failed",
            Status = TenantStatus.Failed,
            ServerName = "TestSqlServer",
            DatabaseName = "WayPlot_epsilon_00000001",
            SchemaVersion = 0
        };
        harness.Store.Tenants.Add(failedTenant);

        var pending1 = harness.SeedRegistration("Pending 1", "p1@test.com", planA.Id, "REF-1");
        pending1.TenantId = failedTenant.Id;
        harness.SeedRegistration("Pending 2", "p2@test.com", planB.Id, "REF-2");
        var rejected = harness.SeedRegistration("Rejected 1", "r1@test.com", planA.Id, "REF-3");
        rejected.Status = TenantRegistrationStatus.Rejected;

        var result = await harness.Service.GetOverviewAsync();
        Assert.True(result.Ok, result.Message);
        var overview = result.Value!;

        Assert.Equal(30, PlatformOverviewRules.ExpiringWindowDays);
        Assert.Equal(5, overview.TotalTenants);
        Assert.Equal(2, overview.PendingRegistrations);
        Assert.Equal(2, overview.ActiveSubscriptions); // Alpha + Beta
        Assert.Equal(4500m, overview.MonthlyRecurringRevenue); // 1500 + 3000
        Assert.Equal(1, overview.ExpiringWithin30Days); // Alpha only
        Assert.Equal(1, overview.FailedProvisioning); // Epsilon
        Assert.Equal(3, overview.NotOnLatestSchemaVersion); // Beta (15), Delta (14), Epsilon (0)

        Assert.Equal(3, overview.TenantsByStatus.Single(c => c.Label == "Active").Count);
        Assert.Equal(1, overview.TenantsByStatus.Single(c => c.Label == "Suspended").Count);
        Assert.Equal(1, overview.TenantsByStatus.Single(c => c.Label == "Failed").Count);
        Assert.Equal(0, overview.TenantsByStatus.Single(c => c.Label == "Provisioning").Count);

        Assert.Equal(2, overview.TenantsByTier.Single(c => c.Label == "Tier A").Count);
        Assert.Equal(2, overview.TenantsByTier.Single(c => c.Label == "Tier B").Count);
        Assert.Equal(1, overview.TenantsByTier.Single(c => c.Label == "Tier C").Count);
    }

    // ---- 10. Authorization: Super Admin only, every tenant role refused ------------------------

    [Theory]
    [InlineData(Roles.TenantAdmin)]
    [InlineData(Roles.BranchManager)]
    [InlineData(Roles.Agent)]
    [InlineData("")]
    public async Task Every_admin_panel_service_method_refuses_non_super_admin_roles(string role)
    {
        var harness = new PlatformHarness(role);
        var plan = harness.SeedPlan("Tier A", Tier.A, 1500m, isActive: true);
        var tenant = harness.SeedActiveTenant("Tenant A", plan.Id, Now.AddDays(30));
        var reg = harness.SeedRegistration("Pending", "p@test.com", plan.Id, "REF-1");

        Assert.False((await harness.Service.ListRegistrationsAsync()).Ok);
        Assert.False((await harness.Service.ApproveAsync(new ApproveRegistrationRequest(reg.Id, true, "REF-1", 1))).Ok);
        Assert.False((await harness.Service.RejectAsync(new RejectRegistrationRequest(reg.Id, "No"))).Ok);
        Assert.False((await harness.Service.RetryProvisioningAsync(reg.Id, 1)).Ok);
        Assert.False((await harness.Service.ListPlansAsync(true)).Ok);
        Assert.False((await harness.Service.SavePlanAsync(new PlanSaveRequest(null, "New", Tier.A, 1000m, true))).Ok);
        Assert.False((await harness.Service.ListTenantsAsync()).Ok);
        Assert.False((await harness.Service.RenewAsync(new RenewSubscriptionRequest(tenant.Id, 1, "R"))).Ok);
        Assert.False((await harness.Service.ChangePlanAsync(new ChangePlanRequest(tenant.Id, plan.Id, 1, "C"))).Ok);
        Assert.False((await harness.Service.SuspendAsync(new SuspendTenantRequest(tenant.Id, "Hold"))).Ok);
        Assert.False((await harness.Service.ReactivateAsync(tenant.Id)).Ok);
        Assert.False((await harness.Service.GetOverviewAsync()).Ok);
    }

    [Theory]
    [InlineData(nameof(AdminPanelController.ListRegistrationsAsync), Roles.SuperAdmin, true)]
    [InlineData(nameof(AdminPanelController.ListRegistrationsAsync), Roles.TenantAdmin, false)]
    [InlineData(nameof(AdminPanelController.ListRegistrationsAsync), Roles.BranchManager, false)]
    [InlineData(nameof(AdminPanelController.ListRegistrationsAsync), Roles.Agent, false)]
    [InlineData(nameof(AdminPanelController.ApproveAsync), Roles.SuperAdmin, true)]
    [InlineData(nameof(AdminPanelController.ApproveAsync), Roles.TenantAdmin, false)]
    [InlineData(nameof(AdminPanelController.RejectAsync), Roles.Agent, false)]
    [InlineData(nameof(AdminPanelController.RetryAsync), Roles.BranchManager, false)]
    [InlineData(nameof(AdminPanelController.SavePlanAsync), Roles.TenantAdmin, false)]
    [InlineData(nameof(AdminPanelController.RenewAsync), Roles.TenantAdmin, false)]
    [InlineData(nameof(AdminPanelController.ChangePlanAsync), Roles.Agent, false)]
    [InlineData(nameof(AdminPanelController.SuspendAsync), Roles.BranchManager, false)]
    [InlineData(nameof(AdminPanelController.ReactivateAsync), Roles.TenantAdmin, false)]
    [InlineData(nameof(AdminPanelController.OverviewAsync), Roles.SuperAdmin, true)]
    [InlineData(nameof(AdminPanelController.OverviewAsync), Roles.TenantAdmin, false)]
    public async Task AdminPanelController_allows_only_super_admin_and_refuses_every_tenant_role(
        string actionName, string role, bool expectedAllowed)
    {
        var method = typeof(AdminPanelController).GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        var authorizeAttributes = typeof(AdminPanelController).GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(method!.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            .ToArray();
        Assert.NotEmpty(authorizeAttributes);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        await using var provider = services.BuildServiceProvider();
        var authService = provider.GetRequiredService<IAuthorizationService>();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();
        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, authorizeAttributes);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(TenantRequestIdentity.SubjectClaim, Guid.NewGuid().ToString()),
            new Claim(TenantRequestIdentity.NameClaim, "test.user"),
            new Claim(TenantRequestIdentity.RoleClaim, role)
        ], "Bearer", TenantRequestIdentity.NameClaim, TenantRequestIdentity.RoleClaim));

        var result = await authService.AuthorizeAsync(principal, null, policy!);
        Assert.Equal(expectedAllowed, result.Succeeded);
    }

    [Fact]
    public void RegistrationsController_is_anonymous_and_rate_limits_submit()
    {
        Assert.NotNull(typeof(RegistrationsController).GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(typeof(RegistrationsController).GetCustomAttribute<AuthorizeAttribute>());

        var submit = typeof(RegistrationsController).GetMethod(nameof(RegistrationsController.SubmitAsync));
        Assert.NotNull(submit);
        var rateLimit = submit!.GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.NotNull(rateLimit);
        Assert.Equal(RegistrationsController.RateLimitPolicy, rateLimit!.PolicyName);
    }

    [Fact]
    public void TenantAccessPolicy_still_refuses_super_admin_on_tenant_data()
    {
        var superAdmin = new FakeCurrentUser(Roles.SuperAdmin, null);
        var policy = new TenantAccessPolicy(superAdmin);

        Assert.False(policy.GetDataReadScope("contacts").Ok);
        Assert.False(policy.RequireDataMutation("record payment").Ok);
        Assert.False(policy.RequireTenantAdmin("approve commission").Ok);
        Assert.False(policy.RequireLandownerPayoutAccess("record").Ok);
        Assert.False(policy.RequireParcelRead().Ok);
        Assert.False(policy.CanEditContact(null).Ok);
    }

    [Fact]
    public async Task SessionStarter_starts_super_admin_without_opening_a_tenant_database()
    {
        var session = new SessionContext();
        var tenantSession = new TenantSession("TestServer");
        var starter = new SessionStarter(session, tenantSession, null!, new DefaultPipelineStageProvider());

        var login = new LoginResult(
            Guid.NewGuid(), "superadmin", "Platform Admin", Roles.SuperAdmin,
            null, null, null, null, false, "jwt-token");

        var started = await starter.StartAsync(login);
        Assert.True(started.Ok, started.Message);
        Assert.Equal(Roles.SuperAdmin, session.Role);
        Assert.Equal(login.UserId, session.UserId);
        Assert.Null(session.TenantId);
        Assert.Null(session.Tier);
        Assert.False(session.ReadOnly);
        Assert.False(tenantSession.IsStarted);
    }

    // ---- 10b. Tenant Admin password reset ------------------------------------------------------

    [Fact]
    public async Task Reset_admin_password_is_super_admin_only_and_returns_the_new_password_once()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Tier B", Tier.B, 3000m, isActive: true);
        var tenant = harness.SeedActiveTenant("Green Valley Estates", plan.Id, Now.AddDays(45));

        // A tenant role cannot reset anything, and nothing is generated.
        harness.SetRole(Roles.TenantAdmin);
        var refused = await harness.Service.ResetTenantAdminPasswordAsync(tenant.Id);
        Assert.False(refused.Ok);
        Assert.Equal(PlatformAdminService.SuperAdminOnly, refused.Message);
        Assert.Equal(0, harness.LoginProvisioner.ResetCount);

        // Unknown tenant and a tenant that is still provisioning are refused before any reset.
        harness.SetRole(Roles.SuperAdmin);
        Assert.False((await harness.Service.ResetTenantAdminPasswordAsync(Guid.NewGuid())).Ok);
        tenant.Status = TenantStatus.Provisioning;
        Assert.False((await harness.Service.ResetTenantAdminPasswordAsync(tenant.Id)).Ok);
        Assert.Equal(0, harness.LoginProvisioner.ResetCount);
        tenant.Status = TenantStatus.Active;

        // A tenant with no active Tenant Admin login reports its own message and shows no password.
        harness.LoginProvisioner.NextResetResult =
            ServiceResult<CreatedTenantLogin>.Fail("This tenant has no active Tenant Admin login to reset.");
        var noLogin = await harness.Service.ResetTenantAdminPasswordAsync(tenant.Id);
        Assert.False(noLogin.Ok);
        Assert.Contains("no active Tenant Admin", noLogin.Message);
        Assert.Null(noLogin.Value);

        // Happy path: the username and the new password come back in one result.
        harness.LoginProvisioner.NextResetResult = null;
        var reset = await harness.Service.ResetTenantAdminPasswordAsync(tenant.Id);
        Assert.True(reset.Ok, reset.Message);
        Assert.Equal("tenant.admin", reset.Value!.Username);
        Assert.Equal(16, reset.Value.TemporaryPassword.Length);
        // The provisioner receives the business name, so it can find the approval-created login.
        Assert.Equal("Green Valley Estates", harness.LoginProvisioner.LastResetBusinessName);
        // Two calls reached the provisioner: the preset failure above and this success.
        Assert.Equal(2, harness.LoginProvisioner.ResetCount);
    }

    // ---- 11. Helpers, password generation, API clients & RegisterBusinessDialog ----------------

    [Fact]
    public void Provisioning_rules_and_temporary_password_generation_are_safe()
    {
        var dbName = TenantProvisioningRules.DatabaseName("Santos & Sons; DROP TABLE--", Guid.NewGuid());
        Assert.True(TenantProvisioningRules.IsValidDatabaseName(dbName));
        Assert.False(TenantProvisioningRules.IsValidDatabaseName("1BadStart"));
        Assert.False(TenantProvisioningRules.IsValidDatabaseName("Bad;Name"));

        var p1 = MasterTenantLoginProvisioner.GeneratePassword();
        var p2 = MasterTenantLoginProvisioner.GeneratePassword();
        Assert.NotEqual(p1, p2);
        Assert.Equal(16, p1.Length);
        Assert.Contains(p1, char.IsUpper);
        Assert.Contains(p1, char.IsLower);
        Assert.Contains(p1, char.IsDigit);
        Assert.Contains(p1, c => !char.IsLetterOrDigit(c));
    }

    [Fact]
    public async Task ApiPlatformAdminService_and_RegistrationClient_map_routes_and_errors()
    {
        var planId = Guid.NewGuid();
        var regId = Guid.NewGuid();
        var sent = new List<(HttpMethod Method, string Path, string Body)>();

        HttpClient MakeHttp(Func<HttpRequestMessage, HttpResponseMessage> responder) =>
            new(new RecordingHandler(async req =>
            {
                var body = req.Content is null ? string.Empty : await req.Content.ReadAsStringAsync();
                sent.Add((req.Method, req.RequestUri!.PathAndQuery, body));
                return responder(req);
            }))
            { BaseAddress = new Uri("http://127.0.0.1:5039/") };

        var regClient = new RegistrationClient(MakeHttp(req =>
        {
            if (req.Method == HttpMethod.Get)
            {
                var payload = ServiceResultEnvelope<IReadOnlyList<PlanListItem>>.From(
                    ServiceResult<IReadOnlyList<PlanListItem>>.Success(
                        [new PlanListItem(planId, "Tier A", Tier.A, 1500m, true)]));
                return JsonOk(payload);
            }
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        }));

        var plans = await regClient.LoadPlansAsync();
        Assert.True(plans.Ok);
        Assert.Single(plans.Value!);
        Assert.Equal("/api/v1/registrations/plans", sent[0].Path);

        var rateLimited = await regClient.SubmitAsync(
            new TenantRegistrationRequest("Biz", "Ana", "ana@biz.test", "09171234567", planId, "REF-1"));
        Assert.False(rateLimited.Ok);
        Assert.Contains("Too many", rateLimited.Message);

        var api = new ApiPlatformAdminService(
            MakeHttp(_ => JsonOk(ServiceResultEnvelope<bool>.From(ServiceResult<bool>.Success(true, "Rejected.")))),
            new AuthClient(new HttpClient()));
        var rejected = await api.RejectAsync(new RejectRegistrationRequest(regId, "Invalid payment"));
        Assert.True(rejected.Ok);
        Assert.Equal($"/api/v1/admin/registrations/{regId}/reject", sent[^1].Path);
        Assert.Contains("Invalid payment", sent[^1].Body);

        // Password reset: POST with no body, and the one-time password comes back in the envelope.
        var resetTenantId = Guid.NewGuid();
        var resetApi = new ApiPlatformAdminService(
            MakeHttp(_ => JsonOk(ServiceResultEnvelope<CreatedTenantLogin>.From(
                ServiceResult<CreatedTenantLogin>.Success(
                    new CreatedTenantLogin("green.valley", "Pass#1234Abcd"),
                    "The new password is ready.")))),
            new AuthClient(new HttpClient()));
        var reset = await resetApi.ResetTenantAdminPasswordAsync(resetTenantId);
        Assert.True(reset.Ok, reset.Message);
        Assert.Equal("green.valley", reset.Value!.Username);
        Assert.Equal("Pass#1234Abcd", reset.Value.TemporaryPassword);
        Assert.Equal(HttpMethod.Post, sent[^1].Method);
        Assert.Equal($"/api/v1/admin/tenants/{resetTenantId}/reset-admin-password", sent[^1].Path);
        Assert.Empty(sent[^1].Body);
    }

    [Fact]
    public async Task RegisterBusinessDialog_submits_and_shows_confirmation_and_LoginForm_has_link()
    {
        var plan = new PlanListItem(Guid.NewGuid(), "Tier A", Tier.A, 1500m, true);
        TenantRegistrationRequest? captured = null;

        using var dialog = new RegisterBusinessDialog
        {
            SubmitHandler = (request, _) =>
            {
                captured = request;
                return Task.FromResult(ServiceResult<TenantRegistrationSubmitted>.Success(
                    new TenantRegistrationSubmitted(Guid.NewGuid(), "Your request was received.")));
            }
        };
        dialog.SetPlans([plan]);

        SetText(dialog, "txtBusinessName", "Palawan Estates");
        SetText(dialog, "txtContactName", "Carlo Cruz");
        SetText(dialog, "txtEmail", "carlo@palawan.test");
        SetText(dialog, "txtPhone", "09175551234");
        SetText(dialog, "txtPaymentReference", "GCASH-9988");

        var submitMethod = typeof(RegisterBusinessDialog).GetMethod("SubmitAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await (Task)submitMethod.Invoke(dialog, null)!;

        Assert.NotNull(captured);
        Assert.Equal("Palawan Estates", captured!.BusinessName);
        Assert.Equal(plan.Id, captured.PlanId);
        Assert.NotNull(dialog.SubmittedResult);
        Assert.Equal("Your request was received.", dialog.SubmittedResult!.Message);

        using var loginForm = new LoginForm(null!, null!, null!, null!, null!, null!);
        var link = Descendants(loginForm).OfType<LinkLabel>().Single(l => l.Name == "lnkRegister");
        Assert.Equal("Register your business", link.Text);
    }

    [Fact]
    public void Api_DI_resolves_IPlatformAdminService_without_opening_a_database()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Tenancy:ServerName"] = "(localdb)\\MSSQLLocalDB" })
            .Build());
        services.AddWayPlotInfrastructure(
            "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True");
        services.AddWayPlotTenantApi();

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPlatformAdminService>();
        Assert.IsType<PlatformAdminService>(service);
    }

    // ---- Payment proof picture, detail view and shared filters --------------------------------

    [Fact]
    public async Task Registration_stores_payment_proof_picture_and_detail_shows_it()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Starter", Tier.A, 1000m, true);
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };

        var submitted = await harness.Service.RegisterAsync(new TenantRegistrationRequest(
            "Pic Biz", "Ana", "pic@biz.test", "09171234567", plan.Id, "REF-PIC", png, @"C:\temp\receipt.png"));
        Assert.True(submitted.Ok, submitted.Message);

        var registration = Assert.Single(harness.Store.Registrations);
        Assert.Equal(png, registration.PaymentProofImage);
        Assert.Equal("image/png", registration.PaymentProofContentType);
        Assert.Equal("receipt.png", registration.PaymentProofFileName);

        var list = await harness.Service.ListRegistrationsAsync();
        Assert.True(Assert.Single(list.Value!).HasPaymentProof);

        var detail = await harness.Service.GetRegistrationAsync(registration.Id);
        Assert.True(detail.Ok, detail.Message);
        Assert.Equal(png, detail.Value!.PaymentProofImage);
        Assert.Equal("image/png", detail.Value.PaymentProofContentType);
        Assert.Equal("receipt.png", detail.Value.PaymentProofFileName);
        Assert.Equal("Starter", detail.Value.PlanName);
        Assert.Equal("Pic Biz", detail.Value.BusinessName);

        harness.SetRole(Roles.TenantAdmin);
        Assert.False((await harness.Service.GetRegistrationAsync(registration.Id)).Ok);
    }

    [Fact]
    public async Task Registration_refuses_invalid_payment_proof_pictures()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Starter", Tier.A, 1000m, true);

        var notImage = await harness.Service.RegisterAsync(new TenantRegistrationRequest(
            "Bad Pic", "Ana", "bad@biz.test", "09171234567", plan.Id, "REF-1", [1, 2, 3, 4]));
        Assert.False(notImage.Ok);
        Assert.Contains("PNG or JPEG", notImage.Message);

        var empty = await harness.Service.RegisterAsync(new TenantRegistrationRequest(
            "Empty Pic", "Ana", "empty@biz.test", "09171234567", plan.Id, "REF-2", []));
        Assert.False(empty.Ok);
        Assert.Contains("empty", empty.Message, StringComparison.OrdinalIgnoreCase);

        var tooBig = new byte[RegistrationRules.PaymentProofMaxBytes + 1];
        tooBig[0] = 0x89; tooBig[1] = 0x50; tooBig[2] = 0x4E; tooBig[3] = 0x47;
        var big = await harness.Service.RegisterAsync(new TenantRegistrationRequest(
            "Big Pic", "Ana", "big@biz.test", "09171234567", plan.Id, "REF-3", tooBig));
        Assert.False(big.Ok);
        Assert.Contains("2 MB", big.Message);
        Assert.Empty(harness.Store.Registrations);
    }

    [Fact]
    public async Task Registration_detail_reports_missing_and_review_fields()
    {
        var harness = new PlatformHarness(Roles.SuperAdmin);
        var plan = harness.SeedPlan("Starter", Tier.A, 1000m, true);
        var missing = await harness.Service.GetRegistrationAsync(Guid.NewGuid());
        Assert.False(missing.Ok);
        Assert.Contains("not found", missing.Message, StringComparison.OrdinalIgnoreCase);

        var registration = harness.SeedRegistration("Review Biz", "review@biz.test", plan.Id, "REF-R");
        registration.Status = TenantRegistrationStatus.Rejected;
        registration.RejectionReason = "Payment not received";
        registration.ReviewedAtUtc = Now;
        var detail = await harness.Service.GetRegistrationAsync(registration.Id);
        Assert.True(detail.Ok, detail.Message);
        Assert.Equal(TenantRegistrationStatus.Rejected, detail.Value!.Status);
        Assert.Equal("Payment not received", detail.Value.RejectionReason);
        Assert.Equal(Now, detail.Value.ReviewedAtUtc);
        Assert.Null(detail.Value.PaymentProofImage);
    }

    [Fact]
    public void Registration_filter_matches_search_status_and_plan()
    {
        var item = new TenantRegistrationListItem(
            Guid.NewGuid(), "Mabuhay Land", "Maria Reyes", "maria@mabuhay.test", "09171234567",
            "Prime", Tier.A, "REF-100", TenantRegistrationStatus.Pending, Now, null, null);

        Assert.True(PlatformFilters.Matches(item, new RegistrationFilter("mabuhay")));
        Assert.True(PlatformFilters.Matches(item, new RegistrationFilter("ref-100")));
        Assert.False(PlatformFilters.Matches(item, new RegistrationFilter("missing")));
        Assert.True(PlatformFilters.Matches(item, new RegistrationFilter(Status: TenantRegistrationStatus.Pending)));
        Assert.False(PlatformFilters.Matches(item, new RegistrationFilter(Status: TenantRegistrationStatus.Approved)));
        Assert.True(PlatformFilters.Matches(item, new RegistrationFilter(PlanName: "prime")));
        Assert.False(PlatformFilters.Matches(item, new RegistrationFilter(PlanName: "Basic")));
    }

    [Fact]
    public void Tenant_filter_uses_effective_status_tier_plan_and_schema()
    {
        var planId = Guid.NewGuid();
        var row = new TenantSubscriptionRow(
            TenantId: Guid.NewGuid(), TenantName: "Green Valley", PlanId: planId, PlanName: "Prime",
            PlanTier: Tier.C, TenantStatus: TenantStatus.Active, SubscriptionStatus: SubscriptionStatus.Suspended,
            ExpiresAtUtc: Now.AddDays(5), DaysLeft: 5, MonthlyPrice: 2000m, SuspendedReason: "Unpaid", SchemaVersion: 15);

        Assert.Equal(TenantStatus.Suspended, PlatformFilters.EffectiveTenantStatus(row));
        Assert.True(PlatformFilters.Matches(row, new TenantFilter(TenantStatus: TenantStatus.Suspended)));
        Assert.False(PlatformFilters.Matches(row, new TenantFilter(TenantStatus: TenantStatus.Active)));
        Assert.True(PlatformFilters.Matches(row, new TenantFilter(Tier: Tier.C, PlanName: "Prime", Search: "unpaid")));
        Assert.False(PlatformFilters.Matches(row, new TenantFilter(Tier: Tier.A)));
        Assert.True(PlatformFilters.Matches(row,
            new TenantFilter(BehindLatestSchemaOnly: true, LatestSchemaVersion: 16)));
        Assert.False(PlatformFilters.Matches(row,
            new TenantFilter(BehindLatestSchemaOnly: true, LatestSchemaVersion: 15)));
    }

    [Fact]
    public void Subscription_filter_matches_status_dates_and_search()
    {
        var planId = Guid.NewGuid();
        var active = new TenantSubscriptionRow(
            Guid.NewGuid(), "Active Tenant", planId, "Prime", Tier.A, TenantStatus.Active,
            SubscriptionStatus.Active, Now.AddDays(10), 10, 1500m, null, 16);
        var expired = active with
        {
            TenantName = "Expired Tenant", ExpiresAtUtc = Now.AddDays(-1), DaysLeft = 0,
            SubscriptionStatus = SubscriptionStatus.Expired
        };
        var none = active with { TenantName = "No Sub Tenant", SubscriptionStatus = null, ExpiresAtUtc = null };

        Assert.True(PlatformFilters.Matches(active, new SubscriptionFilter(Status: SubscriptionStatusFilter.Active, NowUtc: Now)));
        Assert.True(PlatformFilters.Matches(active, new SubscriptionFilter(Status: SubscriptionStatusFilter.ExpiringSoon, NowUtc: Now)));
        Assert.False(PlatformFilters.Matches(expired, new SubscriptionFilter(Status: SubscriptionStatusFilter.Active, NowUtc: Now)));
        Assert.True(PlatformFilters.Matches(expired, new SubscriptionFilter(Status: SubscriptionStatusFilter.Expired, NowUtc: Now)));
        Assert.True(PlatformFilters.Matches(none, new SubscriptionFilter(Status: SubscriptionStatusFilter.None, NowUtc: Now)));
        Assert.True(PlatformFilters.Matches(expired, new SubscriptionFilter(Search: "expired", Tier: Tier.A, PlanName: "Prime", NowUtc: Now)));
    }

    [Fact]
    public async Task RegisterBusinessDialog_includes_the_uploaded_picture_in_the_request()
    {
        var plan = new PlanListItem(Guid.NewGuid(), "Tier A", Tier.A, 1500m, true);
        TenantRegistrationRequest? captured = null;
        using var dialog = new RegisterBusinessDialog
        {
            SubmitHandler = (request, _) =>
            {
                captured = request;
                return Task.FromResult(ServiceResult<TenantRegistrationSubmitted>.Success(
                    new TenantRegistrationSubmitted(Guid.NewGuid(), "Your request was received.")));
            }
        };
        dialog.SetPlans([plan]);
        using var bitmap = new Bitmap(2, 2);
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        var png = stream.ToArray();

        SetText(dialog, "txtBusinessName", "Palawan Estates");
        SetText(dialog, "txtContactName", "Carlo Cruz");
        SetText(dialog, "txtEmail", "carlo@palawan.test");
        SetText(dialog, "txtPhone", "09175551234");
        SetText(dialog, "txtPaymentReference", "GCASH-9988");
        Assert.True(dialog.SetPaymentProof(png, "receipt.png"));
        Assert.False(dialog.SetPaymentProof([1, 2, 3, 4], "bad.png"));

        var submitMethod = typeof(RegisterBusinessDialog).GetMethod("SubmitAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await (Task)submitMethod.Invoke(dialog, null)!;

        Assert.NotNull(captured);
        Assert.Equal(png, captured!.PaymentProofImage);
        Assert.Equal("receipt.png", captured.PaymentProofFileName);
    }

    [Fact]
    public void RegisterBusinessDialog_shows_pricing_and_included_features_for_selected_plan()
    {
        Assert.Contains("1 mo ₱1,500.00", PlanFeatureCatalog.FormatBillingBreakdown(1500m), StringComparison.Ordinal);
        Assert.Contains("12 mos ₱18,000.00", PlanFeatureCatalog.FormatBillingBreakdown(1500m), StringComparison.Ordinal);
        Assert.Contains("Business Intelligence", string.Join(" ", PlanFeatureCatalog.Describe(Tier.B).IncludedFeatures));
        Assert.Contains("Multiple branches", string.Join(" ", PlanFeatureCatalog.Describe(Tier.C).IncludedFeatures));

        var tierA = new PlanListItem(Guid.NewGuid(), "Starter", Tier.A, 1500m, true);
        var tierB = new PlanListItem(Guid.NewGuid(), "Growth", Tier.B, 3000m, true);
        var tierC = new PlanListItem(Guid.NewGuid(), "Enterprise", Tier.C, 5000m, true);

        using var dialog = new RegisterBusinessDialog();
        dialog.SetPlans([tierA, tierB, tierC]);
        dialog.Show();
        try
        {
            var combo = Descendants(dialog).OfType<ComboBox>().Single(c => c.Name == "cboPlan");
            var summary = Descendants(dialog).OfType<Label>().Single(l => l.Name == "lblPlanSummary");
            var billing = Descendants(dialog).OfType<Label>().Single(l => l.Name == "lblPlanBilling");
            var features = Descendants(dialog).OfType<Label>().Single(l => l.Name == "lblPlanFeatures");

            Assert.True(billing.Visible);
            Assert.True(features.Visible);
            Assert.Contains("Starter (Tier A)", summary.Text, StringComparison.Ordinal);
            Assert.Contains("₱1,500.00 / month", summary.Text, StringComparison.Ordinal);
            Assert.Contains("3 mos ₱4,500.00", billing.Text, StringComparison.Ordinal);
            Assert.Contains("Interactive parcel map", features.Text, StringComparison.Ordinal);
            Assert.Contains("Not included in Tier A", features.Text, StringComparison.Ordinal);

            combo.SelectedIndex = 1;
            Assert.Contains("Growth (Tier B)", summary.Text, StringComparison.Ordinal);
            Assert.Contains("₱3,000.00 / month", summary.Text, StringComparison.Ordinal);
            Assert.Contains("6 mos ₱18,000.00", billing.Text, StringComparison.Ordinal);
            Assert.Contains("Business Intelligence", features.Text, StringComparison.Ordinal);
            Assert.Contains("Promotional campaigns", features.Text, StringComparison.Ordinal);

            combo.SelectedIndex = 2;
            Assert.Contains("Enterprise (Tier C)", summary.Text, StringComparison.Ordinal);
            Assert.Contains("₱5,000.00 / month", summary.Text, StringComparison.Ordinal);
            Assert.Contains("12 mos ₱60,000.00", billing.Text, StringComparison.Ordinal);
            Assert.Contains("Multiple branches", features.Text, StringComparison.Ordinal);
            Assert.DoesNotContain("Not included", features.Text, StringComparison.Ordinal);
        }
        finally
        {
            dialog.Hide();
        }
    }

    // ---- Test doubles --------------------------------------------------------------------------

    private static HttpResponseMessage JsonOk<T>(T value) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(value, ApiJson.Options), Encoding.UTF8, "application/json")
    };

    private static void SetText(Control root, string name, string value) =>
        Descendants(root).OfType<TextBox>().Single(box => box.Name == name).Text = value;

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child))
                yield return nested;
        }
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request);
    }

    private sealed class MutableClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow { get; set; } = utcNow;
    }

    private sealed class MutableCurrentUser(string role) : ICurrentUser
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public string UserName => "superadmin";
        public Guid? TenantId => null;
        public Guid? BranchId => null;
        public string Role { get; set; } = role;
        public Tier? Tier => null;
        public bool IsAuthenticated => !string.IsNullOrEmpty(Role);
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class FakeProvisioner(FakeMasterStore store) : ITenantProvisioner
    {
        public Func<Tenant, ServiceResult<bool>>? OnProvision { get; set; }

        public Task<ServiceResult<bool>> ProvisionAsync(Guid tenantId, CancellationToken ct = default)
        {
            var tenant = store.Tenants.Single(t => t.Id == tenantId);
            if (OnProvision is not null)
                return Task.FromResult(OnProvision(tenant));
            tenant.SchemaVersion = 16;
            return Task.FromResult(ServiceResult<bool>.Success(true));
        }
    }

    private sealed class FakeLoginProvisioner : ITenantLoginProvisioner
    {
        public int CallCount { get; private set; }
        public ServiceResult<CreatedTenantLogin>? NextResult { get; set; }
        public int ResetCount { get; private set; }
        public string? LastResetBusinessName { get; private set; }
        public ServiceResult<CreatedTenantLogin>? NextResetResult { get; set; }

        public Task<ServiceResult<CreatedTenantLogin>> ResetTenantAdminPasswordAsync(
            Guid tenantId, string businessName, CancellationToken ct = default)
        {
            ResetCount++;
            LastResetBusinessName = businessName;
            if (NextResetResult is { } preset) return Task.FromResult(preset);
            return Task.FromResult(ServiceResult<CreatedTenantLogin>.Success(
                new CreatedTenantLogin("tenant.admin", MasterTenantLoginProvisioner.GeneratePassword())));
        }

        public Task<ServiceResult<CreatedTenantLogin>> CreateTenantAdminAsync(
            Guid tenantId, string businessName, CancellationToken ct = default)
        {
            CallCount++;
            if (NextResult is { } preset) return Task.FromResult(preset);
            var slug = TenantProvisioningRules.Slug(businessName).Replace('_', '.');
            return Task.FromResult(ServiceResult<CreatedTenantLogin>.Success(
                new CreatedTenantLogin(slug, MasterTenantLoginProvisioner.GeneratePassword())));
        }
    }

    private sealed class FakeMasterStore
    {
        public List<Plan> Plans { get; set; } = [];
        public List<Tenant> Tenants { get; set; } = [];
        public List<Subscription> Subscriptions { get; set; } = [];
        public List<TenantRegistration> Registrations { get; set; } = [];

        public (List<Plan>, List<Tenant>, List<Subscription>, List<TenantRegistration>) Snapshot() =>
            (
                Plans.Select(Clone).ToList(),
                Tenants.Select(Clone).ToList(),
                Subscriptions.Select(Clone).ToList(),
                Registrations.Select(Clone).ToList()
            );

        public void Restore((List<Plan> Plans, List<Tenant> Tenants, List<Subscription> Subscriptions, List<TenantRegistration> Registrations) snap)
        {
            Plans = snap.Plans;
            Tenants = snap.Tenants;
            Subscriptions = snap.Subscriptions;
            Registrations = snap.Registrations;
        }

        private static Plan Clone(Plan p) => new()
        {
            Id = p.Id, Name = p.Name, Tier = p.Tier, MonthlyPrice = p.MonthlyPrice, IsActive = p.IsActive
        };

        private static Tenant Clone(Tenant t) => new()
        {
            Id = t.Id, Name = t.Name, Status = t.Status, ServerName = t.ServerName,
            DatabaseName = t.DatabaseName, SchemaVersion = t.SchemaVersion, CreatedAtUtc = t.CreatedAtUtc
        };

        private static Subscription Clone(Subscription s) => new()
        {
            Id = s.Id, TenantId = s.TenantId, PlanId = s.PlanId, Status = s.Status, StartsAtUtc = s.StartsAtUtc,
            ExpiresAtUtc = s.ExpiresAtUtc, PaymentReference = s.PaymentReference, SuspendedReason = s.SuspendedReason
        };

        private static TenantRegistration Clone(TenantRegistration r) => new()
        {
            Id = r.Id, BusinessName = r.BusinessName, ContactName = r.ContactName, Email = r.Email,
            Phone = r.Phone, PlanId = r.PlanId, PaymentReference = r.PaymentReference,
            PaymentProofImage = r.PaymentProofImage, PaymentProofFileName = r.PaymentProofFileName,
            PaymentProofContentType = r.PaymentProofContentType, Status = r.Status,
            SubmittedAtUtc = r.SubmittedAtUtc, ReviewedByUserId = r.ReviewedByUserId,
            ReviewedAtUtc = r.ReviewedAtUtc, RejectionReason = r.RejectionReason, TenantId = r.TenantId,
            ProvisioningNote = r.ProvisioningNote
        };
    }

    private sealed class FakePlatformUnitOfWork(FakeMasterStore store) : IPlatformUnitOfWork
    {
        public IPlanRepository Plans { get; } = new FakePlanRepo(store);
        public ITenantRepository Tenants { get; } = new FakeTenantRepo(store);
        public ISubscriptionRepository Subscriptions { get; } = new FakeSubscriptionRepo(store);
        public ITenantRegistrationRepository Registrations { get; } = new FakeRegistrationRepo(store);

        public Task<int> SaveAsync()
        {
            // Enforce UX_Subscriptions_OneActivePerTenant just like SQL Server.
            var duplicateActive = store.Subscriptions
                .Where(s => s.Status == SubscriptionStatus.Active)
                .GroupBy(s => s.TenantId)
                .Any(group => group.Count() > 1);
            if (duplicateActive)
                throw new InvalidOperationException("Violation of UX_Subscriptions_OneActivePerTenant.");
            return Task.FromResult(1);
        }

        public async Task ExecuteInTransactionAsync(Func<Task> operation)
        {
            var snapshot = store.Snapshot();
            try
            {
                await operation();
            }
            catch
            {
                store.Restore(snapshot);
                throw;
            }
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private sealed class FakePlanRepo(FakeMasterStore store) : IPlanRepository
        {
            public Task<IReadOnlyList<Plan>> ListAsync(bool includeInactive) =>
                Task.FromResult<IReadOnlyList<Plan>>(store.Plans.Where(p => includeInactive || p.IsActive).ToList());

            public Task<Plan?> GetAsync(Guid id) =>
                Task.FromResult(store.Plans.FirstOrDefault(p => p.Id == id));

            public Task<bool> NameExistsAsync(string name, Guid? exceptId) =>
                Task.FromResult(store.Plans.Any(p =>
                    string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)
                    && (exceptId == null || p.Id != exceptId)));

            public void Add(Plan plan) => store.Plans.Add(plan);
        }

        private sealed class FakeTenantRepo(FakeMasterStore store) : ITenantRepository
        {
            public Task<IReadOnlyList<Tenant>> ListAsync() =>
                Task.FromResult<IReadOnlyList<Tenant>>(store.Tenants.ToList());

            public Task<Tenant?> GetAsync(Guid id) =>
                Task.FromResult(store.Tenants.FirstOrDefault(t => t.Id == id));

            public Task<bool> DatabaseNameExistsAsync(string databaseName) =>
                Task.FromResult(store.Tenants.Any(t =>
                    string.Equals(t.DatabaseName, databaseName, StringComparison.OrdinalIgnoreCase)));

            public void Add(Tenant tenant) => store.Tenants.Add(tenant);
        }

        private sealed class FakeSubscriptionRepo(FakeMasterStore store) : ISubscriptionRepository
        {
            public Task<IReadOnlyList<Subscription>> ListAsync() =>
                Task.FromResult<IReadOnlyList<Subscription>>(store.Subscriptions.ToList());

            public Task<IReadOnlyList<Subscription>> ListForTenantAsync(Guid tenantId) =>
                Task.FromResult<IReadOnlyList<Subscription>>(store.Subscriptions.Where(s => s.TenantId == tenantId).ToList());

            public Task<Subscription?> GetActiveAsync(Guid tenantId) =>
                Task.FromResult(store.Subscriptions.FirstOrDefault(s =>
                    s.TenantId == tenantId && s.Status == SubscriptionStatus.Active));

            public void Add(Subscription subscription) => store.Subscriptions.Add(subscription);
        }

        private sealed class FakeRegistrationRepo(FakeMasterStore store) : ITenantRegistrationRepository
        {
            public Task<IReadOnlyList<TenantRegistration>> ListAsync(TenantRegistrationStatus? status) =>
                Task.FromResult<IReadOnlyList<TenantRegistration>>(
                    store.Registrations.Where(r => status == null || r.Status == status).ToList());

            public Task<TenantRegistration?> GetAsync(Guid id) =>
                Task.FromResult(store.Registrations.FirstOrDefault(r => r.Id == id));

            public Task<bool> HasPendingAsync(string email)
            {
                var normalized = email.Trim().ToLowerInvariant();
                return Task.FromResult(store.Registrations.Any(r =>
                    string.Equals(r.Email, normalized, StringComparison.OrdinalIgnoreCase)
                    && r.Status == TenantRegistrationStatus.Pending));
            }

            public void Add(TenantRegistration registration) => store.Registrations.Add(registration);
        }
    }

    private sealed class FakePlatformUowFactory(FakeMasterStore store) : IPlatformUnitOfWorkFactory
    {
        public IPlatformUnitOfWork Create() => new FakePlatformUnitOfWork(store);
    }

    private sealed class PlatformHarness
    {
        public FakeMasterStore Store { get; } = new();
        public MutableClock Clock { get; } = new(Now);
        public MutableCurrentUser User { get; }
        public FakeProvisioner Provisioner { get; }
        public FakeLoginProvisioner LoginProvisioner { get; } = new();
        public PlatformAdminService Service { get; }

        public PlatformHarness(string role, int? expectedLatestSchemaVersion = null)
        {
            User = new MutableCurrentUser(role);
            Provisioner = new FakeProvisioner(Store);
            Service = new PlatformAdminService(
                new FakePlatformUowFactory(Store),
                Provisioner,
                LoginProvisioner,
                User,
                Clock,
                "TestSqlServer",
                expectedLatestSchemaVersion);
        }

        public void SetRole(string role) => User.Role = role;

        public Plan SeedPlan(string name, Tier tier, decimal price, bool isActive)
        {
            var plan = new Plan { Name = name, Tier = tier, MonthlyPrice = price, IsActive = isActive };
            Store.Plans.Add(plan);
            return plan;
        }

        public TenantRegistration SeedRegistration(string business, string email, Guid planId, string paymentRef)
        {
            var reg = new TenantRegistration
            {
                BusinessName = business,
                ContactName = "Owner",
                Email = email.ToLowerInvariant(),
                Phone = "09171234567",
                PlanId = planId,
                PaymentReference = paymentRef,
                Status = TenantRegistrationStatus.Pending,
                SubmittedAtUtc = Clock.UtcNow
            };
            Store.Registrations.Add(reg);
            return reg;
        }

        public Tenant SeedActiveTenant(string name, Guid planId, DateTime expiresAtUtc, int schemaVersion = 16)
        {
            var tenant = new Tenant
            {
                Name = name,
                Status = TenantStatus.Active,
                ServerName = "TestSqlServer",
                DatabaseName = TenantProvisioningRules.DatabaseName(name, Guid.NewGuid()),
                SchemaVersion = schemaVersion,
                CreatedAtUtc = Clock.UtcNow.AddMonths(-1)
            };
            Store.Tenants.Add(tenant);
            Store.Subscriptions.Add(new Subscription
            {
                TenantId = tenant.Id,
                PlanId = planId,
                Status = SubscriptionStatus.Active,
                StartsAtUtc = Clock.UtcNow.AddMonths(-1),
                ExpiresAtUtc = expiresAtUtc,
                PaymentReference = "SEED"
            });
            return tenant;
        }

        public Subscription? LatestSubscription(Guid tenantId) =>
            Store.Subscriptions
                .Where(s => s.TenantId == tenantId)
                .OrderBy(s => s.Status == SubscriptionStatus.Replaced ? 1 : 0)
                .ThenByDescending(s => s.StartsAtUtc)
                .ThenByDescending(s => s.Id)
                .FirstOrDefault();
    }
}
