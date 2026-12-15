# Run LIVE-FIX — the LIVE1 defects L1 to L5

Branch: `copilot/live-fixes`, from `copilot/live-test` (`27acc26`). No migration, no new package, no
enum change, nothing committed. The defects come from
[LIVE_TEST_B_C_SA.md](../review/LIVE_TEST_B_C_SA.md).

LocalDB only. Do not touch Tenant A.

## L1 — a newly approved tenant opens an empty workspace with a seeding error

**Cause.** `LoginForm.btnSignIn_Click` called `TenantSeeder.SeedAsync` on every sign-in by any role
except Super Admin. `SeedAsync` prepared the demo set whenever the tenant database had no parcels, and
`SeedCoreAsync` needs an active Agent. Registration approval creates only a Tenant Admin, so every
approved tenant was seeded, failed, and showed the "Demo data stopped early" message.

**Rule now.** Demo seeding runs only for the three tenants in `Db1SeedSpec.DatabaseNames`
(`WayPlot_TenantA`, `WayPlot_TenantB`, `WayPlot_TenantC`). A tenant created by approval never seeds
and never shows a seeding error.

**Check.**

1. Sign in as `superadmin`. In **Admin Panel -> Registrations**, submit a new registration from the
   sign-in screen first (**Register your business**), then approve it with "Payment received" and 1
   paid month.
2. Sign in with the new admin username and the one-time password.
3. Expect: no "Demo data stopped early" message, no message box at all, and a normal Tier B workspace.
   The Parcel map is empty ("No parcels have a map position yet."), Contacts is empty, and every tab
   opens. No seeding error is shown at a later sign-in either.
4. Sign in as `admin.b`. Expect: the demo data is unchanged and the parcels are still there, so the
   demo tenants still seed (and still expand by 40 records in Development when the workspace is new).
5. Sign in again as the new admin. Expect: the workspace opens clean with no error.
6. Leave the QA tenant's partial demo rows in place for review; do not reset them.

**A seed that fails** now clears its `demo.seed-state` / `demo.expansion-40-state` marks instead of
leaving `InProgress` behind, so a later sign-in can try again rather than being refused.

## L2 — "Register your business" is covered by the footer

**Cause.** The credentials card is docked `Fill` beside the brand panel, so the content host reports
no preferred height. `FitToContent()` sized the dialog from the host alone and the register link, the
last row of the card, landed under the footer.

**Check.**

1. Start the desktop app at the normal 100 % scale. Expect: **Register your business** is fully
   visible under the Password field inside the card, is not covered by the footer, and the mouse
   pointer shows a hand over it.
2. Click it. Expect: the **Register your business** dialog opens. Close it with Cancel.
3. Set Windows display scale to 125 % (sign out and back in or restart the app), then repeat steps 1
   and 2. Expect: the same link, fully visible and clickable, and no other control moved or restyled.

## L3 — "Create campaign from this" is offered and then refused

**Answer for Agents.** An Agent cannot open **Business intelligence**. In `AppModules.Build` the
`intelligence` module lists `Roles.TenantAdmin, Roles.BranchManager` only. An Agent gets
**My performance** (`my-performance`, `Personal = true`): the same view and calculator, forced to the
caller, with no agent filter and no "Top agents" chart. Drafting a campaign is Agent work
(`CampaignService.CanWrite` = `features.Actions && access.CanOperationalWork`), and the hand-off on
**My performance** is wired because the Agent workspace has a Campaigns screen. So the button now
works end to end for an Agent and is hidden from a Tenant Admin.

**Rule now.** The dashboard drives both BI dialogs with
`BusinessIntelligencePresenter.CanOfferCreateCampaign(hasCampaignsScreen, canOperationalWork)`, and
`AppModules` sets `BusinessIntelligenceView.CanCreateCampaign` from
`TenantAccessPolicy.CanOperationalWork` — the same policy the campaign service uses. A role that may
never draft a campaign does not see the button.

**Check.**

1. Sign in as `admin.b` (Tenant Admin, Tier B). Open **Business intelligence**, open the **Closed
   value** KPI and the **Deals by status** chart. Expect: no **Create campaign from this** button in
   either dialog; **Close** is the only footer button.
2. Sign in as `ana.b` (Agent). Open **My performance**, open a KPI and a chart. Expect: **Create
   campaign from this** appears after a row is selected, and clicking it opens **Campaigns** with a
   new draft whose reason is the row's own text. Save or cancel the draft.
3. Sign in as `mgr.mandaluyong.c` (Branch Manager, Tier C). Expect: no **Create campaign from this**
   button; Branch Managers are read-only.

## L4 — the tenant list has no schema version

`TenantSubscriptionRow.SchemaVersion` was already in the contract and already filled by
`PlatformAdminService.ListTenantsAsync`, so no contract or API change was needed. The Admin Panel
Tenants grid now shows a read-only **Schema version** column after **Tenant status**.

**Check.**

1. Sign in as `superadmin`. Open **Admin Panel -> Tenants and subscriptions**.
2. Expect: a **Schema version** column. Reyes Realty, Bayside Developers and the previously approved
   QA tenant show 20; nothing is editable.
3. The number matches `SELECT Name, SchemaVersion FROM dbo.Tenants ORDER BY Name` in
   `WayPlot_Master`.

## L5 — the Review queue order and the "Open cases" group

**Documented design.** `docs/DESIGN_CONTRACT.md` describes the Review queue as "unconfirmed Closed
requests and payments awaiting confirmation" and the complaint list as
`ServiceCaseService.ListOpenComplaintsAsync()`, "unresolved complaints in the caller's scope". It
says nothing about group order and does not name an "Open cases" group.
`docs/tests/SERVICE_CASES.md` says only that "Open complaints are listed in Review" and that review,
assign and resolve happen there. `docs/DESIGN_CONTRACT.md` lists the "archived cases" read as a
separate Tenant Admin capability.

**Decision.** The B7 expectation (complaints first, an "Open cases" group) appears only in the LIVE1
test script; no document states it. The current behaviour therefore does not contradict the docs, so
this run changes nothing. If the order is a product rule, state it in the contract and it becomes a
one-line change in `AdminReviewView.LoadAsync`.

**Check.** Sign in as `admin.b` and open **Review**. Expect the five groups as they are today: closed
requests, payments, commissions and referral bonuses, open complaints, archived cases. Nothing was
changed, so this is a confirmation step only.

## Regression checks

- `dotnet build WayPlot/WayPlot.csproj` and `dotnet build WayPlot.api/WayPlot.api.csproj`.
- `dotnet test WayPlot.Tests/WayPlot.Tests.csproj --blame-hang --blame-hang-timeout 120s`.
- New tests: `WayPlot.Tests/Common/DemoSeedPolicyTests.cs`,
  `WayPlot.Tests/UI/LoginLayoutTests.cs`, `WayPlot.Tests/BusinessIntelligence/BiCampaignButtonTests.cs`.
