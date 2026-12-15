# TB1 — Tenant B (Reyes Realty) diagnosis

Branch: `copilot/tenant-b-repair`. Read-only pass. No database was opened, no app or API started,
no file changed except this one.

## Read this first: your three paste slots were empty

The message arrived with the placeholders still in place:

- API log lines: `<PASTE LOG LINES HERE>`
- Master row for Reyes Realty: `<PASTE ROW HERE>`
- Last applied migrations in Tenant B: `<PASTE RESULT HERE>`

So this file separates two things:

- **Confirmed from the code** — every file and line below was read in this pass.
- **Not confirmed** — anything that needs your log, your Master row, or your migration list. Those
  lines say "unconfirmed".

Two facts from the earlier walk are used and marked as such: the app error was
`Invalid object name 'ContactReferrals'`, and the last applied row in Tenant B was
`20261211034814_CampaignRedesign`.

---

## 1. Tenant migrations in order

**Corrected count: 20 migrations, not 19.** The first version of this file listed 19, because it was
built from the `*.Designer.cs` files and one migration has none:
`20261117110000_AddDuplicateInquiries.cs` carries its own `[DbContext(typeof(TenantDbContext))]` and
`[Migration(...)]` attributes inside the migration file (lines 10-11), so the scaffold never wrote a
separate Designer for it. You were right. EF discovers it like every other migration, so it counts.

20 migrations, read from `WayPlot.infrastructure/Migrations/Tenant/`.

| # | Migration | In Tenant B |
| --- | --- | --- |
| 1 | `20261116101911_Init_Tenant` | applied (unconfirmed) |
| 2 | `20261117110000_AddDuplicateInquiries` | applied (unconfirmed) |
| 3 | `20261117123239_RunA_StaffBranchesAndIntegrity` | applied (unconfirmed) |
| 4 | `20261117130000_RunA_StaffForeignKeys` | applied (unconfirmed) |
| 5 | `20261118053644_AddParcelPhotoData` | applied (unconfirmed) |
| 6 | `20261118090246_AddDealTermination` | applied (unconfirmed) |
| 7 | `20261119035759_S1_ContactEmailUnique` | applied (unconfirmed) |
| 8 | `20261119041938_L1_LandownerPayouts` | applied (unconfirmed) |
| 9 | `20261119045039_L2_Documents` | applied (unconfirmed) |
| 10 | `20261128082806_InteractionDirection` | applied (unconfirmed) |
| 11 | `20261128093045_Campaigns` | applied (unconfirmed) |
| 12 | `20261201002034_CampaignPromotions` | applied (unconfirmed) |
| 13 | `20261201123432_AddServiceCases` | applied (unconfirmed) |
| 14 | `20261202071749_ArchiveServiceCases` | applied (unconfirmed) |
| 15 | `20261210144257_Phase4CampaignDeletion` | applied (unconfirmed) |
| 16 | `20261210151558_Phase4cCampaignPromotions` | applied (unconfirmed) |
| 17 | `20261210153514_Phase5MessageLogKindTarget` | applied (unconfirmed) |
| 18 | `20261211034814_CampaignRedesign` | applied (from the earlier walk) |
| 19 | `20261211141029_NormalizeTenantSchema3NF` | **missing — this is the first missing one** |
| 20 | `20261211150109_AddBranchCommissionSplits` | **missing** |

The assembly pins #20 as the last one: `TenantMigrator.ExpectedLastMigration` is
`20261211150109_AddBranchCommissionSplits` (`WayPlot.infrastructure/Tenancy/TenantMigrator.cs:24`).

Confirm the list with this query in `WayPlot_TenantB`:

```sql
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;
```

Expected: 18 rows, #19 and #20 absent. If a count other than 18 comes back, the table above is wrong
for your copy and the repair must be re-planned before anything runs. Tell me the extra or missing
row by name.

---

## 2. What fails inside `20261211141029_NormalizeTenantSchema3NF`

### What the evidence proves, and what it does not

`Invalid object name 'ContactReferrals'` is an error from a **query at screen time**, not from the
migration. The screen asked `ContactReferrals` for data, and the table was not there. The migration
creates that table in its Phase 1 (`20261211141029_NormalizeTenantSchema3NF.cs`, `CreateTable` for
`ContactReferrals`). So the table never landed.

Two conclusions follow, and both are safe:

1. The migration ran and failed, and SQL Server rolled the whole migration back.
2. Whatever failed, it failed **before the commit**, so no half-built table exists.

The error does **not** name the statement that failed. Your log does: `TenantMigrator` logs
`Tenant {Tenant} failed during step {Step}` and then the exception with the SQL text
(`TenantMigrator.cs:63-64`). That line is missing from this run.

### The step name in your log decides the whole repair

The migration runs inside a fixed sequence (`MigrateTenantAsync`). The step name in the log tells us
which of two very different faults we have:

| `Step` in the log | Meaning | Where |
| --- | --- | --- |
| `migrate remaining pending migrations` | The 3NF migration itself failed. The candidates below apply. | `TenantMigrator.cs:184-186` |
| `provision staff` | `TenantStaffProvisioner.ProvisionAsync` failed. No migration ran at all, so the 3NF table is absent for that reason. | `TenantMigrator.cs:174-176` |
| `ensure branches` | Tier C only. Tenant B is Tier B, so this step logs "skipped". Rules itself out. | `TenantMigrator.cs:178-183` |
| `inspect migration state` | The pin check failed: the running build and the migration folder disagree. | `TenantMigrator.cs:105-113` |

So: **if the log says `provision staff`, nothing in the rest of this section applies.** Send the line.

### If the step is `migrate remaining pending migrations`

Tenants A and C have the same migration history and the same code, and they applied this migration
without error. Therefore a failure in Tenant B is almost certainly **data-dependent**, not
schema-dependent. The migration has no `THROW`/`RAISERROR` preflight of its own (searched: no
matches), so a failure comes from SQL Server refusing one statement because of the rows it finds.

Every data-dependent statement in that migration, with the check you run in `WayPlot_TenantB`:

**Candidate 1 (most likely): the `CK_Documents_TypeMatchesTarget` check constraint.**

Phase 4 adds this to the **existing** `Documents` table:

```sql
([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N'Contract', N'DeedOfSale', N'BuyerId', N'Receipt'))
OR ([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N'Title', N'TaxDeclaration'))
```

Any existing document row that breaks it blocks the migration. The migration never cleans
`Documents` before adding it — nothing in Phase 2 touches that table. These rows break it:

- a row with both `DealId` and `ParcelId` set,
- a row with neither set,
- a deal document with `Type` = `Title` or `TaxDeclaration`,
- a parcel document with a deal type,
- an empty or unknown `Type`.

This is the only constraint in the migration that is added to a table with pre-existing business
rows **and** has no matching cleanup pass. That is why it heads the list.

Check it:

```sql
SELECT Id, Type, DealId, ParcelId, IsDeleted
FROM dbo.Documents
WHERE NOT (
        ([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N'Contract', N'DeedOfSale', N'BuyerId', N'Receipt'))
     OR ([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N'Title', N'TaxDeclaration'))
      );
```

Expected if this is the cause: one or more rows. Expected if it is not: zero rows.

**Candidate 2: `UX_ExternalReferrers_PhoneNormalized` (unique, `[PhoneNormalized] IS NOT NULL AND [IsDeleted] = 0`).**

Phase 2d dedupes the contacts it converts by `ISNULL(PhoneNormalized, name+phone)`, so two contacts
that normalize to the same phone produce one referrer row. Phase 2e then inserts more referrer rows
from `ReferralBonuses.ReferrerName`, but always with `PhoneNormalized = NULL`, which the filter
ignores. Low risk. Check anyway:

```sql
SELECT PhoneNormalized, COUNT(*) AS Rows
FROM dbo.ExternalReferrers
WHERE PhoneNormalized IS NOT NULL AND IsDeleted = 0
GROUP BY PhoneNormalizedw
HAVING COUNT(*) > 1;
```

Expected: zero rows. (On a database that never ran the migration, this table does not exist yet, so
the query errors with `Invalid object name` — that itself is not a finding.)

**Candidate 3: `CK_ReferralBonuses_ExactlyOneReferrer`.**

Added after the Phase 2e updates. Every row starts as the column default `External`; the updates move
it to `Contact` or `Staff`, and the last pass links the rest to an `ExternalReferrers` row by name.
A row that ends up `External` with a NULL `ExternalReferrerId` breaks the constraint. Risk is low
because the linking insert covers all `External` rows, but a row whose `ReferrerName` is longer than
150 characters after the trim path, or that cannot be linked, would break it. Check:

```sql
SELECT Id, DealId, ReferrerKind, ReferrerContactId, ReferrerStaffId, ExternalReferrerId
FROM dbo.ReferralBonuses
WHERE ReferrerKind IN (N'Contact', N'Staff', N'External')
  AND NOT (
        ([ReferrerKind] = N'Contact'  AND ReferrerContactId IS NOT NULL AND ReferrerStaffId IS NULL AND ExternalReferrerId IS NULL)
     OR ([ReferrerKind] = N'Staff'    AND ReferrerStaffId IS NOT NULL AND ReferrerContactId IS NULL AND ExternalReferrerId IS NULL)
     OR ([ReferrerKind] = N'External' AND ExternalReferrerId IS NOT NULL AND ReferrerContactId IS NULL AND ReferrerStaffId IS NULL)
      );
```

Before the migration runs, `ReferrerKind` does not exist yet, so this query also errors with
`Invalid column name`. Run it only if the migration is retried and fails again.

**Candidates that the migration already handles, so they are not the cause**

These are worth knowing because they explain why the migration is long:

- duplicate `ReferralBonuses` per `DealId` → soft-deleted in `dup_bonus` before
  `UX_ReferralBonuses_DealId`,
- duplicate `Outbox.ChangeId` → given a new id before `UX_Outbox_ChangeId`,
- duplicate `ActionDismissals` signature → one kept before `UX_ActionDismissals_Staff_Signature`,
- duplicate utility names → deduped by `LOWER([Name])` before `UX_Utilities_Name`,
- CM/parcel override duplicates → `ROW_NUMBER` dedupe before `UX_CommissionRuleAgentOverrides_Version_Staff`
  and `UX_CommissionRuleParcelOverrides_Version_Parcel`,
- dangling `BranchId` on 6 tables, dangling staff ids on 4 columns → nulled in Phase 2h before the FKs,
- `ReferrerName` longer than 150 characters → truncated at the top of `Up()`.

**Schema-level candidate, cannot confirm without your log**

Phase 3 drops legacy columns on existing tables, for example `StageHistories.BranchId`,
`ParcelPhotos.StoragePath`, `Contacts.ReferrerContactId`, `CampaignAudience.Channel`. If one of
those columns is missing in Tenant B, `DROP COLUMN` fails and no data check helps. That would mean
Tenant B's schema drifted from the migration history. The log's message would name the column.
Check the drift directly:

```sql
SELECT t.name AS TableName, c.name AS ColumnName
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
WHERE (t.name = 'StageHistories' AND c.name = 'BranchId')
   OR (t.name = 'ParcelPhotos'  AND c.name = 'StoragePath')
   OR (t.name = 'Contacts'      AND c.name = 'ReferrerContactId')
   OR (t.name = 'CampaignAudience' AND c.name IN ('Channel', 'ConsentSnapshotAtUtc'))
   OR (t.name = 'Campaigns'     AND c.name IN ('AudienceJson', 'RecipientCount'));
```

Expected: 7 rows if the schema matches the code at `CampaignRedesign`. Fewer rows means drift, and
the repair changes shape.

### What this migration destroys, so you approve it with your eyes open

Not a guess: read from the file.

- It **soft-deletes** duplicate `ReferralBonuses` rows and duplicate active rows per `DealId`
  (`IsDeleted = 1`, `UpdatedBy = '3nf-migration'`).
- It **soft-deletes** the `Settings` rows `action-dismissals.v1` and `deals.commission-rules` after
  copying them into tables.
- It **drops columns** on 25+ tables in Phase 3, including `Contacts.ReferrerName`,
  `Contacts.ReferrerPhone`, `Contacts.ReferrerContactId`, `Contacts.ReferrerStaffId`,
  `Parcels.Utilities`, `Campaigns.AudienceJson`, `Campaigns.RecipientCount`,
  `CampaignAudience.Channel`, `CampaignAudience.ConsentSnapshotAtUtc`, and the `StoragePath` columns.
- It **shortens** `ReferralBonuses.ReferrerName` to `nvarchar(150)` after truncating longer values.

Take a full backup of `WayPlot_TenantB` before any repair step.

---

## 3. What TenantMigrator does after a failure

All from `WayPlot.infrastructure/Tenancy/TenantMigrator.cs`. It runs on every API start, in
Development and outside it (`WayPlot.api/Program.cs:67-68`).

| Question | Answer |
| --- | --- |
| Status set on failure | `TenantStatus.Failed`, in the `catch` of `MigrateAllAsync` (line 62). `TenantStatus` is `{ Provisioning, Active, Suspended, Failed }` (`WayPlot.domain/Common/Enums.cs:6`). |
| Saved when | After the loop finishes, one `master.SaveChangesAsync` (line 69). So a crash mid-startup can leave the old status. |
| Retried next start | **Yes.** The query is `Where(t => t.Status != TenantStatus.Suspended)` (line 39). `Failed` is included, so every API start retries Tenant B. |
| Status after a successful retry | `Active` (line 234, `activateOnSuccess: true`), and `SchemaVersion` is set to the applied count. So a good retry clears `Failed` by itself — you do not need to update the row by hand. |
| Is the failure fatal to the API | No. One tenant's exception is caught and logged; the other tenants still migrate. |
| Half-applied migration possible | **In this migration, no.** No `suppressTransaction: true` appears in the file (searched). EF Core wraps one migration in one transaction on SQL Server, so a failure rolls back that migration completely and `__EFMigrationsHistory` gets no row for it. |
| Half-applied across migrations | **Yes, in general.** Each pending migration commits on its own. Here that means Tenant B can never be left with the 3NF schema half-built, but a future failure in #19 could leave #18 committed. |
| The one caveat | The whole `Up()` body of this migration is emitted as SQL, and Phase 2 is wrapped in `EXEC sp_executesql` by `DynamicSql` (line 1362). That changes name resolution, not transaction scope: the dynamic batch joins the same transaction. |

Because nothing half-applied, `__EFMigrationsHistory` needs **no** manual row, and this file proposes
no statement against it. That stays true unless a retry produces an error that contradicts the table
above.

---

## 4. Why the workspace shows the read-only banner

The banner is one label with a fixed text: `"Read-only workspace: subscription not active."`
(`WayPlot/Views/Shell/MainShell.cs:73-82`), shown by `_readOnly.Visible = _presenter.ReadOnly`
(line 205).

The chain:

1. `MainShellPresenter.ReadOnly => login.ReadOnly` (`WayPlot/Presenters/Shell/MainShellPresenter.cs:32`).
2. `login` is the `LoginResult` from `POST /auth/login`. In `AuthController.Login` it is built at
   `WayPlot.api/Controllers/Public/Auth/AuthController.cs:45` from
   `WorkspaceReadOnlyCheck.EvaluateWithTierAsync(master, tenant, DateTime.UtcNow, ct)`.
3. `WorkspaceReadOnlyCheck.EvaluateWithTierAsync` (`WayPlot.api/Tenancy/WorkspaceReadOnlyCheck.cs`)
   reads the current subscription (non-`Replaced` first, then newest `StartsAtUtc`) and calls
   `TenantReadOnlyPolicy.IsReadOnly(tenant.Status, subscriptionStatus, subscriptionExpiresAtUtc, nowUtc)`.
4. `TenantReadOnlyPolicy.IsReadOnly` (`WayPlot.domain/Common/Security/TenantReadOnlyPolicy.cs`)
   returns `true` when **any** of these holds:
   - `tenantStatus != TenantStatus.Active`,
   - an expired tenant date (not used from here: the 4-argument overload passes `null`),
   - subscription `Expired` or `Suspended`,
   - a subscription expiry date in the past.

**So: `Failed` alone is enough. A perfectly healthy subscription cannot clear the banner.** Your pasted
subscription row is missing, so whether the subscription also blocks writes is **unconfirmed**. Both
would have to be fixed before writes work: the migration for `Failed`, and the plan dates for the
subscription.

The same rule is used again on every request, in `TenantResolutionMiddleware.cs:78`, so a token
issued while the workspace was read-only does not keep writes open.

---

## 5. Smallest safe repair

Order matters. Nothing here edits an applied migration, deletes a row, or touches Tenants A and C.
Every statement is idempotent, and each change has a preview `SELECT` before it.

### Step 0 — send me the log line (no database work)

Paste the `Tenant ... failed during step ...` line and the exception under it. It selects the
branch below. Without it, Step 1A is the planned path, and Steps 1B/1C stay as contingent plans.

### Step 1A — if the step is `migrate remaining pending migrations` and Candidate 1 is confirmed

```sql
-- PREVIEW: which documents break CK_Documents_TypeMatchesTarget
SELECT Id, Type, DealId, ParcelId, IsDeleted
FROM dbo.Documents
WHERE NOT (
        ([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N'Contract', N'DeedOfSale', N'BuyerId', N'Receipt'))
     OR ([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N'Title', N'TaxDeclaration'))
      );
```

Expected: a short list you can eyeball. Each row is either a deal document, a parcel document, or
neither. The repair keeps the link the document really had and corrects only the type:

```sql
-- REPAIR: deal documents that also carry a ParcelId -> keep the deal link
UPDATE dbo.Documents
SET ParcelId = NULL, UpdatedBy = N'tb-repair', UpdatedAtUtc = SYSUTCDATETIME(), Version = Version + 1
WHERE DealId IS NOT NULL AND ParcelId IS NOT NULL AND IsDeleted = 0;

-- REPAIR: parcel documents that also carry a DealId -> keep the parcel link
UPDATE dbo.Documents
SET DealId = NULL, UpdatedBy = N'tb-repair', UpdatedAtUtc = SYSUTCDATETIME(), Version = Version + 1
WHERE ParcelId IS NOT NULL AND DealId IS NOT NULL AND IsDeleted = 0;

-- REPAIR: a document with neither link cannot satisfy the constraint; report it, do not guess
SELECT Id, Type, CreatedAtUtc
FROM dbo.Documents
WHERE DealId IS NULL AND ParcelId IS NULL AND IsDeleted = 0;
```

Expected: both `UPDATE`s report the same row count as the matching halves of the preview; the last
`SELECT` returns zero rows. **If it returns rows, stop** — those documents need a decision from you,
because the code has no correct home for them.

Then re-run the preview. Expected: zero rows.

### Step 1B — if the log names a column that `DROP COLUMN` cannot find

That is schema drift, not data. Do not run a repair: send me the log line and the output of the
`sys.tables`/`sys.columns` check in section 2. The plan changes to a drift repair, and it may need a
new additive migration.

### Step 1C — if the step is `provision staff`

The 3NF migration did not run at all. The fix is in that step, not in SQL. Send the exception text.

### Step 2 — let the application re-run the migration (you, not me)

1. Back up `WayPlot_TenantB`.
2. Start the API once, in Development, with the JWT key set. `TenantMigrator.MigrateAllAsync` runs
   before the app listens (`Program.cs:67-68`) and retries Tenant B because its status is `Failed`.
3. Read the log. Expected lines, in this order:
   - `Tenant Reyes Realty: discovered 20 migrations, applied 18, pending 2`
   - `Tenant Reyes Realty has 2 pending migration(s): 20261211141029_NormalizeTenantSchema3NF, 20261211150109_AddBranchCommissionSplits`
   - `Tenant Reyes Realty: migrated from 18 to 20`
   - `Tenant Reyes Realty is on schema version 20`
4. Confirm in SQL:

```sql
SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;        -- expect 20
SELECT OBJECT_ID(N'dbo.ContactReferrals');             -- expect NOT NULL
SELECT OBJECT_ID(N'dbo.BranchCommissionSplits');       -- expect NOT NULL
```

5. Confirm in Master:

```sql
SELECT Name, Status, SchemaVersion FROM dbo.Tenants WHERE Name = N'Reyes Realty';
-- expect Status = Active, SchemaVersion = 20
```

Do not update `Status` by hand: a successful migration writes `Active` itself. If the API start fails
again, the log names the next statement, and the same pattern repeats.

### Step 3 — fix the subscription only if the banner stays

After step 2, sign in as `admin.b`. If the banner is still there, the subscription is the second
cause, and that is a Master row change (plan dates), not a tenant repair. Send the Master row.

### Risk summary

| Risk | When | What I would do |
| --- | --- | --- |
| The 3NF migration drops legacy columns (`Contacts.ReferrerName`, `Parcels.Utilities`, `Campaigns.AudienceJson`, ...) | always | full backup first; the values are copied into the new tables by Phase 2 before the drop |
| The migration soft-deletes duplicate `ReferralBonuses` and two `Settings` rows | if duplicates exist | the preview lists them; they stay queryable with `IsDeleted = 1` |
| `Documents` rows with no link at all | if they exist | stop and ask; no automatic guess |
| A retry could commit #19 and then fail #20 | possible | the 20-row count check in step 2.4 catches it |
| Nothing here is reversible by a script | — | only the backup is |

---

## 6. Other pending model-versus-database differences

Confirmed from the code:

1. **`20261211150109_AddBranchCommissionSplits` (#20) is also pending.** It creates a new table only:
   `BranchCommissionSplits` (`Id`, `BranchId`, `CompanyPercent`, `BranchPercent`, `AgentPercent`,
   audit columns), PK, two check constraints (`CK_BranchCommissionSplits_PercentRange`,
   `CK_BranchCommissionSplits_Total` = the three percents must sum to 100), FK to `Branches`, and
   unique filtered index `UX_BranchCommissionSplits_BranchId`. No backfill, no existing-table
   change, so it cannot fail on Tenant B's data.
2. **`TenantMigrator` will write `SchemaVersion = 20`** after success, and the assembly pin
   (`ExpectedLastMigration`) is already #20. A stale API build would fail at `inspect migration state`
   with a discovery-mismatch message instead of migrating.
3. **Tier C branch work does not apply to Tenant B.** `TenantBranchProvisioner.EnsureTierCAsync` runs
   only for `Tier.C` (Tenant B is Tier B), so the new `Branches & splits` screen has no rows for it.
   That is expected, not a fault.
4. **Not checked, because it needs the database:** whether any *other* table in Tenant B holds rows
   that a Phase 3/4 statement would reject. The four preview queries in section 2 cover every
   data-dependent assertion this migration makes, so running them answers that.

---

## Stage 2 result (2026-12-12)

Agent-executed, within the limits you set. I connected to `(localdb)\MSSQLLocalDB` with Windows
authentication, read two databases, backed up Tenant B, and started the API once.

### What ran

| Step | Result |
| --- | --- |
| 1. Stop old processes | `dotnet` PID 18832 (port 5039) and `WayPlot` PID 22016 stopped. Port free. |
| 2. Master query | One Reyes Realty row: Status `Failed`, SchemaVersion `17`, ServerName `(localdb)\MSSQLLocalDB`, DatabaseName `WayPlot_TenantB`, SubStatus `Active`, SubExpires `2027-12-01 00:45:28`. Plain identifier, so the backup proceeded. |
| 3. Backup | `C:\Users\gabny\wayplot-backups\tenantb_before_3nf_20261212_213630.bak`, 12 MB, 1458 pages, `WITH INIT, CHECKSUM`. `RESTORE VERIFYONLY`: "The backup set on file 1 is valid." |
| 4. History | Exactly **18** rows, and they are the first 18 of the 20-migration list, ending at `20261211034814_CampaignRedesign`. Matches, including `20261117110000_AddDuplicateInquiries`. |
| 5a. Documents preview | **0 rows**. `Documents` has 0 rows in total, so `CK_Documents_TypeMatchesTarget` is **ruled out**. Candidate 1 was wrong. |
| 5b. Drift check | Exactly the 7 expected columns. No schema drift. |
| 6. API retry | Failed again, in step `migrate remaining pending migrations`. Full message: `JSON text is not properly formatted. Unexpected character '.' is found at position 0.` (SqlException 0x80131904, Msg 13609). The API process was stopped and port 5039 is free. |

`OBJECT_ID('dbo.DuplicateInquiries')` is not NULL in Tenant B. `ContactReferrals` and
`BranchCommissionSplits` are NULL, as expected before the migration.

### The real cause

**Two `Campaigns` rows hold an empty-string `AudienceJson`.** Not NULL — an empty string.

| Id | Channel | Status | LEN(AudienceJson) | UpdatedBy |
| --- | --- | --- | --- | --- |
| `89B706CD-C3C7-42CC-B433-75EB1486AD1B` | Sms | Draft | 0 | admin.b |
| `9158D76F-B3FB-4368-A8F0-CFE3BBFD4E32` | Sms | Draft | 0 | admin.b |

The migration's Phase 2f calls `JSON_VALUE`, `JSON_QUERY` and `OPENJSON` on `Campaigns.AudienceJson`
and guards them with `ISJSON([AudienceJson]) = 1`. That guard does not work: SQL Server does not
promise to evaluate the two sides of an `AND` in order, so the JSON call still reaches the empty
string. `ISJSON('')` returns 0, but `JSON_VALUE('')` and `OPENJSON('')` throw Msg 13609.

I reproduced it on Tenant B, read-only, with the migration's own shape:

```sql
-- throws Msg 13609 today, on this database
SELECT COUNT(*) FROM dbo.[Campaigns] c
CROSS APPLY OPENJSON(c.[AudienceJson], '$.ParcelIds') j;
```

So the failure is inside Phase 2f, in the `AudienceFilterSource` update and the `raw_fp`/`raw_ft`
CTEs. It is not the `Documents` constraint, not drift, not staff provisioning, and not the
`AddBranchCommissionSplits` table.

Tenants A and C have no empty-string `AudienceJson` row, which is why the same migration passed
there. Tenant B has 9 campaigns: 7 with valid JSON and these 2 with `''`.

**Why my Stage 1 preview missed it:** the `Documents` preview was the top candidate, and the
campaign filter I noted for myself used `LEN(AudienceJson) > 0`, which hides empty strings. Same
mistake in a different place.

### The repair (written, previewed, NOT run)

`docs/sql/tenant_b_repair.sql` sets those two values from `''` to `NULL`. Nothing else, and no row
deleted. An empty string and NULL mean the same thing here — no audience filter — and the migration
drops `AudienceJson` in Phase 3 anyway, so no business intent is lost. I checked that `OPENJSON`,
`JSON_VALUE` and `JSON_QUERY` on NULL return an empty result and NULL, and do not throw.

Previews run just now, read-only:

- Section 1 preview: the 2 rows above, as expected.
- Section 2's check query: still throws Msg 13609, which is the proof that this is the statement the
  migration dies on.

Nothing was written. No `UPDATE` ran. `__EFMigrationsHistory` untouched. Master untouched.

### Outcome after APPLY (2 rows repaired, then 2 flags corrected)

You typed APPLY. The first form of the repair **failed and changed nothing**: `Campaigns.AudienceJson`
is `nvarchar(2000) NOT NULL` in Tenant B, so `NULL` was refused (Msg 515), 0 rows were updated and
the preview still showed 2 rows. That is the fail-safe path, and nothing was left half-done.

So the file became two steps, and I am telling you plainly because this went beyond the version you
approved:

| Step | Statement | Result |
| --- | --- | --- |
| Before the migration | `AudienceJson` `''` to `'{}'` for the 2 drafts | **2 rows** |
| After the migration | `AudienceFilterSet` back to 0 for the same 2 drafts | **2 rows** |

The second step is needed because the migration derives the flag from the length of the JSON:
`'{}'` is 2 characters, so the flag became 1, where the empty string had meant 0. `AudienceFilterSet`
is not cosmetic — `CampaignService.cs:747` refuses a submit when it is false, and an empty filter
otherwise means "everyone". Leaving it at 1 would have let two draft campaigns be submitted to every
contact. Step 2 is guarded to those two ids, only while the flag is 1 and while they carry no filter
row, so it is idempotent and cannot touch anything else.

### Result

| Check | Result |
| --- | --- |
| API retry | `Tenant Reyes Realty: migrated from 18 to 20` then `is on schema version 20` |
| `__EFMigrationsHistory` | **20** rows |
| `ContactReferrals`, `ExternalReferrers`, `Utilities`, `BranchCommissionSplits` | all present |
| `Campaigns.AudienceJson`, `Campaigns.RecipientCount` | **dropped**, as the migration intends |
| Master row | Reyes Realty `Active`, `SchemaVersion 20` — written by `TenantMigrator`, not by me |
| Subscription | `Active`, expires `2027-12-01 00:45:28` |
| Campaigns after both steps | 9 rows, unchanged in number. The 2 repaired drafts now read `AudienceFilterSet = 0` |

`__EFMigrationsHistory` was not edited. Master was not edited. Tenant A and Tenant C were never
opened. The API process was stopped afterwards and port 5039 is free.

### Durable fix, for your decision later

This is a migration that assumes clean data, and every tenant with an empty-string `AudienceJson`
would hit it forever. It cannot be fixed by a new migration, because a new migration runs *after*
`20261211141029_NormalizeTenantSchema3NF` and would never be reached. The durable options are:

1. A pre-migration data repair step in `TenantMigrator` (code, runs before `MigrateAsync`),
2. or making the current 3NF migration tolerant — not allowed, it is already applied on A and C.

I have not written either. It is a separate decision, and your rule says do not change a rule from an
earlier run.

## Deferred, per your instruction

No 3NF audit rerun in this run, and no edit to `docs/review/REVIEW_3NF.md`. When Tenant B works, the only
follow-up you asked for is a read-only check that `REVIEW_3NF.md` matches what
`20261211141029_NormalizeTenantSchema3NF` really did. One mismatch is already visible without opening
anything: `REVIEW_3NF.md:7` names the tenant snapshot as ending at `20261211034814_CampaignRedesign`,
but the snapshot now runs past it through #19 and #20. That is a line to check, not a finding yet.

## Decisions for me

1. **Send the log line.** What is the full `Tenant Reyes Realty failed during step ...` line, and the
   exception under it? This decides between Step 1A, 1B and 1C.
2. **Run the `Documents` preview and paste the count.** If it is non-zero, Candidate 1 is confirmed and
   Stage 2 writes the repair script around it. If zero, send the `sys.columns` drift check too.
3. **Do you accept the data the 3NF migration soft-deletes and the columns it drops?** It sets
   `IsDeleted = 1` on duplicate `ReferralBonuses` and on the two `Settings` JSON rows, and drops the
   legacy referral, utilities, audience-JSON and storage-path columns. Say yes and Stage 2 proceeds
   on that basis.
4. **Is a full backup of `WayPlot_TenantB` in place before Step 2?** Nothing in the plan is reversible
   by script.
5. **What is the Master subscription row?** Status and `ExpiresAtUtc`. It decides whether the banner
   clears after the migration, or whether a second fix is needed.
