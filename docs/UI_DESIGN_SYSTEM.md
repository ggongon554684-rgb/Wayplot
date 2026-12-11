# WayPlot UI Design System — Phase 1

Phase 1 provides tokens and shared controls only. No screen was restyled in this phase. The
full inventory and the reported problems are in `docs/UI_INVENTORY.md`.

## 1. High-DPI configuration

`WayPlot/WayPlot.csproj` line 30 now contains:

```xml
<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
```

`Program.cs:21` already calls `ApplicationConfiguration.Initialize()`. Confirmation: a rebuild
with `EmitCompilerGeneratedFiles=true` produced
`ApplicationConfiguration.g.cs` containing
`Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);` (line 26 of the generated file).
The normal solution build then succeeded with 0 warnings and 0 errors.

## 2. Tokens (`WayPlot/UI/Theme/Theme.cs`) — M1 navy/white bento

| Token | Value | Use |
|---|---|---|
| `Primary` | `#2563EB` | Blue accent token; Primary buttons use `Navy` |
| `PrimaryDark` | `#1D4ED8` | Blue accent hover token |
| `PrimaryTint` | `#EFF6FF` | Hover for secondary actions, selection |
| `Background` (Canvas) | `#F3F5FA` | Window/page background |
| `Surface` | `#FFFFFF` | Cards and content panels |
| `SurfaceAlt` | `#F8FAFD` | Grid header row, subtle surfaces |
| `Border` | `#E4E9F3` | Card and input borders, grid lines |
| `TextPrimary` | `#0F1B33` | Body text |
| `TextMuted` | `#66738F` | Secondary text, unknown stage |
| `DisabledBack` | `#EDF0F6` | Muted control fill |
| `DisabledText` | `#A3ADC2` | Muted control text |
| `Success` | `#1E8E5A` | Closed / confirmed |
| `Warning` | `#B7791F` | Negotiation / needs attention |
| `Danger` | `#C0392B` | Lost / error |
| `Info` | `#3F7DD8` | Contacted / information |
| `Viewing` | `#7A5BC7` | Viewing stage only |
| `Navy` | `#172554` | Sidebar and Primary/Navy button fill |
| `SidebarActive` | `#1E3A8A` | Active nav item and Primary/Navy button hover |
| `SidebarText` | `#D6DEEF` | Sidebar text (new M1) |
| `SidebarTextMuted` | `#8EA0C4` | Sidebar muted text (new M1) |
| `ErrorText` | `#8F2A1B` | Error/status text (M1: migrated from the `#8F2A1B` literal) |

Stage colours are mapped **by runtime name** in `Theme.StageColor(string?)`:
New → `TextMuted`, Contacted → `Info`, Viewing → `Viewing`, Negotiation → `Warning`,
Closed → `Success`, Lost → `Danger`; anything else → `TextMuted`. Stage names and order still
come from `IPipelineStageProvider`; never loop over `LeadStage` or hard-code names in a view.

Typography (M1): Segoe UI Body 9.5pt, Small 8.5pt, Heading 12pt semibold, Title 18pt semibold,
Nav 10pt semibold, Stat 22pt semibold. `SemiBold()` uses the "Segoe UI Semibold" family when
installed and falls back to Segoe UI bold.

Spacing: 4 / 8 / 12 / 16 / 24 (`SpaceXs` … `SpaceXl`). Sizes: control 32, grid row 36,
nav item 44, sidebar 220, top bar 56, status strip 28, minimum window 1100 × 700.
Radius: card 16, button 10, input 8 (`CardRadius`, `ButtonRadius`, `InputRadius`; pill = full).

Legacy names (`Page`, `Text`, `Muted`, `SurfaceHover`, `Disabled`, `ButtonHeight`, `TileRadius`)
remain as aliases so existing screens compile. `Navy` is now a real sidebar colour, not an alias.
New code uses the semantic names.

## 3. Shared controls

- `StyledButton` — the only button styling implementation. Primary and Navy actions use
  `Theme.Navy` with `Theme.SidebarActive` hover/pressed; `Theme.Primary` remains an accent token.
  `Primary` selects the palette;
  `ApplyAvailability(ButtonAvailability, ToolTip?)` applies a decision from existing permission
  code, including the disabled-reason tooltip.
- `ButtonStyle.Apply` / `ButtonStyle.ApplyAvailability` — unchanged public signatures, now
  delegate to `StyledButton`. Existing designer call sites need no changes. `ButtonAvailability`
  and `EnumText` are unchanged.
- `StatusPill` — generic rounded text pill with a `PillTone` and `SetStage(string?)` for the
  stage-name mapping above. No domain type is referenced.
- `Card` — extends the existing `RoundedPanel` with an optional `Title` and a docked `Content`
  panel. No duplicate rounded-surface implementation.
- `StateOverlay` — `Loading / Content / Empty / Error` host. Screens supply a content control
  and strings; a load must always finish in a non-loading state via `try/catch/finally`.
- `DialogBase` — modal chrome with `Heading`, `ContentPanel`, `FooterPanel` and
  `AddFooterButton`. Concrete dialogs supply their own fields and handlers.
- `Theme.StyleGrid(DataGridView)` — visual styling only. It never changes selection mode,
  edit flags, sorting or other behaviour.

All controls above take strings, colours, delegates or controls. None references a domain
entity; domain mapping belongs in screens and presenters.

M1 additions: `AvatarBadge` (circle with initials from a string; colour from a stable hash into
five navy tints; `PersonName` + `BadgeSize` Small/Medium/Large) and `BentoGrid` (AutoSize rows,
no own scroll). P1 changed the `BentoGrid` rule to
`columns = max(1, min(4, floor((availableWidth + gap) / (320 + gap))))` with a 320 logical px
minimum card width; summary tiles no longer use it — they use a `TableLayoutPanel` with equal
percent columns, one row at >= 720 logical px and 2x2 below. `StyledButton` has a
`Kind` (Primary/Secondary/Danger/Link) with rounded corners
(radius `ButtonRadius`) and a Danger outline on every creation path; `Primary` remains as a
backward-compatible alias. `StatusPill` is 22 logical px tall with the `Small` font, no outline,
and its fill/text pair comes from `StatusStyleRegistry` (P1.6 tokens in `Theme`).
`Theme.StyleGrid` uses `SurfaceAlt` for the header, a white (non-alternating) body,
`BorderStyle.None`, `ColumnHeadersBorderStyle.None` and `CellBorderStyle.SingleHorizontal`, so
there are no vertical header separators or outer border.

P1 additions: `Theme.Canvas` aliases `Theme.Background` (`#F3F5FA`); every page scroll host and
layout panel uses Canvas or transparent, so only cards are white. Contacts grid columns are
presentation-only responsive: while the detail pane is open and the list is narrower than 760
logical px, `Parcels` is hidden first, then `Email`; both are restored when the list is wider or
the detail pane closes. The values stay available in the detail pane.

M0 fix (carried into M1): `StateOverlay` defaults to `Dock = DockStyle.Fill`, and
`ListScreenLayout` docks its overlay before adding it to the cell — the blank-contacts root
cause. `docs/UI_INVENTORY.md` §"M0 findings" records the diagnosis.

## 4. Module registry and gating (E1)

- `AppModuleDescriptor` holds `Key`, `Title`, `IconGlyph`, `NavSection`, `Order`,
  `RequiredTier`, `AllowedRoles` and a `Func<Control>` factory. `Key` and factory match the
  existing `Program.cs` dictionary (`parcel-map`, `contacts`, `pipeline-summary`, `deals`,
  `commissions`, `team`, `review`). `Create(...)` is a short registration helper.
- `NavSection` has `Main`, `Intelligence`, `Actions`, `Branches`, `Admin`.
- `ModuleAccess.Evaluate(descriptor, ICurrentUser)` is the only gating decision:
  tier too low or unknown → `Hidden`; role not allowed → `Muted` with a reason;
  otherwise `Visible`. Read-only subscriptions keep their existing banner/permission handling.
- The shell will build its sidebar by grouping descriptors by section and sorting by `Order`,
  with empty sections rendering nothing. That wiring is Phase 2. Tier B/C descriptors are not
  created here and no "coming soon" item is present.

`Tier`, `Roles` and `ICurrentUser.Tier` already exist in `WayPlot.domain`, so no tier type was
invented and there is no tier-data blocker. A null `Tier` at runtime is treated as Hidden with
the reason "Plan information is unavailable." rather than being guessed.

## 5. Rules for later phases

- Add a Tier A/B/C screen by adding a descriptor + registration; do not edit shell layout,
  theme, shared controls or an existing Tier A screen's layout code.
- Tier B and C are added only by adding screens and registrations later. Nothing is stubbed now.
- Role and tier checks live in `ModuleAccess` or existing permission code. Views use
  `ButtonAvailability` and ask presenters; they contain no role-name comparisons or tier checks.
- Muted controls are visible, clearly disabled and carry a short reason where practical.
  Controls hidden because they are irrelevant to the layout stay hidden.
- No personal data in logs or screenshots used for verification.

## 6. Semantic tokens (Phase 1b)

`Theme.cs` now has a named semantic block: `SurfaceAlt` = `#FAFBFA`, `Accent` = `Primary`,
`Positive` = `Success`, `Negative` = `Danger`, `Caution` = `Warning`, `InfoColor` = `Info`.
`Surface`, `TextPrimary` and `TextMuted` already existed in Phase 1 and are reused rather than
redeclared. New features use these names, never raw hex.

## 7. StatusStyleRegistry (`WayPlot/UI/Theme/StatusStyleRegistry.cs`)

`Register(category, value, colour)` adds or replaces a mapping; `Resolve(category, value)`
returns the colour or `Theme.TextMuted` for an unknown category/value. Lookup is
case-insensitive. Registered Tier A categories:

| Category | Values |
|---|---|
| `PipelineStage` | New, Contacted, Viewing, Negotiation, Closed, Lost |
| `ParcelStatus` | Available, Reserved, Sold, Leased (exact `ParcelStatus` names) |
| `PaymentStatus` | AwaitingAdmin, Confirmed, Returned (exact `PaymentStatus` names) |
| `DealStatus` | Current, Overdue, FullyPaid, Cancelled, Defaulted (exact `DealStatus` names) |
| `CommissionStatus` | Pending, Approved, Paid, Cancelled, PaidNeedsReview (exact `CommissionStatus` names) |
| `ContactTag` | Client |

Phase 2 correction: the Phase 1b `PaymentStatus` entries `Current`/`Overdue` were `DealStatus`
names and were removed. `Approved` moved from the Info tone to the Positive family, and the
missing `CommissionStatus` values were registered. Unknown values still fall back to
`Theme.TextMuted`.

`ValidationRules.IsSatisfied(required, value)` is a pure rule shared by `FieldRow` and
`ReasonDialog`, testable without a display.

## 8. New generic controls (Phase 1b)

All are in `WayPlot/UI`, take only strings/colours/delegates/controls, and reference no domain
entity. Every colour and font comes from `Theme`.

- `ListScreenLayout` — put it in the screen with `Dock = Fill`; set `Title` and add filters or
  buttons to `FiltersPanel` / `ActionsPanel`; bind `Grid`, call `SetState(...)` and handle
  `SearchChanged`, `SetEmptyAction(...)` or `ErrorRetry`.
- `FieldRow` — create it with an optional input control and set `LabelText` / `Required`; add it
  to a `FormSection`, then call `SetError(...)` or `ClearError()` from validation.
- `FormSection` — construct with a title and call `AddRow(...)` / `AddRows(...)`; it stacks rows
  under a semibold header inside `DialogBase.ContentPanel`; use `Clear()` to remove them.
- `ConfirmationDialog` — call the static `Show(owner, title, message, confirmText, cancelText,
  kind)` or construct it directly; Esc cancels, Enter confirms and the message wraps.
- `ReasonDialog` — set `RequireReason`; the Confirm button stays muted with a tooltip until text
  is entered; read `Reason` after `Show(...)` returns a result and the reason string.
- `SummaryTile` — set `Label`, `Value` and optional `Secondary`; call `SetStatus(category, value)`
  for a registry-coloured pill; it autosizes with a fixed minimum and draws no charts.
- `DetailSection` — set `Heading` and call `AddRow(label, value)` or `AddRow(label, control)`;
  the key column is about 35%, values wrap and `Clear()` resets the section.
- `StatusPill.SetStatus(category, value)` renders a registry colour while `Text`, `Tone` and
  `SetStage` keep working.
- `StateOverlay.SetAction(text, callback)` / `ClearAction()` supply the Empty/Error button used
  by `ListScreenLayout`.

## 9. Shell contract (Phase 2)

Tier A modules are registered once in `AppModules.Build(...)`. `Program.cs` turns each descriptor
into the existing `Dictionary<string, Func<Control>>` factory entry, so `MainShell.ShowView(string?)`
still creates, docks and disposes views exactly as before. The sidebar is no longer a list of tabs:
`MainShellPresenter.BuildShellItems()` produces `NavItem` values, `ModuleAccess.Evaluate()` is the
single visibility gate, and `NavSidebar.SetItems()` draws only Visible and Muted items. Hidden items
are not rendered. Muted items use `ButtonAvailability` and keep their reason as a tooltip.

`MainShellPresenter.AllHiddenMessage(items)` returns the `StateOverlay` Empty text when every module
is Hidden. Null tier uses "Plan information is unavailable. Please sign in again or contact support.";
SuperAdmin uses "No tenant workspace modules for this role."

E2 extension slots are explicit and ordered:

- `MainShell.AddTopBarItem(Control, int order = 0)`
- `MainShell.AddStatusItem(ShellStatusSide, Control, int order = 0)` with `ShellStatusSide.Left` / `Right`
- `OrderedSlotPanel.AddItem(Control, int order = 0)` and `OrderedSlotPanel.ClearItems()`
- `NavSidebar.SetItems(...)`, `NavSidebar.SelectKey(...)`, `NavSidebar.SelectedKey`,
  `NavSidebar.Subtitle`, `NavSidebar.BuildGroups(...)` and `NavSidebar.SelectedKeyChanged`

Lower order values come first; equal orders keep insertion order. The status-strip left slot stays
empty because no sync/offline service exists. Read-only state remains the existing banner.

There is still no activation/deactivation hook. `IScreenView` carries only `Title`; `ContactsView`
adopts it in Phase 3A and other screens adopt it as they are restyled.

## 9.1 M2 shell layout and rendering

`MainShell` is a four-row, two-column root. The `NavSidebar` spans all four rows in the left
column (full-height navy), while the right column holds the top bar, an optional read-only banner,
the content `StateOverlay` and the status strip. Nav item rows are absolute
`LogicalToDeviceUnits(Theme.NavItemHeight)` = 44 logical px; a final 100% spacer row absorbs
leftover height so the last item never stretches. Role-denied modules are **Hidden** (S6) and are
not rendered at all; tier-null and SuperAdmin are Hidden with their agreed empty-state message.
Plan-feature-disabled modules remain Muted with a reason tooltip.

The top bar puts user name, role pill and sign-out in a right-aligned `OrderedSlotPanel` docked
Fill with top padding `(TopBarHeight - ControlHeight) / 2`, so every item is vertically centred and
inside the bar. The bottom 1 px divider is `Theme.Border`. A version label
(`v<assembly version>`) is always added to the right status slot.

Rounded surfaces never use `Region`. `StyledButton.OnPaint`, `RoundedPanel.OnPaint` and
`StatusPill.OnPaint` each fill and stroke a `Theme.RoundedPath` with
`SmoothingMode = SmoothingMode.AntiAlias`; the button clears its client area to the parent
`BackColor` first so no square corner is painted. `StyledButton` draws its text with
`TextFormatFlags.NoPrefix`, so `"Deals & payments"` shows the ampersand literally instead of
underlining the following letter. The three runtime strings containing `&` all set
`UseMnemonic = false`; custom-painted `StatusPill` and `StatusChip` also draw with `NoPrefix`.
M2-touched files use the `Theme.OnDark` token instead of raw `Color.White` foregrounds.

The M2 harness constructs the real `MainShell` headlessly for TenantAdmin, Agent and SuperAdmin
with the real `AppModules` descriptors and a stub view factory. It runs `AssertFillsCell` geometry
checks and saves role/size snapshots under
`C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-snapshots\M2\`.

## 10. Screen extensions (Phase 3.0)

`AccessRequirement` is the shared requirement shape for navigation modules and screen
contributions. `AppModuleDescriptor` exposes its requirement through `Requirement`; the existing
constructor, `Create`, `WithGlyph` and `WithFeature` signatures are unchanged.
`ModuleAccess.Evaluate` keeps its existing descriptor overload and adds an overload taking
`AccessRequirement`. Both apply the same rules through one implementation.

`ScreenExtensions` is the one registry for contributions inside Tier A screens. Registration uses
`(slotKey, AccessRequirement, order, factory)`; `Resolve(slotKey, ICurrentUser, ITenantFeatures)`
returns only Visible or Muted results, with the Muted reason, sorted by order. `SlotKeys` is the
only list of valid keys. `AppScreenExtensions.RegisterExtensions()` is called from `Program.cs`
and registers nothing in Tier A. `docs/UI_EXTENSION_GUIDE.md` lists every slot, its host and the
plain inputs for each contribution kind.

## 11. Contacts list (Phase 3A)

`ContactsView` now uses `ListScreenLayout`: title, debounced search, filters in `FiltersPanel`,
actions in `ActionsPanel`, and a styled `DataGridView` inside `Card` / `StateOverlay`. It
implements `IScreenView.Title`. The grid keeps the existing nine columns and binds to
`PeopleListItemDto` property names. The client tag is shown as a `StatusPill` through the
`ContactTag` category in the detail header; the grid keeps its existing text cell.

Loads route through `ViewState.Loading`, then `Content` or `Empty`; failures show `Error` with a
working Retry. `ContactsListState.ForPeople(count)` is the headless final-state rule. The summary
label is updated whenever fresh data arrives. `contacts.filters`, `contacts.actions` and
`contacts.columns` are resolved from `ScreenExtensions` after the screen's own contributions;
Muted buttons use `ButtonAvailability` and Muted columns use a disabled header style plus tooltip.
With an empty registry the slots add no controls, columns or gaps.

The agent filter no longer compares `Roles.Agent` in the view. `ContactsPresenter.IsAssignableAgent`
returns the `bool` through `IContactsView.IsAssignableAgent`, with the same behaviour as before.
The filter is muted with a reason for roles that cannot use it.

The detail pane was rebuilt in Phase 3B with `DetailSection`, `SummaryTile`, `Card` and one
right-wrapping `FlowLayoutPanel` for all detail actions. Client money blocks use `DealStatus` pills;
non-clients get no money section or empty gap. `contact-detail.sections` append to the same scrolling
layout, and `contact-detail.actions` append to the one action panel. In a read-only workspace every
mutating detail action is muted with `TenantAccessPolicy.ReadOnlyWorkspaceMessage`.

Phase 3C restyled `PipelineSummaryView` with a header, own filters, a bounded wrapping stage-chip
row and a `Card` + `StateOverlay` + `Theme.StyleGrid` list that keeps the original eight fields,
provider order and Enter/double-click hand-off. Stage chips and row stage pills are `StatusPill`s
coloured by the provider stage name through `StatusStyleRegistry` category `PipelineStage`, with an
unknown name falling back to `Theme.TextMuted`; the selected chip also uses a glyph and bold font.
`pipeline.filters` and `pipeline.card-badges` are hosted; badge pills are rendered for each lead
row using that row's lead id. `Configure stages` and the agent filter are visible but muted with a
reason for roles that cannot use them, and `Configure stages` is also muted in a read-only workspace.

## 11.1 Phase 3D — Parcel map layout

`ParcelMapView` is a `SplitContainer`: the protected `LeafletMapControl` fills the map cell and a
right-hand `Card` inspector fills the other cell. The inspector is collapsed until a parcel is
selected, exactly as before. Layout uses `TableLayoutPanel`/`Dock` only, with `AutoScaleMode = Dpi`;
there are no absolute layout `Location`/`Size` values on the new structure.

The inspector contains a `StatusPill` (`ParcelStatus` registry category), a `DetailSection` for the
same 13 existing facts, a wrapping description/last-changed block with no 300×66 clip, grouped
right-aligned wrapping action rows with captions, a bounded scrollable photo strip, and the linked
leads list. Long values wrap; the outer inspector and the facts block scroll vertically.

Actions stay visible and become muted with presenter-supplied reasons when a role, read-only
workspace or application state denies them. Mode-only map buttons are muted without a reason.
`New parcel` is the single Primary action; only the pre-existing destructive actions use Danger.
No role literal was added to the view.

Inspector width is still stored as one invariant integer in **device pixels** in
`%LOCALAPPDATA%\WayPlot\parcel-map.settings`, read on `OnLoad` and written on `SplitterMoved`.
The value is clamped on read, splitter move, resize and DPI change to a 280-logical-pixel minimum,
a 420-logical-pixel map minimum and 60% of the window. M3 gave the Contacts detail pane its own
file, so the two widths no longer overwrite each other.

A parcel-load failure shows a slim retry banner above the map with **Try again**, which reruns the
existing presenter load. No Loading or Empty overlay was added: the protected map page already shows
its own loading message and an empty list must leave the map usable. WebView2 failure presentation
stays entirely inside `LeafletMapControl`.

## 11.2 Phase M3 — Contacts list and detail

`ListScreenLayout` is a generic bento host: a padded `TableLayoutPanel` with an AutoSize filter
`Card` above a `StateOverlay`-hosted list `Card`. The filter card owns the search box, the muted
`Subtitle` status line, `contacts.filters` and `contacts.actions`; the list card owns
`Theme.StyleGrid(_grid)`. `StateOverlay` keeps all four states and the Retry/Empty action buttons.
`ContactsView` no longer sets a screen title; the top bar is the only visible title.

`ContactsView` is a single `root` row with `screen` in column 0 and a separate detail `Card` in
column 1. The detail card uses `AvatarBadge`, `DetailSection`, `SummaryTile`, `StatusPill` and one
right-aligned wrapping action row. `detailScroll` is the only detail scroll host. Slot keys and
the `person.ContactId ?? person.Id` Guid are unchanged.

`ContactDetailPresentation.ActionVisibility` distinguishes the two S6 cases: `roleAllowed == false`
hides the whole control; a role-allowed but unavailable action stays visible and muted with its
existing state reason. TenantAccessPolicy permission rules are not changed.

Contacts detail width is stored as one invariant integer in device pixels in
`%LOCALAPPDATA%\WayPlot\contacts-detail.settings`. `ContactsDetailPresentation` owns the 380 px
default, the 330/420 logical minima and the clamp; no migration from the old shared file is done.

## 12. Deferred

- Tier B/C screens, contributions and status categories remain unbuilt; no disabled tier placeholder exists.
- `deals.actions` and `deal-detail.sections` slots are hosted in Phase 3X, not yet.
- No sync/offline service was found, so the left status slot stays empty.
