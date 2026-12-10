# API Pass 2a — Live Verification Checklist (Leads, Pipeline, Interactions, ServiceCases)

Verifies that **Leads** (`Api:UseLeadsApi`), **Pipeline config & scoring rules** (`Api:UsePipelineApi`), **Interactions** (`Api:UseInteractionsApi`), and **ServiceCases** (`Api:UseServiceCasesApi`) route through `WayPlot.api` when their flags are enabled, and fail cleanly when the API is stopped.

## Prerequisites

- Leave all flags `false` in `WayPlot\appsettings.json` (override with environment variables in PowerShell).
- Use two PowerShell terminals from the repository root (`c:\Users\gabny\source\repos\wayplot`).
- Demo accounts (from `MasterSeeder`): Tenant Admin `admin.b` (Tier B, so scoring rules are enabled), Agent `ana.b`, Branch Manager `mgr.mandaluyong.c` (Tier C), password `Demo#2026`.

## 1. Start the API first, then start WayPlot with the Phase 2a flags

1. In **Terminal 1**, start `WayPlot.api` (`http://localhost:5039`):
   ```powershell
   dotnet run --project WayPlot.api\WayPlot.api.csproj
   ```
2. In **Terminal 2**, enable the Phase 2a API flags and start `WayPlot`:
   ```powershell
   $env:Api__UseLeadsApi = "true"
   $env:Api__UsePipelineApi = "true"
   $env:Api__UseInteractionsApi = "true"
   $env:Api__UseServiceCasesApi = "true"
   dotnet run --project WayPlot\WayPlot.csproj
   ```
3. Sign in as Tenant Admin (`admin.b` / `Demo#2026`).

## 2. Check Pipeline summary, stage configuration, and scoring rules

- [ ] Open **Pipeline summary**. Confirm stage cards and lead counts load cleanly (`POST /api/v1/leads/board` logged in Terminal 1).
- [ ] Click **Configure stages**. Confirm the current stages load (`GET /api/v1/pipeline/config/admin`), then close without unwanted edits (or save a valid rename and confirm `PUT /api/v1/pipeline/config`).
- [ ] Click **Scoring rules**. Confirm the current scoring table loads (`GET /api/v1/pipeline/config/scoring-rules`), then close or save (`PUT /api/v1/pipeline/config/scoring-rules`).

## 3. Check Leads and Interactions from Parcel map

- [ ] Open **Parcel map** and select a parcel that has at least one lead. Confirm the parcel's leads list loads (`GET /api/v1/leads/by-parcel/{id}`).
- [ ] Open a lead file. Confirm stage history and interactions load (`GET /api/v1/leads/{id}/file`, `GET /api/v1/leads/{id}/allowed-moves`).
- [ ] Log a Note or Call interaction (with Direction chosen for Call). Confirm the interaction appears immediately (`POST /api/v1/interactions`) and Terminal 1 logs the request.

## 4. Check ServiceCases from Contacts and Review

- [ ] Open **Contacts** and select a customer or client. Confirm **Lead history** (`GET /api/v1/leads/by-contact/{id}`) and **Feedback & cases** (`GET /api/v1/service-cases/party`) load cleanly.
- [ ] Click **Record case**, record an Inquiry or Complaint, and confirm it saves (`POST /api/v1/service-cases`) and appears in the list.
- [ ] Open **Review** (Tenant Admin). Confirm open complaints (`GET /api/v1/service-cases/open-complaints`) and archived cases (`GET /api/v1/service-cases/archived`) load cleanly.

## 5. Role scope check

- [ ] Sign out and sign in as Agent `ana.b` / `Demo#2026`.
- [ ] Open **Pipeline summary** and **Contacts**: confirm only Ana's scoped leads and cases load, and **Configure stages** / **Scoring rules** are hidden.
- [ ] Sign out and sign in as `admin.b` / `Demo#2026` before the proof step.

## 6. Proof step — Stop the API and verify failure

1. Leave `WayPlot` running and stop `WayPlot.api` in **Terminal 1** (`Ctrl+C`).
2. [ ] In **Pipeline summary**, click **Refresh**. Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `POST /api/v1/leads/board` goes through the API).
3. [ ] In **Contacts**, select a contact. Confirm lead history / cases fail with `Could not reach the server. Check the connection and try again.` (proving `ILeadService` and `IServiceCaseService` go through the API).

## Cleanup

In **Terminal 2**, clear the environment overrides when returning to default direct-DB mode:
```powershell
Remove-Item Env:Api__UseLeadsApi, Env:Api__UsePipelineApi, Env:Api__UseInteractionsApi, Env:Api__UseServiceCasesApi
```
