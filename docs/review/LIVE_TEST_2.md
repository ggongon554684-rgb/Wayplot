# LIVE2: Live test, second pass (Tier B, Tier C, fix verification)

Date: 13 December 2026. Branch: `copilot/live-test-2` (from `d05c234`). The test is partial: fix verification V1 to V4 and group B1 to B7 ran; B8 to B12, most of C and D1 did not run.

## 1. Environment

`git status --short` was not clean at the start because the LIVE-FIX (L1 to L5) work was uncommitted. On request it was committed on `copilot/live-fixes` as `d05c234` ("Fix the LIVE1 defects L1 to L5 and document them"), and `copilot/live-test-2` was created from it. The tree was clean for the test. Nothing was staged, committed or pushed during the test.

Both builds passed with 0 errors: `WayPlot.csproj` (build `d05c234`, one existing CS0108 warning in `CampaignAudienceDialog.cs`) and `WayPlot.api.csproj` (two NU1903 warnings).

Read-only SQL on `(localdb)\\MSSQLLocalDB`, database `WayPlot_Master`, before the test:

| Tenant | Status | SchemaVersion | Database | Subscription | Expires |
|---|---|---|---|---|---|
| Bayside Developers | Active | 20 | WayPlot_TenantC | Active | 2027-11-24 |
| Reyes Realty | Active | 20 | WayPlot_TenantB | Active | 2027-12-01 |
| Santos Land Brokers | Active | 20 | WayPlot_TenantA | Active | 2027-11-24 |
| QA Test Realty | Active | 20 | WayPlot_qa_test_realty_4f356c6b | Active | 2027-01-13 |

Tenant B and Tenant C were Active at version 20, so the test continued. Tenant A was not used or changed.

API: `dotnet run --project WayPlot.api --launch-profile http`, output in `%TEMP%\live2_api.log`. The JWT key was a random value set in the API process only and was not written to any file. The API was restarted once between login groups. Its log has no startup error, no warning and no exception. No `Api__Use*Api` variable was set. The desktop app ran from `WayPlot\bin\Debug\net10.0-windows\WayPlot.exe`, working directory of the build output.

Screenshots are in `docs/review/screenshots2/`.

### How the test was driven

The app was driven with UI Automation and Win32 messages from PowerShell. Two problems shaped the run:

- UI Automation hangs for a minute or more while a modal dialog is open, so dialogs were read with Win32 child-window enumeration and their buttons pressed with `BM_CLICK`.
- The app often could not take the foreground from the other programs on this computer, so a real mouse click could land in another program. Clicks were only sent after checking that the WayPlot window was the foreground window. Where that check failed, the step was recorded instead of guessed.

Screenshots were taken with `System.Drawing` from the app window (CopyFromScreen where the window was in front, `PrintWindow` where it was behind another window).

## 2. Results

| Test | Result | Screenshot | Notes |
|---|---|---|---|
| V1 | PASS | v1_login_default.png, v1_login_125.png, v1_register_dialog.png | "Register your business" is drawn in full above the footer at the default size (536x392) and at 125 percent (670x490). A click opens the "Register your business" dialog. The 125 percent check was a 1.25 times window resize; a 125 percent Windows display scale was not available without changing a system setting. |
| V2 | PASS | v2_sa_tenants.png | The tenants grid has a "Schema version" column between "Tenant status" and "Subscription". Every tenant shows 20, which matches the Master SELECT. The column header itself is clipped (defect D1). |
| V3 | PASS | v3_registration4_submitted.png, v3_new_tenant_workspace.png | Registration "QA Test Realty 4" (Tier B, reference QA3-REF-001) submitted, approved with "Payment received" and 1 paid month ("Paid until Jan 13, 2027"). Sign-in as the new admin opened the workspace with no seeding message and no read-only banner. Tabs: Parcel map, Contacts, Pipeline summary, Deals & payments, Commissions, Business intelligence, Actions, Campaigns, Team, Review. The map shows "No parcels have a map position yet." |
| V4 | PASS | v4_Contacts.png, v4_Campaigns.png, v4_Business_intelligence.png | Contacts, Campaigns and Business intelligence opened with no error dialog. |
| B1 | PASS | b1_adminb.png | admin.b tabs: Parcel map, Contacts, Pipeline summary, Deals & payments, Commissions, Business intelligence, Actions, Campaigns, Team, Review. No branch tab. No read-only banner. No seeding message. |
| B2 | PARTIAL | b2_bi.png, b2_chart_enlarged.png, b2_deals_by_status.png, b2_custom_range.png, b2_bi_csat_top.png | The "Confirmed collections" KPI opened with a 9-row table, "Total collected: 12,389,939.00", the plain-English "What this is / How it is worked out / What a Tenant Admin can do" panel and Close. The "Deals by status" chart opened as an enlarged view with a 7-row table and the same panel. "Custom range" set the period to 13 Dec 2026 to 13 Dec 2026 and the form refreshed; charts with no rows in that one day then read "No data for this filter". The Customer satisfaction chart did not open (see section 5). |
| B3 | PASS | b2_chart_enlarged.png, b2_deals_by_status.png | "Create campaign from this" is absent from the chart dialog and from the KPI dialog. The only button in both is Close. |
| B4 | PASS | b_Actions.png, b4_reminder_rules.png | The Actions inbox has Reminder rules, Refresh and Dismiss. There is no "Prepare reminder". "Reminder rules" opened the dialog (Quiet lead after (days), Flag a viewing/payment this many days ahead, Defaults version 0) and it was cancelled without saving. |
| B5 | PASS | b_adminb_Contacts.png | admin.b Contacts has All/Customers/Clients/Landowners filters and an agent filter. No "New contact" and no "Import CSV". The contact card with Feedback & cases was not opened (section 5). |
| B6 | PARTIAL | b_Review.png, b6_review_scrolled.png | The Review queue groups, in order, are "Closed requests waiting for confirmation (1)", "Commissions and referral bonuses pending or approved (11)", the open complaint group (5), and "Archived cases (2)". Complaint rows appear in the queue ("Aileen Rosales — ... Open — 11 days", one "In review — 11 days"). There is no group named "Open cases", and commissions still come before complaints (defect D3). |
| B7 | PARTIAL | b7_anab.png, b7_my_performance.png | ana.b tabs: Parcel map, Contacts, Pipeline summary, Commissions, My performance, Actions, Campaigns. Business intelligence is absent and My performance is present. My performance shows the KPI cards (Pipeline value, Collected, Closed value, Pending commissions, Lead conversion, Open leads) and its charts. The KPI dialog with "Create campaign from this" did not open (section 5), so the Agent hand-off was not verified. |
| C1 | PASS | c_adminc2_initial.png, c_adminc2_Branches_&_splits.png | admin.c has a "Branches & splits" tab under BRANCHES. The table lists Antipolo and Mandaluyong with Manager, Agents, Parcels and Split (C/B/A) columns, and the branch panel shows the commission split ("Uses workspace default commission rules"). Nothing was changed. |
| C2 | PARTIAL | c_adminc_initial.png | admin.c Parcel map has no drawing toolbar (only Map, Archived lots, Fit parcels, plus zoom). A parcel was not selected through another route, so Change price, Reassign, Archive and Documents were not checked (section 5). |
| C3 | PASS | c_adminc_Deals_&_payments.png | admin.c Deals & payments has Confirm Closed, Return request, Cancel deal, Default deal, Landowner payouts, Documents, Confirm payment and Return payment. There is no "Record payment" and no "Request Closed". |
| C4 | PARTIAL | c_mgr_initial.png, c_mgr_Contacts.png, c_mgr_Deals_&_payments.png, c_mgr_Campaigns.png | mgr.mandaluyong.c shows only navigation and refresh/filter buttons on Parcel map, Contacts, Deals & payments, Commissions, Business intelligence, Actions, Campaigns and Branches & splits. No button that creates, edits, approves or deletes was visible. Her lists are empty (defect D2). |
| C5 | PARTIAL | c_mgr_Contacts.png, c_adminc2_Branches_&_splits.png | mgr.mandaluyong.c Contacts reads "0 people", Deals reads "No deals yet.", and the Branches table shows 0 parcels and 0 open leads in both branches. ana.c Contacts reads "33 people"; the Tenant C database holds 30 Contacts and no Parcel has a branch id. The manager's lists are therefore empty, and the comparison cannot show branch limiting (defect D2). |
| C6 | NOT TESTABLE | c_mgr_initial.png | mgr.mandaluyong.c has no Review screen: the sidebar shows Parcel map, Contacts, Pipeline summary, Deals & payments, Commissions, Business intelligence, Actions, Campaigns and Branches & splits only. Complaint summaries for a Branch Manager cannot be checked. |
| C7 | PASS | c_anac_initial.png | ana.c Parcel map has the drawing toolbar: "New parcel", "Undo", "Finish" (and Cancel) are present and enabled. |
| C8 | PARTIAL | c_adminc_initial.png | admin.c has both Campaigns and Business intelligence, and Business intelligence opened. The "Create campaign from this" check in her chart and KPI dialogs was not run (section 5). |
| D1 | PARTIAL | - | The sign-out prompt appears ("Sign out of this account?"). One sign-out succeeded and returned to the sign-in screen; after that, sign-out was done by restarting the app, and each restart showed only the new user's tabs and data. Sign out and sign in as a second user in one app session was not completed (section 5). |
| D2 | PARTIAL | d2_small_900x600.png, d2_125_1125x750.png | At 900x600 (clamped to the 1100 minimum width) and at 1125x750 with the Parcel map open, no text was clipped and no control overlapped. The minimum width of 1100 holds the sidebar and header. Only the Parcel map screen was checked. |

## 3. Defects

### D1. The "Schema version" header is clipped in the tenants grid (Minor)

Role: Super Admin. Screen: Admin Panel, Tenants and subscriptions.

Steps: sign in as superadmin, open Admin Panel, choose "Tenants and subscriptions".

Expected: the header reads "Schema version".
Actual: the header column is about 44 px wide, so it draws as "…ma" (screenshot v2_sa_tenants.png). The value underneath (20) is correct and readable. "Tenant status", "Subscription" and "Days left" are clipped in the same way, so the grid was already tight; the new column shares the same 752 px.

Screenshot: `v2_sa_tenants.png`.

### D2. A Branch Manager sees empty lists in Tenant C (Major)

Role: Branch Manager (`mgr.mandaluyong.c`). Screens: Contacts, Deals & payments, Branches & splits.

Steps: sign in as mgr.mandaluyong.c; open Contacts, then Deals & payments, then Branches & splits.

Expected: the lists for Mandaluyong show records.
Actual: Contacts reads "0 people" / "No contacts yet"; Deals reads "No deals yet."; the Branches table shows 0 parcels and 0 open leads for Antipolo and 0 for Mandaluyong. Read-only SQL on `WayPlot_TenantC`: 30 Contacts; both Parcels and Contacts have a null or non-matching branch, so no row belongs to Mandaluyong. ana.c sees 33 people in the same tenant.

So the branch boundary itself is not proven broken, but a Tier C Branch Manager opens every list empty and cannot do her job with the shipped demo data. The same tenant's admin sees 12 parcels and the branch table shows 0.

Screenshot: `c_mgr_Contacts.png`, `c_mgr_Deals_&_payments.png`, `c_adminc2_Branches_&_splits.png`.

### D3. The Review queue keeps commissions before complaints (Minor)

Role: Tenant Admin. Screen: Review.

Steps: sign in as admin.b, open Review.

Expected (LIVE1 B7): an "Open cases" group with complaints first.
Actual: "Closed requests waiting for confirmation (1)", "Commissions and referral bonuses pending or approved (11)", then the open complaint rows, then "Archived cases (2)". There is no "Open cases" group. This is the same state as LIVE1 L5, which the fix run left unchanged because the design documents do not name a group order.

Screenshot: `b_Review.png`, `b6_review_scrolled.png`.

### D4. The Review list is narrow inside a wide card (Minor)

Role: Tenant Admin. Screen: Review.

Steps: open Review.

Actual: the "Waiting for review" list is about 461 px wide inside a 748 px card, so item text is truncated ("Aileen Rosales — QA co…") and a horizontal scrollbar appears while most of the card is empty.

Screenshot: `b_Review.png`.

### D5. Every Business intelligence dialog carries the same window title (Minor)

Role: any. Screen: Business intelligence chart and KPI dialogs.

Actual: the enlarged chart, KPI and row dialogs all have the window title "Business intelligence", not the name of the chart. A user with several open dialogs cannot tell them apart in the task bar.

Screenshot: `b2_chart_enlarged.png`.

### D6. "Custom range" defaults to a single day and empties the dashboards (Minor)

Role: any. Screen: Business intelligence.

Steps: open Business intelligence, click "Custom range", click Refresh without changing the dates.

Actual: the period becomes 13 Dec 2026 to 13 Dec 2026, and "Top agents by closed value" and "Collections by payment method" then read "No data for this filter". The behaviour follows the chosen range, but the default range is one day, which looks like an empty workspace.

Screenshot: `b2_custom_range.png`.

## 4. Test data created

| Item | Value |
|---|---|
| Tenant | QA Test Realty 3, Active, v20, database `WayPlot_qa_test_realty_3_71a8d991`, tier B, expires 2027-01-13 |
| Registration | QA Test Realty 3, QA Contact 3, qa.test.realty3@example.com, 09171234567, reference QA2-REF-001, Approved |
| Tenant | QA Test Realty 4, Active, v20, database `WayPlot_qa_test_realty_4_b9f23f95`, tier B, expires 2027-01-13 |
| Registration | QA Test Realty 4, QA Contact 4, qa.test.realty4@example.com, 09171234567, reference QA3-REF-001, Approved |
| Tenant | QA Test Realty 5, Active, v20, database `WayPlot_qa_test_realty_5_108ee91e`, tier B, expires 2027-01-13 |
| Registration | QA Test Realty 5, QA Contact 5, qa.test.realty5@example.com, 09171234567, reference QA4-REF-001, Approved |
| Logins | qa.test.realty3, qa.test.realty4, qa.test.realty5 (one-time passwords, not recorded anywhere) |

Three tenants were approved instead of one because of a test-driver mistake. The first approval dialog labels the password field "Temporary password"; the driver looked for "One-time password", so the password of QA Test Realty 3 was closed away unseen and could not be used for V3. The step was repeated with QA Test Realty 4 (password read but the app could not be signed out in time) and again with QA Test Realty 5, where the sign-in worked.

Nothing was deleted. No message was sent.

## 5. What could not be tested and why

- B2 Customer satisfaction, B7 "Create campaign from this" for ana.c/ana.b, C8 admin.c dialogs, D1 second sign-in in one session: these need a real mouse click on a chart card or the sign-out link. The WayPlot window repeatedly could not take the foreground from other programs on this computer, so the click would have landed in another program. Steps that must be clicked were recorded, not guessed.
- B5 contact card, B8 to B12 (draft repair, submit and reject, feedback, inquiry, complaint, resolve): these are click-and-form flows that the same foreground problem blocked, and they create data. Manual scripts are below.
- C2: no non-map route to a parcel was found, and a map click cannot be read.
- C6: the Branch Manager has no Review screen.
- The Leaflet map content is not readable by UI Automation: NOT TESTABLE. Only the controls around it were checked.
- A 125 percent Windows display scale was not tested; a 1.25 times window resize was used for V1 and D2.
- The Suspend and Reactivate flow was skipped as instructed.

### Manual click scripts

B5 contact card:
1. Sign in as admin.b.
2. Open Contacts and wait for "152 people".
3. Double-click the first row.
4. Read the contact card; confirm a "Feedback & cases" section with the rows.
5. Close with Escape.

B8 drafts:
1. Sign in as ana.b, open Campaigns.
2. Open each of the two repaired drafts and confirm no audience is selected.
3. Press Submit on each; record the refusal message (expected: an audience message).
4. Close without saving.

B9 draft round trip:
1. As ana.b, Campaigns, "New campaign". Reason and goal filled, audience saved.
2. Submit. Note the campaign name.
3. Sign out, sign in as admin.b, open Campaigns, select it, Reject with a note.
4. Sign in as ana.b and confirm it is Draft again.

B10 feedback and complaint:
1. As ana.b, open a contact, add a feedback case with rating 5, an inquiry, and a complaint.
2. Confirm all three in the contact's Feedback & cases.
3. As admin.b, open Review and find the complaint.

B11 and B12:
1. As ana.b, confirm the complaint has no Resolve control, or that it is muted with a reason.
2. As admin.b, select the complaint, Resolve complaint with a note, and confirm the outcome.

C2 parcel actions:
1. As admin.c, Parcel map.
2. Select a parcel by clicking its shape, or from Contacts or Deals if a link exists.
3. Check Change price, Reassign, Archive and Documents on the parcel card.

C8 and B2 Customer satisfaction:
1. As admin.c (and admin.b), Business intelligence, click the "Customer satisfaction" pie.
2. Read the columns of the dialog and confirm no "Create campaign from this".

D1:
1. Sign in as superadmin, click "Sign out", Yes.
2. Sign in as admin.b in the same app run; confirm only admin.b tabs show.

## 6. Cleanup

- The desktop app and the API were stopped by PID. `netstat` shows no LISTENING socket on 5039.
- Nothing was staged, committed, pushed or merged. Branch `copilot/live-test-2`. Untracked: `docs/review/screenshots2/` and this report.
- Temporary automation scripts, logs and screenshots are in `%TEMP%\live2` and are not in the repository.
- No cloud credential was read or printed. The JWT key was never printed or saved. No password was written to any file or screenshot.
