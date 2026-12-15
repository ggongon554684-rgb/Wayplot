# API Pass 2b — Live Verification Checklist (Deals, Payments, Commissions, Landowner Payouts, Documents)

Verifies that **Deals & payments** (`Api:UseDealsApi`), **Commissions** (`Api:UseCommissionsApi`), **Landowner payouts** (`Api:UsePayoutsApi`), and **Documents** (`Api:UseDocumentsApi`) route through `WayPlot.api` when their flags are enabled, and fail cleanly when the API is stopped.

## Prerequisites

- Leave all flags `false` in `WayPlot\appsettings.json` (override with environment variables in PowerShell).
- Use two PowerShell terminals from the repository root (`c:\Users\gabny\source\repos\wayplot`).
- Demo accounts (from `MasterSeeder`): Tenant Admin `admin.b`, Agent `ana.b`, Branch Manager `mgr.mandaluyong.c` (Tier C), password `Demo#2026`.

## 1. Start the API first, then start WayPlot with the Phase 2b flags

1. In **Terminal 1**, start `WayPlot.api` (`http://localhost:5039`):
   ```powershell
   dotnet run --project WayPlot.api\WayPlot.api.csproj
   ```
2. In **Terminal 2**, enable the Phase 2b API flags and start `WayPlot`:
   ```powershell
   $env:Api__UseDealsApi = "true"
   $env:Api__UseCommissionsApi = "true"
   $env:Api__UsePayoutsApi = "true"
   $env:Api__UseDocumentsApi = "true"
   dotnet run --project WayPlot\WayPlot.csproj
   ```
3. Sign in as Tenant Admin (`admin.b` / `Demo#2026`). Confirm sign-in succeeds and Terminal 1 logs `POST /api/v1/deals/refresh-statuses`.

## 2. Check Deals & payments, Landowner payouts, and Documents

- [ ] Open **Deals & payments**. Confirm the deal list loads (`GET /api/v1/deals` logged in Terminal 1).
- [ ] Select a confirmed deal. Confirm payments load (`GET /api/v1/deals/{id}/payments`).
- [ ] Click **Landowner payouts** on a confirmed deal. Confirm the payout summary loads (`GET /api/v1/landowner-payouts/deals/{id}`). Close or record a valid payout (`POST /api/v1/landowner-payouts/deals/{id}`).
- [ ] Click **Documents** on a deal. Confirm deal documents load (`GET /api/v1/documents/deals/{id}`). Optionally attach a small valid `.pdf`/`.jpg`/`.png` (`POST /api/v1/documents/deals/{id}`) and open it (`GET /api/v1/documents/{id}/content`).
- [ ] Open **Parcel map**, select a parcel, and open **Documents**. Confirm parcel documents load (`GET /api/v1/documents/parcels/{id}`).

## 3. Check Commissions and Admin Review

- [ ] Open **Commissions**. Confirm payouts load (`GET /api/v1/commissions`).
- [ ] Click **Commission rules**. Confirm the current rule snapshot and version history load (`GET /api/v1/commissions/rules`). Close without unwanted edits (or save a valid rule change and verify `PUT /api/v1/commissions/rules`).
- [ ] Open **Review** (Tenant Admin). Confirm pending close requests, pending payments (`GET /api/v1/deals/admin-review-queue`), and unpaid payouts (`GET /api/v1/commissions`) load cleanly.

## 4. Role scope check

- [ ] Sign out and sign in as Agent `ana.b` / `Demo#2026`.
- [ ] Open **Contacts** and select a client with a deal: confirm Ana's deal summaries (`GET /api/v1/deals/by-contact/{id}/summaries`) and deal documents (`GET /api/v1/documents/deals/{id}`) load cleanly.
- [ ] Open **Commissions**: confirm only Ana's payouts load (`GET /api/v1/commissions`), and **Commission rules**, **Approve**, and **Mark paid** are hidden.
- [ ] Sign out and sign in as `admin.b` / `Demo#2026` before the proof step.

## 5. Proof step — Stop the API and verify failure

1. Leave `WayPlot` running and stop `WayPlot.api` in **Terminal 1** (`Ctrl+C`).
2. [ ] In **Deals & payments**, click **Refresh** (or re-open **Deals & payments**). Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `IDealService` goes through the API).
3. [ ] In **Commissions**, click **Refresh** (or open **Commission rules**). Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `ICommissionService` goes through the API).
4. [ ] On a deal, click **Landowner payouts** or **Documents**. Confirm both report `Could not reach the server. Check the connection and try again.` (proving `ILandownerPayoutService` and `IDocumentService` go through the API).

## Cleanup

In **Terminal 2**, clear the environment overrides when returning to default direct-DB mode:
```powershell
Remove-Item Env:Api__UseDealsApi, Env:Api__UseCommissionsApi, Env:Api__UsePayoutsApi, Env:Api__UseDocumentsApi
```
