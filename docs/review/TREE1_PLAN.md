# RUN TREE1 — Folder Cleanup Plan (Stage 1, MOVE ONLY)

- **Branch:** `copilot/tree-cleanup` (branched from `copilot/super-admin` at `4b327fe`)
- **Status:** Stage 1 plan only. **Zero files have been moved, renamed, split, or deleted.** Waiting for `CONTINUE`.
- **Baseline before moves (verified on `4b327fe`):**
  - `WayPlot.api`: 0 errors, 0 warnings
  - `WayPlot`: 0 errors, 0 warnings incremental (1 pre-existing `CS0108` warning on clean build in `CampaignAudienceDialog.cs:114`)
  - `WayPlot.Tests`: **1050 passed, 0 failed, 0 skipped**
  - `dotnet ef migrations has-pending-model-changes`: no pending changes on both `MasterDbContext` and `TenantDbContext`
- **Post-SA1 note:** Because Run SA1 was committed on `copilot/super-admin` before creating `copilot/tree-cleanup`, the SA1 files (`AdminPanelController`, `RegistrationsController`, `AdminPanelView`, `AdminPanelDialogs`, `RegisterBusinessDialog`, `ApiPlatformAdminService`, `RegistrationClient`, `PlatformAdminContracts`, `IPlatformUnitOfWork`, `Services/Platform/*`, `MasterPlatformUnitOfWork`, `MasterTenantLoginProvisioner`, `PlatformAdminTests`) are already present in the tree and are integrated cleanly into this plan (making 20 `Api*Service.cs` files + `ApiCall.cs` + `AuthClient.cs` + `RegistrationClient.cs`, and aligning `SuperAdmin/AdminPanel` and `Public/Registration` identically across Views and Controllers).

---

## 0. Hard Rules, Protected Namespaces, and Compiler Exceptions

1. **MOVE ONLY:** No logic changes, no renamed types or methods, no signature changes, no reformatting. Verbatim splits only where explicitly listed in Section 3. Every `.cs` moves via `git mv` with its `.Designer.cs` and `.resx`.
2. **PROTECTED (never edit; namespaces unchanged):**
   - Everything under `WayPlot.infrastructure/Migrations/Master/` and `WayPlot.infrastructure/Migrations/Tenant/` (including both `*ModelSnapshot.cs` files)
   - Every entity class in `WayPlot.domain/Entities/` (files move into module subfolders but **keep `namespace WayPlot.domain.Entities;`**) and `WayPlot.domain/Master/MasterEntities.cs` (**keeps `namespace WayPlot.domain.Master;`**)
   - `WayPlot.infrastructure/Identity/AppUser.cs` (`WayPlot.infrastructure.Identity`)
   - `WayPlot.infrastructure/Data/TenantDbContext.cs` and `WayPlot.infrastructure/Data/MasterDbContext.cs` (`WayPlot.infrastructure.Data`)
3. **C# compiler-required namespace exception (`WayPlot/UI/Theme/`):**
   - `WayPlot/UI/Theme/Theme.cs` declares `public static class Theme`. Because renaming `class Theme` is forbidden, putting it in `namespace WayPlot.UI.Theme;` would cause C# `CS0118` (`'Theme' is a namespace but is used like a type`) in every file under `WayPlot.UI.*` and break every `WayPlot.UI.Theme.*` reference in Designer files.
   - Therefore, the four files moved into `WayPlot/UI/Theme/` (`Theme.cs`, `ButtonKind.cs`, `StatusStyleRegistry.cs`, `ParcelColors.cs`) **keep `namespace WayPlot.UI;`**.
4. **S8 confirmation (`WayPlot/UI/Maps/`):**
   - `UI_MASTER_PROMPT.md` S8 restricts edits to `IParcelMapControl`, `LeafletMapControl*`, and `WayPlot/assets/**`. TREE1 explicitly specifies moving `IParcelMapControl.cs`, `LeafletMapControl.cs`, `LeafletMapControl.Designer.cs`, `MapTileOptions.cs`, and `ParcelMapPresentation.cs` into `WayPlot/UI/Maps/` with namespace `WayPlot.UI.Maps`. No behavior or logic will change, and `WayPlot/assets/**` will not be touched.
5. **Empty role/module folders:**
   - No `Staff/` folder is created in Views, Presenters, or Controllers (no screen/controller is solely `Agent`-only once `Actions` moves to `Shared/Actions`).
   - No empty `Branching/` folder is created (`Branch` is currently managed inside `Admin` / `StaffService` with no standalone screen or service).
6. **Entity file rename (no clash with `Services/Platform`):**
   - `WayPlot.domain/Entities/Platform.cs` contains tenant-database entities `Staff`, `Branch`, `Setting`, and `OutboxEntry`. It moves and renames to **`WayPlot.domain/Entities/Admin/TenantWorkspace.cs`** (keeping `namespace WayPlot.domain.Entities;`), removing the naming clash with `WayPlot.domain/Services/Platform/`.

---

## 1. Complete Move Table

### 1.1 `WayPlot` (Desktop)

#### Shell, Auth, Support, and Root Files
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot/AppModules.cs` | `WayPlot/Shell/AppModules.cs` | `WayPlot.Shell` | Shell registration (`Shell/`) |
| `WayPlot/AppScreenExtensions.cs` | `WayPlot/Shell/AppScreenExtensions.cs` | `WayPlot.Shell` | Shell extension registration (`Shell/`) |
| `WayPlot/PhotoProcessor.cs` | `WayPlot/Support/PhotoProcessor.cs` | `WayPlot.Support` | Non-UI image processing helper (`Support/`) |
| `WayPlot/LoginForm.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Auth/LoginForm.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Auth` | Auth view (`Views/Auth`) |
| `WayPlot/Views/MainShell.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shell/MainShell.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shell` | Shell window (`Views/Shell`) |
| `WayPlot/Presenters/MainShellPresenter.cs` | `WayPlot/Presenters/Shell/MainShellPresenter.cs` | `WayPlot.Presenters.Shell` | Shell presenter (`Presenters/Shell`) |
| `WayPlot/Presenters/StaffRolePolicy.cs` | `WayPlot/Presenters/Shell/StaffRolePolicy.cs` | `WayPlot.Presenters.Shell` | Shell role policy (`Presenters/Shell`) |

#### API Clients (`WayPlot/Api/<Module>/`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot/ApiCall.cs` | `WayPlot/Api/ApiCall.cs` | `WayPlot.Api` | Shared HTTP bearer transport helper |
| `WayPlot/AuthClient.cs` | `WayPlot/Api/Auth/AuthClient.cs` | `WayPlot.Api.Auth` | Auth API client (`Api/Auth`) |
| `WayPlot/ApiContactService.cs` | `WayPlot/Api/DataCollection/ApiContactService.cs` | `WayPlot.Api.DataCollection` | Implements `IContactService` (`Services/DataCollection`) |
| `WayPlot/ApiParcelService.cs` | `WayPlot/Api/DataCollection/ApiParcelService.cs` | `WayPlot.Api.DataCollection` | Implements `IParcelService` (`Services/DataCollection`) |
| `WayPlot/ApiParcelPhotoService.cs` | `WayPlot/Api/DataCollection/ApiParcelPhotoService.cs` | `WayPlot.Api.DataCollection` | Implements `IParcelPhotoService` (`Services/DataCollection`) |
| `WayPlot/ApiLeadService.cs` | `WayPlot/Api/MainTransaction/ApiLeadService.cs` | `WayPlot.Api.MainTransaction` | Implements `ILeadService` (`Services/MainTransaction`) |
| `WayPlot/ApiInteractionService.cs` | `WayPlot/Api/MainTransaction/ApiInteractionService.cs` | `WayPlot.Api.MainTransaction` | Implements `IInteractionService` (`Services/MainTransaction`) |
| `WayPlot/ApiServiceCaseService.cs` | `WayPlot/Api/MainTransaction/ApiServiceCaseService.cs` | `WayPlot.Api.MainTransaction` | Implements `IServiceCaseService` (`Services/MainTransaction`) |
| `WayPlot/ApiDealService.cs` | `WayPlot/Api/DealsPayments/ApiDealService.cs` | `WayPlot.Api.DealsPayments` | Implements `IDealService` (`Services/DealsPayments`) |
| `WayPlot/ApiCommissionService.cs` | `WayPlot/Api/DealsPayments/ApiCommissionService.cs` | `WayPlot.Api.DealsPayments` | Implements `ICommissionService` (`Services/DealsPayments`) |
| `WayPlot/ApiLandownerPayoutService.cs` | `WayPlot/Api/DealsPayments/ApiLandownerPayoutService.cs` | `WayPlot.Api.DealsPayments` | Implements `ILandownerPayoutService` (`Services/DealsPayments`) |
| `WayPlot/ApiDocumentService.cs` | `WayPlot/Api/DealsPayments/ApiDocumentService.cs` | `WayPlot.Api.DealsPayments` | Implements `IDocumentService` (`Services/DealsPayments`) |
| `WayPlot/ApiBusinessIntelligenceService.cs` | `WayPlot/Api/BusinessIntelligence/ApiBusinessIntelligenceService.cs` | `WayPlot.Api.BusinessIntelligence` | Implements `IBusinessIntelligenceService` (`Services/BusinessIntelligence`) |
| `WayPlot/ApiLeadScoringRulesService.cs` | `WayPlot/Api/BusinessIntelligence/ApiLeadScoringRulesService.cs` | `WayPlot.Api.BusinessIntelligence` | Implements `ILeadScoringRulesService` (`Services/BusinessIntelligence`) |
| `WayPlot/ApiActionInboxService.cs` | `WayPlot/Api/Actions/ApiActionInboxService.cs` | `WayPlot.Api.Actions` | Implements `IActionInboxService` (`Services/Actions`) |
| `WayPlot/ApiActionRulesService.cs` | `WayPlot/Api/Actions/ApiActionRulesService.cs` | `WayPlot.Api.Actions` | Implements `IActionRulesService` (`Services/Actions`) |
| `WayPlot/ApiCampaignService.cs` | `WayPlot/Api/Campaigns/ApiCampaignService.cs` | `WayPlot.Api.Campaigns` | Implements `ICampaignService` (`Services/Campaigns`) |
| `WayPlot/ApiMessageService.cs` | `WayPlot/Api/Campaigns/ApiMessageService.cs` | `WayPlot.Api.Campaigns` | Implements `IMessageService` (`Services/Campaigns`) |
| `WayPlot/ApiStaffService.cs` | `WayPlot/Api/Admin/ApiStaffService.cs` | `WayPlot.Api.Admin` | Implements `IStaffService` (`Services/Admin`) |
| `WayPlot/ApiCompanyProfileService.cs` | `WayPlot/Api/Admin/ApiCompanyProfileService.cs` | `WayPlot.Api.Admin` | Implements `ICompanyProfileService` (`Services/Admin`) |
| `WayPlot/ApiPipelineConfigService.cs` | `WayPlot/Api/Admin/ApiPipelineConfigService.cs` | `WayPlot.Api.Admin` | Implements `IPipelineConfigService` (`Services/Admin`) |
| `WayPlot/ApiPlatformAdminService.cs` | `WayPlot/Api/Platform/ApiPlatformAdminService.cs` | `WayPlot.Api.Platform` | Implements `IPlatformAdminService` (`Services/Platform`, SA1) |
| `WayPlot/RegistrationClient.cs` | `WayPlot/Api/Platform/RegistrationClient.cs` | `WayPlot.Api.Platform` | Anonymous registration client for `Platform` (SA1) |

#### Shared UI Subfolders (`WayPlot/UI/*`) — all 69 files classified by reading
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot/UI/AvatarBadge.cs` | `WayPlot/UI/Controls/AvatarBadge.cs` | `WayPlot.UI.Controls` | UI control |
| `WayPlot/UI/BentoGrid.cs` | `WayPlot/UI/Controls/BentoGrid.cs` | `WayPlot.UI.Controls` | UI control |
| `WayPlot/UI/BiChartControl.cs` | `WayPlot/UI/Controls/BiChartControl.cs` | `WayPlot.UI.Controls` | Chart control |
| `WayPlot/UI/BiKpiCard.cs` | `WayPlot/UI/Controls/BiKpiCard.cs` | `WayPlot.UI.Controls` | KPI card control |
| `WayPlot/UI/Card.cs` | `WayPlot/UI/Controls/Card.cs` | `WayPlot.UI.Controls` | Card control |
| `WayPlot/UI/DealCardControl.cs` (+ `.Designer.cs`) | `WayPlot/UI/Controls/DealCardControl.cs` (+ `.Designer.cs`) | `WayPlot.UI.Controls` | `*CardControl` |
| `WayPlot/UI/DetailSection.cs` | `WayPlot/UI/Controls/DetailSection.cs` | `WayPlot.UI.Controls` | Detail section control |
| `WayPlot/UI/FlatSplitContainer.cs` | `WayPlot/UI/Controls/FlatSplitContainer.cs` | `WayPlot.UI.Controls` | Split container control |
| `WayPlot/UI/FormSection.cs` | `WayPlot/UI/Controls/FormSection.cs` | `WayPlot.UI.Controls` | Form section control |
| `WayPlot/UI/HeatRankList.cs` | `WayPlot/UI/Controls/HeatRankList.cs` | `WayPlot.UI.Controls` | Heat list control |
| `WayPlot/UI/InquiryHeatMap.cs` | `WayPlot/UI/Controls/InquiryHeatMap.cs` | `WayPlot.UI.Controls` | Heat map control |
| `WayPlot/UI/LeadCardControl.cs` (+ `.Designer.cs`) | `WayPlot/UI/Controls/LeadCardControl.cs` (+ `.Designer.cs`) | `WayPlot.UI.Controls` | `*CardControl` |
| `WayPlot/UI/MoneyBarControl.cs` (+ `.Designer.cs`) | `WayPlot/UI/Controls/MoneyBarControl.cs` (+ `.Designer.cs`) | `WayPlot.UI.Controls` | Money bar control |
| `WayPlot/UI/NavSidebar.cs` | `WayPlot/UI/Controls/NavSidebar.cs` | `WayPlot.UI.Controls` | Nav sidebar control |
| `WayPlot/UI/ParcelPickerControl.cs` (+ `.Designer.cs`) | `WayPlot/UI/Controls/ParcelPickerControl.cs` (+ `.Designer.cs`) | `WayPlot.UI.Controls` | Parcel picker control |
| `WayPlot/UI/PipelineColumnControl.cs` (+ `.Designer.cs`) | `WayPlot/UI/Controls/PipelineColumnControl.cs` (+ `.Designer.cs`) | `WayPlot.UI.Controls` | `*ColumnControl` |
| `WayPlot/UI/RecipientCardControl.cs` | `WayPlot/UI/Controls/RecipientCardControl.cs` | `WayPlot.UI.Controls` | `*CardControl` |
| `WayPlot/UI/ReminderBell.cs` | `WayPlot/UI/Controls/ReminderBell.cs` | `WayPlot.UI.Controls` | Reminder bell control |
| `WayPlot/UI/ReminderPopup.cs` | `WayPlot/UI/Controls/ReminderPopup.cs` | `WayPlot.UI.Controls` | Reminder popup control |
| `WayPlot/UI/RoundedPanel.cs` | `WayPlot/UI/Controls/RoundedPanel.cs` | `WayPlot.UI.Controls` | Panel control |
| `WayPlot/UI/StatTile.cs` | `WayPlot/UI/Controls/StatTile.cs` | `WayPlot.UI.Controls` | Tile control |
| `WayPlot/UI/StatusChip.cs` | `WayPlot/UI/Controls/StatusChip.cs` | `WayPlot.UI.Controls` | Chip control |
| `WayPlot/UI/StatusPill.cs` | `WayPlot/UI/Controls/StatusPill.cs` | `WayPlot.UI.Controls` | Pill control |
| `WayPlot/UI/StyledButton.cs` | `WayPlot/UI/Controls/StyledButton.cs` | `WayPlot.UI.Controls` | Button control |
| `WayPlot/UI/SummaryTile.cs` | `WayPlot/UI/Controls/SummaryTile.cs` | `WayPlot.UI.Controls` | Tile control |
| `WayPlot/UI/DialogBase.cs` | `WayPlot/UI/Dialogs/DialogBase.cs` | `WayPlot.UI.Dialogs` | Base modal dialog |
| `WayPlot/UI/ConfirmationDialog.cs` | `WayPlot/UI/Dialogs/ConfirmationDialog.cs` | `WayPlot.UI.Dialogs` | Generic confirmation dialog |
| `WayPlot/UI/ReasonDialog.cs` | `WayPlot/UI/Dialogs/ReasonDialog.cs` | `WayPlot.UI.Dialogs` | Generic reason dialog |
| `WayPlot/UI/Theme.cs` | `WayPlot/UI/Theme/Theme.cs` | `WayPlot.UI` *(exception)* | Theme tokens (keeps `WayPlot.UI` to prevent CS0118 `Theme` namespace/type clash) |
| `WayPlot/UI/ButtonKind.cs` | `WayPlot/UI/Theme/ButtonKind.cs` | `WayPlot.UI` *(exception)* | Theme palette enum (paired with `Theme.cs`) |
| `WayPlot/UI/StatusStyleRegistry.cs` | `WayPlot/UI/Theme/StatusStyleRegistry.cs` | `WayPlot.UI` *(exception)* | Theme status registry (paired with `Theme.cs`) |
| `WayPlot/UI/ParcelColors.cs` | `WayPlot/UI/Theme/ParcelColors.cs` | `WayPlot.UI` *(exception)* | Theme parcel color palette (paired with `Theme.cs`) |
| `WayPlot/UI/IParcelMapControl.cs` | `WayPlot/UI/Maps/IParcelMapControl.cs` | `WayPlot.UI.Maps` | Map interface |
| `WayPlot/UI/LeafletMapControl.cs` (+ `.Designer.cs`) | `WayPlot/UI/Maps/LeafletMapControl.cs` (+ `.Designer.cs`) | `WayPlot.UI.Maps` | Map control |
| `WayPlot/UI/MapTileOptions.cs` | `WayPlot/UI/Maps/MapTileOptions.cs` | `WayPlot.UI.Maps` | Map tile configuration |
| `WayPlot/UI/ParcelMapPresentation.cs` | `WayPlot/UI/Maps/ParcelMapPresentation.cs` | `WayPlot.UI.Maps` | Map presentation helpers |
| `WayPlot/UI/CommissionPresentation.cs` | `WayPlot/UI/Presentation/CommissionPresentation.cs` | `WayPlot.UI.Presentation` | Headless presentation |
| `WayPlot/UI/ContactDetailPresentation.cs` | `WayPlot/UI/Presentation/ContactDetailPresentation.cs` | `WayPlot.UI.Presentation` | Headless presentation (see Section 5) |
| `WayPlot/UI/ContactsDetailPresentation.cs` | `WayPlot/UI/Presentation/ContactsDetailPresentation.cs` | `WayPlot.UI.Presentation` | Headless pane width presentation (see Section 5) |
| `WayPlot/UI/ContactsListState.cs` | `WayPlot/UI/Presentation/ContactsListState.cs` | `WayPlot.UI.Presentation` | Screen state |
| `WayPlot/UI/DealActionPresentation.cs` | `WayPlot/UI/Presentation/DealActionPresentation.cs` | `WayPlot.UI.Presentation` | Headless presentation |
| `WayPlot/UI/LeadStagePresentation.cs` | `WayPlot/UI/Presentation/LeadStagePresentation.cs` | `WayPlot.UI.Presentation` | Headless presentation |
| `WayPlot/UI/PipelineSummaryPresentation.cs` | `WayPlot/UI/Presentation/PipelineSummaryPresentation.cs` | `WayPlot.UI.Presentation` | Headless presentation |
| `WayPlot/UI/PipelineSummaryState.cs` | `WayPlot/UI/Presentation/PipelineSummaryState.cs` | `WayPlot.UI.Presentation` | Screen state |
| `WayPlot/UI/ReminderText.cs` | `WayPlot/UI/Presentation/ReminderText.cs` | `WayPlot.UI.Presentation` | Headless reminder copy |
| `WayPlot/UI/FilterCardLayout.cs` | `WayPlot/UI/Layout/FilterCardLayout.cs` | `WayPlot.UI.Layout` | Filter card layout |
| `WayPlot/UI/ListScreenLayout.cs` | `WayPlot/UI/Layout/ListScreenLayout.cs` | `WayPlot.UI.Layout` | List screen layout |
| `WayPlot/UI/OrderedSlotPanel.cs` | `WayPlot/UI/Layout/OrderedSlotPanel.cs` | `WayPlot.UI.Layout` | Ordered slot panel |
| `WayPlot/UI/StateOverlay.cs` | `WayPlot/UI/Layout/StateOverlay.cs` | `WayPlot.UI.Layout` | Loading/Empty/Error overlay |
| `WayPlot/UI/FieldRow.cs` | `WayPlot/UI/Forms/FieldRow.cs` | `WayPlot.UI.Forms` | Form field row |
| `WayPlot/UI/FormHelpers.cs` | `WayPlot/UI/Forms/FormHelpers.cs` | `WayPlot.UI.Forms` | Button availability & enum display helpers |
| `WayPlot/UI/ValidationRules.cs` | `WayPlot/UI/Forms/ValidationRules.cs` | `WayPlot.UI.Forms` | Form validation rules |
| `WayPlot/UI/AccessRequirement.cs` | `WayPlot/UI/Access/AccessRequirement.cs` | `WayPlot.UI.Access` | Module/slot access requirement |
| `WayPlot/UI/AppModuleDescriptor.cs` | `WayPlot/UI/Access/AppModuleDescriptor.cs` | `WayPlot.UI.Access` | Module descriptor & `NavSection` |
| `WayPlot/UI/ModuleAccess.cs` | `WayPlot/UI/Access/ModuleAccess.cs` | `WayPlot.UI.Access` | Single visibility gate |
| `WayPlot/UI/ScreenExtensionContribution.cs` | `WayPlot/UI/Access/ScreenExtensionContribution.cs` | `WayPlot.UI.Access` | Extension contribution types |
| `WayPlot/UI/ScreenExtensions.cs` | `WayPlot/UI/Access/ScreenExtensions.cs` | `WayPlot.UI.Access` | Extension registry |
| `WayPlot/UI/SlotKeys.cs` | `WayPlot/UI/Access/SlotKeys.cs` | `WayPlot.UI.Access` | Hosted slot key constants |
| `WayPlot/UI/AppLog.cs` | `WayPlot/UI/Infrastructure/AppLog.cs` | `WayPlot.UI.Infrastructure` | Desktop file logger |
| `WayPlot/UI/AsyncUiEvent.cs` | `WayPlot/UI/Infrastructure/AsyncUiEvent.cs` | `WayPlot.UI.Infrastructure` | Async UI boundary guard |
| `WayPlot/UI/DocumentTempFiles.cs` | `WayPlot/UI/Infrastructure/DocumentTempFiles.cs` | `WayPlot.UI.Infrastructure` | Temp document cleanup |
| `WayPlot/UI/IScreenView.cs` | `WayPlot/UI/Infrastructure/IScreenView.cs` | `WayPlot.UI.Infrastructure` | Screen state contract |
| `WayPlot/UI/MenuLifetime.cs` | `WayPlot/UI/Infrastructure/MenuLifetime.cs` | `WayPlot.UI.Infrastructure` | Context menu lifetime helper |

#### Presenters (`WayPlot/Presenters/<Role>/<Module>/`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot/Presenters/Admin/AdminReview/AdminReviewPresenter.cs` | `WayPlot/Presenters/Admin/Admin/AdminReviewPresenter.cs` | `WayPlot.Presenters.Admin.Admin` | `review` is `TenantAdmin`-only -> `Admin/Admin` |
| `WayPlot/Presenters/Admin/Team/TeamAdminPresenter.cs` | `WayPlot/Presenters/Admin/Admin/TeamAdminPresenter.cs` | `WayPlot.Presenters.Admin.Admin` | `team` is `TenantAdmin`-only -> `Admin/Admin` |
| `WayPlot/Presenters/Shared/Contacts/ContactsPresenter.cs` | `WayPlot/Presenters/Shared/DataCollection/ContactsPresenter.cs` | `WayPlot.Presenters.Shared.DataCollection` | 3 roles; `DataCollection` module |
| `WayPlot/Presenters/Shared/Parcels/ParcelGeoJsonBuilder.cs` | `WayPlot/Presenters/Shared/DataCollection/ParcelGeoJsonBuilder.cs` | `WayPlot.Presenters.Shared.DataCollection` | Parcel map helper; `DataCollection` module |
| `WayPlot/Presenters/Shared/Parcels/ParcelMapPresenter.cs` | `WayPlot/Presenters/Shared/DataCollection/ParcelMapPresenter.cs` | `WayPlot.Presenters.Shared.DataCollection` | 3 roles; `DataCollection` module |
| `WayPlot/Presenters/Shared/Pipeline/PipelinePresenter.cs` | `WayPlot/Presenters/Shared/MainTransaction/PipelinePresenter.cs` | `WayPlot.Presenters.Shared.MainTransaction` | Legacy pipeline presenter; `MainTransaction` module |
| `WayPlot/Presenters/Shared/Pipeline/PipelineSummaryPresenter.cs` | `WayPlot/Presenters/Shared/MainTransaction/PipelineSummaryPresenter.cs` | `WayPlot.Presenters.Shared.MainTransaction` | 3 roles; `MainTransaction` module |
| `WayPlot/Presenters/Shared/Deals/DealsPresenter.cs` | `WayPlot/Presenters/Shared/DealsPayments/DealsPresenter.cs` | `WayPlot.Presenters.Shared.DealsPayments` | 2 roles (`TenantAdmin, BranchManager`); `DealsPayments` module |
| `WayPlot/Presenters/Shared/Commissions/CommissionsPresenter.cs` | `WayPlot/Presenters/Shared/DealsPayments/CommissionsPresenter.cs` | `WayPlot.Presenters.Shared.DealsPayments` | 3 roles; `DealsPayments` module |
| `WayPlot/Presenters/Admin/BusinessIntelligence/BusinessIntelligencePresenter.cs` | `WayPlot/Presenters/Shared/BusinessIntelligence/BusinessIntelligencePresenter.cs` | `WayPlot.Presenters.Shared.BusinessIntelligence` | Used by `intelligence` (2 roles) & `my-performance` (`Agent`) -> `Shared` |
| `WayPlot/Presenters/Staff/ActionInbox/ActionInboxPresenter.cs` | `WayPlot/Presenters/Shared/Actions/ActionInboxPresenter.cs` | `WayPlot.Presenters.Shared.Actions` | 3 roles in `AppModules.cs`; module name `Actions` (eliminates empty `Staff/`) |
| `WayPlot/Presenters/Admin/Campaigns/CampaignsPresenter.cs` | `WayPlot/Presenters/Shared/Campaigns/CampaignsPresenter.cs` | `WayPlot.Presenters.Shared.Campaigns` | 3 roles in `AppModules.cs` -> `Shared/Campaigns` |
| `WayPlot/Presenters/Admin/Campaigns/CampaignsScreenState.cs` | `WayPlot/Presenters/Shared/Campaigns/CampaignsScreenState.cs` | `WayPlot.Presenters.Shared.Campaigns` | Paired with `CampaignsPresenter` |

#### Views & Dialogs (`WayPlot/Views/<Role>/<Module>/`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot/Views/Admin/AdminReview/AdminReviewView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Admin/Admin/AdminReviewView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Admin.Admin` | `review` is `TenantAdmin`-only -> `Admin/Admin` |
| `WayPlot/Views/Admin/Team/TeamAdminView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Admin/Admin/TeamAdminView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Admin.Admin` | `team` is `TenantAdmin`-only -> `Admin/Admin` |
| `WayPlot/Views/Admin/Team/StaffAccountDialog.cs` | `WayPlot/Views/Admin/Admin/StaffAccountDialog.cs` | `WayPlot.Views.Admin.Admin` | Opened only by `TeamAdminView` |
| `WayPlot/Views/Shared/Contacts/ContactsView.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/DataCollection/ContactsView.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.DataCollection` | 3 roles; `DataCollection` module |
| `WayPlot/Views/Shared/Contacts/ContactDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/DataCollection/ContactDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.DataCollection` | Opened only by `ContactsView` |
| `WayPlot/Views/Shared/Contacts/ContactImportDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/DataCollection/ContactImportDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.DataCollection` | Opened only by `ContactsView` |
| `WayPlot/Views/Shared/Parcels/ParcelMapView.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/DataCollection/ParcelMapView.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.DataCollection` | 3 roles; `DataCollection` module |
| `WayPlot/Views/Shared/Parcels/ParcelDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DataCollection/ParcelDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DataCollection` | Opened only by `ParcelMapView` |
| `WayPlot/Views/Shared/Parcels/OwnerDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DataCollection/OwnerDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DataCollection` | Opened by `ParcelMapView` & `ParcelDialog` |
| `WayPlot/Views/Shared/Parcels/ChangePriceDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DataCollection/ChangePriceDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DataCollection` | Opened only by `ParcelMapView` |
| `WayPlot/Views/Shared/Parcels/PhotoViewerDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DataCollection/PhotoViewerDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DataCollection` | Opened only by `ParcelMapView` |
| `WayPlot/Views/Shared/Common/ReassignDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DataCollection/ReassignDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DataCollection` | Parcel-only (`ReassignParcelRequest`), opened only by `ParcelMapView` |
| `WayPlot/Views/Shared/Pipeline/PipelineSummaryView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/PipelineSummaryView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | 3 roles; `MainTransaction` module |
| `WayPlot/Views/Shared/Pipeline/PipelineView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/PipelineView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Legacy pipeline view; `MainTransaction` module |
| `WayPlot/Views/Shared/Pipeline/PipelineStagesDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/PipelineStagesDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Opened by `PipelineSummaryView` & `PipelineView` |
| `WayPlot/Views/Admin/Actions/LeadScoringRulesDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/LeadScoringRulesDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Opened only by `PipelineSummaryView` (not `ActionsView`) |
| `WayPlot/Views/Shared/Leads/AddLeadDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/AddLeadDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Lead workflow dialog (`MainTransaction`) |
| `WayPlot/Views/Shared/Leads/AttachLeadDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/MainTransaction/AttachLeadDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.MainTransaction` | Lead workflow dialog (`MainTransaction`) |
| `WayPlot/Views/Shared/Leads/LeadFileDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/LeadFileDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Lead file dialog (`MainTransaction`) |
| `WayPlot/Views/Shared/Leads/MoveStageDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/MoveStageDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Pipeline stage move dialog (`MainTransaction`) |
| `WayPlot/Views/Shared/Leads/SwitchLotDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/SwitchLotDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | Lead lot-switch dialog (`MainTransaction`) |
| `WayPlot/Views/Shared/Contacts/LogInteractionDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/MainTransaction/LogInteractionDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.MainTransaction` | Opened only by `LeadFileDialog` & `PipelineView` (`MainTransaction`) |
| `WayPlot/Views/Shared/ServiceCases/ServiceCaseDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/MainTransaction/ServiceCaseDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.MainTransaction` | ServiceCase dialog (`MainTransaction`) |
| `WayPlot/Views/Shared/Deals/DealsView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/DealsView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | 2 roles; `DealsPayments` module |
| `WayPlot/Views/Shared/Deals/ConfirmClosedDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/ConfirmClosedDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Deal confirmation dialog (`DealsPayments`) |
| `WayPlot/Views/Shared/Deals/CreateDealDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/CreateDealDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Deal request dialog (`DealsPayments`) |
| `WayPlot/Views/Shared/Deals/RecordPaymentDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/RecordPaymentDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Payment recording dialog (`DealsPayments`) |
| `WayPlot/Views/Shared/Deals/ReturnPaymentDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/ReturnPaymentDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Payment return dialog (`DealsPayments`) |
| `WayPlot/Views/Shared/Deals/TerminateDealDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/TerminateDealDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Deal termination dialog (`DealsPayments`) |
| `WayPlot/Views/Shared/Deals/LandownerPayoutsDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/LandownerPayoutsDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Opened only by `DealsView` |
| `WayPlot/Views/Shared/Deals/RecordLandownerPayoutDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/RecordLandownerPayoutDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Opened only by `LandownerPayoutsDialog` |
| `WayPlot/Views/Shared/Commissions/CommissionsView.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/DealsPayments/CommissionsView.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.DealsPayments` | 3 roles; `DealsPayments` module |
| `WayPlot/Views/Admin/Commissions/CommissionRulesDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/DealsPayments/CommissionRulesDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.DealsPayments` | Opened only by `CommissionsView` |
| `WayPlot/Views/Admin/BusinessIntelligence/BusinessIntelligenceView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/BusinessIntelligence/BusinessIntelligenceView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.BusinessIntelligence` | Shared across `TenantAdmin`, `BranchManager`, and `Agent` |
| `WayPlot/Views/Admin/BusinessIntelligence/BiChartDetailDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/BusinessIntelligence/BiChartDetailDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.BusinessIntelligence` | Opened only by `BusinessIntelligenceView` |
| `WayPlot/Views/Admin/BusinessIntelligence/BiDrilldownDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/BusinessIntelligence/BiDrilldownDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.BusinessIntelligence` | Opened only by `BusinessIntelligenceView` |
| `WayPlot/Views/Admin/Actions/ActionsView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/Actions/ActionsView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.Actions` | 3 roles in `AppModules.cs` -> `Shared/Actions` |
| `WayPlot/Views/Admin/Actions/ActionRulesDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot/Views/Shared/Actions/ActionRulesDialog.cs` (+ `.Designer.cs`, `.resx`) | `WayPlot.Views.Shared.Actions` | Opened only by `ActionsView` |
| `WayPlot/Views/Admin/Campaigns/CampaignsView.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/Campaigns/CampaignsView.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.Campaigns` | 3 roles in `AppModules.cs` -> `Shared/Campaigns` |
| `WayPlot/Views/Admin/Campaigns/CampaignDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/Campaigns/CampaignDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.Campaigns` | Opened only by `CampaignsView` |
| `WayPlot/Views/Admin/Campaigns/CampaignAudienceDialog.cs` | `WayPlot/Views/Shared/Campaigns/CampaignAudienceDialog.cs` | `WayPlot.Views.Shared.Campaigns` | Opened only by `CampaignsView` |
| `WayPlot/Views/Admin/Campaigns/CampaignDeletionDialog.cs` | `WayPlot/Views/Shared/Campaigns/CampaignDeletionDialog.cs` | `WayPlot.Views.Shared.Campaigns` | Opened only by `CampaignsView` |
| `WayPlot/Views/Admin/Company/CompanyProfileDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/Common/CompanyProfileDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Shared.Common` | Cross-module: opened by `TeamAdminView`, `CommissionsView`, and `AccountDialog` |
| `WayPlot/Views/Shared/Common/AccountDialog.cs` | `WayPlot/Views/Shared/Common/AccountDialog.cs` *(namespace update only)* | `WayPlot.Views.Shared.Common` | Cross-module top-bar dialog (currently `WayPlot.Views`) |
| `WayPlot/Views/Shared/Common/DocumentsDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Shared/Common/DocumentsDialog.cs` (+ `.Designer.cs`) *(namespace update only)* | `WayPlot.Views.Shared.Common` | Cross-module: opened by `ContactsView`, `ParcelMapView`, `DealsView` |
| `WayPlot/Views/Public/RegisterBusinessDialog.cs` (+ `.Designer.cs`) | `WayPlot/Views/Public/Registration/RegisterBusinessDialog.cs` (+ `.Designer.cs`) | `WayPlot.Views.Public.Registration` | Matches `Controllers/Public/Registration` (SA1) |
| `WayPlot/Views/SuperAdmin/AdminPanelView.cs` (+ `.Designer.cs`) | `WayPlot/Views/SuperAdmin/AdminPanel/AdminPanelView.cs` (+ `.Designer.cs`) | `WayPlot.Views.SuperAdmin.AdminPanel` | Matches `Controllers/SuperAdmin/AdminPanel` (SA1) |
| `WayPlot/Views/SuperAdmin/AdminPanelDialogs.cs` | `WayPlot/Views/SuperAdmin/AdminPanel/AdminPanelDialogs.cs` | `WayPlot.Views.SuperAdmin.AdminPanel` | Opened only by `AdminPanelView` (SA1) |

---

### 1.2 `WayPlot.api`

| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot.api/Controllers/AuthController.cs` | `WayPlot.api/Controllers/Public/Auth/AuthController.cs` | `WayPlot.api.Controllers.Public.Auth` | Target rule: `AuthController` -> `Controllers/Public/Auth` |
| `WayPlot.api/Controllers/Admin/Payouts/LandownerPayoutsController.cs` | `WayPlot.api/Controllers/Admin/DealsPayments/LandownerPayoutsController.cs` | `WayPlot.api.Controllers.Admin.DealsPayments` | `TenantAdmin`-only (`RequireLandownerPayoutAccess`); module `DealsPayments` |
| `WayPlot.api/Controllers/Admin/Pipeline/PipelineConfigController.cs` | `WayPlot.api/Controllers/Admin/MainTransaction/PipelineConfigController.cs` | `WayPlot.api.Controllers.Admin.MainTransaction` | `TenantAdmin`-only; configures pipeline & scoring for `MainTransaction` |
| `WayPlot.api/Controllers/Admin/Team/StaffController.cs` | `WayPlot.api/Controllers/Shared/Admin/StaffController.cs` | `WayPlot.api.Controllers.Shared.Admin` | `ListStaffAsync` allows `TenantAdmin` & `BranchManager` (2 roles -> `Shared`); module `Admin` |
| `WayPlot.api/Controllers/Shared/CompanyProfile/CompanyProfileController.cs` | `WayPlot.api/Controllers/Shared/Admin/CompanyProfileController.cs` | `WayPlot.api.Controllers.Shared.Admin` | 3 roles read letterhead; module `Admin` (`Services/Admin`) |
| `WayPlot.api/Controllers/Shared/ContactsController.cs` | `WayPlot.api/Controllers/Shared/DataCollection/ContactsController.cs` | `WayPlot.api.Controllers.Shared.DataCollection` | 3 roles; move into `DataCollection` module folder |
| `WayPlot.api/Controllers/Shared/ParcelsController.cs` | `WayPlot.api/Controllers/Shared/DataCollection/ParcelsController.cs` | `WayPlot.api.Controllers.Shared.DataCollection` | 3 roles; move into `DataCollection` module folder |
| `WayPlot.api/Controllers/Shared/Parcels/ParcelPhotosController.cs` | `WayPlot.api/Controllers/Shared/DataCollection/ParcelPhotosController.cs` | `WayPlot.api.Controllers.Shared.DataCollection` | 3 roles; `DataCollection` module |
| `WayPlot.api/Controllers/Shared/Leads/LeadsController.cs` | `WayPlot.api/Controllers/Shared/MainTransaction/LeadsController.cs` | `WayPlot.api.Controllers.Shared.MainTransaction` | 3 roles; `MainTransaction` module |
| `WayPlot.api/Controllers/Shared/Interactions/InteractionsController.cs` | `WayPlot.api/Controllers/Shared/MainTransaction/InteractionsController.cs` | `WayPlot.api.Controllers.Shared.MainTransaction` | 3 roles; `MainTransaction` module |
| `WayPlot.api/Controllers/Shared/ServiceCases/ServiceCasesController.cs` | `WayPlot.api/Controllers/Shared/MainTransaction/ServiceCasesController.cs` | `WayPlot.api.Controllers.Shared.MainTransaction` | 3 roles; `MainTransaction` module |
| `WayPlot.api/Controllers/Shared/Deals/DealsController.cs` | `WayPlot.api/Controllers/Shared/DealsPayments/DealsController.cs` | `WayPlot.api.Controllers.Shared.DealsPayments` | 3 roles; `DealsPayments` module |
| `WayPlot.api/Controllers/Shared/Commissions/CommissionsController.cs` | `WayPlot.api/Controllers/Shared/DealsPayments/CommissionsController.cs` | `WayPlot.api.Controllers.Shared.DealsPayments` | 3 roles; `DealsPayments` module |
| `WayPlot.api/Controllers/Shared/Documents/DocumentsController.cs` | `WayPlot.api/Controllers/Shared/DealsPayments/DocumentsController.cs` | `WayPlot.api.Controllers.Shared.DealsPayments` | 3 roles; `DealsPayments` module (`DocumentService` in `DealsPayments`) |
| `WayPlot.api/Controllers/Staff/ActionInbox/ActionsController.cs` | `WayPlot.api/Controllers/Shared/Actions/ActionsController.cs` | `WayPlot.api.Controllers.Shared.Actions` | 3 roles (`TenantRoles`); module `Actions` (eliminates empty `Staff/`) |
| *(Unchanged path)* `WayPlot.api/Controllers/Shared/BusinessIntelligence/BusinessIntelligenceController.cs` | Same | `WayPlot.api.Controllers.Shared.BusinessIntelligence` | Already matches target |
| *(Unchanged path)* `WayPlot.api/Controllers/Shared/Campaigns/CampaignsController.cs` | Same | `WayPlot.api.Controllers.Shared.Campaigns` | Already matches target |
| *(Unchanged path)* `WayPlot.api/Controllers/Public/Registration/RegistrationsController.cs` | Same | `WayPlot.api.Controllers.Public.Registration` | Already matches target (SA1) |
| *(Unchanged path)* `WayPlot.api/Controllers/SuperAdmin/AdminPanel/AdminPanelController.cs` | Same | `WayPlot.api.Controllers.SuperAdmin.AdminPanel` | Already matches target (SA1) |

---

### 1.3 `WayPlot.domain`

#### Common (`Common/Exceptions`, `Common/Security`, `Common/Diagnostics`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot.domain/Common/ActiveDealConflictException.cs` | `WayPlot.domain/Common/Exceptions/ActiveDealConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/CampaignConcurrencyConflictException.cs` | `WayPlot.domain/Common/Exceptions/CampaignConcurrencyConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/ContactDuplicateConflictException.cs` | `WayPlot.domain/Common/Exceptions/ContactDuplicateConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/DealLifecycleConcurrencyConflictException.cs` | `WayPlot.domain/Common/Exceptions/DealLifecycleConcurrencyConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/DocumentConcurrencyConflictException.cs` | `WayPlot.domain/Common/Exceptions/DocumentConcurrencyConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/ParcelConcurrencyConflictException.cs` | `WayPlot.domain/Common/Exceptions/ParcelConcurrencyConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/ParcelLabelConflictException.cs` | `WayPlot.domain/Common/Exceptions/ParcelLabelConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/ReceiptNumberConflictException.cs` | `WayPlot.domain/Common/Exceptions/ReceiptNumberConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/ServiceCaseConcurrencyConflictException.cs` | `WayPlot.domain/Common/Exceptions/ServiceCaseConcurrencyConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` |
| `WayPlot.domain/Common/SettingConcurrencyConflictException.cs` | `WayPlot.domain/Common/Exceptions/SettingConcurrencyConflictException.cs` | `WayPlot.domain.Common.Exceptions` | `*Exception.cs` (declares both Setting & Staff concurrency exceptions) |
| `WayPlot.domain/Common/Roles.cs` | `WayPlot.domain/Common/Security/Roles.cs` | `WayPlot.domain.Common.Security` | Security constants |
| `WayPlot.domain/Common/TenantReadOnlyPolicy.cs` | `WayPlot.domain/Common/Security/TenantReadOnlyPolicy.cs` | `WayPlot.domain.Common.Security` | Security policy |
| `WayPlot.domain/Services/DataCollection/TenantAccessPolicy.cs` | `WayPlot.domain/Common/Security/TenantAccessPolicy.cs` | `WayPlot.domain.Common.Security` | Security policy (moved out of `Services/DataCollection`) |
| `WayPlot.domain/Common/SensitiveValueRedactor.cs` | `WayPlot.domain/Common/Diagnostics/SensitiveValueRedactor.cs` | `WayPlot.domain.Common.Diagnostics` | Diagnostics helper |
| `WayPlot.domain/Common/TimingLog.cs` | `WayPlot.domain/Common/Diagnostics/TimingLog.cs` | `WayPlot.domain.Common.Diagnostics` | Diagnostics helper |

#### Services (`WayPlot.domain/Services/<Module>/`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot.domain/Common/ContactDuplicateConflictDetector.cs` | `WayPlot.domain/Services/DataCollection/ContactDuplicateConflictDetector.cs` | `WayPlot.domain.Services.DataCollection` | Target rule: move into `Services/DataCollection` |
| `WayPlot.domain/Services/DataCollection/LeadService.cs` | `WayPlot.domain/Services/MainTransaction/LeadService.cs` | `WayPlot.domain.Services.MainTransaction` | Leads belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/ILeadService.cs` | `WayPlot.domain/Services/MainTransaction/ILeadService.cs` | `WayPlot.domain.Services.MainTransaction` | Leads belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/InteractionService.cs` | `WayPlot.domain/Services/MainTransaction/InteractionService.cs` | `WayPlot.domain.Services.MainTransaction` | Interactions belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/IInteractionService.cs` | `WayPlot.domain/Services/MainTransaction/IInteractionService.cs` | `WayPlot.domain.Services.MainTransaction` | Interactions belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/ServiceCaseService.cs` | `WayPlot.domain/Services/MainTransaction/ServiceCaseService.cs` | `WayPlot.domain.Services.MainTransaction` | ServiceCases belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/IServiceCaseService.cs` | `WayPlot.domain/Services/MainTransaction/IServiceCaseService.cs` | `WayPlot.domain.Services.MainTransaction` | ServiceCases belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/QuickLogPresets.cs` | `WayPlot.domain/Services/MainTransaction/QuickLogPresets.cs` | `WayPlot.domain.Services.MainTransaction` | Quick-log presets belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/ServiceCaseArchiveRules.cs` | `WayPlot.domain/Services/MainTransaction/ServiceCaseArchiveRules.cs` | `WayPlot.domain.Services.MainTransaction` | ServiceCase archive rules belong to `MainTransaction` |
| `WayPlot.domain/Services/DataCollection/DocumentService.cs` | `WayPlot.domain/Services/DealsPayments/DocumentService.cs` | `WayPlot.domain.Services.DealsPayments` | Documents belong to `DealsPayments` |
| `WayPlot.domain/Services/DataCollection/IDocumentService.cs` | `WayPlot.domain/Services/DealsPayments/IDocumentService.cs` | `WayPlot.domain.Services.DealsPayments` | Documents belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/DealService.cs` | `WayPlot.domain/Services/DealsPayments/DealService.cs` | `WayPlot.domain.Services.DealsPayments` | Deals belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/IDealService.cs` | `WayPlot.domain/Services/DealsPayments/IDealService.cs` | `WayPlot.domain.Services.DealsPayments` | Deals belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/DealScheduleBuilder.cs` | `WayPlot.domain/Services/DealsPayments/DealScheduleBuilder.cs` | `WayPlot.domain.Services.DealsPayments` | Schedule builder belongs to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/CommissionService.cs` | `WayPlot.domain/Services/DealsPayments/CommissionService.cs` | `WayPlot.domain.Services.DealsPayments` | Commissions belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/ICommissionService.cs` | `WayPlot.domain/Services/DealsPayments/ICommissionService.cs` | `WayPlot.domain.Services.DealsPayments` | Commissions belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/LandownerPayoutService.cs` | `WayPlot.domain/Services/DealsPayments/LandownerPayoutService.cs` | `WayPlot.domain.Services.DealsPayments` | Landowner payouts belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/ILandownerPayoutService.cs` | `WayPlot.domain/Services/DealsPayments/ILandownerPayoutService.cs` | `WayPlot.domain.Services.DealsPayments` | Landowner payouts belong to `DealsPayments` |
| `WayPlot.domain/Services/MainTransaction/LandownerPayoutRules.cs` | `WayPlot.domain/Services/DealsPayments/LandownerPayoutRules.cs` | `WayPlot.domain.Services.DealsPayments` | Landowner payout rules belong to `DealsPayments` |
| `WayPlot.domain/Services/Intelligence/*` (10 files: `BiCalculator`, `BiRangeRules`, `BiReportCsv`, `BiRowAnalysis`, `BusinessIntelligenceService`, `IBusinessIntelligenceService`, `ILeadScoringRulesService`, `LeadScoring`, `LeadScoringRulesService`, `ParcelRegion`) | `WayPlot.domain/Services/BusinessIntelligence/*` | `WayPlot.domain.Services.BusinessIntelligence` | Rename `Intelligence` to `BusinessIntelligence` |

#### Contracts (`WayPlot.domain/Contracts/<Module>/`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot.domain/Contracts/ApiEnvelope.cs` | `WayPlot.domain/Contracts/Common/ApiEnvelope.cs` | `WayPlot.domain.Contracts.Common` | Target rule: `Common` |
| `WayPlot.domain/Contracts/AuthContracts.cs` | `WayPlot.domain/Contracts/Common/AuthContracts.cs` | `WayPlot.domain.Contracts.Common` | Target rule: `Common` |
| `WayPlot.domain/Contracts/ContactListItem.cs` | `WayPlot.domain/Contracts/DataCollection/ContactListItem.cs` | `WayPlot.domain.Contracts.DataCollection` | Contacts DTO |
| `WayPlot.domain/Contracts/ParcelPhotoApiContracts.cs` | `WayPlot.domain/Contracts/DataCollection/ParcelPhotoApiContracts.cs` | `WayPlot.domain.Contracts.DataCollection` | Parcel photo API DTO |
| `WayPlot.domain/Contracts/LeadApiContracts.cs` | `WayPlot.domain/Contracts/MainTransaction/LeadApiContracts.cs` | `WayPlot.domain.Contracts.MainTransaction` | Lead & ServiceCase API DTOs |
| `WayPlot.domain/Contracts/PipelineStageContracts.cs` | `WayPlot.domain/Contracts/MainTransaction/PipelineStageContracts.cs` | `WayPlot.domain.Contracts.MainTransaction` | Pipeline stage definitions & snapshots |
| `WayPlot.domain/Contracts/DealContracts.cs` | `WayPlot.domain/Contracts/DealsPayments/DealContracts.cs` | `WayPlot.domain.Contracts.DealsPayments` | Deals, payments, payouts, review queue DTOs |
| `WayPlot.domain/Contracts/DealApiContracts.cs` | `WayPlot.domain/Contracts/DealsPayments/DealApiContracts.cs` | `WayPlot.domain.Contracts.DealsPayments` | Deal & payment API request DTOs |
| `WayPlot.domain/Contracts/CommissionContracts.cs` | `WayPlot.domain/Contracts/DealsPayments/CommissionContracts.cs` | `WayPlot.domain.Contracts.DealsPayments` | Commissions & referral DTOs |
| `WayPlot.domain/Contracts/BiContracts.cs` | `WayPlot.domain/Contracts/BusinessIntelligence/BiContracts.cs` | `WayPlot.domain.Contracts.BusinessIntelligence` | BI contracts |
| `WayPlot.domain/Contracts/CampaignContracts.cs` | `WayPlot.domain/Contracts/Campaigns/CampaignContracts.cs` | `WayPlot.domain.Contracts.Campaigns` | Campaign & message DTOs |
| `WayPlot.domain/Contracts/AdminApiContracts.cs` | `WayPlot.domain/Contracts/Admin/AdminApiContracts.cs` | `WayPlot.domain.Contracts.Admin` | Staff API request DTOs |
| `WayPlot.domain/Contracts/CompanyProfileContracts.cs` | `WayPlot.domain/Contracts/Admin/CompanyProfileContracts.cs` | `WayPlot.domain.Contracts.Admin` | Company profile DTOs |
| `WayPlot.domain/Contracts/PlatformAdminContracts.cs` | `WayPlot.domain/Contracts/Platform/PlatformAdminContracts.cs` | `WayPlot.domain.Contracts.Platform` | Platform Admin / SA1 DTOs |
| `WayPlot.domain/Contracts/DataCollectionContracts.cs` | **SPLIT** -> `Contracts/DataCollection/`, `Contracts/DealsPayments/`, `Contracts/MainTransaction/` | Per target folder | Mixed contacts/parcels + documents + leads/interactions (Section 3) |
| `WayPlot.domain/Contracts/FoundationsContracts.cs` | **SPLIT** -> `Contracts/DataCollection/`, `Contracts/MainTransaction/`, `Contracts/DealsPayments/`, `Contracts/Admin/` | Per target folder | Mixed people + pipeline/cases + deal summaries + staff (Section 3) |
| `WayPlot.domain/Contracts/ActionsAndCampaignApiContracts.cs` | **SPLIT** -> `Contracts/Actions/`, `Contracts/Campaigns/` | Per target folder | Mixed actions + campaigns API DTOs (Section 3) |

#### Entities (`WayPlot.domain/Entities/<Module>/`) — **NAMESPACES PROTECTED (`WayPlot.domain.Entities`)**
| Old Path | New Path | Namespace (PROTECTED) | Reason |
| --- | --- | --- | --- |
| `WayPlot.domain/Entities/DataCollection.cs` | `WayPlot.domain/Entities/DataCollection/DataCollection.cs` | `WayPlot.domain.Entities` *(unchanged)* | Module subfolder |
| `WayPlot.domain/Entities/DuplicateInquiry.cs` | `WayPlot.domain/Entities/DataCollection/DuplicateInquiry.cs` | `WayPlot.domain.Entities` *(unchanged)* | Duplicate inquiries belong to `DataCollection` |
| `WayPlot.domain/Entities/MainTransaction.cs` | `WayPlot.domain/Entities/MainTransaction/MainTransaction.cs` | `WayPlot.domain.Entities` *(unchanged)* | Module subfolder |
| `WayPlot.domain/Entities/ServiceCase.cs` | `WayPlot.domain/Entities/MainTransaction/ServiceCase.cs` | `WayPlot.domain.Entities` *(unchanged)* | ServiceCases belong to `MainTransaction` |
| `WayPlot.domain/Entities/DealsPayments.cs` | `WayPlot.domain/Entities/DealsPayments/DealsPayments.cs` | `WayPlot.domain.Entities` *(unchanged)* | Module subfolder |
| `WayPlot.domain/Entities/Campaigns.cs` | `WayPlot.domain/Entities/Campaigns/Campaigns.cs` | `WayPlot.domain.Entities` *(unchanged)* | Module subfolder |
| `WayPlot.domain/Entities/Platform.cs` | `WayPlot.domain/Entities/Admin/TenantWorkspace.cs` | `WayPlot.domain.Entities` *(unchanged)* | Holds tenant `Staff`, `Branch`, `Setting`, `OutboxEntry`; renamed to avoid clashing with `Services/Platform` |

#### Domain Repositories (`WayPlot.domain/Repositories/<Module>/`)
| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot.domain/Repositories/IBusinessIntelligenceQueries.cs` | `WayPlot.domain/Repositories/BusinessIntelligence/IBusinessIntelligenceQueries.cs` | `WayPlot.domain.Repositories.BusinessIntelligence` | BI query contract |
| `WayPlot.domain/Repositories/IPlatformUnitOfWork.cs` | `WayPlot.domain/Repositories/Platform/IPlatformUnitOfWork.cs` | `WayPlot.domain.Repositories.Platform` | Master/Platform repo & UoW interfaces |
| `WayPlot.domain/Repositories/Repositories.cs` | **SPLIT** -> `Repositories/{DataCollection,MainTransaction,DealsPayments,Campaigns,Admin}/` | Per target folder | Split 20 interfaces by module, verbatim (Section 3) |

---

### 1.4 `WayPlot.infrastructure`

| Old Path | New Path | New Namespace | Reason |
| --- | --- | --- | --- |
| `WayPlot.infrastructure/TenantClientExtensions.cs` | `WayPlot.infrastructure/Tenancy/TenantClientExtensions.cs` | `WayPlot.infrastructure.Tenancy` | Next to `TenantApiExtensions.cs` |
| `WayPlot.infrastructure/Repositories/BusinessIntelligenceQueries.cs` | `WayPlot.infrastructure/Repositories/BusinessIntelligence/BusinessIntelligenceQueries.cs` | `WayPlot.infrastructure.Repositories.BusinessIntelligence` | Module subfolder (file kept intact) |
| `WayPlot.infrastructure/Repositories/CampaignRepositories.cs` | `WayPlot.infrastructure/Repositories/Campaigns/CampaignRepositories.cs` | `WayPlot.infrastructure.Repositories.Campaigns` | Module subfolder (file kept intact) |
| `WayPlot.infrastructure/Repositories/EfRepositories.cs` | **SPLIT** -> 18 files in `Repositories/{DataCollection,MainTransaction,DealsPayments,Admin}/` | Per target folder | One file per repository, verbatim (Section 3) |

---

### 1.5 `WayPlot.Tests` (Mirror Domain Modules; Test Class Names Unchanged)

| Target Folder & Namespace | Files Moving In (all 71 test files) |
| --- | --- |
| `WayPlot.Tests/DataCollection/` (`WayPlot.Tests.DataCollection`) | `ApprovedContactVisibilityTests.cs`, `ContactApiContractTests.cs`, `ContactDetailPresentationTests.cs`, `ContactDuplicateConflictDetectorTests.cs`, `ContactsM3Tests.cs`, `ContactsScreenTests.cs`, `ParcelApiContractTests.cs`, `ParcelMapTests.cs`, `ParcelPhotosApiTests.cs` (9) |
| `WayPlot.Tests/MainTransaction/` (`WayPlot.Tests.MainTransaction`) | `ClosedLeadSaleRuleTests.cs`, `Fix2L3Tests.cs`, `Fix2L4Tests.cs`, `InteractionDirectionTests.cs`, `LeadsPipelineInteractionsServiceCasesApiTests.cs`, `PipelineStageConfigurationTests.cs`, `PipelineSummaryTests.cs`, `ServiceCaseTests.cs` (8) |
| `WayPlot.Tests/DealsPayments/` (`WayPlot.Tests.DealsPayments`) | `CommissionPresentationTests.cs`, `CommissionRulesSaveTests.cs`, `CommissionRulesSerializationTests.cs`, `CommissionSlotHostTests.cs`, `CommissionViewTests.cs`, `DealActionPresentationTests.cs`, `DealMoneyRulesTests.cs`, `DealsCommissionsPayoutsDocumentsApiTests.cs`, `DealSlotHostTests.cs`, `DealsM6Tests.cs`, `DealStatusRefreshEventTests.cs`, `DocumentFileRulesTests.cs`, `Fix2L1Tests.cs`, `Fix2L2Tests.cs`, `LandownerPayoutRulesTests.cs` (15) |
| `WayPlot.Tests/BusinessIntelligence/` (`WayPlot.Tests.BusinessIntelligence`) | `BiAnalysisAndRangeTests.cs`, `BiReportCsvTests.cs`, `BiTests.cs`, `BusinessIntelligenceActionsCampaignsApiTests.cs`, `BusinessIntelligenceScopeTests.cs`, `LeadScoringRulesTests.cs`, `LeadScoringTests.cs` (7) |
| `WayPlot.Tests/Actions/` (`WayPlot.Tests.Actions`) | `ActionDismissTests.cs`, `ActionInboxTests.cs`, `ActionRulesTests.cs`, `ReminderBellTests.cs`, `ReminderPopupTests.cs` (5) |
| `WayPlot.Tests/Campaigns/` (`WayPlot.Tests.Campaigns`) | `CampaignOriginTests.cs`, `CampaignsScreenStateTests.cs`, `CampaignsViewLayoutTests.cs`, `CampaignTests.cs`, `MessageLogConstraintTests.cs` (5) |
| `WayPlot.Tests/Admin/` (`WayPlot.Tests.Admin`) | `StaffRolePolicyTests.cs`, `TeamStaffCompanyProfileApiTests.cs`, `TenantFeaturesTests.cs` (3) |
| `WayPlot.Tests/Platform/` (`WayPlot.Tests.Platform`) | `PlatformAdminTests.cs` (1) |
| `WayPlot.Tests/Common/` (`WayPlot.Tests.Common`) | `ApiJsonSetConverterTests.cs`, `Db1InvariantTests.cs`, `SensitiveValueRedactorTests.cs`, `TenantReadOnlyPolicyTests.cs` (4) |
| `WayPlot.Tests/UI/` (`WayPlot.Tests.UI`) | `FieldRowTests.cs`, `Fix1UiTests.cs`, `Fix3UiTests.cs`, `M8DialogTests.cs`, `ModuleAccessTests.cs`, `ScreenExtensionHostTests.cs`, `ScreenExtensionTests.cs`, `ShellExtensionSlotTests.cs`, `ShellM2Tests.cs`, `ShellTestDoubles.cs`, `ShellVisibilityCharacterizationTests.cs`, `StatusStyleRegistryTests.cs`, `StructuralSmokeTests.cs`, `ValidationRulesTests.cs` (14) |

---

## 2. Decisions for Every Known Mismatch (with `AppModules.cs` & Policy Evidence)

| Mismatch | Authority Evidence | Decision |
| --- | --- | --- |
| **BusinessIntelligence** (`Views/Admin`, `Presenters/Admin` vs `Controllers/Shared`) | `AppModules.cs` lines 134–161 register `"intelligence"` for `TenantAdmin, BranchManager` and `"my-performance"` for `Agent`, both using `BusinessIntelligenceView` + `BusinessIntelligencePresenter`. `BusinessIntelligenceController` allows all 3 `TenantRoles`. | **`Shared/BusinessIntelligence`** in Views, Presenters, and Controllers. `BiChartDetailDialog` and `BiDrilldownDialog` (opened only by `BusinessIntelligenceView`) move with it. |
| **Campaigns** (`Views/Admin`, `Presenters/Admin` vs `Controllers/Shared`) | `AppModules.cs` lines 179–190 register `"campaigns"` for `TenantAdmin, BranchManager, Agent` (3 roles). `CampaignsController` allows `TenantRoles`. | **`Shared/Campaigns`** in Views, Presenters, and Controllers. `CampaignDialog`, `CampaignAudienceDialog`, and `CampaignDeletionDialog` move with `CampaignsView`. |
| **Company / CompanyProfile** (`Views/Admin/Company` vs `Controllers/Shared/CompanyProfile`) | `CompanyProfileDialog` is opened by 3 screens across 3 modules (`TeamAdminView`, `CommissionsView`, `AccountDialog`). `CompanyProfileController` allows all 3 `TenantRoles` on `GET` (`TenantAdmin` on `PUT`); domain service is in `Services/Admin/`. | `CompanyProfileDialog.*` -> **`Views/Shared/Common/`** (cross-module dialog). `CompanyProfileController.cs` -> **`Controllers/Shared/Admin/`** (>1 role, `Admin` module). |
| **CommissionRulesDialog vs CommissionsView** (`Views/Admin/Commissions` vs `Views/Shared/Commissions`) | `CommissionRulesDialog` is opened only by `CommissionsView`. `AppModules.cs` lines 116–131 register `"commissions"` for `TenantAdmin, BranchManager, Agent` (3 roles, module `DealsPayments`). | `CommissionRulesDialog.*` moves alongside `CommissionsView.*` into **`Views/Shared/DealsPayments/`** (matching `Presenters/Shared/DealsPayments` and `Controllers/Shared/DealsPayments`). |
| **LandownerPayouts** (`Controllers/Admin/Payouts` vs `Views/Shared/Deals`) | `TenantAccessPolicy.RequireLandownerPayoutAccess` and `LandownerPayoutsController` allow **only** `TenantAdmin` (1 role). `LandownerPayoutsDialog` is opened only by `DealsView` (`Views/Shared/DealsPayments/`, 2 roles), and `RecordLandownerPayoutDialog` only by `LandownerPayoutsDialog`. | `LandownerPayoutsController.cs` -> **`Controllers/Admin/DealsPayments/`** (1 role -> `Admin`, module `DealsPayments`). Both dialogs live with `DealsView` in **`Views/Shared/DealsPayments/`**. |
| **Actions vs ActionInbox** (`Views/Admin/Actions` vs `Presenters/Staff/ActionInbox` vs `Controllers/Staff/ActionInbox`) | `AppModules.cs` lines 164–176 register `"actions"` for `TenantAdmin, BranchManager, Agent` (3 roles). `ActionsController` allows `TenantRoles`. Documentation module name is `Actions`. | Unify to **`Shared/Actions`** in Views, Presenters, and Controllers. `ActionRulesDialog.*` moves with `ActionsView`. `LeadScoringRulesDialog.*` (currently in `Views/Admin/Actions`, opened **only** by `PipelineSummaryView`) moves to **`Views/Shared/MainTransaction/`**. Empty `Staff/` role folder is eliminated. |
| **Views/Shared/Common** (`AccountDialog`, `DocumentsDialog`, `ReassignDialog`) | `AccountDialog` (opened by `MainShell`/`Program.cs`) and `DocumentsDialog` (opened by `ContactsView`, `ParcelMapView`, `DealsView`) are cross-module. Reading `ReassignDialog.cs` shows it is parcel-only (`ReassignParcelRequest`), opened only by `ParcelMapView`. | `AccountDialog` and `DocumentsDialog.*` stay in **`Views/Shared/Common/`**, joined by `CompanyProfileDialog.*`. `ReassignDialog.*` moves to **`Views/Shared/DataCollection/`**. |
| **Team & Review + StaffController + PipelineConfigController** | `AppModules.cs` registers `"team"` and `"review"` for `TenantAdmin` only (1 role). `StaffController.ListStaffAsync` allows `TenantAdmin, BranchManager` (2 roles). `PipelineConfigController` allows `TenantAdmin` only (1 role). | `TeamAdminView`, `TeamAdminPresenter`, `StaffAccountDialog`, `AdminReviewView`, `AdminReviewPresenter` -> **`Admin/Admin/`**. `StaffController` -> **`Controllers/Shared/Admin/`**. `PipelineConfigController` -> **`Controllers/Admin/MainTransaction/`**. |
| **LogInteractionDialog** (currently in `Views/Shared/Contacts`) | Opened only by `LeadFileDialog` and `PipelineView` (`MainTransaction`), never by `ContactsView`. | Moves to **`Views/Shared/MainTransaction/`**. |
| **SuperAdmin/AdminPanel & Public/Registration** (SA1) | `AppModules.cs` registers `"admin-panel"` for `SuperAdmin` only (`WithPlatformOnly()`). `AdminPanelController` is `[Authorize(Roles = Roles.SuperAdmin)]`. `RegistrationsController` is `[AllowAnonymous]`. | Align `Views/SuperAdmin/AdminPanel/` with `Controllers/SuperAdmin/AdminPanel/`, and `Views/Public/Registration/` with `Controllers/Public/Registration/`. |

---

## 3. Planned Verbatim File Splits

Every split copies type declarations **verbatim** (no logic, member, or signature edits; only `namespace` and `using` declarations updated).

### 3.1 `WayPlot.domain/Contracts/DataCollectionContracts.cs` -> 3 files
1. **`WayPlot.domain/Contracts/DataCollection/DataCollectionContracts.cs`** (`WayPlot.domain.Contracts.DataCollection`):
   `CaptureContactRequest`, `UpdateContactRequest`, `CaptureContactResult`, `ImportCsvColumn`, `ContactImportMapping`, `ContactImportRowStatus`, `ContactImportRow`, `ContactImportPreview`, `ContactImportSummary`, `CreateOwnerRequest`, `UpdateOwnerRequest`, `OwnerDto`, `CreateParcelRequest`, `UpdateParcelRequest`, `ChangeParcelPriceRequest`, `ReassignParcelRequest`, `ParcelAgentOption`, `ParcelDto`, `ParcelFilterOption`, `ParcelAssignmentInfo`, `ParcelPhotoLimits`, `ParcelPhotoThumbnailDto`, `ParcelPhotoImageDto`.
2. **`WayPlot.domain/Contracts/DealsPayments/DocumentContracts.cs`** (`WayPlot.domain.Contracts.DealsPayments`):
   `DocumentTargetKind`, `DocumentFileKind`, `AddDealDocumentRequest`, `AddParcelDocumentRequest`, `DocumentListItem`, `DocumentContent`, `DealDocumentAccess`, `DocumentFileRules`.
3. **`WayPlot.domain/Contracts/MainTransaction/LeadAndInteractionContracts.cs`** (`WayPlot.domain.Contracts.MainTransaction`):
   `AttachLeadRequest`, `MoveStageRequest`, `LeadDto`, `LeadListItem`, `LeadFileDto`, `LeadStageHistoryRow`, `LeadInteractionRow`, `LogInteractionRequest`, `InteractionListItem`, `InteractionLogKinds`.

### 3.2 `WayPlot.domain/Contracts/FoundationsContracts.cs` -> 4 files
1. **`WayPlot.domain/Contracts/DataCollection/PeopleContracts.cs`** (`WayPlot.domain.Contracts.DataCollection`):
   `PersonListItem`, `PeopleFilter`, `PeopleListItemDto`, `OwnerPeopleRecord`, `ReassignContactRequest`.
2. **`WayPlot.domain/Contracts/MainTransaction/PipelineAndServiceCaseContracts.cs`** (`WayPlot.domain.Contracts.MainTransaction`):
   `ContactLeadCardDto`, `RecordServiceCaseRequest`, `ServiceCaseListItem`, `PipelineLeadCard`, `PipelineStageColumn`, `PipelineBoard`, `PipelineStageInfo`, `IPipelineStageProvider`, `DefaultPipelineStageProvider`, `PipelineFilter`, `PipelineColumnDto`, `PipelineBoardDto`, `LeadCardDto`, `LeadMoveOption`, `LeadMoveOptionDto`, `TimelineItemKind`, `LeadTimelineItem`, `DealTimelineKind`, `TimelineItemDto`, `ReassignLeadRequest`.
3. **`WayPlot.domain/Contracts/DealsPayments/DealSummaryContracts.cs`** (`WayPlot.domain.Contracts.DealsPayments`):
   `DealScheduleItem`, `DealSummary`, `DealSummaryDto`, `DealPaymentDto`.
4. **`WayPlot.domain/Contracts/Admin/StaffContracts.cs`** (`WayPlot.domain.Contracts.Admin`):
   `ReassignAllRequest`, `ReassignmentSummary`, `StaffListItem`, `BranchListItem`.

### 3.3 `WayPlot.domain/Contracts/ActionsAndCampaignApiContracts.cs` -> 2 files
1. **`WayPlot.domain/Contracts/Actions/ActionApiContracts.cs`** (`WayPlot.domain.Contracts.Actions`):
   `ActionSignatureRequest`.
2. **`WayPlot.domain/Contracts/Campaigns/CampaignApiContracts.cs`** (`WayPlot.domain.Contracts.Campaigns`):
   `CampaignVersionRequest`, `RejectCampaignRequest`.

### 3.4 `WayPlot.domain/Repositories/Repositories.cs` -> 5 module files (20 interfaces)
1. **`WayPlot.domain/Repositories/DataCollection/IDataCollectionRepositories.cs`** (`WayPlot.domain.Repositories.DataCollection`):
   `IOwnerRepository`, `IParcelRepository`, `IParcelPhotoRepository`, `IContactRepository`, `IDuplicateInquiryRepository`.
2. **`WayPlot.domain/Repositories/MainTransaction/IMainTransactionRepositories.cs`** (`WayPlot.domain.Repositories.MainTransaction`):
   `ILeadRepository`, `IInteractionRepository`, `IStageHistoryRepository`, `IServiceCaseRepository`.
3. **`WayPlot.domain/Repositories/DealsPayments/IDealsPaymentsRepositories.cs`** (`WayPlot.domain.Repositories.DealsPayments`):
   `IDealRepository`, `IPaymentRepository`, `ICommissionRepository`, `IReferralBonusRepository`, `ILandownerPayoutRepository`, `IDocumentRepository`.
4. **`WayPlot.domain/Repositories/Campaigns/ICampaignRepositories.cs`** (`WayPlot.domain.Repositories.Campaigns`):
   `ICampaignRepository`, `IMessageLogRepository`.
5. **`WayPlot.domain/Repositories/Admin/IAdminRepositories.cs`** (`WayPlot.domain.Repositories.Admin`):
   `IStaffRepository`, `IBranchRepository`, `ISettingRepository`.

### 3.5 `WayPlot.infrastructure/Repositories/EfRepositories.cs` -> 18 files (one per repository)
- **`WayPlot.infrastructure/Repositories/DataCollection/`** (`WayPlot.infrastructure.Repositories.DataCollection`):
  `OwnerRepository.cs`, `ParcelRepository.cs`, `ParcelPhotoRepository.cs`, `ContactRepository.cs`, `DuplicateInquiryRepository.cs`
- **`WayPlot.infrastructure/Repositories/MainTransaction/`** (`WayPlot.infrastructure.Repositories.MainTransaction`):
  `LeadRepository.cs`, `InteractionRepository.cs`, `StageHistoryRepository.cs`, `ServiceCaseRepository.cs`
- **`WayPlot.infrastructure/Repositories/DealsPayments/`** (`WayPlot.infrastructure.Repositories.DealsPayments`):
  `DealRepository.cs`, `PaymentRepository.cs`, `CommissionRepository.cs`, `ReferralBonusRepository.cs`, `LandownerPayoutRepository.cs`, `DocumentRepository.cs`
- **`WayPlot.infrastructure/Repositories/Admin/`** (`WayPlot.infrastructure.Repositories.Admin`):
  `StaffRepository.cs`, `BranchRepository.cs`, `SettingRepository.cs`

---

## 4. Planned Deletions

| File | Verification Evidence |
| --- | --- |
| `WayPlot/Views/ComingNextView.resx` | Orphaned resource: no matching `ComingNextView.cs` or `.Designer.cs` exists (`ComingNextView.cs` was removed in UI Phase 2 per `docs/UI_INVENTORY.md:204`), and 0 code or `.csproj` references exist. |
| `WayPlot/Views/LeadsView.resx` | Orphaned resource: no matching `LeadsView.cs` or `.Designer.cs` exists, and 0 code or `.csproj` references exist. |

---

## 5. Possible Duplicates Report (Do NOT Merge)

- **`WayPlot/UI/ContactDetailPresentation.cs` vs `WayPlot/UI/ContactsDetailPresentation.cs`:**
  - **Finding:** Despite nearly identical names (`ContactDetailPresentation` vs `ContactsDetailPresentation`), reading both files shows they have **distinct, non-overlapping responsibilities**:
    - `ContactDetailPresentation.cs` (81 lines): builds `MoneyBlockView` rows for Clients and delegates S6 action visibility/state and button kind (`MoneyBlocks`, `ActionState`, `ActionVisibility`, `KindFor`) to `DealActionPresentation`.
    - `ContactsDetailPresentation.cs` (22 lines): owns the Contacts split-pane width settings (`DefaultWidth = 380`, `MinimumDetailLogicalWidth = 330`, `MinimumListLogicalWidth = 420`, `SettingsFileName = "contacts-detail.settings"`, `ClampWidth`).
  - **Action:** Per rule, **do NOT merge them**; both move verbatim into `WayPlot/UI/Presentation/` with namespace `WayPlot.UI.Presentation`.

---

## 6. Deliberate Non-Moves

| Path | Reason |
| --- | --- |
| `WayPlot.infrastructure/Migrations/Master/*` & `WayPlot.infrastructure/Migrations/Tenant/*` (including both `*ModelSnapshot.cs`) | **PROTECTED** — untouched so EF detects zero pending model changes. |
| `WayPlot.infrastructure/Data/MasterDbContext.cs`, `TenantDbContext.cs`, `DesignTimeFactories.cs` | **PROTECTED** (`DbContext` classes) / stays in `Data/`. |
| `WayPlot.infrastructure/Identity/AppUser.cs` | **PROTECTED** — stays in `Identity/`. |
| `WayPlot.infrastructure/Data/Seed/*`, `Events/*`, `Messaging/*`, `Common/SystemClock.cs`, `DependencyInjection.cs`, `Tenancy/*` | Explicitly left where they are per TREE1 rules. |
| `WayPlot.infrastructure/Repositories/TenantUnitOfWork.cs`, `MasterPlatformUnitOfWork.cs` | Root unit-of-work coordinators aggregating the module repositories. |
| `WayPlot.domain/Master/MasterEntities.cs` | **PROTECTED** — entity definitions and `WayPlot.domain.Master` namespace unchanged. |
| `WayPlot.domain/Common/{BaseEntity,Enums,RuleResult,ServiceResult}.cs` | Explicitly kept in `WayPlot.domain/Common/`. |
| `WayPlot.domain/Events/Events.cs`, `Interfaces/{IMessageSender,Interfaces}.cs`, `Repositories/ITenantUnitOfWork.cs` | Already in their target folders. |
| `WayPlot.domain/Services/{Actions,Admin,Campaigns,Platform}/*` and `Services/DataCollection/{Contact*,Parcel*,PhoneNormalizer}.cs` and `Services/MainTransaction/PipelineRules.cs` | Already in their target module folders. |
| `WayPlot/Program.cs`, `appsettings.json`, `WayPlot.csproj`, `WayPlot.slnx`, `WayPlot/assets/**` | Entry point, config, project/solution files, and S8-protected map assets. |
| `WayPlot.api/Program.cs`, `Auth/JwtSetup.cs`, `Tenancy/*`, `Properties/*`, `appsettings*.json`, `WayPlot.api.http` | API host root, auth setup, and tenancy middleware already in place. |

---

## 7. Documentation File-Path Reference Updates (Stage 2)

Our scan found `WayPlot*/*.cs` or `.resx` file-path references in `docs/`. In Stage 2 we will update living architecture/design/UI/test docs where they name moved files (e.g., `docs/DESIGN_CONTRACT.md`, `docs/PROJECT_TREE.md`, `docs/TESTING.md`, `docs/UI_DESIGN_SYSTEM.md`, `docs/UI_EXTENSION_GUIDE.md`, `docs/UI_INVENTORY.md`, `docs/UI_MASTER_PROMPT.md`, `docs/tests/*.md`, `docs/review/REVIEW_*.md`), while noting any intentionally frozen historical logs (`docs/test-results/*`) if left as historical records.

---

## 8. Stage 2 Verification Checklist (After `CONTINUE`)

1. `dotnet build WayPlot\WayPlot.csproj` and `dotnet build WayPlot.api\WayPlot.api.csproj`: 0 errors and no new warnings.
2. `dotnet test WayPlot.Tests\WayPlot.Tests.csproj`: pass count must equal **1050** (0 failed, 0 skipped).
3. `dotnet ef migrations has-pending-model-changes` for BOTH `TenantDbContext` and `MasterDbContext`: both report no changes.
4. `git diff --stat -- "**/Migrations/**"` prints nothing.
5. `git diff --stat -M` shows renames (not delete/add pairs) for moved files.
6. Every remaining `.resx` (10 files) links cleanly to its form/dialog (verified by build and `StructuralSmokeTests`).
7. Nothing committed, pushed, merged, or staged.
