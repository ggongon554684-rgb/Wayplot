# Cloud upgrade — the order to run

Generated scripts, not applied. Nothing in this run touched a database.

| File | What it is | Migrations it covers |
| --- | --- | --- |
| `docs/sql/cloud_tenant_upgrade.sql` | `dotnet ef migrations script --idempotent` for `TenantDbContext`, empty database to latest | **20** tenant migrations |
| `docs/sql/cloud_master_upgrade.sql` | The same for `MasterDbContext` | **3** Master migrations, including the SA1 `TenantRegistrations` table |
| `docs/sql/cloud_preflight.sql` | Read-only checks: sections 0 to 7 on each tenant database, section 9 on the Master database | none, it only reads |

Both upgrade scripts are idempotent. Each migration is wrapped in
`IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'...')`, so a database
that is already partly upgraded skips what it has and runs only the rest. Running a script twice is
safe. Do **not** edit the scripts by hand.

## Why each database needs its own pass

A tenant database is a separate SQL Server database. The tenant script must be run once per tenant
database, on that database. The Master script is run once, on the Master database.

The tenant script contains the 3NF migration, which **drops 30 legacy columns**. That is why each
database is backed up before its script runs.

---

## Step 0 — know the estate

In the Master database:

```sql
SELECT t.Name, t.Status, t.SchemaVersion, t.DatabaseName, p.Tier,
       s.Status AS SubStatus, s.ExpiresAtUtc
FROM dbo.Tenants t
LEFT JOIN dbo.Subscriptions s ON s.TenantId = t.Id
LEFT JOIN dbo.Plans p ON p.Id = s.PlanId
ORDER BY t.Name;
```

Expected: one row per tenant, with the database name you are about to upgrade, and the plan tier.
Write the list down. Each row is one run of steps 1 to 4.

## Step 1 — back up every database you will touch, plus Master

Run once per database, in `master`:

```sql
BACKUP DATABASE [<DatabaseName>] TO DISK = N'C:\path\<DatabaseName>_before_upgrade.bak'
WITH INIT, CHECKSUM;

RESTORE VERIFYONLY FROM DISK = N'C:\path\<DatabaseName>_before_upgrade.bak';
```

Expected output:

```
Processed N pages for database '<DatabaseName>', file '<DatabaseName>' on file 1.
BACKUP DATABASE successfully processed N pages in 0.0N seconds (...).
The backup set on file 1 is valid.
```

If either line is missing, or `RESTORE VERIFYONLY` prints an error, stop. Do not go to step 2.
Keep the files until the workspace has been signed into and used.

## Step 2 — run the preflight on each tenant database, and read it

Select the tenant database in SSMS, open `docs/sql/cloud_preflight.sql`, and run the sections one
at a time. Every result must be empty.

| Check | Expected | If it is not empty |
| --- | --- | --- |
| Section 0, state | the history count, e.g. 17 or 20 | nothing to fix, just orientation |
| C1, empty `AudienceJson` | 0 rows | the tenant script **will fail**. Run section 3's repair first |
| C2, invalid JSON | 0 rows | fix that JSON, or set it to `N'{}'` plus the section 3 second half |
| C3, missing parcels in a filter | 0 rows | report it; that filter will shrink |
| C4, `Documents` check violations | 0 rows | the tenant script **will fail**. Fix the links first, keep the rows |
| C5, broken referrer links | 0 rows | report; the contact loses the link but keeps the name |
| C6, shared referrer phone | 0 rows | report; two people may merge into one referrer |
| C7, duplicate `CampaignAudience` | 0 rows | not fatal; rows get `IsDeleted = 1` |
| C8, duplicate `ReferralBonuses` per deal | 0 rows | not fatal; rows get `IsDeleted = 1` |
| C9, duplicate `Outbox.ChangeId` | 0 rows | not fatal; the ids get rewritten |
| C10, dangling `BranchId` | 0 rows | not fatal; the row loses its branch |
| C11, dangling staff ids | 0 rows | not fatal; "submitted by" is cleared |
| C12, bad `Settings` JSON | 0 rows | not fatal; that settings row is not carried over |
| T1, missing columns | 0 rows | **stop**. Schema drift, not data. Report the list |
| T2, missing index or FK | 0 rows | **stop**. Schema drift, not data |

The two that stop the script are C1 and C4, plus any T result. Everything else is a report.

Sections 0 to 7 belong to a tenant database. Do not run section 9 here: it reads the Master
schema, and on a tenant database it only prints its "nothing to check" notes.

### The three Master migrations, and which checks cover them

Section 9 of the preflight covers the Master database. Here is what each Master migration does
to existing rows, so the table in step 5b is easy to read:

| Migration | Data-dependent statements | Check |
| --- | --- | --- |
| `20261116101907_Init_Master` | none. It only creates tables, indexes and foreign keys on an empty database | M1, only for a database that already has the tables with no history row |
| `20261211063649_AddTenantRegistrations` | unique index `IX_Plans_Name`, unique filtered index `UX_Subscriptions_OneActivePerTenant` | M2, M3 |
| `20261211141025_NormalizeMasterSchema` | backfill a `Subscription` for a tenant with none, move a tenant suspension onto a `Subscription`, lower-case and trim Pending emails, demote duplicate Pending registrations, clear duplicate `TenantId` links, clear dangling `ReviewedByUserId`, drop 3 columns, drop 2 indexes and 1 foreign key, add 3 unique/foreign keys | M4 to M12 |

## Step 3 — the empty `AudienceJson` repair, if C1 was not empty

This is a two-step repair and the order matters:

1. **Now, before the script.** Run section 3 of the preflight, step 1, for the ids C1 returned.
   Expected: the same number of rows as C1, then 0 rows on a re-run.
2. Run step 4 and step 5 below.
3. **After the script**, run section 3 step 2 with the same ids.
   Expected: the rows come back with `AudienceFilterSet = 1` and no filter rows, then 0 rows on a
   re-run.

Why: `AudienceJson` is `NOT NULL`, so it cannot be set to NULL. `N'{}'` is the only valid JSON that
carries no filter, but the migration reads length to decide `AudienceFilterSet`, so `'{}'` would
mark the campaign as "audience chosen". An empty but chosen filter reads as "everyone" at submit
time. Step 2 puts the flag back.

## Step 4 — run the tenant script on the tenant database

1. In SSMS, select the **tenant database** in the database dropdown.
2. Open `docs/sql/cloud_tenant_upgrade.sql`.
3. Run all of it. It is 154 KB and takes a few seconds on a small database.

Expected: SSMS prints "Commands completed successfully." and no error. The script does not print
rows.

If it errors:

- **Ms 13609 "JSON text is not properly formatted"** — an `AudienceJson` row is still empty or
  invalid. Go back to C1. The whole migration rolled back, so the database is unchanged.
- **Ms 547 (constraint)** on `CK_Documents_TypeMatchesTarget` — go back to C4.
- **Ms 2601/1919 (duplicate key or column)** — the database does not match its history. Run T1
  and T2 and stop.

A failed migration leaves the database exactly as it was, because EF wraps one migration in one
transaction. You can fix the data and run the script again.

## Step 5 — verify the tenant database

```sql
SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;   -- expect 20

SELECT OBJECT_ID(N'dbo.ContactReferrals')      AS ContactReferrals,      -- expect a number
       OBJECT_ID(N'dbo.ExternalReferrers')     AS ExternalReferrers,     -- expect a number
       OBJECT_ID(N'dbo.Utilities')             AS Utilities,             -- expect a number
       OBJECT_ID(N'dbo.BranchCommissionSplits') AS BranchCommissionSplits; -- expect a number

SELECT COUNT(*) FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.Campaigns')
  AND name IN (N'AudienceJson', N'RecipientCount');  -- expect 0
```

Expected: `20`, four numbers, `0`. A `NULL` OBJECT_ID means that migration did not run.

## Step 5b — run the Master section of the preflight on the Master database

Select the **Master database**, open `docs/sql/cloud_preflight.sql` and run **section 9 only**
(M0 to M12). It reads; it writes nothing.

| Check | Expected | If it is not what you expect |
| --- | --- | --- |
| M0, applied migrations | 0 to 3 rows | orientation only. 3 means the Master script will do nothing |
| M1, duplicates for the `Init_Master` indexes | 0 rows | **stop**. Drift, not data |
| M2, duplicate `Plans.Name` | 0 rows | the Master script **will fail**. Rename one plan |
| M3, two Active subscriptions for one tenant | 0 rows | the Master script **will fail**. Close the older row as `Replaced` |
| M4, tenant with no `Subscription` | 0 rows | not fatal. The migration invents a start date and a one-year expiry |
| M5, that backfill would break the Plans foreign key | 0 rows | the Master script **will fail** with Ms 547. Give the tenant a real plan first |
| M6, tenant with `Status = Suspended` | 0 rows | not fatal. The tenant becomes `Active` and the subscription becomes `Suspended` |
| M7, Active tenant with no Active subscription | 0 rows | not fatal, but the workspace stays read-only after the upgrade |
| M8, Pending registrations sharing an email | 0 rows | not fatal. The older rows become `Rejected` |
| M9, several registrations for one tenant | 0 rows | not fatal. The extra rows lose their `TenantId` |
| M10, `ReviewedByUserId` with no user | 0 rows | not fatal. The value is set to NULL before the new foreign key |
| M11a, tenant plan or expiry differs from its subscription | 0 rows | not fatal. The subscription is the truth after this migration |
| M11b, users with a `BranchId` | a count | not fatal. That value is dropped with the column. Write it down now |
| M12, missing column, index or foreign key | 0 rows | **stop**. Drift, not data |

M2, M3, M5 and M12 stop the Master script. M1 and M12 mean the Master database does not match its
history table: report the list, do not repair it by hand.

If M0 shows all three migrations, the Master script is a no-op and M1, M11 and M12 report history,
not faults. M12 says so itself.

## Step 6 — run the Master script

1. Select the **Master database**.
2. Open `docs/sql/cloud_master_upgrade.sql` and run it.

Expected: "Commands completed successfully." Then:

```sql
SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;     -- expect 3
SELECT OBJECT_ID(N'dbo.TenantRegistrations');       -- expect a number
```

Master and tenant scripts are independent. Running Master first or last makes no difference to the
tenant database.

## Step 7 — let the application write the schema version into Master

`TenantMigrator` is the only writer of `Tenants.SchemaVersion` and of `Tenants.Status = Active`.
A manual script updates the tenant database but not Master, so do one of these:

- start the API once, and let it run its startup pass, or
- accept that Master shows the old `SchemaVersion` until the next API start.

Start the API in a shell where `JWT__KEY` is set, and wait for `Now listening on`. In the log for
each tenant, expect `applied <n>, pending 0` and `Tenant <Name> is on schema version 20`.

Then in Master:

```sql
SELECT Name, Status, SchemaVersion FROM dbo.Tenants ORDER BY Name;
-- expect Active and 20 for every upgraded tenant
```

Do not edit `Tenants` by hand. A non-Active status makes the workspace read-only even after a
successful upgrade, and a Suspended tenant is skipped by the migrator entirely.

## Step 8 — sign in and smoke test each workspace

For each tenant, sign in as its Tenant Admin and as one Agent:

| Check | Expected |
| --- | --- |
| Read-only banner | absent |
| Contacts | the list loads, search filters it |
| Campaigns | the list loads; a draft with no audience still refuses to submit with "Choose the audience before submitting the campaign." |
| Parcel map | the map draws; an Agent has the toolbar, a Tenant Admin does not |
| Deals & payments | the list loads |
| One write per role | the Agent can save work; the Tenant Admin can approve or configure |

If a screen fails with `Invalid object name '<table>'`, that migration did not run on that database.
Check step 5's history count for it.

## Rollback

There is no SQL rollback for the tenant script: the 3NF migration drops columns, so the data that
was in them is gone from the database (it is copied into the new tables first, but the old columns
are dropped). The only rollback is the backup:

```sql
ALTER DATABASE [<DatabaseName>] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [<DatabaseName>] FROM DISK = N'C:\path\<DatabaseName>_before_upgrade.bak'
WITH REPLACE;
ALTER DATABASE [<DatabaseName>] SET MULTI_USER;
```

That returns the database to its earlier migration count, so the application would fail again the
same way until the repair is applied.

## Notes and limits

- The scripts were generated with EF tools 10.0.15 against runtime 10.0.16. The tool printed a
  version notice; the script content is not affected.
- The 3NF migration reads `Settings` keys `action-dismissals.v1` and `deals.commission-rules` and
  soft-deletes them after copying. `Settings` rows for `PipelineStages` are left alone.
- The 3NF migration soft-deletes duplicate `ReferralBonuses` rows and duplicate `CampaignAudience`
  rows (`IsDeleted = 1`). No row is hard-deleted.
- No script writes a connection string, host name or password.

---

## MonsterASP.NET Setup & Upgrade Notes

On shared SQL Server hosting such as **MonsterASP.NET**, your SQL Server login does not have
server-wide `sysadmin` rights (`CREATE DATABASE`, `BACKUP DATABASE TO DISK`, or Windows integrated
authentication). Follow these adjustments when deploying or upgrading on MonsterASP.NET:

1. **Create databases in the MonsterASP.NET control panel**
   - Create the Master database and each initial tenant database from the MonsterASP.NET dashboard
     first, because shared logins cannot execute `CREATE DATABASE`.
   - Record each database name, server host (for example `dbXXXXX.public.databaseasp.net`), SQL
     user ID, and password from the MonsterASP.NET database details page.

2. **Take backups without `BACKUP DATABASE TO DISK`**
   - Local disk `BACKUP DATABASE ... TO DISK = N'C:\...'` is blocked on shared hosting. Instead, take
     a backup from the **MonsterASP.NET control panel**, or connect with SSMS and run **Tasks ->
     Export Data-tier Application** (`.bacpac`) before upgrading.

3. **Run the preflight and upgrade scripts from SSMS**
   - Connect SSMS to your MonsterASP.NET SQL Server host with SQL Server Authentication.
   - Select each tenant database and run `docs/sql/cloud_preflight.sql` (Sections 0–7), then
     `docs/sql/cloud_tenant_upgrade.sql`.
   - Select the Master database and run `docs/sql/cloud_preflight.sql` (**Section 9 only**), then
     `docs/sql/cloud_master_upgrade.sql`.
   - Update `Tenants.ServerName` and `Tenants.DatabaseName` in Master to match your MonsterASP.NET
     server host and database names.

4. **Configure `WayPlot.api` via environment variables (never commit secrets)**
   - In MonsterASP.NET (App Settings / `web.config` `<environmentVariables>`), set:
     - `ConnectionStrings__Master` — full MonsterASP.NET SQL connection string for Master
       (`Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True`).
     - `JWT__KEY` — random signing secret of at least 32 characters.
     - `Tenancy__ServerName` — MonsterASP.NET SQL Server host name.
   - Because MonsterASP.NET uses SQL Server Authentication (not Windows `IntegratedSecurity`),
     `TenantConnection` reads either:
     - **Shared SQL login** (`Tenancy__UserId` and `Tenancy__Password`, plus optional
       `Tenancy__Encrypt` / `Tenancy__TrustServerCertificate`, both defaulting to `true`), **or**
     - **Per-database connection strings** (`Tenancy__DatabaseConnections__<DatabaseName>`) when
       MonsterASP.NET issues a separate SQL login per database. Explicit entries in
       `DatabaseConnections` override `Tenancy__UserId`/`Password` case-insensitively by database name.
   - Keep `WayPlot.api/appsettings.json` untouched with LocalDB defaults and zero secrets.

5. **Configure the desktop app (`WayPlot`)**
   - Set `Api:BaseUrl` in `WayPlot/appsettings.json` to your MonsterASP.NET HTTPS API URL (for
     example `https://your-api.monsterasp.net`).
   - The desktop client never receives or stores a cloud SQL connection string. Ensure the `Api:Use*Api`
     flags stay `true` so every module routes through `WayPlot.api`.

6. **Super Admin tenant approval on MonsterASP.NET**
   - When approving a new registration via **Admin Panel** in production on MonsterASP.NET, create
     the matching empty database in the MonsterASP.NET panel first (and add its
     `Tenancy__DatabaseConnections__<DatabaseName>` if it uses a distinct SQL login) before clicking
     **Approve** or **Retry**. `TenantMigrator.ProvisionAsync` connects with `TenantConnection.For`
     and applies the 20 tenant migrations to that database without attempting `CREATE DATABASE`.

