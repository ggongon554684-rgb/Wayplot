# Manual Live Verification Checklist — Run API-ON (All 16 API Switches Enabled)

**Branch:** `copilot/api-switches-on`
**Config:** All 16 `Api:Use*Api` keys set to `true` in `WayPlot/appsettings.json` (`Api:BaseUrl = http://localhost:5039`).
**Scope:** Module-by-module live verification with `WayPlot.api` running, plus API-down outage verification.

> **Prerequisite:** Before running these live checks, apply the latest Master and Tenant migrations (including Run 3NF scripts `docs/sql/master_3nf.sql` and `docs/sql/tenant_3nf.sql`, or start `WayPlot.api` in Development so `MasterSeeder` and `TenantMigrator` bring LocalDB up to date).

---

## 1. Automated checks (verified in build/test)

- `WayPlot/appsettings.json` has valid `Api:BaseUrl` and all 16 `Api:Use*Api` flags set to `true`.
- `AppModules.Build(...)` constructs all 12 desktop modules from `I*Service` interfaces with zero concrete `ParcelService` dependencies.
- `ApiPipelineConfigService.SaveAsync` invalidates local `IPipelineStageProvider` on save.
- `ApiCall`, `AuthClient`, and `RegistrationClient` map network errors, timeouts, `401`, `403`, `429`, `500`, `502`, `503`, and `504` to clean non-sensitive failures.
- `WayPlot.api` request-scoped DI (`AddWayPlotTenantApi`, `ValidateScopes = true`) resolves all 20 `I*Service` interfaces cleanly.

---

## 2. Live startup & sign-in checks (unverified — run manually)

- [ ] Start `WayPlot.api` (`dotnet run --project WayPlot.api\WayPlot.api.csproj`) and confirm it listens on `http://localhost:5039` with no startup or migration errors.
- [ ] Start `WayPlot` desktop (`dotnet run --project WayPlot\WayPlot.csproj`) without overriding any `Api__Use*Api` environment variables.
- [ ] Confirm `POST /api/v1/auth/login` runs on sign-in as `admin.a` (Tier A), and `POST /api/v1/deals/refresh-statuses` fires in API logs right after login (`UseDealsApi = true`).

---

## 3. Module-by-module live pass (confirm API request logs on every screen)

### Data Collection (`UseParcelApi`, `UseParcelPhotosApi`, `UseContactsApi`)
- [ ] **Parcel map** (`admin.a` / `ana.a`): parcels load via `GET /api/v1/parcels`; select a parcel and confirm photos load via `GET /api/v1/parcel-photos/parcels/{id}`, upload/view/remove a photo, and open parcel **Documents** (`GET /api/v1/documents/parcels/{id}`).
- [ ] **Parcel map -> Attach lead**: contact picker searches via `GET /api/v1/contacts`.
- [ ] **Contacts**: list loads via `POST /api/v1/contacts/search`; capture or edit a contact (`POST/PUT /api/v1/contacts`); open **Add lead** and confirm the parcel picker loads via `GET /api/v1/parcels` (confirming the former concrete `ParcelService` bypass is gone).
- [ ] Note: **Import CSV** still uses direct local DB (`ContactImportService`) — confirm it still imports cleanly when LocalDB is reachable.

### Main Transaction (`UseLeadsApi`, `UsePipelineApi`, `UseInteractionsApi`, `UseServiceCasesApi`)
- [ ] **Pipeline summary**: board loads via `POST /api/v1/leads/board`; parcel filter loads via `GET /api/v1/parcels` (no bypass); staff filter loads via `GET /api/v1/staff`.
- [ ] **Pipeline summary -> Configure stages** (`admin.a`): save a stage rename (`PUT /api/v1/pipeline/config`), then open **Contacts** and **Deals & payments** and confirm the renamed stage appears immediately (verifying `IPipelineStageProvider` cache invalidation).
- [ ] **Pipeline summary -> Scoring rules** (`admin.b`, Tier B): open and save (`GET/PUT /api/v1/pipeline/config/scoring-rules`).
- [ ] **Parcel map -> Log interaction**: log a call/note (`POST /api/v1/interactions`) and confirm timeline updates (`GET /api/v1/leads/{id}/timeline`).
- [ ] **Contacts / Pipeline summary / Review -> ServiceCases**: record an inquiry/complaint (`POST /api/v1/service-cases`) and review/resolve as `admin.a`.

### Deals, Payments, Commissions, Payouts & Documents (`UseDealsApi`, `UseCommissionsApi`, `UsePayoutsApi`, `UseDocumentsApi`)
- [ ] **Deals & payments** (`admin.a`): list loads via `GET /api/v1/deals`; open a deal's payments, **Landowner payouts** (`GET /api/v1/landowner-payouts/deals/{id}`), and **Documents** (`GET /api/v1/documents/deals/{id}`).
- [ ] **Commissions** (`admin.a`): list loads via `GET /api/v1/commissions`; open **Commission rules** and confirm agent/parcel override choices load via `GET /api/v1/staff` and `GET /api/v1/parcels` (no bypass).

### Team, Company Profile & Admin Review (`UseStaffApi`, `UseCompanyProfileApi`)
- [ ] **Team** (`admin.a` / `admin.c`): staff and branches load via `GET /api/v1/staff` and `GET /api/v1/staff/branches`; **Reassign records** loads leads/contacts/parcels through the API.
- [ ] **Account -> Company profile** (top bar) and **Team -> Company profile**: load and save via `GET/PUT /api/v1/company-profile`; confirm Agents see read-only letterhead.
- [ ] **Review** (`admin.a`): queue loads via `GET /api/v1/deals/admin-review-queue`, `GET /api/v1/commissions`, `GET /api/v1/service-cases/open-complaints`, and `GET /api/v1/staff`.

### Business Intelligence, Actions & Campaigns (`UseBusinessIntelligenceApi`, `UseActionsApi`, `UseCampaignsApi`)
- [ ] **Business intelligence** (`admin.b`, Tier B) and **My performance** (`ana.b`): dashboard loads via `POST /api/v1/business-intelligence/load`; confirm KPI drilldown, enlarged charts, custom date range, and **Create campaign from this** work end-to-end.
- [ ] **Actions & top-bar reminder bell** (`admin.b` / `ana.b`): bell and inbox load via `GET /api/v1/actions/inbox`; dismiss/undo (`POST /api/v1/actions/inbox/dismiss`, `/restore`), edit rules (`PUT /api/v1/actions/rules`), and prepare/mark a payment reminder (`POST /api/v1/actions/payment-reminders/*`).
- [ ] **Campaigns** (`admin.b` / `ana.b`): list loads via `GET /api/v1/campaigns`; create draft, save audience, submit, approve, export CSV, mark sent, and delete with reason; confirm parcel/contact message logs load via `/api/v1/campaigns/*`.

### Public Registration & Super Admin (`always API`)
- [ ] From `LoginForm`, open **Register your business**, confirm plans load via `GET /api/v1/registrations/plans`, and submit a registration.
- [ ] Sign in as `superadmin`, confirm **Admin Panel** loads overview, registrations, tenants/subscriptions, and plans via `/api/v1/admin/*`, and confirm no tenant tabs appear.

---

## 4. API-down / outage verification (proof step — unverified, run manually)

- [ ] While signed in as `admin.b` (or `admin.a`), **stop `WayPlot.api`**.
- [ ] Refresh **Parcel map**, **Contacts**, **Pipeline summary**, **Deals & payments**, **Commissions**, **Business intelligence**, **Actions**, **Campaigns**, **Team**, and **Review**.
- [ ] Confirm **every** screen stays responsive (no crash, no unhandled exception dialog) and displays `Could not reach the server. Check the connection and try again.` — proving no silent direct-DB fallback occurred.
- [ ] Open top-bar **Account -> Edit company profile** while API is stopped and confirm the dialog shows `Could not reach the server. Check the connection and try again.`
- [ ] Sign out and attempt to sign in while `WayPlot.api` is stopped; confirm `LoginForm` shows `Cannot reach the server. Try again.` within 15 seconds (re-enabling **Sign in** cleanly).
- [ ] Open **Register your business** while `WayPlot.api` is stopped; confirm it displays `Could not reach the server. Check the connection and try again.` and reveals the reload button.
- [ ] Restart `WayPlot.api`, sign in again, and confirm screens recover cleanly.
