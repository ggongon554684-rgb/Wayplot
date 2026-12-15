# Manual Live Verification Checklist — Run TIER-C (Branching & Cross-Branch Roll-Up)

**Branch:** `copilot/tier-c-branching`
**Migration:** `20261211150109_AddBranchCommissionSplits` (`docs/sql/tier_c_branching.sql`)
**API Switch:** `Api:UseBranchesApi = true` in `WayPlot/appsettings.json` (all 17 switches ON)

---

## 1. Automated checks (verified in build/test)

- `WayPlot.infrastructure` tenant model adds `BranchCommissionSplits` (36 tenant tables, `Restrict` FK, `UX_BranchCommissionSplits_BranchId` filtered unique index, `CK_BranchCommissionSplits_PercentRange`, `CK_BranchCommissionSplits_Total` enforcing `Company + Branch + Agent = 100`).
- `dotnet ef migrations has-pending-model-changes` clean on both `TenantDbContext` and `MasterDbContext`.
- `BranchService` CRUD, duplicate name refusal, `Version` conflict refusal, deactivation blockers (active staff, parcels, open leads, active deals), 100% split validation, Tier C gating, and role boundaries verified by unit tests.
- `CommissionService` applies a branch's configured `BranchCommissionSplit` on Closed deal confirmation and falls back to workspace commission rules when no branch split exists.
- `BusinessIntelligenceService` / `BiCalculator` Tier C roll-up chart (`branches-rollup`), drilldown table, and single-branch filtering verified by unit tests.
- `BranchesController` `[Authorize]` attributes and `ApiBranchService` HTTP routes verified; `BranchesView` & `BranchNameDialog` pass `StructuralSmokeTests`; `ShellVisibilityCharacterizationTests` confirms `"branches"` is visible only to `TenantAdmin` and `BranchManager` in Tier C.

---

## 2. Live walkthrough — Tier C Tenant Admin (`admin.c`)

- [ ] Apply `docs/sql/tier_c_branching.sql` (or start `WayPlot.api` in Development so `TenantMigrator` applies `20261211150109_AddBranchCommissionSplits`).
- [ ] Sign in as `admin.c` (`Bayside Developers`, Tier C).
- [ ] Confirm **every Tier A and Tier B module** is visible (`Parcel map`, `Contacts`, `Pipeline summary`, `Deals & payments`, `Commissions`, `Business intelligence`, `Actions`, `Campaigns`, `Team`, `Review`) **plus** the **Branches** section containing **Branches & splits**.
- [ ] Open **Branches & splits**:
  - Confirm `Mandaluyong` and `Antipolo` appear with manager, active agent count, parcel count, and split summary.
  - Select `Mandaluyong` and confirm `mgr.mandaluyong.c` and `ana.c` appear under **Branch agents & manager**, and Mandaluyong parcels appear under **Branch parcels**.
  - Set Commission split to `50%` Company / `30%` Branch / `10%` Agent: confirm **Save split** stays muted with tooltip `The split adds up to 90%. Add 10% so it totals 100%.`
  - Change Agent % to `20%` (`50/30/20`, total 100%) and click **Save split** (`PUT /api/v1/branches/{id}/split`). Reload and confirm the split persists.
  - Create a new branch (`Cebu Office`, `POST /api/v1/branches`), rename it (`Cebu Main`, `PUT /api/v1/branches/{id}`), then try deactivating `Mandaluyong` and confirm it is refused with counts of active staff/parcels. Deactivate empty `Cebu Main` (`POST /api/v1/branches/{id}/deactivate`) and confirm it disappears.
- [ ] Confirm a Closed deal in `Mandaluyong` and verify on **Commissions** that Pending payouts use Mandaluyong's `50/30/20` split (50% Company, 30% `mgr.mandaluyong.c`, 20% `ana.c`), while a deal in `Antipolo` (no custom split) falls back to workspace commission rules.
- [ ] Open **Business intelligence** as `admin.c`:
  - Confirm the **Branch** dropdown shows `All branches (Roll-up)`, `Antipolo`, and `Mandaluyong`.
  - With `All branches (Roll-up)` selected, confirm the **Branches roll-up** chart appears; click it to open the enlarged table showing each branch's agents, open leads, closed deals, collected revenue, pipeline value, and pending payouts, and click a row to see plain-English analysis.
  - Switch **Branch** to `Mandaluyong`, then `Antipolo`: confirm KPIs, charts, agent list, and caption narrow to that branch.

---

## 3. Live walkthrough — Tier C Branch Manager (`mgr.mandaluyong.c`)

- [ ] Sign in as `mgr.mandaluyong.c`.
- [ ] Confirm **Branches & splits** shows **only `Mandaluyong`** with its agents, parcels, and commission split, and that **New branch**, **Rename**, **Deactivate**, and **Save split** are visible and muted with tooltip `Only the Tenant Admin can manage branches and commission splits.`
- [ ] Confirm **Team** is visible and offers the assignment card only.
- [ ] Confirm **Pipeline summary** and **Business intelligence** show Mandaluyong-only figures (no **Branch** dropdown, complaint details redacted).
- [ ] Confirm **Deals & payments** and **Commissions** show Mandaluyong-only collections and commissions, read-only.
- [ ] Open **Team**: confirm only the **Assign work in your branch** card shows (no staff list, **Add user**, **Company profile**, or **Reassign all from Agent**). Reassign a lead, a contact and a parcel to `ana.c`: each is accepted. Try an Antipolo record and `ben.c` as the destination: both are refused as outside the branch.
- [ ] On **Parcel map**, select a Mandaluyong parcel and confirm **Reassign** is enabled. Confirm **Change price** and **Archive** stay muted with `Only the Tenant Admin can ...`.

---

## 4. Tier A / Tier B & New Tier C Registration checks

- [ ] Sign in as `admin.a` (Tier A), `admin.b` (Tier B), and `ana.c` (Tier C Agent): confirm **Branches & splits** is hidden, and **Business intelligence** shows no **Branch** dropdown in Tier B.
- [ ] Sign in as `superadmin`, approve a **newly registered Tier C tenant** in **Admin Panel**, and confirm provisioning succeeds cleanly with zero demo branches/staff injected.
- [ ] Stop `WayPlot.api` while on **Branches & splits** and click **Refresh**: confirm clean message `Could not reach the server. Check the connection and try again.` with no crash.
