# REVIEW_3NF.md versus the 3NF migration — where they disagree

Read-only comparison. `docs/review/REVIEW_3NF.md` was **not** edited.

- Review audited: `docs/review/REVIEW_3NF.md`, dated 2026-12-11, on branch `copilot/tree-cleanup`.
- Migration compared: `WayPlot.infrastructure/Migrations/Tenant/20261211141029_NormalizeTenantSchema3NF.cs`,
  plus `20261211034814_CampaignRedesign.cs` and `20261211150109_AddBranchCommissionSplits.cs`.
- Snapshot compared: `20261211150109_AddBranchCommissionSplits.Designer.cs`, which has **36** `b.ToTable` entries.

## A. Facts that are out of date

| # | Where | The review says | Reality now | Evidence |
| --- | --- | --- | --- | --- |
| A1 | Header, line 7 | Tenant snapshot runs "through `20261211034814_CampaignRedesign`" | It runs through `20261211150109_AddBranchCommissionSplits` | `TenantDbContextModelSnapshot.cs`; the last Designer is `20261211150109_AddBranchCommissionSplits.Designer.cs` |
| A2 | Header, line 6 | Master snapshot runs "through `20261211063649_AddTenantRegistrations`" | It runs through `20261211141025_NormalizeMasterSchema` | `Migrations/Master/20261211141025_NormalizeMasterSchema.Designer.cs` |
| A3 | Header, line 8 | "all 2 Master + 18 Tenant migrations" | 3 Master and 20 Tenant migrations | file counts in both migration folders |
| A4 | Section 1 table, "Tenant" row | 25 modeled tables, 26 physical | 36 modeled, 37 physical with `__EFMigrationsHistory` | 36 `b.ToTable` entries; 10 tables added by the 3NF migration |
| A5 | Section 7, "Table Counts Before vs After" | Tenant 25 now, 39 after; total 36 now, 50 after | Tenant is 36 now; the migration adds 10 tables, so "after" for the migration is 36 | 10 `CreateTable` calls in the 3NF migration; 36 in the snapshot |
| A6 | Section 7 "After" tenant list | Lists 14 new tables, including `Parties`, `ActiveParcelDeals`, `PipelineStageVersions`, `PipelineStageVersionItems` | Only 10 new tables exist: `ActionDismissals`, `CampaignFilterParcels`, `CampaignFilterTemperatures`, `CommissionRuleVersions`, `CommissionRuleAgentOverrides`, `CommissionRuleParcelOverrides`, `ContactReferrals`, `ExternalReferrers`, `ParcelUtilities`, `Utilities`. The other 4 tables were proposed, not built | `CreateTable` calls in the 3NF migration |
| A7 | Section 6 tally | "14 Open", N-03/N-04/N-06/N-08/N-10/N-11/N-12/N-15/N-17/N-18/N-19 open or partly open | The 3NF migration closes or partly closes most of them. See section B | 3NF migration Phases 1-4 |

## B. Findings the review still calls open, but the migration acts on

| ID | Review status | What the migration does | Where in the migration |
| --- | --- | --- | --- |
| N-03 Contacts referrer arc | "Open" (line 210 lists the 4 `Referrer*` columns as present) | Creates `ContactReferrals` and `ExternalReferrers`, backfills both from the 4 contact columns, then drops all 4 | Phase 1 `CreateTable`, Phase 2d, Phase 3 `DropColumn` for `Contacts.ReferrerContactId`, `ReferrerName`, `ReferrerPhone`, `ReferrerStaffId` |
| N-04 ReferralBonuses arc | "Open" (line 288) | Adds `ReferrerKind`, `ExternalReferrerId`, the `Contact` FK, `CK_ReferralBonuses_ExactlyOneReferrer`, and unique `UX_ReferralBonuses_DealId`; backfills and soft-deletes duplicates | Phase 1 `AddColumn`, Phase 2e, Phase 4 |
| N-06 AudienceJson and RecipientCount | "Partly fixed … still open" | Drops `Campaigns.AudienceJson` and `Campaigns.RecipientCount`, adds `CampaignFilterParcels`, `CampaignFilterTemperatures`, `AudienceFilterSet`, `AudienceFilterSource`, all backfilled from the JSON | Phase 1, Phase 2f, Phase 3 |
| N-08 LandownerPayouts.OwnerId | "Open" (line 317) | Drops `LandownerPayouts.OwnerId` and `FK_LandownerPayouts_Owners_OwnerId` | Phase 3, `DropColumn` and `DropForeignKey` |
| N-10 Parcels.Utilities | "Open" | Creates `Utilities` and `ParcelUtilities`, splits the string into rows, drops `Parcels.Utilities` | Phase 1, Phase 2c, Phase 3 |
| N-11 StoragePath, documents CHECK | "Open" (line 300) | Drops `StoragePath` on `Documents` and `ParcelPhotos`, adds `CK_Documents_TypeMatchesTarget` | Phase 3, Phase 4 |
| N-12 Commissions.RecipientRole | "Open" | Adds `RecipientKind`, backfills it from `RecipientStaffId`, adds `CK_Commissions_RecipientKind`, drops `RecipientRole` | Phase 1, Phase 2g, Phase 3, Phase 4 |
| N-15 BranchId without FK | "Open (expanded)" | Adds `BranchId` FKs and indexes on `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`, nulls dangling values first, and drops `BranchId` from 17 child tables | Phase 2h, Phase 3, Phase 4 |
| N-17 Settings JSON | "Open (expanded)" | Extracts `action-dismissals.v1` into `ActionDismissals`, and `deals.commission-rules` into `CommissionRuleVersions` + 2 override junctions; soft-deletes both `Settings` rows afterwards | Phase 1, Phase 2a, Phase 2b |
| N-18 CampaignAudience redundancies | "New", proposed as future work | Drops `CampaignAudience.Channel`, `CampaignAudience.ConsentSnapshotAtUtc` and the index `UX_CampaignAudience_Campaign_Contact_Channel` | Phase 3 |
| N-19 Outbox and Campaign Staff FKs | "New" | Adds `UX_Outbox_ChangeId` and the 3 `Campaigns` Staff FKs | Phase 1 (`UX_Outbox_ChangeId` index after the ChangeId dedupe), Phase 4 |

## C. Places where the review is internally inconsistent with the migration

| # | Where | Problem |
| --- | --- | --- |
| C1 | Line 329, table `Campaigns` | Lists `AudienceJson` and `RecipientCount` as current non-key columns and calls the 1NF verdict a FAIL. Both are dropped by the migration, so the verdict describes a schema that no longer exists |
| C2 | Line 333 | `1NF: FAIL (N-06 AudienceJson)` — the same, after the migration |
| C3 | Findings table, N-06 row | The proposed fix ("Replace `AudienceJson` … drop derived `RecipientCount`") is written as future work in the same document that elsewhere marks N-06 "Fixed" (line 638). The migration settles it |
| C4 | Findings table, N-18 row | Proposes dropping `Channel`, `ConsentSnapshotAtUtc` and the legacy index. The migration already does exactly that, so the row reads as open work when it is done |
| C5 | Line 287 / S-09 | Says `ReferrerName` is a "valid once the referrer FK/arc (N-04) is fixed" snapshot. N-04 is now fixed by the migration, so the caveat is stale but harmless |
| C6 | Section 1, Master row | Says 11 modeled, 12 physical. Still correct: the Master snapshot has 11 `b.ToTable` entries. No drift here |

## D. What the review says that the migration really does

These agree, and are listed so the list above is not read as "everything is wrong":

- The 10 new tenant tables are `BaseEntity`-shaped with `Version`, `SyncStatus` and `IsDeleted`.
- `CampaignAudience` keeps `ConsentSmsAtSelection`, `ConsentEmailAtSelection` and `SelectedAtUtc`
  (S-12) while losing `Channel` and `ConsentSnapshotAtUtc` (N-18), on the `(CampaignId, ContactId)`
  unique index.
- `ReferralBonuses.ReferrerName` is kept as the S-09 snapshot, only shortened to `nvarchar(150)`.
- `Campaigns.BaselineSnapshot`, `BaselineMeasure` and `MetricsSnapshotAtDelete` are untouched (S-10, S-11).
- `MessageLogs.Address` is untouched (S-13).
- `Parcels.AreaSqm` is untouched (S-04).

## E. Not checked

- The review's SQL Server column names and line references were not verified one by one against the
  database. Only the snapshot and the migration files were read.
- The review's recommendation table (M-01, M-02, N-01, N-02, N-07, N-09, N-13, N-16) was not
  compared line by line; those findings look untouched by the 3NF migration, so no drift is claimed
  for them here.
