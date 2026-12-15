# Phase 5 — N-14: `MessageLogs.Kind` must match its target

Status: implemented, uncommitted. Visual review not needed (schema only). Visual review deferred (S16).

## The defect (review N-14)

`MessageLogs` has three columns that describe one thing: `Kind` (`Promo` / `PaymentReminder`),
`CampaignId` and `DealId`. The application always wrote them consistently, but nothing in the
database stopped a row from saying `Promo` while holding a `DealId`, or `PaymentReminder` with no
`DealId`. Any future query or import could then trust neither column.

## The fix

One CHECK constraint, added by one migration:

```sql
CK_MessageLogs_KindTarget
CHECK (([Kind] = N'Promo' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL)
    OR ([Kind] = N'PaymentReminder' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL))
```

| Item | Value |
| --- | --- |
| Model | `TenantDbContext`, `Entity<MessageLog>`: `ToTable(table => table.HasCheckConstraint(...))` |
| Migration | `20261210153514_Phase5MessageLogKindTarget` (additive; `Up` adds the CHECK, `Down` drops it) |
| Migrator pin | `TenantMigrator.ExpectedLastMigration = "20261210153514_Phase5MessageLogKindTarget"` |
| SQL script | `docs/sql/phase5.sql`, idempotent, guard on `__EFMigrationsHistory` |
| Test | `WayPlot.Tests/Campaigns/MessageLogConstraintTests.cs`, 2 tests |

## Existing data

Checked before the constraint was added. Rows that break the rule on each tenant database:

| Database | Rows that break the rule | Message log rows |
| --- | --- | --- |
| `WayPlot_TenantA` | 0 | 0 |
| `WayPlot_TenantB` | 0 | 13 |
| `WayPlot_TenantC` | 0 | 0 |

## Automated checks

| Command | Result |
| --- | --- |
| `dotnet build WayPlot` | 0 warnings, 0 errors |
| `dotnet build WayPlot.api` | 0 warnings, 0 errors |
| `dotnet test WayPlot.Tests` | see the run report in the answer |

Test 1 reads the design-time model and finds exactly one check constraint on `MessageLog`, with the
name and SQL above. Test 2 asserts this migration is the newest tenant migration, so the migrator pin
and the migration folder cannot drift apart quietly.

## Manual checklist

1. Run `docs/sql/phase5.sql` on a copy of a tenant database.
   - [ ] It finishes without error and `__EFMigrationsHistory` has the new row.
   - [ ] Running it a second time changes nothing.
2. In SSMS, try to insert a `PaymentReminder` row with a `CampaignId` and no `DealId`.
   - [ ] SQL Server refuses it with `CK_MessageLogs_KindTarget`.
3. Try a `Promo` row with both a `CampaignId` and a `DealId`.
   - [ ] Refused.
4. Export an approved campaign and text a payment reminder, through the app.
   - [ ] Both succeed: the app already wrote the two shapes the constraint allows.

## What I could not verify

- Visual review deferred (S16). No screen is involved in this phase.
- The constraint was applied to the three local tenant databases, but the insert-failure cases in the
  checklist were not run against them. Only the presence of the constraint was checked.
