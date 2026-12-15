# UI_TESTING — manual checklist (M9)

This is the human checklist for the final visual review pass. M9 is code-only: no PNGs,
`DrawToBitmap`, S14 numeric harness runs, DPI reports, outside-repo harness runs or multi-size
matrices were produced. `visual review deferred (S16)` remains in force until the user chooses the
final review pass. Existing harnesses and headless xUnit tests were kept.

Planned snapshot folder for that later pass (S10):
`C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-snapshots\<phase>\<screen>-<role>-<WxH>.png`
at 1366x768, 1920x1080 and the 1100x700 minimum variant. Do not create these in M9.

## Accounts and setup

- [ ] API running with seeded tenant data; `admin.a` (Tenant Admin) and `ana.a` (Agent) can sign in.
- [ ] A read-only workspace account/tenant is available (inactive or expired subscription).
- [ ] An empty tenant/state is available for Empty checks, and the API can be stopped for Error checks.
- [ ] `%LOCALAPPDATA%\WayPlot\parcel-map.settings` and `contacts-detail.settings` exist or can be created.

## Every screen — TenantAdmin (`admin.a`)

For each screen: open it, load content, exercise the primary action, then return to the shell.

- [ ] Parcel map — parcel loads, inspector fills its cell, map hand-off works, photo strip and linked leads render.
- [ ] Contacts — list and detail pane load; Edit, Archive, Import CSV, Add lead and deal actions work.
- [ ] Pipeline summary — provider-ordered stage cards, derived tiles, Configure stages and agent filter.
- [ ] Deals & payments — request/confirm/return, payment and landowner payout actions, Documents hand-off.
- [ ] Commissions — recipient cards, rules, company profile, Approve and Mark Paid.
- [ ] Team — staff list, invite/change role muted with "Not available yet.", deactivate/reactivate/change branch reasons, reassignment.
- [ ] Review — closed requests, pending payments, unpaid payouts/commissions; confirm/return/approve/mark-paid actions.
- [ ] Contacts — Feedback & cases switches between Open and Resolved; resolved cases show the resolution summary.
- [ ] Business intelligence — Customer satisfaction is an enlarged pie with distinct colours; click each slice, then select a case row to read its contact and resolution details.
- [ ] Primary actions (Add lead, Refresh, Company profile, reassignment, Map/New parcel and case actions) use the navy fill; enabled case actions and pie slices respond to clicks.
- [ ] Campaigns — Active, Finished, Cancelled and Archived filters; archive a Sent or Cancelled campaign and confirm it remains in Archived.

## Every screen — Agent (`ana.a`)

- [ ] Parcel map — only assigned/allowed parcels and actions visible; state denials muted with reason.
- [ ] Contacts — own records only; Import CSV visible and enabled; Archive and admin-only deal actions hidden.
- [ ] Pipeline summary — own/allowed leads only; Configure stages and agent filter hidden.
- [ ] My performance — the case chart reflects only Ana's in-scope cases and opens case details without exposing complaints naming Ana.
- [ ] Campaigns — archive only a Sent or Cancelled campaign created by Ana; the Archived filter is read-only.
- [ ] Commissions — own rows only; Commission rules, Company profile, Approve, Mark Paid and recipient cards hidden.
- [ ] Deals & payments — **hidden** from the sidebar (role-denied), not muted or blank.
- [ ] Team — **hidden** from the sidebar.
- [ ] Review — **hidden** from the sidebar.

## Every dialog

For each dialog: open it, Cancel/close without changes, Save with a missing required field (inline
Danger message, no service call), then Save valid. Where a dialog has no Save/Cancel, verify its
actual close/OK path and that no action fires on close.

- [ ] Add lead
- [ ] Attach lead
- [ ] Change price
- [ ] Commission and referral rules
- [ ] Company profile (read-only for non-admin)
- [ ] Confirm Closed / Return Closed
- [ ] Contact (new and edit)
- [ ] Import contacts from CSV
- [ ] Request Closed (CreateDeal)
- [ ] Documents
- [ ] Landowner payouts
- [ ] Record landowner payout
- [ ] Lead file
- [ ] Log interaction
- [ ] Move lead stage
- [ ] New/edit owner
- [ ] New/edit parcel
- [ ] Parcel photo viewer
- [ ] Configure pipeline stages
- [ ] Reassign parcel
- [ ] Record payment
- [ ] Return payment
- [ ] Switch lot
- [ ] Terminate deal
- [ ] ConfirmationDialog and ReasonDialog (shared)

## Login and session

- [ ] Sign in as `admin.a` with the correct password; shell opens with the correct role/tier line.
- [ ] Wrong password shows the short non-sensitive inline message; no workspace opens.
- [ ] Sign out returns to the navy-panel/white-card login screen and clears the session.
- [ ] Sign in as `ana.a` and confirm the Agent sidebar set above.

## Read-only workspace

- [ ] Persistent read-only banner is visible in the shell.
- [ ] Reads still work on every allowed screen.
- [ ] Every mutation action stays visible and muted with the read-only reason where S6 requires state denial.
- [ ] Clicking or keyboard-activating a muted action does nothing and does not call the service.
- [ ] Company profile and commission rules save buttons are muted for a read-only admin.
- [ ] Add lead, Import CSV, Record payment and other mutating dialogs refuse cleanly if opened from a stale UI.

## Empty and error states with the API stopped

- [ ] With an empty tenant, each screen shows its Empty state with no gap, ghost header or clipped card.
- [ ] Stop the API, open/reload each screen: Loading resolves to Error with a working **Try again**.
- [ ] Restart the API and press **Try again**: Content returns without logging out or losing the shell.
- [ ] Dialogs that call a service show the inline service message and do not close on failure.
- [ ] No unhandled exception, blank white pane or raw JSON appears anywhere.

## Hidden versus muted (S6)

State-denied controls must stay visible with a tooltip/reason. Role-denied controls must disappear
with no placeholder or gap. The Agent (`ana.a`) must **NOT see** these controls at all:

- [ ] Sidebar: Deals & payments, Team, Review.
- [ ] Pipeline summary: Configure stages and the agent filter (`PipelineSummaryPresenter.IsAdmin`).
- [ ] Contacts: agent filter, Archive contact, Cancel deal, Default deal, Confirm Closed request, Return Closed request, Confirm payment, Return payment (`IsAdmin`); role-denied detail actions from `ContactDetailPresentation`.
- [ ] Commissions: Commission rules, Company profile, Approve, Mark Paid, recipient cards and admin-only tiles (`GetActionStates(...).Visible` / `IsTenantAdmin`).
- [ ] Tier-low or Super Admin nav items never appear.
- [ ] Workflow-status mismatches (for example Confirm on an already confirmed payment) disappear, not mute.
- [ ] Agent **does** see Import CSV (`CanImport` allows Agent) and deal documents where `CanShowDealDocuments` allows it.
- [ ] Read-only, busy, nothing-selected and feature-off states are visible and muted, never hidden.

## Display scaling and window sizes

- [ ] 100% display scaling: no clipped labels, overlapping cards or nested scrollbars.
- [ ] 125% display scaling: DPI-scaled padding, gutters, button heights and sidebar text remain aligned.
- [ ] 150% display scaling: long names wrap, grids still show rows, dialogs scroll inside the 90% cap.
- [ ] 1366x768: all shell screens fit; dialogs open without a second outer scrollbar.
- [ ] 1920x1080: bento columns use the wider layout without stretched empty cards.
- [ ] Minimum window 1100x700: every screen and dialog remains usable; no child is outside its parent.
- [ ] Resize live between these sizes; the layout reflows without restart.

## Independent width files

- [ ] Resize the Parcel map inspector; `%LOCALAPPDATA%\WayPlot\parcel-map.settings` changes.
- [ ] Resize the Contacts detail pane; `%LOCALAPPDATA%\WayPlot\contacts-detail.settings` changes.
- [ ] Changing one width does not change the other, across sign-out/sign-in and app restarts.
- [ ] Both widths clamp to their own logical minima and 60% maximum at 100/125/150% scaling.

## Known items for the final visual review pass

- [ ] Sidebar text inset: nav text at least 24 logical px from the sidebar edge; active pill inset at least 8 px on both sides.
- [ ] Filter card height: one-row filter cards at most 72 logical px and no duplicated in-screen heading.
- [ ] Tile row: summary tiles share one top and are at most 96 logical px tall at width >= 720.
- [ ] Outline Danger buttons: white surface with red text/border, never a filled red button.
- [ ] Top bar: slot order matches the design, title centre aligns with the action cluster, and the bottom divider pixel exists.
- [ ] Recipient cards: an Agent with no payouts sees no recipient cards and no empty placeholder.
- [ ] Documents permission difference: Deals screen vs Contacts detail pane must match `CanShowDealDocuments` / `CanAttachDealDocuments` exactly; no agent loses or gains a button unexpectedly.
- [ ] Long names, 0/1/30 rows and 0/1/12 photos still produce readable bento cards with no overlap.

## Sign-off

- [ ] All boxes above checked by a human at the chosen visual review pass.
- [ ] Any exception recorded in `docs/UI_INVENTORY.md` with a reason and owner phase.
- [ ] No merge until the user types `MERGE NOW`.
