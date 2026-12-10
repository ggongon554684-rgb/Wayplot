# API Pass 2e — Live Verification Checklist (Parcel Photos)

Verifies that **Parcel photos** (`Api:UseParcelPhotosApi`) route through `WayPlot.api` when enabled, and fail cleanly when the API is stopped.

## Prerequisites

- Leave `Api:UseParcelPhotosApi` set to `false` in `WayPlot\appsettings.json` (override with an environment variable in PowerShell).
- Use two PowerShell terminals from the repository root (`c:\Users\gabny\source\repos\wayplot`).
- Demo accounts (from `MasterSeeder`): Tenant Admin `admin.a`, Agent `ana.a`, Branch Manager `mgr.mandaluyong.c`, password `Demo#2026`.

## 1. Start the API first, then start WayPlot with `Api__UseParcelPhotosApi=true`

1. In **Terminal 1**, start `WayPlot.api` (`http://localhost:5039`):
   ```powershell
   dotnet run --project WayPlot.api\WayPlot.api.csproj
   ```
2. In **Terminal 2**, enable the flag and start `WayPlot`:
   ```powershell
   $env:Api__UseParcelPhotosApi = "true"
   dotnet run --project WayPlot\WayPlot.csproj
   ```
3. Sign in as Tenant Admin (`admin.a` / `Demo#2026`).

## 2. Check Parcel photo list, upload, full view, and removal

- [ ] Open **Parcel map** and select a parcel. Confirm thumbnails load (`GET /api/v1/parcel-photos/parcels/{id}` logged in Terminal 1).
- [ ] Click **Add photo** and upload a small `.jpg` or `.png`. Confirm it saves (`POST /api/v1/parcel-photos/parcels/{id}`) and appears in the photo strip.
- [ ] Click a thumbnail to open the photo viewer. Confirm the full-resolution image loads (`GET /api/v1/parcel-photos/{photoId}/image`).
- [ ] Remove the test photo. Confirm it deletes cleanly (`DELETE /api/v1/parcel-photos/parcels/{parcelId}/{photoId}`).

## 3. Role scope check

- [ ] Sign out and sign in as Branch Manager `mgr.mandaluyong.c` / `Demo#2026`.
- [ ] Select a parcel in the branch: confirm photos load read-only (`GET /api/v1/parcel-photos/parcels/{id}`), and Add/Remove photo controls are hidden/muted.
- [ ] Sign out and sign in as `admin.a` / `Demo#2026` before the proof step.

## 4. Proof step — Stop the API and verify failure

1. Leave `WayPlot` running and stop `WayPlot.api` in **Terminal 1** (`Ctrl+C`).
2. [ ] In **Parcel map**, select another parcel (or click an existing thumbnail). Confirm loading photos reports `Could not reach the server. Check the connection and try again.` (proving `IParcelPhotoService` goes through the API).

## Cleanup

In **Terminal 2**, clear the environment override:
```powershell
Remove-Item Env:Api__UseParcelPhotosApi
```
