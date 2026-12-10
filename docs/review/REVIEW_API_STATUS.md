# WayPlot — API Conversion Status & Controller Layout Review

**Audit date:** 2026-12-10
**Scope:** Read-only audit of `WayPlot/Program.cs`, `WayPlot/appsettings.json`, `WayPlot/AppModules.cs`, `WayPlot/Api*.cs`, `WayPlot/AuthClient.cs`, `WayPlot/LoginForm.cs`, `WayPlot.infrastructure/TenantClientExtensions.cs`, `WayPlot.infrastructure/Tenancy/TenantApiExtensions.cs`, `WayPlot.api/Program.cs`, and `WayPlot.api/Controllers/`. No app or API was started and no database was accessed.

---

## 1. Current API Transport Pattern (Passes A & B)

Both completed passes follow one consistent pattern:
- **Domain contract:** Interface in `WayPlot.domain/Services/...` (e.g., `IParcelService`, `IContactService`) implemented by the existing domain service.
- **API host (`WayPlot.api`):** Request-scoped tenant graph registered in `TenantApiExtensions.AddWayPlotTenantApi()`. `JwtSetup` validates bearer tokens (`sub`, `name`, `tenant_id`, `tier`, `role`); `TenantResolutionMiddleware` resolves the tenant database connection and populates `ApiCurrentUser` and `TenantRequestState` per request. Thin controllers return `ServiceResultEnvelope<T>` (HTTP 200 for domain outcomes).
- **Desktop client (`WayPlot`):** One shared transport helper `WayPlot/ApiCall.cs` sends bearer-authenticated JSON requests (`ApiJson.Options`, 15s timeout) and unwraps `ServiceResultEnvelope<T>`. Each converted module registers both its in-process service and its `Api*Service` client in `WayPlot/Program.cs`, toggled by `Api:Use<Module>Api` (default `false` in `WayPlot/appsettings.json`).

---

## 2. Module-by-Module API vs. Direct-DB Status

| Module / Capability | Path Today | Feature Flag (`appsettings.json`) | API Controller Path & Base Route | Desktop Client Class | Domain Interface / Service(s) | Notes & Remaining Direct-DB Gaps |
|---|---|---|---|---|---|---|
| **Auth (Sign-in & Add User)** | **API** (always) | None (always via `Api:BaseUrl`) | `WayPlot.api/Controllers/AuthController.cs` (`api/v1/auth`) | `WayPlot.AuthClient` | ASP.NET Identity `UserManager<AppUser>` + `MasterDbContext` | Sign-in (`POST /login`) and adding staff logins (`POST /users`) always go through `WayPlot.api`. However, `LoginForm` still runs `SessionStarter`, `TenantSeeder`, and `DealService.RefreshDealStatusesAsync` directly against the tenant DB after login. |
| **Parcels & Owners** *(Pass A)* | **API (flagged, partial consumers)** | `Api:UseParcelApi` (default `false`) | `WayPlot.api/Controllers/Shared/ParcelsController.cs` (`api/v1/parcels`) | `WayPlot.ApiParcelService` | `IParcelService` / `ParcelService` | `ParcelMapPresenter` resolves `IParcelService`. **Gap:** 5 other presenters in `AppModules.cs` still inject concrete `ParcelService` directly (`ContactsPresenter`, `PipelineSummaryPresenter`, `CommissionsPresenter`, `CampaignsPresenter`, `TeamAdminPresenter`), bypassing `Api:UseParcelApi`. |
| **Contacts** *(Pass B)* | **API (flagged)** | `Api:UseContactsApi` (default `false`) | `WayPlot.api/Controllers/Shared/ContactsController.cs` (`api/v1/contacts`) | `WayPlot.ApiContactService` | `IContactService` / `ContactService` | Wired to `IContactService` in `ContactsPresenter`, `ParcelMapPresenter`, and `TeamAdminPresenter`. |
| **Contact CSV Import** | **Direct DB** | None | None | None | `ContactImportService` (no interface) | Injected directly into `ContactsPresenter` (`AppModules.cs:58`). |
| **Parcel Photos** *(Phase 2e)* | **Direct DB** | None | None | None | `ParcelPhotoService` (no interface) | Injected directly into `ParcelMapPresenter` (`AppModules.cs:38`). |
| **Leads** *(Phase 2a)* | **Direct DB** | None | None | None | `LeadService` (no interface) | Injected directly into `ParcelMapPresenter`, `ContactsPresenter`, `PipelineSummaryPresenter`, `TeamAdminPresenter` (and legacy `PipelinePresenter`). |
| **Pipeline Config & Scoring Rules** *(Phase 2a)* | **Direct DB** | None | None | None | `PipelineConfigService`, `LeadScoringRulesService`, `ConfiguredPipelineStageProvider` | Injected directly into `PipelineSummaryPresenter`; `IPipelineStageProvider` reads tenant `Settings` directly via `ITenantUnitOfWorkFactory`. |
| **Interactions** *(Phase 2a)* | **Direct DB** | None | None | None | `InteractionService` (no interface) | Injected directly into `ParcelMapPresenter` (`AppModules.cs:37`). |
| **Service Cases** *(Phase 2a)* | **Direct DB** | None | None | None | `ServiceCaseService` (no interface) | Injected directly into `ContactsPresenter`, `PipelineSummaryPresenter`, `AdminReviewPresenter`. |
| **Deals & Payments** *(Phase 2b)* | **Direct DB** | None | None | None | `DealService` (no interface) | Injected directly into `ParcelMapPresenter`, `ContactsPresenter`, `DealsPresenter`, `AdminReviewPresenter`, and `LoginForm`. |
| **Commissions & Referral Bonuses** *(Phase 2b)* | **Direct DB** | None | None | None | `CommissionService` (no interface) | Injected directly into `CommissionsPresenter`, `AdminReviewPresenter`. |
| **Landowner Payouts** *(Phase 2b)* | **Direct DB** | None | None | None | `LandownerPayoutService` (no interface) | Injected directly into `DealsPresenter` (`AppModules.cs:104`). |
| **Documents** *(Phase 2b)* | **Direct DB** | None | None | None | `DocumentService` (no interface) | Injected directly into `ParcelMapPresenter`, `ContactsPresenter`, `DealsPresenter`. |
| **Team / Staff & Branches** *(Phase 2c)* | **Mixed** (Add User = API; Staff/Reassign = Direct DB) | None (Add User always API) | `AuthController.cs` (`POST api/v1/auth/users`) only | `AuthClient.CreateStaffAccountAsync` only | `StaffService` (no interface); reassignment uses `LeadService` & `ParcelService`; contacts list uses `IContactService` | Staff listing, deactivation, reactivation, branch changes (`StaffService`), and lead/contact/parcel reassignment still hit the tenant DB directly. |
| **Admin Review** *(Phase 2c)* | **Direct DB** | None | None | None | Orchestrated in `AdminReviewPresenter` via `DealService`, `CommissionService`, `ServiceCaseService`, `StaffService` | All review queue reads and actions hit the tenant DB directly. |
| **Company Profile** *(Phase 2c)* | **Direct DB** | None | None | None | `CompanyProfileService` (no interface) | Used directly in `Program.cs` (`AccountDialog`), `TeamAdminPresenter`, and `CommissionsPresenter`. |
| **Business Intelligence & My Performance** *(Phase 2d)* | **Direct DB** | None | None | None | `BusinessIntelligenceService`, `IBusinessIntelligenceQueries` / `BusinessIntelligenceQueries` | Used by both `intelligence` (Tenant Admin / Branch Manager) and `my-performance` (Agent) screens (`AppModules.cs:134-161`). |
| **Actions / Reminder Inbox & Rules** *(Phase 2d)* | **Direct DB** | None | None | None | `ActionInboxService`, `ActionRulesService`, `MessageService` (no interfaces) | Used by `ActionInboxPresenter` (`AppModules.cs:168-172`) and `MainShell`'s top-bar reminder bell (`Program.cs:65`). |
| **Campaigns & Message Logs** *(Phase 2d)* | **Direct DB** | None | None | None | `CampaignService`, `MessageService` (no interfaces) | Used by `CampaignsPresenter`, `ParcelMapPresenter` (parcel promo log), `ContactsPresenter` (contact promo log), and `ActionInboxPresenter`. |
| **Session Startup & Seeding** | **Direct DB** | None | None | None | `SessionStarter`, `TenantSeeder` | Desktop sign-in (`LoginForm.cs:126-135`) opens the tenant DB directly to upsert the `Staff` row and run demo seeding. |

### Current API registration summary (`TenantApiExtensions.cs`)
- Registered in `WayPlot.api`: `ParcelService`/`IParcelService`, `ContactService`/`IContactService`, `ConfiguredPipelineStageProvider`/`IPipelineStageProvider`, `TenantAccessPolicy`, `ITenantFeatures`, `DomainEventDispatcher`, `TenantMigrator`.
- Not yet registered in `WayPlot.api`: all other domain services (`ContactImportService`, `LeadService`, `InteractionService`, `ServiceCaseService`, `PipelineConfigService`, `LeadScoringRulesService`, `DealService`, `CommissionService`, `LandownerPayoutService`, `DocumentService`, `StaffService`, `CompanyProfileService`, `BusinessIntelligenceService`, `BusinessIntelligenceQueries`, `ActionInboxService`, `ActionRulesService`, `CampaignService`, `MessageService`, `ParcelPhotoService`).

---

## 3. Current Controller Layout vs. Target `Controllers/<Role>/<Module>`

### Current folder layout (`WayPlot.api/Controllers/`)

```text
WayPlot.api/Controllers/
├── AuthController.cs                 (root — no role/module folder)
└── Shared/
    ├── ContactsController.cs         (no <Module> subfolder; class-level [Authorize] only)
    └── ParcelsController.cs          (no <Module> subfolder; class-level [Authorize] only)
```

### Gaps against target `Controllers/<Role>/<Module>` (`Admin`, `Staff`, `Shared`)

1. **Missing `<Module>` subfolders under `Shared/`:**
   - `ContactsController.cs` is at `Controllers/Shared/ContactsController.cs` instead of `Controllers/Shared/Contacts/ContactsController.cs`.
   - `ParcelsController.cs` is at `Controllers/Shared/ParcelsController.cs` instead of `Controllers/Shared/Parcels/ParcelsController.cs`.
2. **Root-level controller:**
   - `AuthController.cs` lives directly in `Controllers/` instead of `Controllers/Shared/Auth/AuthController.cs` (note: `POST api/v1/auth/users` is Tenant Admin-only while `POST api/v1/auth/login` is anonymous/shared).
3. **Missing `Admin/` and `Staff/` role folders:**
   - Neither `WayPlot.api/Controllers/Admin/` nor `WayPlot.api/Controllers/Staff/` exists yet (mirroring `WayPlot/Presenters/Admin/` and `WayPlot/Presenters/Staff/`).
4. **JWT role enforcement at controller boundary:**
   - Both `ParcelsController` and `ContactsController` carry only `[Authorize]` without explicit role restrictions (such as `[Authorize(Roles = ...)]`) and rely solely on `TenantAccessPolicy` inside the domain service. Phase 2 requires JWT role attributes on controllers (plus tests verifying that controllers refuse wrong roles) while keeping fine-grained scope/mutation rules inside domain services.
5. **Alignment with desktop presenter folders (`WayPlot/Presenters/`):**
   - Desktop presenters already use the three role buckets:
     - `Presenters/Admin/`: `AdminReview`, `BusinessIntelligence`, `Campaigns`, `Team`
     - `Presenters/Staff/`: `ActionInbox`
     - `Presenters/Shared/`: `Commissions`, `Contacts`, `Deals`, `Parcels`, `Pipeline`

### Target controller map for Phase 2 (`WayPlot.api/Controllers/<Role>/<Module>/`)

| Phase 2 Pass | Target Controller Path | Role Bucket | Intended Roles (JWT `[Authorize(Roles = ...)]` + `TenantAccessPolicy`) |
|---|---|---|---|
| Existing (relocate if standardized) | `Controllers/Shared/Auth/AuthController.cs` | `Shared` | Anonymous (`login`), Tenant Admin (`users`) |
| Existing Pass A (relocate if standardized) | `Controllers/Shared/Parcels/ParcelsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` (Admin-only mutations enforced in service / endpoint) |
| Existing Pass B (relocate if standardized) | `Controllers/Shared/Contacts/ContactsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` (+ `ContactImportController` or import endpoints) |
| **2a** | `Controllers/Shared/Leads/LeadsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` |
| **2a** | `Controllers/Shared/Pipeline/PipelineController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` (config/scoring edits `TenantAdmin`) |
| **2a** | `Controllers/Shared/Interactions/InteractionsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` |
| **2a** | `Controllers/Shared/ServiceCases/ServiceCasesController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` |
| **2b** | `Controllers/Shared/Deals/DealsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` (contact deal summaries used by Agent; Deals screen Admin/BM) |
| **2b** | `Controllers/Shared/Commissions/CommissionsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` |
| **2b** | `Controllers/Shared/Payouts/LandownerPayoutsController.cs` | `Shared` (or `Admin`) | `TenantAdmin,BranchManager` (mutations `TenantAdmin`) |
| **2b** | `Controllers/Shared/Documents/DocumentsController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` |
| **2c** | `Controllers/Admin/Team/StaffController.cs` | `Admin` | `TenantAdmin,BranchManager` (reads) / `TenantAdmin` (mutations) |
| **2c** | `Controllers/Admin/Team/CompanyProfileController.cs` | `Admin` / `Shared` | `TenantAdmin,BranchManager,Agent` (read letterhead) / `TenantAdmin` (save) |
| **2c** | `Controllers/Admin/AdminReview/AdminReviewController.cs` | `Admin` | `TenantAdmin` |
| **2d** | `Controllers/Shared/BusinessIntelligence/BusinessIntelligenceController.cs` | `Shared` *(used by Admin/BM dashboard & Agent My Performance)* | `TenantAdmin,BranchManager,Agent` |
| **2d** | `Controllers/Staff/ActionInbox/ActionsController.cs` | `Staff` *(or `Shared` — visible to Admin, BM, Agent)* | `TenantAdmin,BranchManager,Agent` |
| **2d** | `Controllers/Shared/Campaigns/CampaignsController.cs` | `Shared` *(or `Admin` — visible to Admin, BM, Agent)* | `TenantAdmin,BranchManager,Agent` |
| **2e** | `Controllers/Shared/Parcels/ParcelPhotosController.cs` | `Shared` | `TenantAdmin,BranchManager,Agent` |

> **Design note for Phase 2 role folders:** Notice that `BusinessIntelligence` (`my-performance`), `Campaigns`, and `Actions` are all accessible to `Agent`, `BranchManager`, and `TenantAdmin` in `AppModules.cs` (even though `BusinessIntelligencePresenter` and `CampaignsPresenter` live under `Presenters/Admin/` and `ActionInboxPresenter` lives under `Presenters/Staff/`). Only `AdminReview` and mutating `Team`/`Staff` operations are strictly `TenantAdmin`-only, and `SuperAdmin` is refused all tenant controllers.
