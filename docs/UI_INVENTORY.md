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

Existing shared UI pieces: `Theme.cs`, `RoundedPanel.cs`, `ButtonStyle` in `FormHelpers.cs`, plus the bento controls `StateOverlay`, `DialogBase`, `StyledButton`, `Card`, `FormSection`, `FieldRow`, `SummaryTile`, `DetailSection` and `BentoGrid` under `WayPlot/UI`. As of M8 every concrete dialog derives from `DialogBase`; the `.Designer.cs` files hold fields only and each constructor builds `FieldRow`s inside `FormSection`s with themed footer buttons.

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
| Parcel map | `WayPlot/Views/ParcelMapView.cs`, `.Designer.cs`; map host `WayPlot/UI/LeafletMapControl.cs`, `.Designer.cs`; interface `WayPlot/UI/IParcelMapControl.cs` | `WayPlot/Presenters/ParcelMapPresenter.cs` | `IParcelMapView` in `WayPlot/Presenters/ParcelMapPresenter.cs:10` | WebView2 confirmed at `LeafletMapControl.cs:3,148,181`; assets mapped from `assets` folder. M5 rebuilt the parcel information pane inside the existing view; the protected map host, WebView2 and assets are unchanged. |
| Contacts list | `WayPlot/Views/ContactsView.cs`, `.Designer.cs` | `WayPlot/Presenters/ContactsPresenter.cs` | `IContactsView` in `WayPlot/Presenters/ContactsPresenter.cs:10-15` | Active screen. |
| Contact detail | Same `ContactsView` right-hand detail panel; `ContactsView.cs:416+`, `AddLeadCard` at `:767+` | Same `ContactsPresenter` | Same `IContactsView` | No separate detail form/presenter/interface. |
| Pipeline board (active) | `WayPlot/Views/PipelineSummaryView.cs`, `.Designer.cs` | `WayPlot/Presenters/PipelineSummaryPresenter.cs` | `IPipelineSummaryView` in `WayPlot/Presenters/PipelineSummaryPresenter.cs:9-14` | Registered as `pipeline-summary` and shown as "Pipeline summary". Each lead card carries a Cold/Warm/Hot pill (`LeadCardDto.Temperature`, `CreateLeadRow`) only when `ITenantFeatures.BusinessIntelligence` is on; the score itself is computed in `LeadService.GetPipelineBoardAsync` by `LeadScoreCalculator`. |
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

### M8 result (all dialogs found were converted)

The `ShowDialog` / `DialogResult` / `: Form` search found these Form-derived classes: `LoginForm`, `MainShell`, `AddLeadDialog`, `AttachLeadDialog`, `ChangePriceDialog`, `CommissionRulesDialog`, `CompanyProfileDialog`, `ConfirmClosedDialog`, `ContactDialog`, `ContactImportDialog`, `CreateDealDialog`, `DocumentsDialog`, `LandownerPayoutsDialog`, `LeadFileDialog`, `LogInteractionDialog`, `OwnerDialog`, `ParcelDialog`, `MoveStageDialog`, `PhotoViewerDialog`, `PipelineStagesDialog`, `RecordLandownerPayoutDialog`, `ReassignDialog`, `RecordPaymentDialog`, `ReturnPaymentDialog`, `SwitchLotDialog`, `TerminateDealDialog`, plus the shared `ConfirmationDialog` and `ReasonDialog` (already on `DialogBase`).

- Converted in M8: **LoginForm and all 24 concrete `Views/*Dialog` classes** listed above. `MainShell` is the application shell and stays a `Form`; `ConfirmationDialog` and `ReasonDialog` were already on `DialogBase`.
- Each converted dialog now derives from `DialogBase`, uses `FormSection` + `FieldRow` (required `*` mark, inline `SetError` in `Theme.Negative`), themed Primary/Secondary buttons in `DialogBase.FooterPanel`, `AutoScroll` content, and `FitToContent()` with a 90%-of-working-area cap. No absolute `Location`/`Size` remains on layout-relevant controls.
- LoginForm keeps its behavior and uses the same tokens: a navy brand panel (`Theme.Navy` + `Theme.OnDark`) beside a white card of `FieldRow`s.
- S17 structural smoke tests in `WayPlot.Tests/StructuralSmokeTests.cs` cover all seven `AppModules` screens and every concrete dialog (construction, attached root, Dpi 96x96, no collapsed 150x150 leaf, no child outside bounds after 1100x700 layout).
- `WayPlot/Presenters/StaffRolePolicy.cs` is the single staff-role string policy; presenters delegate to it and views contain no `Roles.` comparison except the accepted legacy `PipelineView.cs`.

---

## 6. Contacts "Loading contacts..." — full trace and root cause

### Where the text lives

- `WayPlot/Views/ContactsView.Designer.cs:71`: `screen.Subtitle` starts as `"Loading people..."`.
- `WayPlot/Views/ContactsView.cs:41`: `_normalStatus` initially `"Loading people..."`.
- `WayPlot/Views/ContactsView.cs:522-532`: `ShowContacts(...)`; line 530 sets `screen.SubtitleLabel.Text = _normalStatus` unconditionally.
- `WayPlot/Views/ContactsView.cs:1544-1555`: `ShowStatus(text, isError)` writes `screen.SubtitleLabel`, colours it, and restarts a 4-second timer.
- `WayPlot/Views/ContactsView.cs:1557-1562`: `RestoreStatus()` restores `_normalStatus` in the same subtitle label.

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
6. Back in the view, `ShowContacts` fills `screen.Grid` and writes the normal subtitle at line 530; `ShowStatus` can also replace it at lines 1544-1555.

### Checks for common stall causes

- `.Result` / `.Wait()` / `.GetAwaiter().GetResult()` on a `Task`: **not found** in the WinForms project. The `.Result` matches are dialog result properties, not blocking task waits.
- Non-UI thread control updates: no evidence in the contacts chain. All view calls happen after `await` on the captured UI context; `AsyncUiEvent.Run` (`WayPlot/UI/AsyncUiEvent.cs:5-17`) catches exceptions and shows a message on the owner control.
- Loading flag never reset: there is no boolean loading flag in `ContactsView`; the timeout guard in `WayPlot/UI/AppLog.cs:52-70` returns `false`, and `OnLoad` immediately calls `ShowStatus(..., true)` then returns. The presenter's latest-request ticket (`ContactsPresenter.cs:30,56,65`) is used to ignore stale results, but the view's status is still written on failure.
- API/base URL/auth/tenant context: `Program.cs:40` reads `Api:BaseUrl` (default `http://localhost:5039`) and `Program.cs:47` sets `HttpClient.BaseAddress`; `AddWayPlotTenantClient(serverName)` at line 51 configures tenant data access. `ContactService.ListPeopleAsync:285-287` fails cleanly if read scope is refused.
- Empty result: `ShowContacts` handles `people.Count == 0` (it writes "0 people" and clears the list); there is no dedicated empty-state control yet.

### ROOT CAUSE of Contacts loading bug

Historical root cause is documented in `docs/tests/FIX2-UI.md:22-25`: `ContactsView.ShowContacts` previously had a guard like `if (lblSummary.Text.StartsWith("Loading", ...))` around the status update, so once any other status/error text was present the label was not replaced and the screen appeared stuck on "Loading contacts...". `lblSummary` no longer exists; the same status now lives in `screen.SubtitleLabel`.

**Current source already contains the fix**: `WayPlot/Views/ContactsView.cs:530` assigns the normal subtitle unconditionally, with the comment at line 529 ("Always update summary when fresh data arrives..."). No current code path was found that leaves the subtitle on its initial loading value forever; timeouts and exceptions both call `ShowStatus`.

### Proposed fix (do not implement in Phase 0)

In Phase 3A, preserve the unconditional status update and route all list states through the new `StateOverlay`: set Loading at the start of every load, then Content/Empty/Error in `finally`-guarded success/failure paths. Do not reintroduce a text-prefix guard. Keep `ContactsPresenter.LoadAsync` as the single failure reporter, and make sure every early return in `ContactsView.OnLoad` ends the overlay in a non-loading state. Add a test/manual checklist for zero rows and stopped API.

---

## 7. Pipeline stage source and board building

- Contract: `WayPlot.domain/Contracts/FoundationsContracts.cs:70-80` defines `IPipelineStageProvider` (`EnsureLoadedAsync`, `GetStages`, `GetConfiguration`, `GetDisplayName`, `ClosingStage`, admin snapshot, cache invalidation).
- Default provider: same file lines 82-99 uses `PipelineStageDefinition.Defaults`; enum `LeadStage` has `New, Contacted, Viewing, Negotiation, Closed, Lost, Custom1..Custom4` (`WayPlot.domain/Common/Enums.cs:12`).
- Configured provider: `WayPlot.infrastructure/Tenancy/ConfiguredPipelineStageProvider.cs:21-41` loads tenant settings from `PipelineStageConfigJson.SettingKey`; lines 43-51 return stages/config/display name; lines 83-94 fall back to defaults and reject unreadable JSON.
- Registration: `WayPlot.infrastructure/TenantClientExtensions.cs:28-32,54` registers `ConfiguredPipelineStageProvider` as `IPipelineStageProvider` and `PipelineConfigService`.
- Board build: `WayPlot.domain/Services/DataCollection/LeadService.cs:338-405`. It calls `pipelineStages.EnsureLoadedAsync()` (line 344), reads configuration (line 367), computes active stages plus inactive stages that still have leads (lines 368-374), then iterates `PipelineStageDefinition.GetStagesForBoard(...)` (line 375). Card names/days-in-stage come from `pipelineStages.GetDisplayName(...)` and stage history (lines 384-398). Column key is parsed from `stageInfo.Key` (line 377), not from a hard-coded UI list.
- Active view: `WayPlot/Presenters/PipelineSummaryPresenter.cs:33-57` calls `leads.GetPipelineBoardAsync(filter)` and passes `PipelineBoardDto` to `IPipelineSummaryView.ShowSummary`; it never interprets stage order. Since M4, `WayPlot/UI/PipelineSummaryPresentation.cs` groups the received `PipelineBoardDto.Columns` in that exact provider order, derives counts, caps each stage card at six leads and hides Closed/Lost by layout only when the checkbox is off. A lead whose `LeadStage` key is absent from the columns is added to a display-only `Other` card at the end; no DTO or service is changed.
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
- Examples: `ContactsView.cs:325-343` (New/Import), `:873-879` (closed request options), `:946-947` (lead mutations); `DealsView.cs:93,395`; `CommissionsView.cs:67,79`; `ParcelMapView.cs:378-416,477-495,837-845`; `PipelineView.cs:600-609`; `PipelineSummaryView.cs` `SetRefreshBusy` (busy Refresh) and `ApplyRoleActions` (hidden Configure/agent filter, read-only muted Configure); `PillTabBar.cs:136` (disabled pills).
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
| a) Contacts stuck on "Loading contacts..." | Historical guard removed; current `ContactsView.ShowContacts:530` clears the subtitle unconditionally. M3 harness verifies Loading/Content/Empty/Error. See section 6. |
| b) Pipeline board broken/misaligned | Legacy `PipelineView.ShowBoard` previously used zero-height columns; `WayPlot/Views/PipelineView.cs:51-54,221` now clamps to `Math.Max(400, ClientSize.Height)` and handles Resize. Active shell uses `PipelineSummaryView`, whose layout was rebuilt on branch `copilot/pipeline-ui-consistency` and merged to `master`. Live board not run in this phase. |
| c) Contact detail buttons clipped/misplaced | M3 detail actions are built by `WayPlot/Views/ContactsView.cs:1011` `BuildDetailActions` into the single right-wrapping `detailActions` row; role denial now hides controls, state denial mutes them. M3 harness checks the row and role visibility. |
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

---

## 13. Deal actions: shared conditions (M6)

`WayPlot.UI.DealActionPresentation` is now the single source of truth for the S6 presentation of
each deal action. It returns `DealActionView(Visible, Enabled, Reason, Kind)`. Role visibility is
still supplied by the existing presenter permission members — `DealsPresenter.GetActionStates` on
the Deals screen, `ContactsPresenter` members on the Contacts detail pane, and the TenantAdmin
module gate on `AdminReviewView` — so no view adds a new role comparison. `DealCardControl` accepts
an `ActionViewProvider` keyed by the action key and falls back to its original callback-only
behaviour when the host does not supply one. `ContactDetailPresentation.ActionVisibility`,
`ActionState` and `KindFor` delegate to the shared class.

| Action key | Shown when | Enabled when | Kind | Notes |
|---|---|---|---|---|
| `deal-map` | Deal has a parcel | A map hand-off callback exists | Secondary | Invokes `ShowParcelOnMap(parcel id)`. Non-mutation: stays enabled in read-only. |
| `payments` | Every deal | Always | Secondary | Toggles the payment section and label. Non-mutation. |
| `request-closed` | Lead candidate flow | `GetCandidatesAsync` succeeded | Secondary | Deals screen only; mutation. |
| `record-payment` | Deal is not Pending and status is Current/Overdue, and (`IsAgent` or `IsAdmin`) | Payment capture allowed | Secondary | Read-only overrides with the existing mutation reason. |
| `cancel-deal` | Deal is not Pending and status is Current/Overdue, and `IsAdmin` | Always when shown | **Danger** | Read-only overrides with the existing mutation reason. |
| `default-deal` | Deal is not Pending and status is Current/Overdue, and `IsAdmin` | Always when shown | **Danger** | Read-only overrides with the existing mutation reason. |
| `confirm-request` | Deal has a pending Closed request and `IsAdmin` | Always when shown | Secondary | Read-only overrides with the existing mutation reason. |
| `return-request` | Deal has a pending Closed request and `IsAgent` or `IsAdmin` | Always when shown | Secondary | M6 uses the existing `DealsPresenter` map, which allows both roles (see conflicts below). |
| `cancel-request` | Deal has a pending Closed request and `IsAgent` | Always when shown | Secondary | Read-only overrides with the existing mutation reason. |
| `deal-documents` | `CanShowDealDocuments` / `Documents` permission | Documents enabled | Secondary | Non-mutation; adding inside the dialog is separately gated by read-only. |
| `confirm-payment` | Payment status is AwaitingAdmin and `IsAdmin` | Always when shown | Secondary | Read-only overrides with the existing mutation reason. |
| `return-payment` | Payment status is AwaitingAdmin and `IsAdmin` | Always when shown | Secondary | Read-only overrides with the existing mutation reason. |

S6 application: role-denied = hidden; workflow/status mismatch = hidden; state-/feature-denied =
visible and muted with the gate reason; read-only workspace = visible and muted with
`TenantAccessPolicy.ReadOnlyWorkspaceMessage` for mutations only. Danger is reserved for
`cancel-deal` and `default-deal` (plus the legacy `archive` key used by Contacts).

Known master/presenter conflicts, resolved by keeping the presenter's existing permission decision:
- Master text says "Cancel request (pending; agent)", but `DealsPresenter.GetActionStates` allows
  `ReturnRequest` for `Roles.Agent` **or** `Roles.TenantAdmin`.
- Master text says "Documents per the existing documents permission"; `DealsPresenter` maps
  `Documents` to `TenantAdmin`, and `ContactsPresenter.CanShowDealDocuments` follows the documents
  access rules. Both are retained.
- `DealsPresenter.GetActionStates` has no read-only input; M6 adds a presentation-only
  `IsWorkspaceReadOnly` member from `ICurrentUser.ReadOnly && !IsSystemOperation` and does not
  change any permission rule.

---

## 14. Commissions figures and actions (M7, revised in FIX2)

`WayPlot.UI.CommissionPresentation` is the single headless source of truth for the derived figures
and recipient cards. All figures come from the rows the screen already receives; no DTO or service
field was added. The exact definitions, shown as one-line tooltips on the figure tiles, are:

| Figure | Definition | Tooltip |
|---|---|---|
| Pending | Count and sum of rows with `Status == Pending` **or** `Status == Approved` — everything not yet paid out. | `CommissionFigures.PendingTooltip` |
| Paid | Count and sum of rows with `Status == Paid`. | `CommissionFigures.PaidTooltip` |

`Cancelled` is excluded from **every** figure except the total row count. `PaidNeedsReview` is
excluded from Pending and Paid and is shown as a warning count in the tile secondary text, on the
recipient card and in the detail card. The old Current figure and tile were removed: an Approved
payout stays on the Pending side until it is marked Paid. Card captions map `Company` → "Company",
`Referral` → "Referral", anything else → "Agent".

`PayoutListItem` has `RecipientName` and `RecipientRole` but **no stable recipient staff id**.
Cards therefore group by `RecipientName` in first-seen order. **Known collision risk:** two different
people with the same display name (or a referrer with the same name as an agent) merge into one card.
The first card is always the tenant-wide `All recipients` total, selected by default; its caption is
`Whole workspace`. Recipient cards show Pending and Paid; the detail card shows the same two figures
and the PaidNeedsReview warning count.

Commissions is the overview only: search, Commission rules and Company profile (existing
permissions, role-denied hidden), Pending/Paid tiles, recipient cards and a read-only payouts grid
for the selected recipient. Approve payout and Mark Paid were removed from `CommissionsView`.

Commissions and Review both load payouts through the same unfiltered
`CommissionService.ListAsync()` call. Review narrows its queue to `Pending or Approved`; Commissions
shows every returned row. A Tenant Admin therefore sees the same tenant-wide unpaid payout set on
both screens, and an Agent still receives only their own rows. No role or permission rule changed.

`AdminReviewView` is the only screen with Approve payout, Mark Paid, Confirm Closed, Return request,
Confirm payment and Return payment. It is Tenant Admin only by the existing module gate. Selecting an
item renders its type, contact, parcel, payout recipient, amount, status pill and created/payment date
in `Selected item`. Action availability uses only existing presenter members such as `CanApprove`,
`ApprovalBlockedReason`, `CanMarkPaid` and `PaidBlockedReason`; state denial stays visible and muted
with the reason, role denial is hidden, and no role comparison was added to the view.

FIX1 also corrected these shared UI details:

- Filter cards in `ListScreenLayout` and `PipelineSummaryView` measure their `TableLayoutPanel`
  rows and action heights on every layout pass. Actions stay right-aligned on row one and wrap to a
  second AutoSize row only when the row cannot hold them; the card height is always the content
  height. Recomputation runs on `SizeChanged`, `VisibleChanged`, `HandleCreated` and after the
  relevant `Show*` / presenter hooks, so opening the Contacts detail pane cannot clip the buttons.
- `DealsView` binds a read-only, full-row grid with no row headers. Selection renders the detail
  card (including discount, reservation and payments history) and shows
  "Select a deal to see its details." with no selection. Grid and detail statuses use
  `StatusPill.SetStatus("DealStatus", ...)` at 22 logical px; a deal waiting for admin confirmation
  uses the presentation-only amber value `PendingConfirmation` instead of a new enum member.
- Review's list gives the item column the remaining width and sizes the Status column to its text;
  group headers remain. The lead list uses `BorderStyle.None` and no placeholder row.
- `AvatarBadge.Initials` takes the first letter of each of up to two whitespace-separated words
  that start with a letter. The top bar name sizes to its text and switches to ellipsis plus tooltip
  only when the bar cannot fit it. Login captions are restored with `FieldRow` and a clear gap from
  the navy brand panel.

---

## M5 — Parcel information pane inventory

- The protected map host is never re-parented, hidden, collapsed, disposed or recreated. It stays
  docked Fill in the map cell; the WebView2, JS/HTML assets and `IParcelMapControl` are unchanged.
  Every M5 visual harness swaps in a placeholder map and never starts WebView2.
- The right inspector is a `Card` inside `layoutMain.Panel2`, collapsed until a parcel is selected.
  The splitter clamps are unchanged: 280 logical px minimum panel, 420 logical px minimum map and
  60% of the window as the maximum panel, re-applied on resize and DPI change.
- The inspector has exactly one scroll host, `inspector.Content`. The facts section, description and
  photo strip have no inner scrollbar. Only the leads `ListView` scrolls, and only when it holds
  more than six rows.
- Cards use 12 px vertical gaps and 16 px padding. The 13 fact rows are a two-column key/value grid.
  Description and Last changed use muted text and wrap without a fixed height.
- The Actions card uses two equal-width columns for the Parcel and Owner groups. A group caption is
  rendered only when that group has at least one visible button. Danger buttons (`Archive parcel`,
  `Archive owner`, `Remove photo`) are supplied last and occupy the last cells. Role-denied buttons
  leave the layout; state-unavailable buttons stay visible and muted with a reason.
- Photos: the header shows a count or "No photos yet."; the strip wraps whole thumbnail rows, has
  no inner scrollbar and grows to fit 0, 1 or 12 photos without reserved empty height.
- Leads: the header is muted while loading; the list is capped at six visible rows and only then
  owns an inner vertical scrollbar. Stage pills are drawn with the shared `StatusPill` painter; no
  `LeadStage` value or `ToString()` is used for display.
- Status uses `StatusPill.SetStatus("ParcelStatus", ...)` with only `Available`, `Reserved`, `Sold`
  and `Leased`. No `LeadStage` value, enum `ToString()` or new status is used.
- Existing fields only: 13 facts, description, last changed, linked leads, photos and documents.
  Every original Click handler, photo-loading path, document hand-off and map hand-off is retained.
- Mode-only map buttons stay visible and are muted only for mode state; `New parcel` remains the only
  Primary button and the toolbar continues to use the existing `CanPlotParcel`/`PlotPermission`
  members unchanged.
- Inspector width store: `%LOCALAPPDATA%\WayPlot\parcel-map.settings` holds only the parcel
  inspector width as one invariant integer in **device pixels**, read in `LoadInspectorWidth()` on
  `OnLoad` and written in `SaveInspectorWidth()` on `SplitterMoved`. Contacts uses its own
  `contacts-detail.settings`; the two widths no longer overwrite each other.
- `parcel-map` has **no slots by design** in `SlotKeys`; none was created.
- Parcel-load error shows a slim banner with **Try again** that reruns `Presenter.LoadAsync()`. No
  Loading/Empty overlay and no WebView2-failure mirroring was added. Today a WebView2 failure is
  presented only by the protected control: `webView` and `btnFitAll` are hidden and a centred
  `lblUnavailable` explains that the Edge WebView2 Runtime is needed.
- Raw M5 colour checklist rows are cleared: `ParcelColors.For` now resolves only `Theme` tokens and
  the parcel inspector contains no raw colour literals assigned to M5.

### M5 O4 presenter-member audit

Every role-gated parcel-pane control below resolves visibility through an existing
`ParcelMapPresenter` member. No new role comparison was added to the view.

| Control | Existing presenter member(s) | Hidden or muted |
|---|---|---|
| Attach lead | `CanShowAttachLead`, `CanAttachLeads`, `AttachUnavailableReason` | Hidden when `CanShowAttachLead` denies the role; visible muted with the reason for no selection or unavailable attachments. |
| Edit details | `CanShowParcelActions`, `GetEditPermission(parcelId)` | Hidden when `CanShowParcelActions` denies the role; visible muted with the `RuleResult` reason for no selection, read-only workspace or another agent's parcel. |
| Edit shape | `CanShowParcelActions`, `GetShapeEditPermission(parcelId)` | Hidden when `CanShowParcelActions` denies the role; visible muted with the `RuleResult` reason for no selection, read-only workspace, assignment or unusable geometry. |
| Change price | `CanShowParcelActions`, `CanShowAdminParcelActions`, `ChangeParcelPricePermission` | Hidden for non-admin roles or when `CanShowParcelActions` is false; visible muted with the `RuleResult` reason for no selection or read-only workspace. |
| Reassign | `CanShowParcelActions`, `CanShowAdminParcelActions`, `ReassignParcelPermission` | Hidden for non-admin roles or when `CanShowParcelActions` is false; visible muted with the `RuleResult` reason. |
| Archive parcel | `CanShowParcelActions`, `CanShowAdminParcelActions`, `ArchiveParcelPermission` | Hidden for non-admin roles or when `CanShowParcelActions` is false; visible muted with the `RuleResult` reason. Danger styling is last in the group. |
| Edit owner | `CanShowOwnerActions`, `OwnerEditPermission` | Hidden when `CanShowOwnerActions` denies the role; visible muted with the `RuleResult` reason. |
| Archive owner | `CanShowOwnerActions`, `CanShowOwnerArchive`, `OwnerArchivePermission` | Hidden for non-admin roles or when `CanShowOwnerActions` is false; visible muted with the `RuleResult` reason. Danger styling is last in the group. |
| Add photos | `CanShowPhotoActions`, `GetPhotoMutationPermission(parcelId)` | Hidden when `CanShowPhotoActions` denies the role; visible muted with the `RuleResult` reason for no selection, read-only workspace or a busy photo operation. |
| Remove photo | `CanShowPhotoActions`, `GetPhotoMutationPermission(parcelId)` | Hidden when `CanShowPhotoActions` denies the role; visible muted with the `RuleResult` reason for no selection, no selected photo, read-only workspace or a busy photo operation. Danger styling is last in the photo row. |
| Documents | `CanShowDocumentActions`, `DocumentReadPermission` | Hidden when `CanShowDocumentActions` denies the role; visible muted with the `RuleResult` reason for no selection or unreadable documents. |

Conflict reported under O4: the earlier Phase 3D wording described role and read-only gates alike as
visible-muted. M5 separates them — a role refusal hides the control through the presenter gate, while
read-only, busy, no-selection and no-photo states keep the control visible and muted with its reason.
Where master wording and a presenter member disagree, the presenter member wins. No permission rule
was changed.

---

## M0 findings — blank Contacts list root cause

Evidence: outside-repo harness `C:\Users\gabny\source\repos\wayplot-ui-harness` (references
`WayPlot.csproj`, removes the WebView2.Wpf reference exactly like `WayPlot.Tests`). Snapshots and a
full geometry dump are in `C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-snapshots\M0\`.

### Root cause (measured, not guessed)

`WayPlot/UI/ListScreenLayout.cs` adds its `StateOverlay` to the root `TableLayoutPanel`'s content
cell **without a Dock or four-sided Anchor**:

- `ListScreenLayout.cs:74` — `private readonly StateOverlay _overlay = new();` (no `Dock`).
- `ListScreenLayout.cs:124` — `_root.Controls.Add(_overlay, 0, 1);` (default `Anchor = Top|Left`).

A `TableLayoutPanel` keeps an un-docked, un-anchored child at its preferred size instead of
stretching it to the cell. `StateOverlay` is a `UserControl`, whose preferred size is the WinForms
default **150 × 150**. The harness measured, at both 1366×768 and 1920×1080:

- `screen.Bounds` = full content area (correct);
- `overlay.Bounds` = **{X=19, Y=188, Width=150, Height=150}** (collapsed to the top-left corner);
- `contentHost` / `Card` = 150×150; `grid` = 118×118 with `RowCount = 24`, `Visible = true`.

The load flow is correct and reaches `Content` with 24 bound rows — but the list renders inside a
150×150 box in the corner, which on a real window reads as a blank screen. The 3A harness "passed on
geometry" because it checked only `RowCount`/`Visible`/`Height>0` inside that tiny box, never that
the grid fills the screen.

The correct pattern already exists in this codebase, and is what the M3 fix must use:

- `WayPlot/Views/MainShell.cs:49` — `private readonly StateOverlay _overlay = new() { Dock = DockStyle.Fill };`
- `WayPlot/Views/PipelineSummaryView.Designer.cs:213` — `listOverlay.Dock = DockStyle.Fill;`

Fix for M3 (deliberately NOT applied in M0): give `_overlay` `Dock = DockStyle.Fill` (or the
four-sided `Anchor`) before adding it to `_root`.

### The "thin divider ~190 px" line

The most visible element of the collapsed content is the 1 px top border of the `Card`
(`RoundedPanel.OnPaint` → `g.DrawPath(...)`, `WayPlot/UI/RoundedPanel.cs:55`). The card is 150
logical px wide; at 125% DPI that is ≈188 device px, matching the reported "around 190 px". The
card's white fill on the light canvas is near-invisible, so only that border line shows.

### Flow trace (initial load, reload after save, search, filters)

All four entry points reach `ContactsPresenter.LoadAsync` → `view.ShowContacts(...)`, which fills
`_rows` then calls `ApplyFinalState()` → `screen.SetState(Content)` → `StateOverlay.SetContent()`.
That chain is correct; the bug is purely layout, downstream of the state machine (the `Content` state
is entered, but its host is 150×150).

- Initial load: `ContactsView.OnLoad` (`ContactsView.cs:110`) → `LoadContactsAsync` (`:128`/`:328`).
- Reload after save: `NewContactAsync` (`ContactsView.cs:368`) → `LoadContactsAsync(null, saved.Message)` (`:387`).
- Debounced search: `ListScreenLayout` debounce timer raises `.SearchChanged` (`ListScreenLayout.cs:152`) → handler (`ContactsView.cs:50`).
- Kind filter: `SetKindAsync` → `LoadContactsAsync`; agent filter: `cboAgent.SelectedIndexChanged` → `LoadContactsAsync`.

### Audit of other screens for the same failure class

- `PipelineSummaryView` — uses `StateOverlay` but docks it (`PipelineSummaryView.Designer.cs:213`); **not affected**.
- `MainShell` — docks its `StateOverlay` (`MainShell.cs:49`); **not affected**.
- `DealsView`, `CommissionsView`, `AdminReviewView` (Review), `TeamAdminView`, `ParcelMapView` — do
  not use `ListScreenLayout` or `StateOverlay` (legacy layouts; grep found no occurrence), so they
  cannot exhibit this specific collapse. Their blank/clip status will be measured by the mandatory
  S10 harness when each is restyled in M5/M6/M7/M8; not verifiable headlessly today without their
  presenters/data.

### Harness evidence

- Content-24 sample: whole-view distinct colours ≈ 10–14 (flat / blank); grid region (118×118) ≈ 64
  distinct colours (real rows, but confined to the tiny box).
- Snapshots saved for states A (initial) / B (loading) / C (content 24) / D (empty) / E (error) at
  1366×768 and 1920×1080: `C:\Users\gabny\AppData\Local\Temp\opencode\wayplot-snapshots\M0\`.

---

## Raw color literals to remove

M9 V1 re-scanned every `.cs` under `WayPlot/Views` and `WayPlot/UI` plus `WayPlot/LoginForm.cs` and
its designer. Cleared rows have been removed from this checklist. `Color.White` in
`WayPlot/UI/AvatarBadge.cs:119` was the only untokenised palette colour left in an editable file and
is now `Theme.OnDark`. No `new Font(...)`, `ColorTranslator`, hex literal or `0x` colour literal
remains outside `WayPlot/UI/Theme.cs` except the protected map host below.

| Remaining literal | File and line | Owner phase | Reason / action |
|---|---|---|---|
| `Color.FromArgb(235, 240, 244)` | `WayPlot/UI/LeafletMapControl.Designer.cs:24` | visual review pass | Protected WebView2 host (V6); its diff must stay empty. Do not edit in M9. Tokenise only in a later authorized visual pass. |
| `Color.Transparent` | `WayPlot/UI/AvatarBadge.cs:39`, `WayPlot/UI/StatTile.cs:17`, `WayPlot/UI/StatusPill.cs:37`, `WayPlot/UI/StatusChip.cs:20`, `WayPlot/Views/PipelineSummaryView.cs:864` | visual review pass | Structural transparency for owner-drawn controls, not a palette colour. Keep unless the visual pass requires a token for strict conformance. |

Excluded by design: `WayPlot/UI/Theme.cs` hex tokens and font factories; `Color.FromArgb` in
`Theme.Mix` (`WayPlot/UI/Theme.cs:230`) and `ColorTranslator.FromHtml` in `Theme.Hex`
(`WayPlot/UI/Theme.cs:236`) are token definitions or computed blending, not fixed UI literals.
`Color.FromArgb` in the protected `LeafletMapControl.Designer.cs` is the one remaining raw ARGB
literal and is listed above.

---

## M2 — shell layout inventory

- Full-height navy sidebar: `_root.SetRowSpan(_sidebar, 4)` in `MainShell.cs`; black/dark row spans
  all four rows. Active item uses `Theme.SidebarActive`, text `Theme.SidebarText`.
- Nav items are a fixed `Theme.NavItemHeight` (44 logical px, DPI-scaled) absolute row with a final
  100% spacer row; no item grows to fill leftover height (`NavSidebar.cs:191,200-203`).
- Role denial is `ModuleVisibility.Hidden` at `ModuleAccess.cs:62` (S6). Hidden items are not
  rendered; tier-null and SuperAdmin are also Hidden with their agreed reasons.
- Top bar items live in a right-aligned `OrderedSlotPanel` docked Fill with a vertical pad computed
  from `(Theme.TopBarHeight - Theme.ControlHeight) / 2`; the bottom divider is 1 px `Theme.Border`
  (`MainShell.cs:179-190`). Status strip version label is always added.
- Ampersands: the only runtime strings containing `&` are the `deals` descriptor title
  (`AppModules.cs:85`) and `DealsView.Designer.cs:97`. Both controls set `UseMnemonic = false`;
  M7 removed the old `&` label from `CommissionsView.Designer.cs`.
  `StyledButton.OnPaint`, `StatusPill.OnPaint`/`FitToText` and
  `StatusChip.OnPaint` use `TextFormatFlags.NoPrefix`. No tooltip text contains `&`.
- Rounded surfaces: `StyledButton`, `RoundedPanel`/`Card` and `StatusPill` all paint an antialiased
  `GraphicsPath` with `SmoothingMode.AntiAlias` and never assign `Region`. The M2 snapshot
  `design-sheet.png` samples a button corner and shows intermediate blended pixels.

---

## M3 — Contacts list and detail inventory

- `ListScreenLayout` now renders one `Card` filter strip (`_filterCard`) above one `Card` list
  (`_card`) inside `StateOverlay`. The muted one-line `_subtitle` carries the list count/status;
  the visible module title lives only in `MainShell`'s top bar. `SubtitleLabel` is the live label
  used by `ContactsView.ShowStatus`/`RestoreStatus`.
- The filter strip hosts search, `contacts.filters` (kind chips and the admin-only agent filter)
  and `contacts.actions` (New contact and Import CSV) in right-aligned slots. The detail pane is
  a separate `Card` (`detailPanel`) in `root` column 1 with the existing adjustable device-pixel
  width. Its only scroll host is `detailScroll`.
- Detail header: `AvatarBadge` + name + optional `Client` `StatusPill` + Close. Body sections are
  `DetailSection` and a `Card` of `SummaryTile`s for deals, followed by a right-aligned wrapping
  `FlowLayoutPanel` of actions. Slot keys `contact-detail.sections` and `contact-detail.actions`
  still use `person.ContactId ?? person.Id`.
- S6 presentation only: the agent filter (`IsAdmin`), Import CSV when `CanImport` denies it,
  role-denied New contact and role-denied detail actions are hidden. Import CSV is visible for an
  Agent because `ContactsPresenter.CanImport` allows Agent and TenantAdmin; a read-only workspace
  keeps it visible and muted. Read-only workspace, missing map hand-off and unavailable workflow
  options stay visible and muted through `ContactDetailPresentation.ActionVisibility`.
- Width persistence: `ContactsDetailPresentation` owns `SettingsFileName`
  (`contacts-detail.settings`), `DefaultWidth` (380 device px), the 330/420 logical minima and
  `ClampWidth`. `Parcel map` and `PipelineView` still use their own existing behaviour.
- Raw M3 colour checklist rows were cleared: `ContactsView.cs` overdue red is `Theme.Danger`,
  danger-button foreground is `Theme.OnDark`, and the former designer gray is gone because the
  detail pane is now a `Card`.

### M3 S6 presenter-member audit

Every M3 control changed from muted to hidden resolves its visibility through an existing
`ContactsPresenter` permission member. No view contains a new hand-written role comparison.

| Control | File and line | Presenter permission member |
|---|---|---|
| Agent filter | `WayPlot/Views/ContactsView.cs:310` | `IsAdmin` |
| New contact | `WayPlot/Views/ContactsView.cs:400` | `CanCapture` |
| Import CSV | `WayPlot/Views/ContactsView.cs:401` | `CanImport` (N1; no longer `IsAdmin`) |
| Edit contact | `WayPlot/Views/ContactsView.cs:1027` | `CanEditContacts` |
| Archive contact | `WayPlot/Views/ContactsView.cs:1034` | `IsAdmin` |
| Add lead | `WayPlot/Views/ContactsView.cs:1046` | `CanCapture` |
| Switch lot | `WayPlot/Views/ContactsView.cs:1065` | `CanCapture` |
| Request Closed | `WayPlot/Views/ContactsView.cs:1074` | `CanCapture` |
| Record payment | `WayPlot/Views/ContactsView.cs:1104` | `CanCapture` |
| Cancel deal | `WayPlot/Views/ContactsView.cs:1111` | `IsAdmin` |
| Default deal | `WayPlot/Views/ContactsView.cs:1118` | `IsAdmin` |
| Confirm Closed request | `WayPlot/Views/ContactsView.cs:1129` | `IsAdmin` |
| Return Closed request | `WayPlot/Views/ContactsView.cs:1136` | `IsAdmin` |
| Cancel Closed request | `WayPlot/Views/ContactsView.cs:1143` | `IsAgent` |
| Deal documents | `WayPlot/Views/ContactsView.cs:1152` | `CanShowDealDocuments` |
| Confirm payment | `WayPlot/Views/ContactsView.cs:1164` | `IsAdmin` |
| Return payment | `WayPlot/Views/ContactsView.cs:1171` | `IsAdmin` |

Conflict reported under the N2 rule: section 4 step 3 of `UI_MASTER_PROMPT.md` says roles not
allowed see NO Import CSV, but `ContactsPresenter.CanImport` allows Agent. The presenter member
wins, so the master wording is treated as stale; Import CSV is hidden only when `CanImport` is
false. No permission rule was changed.

---

## M4 — pipeline summary inventory

- Active screen: `WayPlot/Views/PipelineSummaryView.cs` and its designer. The old flat
  `DataGridView`, oversized stage-chip band and in-screen `Pipeline summary` title are gone.
  The page is a slim filter `Card`, a derived `SummaryTile` row hosted by `BentoGrid`, and a
  `StateOverlay` whose content is a `BentoGrid` of provider-ordered stage cards inside one
  scrolling host. `SetRefreshBusy` is kept and still mutes Refresh with a reason.
- Grouping: `WayPlot/UI/PipelineSummaryPresentation.cs` keeps
  `PipelineBoardDto.Columns` order and names, adds a display-only `Other` card at the end for any
  `LeadCardDto.Stage` whose `PipelineStageDefinition.Key` is not one of the supplied column keys,
  caps each card at the first six leads and derives all tile counts from the loaded board.
  Closed/Lost hiding is layout-only (`ForDisplay`) and never filters or mutates the board.
- S6: `PipelineSummaryView.ApplyRoleActions` hides Configure stages and the agent filter from
  non-admins using `PipelineSummaryPresenter.IsAdmin`; Configure stages stays visible and muted
  for a read-only admin using `CanConfigureStages` and `ConfigureStagesUnavailableReason`.
  No new view role comparison and no permission-rule change was introduced.
- Slots: `pipeline.filters` stays in the filter card; `pipeline.card-badges` pills are rendered on
  each lead row next to its existing closed-request and deal pills, tagged with
  `LeadCardDto.LeadId`.
- `BentoGrid` gained optional `MinimumCardWidth` and `MaximumColumns` so the compact tile row can
  use up to four columns without consuming the stage-card body at the 1100x700 minimum window.
  Default breakpoint behaviour used by other screens is unchanged.
- Raw M4 colour checklist rows were cleared: `PipelineColumnControl.SetDropState` uses
  `Theme.SuccessTint`, and the former designer gray in `PipelineSummaryView.Designer.cs` is now
  `Theme.SurfaceAlt`.

---

## M9 code-only sweep exceptions (owner: visual review pass)

Fixed in M9: `WayPlot/UI/AvatarBadge.cs:119` now uses `Theme.OnDark`; the five 96 px
`SummaryTile.MaximumSize` caps in `WayPlot/Views/CommissionsView.Designer.cs:94,100,106,152,157`,
`WayPlot/Views/CommissionsView.cs:383` and `WayPlot/Views/PipelineSummaryView.cs:566` were removed;
`WayPlot/Views/PipelineStagesDialog.cs:87` no longer nests `AutoScroll` inside
`DialogBase.ContentPanel`; and `WayPlot/Views/TeamAdminView.cs:197` keeps Change branch visible and
muted with "Branch management is not available for this workspace." when the feature is off.

| Area | File and line | Finding retained | Reason |
|---|---|---|---|
| Raw colour | `WayPlot/UI/LeafletMapControl.Designer.cs:24` | `Color.FromArgb(235, 240, 244)` | Protected WebView2 host; V6 requires an empty diff. Listed in the raw-colour checklist. |
| Structural colour | `WayPlot/UI/AvatarBadge.cs:39`, `WayPlot/UI/StatTile.cs:17`, `WayPlot/UI/StatusPill.cs:37`, `WayPlot/UI/StatusChip.cs:20`, `WayPlot/Views/PipelineSummaryView.cs:864` | `Color.Transparent` | Owner-drawn control transparency, not a palette value. Listed in the raw-colour checklist. |
| Nested scroll (legacy) | `WayPlot/Views/PipelineView.Designer.cs:97,104,151`, `WayPlot/UI/PipelineColumnControl.Designer.cs:43` | `boardPanel`, `detailLayout`, `timelineList` and `cards` all set `AutoScroll = true` | Legacy `PipelineView` is unreferenced at runtime but V3 forbids deleting or editing it. `PipelineColumnControl` is used only by that legacy view, so changing it would alter legacy-only behavior without a by-eye pass. Owner: visual review pass / later authorized cleanup. |
| AutoScaleMode | `WayPlot/UI/ListScreenLayout.cs:11,111`, `WayPlot/UI/NavSidebar.cs:24,71`, `WayPlot/UI/StateOverlay.cs:19,58` | These code-only UserControls do not set `AutoScaleMode = Dpi` | They use the default `Inherit` from DPI-scaled hosts (`MainShell.cs:80`, `DialogBase.cs:22`) and already convert their own logical sizes with `LogicalToDeviceUnits`. Forcing Dpi here could double-scale without a visual check. Owner: visual review pass. |
| Ampersands | `WayPlot/Views/CommissionsView.cs:48`, `WayPlot/Views/DealsView.cs:53` | Titles contain a single `&` | `IScreenView.Title` is not rendered directly; the shell title label sets `UseMnemonic = false` at `WayPlot/Views/MainShell.cs:193`. Nav buttons also use `UseMnemonic = false` and `TextFormatFlags.NoPrefix`. Owner: visual review pass if the titles are ever bound directly. |
| Ampersand comment | `WayPlot/Views/ParcelMapView.cs:234` | `&` appears in a comment only | The label it describes sets `UseMnemonic = false`. No change needed. |
| Legacy dead code | `WayPlot/Views/PipelineView.cs`, `WayPlot/Views/PipelineView.Designer.cs` | No `PipelineView*.resx` exists; no `new PipelineView`, DI, AppModules, MainShell or test runtime reference exists. `WayPlot.Tests/StaffRolePolicyTests.cs:78-80` requires the file to exist and contain `Roles.` | Keep for now: deleting it would break that test exception. A later authorized cleanup should delete both files together with the test exception and decide whether `IPipelineView`/`PipelinePresenter` are also dead. |

No `PillTabBar`, `ComingNextView`, removed-control lookup or dangling designer control reference was
found. Absolute `Location`/`Size` matches were all Dock/Fill seeds, anchored control sizes, logical
measurement probes or computed positions; none was a real layout violation.

## M10 — Tier B business intelligence

`intelligence` module files: `WayPlot/Views/BusinessIntelligenceView.cs` and `.Designer.cs`,
`WayPlot/Views/BiDrilldownDialog.cs` and `.Designer.cs`, `WayPlot/UI/BiKpiCard.cs`,
`WayPlot/UI/BiChartControl.cs`, `WayPlot/Presenters/BusinessIntelligencePresenter.cs`,
`WayPlot.domain/Services/Intelligence/BiCalculator.cs`, `BusinessIntelligenceService.cs` and
`WayPlot.domain/Contracts/BiContracts.cs`, plus `WayPlot.infrastructure/Repositories/BusinessIntelligenceQueries.cs`.
Six KPI cards, seven charts (line, column, donut, funnel, horizontal bar, stacked column, customer
satisfaction/case activity), one period and one agent filter, and click-through tables. Customer
satisfaction is a full-width, enlarged pie showing case counts by kind with distinct slice colours.
Case data
uses the service-case scope helper; the Agent dashboard excludes complaints naming that Agent, and
Branch Manager case details carry summaries only. Tier B only; Tier A hides it and an Agent is
limited to the My performance variant while Admins and Branch Managers see their permitted
workspace scopes. Visual review still deferred (S16).

Drilldown shape: a KPI card or chart category opens `BiDrilldownDialog` with a description and the
records behind it. The service-case table shows a selected case's contact/landowner, summary, details
and resolution in the same dialog (Branch Manager details remain redacted); it does not navigate to a
third screen. Other rows remain non-navigating.

Layout rule (2026-11-27): the card grids reflow from the window width. KPI cards are six across at
>= 1500 px, three by two at the 1100 px minimum and two across below 1000 px; charts are three
columns when wide, two at the minimum and one when narrow. Row heights are recalculated from those
counts and the page scrolls, so no tile, title or axis label is clipped at the minimum window.

Pending-payout rule (2026-11-27): the `pending-commissions` card and its drilldown count
`CommissionStatus.Pending` **and** `CommissionStatus.Approved` rows, for commissions and referral
bonuses alike, which is the same definition as `CommissionPresentation.PendingTooltip` and the
Commissions cards. A Paid row is never counted.

Closed value and conversion rule (2026-11-27, answers OBS-B02): a deal counts as closed when it was
confirmed inside the period, so a deal that was **cancelled** is excluded but one that was later
**defaulted** still counts. The KPI tooltip and the closed-deals drilldown now say so. Reversing the
rule is one filter in `BiCalculator.closedDeals` plus the two descriptions.
