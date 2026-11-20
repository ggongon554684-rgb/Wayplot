# WayPlot UI extension guide (Phase 2)

This guide covers the shell and shared UI APIs that exist now. It uses only types and methods that
are in the repository. Phase 3 screen restyling is not covered here.

## 1. Add a Tier A module

1. Add the view factory to `WayPlot/AppModules.cs` in `AppModules.Build(...)`. The factory is a
   `Func<Control>` and must build the view and its presenter exactly as the old `Program.cs`
   factories did.
2. Register it with `AppModuleDescriptor.Create(key, title, section, order, requiredTier, factory,
   allowedRoles)`. Use `Tier.A`, a stable key, a `NavSection` value and the existing role constants
   from `WayPlot.domain.Common.Roles`.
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

`WayPlot/UI/ModuleAccess.cs` is the only place that decides visibility. `ModuleAccess.Evaluate`
takes an `AppModuleDescriptor`, the signed-in `ICurrentUser` and the workspace `ITenantFeatures`.
It returns a `ModuleAccessResult` with a `ModuleVisibility` and an optional reason.

Order of checks:

1. `Roles.SuperAdmin` is Hidden for every tenant module.
2. `null` tier is Hidden. This is a defensive state: real tenant logins get a non-null tier.
3. A tier below `RequiredTier` is Hidden.
4. A role not in `AllowedRoles` is Muted with `ModuleAccess.RoleDeniedReason`.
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

`WayPlot/UI/NavSidebar.cs` owns the left navigation.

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

`WayPlot/UI/OrderedSlotPanel.cs` provides the ordered containers used by the shell. Lower `order`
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
