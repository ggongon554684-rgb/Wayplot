# WayPlot UI Overhaul — Phase 0 Inventory

Scope: read-only inventory. No application code was changed. The only file created is this document.
Branch: `copilot/ui-overhaul`.

---

## 1. Project list and solution state

Correction (Phase 1): the repository has no `*.sln`, but it does have `WayPlot/WayPlot.slnx`. `dotnet sln WayPlot\WayPlot.slnx list` succeeds and lists:

- `..\WayPlot.api\WayPlot.api.csproj`
- `..\WayPlot.domain\WayPlot.domain.csproj`
- `..\WayPlot.infrastructure\WayPlot.infrastructure.csproj`
- `..\WayPlot.Tests\WayPlot.Tests.csproj`
- `WayPlot.csproj`

The earlier Phase 0 statement that no solution file exists was wrong; the correct build command is `dotnet build WayPlot\WayPlot.slnx`.

Projects found from `*.csproj` (confirmed by opening each file):

| Project file | Target framework | Notes |
|---|---|---|
| `WayPlot/WayPlot.csproj` | `net10.0-windows` | WinForms app. References domain + infrastructure. `Microsoft.Extensions.Hosting 10.0.*`, `Microsoft.Web.WebView2 1.0.4314.35`. |
| `WayPlot.domain/WayPlot.domain.csproj` | `net10.0` | Domain services/contracts/entities. |
| `WayPlot.infrastructure/WayPlot.infrastructure.csproj` | `net10.0` | EF Core/SQL Server, tenancy, seeding. `10.0.*` packages. |
| `WayPlot.api/WayPlot.api.csproj` | `net10.0` | ASP.NET Web API. `Microsoft.AspNetCore.OpenApi 10.0.15`; EF Design/Tools `10.0.*`. |
| `WayPlot.Tests/WayPlot.Tests.csproj` | `net10.0-windows` | xUnit tests; references domain and WinForms app since Phase 1b. |

All expected project names are present in `WayPlot/WayPlot.slnx`. Phase 0 initially built per project; Phase 1 uses `dotnet build WayPlot\WayPlot.slnx` as the single solution build.

---

## 2. WinForms project folder tree and all `.cs` files

Confirmed folders: `WayPlot/Presenters`, `WayPlot/UI`, `WayPlot/Views`, plus generated `assets`, `bin`, `obj`. No `UI/Theme` subfolder; existing shared controls live directly in `WayPlot/UI`.

### Root

- `WayPlot/AuthClient.cs`
- `WayPlot/LoginForm.cs`
- `WayPlot/LoginForm.Designer.cs`
- `WayPlot/PhotoProcessor.cs`
- `WayPlot/Program.cs`

### `WayPlot/Presenters`

- `WayPlot/Presenters/AdminReviewPresenter.cs`
- `WayPlot/Presenters/CommissionsPresenter.cs`
- `WayPlot/Presenters/ContactsPresenter.cs`
- `WayPlot/Presenters/DealsPresenter.cs`
- `WayPlot/Presenters/MainShellPresenter.cs`
- `WayPlot/Presenters/ParcelGeoJsonBuilder.cs`
- `WayPlot/Presenters/ParcelMapPresenter.cs`
- `WayPlot/Presenters/PipelinePresenter.cs`
- `WayPlot/Presenters/PipelineSummaryPresenter.cs`
- `WayPlot/Presenters/TeamAdminPresenter.cs`

### `WayPlot/UI`

- `WayPlot/UI/AppLog.cs`
- `WayPlot/UI/AsyncUiEvent.cs`
- `WayPlot/UI/DealCardControl.cs`
- `WayPlot/UI/DealCardControl.Designer.cs`
- `WayPlot/UI/DocumentTempFiles.cs`
- `WayPlot/UI/FormHelpers.cs` (contains `ButtonAvailability`, `ButtonStyle`, `EnumText`)
- `WayPlot/UI/IParcelMapControl.cs`
- `WayPlot/UI/LeadCardControl.cs`
- `WayPlot/UI/LeadCardControl.Designer.cs`
- `WayPlot/UI/LeafletMapControl.cs`
- `WayPlot/UI/LeafletMapControl.Designer.cs`
- `WayPlot/UI/MapTileOptions.cs`
- `WayPlot/UI/MoneyBarControl.cs`
- `WayPlot/UI/MoneyBarControl.Designer.cs`
- `WayPlot/UI/ParcelColors.cs`
- `WayPlot/UI/ParcelPickerControl.cs`
- `WayPlot/UI/ParcelPickerControl.Designer.cs`
- `WayPlot/UI/PillTabBar.cs`
- `WayPlot/UI/PipelineColumnControl.cs`
- `WayPlot/UI/PipelineColumnControl.Designer.cs`
- `WayPlot/UI/RoundedPanel.cs`
- `WayPlot/UI/StatTile.cs`
- `WayPlot/UI/StatusChip.cs`
- `WayPlot/UI/Theme.cs`

### `WayPlot/Views`

- `WayPlot/Views/AddLeadDialog.cs` / `.Designer.cs`
- `WayPlot/Views/AdminReviewView.cs` / `.Designer.cs`
- `WayPlot/Views/AttachLeadDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ChangePriceDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ComingNextView.cs` / `.Designer.cs`
- `WayPlot/Views/CommissionRulesDialog.cs` / `.Designer.cs`
- `WayPlot/Views/CommissionsView.cs` / `.Designer.cs`
- `WayPlot/Views/CompanyProfileDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ConfirmClosedDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ContactDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ContactImportDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ContactsView.cs` / `.Designer.cs`
- `WayPlot/Views/CreateDealDialog.cs` / `.Designer.cs`
- `WayPlot/Views/DealsView.cs` / `.Designer.cs`
- `WayPlot/Views/DocumentsDialog.cs` / `.Designer.cs`
- `WayPlot/Views/LandownerPayoutsDialog.cs` / `.Designer.cs`
- `WayPlot/Views/LeadFileDialog.cs` / `.Designer.cs`
- `WayPlot/Views/LogInteractionDialog.cs` / `.Designer.cs`
- `WayPlot/Views/MainShell.cs` / `.Designer.cs`
- `WayPlot/Views/MoveStageDialog.cs` / `.Designer.cs`
- `WayPlot/Views/OwnerDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ParcelDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ParcelMapView.cs` / `.Designer.cs`
- `WayPlot/Views/PhotoViewerDialog.cs` / `.Designer.cs`
- `WayPlot/Views/PipelineStagesDialog.cs` / `.Designer.cs`
- `WayPlot/Views/PipelineSummaryView.cs` / `.Designer.cs`
- `WayPlot/Views/PipelineView.cs` / `.Designer.cs`
- `WayPlot/Views/ReassignDialog.cs` / `.Designer.cs`
- `WayPlot/Views/RecordLandownerPayoutDialog.cs` / `.Designer.cs`
- `WayPlot/Views/RecordPaymentDialog.cs` / `.Designer.cs`
- `WayPlot/Views/ReturnPaymentDialog.cs` / `.Designer.cs`
- `WayPlot/Views/SwitchLotDialog.cs` / `.Designer.cs`
- `WayPlot/Views/TeamAdminView.cs` / `.Designer.cs`
- `WayPlot/Views/TerminateDealDialog.cs` / `.Designer.cs`

Existing shared UI pieces: `Theme.cs`, `StatusChip.cs`, `RoundedPanel.cs`, `StatTile.cs`, `PillTabBar.cs`, `ButtonStyle` in `FormHelpers.cs`. There is **no** `StateOverlay`, `DialogBase`, `StyledButton`, or `Card` control yet (search returned no matches).

---

## 3. Program.cs, main shell, DPI, navigation, screen swapping

### Startup and DPI

- `WayPlot/Program.cs:21` calls `ApplicationConfiguration.Initialize()`.
- `WayPlot/WayPlot.csproj:24-30` contains no `ApplicationHighDpiMode`, `ApplicationDefaultFont`, or related WinForms configuration property.
- No `*.manifest` file exists in the repo.
- Generated `WayPlot/bin/Debug/net10.0-windows/WayPlot.runtimeconfig.json` has no `System.Windows.Forms.ApplicationHighDpiMode` config property.
- Therefore high-DPI mode is **not explicitly configured** in source; it is whatever the .NET 10 WinForms default provides. This must be set explicitly in Phase 1/2 (target: `PerMonitorV2`).
- `MainShell.Designer.cs:147-148`: `AutoScaleDimensions = 120F,120F`, `AutoScaleMode = Dpi`.
- `MainShell.Designer.cs:153`: `MinimumSize = 1100 x 640` (target in prompt is 1100 x 700).
- `MainShell.cs:17`: window starts maximized; `MainShell.Designer.cs:156`: `StartPosition = CenterScreen`.
- All designers use `AutoScaleMode.Dpi` except `WayPlot/Views/ComingNextView.Designer.cs:78`, which uses `AutoScaleMode.Font`.

### Current shell layout

`WayPlot/Views/MainShell.Designer.cs`:

- Root `TableLayoutPanel layoutRoot` with 4 rows: header 64px, read-only banner 0/32px, pill bar 56px, content 100% (lines 37-50).
- Header contains app name, workspace/user line, read-only label and Sign out button.
- `tabBar` is `WayPlot.UI.PillTabBar` docked into row 2.
- `pnlContent` is a `Panel` docked into row 3.
- Several absolute `Location`/`Size` values remain in the designer (lines 44, 59, 67, 70, 80, 84, 91, 94, 102, 105, 115, 117, 127, 130, 138, 142, 150).
- No left sidebar, no top-bar title per screen, no status strip, no role pill.

`WayPlot/Views/MainShell.cs`:

- `MainShellPresenter` supplies tabs; `BuildTabs()` result is converted to `PillTabBar.Tab` and selected (lines 19-31).
- `ShowView(string? key)` removes/disposes the current content control, creates the new view from a factory dictionary, sets `Dock = Fill`, passes pending hand-off values, then adds it to `pnlContent` (lines 88-119).
- Sign-out exists (lines 50-86) and is wired in `ApplyTheme` (line 47).

`WayPlot/UI/PillTabBar.cs`:

- Owner-drawn control, rounded pills, selected pill navy, disabled pill muted grey with tooltip hint.
- `SetTabs` replaces tabs; `SelectKey` raises `SelectedKeyChanged`; `OnMouseClick` changes selection only for enabled tabs.
- Disabled tabs are muted rather than hidden. However `MainShellPresenter.BuildTabs()` adds a disabled `intelligence` / "Intelligence" tab at line 37 (Tier B "Available in Tier B"), which conflicts with the product rule to leave Tier B out entirely.

`WayPlot/Presenters/MainShellPresenter.cs`:

- `AppName` = "WayPlot" (line 12).
- `Workspace` = tenant name or "Platform" (line 13).
- `UserLine` = `DisplayName (Role) · Tier X` (line 14).
- `ReadOnly` = login read-only state (line 15).
- Tabs (lines 17-38): parcel-map, contacts, pipeline-summary, deals (non-Agent), commissions, team/review (Tenant Admin), then disabled Intelligence.
- Role gating for tabs is in the presenter; tab enabled state comes from `ITenantFeatures`.

`WayPlot/Program.cs:54-151` builds the view factory dictionary:

- `parcel-map` → `ParcelMapView` + `ParcelMapPresenter`, `DocumentsDialog` factory.
- `contacts` → `ContactsView` + `ContactsPresenter`, `DocumentsDialog` factory.
- `pipeline-summary` → `PipelineSummaryView` + `PipelineSummaryPresenter`.
- `deals` → `DealsView` + `DealsPresenter`, `DocumentsDialog` factory.
- `commissions` → `CommissionsView` + `CommissionsPresenter`.
- `team` → `TeamAdminView` + `TeamAdminPresenter`.
- `review` → `AdminReviewView` + `AdminReviewPresenter`.

No `pipeline` key is registered; `PipelineView` is legacy/unreferenced by the shell.

---

## 4. Screen inventory

| Screen | View file(s) | Presenter | View interface | Notes |
|---|---|---|---|---|
| Parcel map | `WayPlot/Views/ParcelMapView.cs`, `.Designer.cs`; map host `WayPlot/UI/LeafletMapControl.cs`, `.Designer.cs`; interface `WayPlot/UI/IParcelMapControl.cs` | `WayPlot/Presenters/ParcelMapPresenter.cs` | `IParcelMapView` in `WayPlot/Presenters/ParcelMapPresenter.cs:10` | WebView2 confirmed at `LeafletMapControl.cs:3,148,181`; assets mapped from `assets` folder. Map panel layout only in Phase 3D. |
| Contacts list | `WayPlot/Views/ContactsView.cs`, `.Designer.cs` | `WayPlot/Presenters/ContactsPresenter.cs` | `IContactsView` in `WayPlot/Presenters/ContactsPresenter.cs:10-15` | Active screen. |
| Contact detail | Same `ContactsView` right-hand detail panel; `ContactsView.cs:416+`, `AddLeadCard` at `:767+` | Same `ContactsPresenter` | Same `IContactsView` | No separate detail form/presenter/interface. |
| Pipeline board (active) | `WayPlot/Views/PipelineSummaryView.cs`, `.Designer.cs` | `WayPlot/Presenters/PipelineSummaryPresenter.cs` | `IPipelineSummaryView` in `WayPlot/Presenters/PipelineSummaryPresenter.cs:9-14` | Registered as `pipeline-summary` and shown as "Pipeline summary". |
| Pipeline board (legacy) | `WayPlot/Views/PipelineView.cs`, `.Designer.cs`; `WayPlot/UI/PipelineColumnControl.cs`, `.Designer.cs`; `WayPlot/UI/LeadCardControl.cs`, `.Designer.cs` | `WayPlot/Presenters/PipelinePresenter.cs` | `IPipelineView` in `WayPlot/Presenters/PipelinePresenter.cs:10-15` | Not registered in `Program.cs`; do not restyle unless instructed. |
| Capture lead | `WayPlot/Views/AddLeadDialog.cs`, `.Designer.cs` | NOT FOUND | NOT FOUND | Handler-driven dialog: `SaveHandler`-style data returned via properties; no presenter interface. |
| CSV import | `WayPlot/Views/ContactImportDialog.cs`, `.Designer.cs` | Handlers supplied by `ContactsPresenter` (`ReadImportColumns`, `PreviewImportAsync`, `ImportCsvAsync`); domain service `ContactImportService` | NOT FOUND for the dialog itself | Opened from `ContactsView.ImportCsvAsync` (`ContactsView.cs:308-323`). |
| Deals & payments | `WayPlot/Views/DealsView.cs`, `.Designer.cs`; payment dialogs `RecordPaymentDialog`, `ReturnPaymentDialog`; deal dialogs `CreateDealDialog`, `ChangePriceDialog`, `TerminateDealDialog`, `DocumentsDialog` | `WayPlot/Presenters/DealsPresenter.cs` | `IDealsView` in `WayPlot/Presenters/DealsPresenter.cs:9` | Payments are part of `DealsView`; no separate payments list form. |
| Commissions | `WayPlot/Views/CommissionsView.cs`, `.Designer.cs`; `CommissionRulesDialog` | `WayPlot/Presenters/CommissionsPresenter.cs` | `ICommissionsView` in `WayPlot/Presenters/CommissionsPresenter.cs:10` | Admin rules dialog exists. |
| Login | `WayPlot/LoginForm.cs`, `.Designer.cs`; `WayPlot/AuthClient.cs` | NOT FOUND | NOT FOUND | Direct dependencies in constructor; no presenter/view interface. |
| Review (admin) | `WayPlot/Views/AdminReviewView.cs`, `.Designer.cs` | `WayPlot/Presenters/AdminReviewPresenter.cs` | NOT FOUND | Tenant Admin only; shell tab `review`. |
| Team admin | `WayPlot/Views/TeamAdminView.cs`, `.Designer.cs` | `WayPlot/Presenters/TeamAdminPresenter.cs` | NOT FOUND | Tenant Admin only; shell tab `team`. |

Phase 2 removed the Tier B/C placeholders: the disabled `intelligence` tab and the `WayPlot/Views/ComingNextView.cs` fallback. `PillTabBar.cs` was also removed after the sidebar rebuilt the shell; no references remained.

---

## 5. Dialog / modal forms inventory

`ShowDialog` search found 47 call sites. The Form-derived classes are listed below. Counts were gathered from each `.Designer.cs`: `Loc` = `Location =` assignments, `Size` = `Size = new Size(...)`, `Dock` / `Anchor`, `TLP` / `FLP` = layout panels.

| Form | File | Layout evidence |
|---|---|---|
| LoginForm | `WayPlot/LoginForm.Designer.cs` | Loc=5, Size=5, Dock=0, Anchor=0, TLP=0, FLP=0. Absolute layout. |
| MainShell | `WayPlot/Views/MainShell.Designer.cs` | Loc=8, Size=8, Dock=7, Anchor=0, TLP=1, FLP=1. Mostly docked root with fixed header/pill sizes. |
| AddLeadDialog | `WayPlot/Views/AddLeadDialog.Designer.cs` | Dock=3, TLP=1, FLP=1. No absolute Location/Size. |
| AttachLeadDialog | `WayPlot/Views/AttachLeadDialog.Designer.cs` | Loc=11, Size=11, Dock=7, TLP=3, FLP=1. Mixed absolute + panels. |
| ChangePriceDialog | `WayPlot/Views/ChangePriceDialog.Designer.cs` | Dock=4, Anchor=2, TLP=1, FLP=1. |
| CommissionRulesDialog | `WayPlot/Views/CommissionRulesDialog.Designer.cs` | Dock=14, TLP=2, FLP=1, many AutoSize sites. |
| CompanyProfileDialog | `WayPlot/Views/CompanyProfileDialog.Designer.cs` | Dock=4, TLP=1, FLP=1. |
| ConfirmClosedDialog | `WayPlot/Views/ConfirmClosedDialog.Designer.cs` | Dock=3, TLP=1, FLP=1. |
| ContactDialog | `WayPlot/Views/ContactDialog.Designer.cs` | Size=1, Dock=13, Anchor=10, TLP=2, FLP=1. Mostly panels with one fixed Size. |
| ContactImportDialog | `WayPlot/Views/ContactImportDialog.Designer.cs` | Loc=29, Size=29, Dock=14, Anchor=7, TLP=3, FLP=1. Heaviest absolute layout. |
| CreateDealDialog | `WayPlot/Views/CreateDealDialog.Designer.cs` | Dock=10, TLP=1, FLP=1. |
| DocumentsDialog | `WayPlot/Views/DocumentsDialog.Designer.cs` | Size=1, Dock=4, TLP=1, FLP=2. |
| LandownerPayoutsDialog | `WayPlot/Views/LandownerPayoutsDialog.Designer.cs` | Dock=3, TLP=1, FLP=1. |
| LeadFileDialog | `WayPlot/Views/LeadFileDialog.Designer.cs` | Dock=7, Anchor=1, TLP=4, FLP=1. |
| LogInteractionDialog | `WayPlot/Views/LogInteractionDialog.Designer.cs` | Loc=23, Size=23, Dock=11, Anchor=3, TLP=4, FLP=1. Mixed absolute + panels. |
| MoveStageDialog | `WayPlot/Views/MoveStageDialog.Designer.cs` | Dock=4, TLP=1, FLP=1. |
| OwnerDialog | `WayPlot/Views/OwnerDialog.Designer.cs` | Dock=5, Anchor=3, TLP=1, FLP=1. |
| ParcelDialog | `WayPlot/Views/ParcelDialog.Designer.cs` | Dock=15, Anchor=12, TLP=2, FLP=1. |
| PhotoViewerDialog | `WayPlot/Views/PhotoViewerDialog.Designer.cs` | Dock=6, TLP=1, no FLP. |
| PipelineStagesDialog | `WayPlot/Views/PipelineStagesDialog.Designer.cs` | Dock=4, TLP=2, FLP=2. |
| ReassignDialog | `WayPlot/Views/ReassignDialog.Designer.cs` | Dock=3, Anchor=1, TLP=1, FLP=1. |
| RecordLandownerPayoutDialog | `WayPlot/Views/RecordLandownerPayoutDialog.Designer.cs` | Dock=5, TLP=1, FLP=1. |
| RecordPaymentDialog | `WayPlot/Views/RecordPaymentDialog.Designer.cs` | Dock=6, TLP=1, FLP=1. |
| ReturnPaymentDialog | `WayPlot/Views/ReturnPaymentDialog.Designer.cs` | Dock=3, TLP=1, FLP=1. |
| SwitchLotDialog | `WayPlot/Views/SwitchLotDialog.Designer.cs` | Dock=2, TLP=1, FLP=1. |
| TerminateDealDialog | `WayPlot/Views/TerminateDealDialog.Designer.cs` | Dock=6, TLP=1, FLP=2. |

Dialogs created with `new XxxDialog(...)`: AddLeadDialog, ChangePriceDialog, ConfirmClosedDialog, ContactDialog, DocumentsDialog, LeadFileDialog, MoveStageDialog, OwnerDialog, ParcelDialog, PhotoViewerDialog, PipelineStagesDialog, ReassignDialog, SwitchLotDialog, TerminateDealDialog. Others are resolved through DI/factories (`ContactImportDialog`, `CommissionRulesDialog`, `CompanyProfileDialog`, `CreateDealDialog`, `LandownerPayoutsDialog`, `LogInteractionDialog`, `RecordLandownerPayoutDialog`, `RecordPaymentDialog`, `ReturnPaymentDialog`, `AttachLeadDialog`).

No `DialogBase` pattern exists; dialog sizing/clipping at >100% DPI remains a Phase 3F concern. Highest-risk absolute layouts: `LoginForm`, `ContactImportDialog`, `LogInteractionDialog`, `AttachLeadDialog`.

---

## 6. Contacts "Loading contacts..." — full trace and root cause

### Where the text lives

- `WayPlot/Views/ContactsView.Designer.cs:152`: initial label text `"Loading contacts..."`.
- `WayPlot/Views/ContactsView.cs:22`: `_normalStatus` initially `"Loading people..."`.
- `WayPlot/Views/ContactsView.cs:345-394`: `ShowContacts(...)`; line 353 sets `lblSummary.Text = _normalStatus` unconditionally.
- `WayPlot/Views/ContactsView.cs:1068-1077`: `ShowStatus(text, isError)` also writes `lblSummary.Text`, colours it, and restarts a 4-second timer.
- `WayPlot/Views/ContactsView.cs:1079-1084`: `RestoreStatus()` restores `_normalStatus`.

### Call chain

1. `WayPlot/Program.cs:72-87` creates `ContactsView` and injects `ContactsPresenter` before the view is added to a form.
2. `WayPlot/Views/MainShell.cs:88-119` `ShowView("contacts")` adds the view to `pnlContent`; `OnLoad` runs at/just after `Controls.Add`.
3. `WayPlot/Views/ContactsView.cs:93-179` `OnLoad`:
   - `LoadAgentsAsync()` via `AppLog.TimeAsync(..., 15s)` (lines 103-108);
   - `RefreshDealStatusesAsync()` via timeout guard (lines 109-116);
   - optional pending-contact selection handling (lines 117-170);
   - `_presenter.LoadAsync()` via timeout guard (lines 123-128).
   - `catch` at lines 173-178 logs and calls `ShowStatus("Could not load contacts. Try again.", true)`.
4. `WayPlot/Presenters/ContactsPresenter.cs:54-82` `LoadAsync`:
   - `contacts.ListPeopleAsync(new PeopleFilter(...))` at lines 60-64;
   - failure → `view.ShowStatus(result.Message, true)` at line 69;
   - success → `view.ShowContacts(result.Value)` at line 73, then `view.ShowStatus(notice ?? Summary(...), false)` at line 74;
   - exception → log + `view.ShowStatus(...)` at lines 76-81.
5. `WayPlot.domain/Services/DataCollection/ContactService.cs:283-405` `ListPeopleAsync` applies `TenantAccessPolicy` scope, reads contacts/leads/deals/parcels/owners/staff, and returns `PeopleListItemDto` rows.
6. Back in the view, `ShowContacts` fills `listContacts` and clears the label at line 353; `ShowStatus` can also replace it at lines 1068-1077.

### Checks for common stall causes

- `.Result` / `.Wait()` / `.GetAwaiter().GetResult()` on a `Task`: **not found** in the WinForms project. The `.Result` matches are dialog result properties, not blocking task waits.
- Non-UI thread control updates: no evidence in the contacts chain. All view calls happen after `await` on the captured UI context; `AsyncUiEvent.Run` (`WayPlot/UI/AsyncUiEvent.cs:5-17`) catches exceptions and shows a message on the owner control.
- Loading flag never reset: there is no boolean loading flag in `ContactsView`; the timeout guard in `WayPlot/UI/AppLog.cs:52-70` returns `false`, and `OnLoad` immediately calls `ShowStatus(..., true)` then returns. The presenter's latest-request ticket (`ContactsPresenter.cs:30,56,65`) is used to ignore stale results, but the view's status is still written on failure.
- API/base URL/auth/tenant context: `Program.cs:40` reads `Api:BaseUrl` (default `http://localhost:5039`) and `Program.cs:47` sets `HttpClient.BaseAddress`; `AddWayPlotTenantClient(serverName)` at line 51 configures tenant data access. `ContactService.ListPeopleAsync:285-287` fails cleanly if read scope is refused.
- Empty result: `ShowContacts` handles `people.Count == 0` (it writes "0 people" and clears the list); there is no dedicated empty-state control yet.

### ROOT CAUSE of Contacts loading bug

Historical root cause is documented in `docs/tests/FIX2-UI.md:22-25`: `ContactsView.ShowContacts` previously had a guard like `if (lblSummary.Text.StartsWith("Loading", ...))` around the status update, so once any other status/error text was present the label was not replaced and the screen appeared stuck on "Loading contacts...".

**Current source already contains the fix**: `WayPlot/Views/ContactsView.cs:353` assigns `_normalStatus` unconditionally, with the comment at line 352 ("Always update summary when fresh data arrives..."). No current code path was found that leaves the label on the designer's initial "Loading contacts..." value forever; timeouts and exceptions both call `ShowStatus`.

### Proposed fix (do not implement in Phase 0)

In Phase 3A, preserve the unconditional status update and route all list states through the new `StateOverlay`: set Loading at the start of every load, then Content/Empty/Error in `finally`-guarded success/failure paths. Do not reintroduce a text-prefix guard. Keep `ContactsPresenter.LoadAsync` as the single failure reporter, and make sure every early return in `ContactsView.OnLoad` ends the overlay in a non-loading state. Add a test/manual checklist for zero rows and stopped API.

---

## 7. Pipeline stage source and board building

- Contract: `WayPlot.domain/Contracts/FoundationsContracts.cs:70-80` defines `IPipelineStageProvider` (`EnsureLoadedAsync`, `GetStages`, `GetConfiguration`, `GetDisplayName`, `ClosingStage`, admin snapshot, cache invalidation).
- Default provider: same file lines 82-99 uses `PipelineStageDefinition.Defaults`; enum `LeadStage` has `New, Contacted, Viewing, Negotiation, Closed, Lost, Custom1..Custom4` (`WayPlot.domain/Common/Enums.cs:12`).
- Configured provider: `WayPlot.infrastructure/Tenancy/ConfiguredPipelineStageProvider.cs:21-41` loads tenant settings from `PipelineStageConfigJson.SettingKey`; lines 43-51 return stages/config/display name; lines 83-94 fall back to defaults and reject unreadable JSON.
- Registration: `WayPlot.infrastructure/TenantClientExtensions.cs:28-32,54` registers `ConfiguredPipelineStageProvider` as `IPipelineStageProvider` and `PipelineConfigService`.
- Board build: `WayPlot.domain/Services/DataCollection/LeadService.cs:338-405`. It calls `pipelineStages.EnsureLoadedAsync()` (line 344), reads configuration (line 367), computes active stages plus inactive stages that still have leads (lines 368-374), then iterates `PipelineStageDefinition.GetStagesForBoard(...)` (line 375). Card names/days-in-stage come from `pipelineStages.GetDisplayName(...)` and stage history (lines 384-398). Column key is parsed from `stageInfo.Key` (line 377), not from a hard-coded UI list.
- Active view: `WayPlot/Presenters/PipelineSummaryPresenter.cs:33-57` calls `leads.GetPipelineBoardAsync(filter)` and passes `PipelineBoardDto` to `IPipelineSummaryView.ShowSummary`; it never interprets stage order.
- Legacy view: `WayPlot/Presenters/PipelinePresenter.cs:31-39` exposes `Stages`, `ClosingStage`, `StageDisplayName` from the provider; `WayPlot/Views/PipelineView.cs:212-241` builds `PipelineColumnControl`s from `board.Columns`.
- `WayPlot/Views/MoveStageDialog.cs:15` constructs `new DefaultPipelineStageProvider().GetStages()` for its parameterless designer constructor; runtime callers pass provider stages.

Conclusion: stage names/order are configurable and must be read from `PipelineBoardDto` columns / `IPipelineStageProvider` at runtime. UI must not loop over `LeadStage` or hard-code stage names.

---

## 8. Role / permission checks and current muted treatment

- Central policy: `WayPlot.domain/Services/DataCollection/TenantAccessPolicy.cs`.
  - `CanMutateData` lines 22, `CanReadParcels` 23-25, `CanShowDocuments` 26, `CanRemoveDocuments` 27, `IsTenantAdmin` 29.
  - `MutationUnavailableReason` lines 31-37 includes Branch Manager, Super Admin, read-only workspace, and generic reasons.
  - `GetDataReadScope` lines 39-61 returns Tenant/Agent/Branch scopes; Super Admin is refused.
  - `RequireDataMutation` lines 63-78, `RequireTenantAdmin` lines 80-92, `RequireLeadMutation` lines 112-122 (Agent own leads only), `IsWorkspaceReadOnly` line 265.
- Presenters expose `Can*` properties and reasons; examples: `ContactsPresenter.cs:32-45`, `PipelinePresenter.cs:31-39`, `DealsPresenter`, `CommissionsPresenter`, `ParcelMapPresenter`.
- Views apply UI state with `WayPlot/UI/FormHelpers.cs`:
  - `ButtonAvailability` record lines 6-11 (Visible, Enabled, DisabledReason, Primary).
  - `ButtonStyle.Apply` lines 18-37 creates flat themed buttons.
  - `ButtonStyle.ApplyAvailability` lines 39-70 mutes disabled buttons (Surface back, Disabled fore, default cursor, no hover) and registers a reason tooltip on the parent.
  - `DisabledButtonToolTipTracker` lines 72-128 shows the reason on parent hover because disabled buttons do not receive mouse events.
- Examples: `ContactsView.cs:325-343` (New/Import), `:873-879` (closed request options), `:946-947` (lead mutations); `DealsView.cs:93,395`; `CommissionsView.cs:67,79`; `ParcelMapView.cs:378-416,477-495,837-845`; `PipelineView.cs:600-609`; `PipelineSummaryView.cs:206-207` (busy Refresh); `PillTabBar.cs:136` (disabled pills).
- Gaps to fix in later phases: some controls are hidden rather than muted, e.g. `MainShellPresenter.cs:28-35` omits tabs by role, `PipelineView.cs:567` sets `btnConfigureStages.Visible = _presenter.IsAdmin`, `MainShell.cs:23-25` shows a read-only banner rather than muting individual actions. Services still enforce permissions, but the UI rule is inconsistent.

---

## 9. Sync / offline status service

- Entity audit field exists: `WayPlot.domain/Common/BaseEntity.cs:17` `SyncStatus = SyncStatus.Pending`; enum `WayPlot.domain/Common/Enums.cs:6` `{ Pending, Synced, Conflict }`.
- EF bulk updates set pending status in `WayPlot.infrastructure/Data/TenantDbContext.cs:265,273,282`.
- Search for `SyncService`, `OfflineService`, `SyncQueue`, pending-sync count, connectivity/online service in the WinForms project returned **no matches**.
- **NOT FOUND**: an existing UI-readable sync/offline status service (pending-sync count or online/offline state). Per Phase 2 instructions, the status strip must be left empty on the left and this must be noted; do not create a service.
- Read-only subscription state *does* exist in the session (`ICurrentUser.ReadOnly`, `WayPlot.domain/Interfaces/Interfaces.cs:20`; `LoginResult` via `MainShellPresenter.ReadOnly`) and is already displayed as a banner in `MainShell`.

---

## 10. Verification of the five reported problems

| Problem | Code finding |
|---|---|
| a) Contacts stuck on "Loading contacts..." | Historical guard removed; current `ContactsView.ShowContacts:353` clears unconditionally. No live run performed. See section 6. |
| b) Pipeline board broken/misaligned | Legacy `PipelineView.ShowBoard` previously used zero-height columns; `WayPlot/Views/PipelineView.cs:51-54,221` now clamps to `Math.Max(400, ClientSize.Height)` and handles Resize. Active shell uses `PipelineSummaryView`, whose layout was rebuilt on branch `copilot/pipeline-ui-consistency` and merged to `master`. Live board not run in this phase. |
| c) Contact detail buttons clipped/misplaced | `WayPlot/Views/ContactsView.cs:767+` `AddLeadCard`; action buttons placed in a wrap-friendly `FlowLayoutPanel` at line 816. Handlers still need per-button verification in Phase 3B. |
| d) Dialogs clipped at >100% scaling | High-DPI mode not explicitly configured; dialogs are a mix of absolute and panel layout (section 5). `LoginForm`, `ContactImportDialog`, `LogInteractionDialog`, `AttachLeadDialog` are highest risk. |
| e) Not a professional desktop app | Shell uses owner-drawn pill row, navy/white theme with inconsistent fonts/sizes; no sidebar/top-bar title/status strip; 75 colour-literal sites and 9 `new Font(...)` sites outside `Theme.cs` (baseline count). Tier B disabled Intelligence tab is still present. |

Enum facts needed for future status pills: `ParcelStatus { Available, Reserved, Sold, Leased }`, `DealStatus { Current, Overdue, FullyPaid, Cancelled, Defaulted }`, `PaymentStatus { AwaitingAdmin, Confirmed, Returned }`, `CommissionStatus { Pending, Approved, Paid, Cancelled, PaidNeedsReview }`, `PersonKind { Customer, Client, Landowner }` (`WayPlot.domain/Common/Enums.cs:7-20`). The prompt's "Current/Overdue" payment pill actually maps to `DealStatus`; payment confirmation is a separate status.

---

## 11. Build result for Phase 0

Correction (Phase 1): `WayPlot/WayPlot.slnx` is the solution file. Phase 0 per-project results were:

- `WayPlot/WayPlot.csproj`: succeeded, 0 warnings, 0 errors.
- `WayPlot.domain/WayPlot.domain.csproj`: succeeded, 0 warnings, 0 errors.
- `WayPlot.infrastructure/WayPlot.infrastructure.csproj`: succeeded, 0 warnings, 0 errors.
- `WayPlot.Tests/WayPlot.Tests.csproj`: succeeded, 0 warnings, 0 errors.
- `WayPlot.api/WayPlot.api.csproj`: first attempt failed only because an already-running `WayPlot.api` process (PID 28096) locked `bin\Debug\net10.0\WayPlot.domain.dll` and `WayPlot.infrastructure.dll` (MSB3026/MSB3027/MSB3021; 20 warnings, 4 errors). A retry with output redirected to `C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-api-build\` succeeded with 0 warnings and 0 errors, confirming no source/compile issue.

Phase 1 builds use `dotnet build WayPlot\WayPlot.slnx`.

---

## 12. Shell visibility before Phase 2

Captured from `WayPlot/Presenters/MainShellPresenter.cs:17-38`, `WayPlot/Views/MainShell.cs:19-31,88-119`, `WayPlot/Program.cs:54-151` and `WayPlot.domain/Interfaces/Interfaces.cs:11-33` before any Phase 2 change.

Legend: `V(flag)` = tab added and enabled when the flag is true; when the flag is false the tab is still **visible** but disabled with the hint "Not included in your plan". `—` = omitted. `D` = `ITenantFeatures.DataCollection`, `M` = `MainTransaction`, `P` = `DealsPayments`, `BI` = `BusinessIntelligence`.

`BuildTabs()` does not read `Tier`; tier changes nothing below. The `intelligence` tab always carries the hint "Available in Tier B" regardless of the actual tier.

| Role | Tier | parcel-map | contacts | pipeline-summary | deals | commissions | team | review | intelligence |
|---|---|---|---|---|---|---|---|---|---|
| SuperAdmin | A | — | — | — | — | — | — | — | V(BI) |
| SuperAdmin | B | — | — | — | — | — | — | — | V(BI) |
| SuperAdmin | C | — | — | — | — | — | — | — | V(BI) |
| SuperAdmin | null | — | — | — | — | — | — | — | V(BI) |
| TenantAdmin | A | V(D) | V(D) | V(M) | V(P) | V(P) | V(D) | V(P) | V(BI) |
| TenantAdmin | B | V(D) | V(D) | V(M) | V(P) | V(P) | V(D) | V(P) | V(BI) |
| TenantAdmin | C | V(D) | V(D) | V(M) | V(P) | V(P) | V(D) | V(P) | V(BI) |
| TenantAdmin | null | V(D) | V(D) | V(M) | V(P) | V(P) | V(D) | V(P) | V(BI) |
| BranchManager | A | V(D) | V(D) | V(M) | V(P) | V(P) | — | — | V(BI) |
| BranchManager | B | V(D) | V(D) | V(M) | V(P) | V(P) | — | — | V(BI) |
| BranchManager | C | V(D) | V(D) | V(M) | V(P) | V(P) | — | — | V(BI) |
| BranchManager | null | V(D) | V(D) | V(M) | V(P) | V(P) | — | — | V(BI) |
| Agent | A | V(D) | V(D) | V(M) | — | V(P) | — | — | V(BI) |
| Agent | B | V(D) | V(D) | V(M) | — | V(P) | — | — | V(BI) |
| Agent | C | V(D) | V(D) | V(M) | — | V(P) | — | — | V(BI) |
| Agent | null | V(D) | V(D) | V(M) | — | V(P) | — | — | V(BI) |

Today's role omissions: `deals` is omitted for Agent; `team` and `review` are omitted unless TenantAdmin; every tenant module is omitted for SuperAdmin. Phase 2 must keep the Visible set unchanged except that `intelligence` disappears, and must show role-omitted tenant modules as Muted instead of omitting them. The characterization test is `WayPlot.Tests/ShellVisibilityCharacterizationTests.cs`.

### Shell visibility after the Phase 2 gate

Legend: `V` = Visible and enabled; `M` = visible but Muted with a reason; `H` = Hidden and not rendered; `—` = no descriptor. All plan flags are true; a false flag changes that module from `V` to `M` with "Not enabled for this workspace." `B` and `C` still map to `V`/`M` because only Tier A descriptors are registered.

| Role | Tier | parcel-map | contacts | pipeline-summary | deals | commissions | team | review | intelligence |
|---|---|---|---|---|---|---|---|---|---|
| SuperAdmin | A | H | H | H | H | H | H | H | — |
| SuperAdmin | B | H | H | H | H | H | H | H | — |
| SuperAdmin | C | H | H | H | H | H | H | H | — |
| SuperAdmin | null | H | H | H | H | H | H | H | — |
| TenantAdmin | A | V | V | V | V | V | V | V | — |
| TenantAdmin | B | V | V | V | V | V | V | V | — |
| TenantAdmin | C | V | V | V | V | V | V | V | — |
| TenantAdmin | null | H | H | H | H | H | H | H | — |
| BranchManager | A | V | V | V | V | V | M | M | — |
| BranchManager | B | V | V | V | V | V | M | M | — |
| BranchManager | C | V | V | V | V | V | M | M | — |
| BranchManager | null | H | H | H | H | H | H | H | — |
| Agent | A | V | V | V | M | V | M | M | — |
| Agent | B | V | V | V | M | V | M | M | — |
| Agent | C | V | V | V | M | V | M | M | — |
| Agent | null | H | H | H | H | H | H | H | — |

Approved parity exceptions: (a) `intelligence` has no descriptor; (b) role-omitted tenant modules are Muted instead of omitted; (c) `null` tier hides every tenant module, as E1 requires. D1(a) trace: `AuthController.Login` reads `tenant?.Plan?.Tier`, `Plan.Tier` is non-nullable and `Tenant.PlanId` is required, and `SessionStarter.StartAsync` copies `login.Tier` into `SessionContext`. No real tenant login path produces a null tier. Null tier is a defensive state only.
