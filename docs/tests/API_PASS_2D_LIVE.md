# API Pass 2d — Live Verification Checklist (Business Intelligence, Actions, Campaigns)

Verifies that **Business Intelligence & My Performance** (`Api:UseBusinessIntelligenceApi`), **Actions (inbox, reminder bell, rules, manual payment reminders)** (`Api:UseActionsApi`), and **Campaigns (drafts, approval, export/send, archive, parcel & contact promo logs)** (`Api:UseCampaignsApi`) route through `WayPlot.api` when their flags are enabled, and fail cleanly when the API is stopped.

## Prerequisites

- Leave all flags `false` in `WayPlot\appsettings.json` (override with environment variables in PowerShell).
- Use two PowerShell terminals from the repository root (`c:\Users\gabny\source\repos\wayplot`).
- Demo accounts (from `MasterSeeder`): Tier B Tenant Admin `admin.b`, Tier B Agent `ana.b`, Tier C Branch Manager `mgr.mandaluyong.c`, password `Demo#2026`.

## 1. Start the API first, then start WayPlot with the Phase 2d flags

1. In **Terminal 1**, start `WayPlot.api` (`http://localhost:5039`):
   ```powershell
   dotnet run --project WayPlot.api\WayPlot.api.csproj
   ```
2. In **Terminal 2**, enable the Phase 2d flags and start `WayPlot`:
   ```powershell
   $env:Api__UseBusinessIntelligenceApi = "true"
   $env:Api__UseActionsApi = "true"
   $env:Api__UseCampaignsApi = "true"
   dotnet run --project WayPlot\WayPlot.csproj
   ```
3. Sign in as Tenant Admin (`admin.b` / `Demo#2026`). Confirm the top-bar reminder bell loads (`GET /api/v1/actions/inbox` logged in Terminal 1).

## 2. Check Business Intelligence

- [ ] Open **Business intelligence**. Confirm KPI cards, charts, and demand heat points load (`POST /api/v1/business-intelligence/load` logged in Terminal 1).
- [ ] Switch the timeframe filter (e.g., Last 30 days / All time) and filter by an agent; confirm each reload hits `POST /api/v1/business-intelligence/load`.

## 3. Check Actions (inbox, rules, payment reminders)

- [ ] Open **Actions**. Confirm reminders load (`GET /api/v1/actions/inbox`).
- [ ] Click **Reminder rules**. Confirm current rules load (`GET /api/v1/actions/rules`); close or save a valid edit (`PUT /api/v1/actions/rules`).
- [ ] On a payment reminder with SMS consent, click **Copy text** (`POST /api/v1/actions/payment-reminders/prepare`). Optionally dismiss a reminder (`POST /api/v1/actions/inbox/dismiss`) and click **Undo** (`POST /api/v1/actions/inbox/restore`).

## 4. Check Campaigns and parcel/contact message logs

- [ ] Open **Campaigns**. Confirm active campaigns load (`GET /api/v1/campaigns`) and switching to **Archived** calls `GET /api/v1/campaigns?archivedOnly=true`.
- [ ] Open or create a draft campaign and click **Count audience** (`POST /api/v1/campaigns/preview-audience`), then save (`POST /api/v1/campaigns/draft`).
- [ ] Open **Parcel map** and select a parcel: confirm its promo log loads (`GET /api/v1/campaigns/parcels/{id}`).
- [ ] Open **Contacts** and select a customer/client: confirm their message log loads (`GET /api/v1/campaigns/contacts/{id}/messages`).

## 5. Role scope check

- [ ] Sign out and sign in as Agent `ana.b` / `Demo#2026`.
- [ ] Open **My performance**: confirm only Ana's numbers load (`POST /api/v1/business-intelligence/load`) with no agent filter and no Top agents chart.
- [ ] Open **Actions**: confirm **Reminder rules** editing is muted (`Only a Tenant Admin can change the reminder rules.`).
- [ ] Sign out and sign in as `admin.b` / `Demo#2026` before the proof step.

## 6. Proof step — Stop the API and verify failure

1. Leave `WayPlot` running and stop `WayPlot.api` in **Terminal 1** (`Ctrl+C`).
2. [ ] In **Business intelligence**, change the period filter (or click **Refresh**). Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `IBusinessIntelligenceService` goes through the API).
3. [ ] In **Actions**, click **Refresh**. Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `IActionInboxService` goes through the API).
4. [ ] In **Campaigns**, click **Refresh**. Confirm it fails with `Could not reach the server. Check the connection and try again.` (proving `ICampaignService` goes through the API).

## Cleanup

In **Terminal 2**, clear the environment overrides when returning to default direct-DB mode:
```powershell
Remove-Item Env:Api__UseBusinessIntelligenceApi, Env:Api__UseActionsApi, Env:Api__UseCampaignsApi
```
