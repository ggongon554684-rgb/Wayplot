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

## 2. Tokens (`WayPlot/UI/Theme.cs`)

| Token | Value | Use |
|---|---|---|
| `Primary` | `#1F6F5B` | Main actions, active navigation |
| `PrimaryDark` | `#174F41` | Primary hover/pressed |
| `PrimaryTint` | `#E3F1EC` | Hover for secondary actions, selection |
| `Background` | `#F5F6F4` | Page background |
| `Surface` | `#FFFFFF` | Cards and content panels |
| `Border` | `#DCE0DC` | Card and input borders, grid lines |
| `TextPrimary` | `#1D2521` | Body text |
| `TextMuted` | `#6B7670` | Secondary text, unknown stage |
| `DisabledBack` | `#ECEFEC` | Muted control fill |
| `DisabledText` | `#A3ABA6` | Muted control text |
| `Success` | `#2E7D32` | Closed / confirmed |
| `Warning` | `#B26A00` | Negotiation / needs attention |
| `Danger` | `#B3261E` | Lost / error |
| `Info` | `#1B5FA6` | Contacted / information |
| `Viewing` | `#7B4FA3` | Viewing stage only |

Stage colours are mapped **by runtime name** in `Theme.StageColor(string?)`:
New → `TextMuted`, Contacted → `Info`, Viewing → `Viewing`, Negotiation → `Warning`,
Closed → `Success`, Lost → `Danger`; anything else → `TextMuted`. Stage names and order still
come from `IPipelineStageProvider`; never loop over `LeadStage` or hard-code names in a view.

Typography: Segoe UI Body 9.5pt, Small 8.5pt, Heading 14pt semibold, Title 18pt semibold,
Nav 10pt semibold. `SemiBold()` uses the "Segoe UI Semibold" family when installed and falls
back to Segoe UI bold.

Spacing: 4 / 8 / 12 / 16 / 24 (`SpaceXs` … `SpaceXl`). Sizes: control 32, grid row 36,
nav item 44, sidebar 220, top bar 56, status strip 28, minimum window 1100 × 700.

Legacy names (`Page`, `Navy`, `Text`, `Muted`, `SurfaceHover`, `Disabled`, `ButtonHeight`,
`CardRadius`, `TileRadius`) remain as aliases so existing screens compile. New code uses the
semantic names.

## 3. Shared controls

- `StyledButton` — the only button styling implementation. `Primary` selects the palette;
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

## 7. StatusStyleRegistry (`WayPlot/UI/StatusStyleRegistry.cs`)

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

There is still no activation/deactivation hook. `IScreenView` carries only `Title`; existing screens
adopt it in Phase 3.

## 10. Deferred

- Tier B/C screens and status categories remain unbuilt; no disabled tier placeholder exists.
- Existing screens adopt `IScreenView` and receive the shared layout controls in Phase 3.
- No sync/offline service was found, so the left status slot stays empty.
