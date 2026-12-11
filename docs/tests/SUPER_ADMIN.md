# Run SA1 — Super Admin panel

Status: implemented on `copilot/super-admin`, uncommitted and unstaged. The app and API were not started, no UI automation was run, and no database was touched, so the live checklist below is unverified and the migration/SQL script has not been executed against a database. Visual review is deferred (S16).

## What changed

### 1. Public registration (anonymous, rate-limited)

- New Master entity `TenantRegistration` (`Id`, `BusinessName`, `ContactName`, `Email`, `Phone`, `PlanId`, `PaymentReference`, `Status` stored as text: `Pending`, `Approved`, `Rejected`, `SubmittedAtUtc`, `ReviewedByUserId`, `ReviewedAtUtc`, `RejectionReason`, `TenantId`, `ProvisioningNote`).
- `RegistrationsController` (`api/v1/registrations`, `[AllowAnonymous]`):
  - `GET /api/v1/registrations/plans` returns active plans (name, tier, monthly price).
  - `POST /api/v1/registrations` validates fields and active plan via `RegistrationRules.Validate`, refuses a duplicate `Pending` registration for the same email with a generic message (`RegistrationRules.DuplicateMessage`) that does not disclose other registrations, and is rate-limited per client IP by ASP.NET's built-in fixed-window limiter (`registration`: 5 requests per 10 minutes, queue 0, HTTP 429).
- Desktop sign-in screen (`LoginForm`) adds a **Register your business** link opening Designer-based `RegisterBusinessDialog`, which calls `RegistrationClient` anonymously, accepts payment reference text only (proof image upload is deferred), and displays a short confirmation after submit.

### 2. Registration review, provisioning, and retry

- `PlatformAdminService.ApproveAsync` requires payment confirmation, matching `PaymentReference`, and paid months in `{1, 3, 6, 12}`:
  1. Creates `Tenant` in `Provisioning` status with a validated SQL identifier `DatabaseName` (`WayPlot_<slug>_<8 hex>`) and configured `Tenancy:ServerName`.
  2. Provisions that single tenant via `TenantMigrator.ProvisionAsync(tenantId)` using the same step logic and `ExpectedLastMigration` check as `MigrateAllAsync`, without seeding demo data, and leaves `Tenant.Status` as `Provisioning` until completion.
  3. Inside one Master transaction (`IPlatformUnitOfWork.ExecuteInTransactionAsync` sharing the request-scoped `MasterDbContext` with ASP.NET Identity): creates the `Active` `Subscription` (`StartsAtUtc = now`, `ExpiresAtUtc = now + paidMonths`, `PaymentReference`) mirroring `ExpiresAtUtc` onto `Tenant`, creates the first `TenantAdmin` login (`MasterTenantLoginProvisioner`) with a 16-character cryptographically random temporary password returned once and never stored in plain text, sets `Tenant.Status = Active`, and sets `TenantRegistration.Status = Approved`.
- If provisioning or login creation fails, the transaction rolls back (clearing the EF change tracker so no half-created login or subscription is saved), `Tenant.Status` becomes `Failed`, `TenantRegistration` stays `Pending` with `ProvisioningNote`, and `RetryProvisioningAsync` reuses the same tenant and database.
- `RejectAsync` requires a reason (max 500 characters), marks the registration `Rejected`, and creates no tenant, subscription, or login.
- **Known gap (not built):** no change-password screen or endpoint exists yet, so a newly created Tenant Admin cannot rotate the one-time temporary password in the app.

### 3. Plans and subscriptions

- `SavePlanAsync` creates and edits plans (`Name` unique, max 50; `Tier` A/B/C; `MonthlyPrice >= 0`; `IsActive`). Deactivating a plan stops new registrations and plan changes from selecting it while existing tenants keep their plan.
- `RenewAsync` extends an active or expired subscription by 1, 3, 6, or 12 months with a new `PaymentReference`, mirroring `ExpiresAtUtc` to `Tenant`.
- `ChangePlanAsync` (upgrade or downgrade) closes the current subscription as `SubscriptionStatus.Replaced` (appended last; rows are never deleted), flushes the `UPDATE` before inserting the new `Subscription` inside one transaction so `UX_Subscriptions_OneActivePerTenant` is respected, and updates `Tenant.PlanId` and `Tenant.ExpiresAtUtc`. The new tier takes effect at the tenant's next sign-in; downgrades retain tenant data and turn off higher-tier features.
- `SuspendAsync` requires a reason (max 500 characters), sets `Tenant.Status = Suspended`, sets the current subscription to `Suspended` with `SuspendedReason`. `ReactivateAsync` restores `Tenant.Status = Active` and restores a `Suspended` subscription to `Active` with `SuspendedReason` cleared (an expired tenant remains read-only until renewed).
- Filtered unique index `UX_Subscriptions_OneActivePerTenant` on `Subscriptions (TenantId) WHERE [Status] = N'Active'` enforces at most one active subscription per tenant.

### 4. Read-only behavior and documentation mismatches

- `AuthController.Login` and `TenantResolutionMiddleware` both call `WorkspaceReadOnlyCheck.EvaluateAsync` -> `TenantReadOnlyPolicy.IsReadOnly` (preferring non-`Replaced` subscriptions before closed `Replaced` history rows). Any non-Active tenant, expired tenant, Suspended/Expired subscription, or expired subscription yields `ReadOnly = true`.
- Documented differences (kept as-is, not silently altered):
  1. `WayPlot_CRM_Documentation_v3txt.txt` mentions an offline grace period (e.g. 7 days) before read-only; code switches to read-only immediately when `ExpiresAtUtc < nowUtc` with no grace period.
  2. Documentation states the Tenant Admin is notified when a subscription expires; code displays the persistent read-only banner in `MainShell` and sends no automated email/SMS notification.
  3. `LoginResult.ReadOnly` is re-evaluated per request on API endpoints (`TenantResolutionMiddleware`), while direct-DB desktop mode holds the login-time flag in `SessionContext` until the next sign-in.

### 5. Platform overview and authorization

- `GetOverviewAsync` computes figures from Master tables only: total tenants, tenants by `TenantStatus`, tenants by `Tier`, pending registrations, active unexpired subscriptions, monthly recurring revenue (sum of active unexpired subscriptions' plan prices), subscriptions expiring within `PlatformOverviewRules.ExpiringWindowDays` (30), failed provisioning count, and tenants below `TenantMigrator.LatestSchemaVersion`.
- `AdminPanelController` (`WayPlot.api/Controllers/SuperAdmin/AdminPanel/AdminPanelController.cs`) is `[Authorize(Roles = Roles.SuperAdmin)]`; every Admin Panel method on `PlatformAdminService` also checks `Roles.SuperAdmin`.
- `TenantAccessPolicy` continues to refuse `SuperAdmin` on all tenant reads and mutations. `TenantResolutionMiddleware` resolves Super Admin requests without opening a tenant database.
- Desktop `AppModules` registers one `admin-panel` module (`WithPlatformOnly()`) visible only to `SuperAdmin` and hidden from every tenant role. `Program.cs` registers `IPlatformAdminService` -> `ApiPlatformAdminService` unconditionally (no direct-DB mode, no `Api:Use*Api` flag, no Master connection string on desktop). `SessionStarter` and `LoginForm` skip tenant DB connection, seeding, and deal status refresh for `SuperAdmin`.

## Schema — one additive Master migration

- Migration: `20261211063649_AddTenantRegistrations` (generated with `dotnet ef migrations add` against `MasterDbContext`).
- Strictly additive (`Up()` contains no `Drop*`): adds `Subscriptions.SuspendedReason`, table `TenantRegistrations`, unique index `IX_Plans_Name`, filtered unique index `UX_Subscriptions_OneActivePerTenant` (`WHERE [Status] = N'Active'`), and `TenantRegistrations` indexes; keeps `IX_Subscriptions_TenantId`.
- Idempotent SQL script: `docs/sql/master_super_admin.sql` (generated with `dotnet ef migrations script 20261116101907_Init_Master 20261211063649_AddTenantRegistrations --idempotent`).
- Startup migration check: `MasterSeeder.SeedAsync` calls `MasterDbContext.Database.MigrateAsync()` in Development (`WayPlot.api/Program.cs`). Non-development environments must apply `docs/sql/master_super_admin.sql` (or run EF migrations) manually.
- Tenant migration chain and `TenantMigrator.ExpectedLastMigration` (`20261211034814_CampaignRedesign`) were not changed.

## Automated checks

Added `WayPlot.Tests/Platform/PlatformAdminTests.cs` (fake Master repositories, fake provisioner, fake login provisioner) and updated `WayPlot.Tests/UI/ModuleAccessTests.cs`, `WayPlot.Tests/UI/ShellVisibilityCharacterizationTests.cs`, `WayPlot.Tests/UI/ShellM2Tests.cs`, and `WayPlot.Tests/UI/StructuralSmokeTests.cs`:

- Registration validation, active-plan enforcement, and generic duplicate pending refusal.
- Approval order (Provisioning -> single-tenant provision -> Subscription + TenantAdmin login -> Active -> Approved).
- Provisioning failure and login-creation rollback keeping registration Pending and tenant Failed, followed by Retry reusing the same tenant and database.
- Reject requiring a reason (<= 500) and creating no tenant or subscription.
- Plan validation, unique names, and safe deactivation.
- Subscription Renew, Upgrade/Downgrade (`Replaced` history, one-active invariant in both fake store and `MasterDbContext` EF model), Suspend with reason, and Reactivate.
- Suspension and expiry producing `ReadOnly = true`, and reactivate/renew restoring writable state.
- Platform overview calculations using Master data only and the 30-day constant.
- Super Admin-only authorization on every service method and every `AdminPanelController` action, anonymous + rate-limited `RegistrationsController`, `TenantAccessPolicy` refusing Super Admin on tenant data, `SessionStarter` keeping `TenantSession` clear for Super Admin, `ModuleAccess` `PlatformOnly` gating, desktop API client contracts, `RegisterBusinessDialog` submit/confirmation, and S17 structural smoke checks for `AdminPanelView` and all SA1 dialogs.

## Manual checklist (not run — no app, no API, no database)

1. **Master schema:** Run `WayPlot.api` in Development (or apply `docs/sql/master_super_admin.sql` to your Master database) and confirm `TenantRegistrations`, `Subscriptions.SuspendedReason`, `IX_Plans_Name`, and `UX_Subscriptions_OneActivePerTenant` exist. Re-run `docs/sql/master_super_admin.sql` and confirm idempotency.
2. **Public registration:** On `LoginForm`, click **Register your business**. Verify active plans load, invalid inputs are refused inline, submitting shows a short confirmation, and submitting a second pending request with the same email returns the generic refusal without mentioning the first request.
3. **Rate limit:** Submit 6 `POST /api/v1/registrations` requests within 10 minutes from the same IP and confirm the 6th returns HTTP `429` and displays the friendly rate-limit message in `RegisterBusinessDialog`.
4. **Super Admin sign-in:** Sign in as `superadmin`. Confirm only **Admin Panel** appears in the sidebar (no tenant tabs, no reminder bell), clicking the user name opens `AccountDialog` without a Company profile button, and no tenant database is opened.
5. **Approve happy path:** Select the pending registration, click **Approve...**, confirm payment received, enter the matching payment reference and paid months (1, 3, 6, or 12). Confirm the tenant database is created and migrated with no demo data, `CredentialsDialog` displays the username and one-time temporary password, the tenant appears `Active`, and the new Tenant Admin can sign in with those credentials.
6. **Provisioning failure and retry:** Trigger a provisioning failure (for example, an unreachable SQL server or invalid server setting), verify the tenant is `Failed` and the registration stays `Pending` with a `ProvisioningNote`. Fix the server setting, click **Retry provisioning...**, and confirm it reuses the same tenant/database and completes cleanly.
7. **Reject:** Reject a pending registration with a reason (confirm blank is blocked); verify status becomes `Rejected` and no tenant or subscription row exists.
8. **Plans:** Create a new plan, confirm duplicate names are refused, edit its price, and deactivate it. Confirm the deactivated plan disappears from **Register your business** while any existing tenant on that plan remains active.
9. **Subscriptions & read-only:**
   - **Renew** an active tenant and verify `Paid until` extends.
   - **Change plan** (upgrade and downgrade): verify the old subscription row becomes `Replaced` (never deleted), a single `Active` subscription exists, and the new tier applies on the tenant's next sign-in with existing data intact.
   - **Suspend** a tenant with a required reason: sign in as that tenant's admin and verify `LoginResult.ReadOnly = true` (banner visible, writes refused).
   - **Reactivate** the tenant: sign in again and verify writes work again (or remain read-only if `ExpiresAtUtc` has passed until renewed).
10. **Overview:** Open the **Overview** tab and confirm all counts (by status, by tier, pending registrations, active subscriptions, MRR, expiring within 30 days, failed provisioning, behind latest schema) match Master tables.
11. **Role isolation:** Sign in as `admin.a`, `mgr.mandaluyong.c`, and `ana.a`. Verify no **Admin Panel** tab appears and direct HTTP calls to `/api/v1/admin/*` with their bearer tokens return HTTP `403`. Confirm `superadmin` still receives `403` / refusal on all tenant endpoints.

## Not verified

- App and API were never started; live UI flows, HTTP rate limiting at runtime, and SQL Server execution of `20261211063649_AddTenantRegistrations` / `docs/sql/master_super_admin.sql` have not been exercised.
- Visual review is deferred (S16): no screenshots, DPI measurements, or outside-repo harness renders were run.
- No change-password flow exists yet for newly provisioned Tenant Admin accounts.
