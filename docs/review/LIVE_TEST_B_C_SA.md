# LIVE1: Live system test, Super Admin, Tenant B and Tenant C

Date: 13 December 2026. Branch: `copilot/live-test`. Result: the test is partial. Tests A1 to A7, B1 to B7 and part of D1 ran. Tests B8 to B12, all of C and D2 did not run.

## 1. Environment

Before the branch was created, five untracked files from the earlier CLOUD1 run were committed on `copilot/cloud-scripts` with the owner's approval (commit `216e6ef`). The branch `copilot/live-test` was then created from it, so the tree was clean.

Read-only SQL on `(localdb)\MSSQLLocalDB`, database `WayPlot_Master`:

| Tenant | Status | SchemaVersion | Database | Plan | Subscription | Expires |
|---|---|---|---|---|---|---|
| Bayside Developers | Active | 20 | WayPlot_TenantC | Tier C | Active | 2027-11-24 |
| Reyes Realty | Active | 20 | WayPlot_TenantB | Tier B | Active | 2027-12-01 |
| Santos Land Brokers | Active | 20 | WayPlot_TenantA | Tier A | Active | 2027-11-24 |

Both tenant databases report 20 applied migrations, last `20261211150109_AddBranchCommissionSplits`. Tenant B and Tenant C were Active, so the test continued. Tenant A was not used and not changed.

Master baseline for A2: 3 tenants, all Active; 1 tenant per tier, 3 Active subscriptions, 0 pending registrations, 0 subscriptions expiring within 30 days.

API: `dotnet run --project WayPlot.api --launch-profile http`, output in `%TEMP%\live1\live1_api.log`. The JWT key was a random value set in the API process only and was not written to any file. The log shows no startup error. The desktop app ran from `WayPlot\bin\Debug\net10.0-windows\WayPlot.exe` with the committed `appsettings.json` (all `Api:Use*Api` switches at their default true values). No `Api__Use*Api` variable was set.

Super Admin login: the seeder creates the `superadmin` account. Its password is not copied here; it is the shared demo password in `MasterSeeder.cs`.

Screenshots are in `docs/review/screenshots/`.

## 2. Results

| Test | Result | Screenshot | Notes |
|---|---|---|---|
| A1 | PASS | superadmin_overview.png | The only navigation item is Admin Panel. No Contacts, Deals, Campaigns or BI tabs. |
| A2 | PASS | superadmin_overview.png | 3 tenants, 3 Active, 0 Provisioning, 0 Suspended, 0 Failed, 0 pending registrations, 3 Active subscriptions, 0 expiring in 30 days, 1 tenant per tier, 0 behind latest schema, MRR 9,500.00. All equal the SQL counts. |
| A3 | PARTIAL | superadmin_tenants.png | Reyes Realty (Tier B) and Bayside Developers (Tier C) are Active. The list has no schema version column, so the per-tenant schema version is not shown. The Overview row "Behind latest schema" is 0. |
| A4 | PASS | superadmin_plans.png, superadmin_plan_dialog.png | Three plans listed. "New plan..." opened the New plan dialog. It was closed with Escape and nothing was saved. |
| A5 | PASS | a5_registration_submitted.png, superadmin_registrations.png | "QA Test Realty", plan Tier B, reference QA-REF-001 was submitted from the sign-in screen. Registrations then showed it as Pending. The link itself was not visible; it was invoked through UI Automation (see L2). |
| A6 | PASS | a6_approve_dialog.png, a6_after_approve.png | Approved with "Payment received" ticked and 1 paid month. The Tenant created dialog showed the admin username `qa.test.realty`, the one-time password (not copied here) and "Paid until Jan 13, 2027". SQL: tenant Active, SchemaVersion 20, database `WayPlot_qa_test_realty_4f356c6b`, subscription Active to 2027-01-13, registration Approved. |
| A7 | FAIL | a7_seed_message.png, a7_workspace.png | Sign-in with the new admin showed the modal message "Demo data stopped early. An active Agent is required to seed the demo leads and deals. Use Reset demo data to start clean." After OK the workspace opened with Tier B tabs and no read-only banner, but it was empty ("No parcels have a map position yet."). See L1. |
| A8 | BLOCKED | a8_suspend_full.png, a8_state5.png | The Suspend prompt opened, but it accepted neither typed text nor mouse clicks from the automation. The 30-second limit passed three times. The app was killed and restarted by PID. The tenant was still Active afterwards (SQL), so the suspend, the read-only banner and the reactivate were not tested. |
| A9 | PASS | superadmin_overview.png, superadmin_tenants.png | Super Admin navigation has no customer, deal or money record screen. The only tenant data is the platform tables. |
| B1 | PASS | b1_adminb.png | admin.b opened Reyes Realty with no read-only banner. Tabs: Parcel map, Contacts, Pipeline summary, Deals & payments, Commissions, Business intelligence, Actions, Campaigns, Team, Review. No Branching tab. |
| B2 | PASS | b2_campaigns.png, b2_campaign_selected.png | Approve, Reject and Refresh exist. No "New campaign". Selected testing2: Status Approved, Reason "No reason given.", Parcel Buhangin Lot 3, Channel Sms, Valid from 29 Nov 2026, Valid until 29 Dec 2026, Recipients "Not counted yet.", Goal "No goal set.", Promotions "No promotions selected." There is no baseline field on the card. |
| B3 | PARTIAL | b3_bi.png, b3_chart_enlarged.png, b3_kpi_dialog.png, b3_custom_range3.png | The "Deals by status" chart opened as an enlarged view with a 3-row table, a plain-English "Selected row" panel ("What this is / How it is worked out / What a Tenant Admin can do") and Close. The "Closed value" KPI opened "Confirmed collections" with a 9-row table, the same analysis panel and "Total collected: 12,389,939.00". "Use a custom date range" was ticked and the form refreshed with 11/1/2026 to 12/1/2026. The Customer satisfaction KPI was not opened; it is below the fold. |
| B4 | FAIL | b3_kpi_dialog.png, b4_create_campaign_click.png | "Create campaign from this" is visible and enabled for the Tenant Admin. Clicking it moved to Campaigns and showed the exact message "You do not have permission to do that." See L3. |
| B5 | PARTIAL | b_grp1_Actions.png | The Actions inbox has no "Prepare reminder". It has "Edit the reminder periods", Refresh and Dismiss. The rules dialog was not opened. |
| B6 | PARTIAL | b_grp1_Contacts.png | Contacts has Search, the All/Customers/Clients/Landowners filters and an agent filter. No "New contact" and no "Import CSV". A contact card was not opened, so the Feedback & cases section was not checked. |
| B7 | FAIL | b_grp1_Review.png | Review shows 1 closed request, 11 commissions, 5 open complaints and 2 archived cases. There is no "Open cases" group. Commissions come before complaints, and the first complaint row is "In review" before the "Open" rows. See L5. |
| B8 to B12 | NOT TESTED | - | ana.b was not signed in. |
| C1 to C8 | NOT TESTED | - | Tenant C was not tested. |
| D1 | PARTIAL | d1_signout_prompt.png | The "Sign out" prompt appears and asks for confirmation. Signing out and signing in again as another user in the same app run worked for superadmin, admin.b and qa.test.realty. Window resizing was not tested. |
| D2 | NOT TESTED | - | No small or 125 percent window check was done. |

## 3. Defects

### L1. A new tenant cannot open a working workspace (Blocker)

Role: Tenant Admin of an approved tenant. Screens: sign-in, Parcel map.

Steps: approve a registration, sign in with the one-time admin credentials.

Expected: the workspace opens with demo data.
Actual: a modal message appears: "Demo data stopped early. An active Agent is required to seed the demo leads and deals. Use Reset demo data to start clean." The workspace then opens empty. The Parcel map shows "No parcels have a map position yet." and Contacts is empty.

Screenshot: `a7_seed_message.png`, `a7_workspace.png`.

The seeder needs an active Agent, but approval creates only a Tenant Admin. So every newly approved tenant starts with this error.

### L2. "Register your business" is not visible on the sign-in screen (Major)

Role: public user. Screen: sign-in.

Expected: a link to register a business.
Actual: the link exists in the control tree at the bottom edge of the credentials card, but the footer panel covers it, so no link is drawn. It could only be reached with UI Automation.

Screenshot: `a5_login_again.png`, `probe_login.png`.

### L3. "Create campaign from this" is offered and then refused (Major)

Role: Tenant Admin (Tier B). Screen: Business intelligence, KPI row dialog.

Steps: open Business intelligence, open the Closed value KPI, click "Create campaign from this".

Expected: the button is muted with a reason, or it is hidden.
Actual: the button is enabled. Clicking it moves to Campaigns and shows "You do not have permission to do that."

Screenshot: `b3_kpi_dialog.png`, `b4_create_campaign_click.png`.

### L4. The tenant list has no schema version column (Minor)

Role: Super Admin. Screen: Admin Panel, Tenants and subscriptions.

Steps: open the Tenants and subscriptions tab.

Expected (test A3): each tenant shows its schema version.
Actual: columns are Tenant, Plan, Tier, Tenant status, Subscription, Paid until, Days left, Monthly price, Suspended reason. There is no schema version column, and no per-tenant schema detail.

Screenshot: `superadmin_tenants.png`.

### L5. The Review queue puts commissions before complaints (Minor)

Role: Tenant Admin. Screen: Review.

Steps: open Review.

Expected (test B7): an "Open cases" group, with complaints first.
Actual: groups are "Closed requests waiting for confirmation (1)", "Commissions and referral bonuses pending or approved (11)", "Open complaints (5)", "Archived cases (2)". Commissions come first. Inside the complaint group the "In review" row comes before the "Open" rows.

Screenshot: `b_grp1_Review.png`.

## 4. Data created by the test

| Item | Value |
|---|---|
| Tenant | QA Test Realty, Active, SchemaVersion 20, database `WayPlot_qa_test_realty_4f356c6b` |
| Plan | Tier B, 3,000.00 per month |
| Subscription | Active, 1 paid month, expires 2027-01-13, payment reference QA-REF-001 |
| Registration | QA Test Realty, contact QA Contact, qa.test.realty@example.com, 09171234567, plan Tier B, reference QA-REF-001, status Approved |
| Login | `qa.test.realty` (temporary password shown once, not recorded in this report) |
| Tenant database content | Partial demo data written by the failed seed (see L1) |

Nothing was deleted.

## 5. What was not tested

- B8 to B12: ana.b screens, the two repaired draft campaigns, draft creation and submission, feedback, inquiry and complaint cases, and the agent's refusal to resolve.
- C1 to C8: all Tenant C screens, the branch manager scope and summaries, the branch-limited lists, the Tier C drawing toolbar, the Tier C deal actions and Tier C Campaigns and BI.
- B3 Customer satisfaction KPI and B5 reminder rules dialog and B6 contact card: each needs more screen navigation.
- A8: the suspend and reactivate flow. The prompt did not accept input from the automation. A person should check this by hand.
- D2: window size checks.
- The Leaflet map content: UI Automation cannot read WebView2. Map content is NOT TESTABLE. Only the surrounding controls were checked.
- The To date accepted "11/30/2026" as 12/1/2026 during automation. This may be an automation artifact, not a defect. A person should check the date field by hand.

## 6. Cleanup

- The desktop app and the API were stopped (`taskkill` by PID, exit code 0). `netstat` shows no LISTENING socket on 5039, only a TIME_WAIT entry for the closed connection.
- Nothing was staged, committed, pushed or merged. Branch `copilot/live-test`. Untracked: `docs/review/screenshots/` and this report.
- Temporary automation scripts and logs are in `%TEMP%\live1` and are not in the repository.
- No cloud credential was read or printed. The JWT key was never printed or saved.
