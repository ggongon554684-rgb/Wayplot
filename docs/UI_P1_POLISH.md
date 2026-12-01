# P1: Visual polish pass (runs before M6)

Read docs/UI_MASTER_PROMPT.md first (standing rules S1 to S13, design baseline). This file adds phase P1 and the new standing rule S14. Report in the S13 format, with the before and after measurement tables first. The agent cannot see images: say that the PNGs need the user's eyes. STOP for GO M6 when done.

## Context

The user ran the app (display scaling 125%, window about 1917x1020 device px) and found visible defects that every earlier harness missed. Earlier harnesses asserted that controls fit inside their parents, not that the screen matches the design, and they ran DPI-virtualized. Evidence: the M5 machine probe printed system=96 desktop=120 screen=1536x864 while every harness form reported DeviceDpi=96 and AutoScaleFactor=1x1. That is a 1920x1080 screen at 125% seen through DPI virtualization, so the harness never exercised the user's scaling. The "simulated 125%" run used a reflection hack and is not proof.

This phase fixes the defects and adds numeric DESIGN CONFORMANCE checks (S14) so they cannot come back.

## Q items (decisions already made, apply first)

Q1. The user has just committed everything (M0 to M5) on copilot/ui-overhaul. Protected-path diffs are now measured against that commit (the new HEAD). Start by running `git log --oneline -3` and `git status --short` and report them.

Q2. MAINSHELL CLEANUP. During M5 the agent reverted WayPlot/Views/MainShell.cs to the old Phase 2 version (to satisfy a diff-against-old-HEAD rule that no longer applies) and moved the accepted M2 layout into MainShell.Designer.cs as ApplyAcceptedShellLayout(). Fix this properly: put the shell layout code back where it belongs (MainShell.cs and its Designer, one place, no workaround method), keep the public members (AddTopBarItem, AddStatusItem, ShowParcelOnMap, ShowContact, SignOutRequested, IsSigningOut) and the ShowView/factory/hand-off behavior exactly as in the committed code, and prove it with the existing shell tests plus the shell harness. MainShell.cs may change in this phase (top bar fixes below); the hand-off members must not change behavior.

Q3. PROTECTED PATHS at the end of every phase: `git diff --stat HEAD -- WayPlot/UI/IParcelMapControl.cs WayPlot/UI/LeafletMapControl.cs WayPlot/UI/LeafletMapControl.Designer.cs WayPlot/assets` must be empty. For MainShell.cs report the diff stat and confirm only the P1.2 top bar changes and the Q2 cleanup are in it.

Q4. Baseline: run `dotnet build WayPlot\WayPlot.slnx` and `dotnet test WayPlot.Tests\WayPlot.Tests.csproj` first; the accepted count is 228. If different, STOP and report.

## P1.0 Before changing anything

a) FIX THE HARNESS DPI. Every visual harness (M3, M4, M5 and any you create) must be truly PerMonitorV2: call `Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)` as the first statement in Main, before any control or form is created (and keep ApplicationHighDpiMode in the harness csproj, or embed an app.manifest with dpiAwareness PerMonitorV2). Print: the process DPI awareness context (GetThreadDpiAwarenessContext and GetAwarenessFromDpiAwarenessContext, or equivalent), the system DPI (GetDpiForSystem), the monitor DPI, each form's DeviceDpi, and the AutoScaleFactor. FAIL the run loudly if the form's DeviceDpi differs from the monitor DPI, or if the screen size reported is the virtualized one (1536x864 on a 1920x1080 display). If it cannot reach the real DPI, state exactly why and what you tried. Do NOT use the reflection injection of _currentAutoScaleDimensions as evidence of scaling.
b) At the real DPI, reproduce each defect below in the harness and report the MEASURED value in logical px (a "before" table). After the fixes, report the "after" table.

## P1.1 Sidebar (NavSidebar)

Nav item text starts flush at the left edge. Spec (logical px): sidebar 240 wide; each item rectangle inset 12 from the left and right edges of the sidebar; text left padding 16 inside the item, so the text starts 28 from the sidebar edge; item height 44; the wordmark, the tenant name and the section captions also start at 28; the active item is a rounded (radius 10) SidebarActive pill inside the 12 px inset, never touching the sidebar edges.

## P1.2 Top bar (MainShell)

(a) The 1 px bottom border must span the FULL width of the content column including the right cluster; today it ends about 380 px short of the right edge. Draw it on the full-width bar panel, not on the title cell.
(b) Cluster order left to right: AvatarBadge (initials, size S), display name, role StatusPill, "Sign out" link. Today it is reversed (Sign out, role, name) and has no avatar. Use explicit slot order values in OrderedSlotPanel so the order is right without right-to-left flow tricks.
(c) The cluster's vertical center must equal the page title's vertical center (today it sits about 8 px higher).

## P1.3 Filter cards (ListScreenLayout and PipelineSummaryView)

Today the filter card is about 330 logical px tall with a "Filters" heading, a description line and stacked buttons. Spec: NO heading and NO description text inside a filter card. One row: search, chips or combos, flexible space, then the right-aligned action buttons on the SAME row. It wraps to a second row only when the row truly does not fit. For a one-row filter card at least 1100 logical px wide the card height must be at most 72 logical px. Find why the card over-measures (check for logical versus device pixel double scaling in SyncFilterCardContentHeight and similar code) and report the cause. The row count text ("31 people") becomes a muted caption on the top line of the LIST card, keeping the existing ShowContacts summary behavior. Pipeline: the instruction line ("Where every lead stands...") becomes a muted caption in the stage area header, not in the filter card; button order is Configure stages then Refresh (Refresh last).

## P1.4 Pipeline tiles and stage cards

Today the 4 summary tiles are laid out by BentoGrid as a 2x2 grid of cards about 120 px tall. Spec: tiles in ONE row using a TableLayoutPanel with equal percent columns (not BentoGrid); each tile at most 96 logical px tall; one row whenever the available width is at least 720 logical px (stack to 2x2 only below that). Stage cards: BentoGrid column rule becomes columns = max(1, min(4, floor((availableWidth + gap) / (320 + gap)))) with a 320 logical px minimum card width; at about 1246 logical px of content width this gives 3 columns (today it gives 2). Update the tile-fit rule and its tests.

## P1.5 Danger buttons

"Archive contact" renders as a SOLID RED fill. Danger must always be the outline style (Surface fill, Danger text and a 1 px Danger outline) in StyledButton, also when the button is created through any other path (ButtonStyle.Apply, Theme.CreateButton, ButtonAvailability with ButtonKind.Danger, views). Find why this one is filled and fix it at the source. Add a pixel assertion that the center of every Danger button is the Surface color, and scan the repo for any other place that paints a solid red fill on a button.

## P1.6 Pills (StatusPill)

Pills are tinted-fill with colored text and NO outline, exactly 22 logical px tall, Small font, in headers, cards, lists and grid cells (the "Available" pill in the parcel pane is about 27 logical px tall and outlined today). Tint and text pairs: green bg #E3F4EC text #17704A; amber bg #FBF1DC text #8A5A0B; red bg #FBE7E4 text #A93226; blue bg #E6EEFB text #2A5CB0; purple bg #EEE9FA text #5B3FA8; neutral bg #EEF1F6 text #55607A; navy bg PrimaryTint text Primary. Put these in Theme as tokens (PillGreenBack, PillGreenText and so on) and make StatusStyleRegistry resolve to the pair, not to a single color. Update tests.

## P1.7 DetailSection blank space (DetailSection.SizeToRows, Contacts detail pane)

The "Contact details" card has about 120 logical px of empty space below its last row, and lead history rows wrap onto two lines ("Stage: Lost" over "Agent: Ana"). Spec: card height = padding + heading + sum of row heights + padding with at most 8 px of slack; key column fixed at 35%, value column fills; lead history is one row per lead: parcel (semibold), stage as a pill, agent as muted text, on one line when it fits.

## P1.8 Contact detail actions

Today every action sits on its own right-aligned row with ragged widths. Spec: (a) contact-level actions (Edit contact, Add lead, Archive contact) in one wrapping row of equal-width buttons, 2 per row, Primary last; (b) per-lead and per-deal actions are grouped under a small caption with the parcel label (for example "Blk 1 Lot 3"), and the buttons inside the group carry SHORT labels (Show on map, Switch lot, Request Closed) in an equal-width 2-column grid; the full text with the parcel stays in the tooltip. Update the tests that search for button text. Behavior, permissions and slot hosting are unchanged.

## P1.9 Grids (Theme.StyleGrid)

The header row has an outline box and vertical separators. Spec: BorderStyle None, ColumnHeadersBorderStyle None (or the style that draws no vertical lines; prove it by pixel sampling between two header cells), CellBorderStyle SingleHorizontal in the Border color, header fill SurfaceAlt, no outer border. When the Contacts detail pane is open and the list is narrower than 760 logical px, hide the lowest-priority columns (Parcels first, then Email) instead of showing a horizontal scrollbar; the values remain visible in the detail pane. Presentation only; document the rule.

## P1.10 Splitters (ParcelMapView and ContactsView)

The SplitContainer shows a dotted handle. Make it a flat 6 px splitter painted in the Canvas color, no dots, no focus rectangle (custom Paint on the splitter rectangle), keeping the existing min/max clamp, hide-until-selected and width persistence. Do not touch the map control or WebView2.

## P1.11 Scroll host color

The scroll viewport behind the pipeline tiles and stage cards is a different shade from the canvas. Every scroll host and layout panel on a page must use Theme.Canvas (or be transparent) so only cards are white.

## P1.12 Snapshots

At the real DPI (P1.0a) and at 1366x768, 1920x1080 and 1100x700, save to C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-snapshots\P1\: the real MainShell with the real Contacts (detail pane open and closed), the real Pipeline summary, and the real Parcel map layout with a selected parcel (placeholder map, no WebView2), each as TenantAdmin and as Agent; plus design-sheet.png. List every path.

## P1.13 NEW STANDING RULE S14 (add it to docs/UI_MASTER_PROMPT.md and enforce it in every harness from now on)

DESIGN CONFORMANCE NUMBERS, asserted at the real DPI in logical px:
- nav text left offset is at least 24; the active nav pill is inset at least 8 from both sidebar edges;
- the top bar border has a pixel at x = width - 10;
- the top bar cluster's vertical center is within 2 px of the title's vertical center;
- a one-row filter card is at most 72 tall; no heading label inside a filter card;
- summary tiles share one Top and are at most 96 tall when the width is at least 720;
- stage-card columns equal the P1.4 formula;
- pills are 22 tall with no border;
- Danger button centers are Surface colored;
- DetailSection: last child bottom plus padding is within 8 px of the section height;
- grids: BorderStyle None and no vertical header separators;
- scroll hosts have BackColor equal to Canvas;
- harness DeviceDpi equals the monitor DPI.
A phase is NOT done if any S14 assertion fails.

Also update the STATUS block in docs/UI_MASTER_PROMPT.md: M0 to M5 done, P1 done, NEXT M6; and note that every later phase must run the S14 assertions.

## Constraints (unchanged)

UI only; no service, permission-rule, Domain, Infrastructure, API, migration or NuGet changes; no commit (the user commits between phases); protected map paths untouched (Q3); run the full build and test.
