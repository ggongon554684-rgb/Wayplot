# WayPlot — API Conversion Status & Controller Layout Review

**Updated:** 2026-12-11 (branch `copilot/api-switches-on`, after Phases 2a–2e, SA1, TREE1, and Run 3NF)
**Scope:** Verified from source across `WayPlot/appsettings.json`, `WayPlot/Program.cs`, `WayPlot/Shell/AppModules.cs`, `WayPlot/Api/`, `WayPlot/Views/Auth/LoginForm.cs`, `WayPlot.infrastructure/Tenancy/TenantClientExtensions.cs`, `WayPlot.infrastructure/Tenancy/TenantApiExtensions.cs`, `WayPlot.api/Program.cs`, and `WayPlot.api/Controllers/`. No app or API was started and no database was accessed.

---

## 1. Current MVC & API Transport Architecture

WayPlot now routes all converted modules through the API Controller tier (`WayPlot.api`) by configuration:
- **Model (`WayPlot.domain`):** Service interfaces (`I*Service`) and domain rules live in `WayPlot.domain/Services/<Module>/`. Services return `ServiceResult<T>` and enforce scope/role checks through `TenantAccessPolicy`.
- **Controller (`WayPlot.api`):** 20 thin controllers under `WayPlot.api/Controllers/<Role>/<Module>/` (2 Public, 1 SuperAdmin, 2 Admin, 15 Shared) calling 21 request-scoped domain service interfaces registered by `TenantApiExtensions.AddWayPlotTenantApi()`, plus `AuthController` (Identity + Master DB). `TenantResolutionMiddleware` validates the bearer token, evaluates workspace read-only status from Master, resolves the tenant connection string, and populates `ApiCurrentUser` and `TenantRequestState` per request.
- **View (`WayPlot` WinForms):** 21 `Api*Service` clients under `WayPlot/Api/<Module>/` share `WayPlot/Api/ApiCall.cs` (per-request bearer token, `ApiJson.Options` camelCase + text enums, 15s timeout, `ServiceResultEnvelope<T>` unwrapping), alongside `AuthClient` and `RegistrationClient`.
- **Switch policy:** All 17 `Api:Use*Api` switches are enabled (`true`) in `WayPlot/appsettings.json` (not hardcoded in `WayPlot/Program.cs`, where omitted keys still fall back to `false`). Any module can be reverted to local-DB mode by flipping its key to `false` in `appsettings.json` or via `Api__Use<Module>Api=false`.

---

## 2. Module-by-Module API Status

| Module / Capability | Path Today | Feature Flag (`WayPlot/appsettings.json`) | API Controller Path & Base Route | Desktop Client Class | Domain Interface(s) | Notes |
|---|---|---|---|---|---|---|
| **Auth (Sign-in & Add User)** | **API** (always) | None (`Api:BaseUrl`) | `Controllers/Public/Auth/AuthController.cs` (`api/v1/auth`) | `WayPlot.Api.Auth.AuthClient` | ASP.NET Identity + `MasterDbContext` | 15s per-call timeout. `LoginForm` deal refresh uses `IDealService` (API when `UseDealsApi = true`). |
| **Business Registration (Public)** | **API** (always) | None (`Api:BaseUrl`) | `Controllers/Public/Registration/RegistrationsController.cs` (`api/v1/registrations`) | `WayPlot.Api.Platform.RegistrationClient` | `IPlatformAdminService` | Anonymous + fixed-window rate limit (`429`). 15s per-call timeout. |
| **Super Admin Panel** | **API** (always) | None (`Api:BaseUrl`) | `Controllers/SuperAdmin/AdminPanel/AdminPanelController.cs` (`api/v1/admin`) | `WayPlot.Api.Platform.ApiPlatformAdminService` | `IPlatformAdminService` | Super Admin only. Desktop never holds a Master connection string. |
| **Parcels & Owners** | **API (ON)** | `Api:UseParcelApi = true` | `Controllers/Shared/DataCollection/ParcelsController.cs` (`api/v1/parcels`) | `WayPlot.Api.DataCollection.ApiParcelService` | `IParcelService` | All presenters (`ParcelMap`, `Contacts`, `PipelineSummary`, `Commissions`, `Campaigns`, `TeamAdmin`, `Pipeline`) now resolve `IParcelService` (zero concrete `ParcelService` bypasses). |
| **Parcel Photos** | **API (ON)** | `Api:UseParcelPhotosApi = true` | `Controllers/Shared/DataCollection/ParcelPhotosController.cs` (`api/v1/parcel-photos`) | `WayPlot.Api.DataCollection.ApiParcelPhotoService` | `IParcelPhotoService` | Used by `ParcelMapPresenter`. |
| **Contacts** | **API (ON)** | `Api:UseContactsApi = true` | `Controllers/Shared/DataCollection/ContactsController.cs` (`api/v1/contacts`) | `WayPlot.Api.DataCollection.ApiContactService` | `IContactService` | Used by `ContactsPresenter`, `ParcelMapPresenter`, `TeamAdminPresenter`. |
| **Leads** | **API (ON)** | `Api:UseLeadsApi = true` | `Controllers/Shared/MainTransaction/LeadsController.cs` (`api/v1/leads`) | `WayPlot.Api.MainTransaction.ApiLeadService` | `ILeadService` | Used by `ParcelMap`, `Contacts`, `PipelineSummary`, `TeamAdmin`, `Pipeline`. |
| **Pipeline Config & Scoring Rules** | **API (ON)** | `Api:UsePipelineApi = true` | `Controllers/Admin/MainTransaction/PipelineConfigController.cs` (`api/v1/pipeline/config`) | `ApiPipelineConfigService`, `ApiLeadScoringRulesService` | `IPipelineConfigService`, `ILeadScoringRulesService` | `ApiPipelineConfigService.SaveAsync` invalidates local `IPipelineStageProvider` on success. |
| **Interactions** | **API (ON)** | `Api:UseInteractionsApi = true` | `Controllers/Shared/MainTransaction/InteractionsController.cs` (`api/v1/interactions`) | `WayPlot.Api.MainTransaction.ApiInteractionService` | `IInteractionService` | Used by `ParcelMapPresenter` and `PipelinePresenter`. |
| **Service Cases** | **API (ON)** | `Api:UseServiceCasesApi = true` | `Controllers/Shared/MainTransaction/ServiceCasesController.cs` (`api/v1/service-cases`) | `WayPlot.Api.MainTransaction.ApiServiceCaseService` | `IServiceCaseService` | Used by `Contacts`, `PipelineSummary`, `AdminReview`, `Pipeline`. |
| **Deals & Payments** | **API (ON)** | `Api:UseDealsApi = true` | `Controllers/Shared/DealsPayments/DealsController.cs` (`api/v1/deals`) | `WayPlot.Api.DealsPayments.ApiDealService` | `IDealService` | Used by `Deals`, `ParcelMap`, `Contacts`, `AdminReview`, and `LoginForm` refresh. |
| **Commissions & Referral Bonuses** | **API (ON)** | `Api:UseCommissionsApi = true` | `Controllers/Shared/DealsPayments/CommissionsController.cs` (`api/v1/commissions`) | `WayPlot.Api.DealsPayments.ApiCommissionService` | `ICommissionService` | Used by `CommissionsPresenter` and `AdminReviewPresenter`. |
| **Landowner Payouts** | **API (ON)** | `Api:UsePayoutsApi = true` | `Controllers/Admin/DealsPayments/LandownerPayoutsController.cs` (`api/v1/landowner-payouts`) | `WayPlot.Api.DealsPayments.ApiLandownerPayoutService` | `ILandownerPayoutService` | Used by `DealsPresenter`. |
| **Documents** | **API (ON)** | `Api:UseDocumentsApi = true` | `Controllers/Shared/DealsPayments/DocumentsController.cs` (`api/v1/documents`) | `WayPlot.Api.DealsPayments.ApiDocumentService` | `IDocumentService` | Used by `ParcelMap`, `Contacts`, `Deals` via `DocumentsDialog`. |
| **Team / Staff & Branches** | **API (ON)** | `Api:UseStaffApi = true` | `Controllers/Shared/Admin/StaffController.cs` (`api/v1/staff`) | `WayPlot.Api.Admin.ApiStaffService` | `IStaffService` | Used by `TeamAdmin`, `Contacts`, `PipelineSummary`, `Commissions`, `AdminReview`. |
| **Company Profile** | **API (ON)** | `Api:UseCompanyProfileApi = true` | `Controllers/Shared/Admin/CompanyProfileController.cs` (`api/v1/company-profile`) | `WayPlot.Api.Admin.ApiCompanyProfileService` | `ICompanyProfileService` | Used by `AccountDialog` (`Program.cs`), `TeamAdmin`, `Commissions`. |
| **Business Intelligence & My Performance** | **API (ON)** | `Api:UseBusinessIntelligenceApi = true` | `Controllers/Shared/BusinessIntelligence/BusinessIntelligenceController.cs` (`api/v1/business-intelligence`) | `WayPlot.Api.BusinessIntelligence.ApiBusinessIntelligenceService` | `IBusinessIntelligenceService` | Used by `BusinessIntelligenceView` (Admin/BM and Agent Personal scope). |
| **Actions (Inbox, Rules, Reminders)** | **API (ON)** | `Api:UseActionsApi = true` | `Controllers/Shared/Actions/ActionsController.cs` (`api/v1/actions`) | `ApiActionInboxService`, `ApiActionRulesService`, `ApiMessageService` | `IActionInboxService`, `IActionRulesService`, `IMessageService` | Used by `ActionInboxPresenter` and `MainShell` reminder bell. |
| **Campaigns & Message Logs** | **API (ON)** | `Api:UseCampaignsApi = true` | `Controllers/Shared/Campaigns/CampaignsController.cs` (`api/v1/campaigns`) | `WayPlot.Api.Campaigns.ApiCampaignService` | `ICampaignService` | Used by `Campaigns`, `ParcelMap` (parcel promo log), `Contacts` (contact promo log). |
| **Branches & Commission Splits (Tier C)** | **API (ON)** | `Api:UseBranchesApi = true` | `Controllers/Shared/Branching/BranchesController.cs` (`api/v1/branches`) | `WayPlot.Api.Branching.ApiBranchService` | `IBranchService` | Tier C only. Used by `BranchesPresenter` (`BranchesView`). |

---

## 3. Remaining Direct-DB Paths on Desktop (Intentional / Out of Flag Scope)

Even with all 16 `Api:Use*Api` switches enabled, three desktop-only paths still access the tenant database directly through `ITenantUnitOfWorkFactory` / `ITenantDbContextFactory`:

1. **Contact CSV Import (`ContactImportService`):** Injected into `ContactsPresenter` (`AppModules.cs`) for the **Import CSV** dialog. No `IContactImportService` or HTTP import endpoint exists yet.
2. **Pipeline Stage Display Cache (`ConfiguredPipelineStageProvider`):** Implements `IPipelineStageProvider` on the desktop to supply synchronous stage display names/ordering (`ContactsPresenter`, `DealsPresenter`, `AdminReviewPresenter`). Reads the tenant `Settings` table directly; `ApiPipelineConfigService.SaveAsync` invalidates its local cache on save and `ContactsPresenter.LoadAsync` calls `EnsureLoadedAsync()`.
3. **Post-login Session Startup & Dev Seeding (`SessionStarter`, `TenantSeeder`):** `LoginForm` calls `SessionStarter.StartAsync` (which verifies/creates the tenant `Staff` row and resolves `BranchId` for `SessionContext` / `TenantSession`) and `TenantSeeder.SeedAsync` (Development demo seeding). Super Admin logins skip both and never open a tenant database.

---

## 4. API-Down / Outage Behavior (Decided Policy)

When the `Api:Use*Api` flags are `true`, the desktop app does **not** silently fall back to direct database access if `WayPlot.api` is down or unreachable. Every call fails cleanly, changes no data, and displays a short non-sensitive message:

| Failure Condition | Transport Component | User-Facing Message |
|---|---|---|
| Network refused / DNS failure / 15s timeout / HTTP `502`, `503`, `504` | `ApiCall` (all 20 `Api*Service` clients) | `Could not reach the server. Check the connection and try again.` |
| HTTP `401 Unauthorized` (expired/invalid bearer token or deactivated staff) | `ApiCall` | `Your session expired. Sign in again.` |
| HTTP `403 Forbidden` (role refused by controller `[Authorize]`) | `ApiCall` | `You do not have permission to do that.` |
| HTTP `500` or malformed/non-envelope JSON | `ApiCall` | `Something went wrong. Try again.` |
| Login network error or 15s timeout | `AuthClient.LoginAsync` + `LoginForm` | `Cannot reach the server. Try again.` |
| Add staff user (`POST /api/v1/auth/users`) offline or 15s timeout | `AuthClient.CreateStaffAccountAsync` | `Could not reach the server. Start the API and try again.` |
| Registration plans/submit offline, 15s timeout, or non-2xx | `RegistrationClient` | `Could not reach the server. Check the connection and try again.` |
| Registration rate-limited (HTTP `429`) | `RegistrationClient.SubmitAsync` | `Too many registration requests. Wait a few minutes and try again.` |

**Temporary local fallback:** If a developer needs to run a module directly against LocalDB without `WayPlot.api`, set the desired `Api:Use*Api` key(s) to `false` in `WayPlot/appsettings.json` (or override via environment variable `Api__Use<Module>Api=false`). Authentication (`AuthClient`), business registration (`RegistrationClient`), and the Super Admin **Admin Panel** (`ApiPlatformAdminService`) always require `WayPlot.api`.
