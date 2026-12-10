# WayPlot — project tree and layer map

Multi-tenant desktop CRM for land and real estate businesses, on .NET 10. Staff sign in; customers
and landowners are records and never log in. The desktop app can talk to the database directly or
through `WayPlot.api`.

This file lists every file Git tracks, grouped by folder. `bin/`, `obj/` and other generated files are
not tracked and are not shown.

## The four projects

| Project | Kind | What lives here |
| --- | --- | --- |
| `WayPlot.domain` | class library | Entities, contracts, service rules, repository interfaces, pure helpers (scoring, schedules, audience, BI calculator). No UI, no database code. |
| `WayPlot.infrastructure` | class library | EF Core `TenantDbContext` and `MasterDbContext`, repositories, migrations, seeding, the tenant migrator, and the API-backed service implementations. |
| `WayPlot.api` | ASP.NET Core | Thin controllers per area (`api/v1/...`), JWT auth, request-scoped tenant session, `ServiceResult` envelope. |
| `WayPlot` | WinForms | Shell, screens, dialog boxes, presenters, the shared design system, and the API clients. |
| `WayPlot.Tests` | xUnit | Headless tests for rules, layouts and API mapping. |

## How one request flows

WinForms screen → presenter → `I<Area>Service`
(`WayPlot.domain/Services/<Area>/`) → unit of work (`ExecuteInTransactionAsync`, Version token) →
EF repositories → tenant database.

When the API is switched on for an area, the same interface is implemented in `WayPlot/Api*Service.cs`
and calls Go to `WayPlot.api/Controllers/<Area>/`, which calls the same domain service in-process.

## Where the rules live

- Role and scope checks: `TenantAccessPolicy` (used by every service, never by a view).
- Service results: `ServiceResult<T>` with `Ok`, `Message`, `Value`.
- Business rules: `WayPlot.domain/Services/**` only.
- Presentation decisions (which button, which reason): `WayPlot/Presenters/**`, for example
  `CampaignsScreenState`.
- Shared UI tokens and controls: `WayPlot/UI/**`.
- Contract text: `docs/DESIGN_CONTRACT.md`.

## Folder map

| Folder | Purpose |
| --- | --- |
| `WayPlot.domain/Common` | `BaseEntity`, enums, clock, result types. |
| `WayPlot.domain/Contracts` | DTOs and request records per area. |
| `WayPlot.domain/Entities` | Tables as classes. |
| `WayPlot.domain/Services` | One folder per area: Contacts, Deals, Campaigns, Intelligence, and so on. |
| `WayPlot.domain/Repositories` | Interfaces the unit of work exposes. |
| `WayPlot.infrastructure/Data` | DbContexts, model configuration, design-time factories, seed data. |
| `WayPlot.infrastructure/Migrations` | Master and tenant migrations. Tenant migrations are applied by `TenantMigrator`. |
| `WayPlot.infrastructure/Repositories` | EF implementations of the repository interfaces. |
| `WayPlot.infrastructure/Tenancy` | Tenant resolution, connection, migration, API service shims. |
| `WayPlot.api/Controllers` | One folder per area, grouped by tenant tier. |
| `WayPlot/Views` | Screens and dialogs, with their designer files. |
| `WayPlot/Presenters` | Screen logic that must not sit in a view. |
| `WayPlot/UI` | Theme, controls, helpers shared by every screen. |
| `WayPlot.Tests` | Tests, named after the rule or screen they cover. |
| `docs` | Contract, design system, reviews, checklists and SQL scripts. |
| `docs/tests` | One checklist per run. |
| `docs/sql` | Idempotent scripts for schema changes and data checks. |

## File tree

+-- .github/
|   \-- copilot-instructions.md
+-- docs/
|   +-- review/
|   |   +-- REVIEW_3NF.md
|   |   +-- REVIEW_ACCESS.md
|   |   +-- REVIEW_API_STATUS.md
|   |   +-- REVIEW_DATA_AND_STARTUP.md
|   |   +-- REVIEW_MONEY.md
|   |   +-- REVIEW_SPEC_CONFORMANCE.md
|   |   \-- REVIEW_UI_RUNTIME.md
|   +-- sql/
|   |   +-- l1_checks.sql
|   |   +-- l2_checks.sql
|   |   +-- phase4.sql
|   |   +-- phase4c_promotions.sql
|   |   +-- run_a_checks.sql
|   |   +-- run_a_staff_fk_script.sql
|   |   +-- s1_email_checks.sql
|   |   \-- service_cases.sql
|   +-- tests/
|   |   +-- AD1.md
|   |   +-- AD1-fixes.md
|   |   +-- AD2.md
|   |   +-- AD2-FIXES.md
|   |   +-- API_PASS_2A_LIVE.md
|   |   +-- API_PASS_2B_LIVE.md
|   |   +-- API_PASS_2C_LIVE.md
|   |   +-- API_PASS_2D_LIVE.md
|   |   +-- API_PASS_2E_LIVE.md
|   |   +-- API_PASS_B_LIVE.md
|   |   +-- DB1.md
|   |   +-- FIX1.md
|   |   +-- FIX2.md
|   |   +-- FIX2-UI.md
|   |   +-- FIX3.md
|   |   +-- FIX3-CSV-GUIDE.md
|   |   +-- L1.md
|   |   +-- L2.md
|   |   +-- M5.md
|   |   +-- M6.md
|   |   +-- M7.md
|   |   +-- M8.md
|   |   +-- PHASE_3_BI_UI.md
|   |   +-- PHASE_4_CAMPAIGNS.md
|   |   +-- PHASE_4B_CAMPAIGN_FLOW.md
|   |   +-- PHASE_4C_ONE_CALL_SAVE.md
|   |   +-- PIPELINE-SUMMARY.md
|   |   +-- S1.md
|   |   +-- SERVICE_CASES.md
|   |   \-- T1.md
|   +-- DB_RESET.md
|   +-- DESIGN_CONTRACT.md
|   +-- FIX_ROUND_2.md
|   +-- GIT_SECRET_CLEANUP.md
|   +-- GIT_STATUS.md
|   +-- SCHEMA_AUDIT.md
|   +-- SCHEMA_FIX_PROMPT.md
|   +-- SEED_DATA_SPEC.md
|   +-- TESTING.md
|   +-- TIER_A_STATUS.md
|   +-- UI_DESIGN_SYSTEM.md
|   +-- UI_EXTENSION_GUIDE.md
|   +-- UI_INVENTORY.md
|   +-- UI_MASTER_PROMPT.md
|   +-- UI_P1_POLISH.md
|   \-- UI_TESTING.md
+-- scripts/
|   +-- diagnose-interaction-directions.sql
|   \-- reset-db.ps1
+-- WayPlot/
|   +-- assets/
|   |   +-- leaflet/
|   |   |   +-- images/
|   |   |   |   +-- layers.png
|   |   |   |   +-- layers-2x.png
|   |   |   |   +-- marker-icon.png
|   |   |   |   +-- marker-icon-2x.png
|   |   |   |   \-- marker-shadow.png
|   |   |   +-- leaflet.css
|   |   |   +-- leaflet.js
|   |   |   \-- LICENSE
|   |   \-- map/
|   |       +-- index.html
|   |       +-- map.css
|   |       \-- map.js
|   +-- Presenters/
|   |   +-- Admin/
|   |   |   +-- AdminReview/
|   |   |   |   \-- AdminReviewPresenter.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- BusinessIntelligencePresenter.cs
|   |   |   +-- Campaigns/
|   |   |   |   +-- CampaignsPresenter.cs
|   |   |   |   \-- CampaignsScreenState.cs
|   |   |   \-- Team/
|   |   |       \-- TeamAdminPresenter.cs
|   |   +-- Shared/
|   |   |   +-- Commissions/
|   |   |   |   \-- CommissionsPresenter.cs
|   |   |   +-- Contacts/
|   |   |   |   \-- ContactsPresenter.cs
|   |   |   +-- Deals/
|   |   |   |   \-- DealsPresenter.cs
|   |   |   +-- Parcels/
|   |   |   |   +-- ParcelGeoJsonBuilder.cs
|   |   |   |   \-- ParcelMapPresenter.cs
|   |   |   \-- Pipeline/
|   |   |       +-- PipelinePresenter.cs
|   |   |       \-- PipelineSummaryPresenter.cs
|   |   +-- Staff/
|   |   |   \-- ActionInbox/
|   |   |       \-- ActionInboxPresenter.cs
|   |   +-- MainShellPresenter.cs
|   |   \-- StaffRolePolicy.cs
|   +-- UI/
|   |   +-- AccessRequirement.cs
|   |   +-- AppLog.cs
|   |   +-- AppModuleDescriptor.cs
|   |   +-- AsyncUiEvent.cs
|   |   +-- AvatarBadge.cs
|   |   +-- BentoGrid.cs
|   |   +-- BiChartControl.cs
|   |   +-- BiKpiCard.cs
|   |   +-- ButtonKind.cs
|   |   +-- Card.cs
|   |   +-- CommissionPresentation.cs
|   |   +-- ConfirmationDialog.cs
|   |   +-- ContactDetailPresentation.cs
|   |   +-- ContactsDetailPresentation.cs
|   |   +-- ContactsListState.cs
|   |   +-- DealActionPresentation.cs
|   |   +-- DealCardControl.cs
|   |   +-- DealCardControl.Designer.cs
|   |   +-- DetailSection.cs
|   |   +-- DialogBase.cs
|   |   +-- DocumentTempFiles.cs
|   |   +-- FieldRow.cs
|   |   +-- FilterCardLayout.cs
|   |   +-- FlatSplitContainer.cs
|   |   +-- FormHelpers.cs
|   |   +-- FormSection.cs
|   |   +-- HeatRankList.cs
|   |   +-- InquiryHeatMap.cs
|   |   +-- IParcelMapControl.cs
|   |   +-- IScreenView.cs
|   |   +-- LeadCardControl.cs
|   |   +-- LeadCardControl.Designer.cs
|   |   +-- LeadStagePresentation.cs
|   |   +-- LeafletMapControl.cs
|   |   +-- LeafletMapControl.Designer.cs
|   |   +-- ListScreenLayout.cs
|   |   +-- MapTileOptions.cs
|   |   +-- MenuLifetime.cs
|   |   +-- ModuleAccess.cs
|   |   +-- MoneyBarControl.cs
|   |   +-- MoneyBarControl.Designer.cs
|   |   +-- NavSidebar.cs
|   |   +-- OrderedSlotPanel.cs
|   |   +-- ParcelColors.cs
|   |   +-- ParcelMapPresentation.cs
|   |   +-- ParcelPickerControl.cs
|   |   +-- ParcelPickerControl.Designer.cs
|   |   +-- PipelineColumnControl.cs
|   |   +-- PipelineColumnControl.Designer.cs
|   |   +-- PipelineSummaryPresentation.cs
|   |   +-- PipelineSummaryState.cs
|   |   +-- ReasonDialog.cs
|   |   +-- RecipientCardControl.cs
|   |   +-- ReminderBell.cs
|   |   +-- ReminderPopup.cs
|   |   +-- ReminderText.cs
|   |   +-- RoundedPanel.cs
|   |   +-- ScreenExtensionContribution.cs
|   |   +-- ScreenExtensions.cs
|   |   +-- SlotKeys.cs
|   |   +-- StateOverlay.cs
|   |   +-- StatTile.cs
|   |   +-- StatusChip.cs
|   |   +-- StatusPill.cs
|   |   +-- StatusStyleRegistry.cs
|   |   +-- StyledButton.cs
|   |   +-- SummaryTile.cs
|   |   +-- Theme.cs
|   |   \-- ValidationRules.cs
|   +-- Views/
|   |   +-- Admin/
|   |   |   +-- Actions/
|   |   |   |   +-- ActionRulesDialog.cs
|   |   |   |   +-- ActionRulesDialog.Designer.cs
|   |   |   |   +-- ActionRulesDialog.resx
|   |   |   |   +-- ActionsView.cs
|   |   |   |   +-- ActionsView.Designer.cs
|   |   |   |   +-- LeadScoringRulesDialog.cs
|   |   |   |   \-- LeadScoringRulesDialog.Designer.cs
|   |   |   +-- AdminReview/
|   |   |   |   +-- AdminReviewView.cs
|   |   |   |   \-- AdminReviewView.Designer.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   +-- BiChartDetailDialog.cs
|   |   |   |   +-- BiChartDetailDialog.Designer.cs
|   |   |   |   +-- BiDrilldownDialog.cs
|   |   |   |   +-- BiDrilldownDialog.Designer.cs
|   |   |   |   +-- BusinessIntelligenceView.cs
|   |   |   |   \-- BusinessIntelligenceView.Designer.cs
|   |   |   +-- Campaigns/
|   |   |   |   +-- CampaignDeletionDialog.cs
|   |   |   |   +-- CampaignDialog.cs
|   |   |   |   +-- CampaignDialog.Designer.cs
|   |   |   |   +-- CampaignsView.cs
|   |   |   |   \-- CampaignsView.Designer.cs
|   |   |   +-- Commissions/
|   |   |   |   +-- CommissionRulesDialog.cs
|   |   |   |   \-- CommissionRulesDialog.Designer.cs
|   |   |   +-- Company/
|   |   |   |   +-- CompanyProfileDialog.cs
|   |   |   |   \-- CompanyProfileDialog.Designer.cs
|   |   |   \-- Team/
|   |   |       +-- StaffAccountDialog.cs
|   |   |       +-- TeamAdminView.cs
|   |   |       \-- TeamAdminView.Designer.cs
|   |   +-- Shared/
|   |   |   +-- Commissions/
|   |   |   |   +-- CommissionsView.cs
|   |   |   |   +-- CommissionsView.Designer.cs
|   |   |   |   \-- CommissionsView.resx
|   |   |   +-- Common/
|   |   |   |   +-- AccountDialog.cs
|   |   |   |   +-- DocumentsDialog.cs
|   |   |   |   +-- DocumentsDialog.Designer.cs
|   |   |   |   +-- ReassignDialog.cs
|   |   |   |   \-- ReassignDialog.Designer.cs
|   |   |   +-- Contacts/
|   |   |   |   +-- ContactDialog.cs
|   |   |   |   +-- ContactDialog.Designer.cs
|   |   |   |   +-- ContactDialog.resx
|   |   |   |   +-- ContactImportDialog.cs
|   |   |   |   +-- ContactImportDialog.Designer.cs
|   |   |   |   +-- ContactImportDialog.resx
|   |   |   |   +-- ContactsView.cs
|   |   |   |   +-- ContactsView.Designer.cs
|   |   |   |   +-- ContactsView.resx
|   |   |   |   +-- LogInteractionDialog.cs
|   |   |   |   +-- LogInteractionDialog.Designer.cs
|   |   |   |   \-- LogInteractionDialog.resx
|   |   |   +-- Deals/
|   |   |   |   +-- ConfirmClosedDialog.cs
|   |   |   |   +-- ConfirmClosedDialog.Designer.cs
|   |   |   |   +-- CreateDealDialog.cs
|   |   |   |   +-- CreateDealDialog.Designer.cs
|   |   |   |   +-- DealsView.cs
|   |   |   |   +-- DealsView.Designer.cs
|   |   |   |   +-- LandownerPayoutsDialog.cs
|   |   |   |   +-- LandownerPayoutsDialog.Designer.cs
|   |   |   |   +-- RecordLandownerPayoutDialog.cs
|   |   |   |   +-- RecordLandownerPayoutDialog.Designer.cs
|   |   |   |   +-- RecordPaymentDialog.cs
|   |   |   |   +-- RecordPaymentDialog.Designer.cs
|   |   |   |   +-- ReturnPaymentDialog.cs
|   |   |   |   +-- ReturnPaymentDialog.Designer.cs
|   |   |   |   +-- TerminateDealDialog.cs
|   |   |   |   \-- TerminateDealDialog.Designer.cs
|   |   |   +-- Leads/
|   |   |   |   +-- AddLeadDialog.cs
|   |   |   |   +-- AddLeadDialog.Designer.cs
|   |   |   |   +-- AttachLeadDialog.cs
|   |   |   |   +-- AttachLeadDialog.Designer.cs
|   |   |   |   +-- AttachLeadDialog.resx
|   |   |   |   +-- LeadFileDialog.cs
|   |   |   |   +-- LeadFileDialog.Designer.cs
|   |   |   |   +-- MoveStageDialog.cs
|   |   |   |   +-- MoveStageDialog.Designer.cs
|   |   |   |   +-- SwitchLotDialog.cs
|   |   |   |   \-- SwitchLotDialog.Designer.cs
|   |   |   +-- Parcels/
|   |   |   |   +-- ChangePriceDialog.cs
|   |   |   |   +-- ChangePriceDialog.Designer.cs
|   |   |   |   +-- OwnerDialog.cs
|   |   |   |   +-- OwnerDialog.Designer.cs
|   |   |   |   +-- ParcelDialog.cs
|   |   |   |   +-- ParcelDialog.Designer.cs
|   |   |   |   +-- ParcelMapView.cs
|   |   |   |   +-- ParcelMapView.Designer.cs
|   |   |   |   +-- ParcelMapView.resx
|   |   |   |   +-- PhotoViewerDialog.cs
|   |   |   |   \-- PhotoViewerDialog.Designer.cs
|   |   |   +-- Pipeline/
|   |   |   |   +-- PipelineStagesDialog.cs
|   |   |   |   +-- PipelineStagesDialog.Designer.cs
|   |   |   |   +-- PipelineSummaryView.cs
|   |   |   |   +-- PipelineSummaryView.Designer.cs
|   |   |   |   +-- PipelineView.cs
|   |   |   |   \-- PipelineView.Designer.cs
|   |   |   \-- ServiceCases/
|   |   |       +-- ServiceCaseDialog.cs
|   |   |       \-- ServiceCaseDialog.Designer.cs
|   |   +-- ComingNextView.resx
|   |   +-- LeadsView.resx
|   |   +-- MainShell.cs
|   |   +-- MainShell.Designer.cs
|   |   \-- MainShell.resx
|   +-- ApiActionInboxService.cs
|   +-- ApiActionRulesService.cs
|   +-- ApiBusinessIntelligenceService.cs
|   +-- ApiCall.cs
|   +-- ApiCampaignService.cs
|   +-- ApiCommissionService.cs
|   +-- ApiCompanyProfileService.cs
|   +-- ApiContactService.cs
|   +-- ApiDealService.cs
|   +-- ApiDocumentService.cs
|   +-- ApiInteractionService.cs
|   +-- ApiLandownerPayoutService.cs
|   +-- ApiLeadScoringRulesService.cs
|   +-- ApiLeadService.cs
|   +-- ApiMessageService.cs
|   +-- ApiParcelPhotoService.cs
|   +-- ApiParcelService.cs
|   +-- ApiPipelineConfigService.cs
|   +-- ApiServiceCaseService.cs
|   +-- ApiStaffService.cs
|   +-- AppModules.cs
|   +-- AppScreenExtensions.cs
|   +-- appsettings.json
|   +-- AuthClient.cs
|   +-- LoginForm.cs
|   +-- LoginForm.Designer.cs
|   +-- LoginForm.resx
|   +-- PhotoProcessor.cs
|   +-- Program.cs
|   +-- WayPlot.csproj
|   \-- WayPlot.slnx
+-- WayPlot.api/
|   +-- Auth/
|   |   \-- JwtSetup.cs
|   +-- Controllers/
|   |   +-- Admin/
|   |   |   +-- Payouts/
|   |   |   |   \-- LandownerPayoutsController.cs
|   |   |   +-- Pipeline/
|   |   |   |   \-- PipelineConfigController.cs
|   |   |   \-- Team/
|   |   |       \-- StaffController.cs
|   |   +-- Shared/
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- BusinessIntelligenceController.cs
|   |   |   +-- Campaigns/
|   |   |   |   \-- CampaignsController.cs
|   |   |   +-- Commissions/
|   |   |   |   \-- CommissionsController.cs
|   |   |   +-- CompanyProfile/
|   |   |   |   \-- CompanyProfileController.cs
|   |   |   +-- Deals/
|   |   |   |   \-- DealsController.cs
|   |   |   +-- Documents/
|   |   |   |   \-- DocumentsController.cs
|   |   |   +-- Interactions/
|   |   |   |   \-- InteractionsController.cs
|   |   |   +-- Leads/
|   |   |   |   \-- LeadsController.cs
|   |   |   +-- Parcels/
|   |   |   |   \-- ParcelPhotosController.cs
|   |   |   +-- ServiceCases/
|   |   |   |   \-- ServiceCasesController.cs
|   |   |   +-- ContactsController.cs
|   |   |   \-- ParcelsController.cs
|   |   +-- Staff/
|   |   |   \-- ActionInbox/
|   |   |       \-- ActionsController.cs
|   |   \-- AuthController.cs
|   +-- Properties/
|   |   \-- launchSettings.json
|   +-- Tenancy/
|   |   +-- TenantResolutionMiddleware.cs
|   |   \-- WorkspaceReadOnlyCheck.cs
|   +-- appsettings.Development.json
|   +-- appsettings.json
|   +-- Program.cs
|   +-- WayPlot.api.csproj
|   \-- WayPlot.api.http
+-- WayPlot.domain/
|   +-- Common/
|   |   +-- ActiveDealConflictException.cs
|   |   +-- BaseEntity.cs
|   |   +-- CampaignConcurrencyConflictException.cs
|   |   +-- ContactDuplicateConflictDetector.cs
|   |   +-- ContactDuplicateConflictException.cs
|   |   +-- DealLifecycleConcurrencyConflictException.cs
|   |   +-- DocumentConcurrencyConflictException.cs
|   |   +-- Enums.cs
|   |   +-- ParcelConcurrencyConflictException.cs
|   |   +-- ParcelLabelConflictException.cs
|   |   +-- ReceiptNumberConflictException.cs
|   |   +-- Roles.cs
|   |   +-- RuleResult.cs
|   |   +-- SensitiveValueRedactor.cs
|   |   +-- ServiceCaseConcurrencyConflictException.cs
|   |   +-- ServiceResult.cs
|   |   +-- SettingConcurrencyConflictException.cs
|   |   +-- TenantReadOnlyPolicy.cs
|   |   \-- TimingLog.cs
|   +-- Contracts/
|   |   +-- ActionsAndCampaignApiContracts.cs
|   |   +-- AdminApiContracts.cs
|   |   +-- ApiEnvelope.cs
|   |   +-- AuthContracts.cs
|   |   +-- BiContracts.cs
|   |   +-- CampaignContracts.cs
|   |   +-- CommissionContracts.cs
|   |   +-- CompanyProfileContracts.cs
|   |   +-- ContactListItem.cs
|   |   +-- DataCollectionContracts.cs
|   |   +-- DealApiContracts.cs
|   |   +-- DealContracts.cs
|   |   +-- FoundationsContracts.cs
|   |   +-- LeadApiContracts.cs
|   |   +-- ParcelPhotoApiContracts.cs
|   |   \-- PipelineStageContracts.cs
|   +-- Entities/
|   |   +-- Campaigns.cs
|   |   +-- DataCollection.cs
|   |   +-- DealsPayments.cs
|   |   +-- DuplicateInquiry.cs
|   |   +-- MainTransaction.cs
|   |   +-- Platform.cs
|   |   \-- ServiceCase.cs
|   +-- Events/
|   |   \-- Events.cs
|   +-- Interfaces/
|   |   +-- IMessageSender.cs
|   |   \-- Interfaces.cs
|   +-- Master/
|   |   \-- MasterEntities.cs
|   +-- Repositories/
|   |   +-- IBusinessIntelligenceQueries.cs
|   |   +-- ITenantUnitOfWork.cs
|   |   \-- Repositories.cs
|   +-- Services/
|   |   +-- Actions/
|   |   |   +-- ActionInbox.cs
|   |   |   +-- ActionInboxService.cs
|   |   |   +-- ActionRulesService.cs
|   |   |   +-- IActionInboxService.cs
|   |   |   \-- IActionRulesService.cs
|   |   +-- Admin/
|   |   |   +-- CompanyProfileService.cs
|   |   |   +-- ICompanyProfileService.cs
|   |   |   +-- IPipelineConfigService.cs
|   |   |   +-- IStaffService.cs
|   |   |   +-- PipelineConfigService.cs
|   |   |   +-- StaffService.cs
|   |   |   \-- TenantFeatures.cs
|   |   +-- Campaigns/
|   |   |   +-- CampaignAudience.cs
|   |   |   +-- CampaignScoringRules.cs
|   |   |   +-- CampaignService.cs
|   |   |   +-- ICampaignService.cs
|   |   |   +-- IMessageService.cs
|   |   |   \-- MessageService.cs
|   |   +-- DataCollection/
|   |   |   +-- ContactImportService.cs
|   |   |   +-- ContactService.cs
|   |   |   +-- DocumentService.cs
|   |   |   +-- IContactService.cs
|   |   |   +-- IDocumentService.cs
|   |   |   +-- IInteractionService.cs
|   |   |   +-- ILeadService.cs
|   |   |   +-- InteractionService.cs
|   |   |   +-- IParcelPhotoService.cs
|   |   |   +-- IParcelService.cs
|   |   |   +-- IServiceCaseService.cs
|   |   |   +-- LeadService.cs
|   |   |   +-- ParcelArchiveRules.cs
|   |   |   +-- ParcelGeometry.cs
|   |   |   +-- ParcelPhotoService.cs
|   |   |   +-- ParcelService.cs
|   |   |   +-- PhoneNormalizer.cs
|   |   |   +-- QuickLogPresets.cs
|   |   |   +-- ServiceCaseArchiveRules.cs
|   |   |   +-- ServiceCaseService.cs
|   |   |   \-- TenantAccessPolicy.cs
|   |   +-- Intelligence/
|   |   |   +-- BiCalculator.cs
|   |   |   +-- BiRangeRules.cs
|   |   |   +-- BiReportCsv.cs
|   |   |   +-- BiRowAnalysis.cs
|   |   |   +-- BusinessIntelligenceService.cs
|   |   |   +-- IBusinessIntelligenceService.cs
|   |   |   +-- ILeadScoringRulesService.cs
|   |   |   +-- LeadScoring.cs
|   |   |   +-- LeadScoringRulesService.cs
|   |   |   \-- ParcelRegion.cs
|   |   \-- MainTransaction/
|   |       +-- CommissionService.cs
|   |       +-- DealScheduleBuilder.cs
|   |       +-- DealService.cs
|   |       +-- ICommissionService.cs
|   |       +-- IDealService.cs
|   |       +-- ILandownerPayoutService.cs
|   |       +-- LandownerPayoutRules.cs
|   |       +-- LandownerPayoutService.cs
|   |       \-- PipelineRules.cs
|   \-- WayPlot.domain.csproj
+-- WayPlot.infrastructure/
|   +-- Common/
|   |   \-- SystemClock.cs
|   +-- Data/
|   |   +-- Seed/
|   |   |   +-- Db1DatabaseInspector.cs
|   |   |   +-- Db1SeedInvariants.cs
|   |   |   +-- Db1SeedSpec.cs
|   |   |   +-- Db1SpecSeeder.cs
|   |   |   +-- MasterSeeder.cs
|   |   |   +-- TenantBranchProvisioner.cs
|   |   |   +-- TenantSeeder.cs
|   |   |   \-- TenantStaffProvisioner.cs
|   |   +-- DesignTimeFactories.cs
|   |   +-- MasterDbContext.cs
|   |   \-- TenantDbContext.cs
|   +-- Events/
|   |   \-- DomainEventDispatcher.cs
|   +-- Identity/
|   |   \-- AppUser.cs
|   +-- Messaging/
|   |   \-- ManualHandoffSender.cs
|   +-- Migrations/
|   |   +-- Master/
|   |   |   +-- 20261116101907_Init_Master.cs
|   |   |   +-- 20261116101907_Init_Master.Designer.cs
|   |   |   \-- MasterDbContextModelSnapshot.cs
|   |   \-- Tenant/
|   |       +-- 20261116101911_Init_Tenant.cs
|   |       +-- 20261116101911_Init_Tenant.Designer.cs
|   |       +-- 20261117110000_AddDuplicateInquiries.cs
|   |       +-- 20261117123239_RunA_StaffBranchesAndIntegrity.cs
|   |       +-- 20261117123239_RunA_StaffBranchesAndIntegrity.Designer.cs
|   |       +-- 20261117130000_RunA_StaffForeignKeys.cs
|   |       +-- 20261117130000_RunA_StaffForeignKeys.Designer.cs
|   |       +-- 20261118053644_AddParcelPhotoData.cs
|   |       +-- 20261118053644_AddParcelPhotoData.Designer.cs
|   |       +-- 20261118090246_AddDealTermination.cs
|   |       +-- 20261118090246_AddDealTermination.Designer.cs
|   |       +-- 20261119035759_S1_ContactEmailUnique.cs
|   |       +-- 20261119035759_S1_ContactEmailUnique.Designer.cs
|   |       +-- 20261119041938_L1_LandownerPayouts.cs
|   |       +-- 20261119041938_L1_LandownerPayouts.Designer.cs
|   |       +-- 20261119045039_L2_Documents.cs
|   |       +-- 20261119045039_L2_Documents.Designer.cs
|   |       +-- 20261128082806_InteractionDirection.cs
|   |       +-- 20261128082806_InteractionDirection.Designer.cs
|   |       +-- 20261128093045_Campaigns.cs
|   |       +-- 20261128093045_Campaigns.Designer.cs
|   |       +-- 20261201002034_CampaignPromotions.cs
|   |       +-- 20261201002034_CampaignPromotions.Designer.cs
|   |       +-- 20261201123432_AddServiceCases.cs
|   |       +-- 20261201123432_AddServiceCases.Designer.cs
|   |       +-- 20261202071749_ArchiveServiceCases.cs
|   |       +-- 20261202071749_ArchiveServiceCases.Designer.cs
|   |       +-- 20261210144257_Phase4CampaignDeletion.cs
|   |       +-- 20261210144257_Phase4CampaignDeletion.Designer.cs
|   |       +-- 20261210151558_Phase4cCampaignPromotions.cs
|   |       +-- 20261210151558_Phase4cCampaignPromotions.Designer.cs
|   |       \-- TenantDbContextModelSnapshot.cs
|   +-- Repositories/
|   |   +-- BusinessIntelligenceQueries.cs
|   |   +-- CampaignRepositories.cs
|   |   +-- EfRepositories.cs
|   |   \-- TenantUnitOfWork.cs
|   +-- Tenancy/
|   |   +-- ConfiguredPipelineStageProvider.cs
|   |   +-- SessionContext.cs
|   |   +-- SessionStarter.cs
|   |   +-- TenantApiExtensions.cs
|   |   +-- TenantConnection.cs
|   |   +-- TenantDbContextFactory.cs
|   |   +-- TenantMigrator.cs
|   |   +-- TenantRequestIdentity.cs
|   |   \-- TenantSession.cs
|   +-- DependencyInjection.cs
|   +-- TenantClientExtensions.cs
|   \-- WayPlot.infrastructure.csproj
+-- WayPlot.Tests/
|   +-- ActionDismissTests.cs
|   +-- ActionInboxTests.cs
|   +-- ActionRulesTests.cs
|   +-- ApiJsonSetConverterTests.cs
|   +-- ApprovedContactVisibilityTests.cs
|   +-- BiAnalysisAndRangeTests.cs
|   +-- BiReportCsvTests.cs
|   +-- BiTests.cs
|   +-- BusinessIntelligenceActionsCampaignsApiTests.cs
|   +-- BusinessIntelligenceScopeTests.cs
|   +-- CampaignsScreenStateTests.cs
|   +-- CampaignsViewLayoutTests.cs
|   +-- CampaignTests.cs
|   +-- ClosedLeadSaleRuleTests.cs
|   +-- CommissionPresentationTests.cs
|   +-- CommissionRulesSaveTests.cs
|   +-- CommissionRulesSerializationTests.cs
|   +-- CommissionSlotHostTests.cs
|   +-- CommissionViewTests.cs
|   +-- ContactApiContractTests.cs
|   +-- ContactDetailPresentationTests.cs
|   +-- ContactDuplicateConflictDetectorTests.cs
|   +-- ContactsM3Tests.cs
|   +-- ContactsScreenTests.cs
|   +-- Db1InvariantTests.cs
|   +-- DealActionPresentationTests.cs
|   +-- DealMoneyRulesTests.cs
|   +-- DealsCommissionsPayoutsDocumentsApiTests.cs
|   +-- DealSlotHostTests.cs
|   +-- DealsM6Tests.cs
|   +-- DealStatusRefreshEventTests.cs
|   +-- DocumentFileRulesTests.cs
|   +-- FieldRowTests.cs
|   +-- Fix1UiTests.cs
|   +-- Fix2L1Tests.cs
|   +-- Fix2L2Tests.cs
|   +-- Fix2L3Tests.cs
|   +-- Fix2L4Tests.cs
|   +-- Fix3UiTests.cs
|   +-- InteractionDirectionTests.cs
|   +-- LandownerPayoutRulesTests.cs
|   +-- LeadScoringRulesTests.cs
|   +-- LeadScoringTests.cs
|   +-- LeadsPipelineInteractionsServiceCasesApiTests.cs
|   +-- M8DialogTests.cs
|   +-- ModuleAccessTests.cs
|   +-- ParcelApiContractTests.cs
|   +-- ParcelMapTests.cs
|   +-- ParcelPhotosApiTests.cs
|   +-- PipelineStageConfigurationTests.cs
|   +-- PipelineSummaryTests.cs
|   +-- ReminderBellTests.cs
|   +-- ReminderPopupTests.cs
|   +-- ScreenExtensionHostTests.cs
|   +-- ScreenExtensionTests.cs
|   +-- SensitiveValueRedactorTests.cs
|   +-- ServiceCaseTests.cs
|   +-- ShellExtensionSlotTests.cs
|   +-- ShellM2Tests.cs
|   +-- ShellTestDoubles.cs
|   +-- ShellVisibilityCharacterizationTests.cs
|   +-- StaffRolePolicyTests.cs
|   +-- StatusStyleRegistryTests.cs
|   +-- StructuralSmokeTests.cs
|   +-- TeamStaffCompanyProfileApiTests.cs
|   +-- TenantFeaturesTests.cs
|   +-- TenantReadOnlyPolicyTests.cs
|   +-- ValidationRulesTests.cs
|   \-- WayPlot.Tests.csproj
+-- .gitignore
+-- AGENTS.md
+-- tenant_schema.sql
+-- wayplot_context.txt
+-- WayPlot_CRM_Documentation_v3txt.txt
\-- wayplot_ui_context.txt
