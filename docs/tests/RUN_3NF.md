# Run 3NF — Verification Checklist

Manual and SQL verification checklist for the Practical 3NF normalization (`copilot/3nf-fixes`).
Automated builds, unit tests, and EF Core model-parity checks ran without opening a database or starting the app/API; the live checks below remain to be executed by the operator.

## 1. Master Database Migration (`20261211141025_NormalizeMasterSchema`)

- [ ] Back up `WayPlot_Master`.
- [ ] Run `docs/sql/master_3nf.sql` against `WayPlot_Master`, then run it a **second time** immediately and confirm zero errors (idempotency check).
- [ ] Verify `Tenants` no longer has `PlanId` or `ExpiresAtUtc`, and `AspNetUsers` no longer has `BranchId`.
- [ ] Verify every previously active/suspended tenant has a current row in `Subscriptions` with matching `PlanId`, `ExpiresAtUtc`, and `Status = N'Suspended'` where the tenant was previously suspended.
- [ ] Verify `TenantRegistrations` enforces:
  - `FK_TenantRegistrations_AspNetUsers_ReviewedByUserId` (invalid `ReviewedByUserId` refused).
  - `UX_TenantRegistrations_PendingEmail` (two `Pending` rows with the same email refused; `Approved`/`Rejected` history rows allowed).
  - `UX_TenantRegistrations_TenantId` (two rows linking to the same `TenantId` refused).
- [ ] Sign in to the app as `admin.a`, `admin.b`, `admin.c`, and `superadmin`:
  - Confirm `LoginResult.Tier` resolves from `Subscriptions -> Plans`.
  - Suspend a tenant in **Admin Panel** -> confirm `Tenants.Status` stays `Active`, `Subscriptions.Status = Suspended`, and the tenant logs in **read-only**.
  - Reactivate the tenant -> confirm writes work again.
  - Approve a pending **Tier C** registration -> confirm `TenantMigrator.ProvisionAsync` creates the Mandaluyong/Cavite branches using the registration's plan tier before creating the subscription.

## 2. Tenant Database Migration (`20261211141029_NormalizeTenantSchema3NF`)

- [ ] Back up each tenant database (`WayPlot_TenantA`, `WayPlot_TenantB`, `WayPlot_TenantC`, and any cloud tenant DB).
- [ ] Run `docs/sql/tenant_3nf.sql` against a tenant DB, then run it a **second time** immediately and confirm zero errors (idempotency check).
- [ ] Verify `SELECT COUNT(*) FROM sys.tables WHERE name <> '__EFMigrationsHistory'` returns **35**.
- [ ] Verify `BranchId` exists ONLY on the 7 root tables (`Staffs`, `Parcels`, `Contacts`, `Leads`, `Deals`, `Campaigns`, `ServiceCases`) and every one has an FK to `Branches(Id)`.
- [ ] Verify history backfill on an existing populated tenant DB:
  - `ActionDismissals` contains migrated dismissals from `Settings['action-dismissals.v1']` (old `Settings` row soft-deleted).
  - `CommissionRuleVersions`, `CommissionRuleAgentOverrides`, and `CommissionRuleParcelOverrides` contain migrated history from `Settings['deals.commission-rules']` (old `Settings` row soft-deleted).
  - `Utilities` and `ParcelUtilities` contain tokenized utilities from `Parcels.Utilities`.
  - `ExternalReferrers`, `ContactReferrals`, and `ReferralBonuses.{ReferrerKind, ExternalReferrerId}` reflect existing contact/staff/external referrers.
  - `CampaignFilterParcels`, `CampaignFilterTemperatures`, `Campaigns.{AudienceFilterSet, AudienceFilterSource}` reflect existing `Campaigns.AudienceJson`.
  - `Commissions.RecipientKind` is `Company` where `RecipientStaffId IS NULL` and `Staff` otherwise.
- [ ] Verify SQL CHECK and unique constraints refuse invalid rows:
  - `CK_ContactReferrals_ExactlyOneReferrer`: self-referral (`ContactId = ReferrerContactId`) or two non-null referrer FKs refused.
  - `CK_ReferralBonuses_ExactlyOneReferrer` & `UX_ReferralBonuses_DealId`: mismatched `ReferrerKind` or second active bonus on same deal refused.
  - `CK_Documents_TypeMatchesTarget`: `DocumentType = 'Title'` attached to a `DealId` refused.
  - `CK_Commissions_RecipientKind`: `RecipientKind = 'Company'` with non-null `RecipientStaffId` refused.
  - `UX_Outbox_ChangeId`: duplicate `ChangeId` refused.

## 3. End-to-End Application Flows (UI + API)

- [ ] **Parcels (`N-10`):** Create and edit a parcel with `"Water, Electricity; Fiber"` -> reopen and confirm formatted utilities display cleanly and `Utilities` / `ParcelUtilities` rows exist without duplicates.
- [ ] **Contacts & Referrals (`N-03`, `N-04`):** Capture contacts with Contact, Staff, and External referrers; confirm a Closed deal creates a `ReferralBonus` with matching `ReferrerKind`, FK, and `ReferrerName` snapshot.
- [ ] **Commission Rules & Payouts (`N-17`, `N-12`):** Open Commission Rules as Tenant Admin, add an Agent override and a Parcel override, save, reload dialog, confirm overrides appear; verify Commissions list shows `"Company"`, `"Agent"`, `"BranchManager"` roles accurately and Tier C Branch Manager scoping works via `Deal.BranchId`.
- [ ] **Campaigns (`N-06`, `N-18`):** Create a draft, save an audience filtered by multiple parcels, temperature, and source, reopen and confirm filter and recipient count match `CampaignAudience`; verify Parcel map's promo log lists campaigns linked via `CampaignFilterParcels`.
- [ ] **Action Inbox (`N-17`):** Dismiss and Undo a reminder as an Agent; confirm the Tenant Admin's inbox is unaffected and rows persist in `ActionDismissals`.
- [ ] **Landowner Payouts & Documents (`N-08`, `N-11`):** Record a landowner payout and upload both a Deal document and a Parcel document + Parcel photo; confirm all list and open cleanly without `OwnerId` or `StoragePath`.
