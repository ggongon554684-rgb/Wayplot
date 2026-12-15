# Tenant B repair — verification (Run TB1 Stage 2)

Tenant B is Reyes Realty, database `WayPlot_TenantB`. It was at schema version 17 and stopped
migrating. It is now at **20** and `Active`.

## What was wrong

`20261211141029_NormalizeTenantSchema3NF` calls `JSON_VALUE`, `JSON_QUERY` and `OPENJSON` on
`Campaigns.AudienceJson` and guards them with `ISJSON(...) = 1`. SQL Server does not promise to
check an `AND` left to right, so the guard did not protect two drafts whose value was an empty
string. `ISJSON('')` returns 0, but `JSON_VALUE('')` throws Msg 13609, and that rollback also
removed `ContactReferrals`. That is why the Contacts and Campaigns screens failed with
"Invalid object name 'ContactReferrals'".

## What changed in Tenant B

| Step | Change | Rows |
| --- | --- | --- |
| Before the migration | `Campaigns.AudienceJson` `''` to `'{}'` for 2 drafts. Required because the column is `NOT NULL`, so `NULL` is refused (Msg 515, tried and rolled back cleanly) | 2 |
| After the migration | `Campaigns.AudienceFilterSet` set back to 0 for the same 2 drafts, so they still read as "no audience chosen". `AudienceJson` was dropped by the migration, so the flag carries the meaning now | 2 |

Nothing was deleted. No migration was edited. `__EFMigrationsHistory` was not touched — the row for
`NormalizeTenantSchema3NF` was written by `TenantMigrator` itself. Master was not edited; the
`Active` status and `SchemaVersion = 20` were written by `TenantMigrator`.

Backup taken before any change:
`C:\Users\gabny\wayplot-backups\tenantb_before_3nf_20261212_213630.bak` (12 MB, verified with
`RESTORE VERIFYONLY`).

## Check 1 — the database

Run in `WayPlot_TenantB`:

```sql
SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;                  -- expect 20
SELECT OBJECT_ID(N'dbo.ContactReferrals');                        -- expect a number, not NULL
SELECT OBJECT_ID(N'dbo.ExternalReferrers');                       -- expect a number
SELECT OBJECT_ID(N'dbo.BranchCommissionSplits');                  -- expect a number
SELECT COUNT(*) FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.Campaigns')
  AND name IN ('AudienceJson', 'RecipientCount');                 -- expect 0
```

Run in `WayPlot_Master`:

```sql
SELECT Name, Status, SchemaVersion FROM dbo.Tenants WHERE Name = N'Reyes Realty';
-- expect Reyes Realty | Active | 20
```

## Check 2 — the app opens without the banner

1. Make sure nothing old is running:

```
netstat -ano | findstr :5039
tasklist | findstr /I "WayPlot"
```

2. Start the API from the repo root, in a shell where `JWT__KEY` is set:

```
dotnet run --project WayPlot.api
```

3. Wait for `Now listening on: http://127.0.0.1:5039`. The migration runs before that line, so the
   listening line also means Tenant B migrated.
4. Start `WayPlot\bin\Debug\net10.0-windows\WayPlot.exe` if it is not running, or rebuild first with
   `dotnet build WayPlot\WayPlot.csproj`.
5. Sign in as `admin.b` with `Demo#2026`.

Expected: **no** "Read-only workspace: subscription not active." banner. The tenant is `Active` and
its subscription is `Active` until 2027-12-01, and both would have to be fine.

## Check 3 — the screens that used to fail

Sign in as `admin.b` and open each of these. Before the repair, Contacts and Campaigns failed with
`Invalid object name 'ContactReferrals'`.

| Screen | Expected |
| --- | --- |
| Contacts | The list loads. Typing in search filters it. No "Invalid object name" error |
| Campaigns | 4 draft, 1 approved, 2 cancelled and 3 sent campaigns. No error |
| Parcel map | The map draws, the parcels are listed, the toolbar is visible and usable because this is an Agent |
| Deals & payments | The list loads |
| Team | The admin can see the agents |

## Check 4 — a write works

While signed in as a Tenant Admin, the writes that are oversight work: confirm a deal state, open
`Actions` and dismiss a reminder, or edit a company setting. While signed in as `ana.b` (Agent), do
one piece of operational work, for example open a parcel and save a note or move a lead.

Expected: the change is saved and there is no "read-only" refusal.

## Check 5 — the two repaired drafts behave like unconfigured drafts

In `Campaigns`, open one of the two drafts that had an empty audience:

- Id `89B706CD-C3C7-42CC-B433-75EB1486AD1B`, or
- Id `9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32`.

Press **Submit for approval**.

Expected: the refusal reads **"Choose the audience before submitting the campaign."** That is the
correct message for a draft that never had an audience chosen. If instead it says the audience is
empty, or it submits, the flag correction did not take and you should tell me.

## If something fails

- If the API log shows `Tenant Reyes Realty failed during step ...` again, stop and send the line
  with the exception. Do not edit Master and do not touch `__EFMigrationsHistory`.
- To go back before the repair, restore the backup above. That also returns the database to
  version 17 and the `ContactReferrals`-missing state, so the screens would fail again.
- Tenant A (`WayPlot_TenantA`) and Tenant C (`WayPlot_TenantC`) were not opened or changed in this
  run. Both were already at version 20.

## Not verified in this run

- No screen was opened. Every result above came from the API log and from SQL, not from the app.
- The two repaired drafts were not submitted through the app.
- `docs/review/REVIEW_3NF.md` was not compared with the migration. That is a separate read-only
  follow-up you asked to defer.
