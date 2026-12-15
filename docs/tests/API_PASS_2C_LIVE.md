# API Pass 2c — Live Verification Checklist (Team, Staff, Reassignment, Admin Review, Company Profile)

Verifies that **Team / Staff & branches** (`Api:UseStaffApi`), **Company profile** (`Api:UseCompanyProfileApi`), **Team reassignment** (with `Api:UseLeadsApi`, `Api:UseContactsApi`, `Api:UseParcelApi`), and **Admin Review** (with `Api:UseDealsApi`, `Api:UseCommissionsApi`, `Api:UseServiceCasesApi`, `Api:UseStaffApi`) route through `WayPlot.api` when their flags are enabled, and fail cleanly when the API is stopped.

## Prerequisites

- Leave all flags `false` in `WayPlot\appsettings.json` (override with environment variables in PowerShell).
- Use two PowerShell terminals from the repository root (`c:\Users\gabny\source\repos\wayplot`).
- Demo accounts (from `MasterSeeder`): Tenant Admin `admin.b` (Tier B) or `admin.c` (Tier C, with branches), Agent `ana.b`, password `Demo#2026`.

## 1. Start the API first, then start WayPlot with the Phase 2c flags

1. In **Terminal 1**, start `WayPlot.api` (`http://localhost:5039`):
   ```powershell
   dotnet run --project WayPlot.api\WayPlot.api.csproj
   ```
2. In **Terminal 2**, enable the Phase 2c flags (plus the composed Team/Admin Review flags) and start `WayPlot`:
   ```powershell
   $env:Api__UseStaffApi = "true"
   $env:Api__UseCompanyProfileApi = "true"
   $env:Api__UseParcelApi = "true"
   $env:Api__UseContactsApi = "true"
   $env:Api__UseLeadsApi = "true"
   $env:Api__UseServiceCasesApi = "true"
   $env:Api__UseDealsApi = "true"
   $env:Api__UseCommissionsApi = "true"
   dotnet run --project WayPlot\WayPlot.csproj
   ```
3. Sign in as Tenant Admin (`admin.c` / `Demo#2026` to also exercise Tier C branches, or `admin.b` / `Demo#2026`).

## 2. Check Team, staff, branches, and reassignment

- [ ] Open **Team**. Confirm the staff table loads (`GET /api/v1/staff`), branches load on Tier C (`GET /api/v1/staff/branches`), and reassignment dropdowns load (`GET /api/v1/parcels/agents`, `GET /api/v1/leads`, `POST /api/v1/contacts/search`, `GET /api/v1/parcels`).
- [ ] Preview **Reassign all from Agent** (`POST /api/v1/leads/reassign-all/preview`) or reassign a single test parcel (`POST /api/v1/parcels/{id}/reassign`) / lead (`POST /api/v1/leads/{id}/reassign`) and confirm Terminal 1 logs the request.
- [ ] Click **Company profile** (either from **Team** or from your user name in the top bar). Confirm the company profile loads (`GET /api/v1/company-profile`) and saving a valid edit hits `PUT /api/v1/company-profile`.

## 3. Check Admin Review

- [ ] Open **Review**. Confirm closed requests, pending payments (`GET /api/v1/deals/admin-review-queue`), unpaid payouts (`GET /api/v1/commissions`), open complaints (`GET /api/v1/service-cases/open-complaints`), and archived cases (`GET /api/v1/service-cases/archived`) all load cleanly.
- [ ] On an open complaint, click **Assign** (or open the assignment picker) and confirm eligible staff load via `GET /api/v1/staff`.

## 4. Role scope check

- [ ] Sign out and sign in as Agent `ana.b` / `Demo#2026`.
- [ ] Confirm **Team** and **Review** tabs are hidden.
- [ ] Click your user name in the top bar to open **Account** / **Company profile**: confirm the letterhead loads read-only (`GET /api/v1/company-profile`) with editing disabled.
- [ ] Sign out and sign in as Tenant Admin (`admin.c` or `admin.b`) before the proof step.

## 5. Proof step — Stop the API and verify failure

1. Leave `WayPlot` running and stop `WayPlot.api` in **Terminal 1** (`Ctrl+C`).
2. [ ] In **Team**, click **Refresh** (or re-open **Team**). Confirm loading fails with `Could not reach the server. Check the connection and try again.` (proving `IStaffService` goes through the API).
3. [ ] Open **Account** / **Company profile** from the top bar. Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `ICompanyProfileService` goes through the API).
4. [ ] Open **Review** and refresh. Confirm it fails with `Could not reach the server. Check the connection and try again.`

## Cleanup

In **Terminal 2**, clear the environment overrides when returning to default direct-DB mode:
```powershell
Remove-Item Env:Api__UseStaffApi, Env:Api__UseCompanyProfileApi, Env:Api__UseParcelApi, Env:Api__UseContactsApi, Env:Api__UseLeadsApi, Env:Api__UseServiceCasesApi, Env:Api__UseDealsApi, Env:Api__UseCommissionsApi
```
