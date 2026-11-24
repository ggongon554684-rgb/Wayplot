# Fix round 2 (after M9)

Read docs/UI_MASTER_PROMPT.md first (standing rules S1 to S17 stay in force, including S6 hidden-versus-muted, N2 presenter-permission source, S16 no visual harness work, S17 structural smoke tests). This file holds three independent sessions: FIX1 (UI), FIX2 (logic), DB1 (database). The user starts each one with its own "GO" message. Do ONLY the section you were told to do, report in the S13 format, do not commit, and STOP.

Baseline before each section: `dotnet build WayPlot\WayPlot.slnx` (0 warnings) and `dotnet test WayPlot.Tests\WayPlot.Tests.csproj` (353 passed after M9). If different, STOP and report. Run builds and tests sequentially, never in parallel. If WayPlot.api locks DLLs, build to a temporary output path and say so.

Scope change: S2 ("UI only") is relaxed ONLY as written in FIX2 and DB1. In every section: no new permission rules (who may do what stays exactly as is), no migrations or schema changes unless a section says so, no new NuGet packages, protected paths untouched (IParcelMapControl.cs, LeafletMapControl.cs, LeafletMapControl.Designer.cs, WayPlot/assets; report `git diff --stat HEAD` for them).

The user ran the app after M9 and reported the problems below. Each section quotes the evidence.

---

## FIX1: UI fixes

### F1.1 Contacts: New contact and Import CSV are clipped until a contact is clicked
Evidence: opening Contacts as TenantAdmin, the New contact and Import CSV buttons are cut off at the bottom edge of the filter card (only their top edge shows). After clicking a contact, the detail pane opens, the layout recalculates and the buttons move into place.
Likely cause (verify, do not assume): the filter card height and the wrapped action row are computed before the control has its final width or handle (first layout pass), so the wrapped second row sits outside the card until another layout pass. Look at ListScreenLayout.OnLayout, SyncFilterCardContentHeight and the FlowLayoutPanel wrapping.
Fix so it does not depend on timing: filter rows use a TableLayoutPanel with AutoSize rows; the action buttons are right-aligned on the same row as the search and chips, and wrap to a second row only when the row truly does not fit; the card height is always the content height. Recompute on SizeChanged, VisibleChanged, HandleCreated and after ShowContacts. Apply the same fix to the Pipeline summary filter card if it shares the code. Add a headless test: build ContactsView, set its size (1100x700 and 1366x768), call CreateControl and PerformLayout, assert that both action buttons lie fully inside the filter card BEFORE and AFTER opening the detail pane (ShowContactSelection).

### F1.2 Deals: "Deal details" panel is empty; Review: "Selected item" panel is empty
Evidence: in Deals, with the first row selected, the right panel only shows the heading "Deal details". In Review, "Selected item" is blank too. In the Deals grid the first row's Contact cell is in text-edit mode (highlighted text) and a row-header arrow column is visible, so the grid is editable.
Do: trace selection to rendering (SelectionChanged or CurrentCellChanged, SelectedDeal, RenderDetail, the presenter detail and payments loads) and find why nothing renders; fix the root cause. Grid: ReadOnly = true, RowHeadersVisible = false, full-row select, no cell editing.
Deal details content (use only fields the presenter already loads; verify the names): contact, parcel, deal price, discount, reservation, down payment, remaining balance, status pill (DealStatus), next due date and amount, overdue amount and days overdue when overdue, and the payments history (date, amount, method, receipt, PaymentStatus pill). With no selection show "Select a deal to see its details." Use DetailSection, SummaryTile and the existing pill registry. Do not move the toolbar actions in this phase.

### F1.3 Deals grid status column
Evidence: "Current — confirmed" is drawn as plain green text with clipped height while other rows are pills of a different shape. Make the column consistent: DealStatus pills (Current, Overdue, FullyPaid, Cancelled, Defaulted) from StatusStyleRegistry, 22 logical px tall; a deal waiting for admin confirmation shows an amber "Pending confirmation" pill. No text-only status cells.

### F1.4 Separate Commissions from Review
Decision from the user: Commissions is the overview; Review is where approvals and payouts happen.
- Commissions screen (all roles that can open it): REMOVE Approve and Mark Paid from this screen entirely. Keep search, Commission rules and Company profile (existing permissions, role-denied hidden), the tiles, recipient cards and the payouts grid for the selected recipient (read-only).
- Review screen (Tenant Admin only, existing module gating): it is the only place with Approve payout, Mark Paid, Confirm Closed, Return request, Confirm payment and Return payment. Selecting an item shows its details in the "Selected item" panel: item type, contact, parcel, recipient (for payouts), amount, status pill, created date. Action buttons follow the selected item's type and status (state-denied muted with a reason, never hidden for the Tenant Admin; role-denied hidden). Existing permission members decide visibility; do not add role comparisons.
- Update the tests that expect Approve and Mark Paid on the Commissions screen (CommissionViewTests, CommissionPresentationTests and others), docs/UI_INVENTORY.md section 14, and docs/UI_EXTENSION_GUIDE.md. The master file M7 section gets a one-line note: "Approve and Mark Paid live in Review, not Commissions."

### F1.5 Review list columns
Evidence: the list truncates ("Commission — 47,825....") because the Status column is narrow and the item column is fixed. Make the item column fill and the status column fit its content (or use a pill), keep the group header rows.

### F1.6 Small polish
- AvatarBadge initials: take the first letter of each of up to two whitespace-separated words that START WITH A LETTER. "Admin (Tenant A)" gives "AT" (today "A("), "All recipients" gives "AR" (today "(R"). Headless test.
- Recipient card for the whole workspace: name "All recipients" (no parentheses), caption "Whole workspace".
- Top bar display name is clipped ("Admin (Tenant"): let the label size to its text, and use an ellipsis with a tooltip only if it truly cannot fit.
- Login: the two input boxes have no labels or hints and touch the navy brand panel. Restore the captions from the pre-M8 version (use `git show e33c480:WayPlot/LoginForm.cs` and its Designer to see them) via FieldRow, with padding between the brand panel and the fields. Keep behavior.
- Parcel pane "N leads" list: remove the heavy dark outline (use the Border color or none) and the empty first row.

### F1.7 Tests, docs, report
Headless tests for each fix, S17 smoke tests still passing, docs updated. Report in the S13 format. STOP.

---

## FIX2: logic fixes

Authorization for this section: fix presenter logic, and service or domain logic ONLY where a bug's root cause is there. Every fix needs a test that fails before and passes after (write the failing test first). Report each production file changed outside Views and UI. No migrations. No new permission rules and no change to who may do what (only the status conditions named below).

### L1. Record payment must work on OVERDUE deals in the Deals tab
Evidence: in Deals, Record payment is muted for an Overdue deal with the tooltip "Only an active, current deal can receive payments.", but the same Overdue deal accepts the payment from the Contacts detail pane.
Do: find the rule in DealsPresenter.GetActionStates and any copy in DealsView or DealActionPresentation; find what the payment service accepts (the Contacts path proves Overdue is accepted; confirm in code). Make Record payment available in Deals for Current AND Overdue deals (not Pending confirmation, Cancelled, Defaulted or FullyPaid), for the roles that may already record payments (agent or admin per the existing presenter member), with read-only still muting. Use ONE rule: DealActionPresentation drives both Deals and the Contacts detail pane, and a parity test covers every deal status for every role on both screens. New reason text for the real blocked statuses, for example "Only a confirmed deal that is not cancelled, defaulted or fully paid can receive payments." Also compare Cancel deal, Default deal, Confirm and Return request, Landowner payouts and Documents between the two screens; report any difference, but change only what is the same rule.

### L2. Commission figures and lifecycle
Decision from the user: a commission created when a deal is made, and an approved commission, both belong on the PENDING side. Only Paid leaves it. That is the purpose of Review.
- Figures (replace the old "Current = Approved + Paid"): Pending commission = sum of rows with status Pending plus Approved (everything not yet paid out); Paid = sum of status Paid; Cancelled excluded from every figure; PaidNeedsReview excluded and shown as a warning count. Recipient cards show Pending and Paid. Tiles: Pending (sum and count) and Paid (sum and count); remove the "Current" tile and label. Update CommissionPresentation, its tooltips, docs/UI_INVENTORY.md and the tests.
- Bug: the Commissions tab shows "0 payouts" and an empty grid while the Review tab lists 8 unpaid payouts. Trace both loads (presenter, service call, scope, filters, default status filter, swallowed exceptions that end in an empty Content state instead of Error) and fix the root cause. Add a test that for the same data the Commissions load for a Tenant Admin returns the same payout set that Review lists, and that an Agent gets only their own.
- Verify the lifecycle in code and with tests: confirming a Closed deal creates the commissions (and a referral bonus when there is a referrer) with status Pending; Approve moves Pending to Approved and the row stays in the Pending figure and in the Review queue; Mark Paid moves it to Paid and out of both. If any path (for example confirming from the Contacts pane instead of Review) fails to create the commissions, report and fix it at the service with a test.

### L3. Request Closed from the Lead file dialog
Evidence: the user wants an agent to be able to request Closed straight from the lead file (LeadFileDialog, opened from the parcel pane's leads list) once the lead is in Negotiation.
Do: add a Request Closed button to LeadFileDialog that appears for a lead whose allowed moves include Closed, using the same rule, permission members and dialog as ContactsView (ConfigureRequestClosedButtonAsync / RequestClosedAsync, GetAllowedMovesAsync). Do not hardcode stage names: use the existing allowed-moves and stage-provider logic (if the existing logic is name-based, say so and reuse it). Role-denied hidden, state-denied muted with the reason. After success, refresh the lead file and the parcel pane leads list and show a status message. Headless tests: button state by stage, role and read-only; the presenter method is called once with the right arguments.

### L4. Moving a lead through stages does not work
Evidence: the user reports that moving stages does not work.
Do: (1) find every code path that moves a lead's stage (MoveStageDialog, the presenter method, the service) and list which of them are reachable from the active screens (Contacts detail, Pipeline summary, Parcel pane lead file); the legacy PipelineView is not registered and does not count. (2) Compare MoveStageDialog and its callers with the version before the M8 dialog conversion (`git diff e33c480 HEAD -- WayPlot/Views/MoveStageDialog.cs WayPlot/Views/MoveStageDialog.Designer.cs`, and the same for the caller) for lost behavior: DialogResult, the selected stage value, validation, handler wiring. (3) Check the service's allowed-transition rules and whether a refusal is shown to the user or swallowed. State the root cause plainly. (4) Fix it. If the dialog works but no active screen can open it, add a "Move stage" action to the lead card in the Contacts detail pane and to the Lead file dialog, using the existing MoveStageDialog and presenter method and the existing allowed-moves member; Closed remains reachable only through Request Closed (admin confirms), as today. Role-denied hidden, state-denied muted with a reason. (5) Tests: the dialog returns OK and the chosen stage; the presenter calls the service with the right arguments; a service refusal is shown inline.

### L5. Report only
List anything else you find that looks wrong while doing L1 to L4, without fixing it.

Report in the S13 format, including every production file touched outside Views and UI. STOP.

---

## DB1: database reset and clean seed

Authorization: the user wants the development databases cleaned and re-seeded with coherent data ("not correctly seeded, start fresh"). Current data is inconsistent (for example deals with down payments of PHP 120 and PHP 10, overdue deals with no commissions, a Commissions list that shows nothing while Review shows 8 payouts).
HARD LIMITS: only ever touch SQL Server LocalDB `(localdb)\MSSQLLocalDB` databases WayPlot_Master, WayPlot_TenantA, WayPlot_TenantB, WayPlot_TenantC. Refuse to run if the server is anything else (for example any remote or hosted server). Never print connection strings with credentials, passwords or keys; report names only. Never commit secrets. The reset must never run at app startup; it needs an explicit command-line flag. Nothing destructive runs until the user types "RESET DB NOW".

### D1.0 Read-only inventory (no changes, no database writes)
Report: how databases are created and migrated (EnsureCreated or Migrate, how tenant databases are provisioned from WayPlot_Master); where seeding lives (class and file names) and what it creates; the seeded usernames only (no passwords); connection string NAMES only. If you can query LocalDB (sqlcmd or a tiny read-only console), report row counts per table per database and the inconsistencies listed above; if you cannot, say so and infer from the seeder code. List every business rule that must hold in the data (price and discount, reservation, down payment, payment plan, balance, parcel status versus lead and deal, commissions created at deal confirmation).

### D1.1 Write docs/SEED_DATA_SPEC.md
A coherent dataset per tenant, deterministic and repeatable:
- Tenants: TenantA (Tier A company, Santos Land Brokers), TenantB (Tier B company), TenantC (Tier C company with two branches), each with a plan record in WayPlot_Master.
- Staff: Tenant Admin, Branch Manager (Tier C only) and two agents per tenant, with the existing demo usernames (admin.a, ana.a, ben.a and the equivalents for B and C; read the real ones from the seeder).
- Parcels: reuse the existing Blk/Lot labels and geometry; owners with realistic placeholder contact details; prices consistent with area and per-sqm price.
- About 30 contacts per tenant (customers, clients, landowners) with consent flags and sources, including one referral.
- Leads spread across every pipeline stage (list counts per stage), each linked to a parcel and an agent.
- Deals in every status (Current, Overdue, FullyPaid, Cancelled, Defaulted, and one pending admin confirmation): price = parcel price minus discount, reservation fee, a down payment of at least the reservation fee, an installment plan, payments that sum to the stated balance, overdue deals with a past due date.
- Commissions per the tenant rules in each status (Pending, Approved, Paid, one Cancelled), and a referral bonus; every confirmed deal has its commissions.
- A few logged interactions per lead.
List the invariants as checkable statements. Seed through the real domain services wherever feasible so the real rules (commission creation, balances, parcel and lead status changes) produce the rows; use raw inserts only where the services cannot. Fixed GUIDs and dates relative to a single seed date so the reset is repeatable.

### D1.2 Implement the reset tooling (do NOT run it)
A dev-only command (a small console project or a flag on an existing tool, plus a script under scripts/) that: refuses unless the server is (localdb)\MSSQLLocalDB; optionally writes a BACKUP of each database first; drops and recreates the four databases; applies migrations; seeds per the spec; prints row counts per table; runs the invariant checks and fails loudly if any breaks. Add xUnit tests for the invariants against a throwaway or in-memory database that never touches LocalDB. Document usage in docs/DB_RESET.md.

### D1.3 Report and STOP
Report the spec, the tooling and what you changed. Then wait for the user to type "RESET DB NOW". Only then: run the reset, print the row counts and invariant results, list the demo usernames (no passwords), and confirm which databases were recreated. Then STOP.
