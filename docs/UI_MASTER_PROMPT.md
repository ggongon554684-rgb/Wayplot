# WayPlot UI Master Prompt (navy and white bento refactor)

Repo: WayPlot WinForms (.NET 10), branch copilot/ui-overhaul, solution WayPlot/WayPlot.slnx.
This file is the single source of truth for the UI refactor. Every OpenCode session must read it first.

STATUS (update this block when a phase is accepted)
- M0 done (blank Contacts screen diagnosed)
- M1 done (navy/white design system, Contacts overlay fix, AssertFillsCell)
- M2 done (shell: sidebar, top bar, role-denied items hidden)
- M3 done (Contacts list and detail pane, bento layout, S6 visibility)
- M4 done (Pipeline summary: provider-ordered stage cards, derived tiles, S6 roles)
- M5 done (Parcel information pane)
- P1 done (visual polish: real-DPI harnesses, design-conformance numbers, snapshot suite)
- T1 done (tier readiness: every hosted slot has a fake-contribution test; new slots hosted)
- M0 to M9 done; P1 and T1 done.
- M6 done (Deals and payments bento, shared deal actions, three hosted deal slots)
- M7 done (Commissions bento, derived figure definitions, recipient cards for the admin, both
  commission slots hosted; agent sees only its own rows)
- M8 done (Review and Team bento screens, every dialog and LoginForm on DialogBase/FormSection/
  FieldRow, shared StaffRolePolicy with no view role literals, S17 structural smoke tests)
- M9 done (code-only static hardening sweep, raw-colour checklist reconciled, manual UI checklist
  in docs/UI_TESTING.md, full sequential build/test verification)
- PENDING: final visual review pass chosen by the user, then `MERGE NOW`. Do not merge before that
  exact instruction.
- Visual review deferred (S16): no new PNGs, DrawToBitmap renders, S14 numeric harness runs,
  real-DPI or simulated-DPI reports, multi-size matrices or outside-repo harness runs from M7 on.
  The user will choose a final review pass. Existing harnesses and tests are retained.
- S14 below remains a standing rule but is superseded for execution by S16 from M7 onward.

## 0. SESSION CONTEXT

Earlier phases (0, 1, 1b, 2, 3.0, 3A, 3B, 3C, 3D) built the design system, module registry, shell, contacts, contact detail, pipeline summary and parcel map layout. Read docs/UI_DESIGN_SYSTEM.md, docs/UI_EXTENSION_GUIDE.md and docs/UI_INVENTORY.md before working. At the start of every session run `dotnet build WayPlot\WayPlot.slnx` and `dotnet test WayPlot.Tests\WayPlot.Tests.csproj`; the baseline must be 0 warnings, 0 errors and all tests passing. Baseline = the test count in the last accepted phase report (239 after T1; an earlier note said 218 after M4 and was stale). Run the baseline and compare; if it differs, STOP and report.

Existing harnesses live OUTSIDE the repo (wayplot-ui-harness next to the repo folder, and the M2 harness under the temp opencode folder). Reuse their helpers: AssertFillsCell, pixel sampling (DistinctColours), ProveAntialiasedCorners, the shell test doubles. Never put harnesses in the git-tracked repo folder and never add them to the solution.

## 1. STANDING RULES (apply to every phase)

S1. Never guess. Open and confirm every file, class, method, control, property and enum before using it. If something does not exist, say so; do not invent it.

S2. UI ONLY. Do not change Domain, Infrastructure, API, migrations, services, auth, offline/sync, or permission RULES (who may do what). If a UI fix needs one, STOP and ask. Deriving numbers on screen from data a screen already receives is allowed (grouping, sums, counts). New API calls or DTO fields are not.

S3. No NuGet packages. No Tier B/C screens, categories or placeholders. No dark mode. Do not commit, push or merge until the user types "MERGE NOW".

S4. Reuse the shared UI: Theme, StyledButton/ButtonStyle/ButtonAvailability, StatusPill + StatusStyleRegistry, Card, DetailSection, SummaryTile, ListScreenLayout, StateOverlay, DialogBase, FieldRow/FormSection, ConfirmationDialog/ReasonDialog, ScreenExtensions + SlotKeys, ModuleAccess, NavSidebar, OrderedSlotPanel, AvatarBadge, BentoGrid. No parallel styling systems. No raw colors or fonts outside Theme.cs. Keep existing token NAMES.

S5. Layout: TableLayoutPanel/FlowLayoutPanel/Dock only, no absolute Location/Size on layout-relevant controls, AutoScaleMode = Dpi, no orphaned designer controls, designer still opens. NO nested scrollbars: a page scrolls OR one list scrolls, never a scroller inside a scroller. No fixed heights on containers holding variable content (AutoSize them). Every StateOverlay and every content host must fill its cell (Dock = Fill or four-sided Anchor).

S6. VISIBILITY RULE.
- A control the user's ROLE is not allowed to use is HIDDEN. It disappears with no placeholder, no gap and no empty header (nav items, buttons, filters, sections).
- Visibility of a role-gated control must come from an EXISTING presenter permission member (CanImport, CanCapture, CanEditContacts, IsAdmin, CanShowDealDocuments, and so on), never from a new hand-written role comparison in the view.
- If wording in this master file ever conflicts with a presenter permission member, the presenter permission member wins and the conflict must be reported.
- A control unavailable because of APP STATE stays VISIBLE and MUTED with a short reason: read-only subscription, nothing selected, busy, feature flag off.
- A workflow action that simply does not apply to the current status (for example Confirm on an already confirmed payment) is hidden.
- Tier too low stays Hidden. Layout-only hiding stays hidden.
- Keep exactly who may do what; only the presentation changes. In every report list each control whose presentation changed from muted to hidden, with file and line, and name the presenter member that decides its visibility.

S7. No role-name literals in views: use existing permission members or presenter-provided bools. Remaining literals to remove in M8: AddLeadDialog.cs:49, TeamAdminView.cs:190 and 193. Do not touch PipelineView.cs (legacy, unreferenced).

S8. Never edit: IParcelMapControl, LeafletMapControl*, WayPlot/assets/**, the MainShell.ShowParcelOnMap hand-off, WebView2 initialization.

S9. Every data load goes try / catch / finally into Loading / Content / Empty / Error (Error has a working Try again). No .Result/.Wait() on the UI thread. Verify every Click subscription and report controls without a handler.

S10. VISUAL VERIFICATION (mandatory). Geometry-only checks let a blank Contacts screen ship. For every screen you rebuild, use an outside-repo harness (no database, no WebView2; placeholder for the map) that:
a) instantiates the real view with realistic sample data (long names, 0 / 1 / 30 rows),
b) asserts: grid.RowCount equals the sample count in Content state, grid Visible, grid Height at least min(rows,5) times the row height, no overlaps, no child outside its parent, and AssertFillsCell passes on every container,
c) renders with DrawToBitmap and asserts the grid and card regions are not one flat color (sample pixels), so a blank screen FAILS,
d) saves PNGs to C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-snapshots\<phase>\<screen>-<role>-<WxH>.png at 1366x768 and 1920x1080 and lists every path in the report.
e) From M4 onward, every phase's snapshot list must also include a 1100x700 variant of each rebuilt screen (the minimum window), including the real view inside the real MainShell.
A screen is NOT done if its snapshot is blank or clipped. The agent cannot see images, so say plainly that conclusions come from pixel sampling and that the user must look at the PNGs.

S11. Docs: keep docs/UI_DESIGN_SYSTEM.md, UI_EXTENSION_GUIDE.md and UI_INVENTORY.md accurate after each phase, using only real names. Remove items from the "Raw color literals to remove" checklist in UI_INVENTORY.md as phases clear them.

S12. Tests: headless tests for every separable rule; say what cannot be tested headlessly. Build and test the FULL solution each phase. If WayPlot.api locks DLLs, build to a temporary output path and say so; never kill processes.

S13. Every phase report contains: FILES CREATED, FILES MODIFIED, every method added, signatures changed, controls changed from muted to hidden (file/line), tests with names and results, full build/test counts and warnings, snapshot paths, ASSUMPTIONS, WHAT I COULD NOT VERIFY, GIT STATE (branch, status counts, merged into master or not), and a by-eye checklist. Then STOP.

S14. DESIGN CONFORMANCE NUMBERS. Every visual harness must call `Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)` before any control or form is created, keep `ApplicationHighDpiMode=PerMonitorV2` in the harness project, and print the DPI awareness context, system DPI, monitor DPI, each form's `DeviceDpi` and `AutoScaleFactor`. A run FAILS if the awareness context is not PerMonitorV2, if a form's `DeviceDpi` differs from the monitor DPI, or if the reported screen is the virtualized 1536x864 desktop. Reflection injection of scaling is never evidence. Assert these numbers in LOGICAL px:
- nav text left offset >= 24; active nav pill inset >= 8 from both sidebar edges;
- a border pixel exists at x = width - 10 on the bottom row of the top bar;
- top-bar cluster vertical centre is within 2 px of the page title centre;
- a one-row filter card has no fixed cap and contains no heading label; its height is at least the
  tallest visible child plus two vertical padding values of at least 12 logical px each, and the
  children are vertically centred;
- summary tiles share one Top and are <= 96 tall when the width is >= 720;
- stage-card columns equal `max(1, min(4, floor((availableWidth + gap) / (320 + gap))))`;
- pills are 22 tall with no border and use the P1.6 tinted pair;
- Danger button centres are Surface coloured;
- DetailSection last-child bottom plus padding is within 8 px of the section height;
- grids have `BorderStyle.None` and no vertical header separators;
- every scroll host has `BackColor == Theme.Canvas`.
A phase is NOT done if any S14 assertion fails.

S15. HOSTED EXTENSION SLOTS. Every hosted extension slot needs a harness or headless test that registers a FAKE contribution through `ScreenExtensions.Register` (a higher-tier requirement that is NEVER registered in the real app), instantiates the real view, and asserts:
(a) the contribution renders in the form the slot expects (column, pill, section, button, filter or tile);
(b) a role-denied contribution is HIDDEN (S6) and a state- or feature-denied one stays VISIBLE and MUTED with a reason, through the shared `ModuleAccess` gate;
(c) `AssertFillsCell` and every applicable S14 assertion still pass with the contribution present;
(d) with nothing registered the layout is identical: no extra gap, header, row or control.
Call `ScreenExtensions.Reset()` after each test. No Tier B/C contribution is ever added to `AppScreenExtensions` or any DI container. A slot that is registered but not yet hosted must be reported as untestable for rendering, with the reason.

S16. VISUAL VERIFICATION IS DEFERRED until a final review pass chosen by the user. From M7 on, do NOT produce PNG snapshots, DrawToBitmap renders, S14 numeric harness runs, real-DPI or simulated-DPI reports, multi-size matrices (1366x768, 1920x1080, 1100x700) or outside-repo harness runs. Keep only: the full build (0 warnings), the full test suite, headless xUnit tests for every separable rule (including the fast fill/overlap and S15 slot-host tests that already run inside xUnit), and docs. Do not remove existing harnesses or tests. Every report must say "visual review deferred (S16)" in WHAT I COULD NOT VERIFY. All other rules (S1 to S15) stay in force, including the S6 hidden-versus-muted rule and the presenter-permission rule.

S17. CHEAP STRUCTURAL SMOKE TESTS (from M8). Instead of visual checks, the normal xUnit suite must contain generic, non-rendering smoke tests covering EVERY screen registered in AppModules and EVERY concrete dialog class. For each control: (a) it can be instantiated with fake or null services without throwing; (b) it has at least one child control (a root layout that is never attached must fail); (c) if AutoScaleMode is Dpi then AutoScaleDimensions equals 96F,96F (guards the DealsView 6F,13F defect); (d) no leaf control is left at the default 150x150 UserControl size while Dock is None and Anchor is the default Top|Left (guards the Contacts collapse); (e) after setting Size to 1100x700 and calling PerformLayout, every direct child is inside its parent horizontally. Report every view or dialog that fails and fix the real cause; never weaken a check to make it pass. The one-off DesignerScaleTests are replaced by this generic test when it covers the same views.

## 2. DESIGN BASELINE: BENTO, NAVY BLUE AND WHITE

Reference: modern dashboard UIs (Sync, CRMEdge, Ventes style): a light canvas with a grid of rounded white cards, generous spacing, big numbers in stat tiles, soft borders, small muted captions, one accent family (navy), a full-height navy sidebar.

Tokens live in Theme.cs (names stay, values are final): Canvas #F3F5FA; Surface #FFFFFF; SurfaceAlt #F8FAFD; Border #E4E9F3; Navy #0B1D3F; SidebarActive #1B3A78; SidebarText #D6DEEF; SidebarTextMuted #8EA0C4; Primary #1F3C88; PrimaryDark #162C66; PrimaryTint #E8EDFA; TextPrimary #0F1B33; TextMuted #66738F; DisabledBack #EDF0F6; DisabledText #A3ADC2; Success #1E8E5A; Warning #B7791F; Danger #C0392B; Info #3F7DD8; OnDark for white-on-navy foregrounds. Stage colors: New #66738F, Contacted #3F7DD8, Viewing #7A5BC7, Negotiation #B7791F, Closed #1E8E5A, Lost #C0392B (unknown name = TextMuted).

Radius: card 16, button 10, input 8, pill full. Gap between cards 16, canvas padding 24, card padding 16 (all DPI-scaled). Type: Segoe UI; Body 9.5pt, Small 8.5pt, Heading 12pt semibold, Title 18pt semibold, Stat 22pt semibold.

Rules: pages are grids of white rounded cards on the Canvas. Each card has a small semibold heading, an optional right-aligned action, and content. At most one level of card inside a card. The page title is shown ONLY in the top bar (remove duplicated in-screen titles; keep a one-line muted subtitle only if it adds information).

Buttons: Primary navy fill with white text; Secondary white with Border outline and navy text; Danger WHITE with red text and red outline (no big red fills); Link text only; muted = DisabledBack/DisabledText. Height 32. Corners are antialiased painted paths, never a Region.
Pills (StatusPill): height 22 logical px, Small font, never scaled up inside grid cells.
Grids (Theme.StyleGrid): white, no vertical lines, thin horizontal Border lines, header row in SurfaceAlt with muted semibold text, row height 36, selection PrimaryTint, no outer border, money columns right-aligned.
UI text that may contain "&" must use UseMnemonic = false or TextFormatFlags.NoPrefix.

## 3. PHASES M0 TO M2: DONE (summary only)

M0: root cause of the blank Contacts screen was an undocked StateOverlay collapsing to 150x150 inside ListScreenLayout.
M1: navy/white tokens and shared controls restyled; StateOverlay defaults to Dock.Fill; AvatarBadge and BentoGrid added; AssertFillsCell added to the harness; design-sheet.png produced.
M2: full-height navy sidebar, fixed 44 px nav rows with a spacer, "&" fix, top bar fix, ModuleAccess role-denied = Hidden. Expected visibility: TenantAdmin sees 7 items; BranchManager hides Team and Review; Agent hides Deals, Team and Review; SuperAdmin and null tier see none.

## 4. PHASE M3: CONTACTS LIST + CONTACT DETAIL PANE

First action in the session: confirm this file was read, and add ONE line to AGENTS.md (create the file only if it is missing, keep existing content): "UI work: follow docs/UI_MASTER_PROMPT.md (standing rules S1-S13, phases M0-M9) and report in the S13 format." That is the only change allowed outside the UI files and docs.

1. Contacts list: the root cause (overlay collapse) is fixed. Prove it with S10: 24 rows render across the full width, 0 rows show Empty, a failed load shows Error with a working Try again, and the reload after "Contact saved." shows the new row. Keep the ContactsView.cs:353 summary behavior.
2. Re-lay out as bento: no duplicate title. One filter card (search, kind chips All/Customers/Clients/Landowners, agent filter, actions New contact and Import CSV right-aligned) above one list card; the list card fills the remaining height. The detail pane (the existing right pane) opens as its own card at the right with the existing adjustable width.
3. S6 for roles: roles not allowed see NO agent filter, NO Import CSV, NO New contact if the role may not capture, and no role-denied detail action (including Archive and Documents). State-based ones (read-only subscription, busy, nothing selected) stay muted with a reason. Keep exactly who may do what.
4. Detail pane: restyle with shared controls (contact header with AvatarBadge, DetailSection, one SummaryTile or card per deal, lead/interaction history, parcels, one right-aligned wrapping action row). No nested scrollbars. Keep slot hosting (contact-detail.sections, contact-detail.actions; the Guid is person.ContactId ?? person.Id as documented) and all 3B behavior. Use the shared deal-action rules as they exist today; the final single source of truth comes in M6.
5. Own width file: the Contacts detail pane must NOT share parcel-map.settings with the parcel inspector. Use contacts-detail.settings in %LOCALAPPDATA%\WayPlot\, same single invariant integer in device pixels, same clamp logic, same default. Do not migrate old values. Do not touch PipelineView.
6. Tests and snapshots (S10) for: 24 rows, 0 rows, error, loading; a client with 2 deals; a non-client; TenantAdmin vs Agent.

M3 addendum (from the user, all mandatory):
C1. Replace the raw color literals that docs/UI_INVENTORY.md "Raw color literals to remove" assigns to M3 (ContactsView.cs:193, ContactsView.Designer.cs:109, and any others listed for M3) with Theme tokens.
C2. Remove the screen's own big "Contacts" title (the top bar already shows it); keep one muted subtitle line only if it adds information.
C3. Use AssertFillsCell on every container of the Contacts screen and the detail pane. Save snapshots to ...\wayplot-snapshots\M3\ for: list with 24 rows, 0 rows, error, loading; detail pane for a client with 2 deals and for a non-client; each as TenantAdmin and as Agent, at 1366x768 and 1920x1080. List every PNG path.
C4. In the report list every control that changed from muted to hidden (file and line) and confirm no permission rule changed.
C5. Separate width file for the Contacts detail pane (contacts-detail.settings), as in step 5.
C6. The M2 snapshots used placeholder screens. For M3 ALSO render the real ContactsView inside the real MainShell (stub the other screens, reuse the shell test doubles) at 1366x768 as TenantAdmin and as Agent, so the title is not duplicated and the page looks right inside the shell. Save as M3\shell-contacts-TenantAdmin-1366x768.png and M3\shell-contacts-Agent-1366x768.png. Assert the page fills the content area under the top bar and beside the sidebar.

Report in the S13 format and STOP for GO M4.

## 5. PHASE M4: PIPELINE SUMMARY, SEGREGATED BY STAGE

Problem: it is a "summary" but shows one flat list, with oversized stage pills in the grid that cut rows, and the title is duplicated.
1. Find how the board data is delivered (the earlier inventory said LeadService.GetPipelineBoardAsync builds board columns; check what PipelineSummaryPresenter actually receives). If leads arrive flat, group them client-side by stage in the provider's order. No API change. Stage names and order stay provider-driven; never hardcode them.
2. Layout:
- Top: a slim filter card (search, parcel, agent, "Include closed and lost", Refresh with SetRefreshBusy kept, Configure stages for admins) and a row of SummaryTiles derived from the loaded data (Total leads, Open leads, and one tile per stage if it fits; otherwise Total, Open, Closed, Lost). Derived counts only.
- Body: a BentoGrid of STAGE CARDS, one per configured stage in provider order. Each card: stage name with a colored dot, a count pill, and a compact list of that stage's leads: contact name (semibold), parcel, agent, days in stage, plus the existing "closed request" and "deal" indicators as small pills when they exist today. Show the first 6 leads, then a "Show N more" link that expands the card in place. An empty stage keeps its card with a muted "No leads" line. When "Include closed and lost" is off, the Closed and Lost cards are not shown (layout-only).
- Keep: Enter or double-click on a lead opens its contact (ShowContactRequested > MainShell.ShowContact with card.ContactId); keyboard navigation between leads within and across cards; the PipelineStagesDialog entry point.
- Remove the old giant stage-chip row and the flat grid. Remove the in-screen title.
3. Slots: pipeline.filters stays in the filter card; pipeline.card-badges contributed pills render next to each lead's own pills, keyed by LeadCardDto.LeadId. Empty = no space.
4. S6: Configure stages and the agent filter are HIDDEN for non-admins; a read-only workspace mutes Configure stages for admins with the existing reason.
5. States via StateOverlay; every load ends in Content/Empty/Error; Refresh always ends.
6. Remove the raw color literals assigned to M4 in docs/UI_INVENTORY.md (PipelineColumnControl, PipelineSummaryView.Designer.cs and others listed).
7. Tests: grouping logic (provider order; a lead whose stage is not in the provider list goes to an "Other" card, or is reported, pick the safest and say which), first-6 / show-more logic, closed/lost toggle, final state rule. Snapshots with 12 stages, 0 / 1 / 200 leads, long names, TenantAdmin and Agent, plus the real view inside the real MainShell.
STOP for GO M5.

## 6. PHASE M5: PARCEL INFORMATION PANE

Problems seen: a nested scrollbar inside the "Parcel details" card; button groups (Parcel, Owner) with large empty areas between them; "Archive" and "Archive owner" as big solid red buttons; the Photos card has a huge empty area under the thumbnail; the leads list has a fixed oversized height.
Layout only; do not touch photo logic, map code or permissions.
1. One outer scroll for the whole panel; NO inner scrollbars except the leads list when it has more than 6 rows. Remove every fixed height; AutoSize everything; section gap 12, card padding 16.
2. Order and content (existing fields only): Header card (parcel label large, ParcelStatus pill, Close) > Facts card in a compact TWO-COLUMN key/value grid (halves the height; the existing 13 facts; long values wrap) > a small Description block with "Last changed" as muted caption text (no big headings) > Actions card > Photos card > Leads card.
3. Actions card: equal-width buttons in a 2-column grid filling the card width, grouped by small captions (Parcel, Owner) ONLY when at least one button in the group is visible. Role-denied buttons are HIDDEN (S6), so a group may shrink or disappear with no gap. State-muted buttons stay with a reason. At most one Primary; Danger buttons (Archive, Archive owner, Remove photo) use the outline style and sit last in their group.
4. Photos card: header row with "Photos" and its buttons (Add photos, Remove, Documents) right-aligned in one wrapping row; the thumbnail strip height equals the thumbnail height plus 8 px; with zero photos show one compact muted line "No photos yet" instead of an empty strip; the "N photos" caption sits inline in the header.
5. Leads card: header "N leads" with "Attach lead" right-aligned; the list auto-sizes to its rows (max 6 visible, then it scrolls inside only that card); columns Contact and Stage with the stage as a small pill.
6. Keep: the splitter width clamp (280 logical min, 60% max), hide-until-selected, every handler, the hand-offs. Parcel and Contacts widths stay independent (M3).
7. Remove the raw color literals assigned to M5 in docs/UI_INVENTORY.md (ParcelColors and others).
8. Tests: action grid availability per role / read-only / busy / no selection (hidden vs muted per S6), photo strip height rule, leads row cap. Snapshots (map replaced by a placeholder) with a long description, 0 / 1 / 12 photos, 2 and 12 leads, TenantAdmin and Agent.
STOP for GO M6.

## 7. PHASE M6: DEALS AND PAYMENTS (+ shared deal actions)

READ FIRST and report: DealsView and Designer, its presenter and view interface, DealCardControl and every place it is used, the native deal actions built in ContactsView in 3B (ContactDetailPresentation), and the section "Deal actions: current duplicated conditions" in docs/UI_INVENTORY.md. List every button, handler and condition, and every Roles.* use with file and line.
1. One headless presentation class (for example DealActionPresentation) giving per action: visible, enabled, reason, ButtonKind. Conditions equal today's: Record payment (non-pending Current or Overdue deals; agent or admin); Confirm and Return request (pending; admin); Cancel request (pending; agent); Cancel deal and Default deal (non-pending Current or Overdue; admin); Documents per the existing documents permission; payment Confirm and Return (AwaitingAdmin; admin). Apply S6: role-denied = hidden; read-only workspace = muted with the existing read-only reason; workflow-status mismatch = hidden. Danger only for Cancel deal and Default deal (outline style).
2. DealCardControl uses that class, and the ContactsView detail pane uses the same class or control, so there is one source of truth. Add parity tests against the 3B table (updated for S6).
3. Deals screen as bento: ListScreenLayout (search, existing filters, existing actions) with SummaryTiles on top derived from the loaded deals (open, overdue, fully paid; derived counts only), a styled grid with DealStatus pills, and a detail area (DetailSection plus SummaryTiles for balance and next due date; payments history in a styled list with PaymentStatus pills; keep content and order). Peso formatting exactly as today. Remove the in-screen title.
4. Slots: host `deals.filters` (registered in T1, first hosted here), `deals.actions` and `deal-detail.sections`; the Guid passed is the deal id; document it. Empty = no space. All three need S15 fake-contribution tests in this phase.
5. Remove the raw color literals assigned to M6 in docs/UI_INVENTORY.md (DealCardControl including #B23131, MoneyBarControl, TerminateDealDialog).
6. StateOverlay states, IScreenView, no orphaned designer controls. Tests and snapshots (0 / 1 / 200 deals, a deal with 12 payments, TenantAdmin / Agent / read-only).
STOP for GO M7.

## 8. PHASE M7: COMMISSIONS (agent cards for the admin)

Current screen: one large padded card with a plain list and four top buttons. Not restyled yet.
1. READ FIRST and report: CommissionsView, its presenter and DTO fields (find the REAL recipient fields: is there a recipient staff id, a recipient type, or only a name string such as "Ana" / "Company"?), how the agent-only data rule is enforced (agents receive only their own rows; keep it), and every button with handler and condition. Group by the stable recipient id if it exists; if only a name exists, group by name and report the collision risk.
2. TENANT ADMIN layout (bento):
- Top: SummaryTiles for the whole tenant: Pending (sum and count), Current (sum), Paid (sum).
- Recipient cards: a BentoGrid with one card per recipient (each agent and the Company share), each showing an AvatarBadge, the name, a caption (Agent or Company), "Current commission" (peso, large), "Pending commission" (peso, large) and small counts. The first card is "All recipients" (tenant totals), selected by default. Clicking a card selects it (navy 2 px border + PrimaryTint background) and the DETAIL card shows the recipient's name and the two figures large, then that recipient's commission rows in the styled grid (Payout, Contact, Parcel, Amount, Status pill, Created, Paid date), with Approve and Mark Paid for the selected row. Clicking the selected card again returns to "All recipients". Keyboard: arrow keys move between cards, Enter selects.
- Definitions (derived from existing rows, no new data): Pending commission = sum of rows with status Pending. Current commission = sum of rows with status Approved plus Paid. Rows with status Cancelled are excluded from every figure. Rows with status PaidNeedsReview are excluded from Current and shown as a small warning pill count on the card. Put these definitions in docs/UI_INVENTORY.md and in a one-line tooltip on the figures. (The user may change this definition; check the STATUS block at the top of this file for an update.)
- Header actions: Company profile and Commission rules (admin only; role-denied = hidden for others). Approve and Mark Paid are muted with a reason when no row is selected or the row's status does not allow it, muted in a read-only workspace, hidden for non-admins.
- Grid fixes: show dates in a short form that is not truncated (for example "Nov 20, 2026 7:58 PM", column auto-sized), right-align money, status as pills. Replace "&" labels safely (UseMnemonic = false). Remove the in-screen title.
3. AGENT layout: no cards of other people (agents receive only their own rows). Show their own SummaryTiles (Pending, Current) and their own list; Approve, Mark Paid and Commission rules are HIDDEN (S6); Company profile follows the existing permission (hidden if the role may not use it).
4. States, IScreenView, no new slot keys, tests (grouping, definitions with Cancelled and PaidNeedsReview rows, selection toggle, action availability per role and state). T1 registered `commissions.filters` and `commissions.tiles`; M7 hosts both and adds S15 fake-contribution tests for them. Snapshots: admin with 4 agents plus company and 30 rows, agent with 3 rows, 0 rows, read-only; plus the real view inside the real MainShell.

Approve and Mark Paid live in Review, not Commissions.

STOP for GO M8.

## 9. PHASE M8: REVIEW, TEAM, DIALOGS, LOGIN, ROLE LITERALS

1. "Review" (nav key "review"): read it; if it is a deals/payments review queue, restyle it as a bento list with the shared controls; if it is something else, tell the user before touching it.
2. Team admin screen and every dialog (Add lead, Contact dialog, Import CSV, Documents, Pipeline stages, Commission rules, Company profile, login, any other Form-derived class found by searching ShowDialog / DialogResult): move to DialogBase with FormSection/FieldRow, no absolute positions, required marks, inline validation in Danger color, Primary/Secondary buttons in the footer, sized by content with a 90% screen cap and content scroll. Login restyled with the same tokens (navy panel + white card is fine; keep behavior).
3. Remove the role literals AddLeadDialog.cs:49 and TeamAdminView.cs:190 and 193, using existing permission members or presenter bools with identical behavior; report before/after. Apply S6 in these screens.
4. Tests and snapshots for each dialog (headless; DPI scaling where the harness allows, otherwise say what could not be verified).
STOP for GO M9.

## 10. PHASE M9: HARDENING AND FINAL CHECKS (merge only after "MERGE NOW")

1. Re-scan all Forms and UserControls for: absolute Location/Size on layout-relevant controls, missing AutoScaleMode = Dpi, hard-coded Color/Font literals outside Theme.cs, "&" mnemonic problems, nested scrollbars, fixed heights on variable content, Visible = false used for role-denied controls (must follow S6), content hosts that do not fill their cell (AssertFillsCell). Fix or list each exception.
2. Write docs/UI_TESTING.md: a manual checklist with checkboxes for 100/125/150% scaling, 1366x768 and 1920x1080, minimum window, every screen as TenantAdmin (admin.a) and Agent (ana.a), read-only workspace, empty and error states with the API stopped, hidden vs muted per S6, and the snapshot folder location.
3. Final full build and test, protected-path git diff stat (IParcelMapControl, LeafletMapControl*, assets, MainShell hand-off), GIT STATE, and the list of anything that still needs the user's eyes. Then wait.
4. ONLY when the user types "MERGE NOW": confirm build 0 errors and all tests pass; `git status --short`; make sure no bin/obj/.vs/secrets/appsettings with real keys are staged (STOP if any); commit on copilot/ui-overhaul in a few grouped commits; `git checkout master` (use `main` if that is the real name and say so); `git merge --ff-only copilot/ui-overhaul` (else `--no-ff`; on conflicts STOP and list files); verify on master with git branch --show-current, git log --oneline -8, that WayPlot/UI/Theme.cs, NavSidebar.cs, AppModules.cs, docs/UI_MASTER_PROMPT.md and docs/UI_TESTING.md exist, and rebuild and retest on master. Do NOT push, do not delete the branch, do not force anything. Tell the user to stop the running API and app, check out master in Visual Studio, and Clean + Rebuild.

## 11. ADDENDA LOG (already applied, kept for history)

A1 to A4 (M1): StateOverlay Dock = Fill by default; ListScreenLayout docks its overlay; AssertFillsCell helper; snapshots; harness kept outside the repo.
B1 to B4 (M2): antialiased button painting (no Region); MainShell built headlessly with test doubles; "&" NoPrefix assertion; raw color literal checklist in docs/UI_INVENTORY.md assigned to phases M3 (contacts), M4 (pipeline), M5 (parcel), M6 (deals).
