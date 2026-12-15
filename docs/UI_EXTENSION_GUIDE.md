# WayPlot UI extension guide (Phases 2–3B)

This guide covers the shell, shared UI APIs and screen-extension slots that exist now. It uses only
types and methods that are in the repository. Screens other than Contacts are not restyled here.

## 1. Add a Tier A module

1. Add the view factory to `WayPlot/Shell/AppModules.cs` in `AppModules.Build(...)`. The factory is a
   `Func<Control>` and must build the view and its presenter exactly as the old `Program.cs`
   factories did.
2. Register it with `AppModuleDescriptor.Create(key, title, section, order, requiredTier, factory,
   allowedRoles)`. Use `Tier.A`, a stable key, a `NavSection` value and the existing role constants
   from `WayPlot.domain.Common.Security.Roles`.
3. Add `.WithGlyph(...)` only if the sidebar has a real glyph to show.
4. Add `.WithFeature(...)` when the module depends on a plan flag. The predicate receives the real
   `ITenantFeatures`; use `features.DataCollection`, `features.MainTransaction`,
   `features.DealsPayments`, `features.BusinessIntelligence`, `features.Actions` or
   `features.Branching`. None of the current Tier A modules use `Actions` or `Branching` for shell
   visibility.
5. Do not edit `MainShellPresenter` or `MainShell` to add a module. `Program.cs` builds the view
   dictionary from the descriptors with `modules.ToDictionary(module => module.Key, module =>
   module.Factory)`.

Example shape:

```csharp
AppModuleDescriptor.Create(
        "example", "Example", NavSection.Main, 60, Tier.A,
        () => new AdminReviewView(),
        Roles.TenantAdmin, Roles.BranchManager)
    .WithFeature(features => features.DataCollection)
```

`intelligence` is deliberately not registered. Tier B/C descriptors, screens and disabled
placeholders are out of scope until a later run asks for them.

## 2. The single gate

`WayPlot/UI/Access/ModuleAccess.cs` is the only place that decides visibility. `ModuleAccess.Evaluate`
takes an `AppModuleDescriptor`, the signed-in `ICurrentUser` and the workspace `ITenantFeatures`.
It returns a `ModuleAccessResult` with a `ModuleVisibility` and an optional reason.

Order of checks:

1. `Roles.SuperAdmin` is Hidden for every tenant module.
2. `null` tier is Hidden. This is a defensive state: real tenant logins get a non-null tier.
3. A tier below `RequiredTier` is Hidden.
4. A role not in `AllowedRoles` is Hidden with `ModuleAccess.RoleDeniedReason` (S6).
5. A false feature predicate is Muted with `ModuleAccess.FeatureDisabledReason`.
6. Otherwise the module is Visible.

Muted and Hidden are different. Muted modules appear in the sidebar, are disabled, and show their
reason through the existing `ButtonAvailability` tooltip mechanism. Hidden modules are not rendered
at all. The read-only subscription state is still shown by the banner in `MainShell`; it is not a
module gate.

`MainShellPresenter.BuildShellItems()` maps descriptors to `NavItem` values and orders them by
`NavSection` and `Order`. `MainShellPresenter.AllHiddenMessage(items)` supplies the
`StateOverlay` Empty message when every module is Hidden.

## 3. Navigation API

`WayPlot/UI/Controls/NavSidebar.cs` owns the left navigation.

- `NavSidebar.SetItems(IEnumerable<NavItem>, string? selectedKey = null)` rebuilds the groups.
- `NavSidebar.SelectKey(string? key)` selects a Visible item; Muted and Hidden keys are ignored.
- `NavSidebar.SelectedKey` and `NavSidebar.SelectedKeyChanged` expose the current selection.
- `NavSidebar.Subtitle` shows the workspace name under the wordmark.
- `NavSidebar.BuildGroups(IEnumerable<NavItem>)` filters Hidden items and returns non-empty
  `NavGroup` values in `NavSection` order.
- `NavItem` values come from the presenter; do not build them in a view.
- Up/Down move focus and Enter selects. Muted items cannot be clicked or focused.

`MainShell.ShowParcelOnMap(Guid)` and `MainShell.ShowContact(Guid)` set the pending hand-off value
and call `NavSidebar.SelectKey("parcel-map")` or `SelectKey("contacts")`. `MainShell.ShowView(...)`
passes the values to `ParcelMapView`, `ContactsView` and `PipelineSummaryView` before the view is
added to the content panel. Keep those hand-offs when changing shell layout.

## 4. Extension slots

`WayPlot/UI/Layout/OrderedSlotPanel.cs` provides the ordered containers used by the shell. Lower `order`
values come first; equal values keep insertion order.

- `OrderedSlotPanel.AddItem(Control item, int order = 0)`
- `OrderedSlotPanel.ClearItems()`
- `ShellStatusSide.Left` / `ShellStatusSide.Right`

`MainShell` exposes:

- `AddTopBarItem(Control item, int order = 0)` for the top-bar right slot.
- `AddStatusItem(ShellStatusSide side, Control item, int order = 0)` for a status slot.

Call these after constructing `MainShell`. Existing view code should pass plain controls and strings;
the slot does not know about features, roles or domain entities. The left status slot is currently
empty because no sync/offline status service exists.

## 5. Styling rules for new shell controls

- Use `Theme` colours, fonts, spacing and `LogicalToDeviceUnits` for fixed sizes.
- Use `StyledButton` or `ButtonStyle.Apply` for buttons. Use `ButtonAvailability` and
  `ButtonStyle.ApplyAvailability` for muted controls and reasons; do not add a second muted style.
- Use `StateOverlay.SetEmpty`, `SetContent`, `SetLoading` or `SetError` for data screens.
- A control that cannot be clicked must be visible but muted with a reason, unless the gate says
  Hidden. Colour is never the only signal.
- Do not compare `LeadStage` values or call `ToString()` on a `LeadStage` for display.

## 6. Tests

Shell tests live in `WayPlot.Tests` and do not register fakes in the real application:

- `ShellVisibilityCharacterizationTests.cs` checks the before/after parity table, plan flags and
  the agreed empty messages.
- `ModuleAccessTests.cs` checks every gate outcome directly.
- `ShellExtensionSlotTests.cs` checks `NavSidebar`, `OrderedSlotPanel` and the `MainShell` slot APIs.
- `ShellTestDoubles.cs` contains test-only `FakeCurrentUser`, `FakeTenantFeatures` and
  `FakeServiceProvider`. They are never added to `Program.cs` or any DI container.

Build and test with:

```text
dotnet build WayPlot\WayPlot.slnx
dotnet test WayPlot.Tests\WayPlot.Tests.csproj
```

## 7. Adding a Tier B feature inside an existing Tier A screen

Tier B adds features by registering contributions; it does not edit Tier A screen layout code.
`WayPlot/Shell/AppScreenExtensions.cs` is the one start-up hook and `Program.cs` calls it once. It is
empty today, so every slot resolves to an empty list in the real app. Tests call
`ScreenExtensions.Reset()`; no fake registration is ever added to the real container.

`AccessRequirement` is the shared tier / role / feature shape. `AppModuleDescriptor.Requirement`
exposes it for modules, and every registered contribution carries one too. `ModuleAccess.Evaluate`
is still the single gate: SuperAdmin is Hidden, a null tier is Hidden, a tier below the requirement
is Hidden, a role outside `AllowedRoles` is Hidden with `ModuleAccess.RoleDeniedReason` (S6), a false
feature predicate is Muted with `ModuleAccess.FeatureDisabledReason`, and everything else is
Visible. Hidden contributions are never returned by `Resolve`; Muted contributions are returned
with their reason so the host can render a disabled control with a tooltip.

`ScreenExtensions.Register(slotKey, AccessRequirement, order, factory)` adds one contribution.
`ScreenExtensions.Resolve(slotKey, ICurrentUser, ITenantFeatures)` returns Visible and Muted
contributions sorted by `order`; equal orders keep registration order. Slot keys are only the
constants in `SlotKeys`.

| Slot key | Hosting screen | Hosted so far |
|---|---|---|
| `contacts.filters` | `ContactsView` | Phase 3A |
| `contacts.actions` | `ContactsView` | Phase 3A |
| `contacts.columns` | `ContactsView` | Phase 3A |
| `contact-detail.sections` | `ContactsView` detail pane | Phase 3B |
| `contact-detail.actions` | `ContactsView` detail pane | Phase 3B |
| `pipeline.filters` | `PipelineSummaryView` | Phase 3C |
| `pipeline.card-badges` | `PipelineSummaryView` | Phase 3C |
| `pipeline.tiles` | `PipelineSummaryView` summary tiles | T1 |
| `parcel-map.toolbar` | `ParcelMapView` map toolbar | T1 |
| `parcel-detail.sections` | `ParcelMapView` inspector | T1 |
| `deals.actions` | `DealsView` action row | Phase M6 |
| `deal-detail.sections` | `DealsView` detail card | Phase M6 |
| `deals.filters` | `DealsView` filter row | Phase M6 (registered in T1) |
| `commissions.filters` | `CommissionsView` filter row | hosted in M7 (registered in T1) |
| `commissions.tiles` | `CommissionsView` summary tiles | hosted in M7 (registered in T1) |

FIX1: Commissions is the overview only. Approve payout and Mark Paid were removed from that screen
and exist only in `AdminReviewView`, alongside Confirm Closed, Return request, Confirm payment and
Return payment. No Review slot keys were added; the six actions stay in the review actions card and
are driven by the selected item's type and status.

Tier B and Tier C plug in here: a later run registers only plain contributions in
`AppScreenExtensions.RegisterExtensions()` for any of the hosted keys above. It must not edit Tier A
screen layout code, register a DTO, or add a disabled placeholder. An unhosted key is available for
registration but cannot be rendered until its phase hosts it; T1 reports those keys as untestable
for rendering.

Contribution inputs are deliberately plain:

- Filter: text, click delegate and `ButtonKind`; rendered as a styled button in `FiltersPanel`.
- Action: text, click delegate and `ButtonKind`; rendered as a styled button in `ActionsPanel`.
- Record action: text, `Action<Guid>` and `ButtonKind`; the `Guid` is the host's selected record id.
- Column: header, logical width and a lookup taking a `Guid` record id and returning display text.
  `Guid` is the id type on `PeopleListItemDto` and other WayPlot contracts.
- Badge: a `(category, value)` pair of strings for `StatusPill.SetStatus`; no domain value is passed.
- Tile: label and a delegate returning the display string; no view model or DTO is passed.
- Section: a function taking the selected record `Guid` and returning a `Control`.

`Guid` passed by each slot:

| Slot key | Guid passed |
|---|---|
| `contacts.columns` | list row id (`PeopleListItemDto.Id`) |
| `contact-detail.sections`, `contact-detail.actions` | selected contact id (`ContactId ?? person.Id`) |
| `pipeline.card-badges` | no Guid; the badge receives only category/value strings |
| `pipeline.tiles` | no Guid; the value delegate takes no arguments |
| `parcel-map.toolbar` | selected parcel id, or `Guid.Empty` when no parcel is selected |
| `parcel-detail.sections` | selected parcel id; the slot renders only while a parcel is selected |
| `deals.actions` | selected deal id, or `Guid.Empty` when no deal is selected |
| `deal-detail.sections` | selected deal id, or `Guid.Empty` when no deal is selected |
| `deals.filters` | no Guid; a `FilterContribution` button in the filter row |
| `commissions.filters`, `commissions.tiles` | no Guid; the commissions list has no single record id, so both slots pass the `Guid.Empty` sentinel, stamped on each contributed control's `Tag` |

The Contacts detail pane hosts `contact-detail.sections` after its own Contact details, Money
summary, Lead history and Parcels sections. Each section factory receives the selected record id
(`ContactId` when present, otherwise the person id) and returns a `Control`; the pane places that
control in the same scrolling `TableLayoutPanel`. `contact-detail.actions` buttons are appended to
the equal two-column detail action `TableLayoutPanel` after all native actions. Muted
contributions render as disabled controls with the gate reason as a tooltip. An empty slot adds no
control, header or gap.

M6 hosts the three deal slots in the rebuilt `DealsView`. `deals.filters` appends styled buttons
to `ListScreenLayout.FiltersPanel`; `deals.actions` appends `RecordActionContribution` buttons to
`ListScreenLayout.ActionsPanel` and passes the selected `DealListItem.Id` (or `Guid.Empty`); and
`deal-detail.sections` calls `SectionContribution.Build(dealId)` and places the returned control in
the detail card's `detailHost` panel, tagged `deal-detail-section-extension`. The sections are
rebuilt whenever the selected deal changes. Muted contributions stay visible, are disabled and
carry the `ModuleAccess` reason as a tooltip; role-denied contributions are not added at all. An
empty slot adds no button, section, header or gap.

The exact id rule for the contact detail slots is: `OpenDetailAsync` sets
`_selectedContactId = person.ContactId ?? person.Id` (`WayPlot/Views/Shared/DataCollection/ContactsView.cs:596`), and both
`contact-detail.sections` (`:1241`) and `contact-detail.actions` (`:1322`) receive that value. A
contact list row has `ContactId == Id`, and an unmerged landowner row has `ContactId == null` with
`Id` equal to the owner id, so the list row and its detail currently resolve to the same `Guid`.
Risk to watch: if a future row supplies a different `ContactId` from its `Id`, list-row lookup and
detail-slot lookup would diverge. In that case `ShowContactSelection` still compares the pending id
with `PeopleListItemDto.Id` (`:128`), so the incoming id must remain the row `Id` for the hand-off.

M3 keeps these slots inside the new right-hand detail card. Native role-denied actions are removed
from the action row entirely by `ContactDetailPresentation.ActionVisibility`; state-denied actions
stay visible and muted with their reason. Contribution buttons keep the existing `ModuleAccess`
Hidden/Muted behaviour.

S6 permission-source rule (N1/N2): a role-gated control in a view must take its visibility from an
existing presenter permission member, such as `CanImport`, `CanCapture`, `CanEditContacts`,
`IsAdmin`, `IsAgent` or `CanShowDealDocuments`. Never add a hand-written role comparison in the
view. In particular, `ContactsView` Import CSV follows `ContactsPresenter.CanImport`, which allows
Agent and TenantAdmin, not `IsAdmin`; an Agent sees Import CSV. A read-only workspace keeps it
visible and muted with `TenantAccessPolicy.ReadOnlyWorkspaceMessage`. If a master-prompt sentence
conflicts with a presenter permission member, the presenter member wins and the conflict is
reported. The full M3 member-by-member audit is in `docs/UI_INVENTORY.md`.

The pipeline summary hosts `pipeline.filters` in its slim filter card after the built-in search,
parcel, agent and closed-lead filters. Since M4, `pipeline.card-badges` renders every contributed
`(category, value)` pair as a small `StatusPill` on the lead row inside its provider-ordered stage
card, beside that lead's own closed-request and deal pills. Every badge pill is tagged with the
lead row's `LeadCardDto.LeadId`; the contact hand-off still uses `LeadCardDto.ContactId` to open
Contacts. Badge contributions do not receive the DTO. Muted contributions stay visible,
disabled/recoloured and carry the gate reason in the pill's accessible name; muted filter buttons
keep the disabled-button reason tooltip. An empty slot adds no control, header or gap.

No contribution accepts a DTO, view model, repository or database context. A column lookup and a
section builder receive only the existing record id, so no existing contract has to change.

Worked example in prose only: a future lead-temperature feature would register one badge
contribution into `pipeline.card-badges` with a Tier B requirement and the appropriate plan flag.
The badge would carry a stable category string and a value string chosen from the feature's own
plain data, and the hosting pipeline screen would pass that pair to `StatusPill.SetStatus`. The same
feature would register one column contribution into `contacts.columns` with a Tier B requirement, a
short header and width, and a lookup that takes a contact record id and returns the display text.
Both registrations would go in `AppScreenExtensions.RegisterExtensions()`. With the registry empty,
neither a pill nor a column appears and the existing screens keep their current spacing.
