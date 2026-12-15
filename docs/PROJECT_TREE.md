# WayPlot — pro+-- .github/
|   \-- copilot-instructions.md
+-- docs/
|   +-- review/
|   |   +-- REVIEW_3NF.md
|   |   +-- REVIEW_ACCESS.md
|   |   +-- REVIEW_API_STATUS.md
|   |   +-- REVIEW_DATA_AND_STARTUP.md
|   |   +-- REVIEW_MONEY.md
|   |   +-- REVIEW_SPEC_CONFORMANCE.md
|   |   +-- REVIEW_UI_RUNTIME.md
|   |   \-- TREE1_PLAN.md
|   +-- sql/
|   |   +-- campaign_redesign.sql
|   |   +-- l1_checks.sql
|   |   +-- l2_checks.sql
|   |   +-- master_super_admin.sql
|   |   +-- phase4.sql
|   |   +-- phase4c_promotions.sql
|   |   +-- phase5.sql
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
|   |   +-- CAMPAIGN_REDESIGN.md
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
|   |   +-- PHASE_4D_ONE_AUDIENCE_WRITER.md
|   |   +-- PHASE_5_3NF.md
|   |   +-- PIPELINE-SUMMARY.md
|   |   +-- S1.md
|   |   +-- SERVICE_CASES.md
|   |   +-- SUPER_ADMIN.md
|   |   \-- T1.md
|   +-- DB_RESET.md
|   +-- DESIGN_CONTRACT.md
|   +-- FIX_ROUND_2.md
|   +-- GIT_SECRET_CLEANUP.md
|   +-- GIT_STATUS.md
|   +-- PROJECT_TREE.md
|   +-- SCHEMA_AUDIT.md
|   +-- SCHEMA_FIX_PROMPT.md
|   +-- SEED_DATA_SPEC.md
|   +-- TESTING.md
|   +-- TIER_A_STATUS.md
|   +-- TIER_C_LAYOUT.md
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
|   +-- Api/
|   |   +-- Actions/
|   |   |   +-- ApiActionInboxService.cs
|   |   |   \-- ApiActionRulesService.cs
|   |   +-- Admin/
|   |   |   +-- ApiCompanyProfileService.cs
|   |   |   +-- ApiPipelineConfigService.cs
|   |   |   \-- ApiStaffService.cs
|   |   +-- Auth/
|   |   |   \-- AuthClient.cs
|   |   +-- BusinessIntelligence/
|   |   |   +-- ApiBusinessIntelligenceService.cs
|   |   |   \-- ApiLeadScoringRulesService.cs
|   |   +-- Campaigns/
|   |   |   +-- ApiCampaignService.cs
|   |   |   \-- ApiMessageService.cs
|   |   +-- DataCollection/
|   |   |   +-- ApiContactService.cs
|   |   |   +-- ApiParcelPhotoService.cs
|   |   |   \-- ApiParcelService.cs
|   |   +-- DealsPayments/
|   |   |   +-- ApiCommissionService.cs
|   |   |   +-- ApiDealService.cs
|   |   |   +-- ApiDocumentService.cs
|   |   |   \-- ApiLandownerPayoutService.cs
|   |   +-- MainTransaction/
|   |   |   +-- ApiInteractionService.cs
|   |   |   +-- ApiLeadService.cs
|   |   |   \-- ApiServiceCaseService.cs
|   |   +-- Platform/
|   |   |   +-- ApiPlatformAdminService.cs
|   |   |   \-- RegistrationClient.cs
|   |   \-- ApiCall.cs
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
|   |   |   \-- Admin/
|   |   |       +-- AdminReviewPresenter.cs
|   |   |       \-- TeamAdminPresenter.cs
|   |   +-- Shared/
|   |   |   +-- Actions/
|   |   |   |   \-- ActionInboxPresenter.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- BusinessIntelligencePresenter.cs
|   |   |   +-- Campaigns/
|   |   |   |   +-- CampaignsPresenter.cs
|   |   |   |   \-- CampaignsScreenState.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- ContactsPresenter.cs
|   |   |   |   +-- ParcelGeoJsonBuilder.cs
|   |   |   |   \-- ParcelMapPresenter.cs
|   |   |   +-- DealsPayments/
|   |   |   |   +-- CommissionsPresenter.cs
|   |   |   |   \-- DealsPresenter.cs
|   |   |   \-- MainTransaction/
|   |   |       +-- PipelinePresenter.cs
|   |   |       \-- PipelineSummaryPresenter.cs
|   |   \-- Shell/
|   |       +-- MainShellPresenter.cs
|   |       \-- StaffRolePolicy.cs
|   +-- Shell/
|   |   +-- AppModules.cs
|   |   \-- AppScreenExtensions.cs
|   +-- Support/
|   |   \-- PhotoProcessor.cs
|   +-- UI/
|   |   +-- Access/
|   |   |   +-- AccessRequirement.cs
|   |   |   +-- AppModuleDescriptor.cs
|   |   |   +-- ModuleAccess.cs
|   |   |   +-- ScreenExtensionContribution.cs
|   |   |   +-- ScreenExtensions.cs
|   |   |   \-- SlotKeys.cs
|   |   +-- Controls/
|   |   |   +-- AvatarBadge.cs
|   |   |   +-- BentoGrid.cs
|   |   |   +-- BiChartControl.cs
|   |   |   +-- BiKpiCard.cs
|   |   |   +-- Card.cs
|   |   |   +-- DealCardControl.cs
|   |   |   +-- DealCardControl.Designer.cs
|   |   |   +-- DetailSection.cs
|   |   |   +-- FlatSplitContainer.cs
|   |   |   +-- FormSection.cs
|   |   |   +-- HeatRankList.cs
|   |   |   +-- InquiryHeatMap.cs
|   |   |   +-- LeadCardControl.cs
|   |   |   +-- LeadCardControl.Designer.cs
|   |   |   +-- MoneyBarControl.cs
|   |   |   +-- MoneyBarControl.Designer.cs
|   |   |   +-- NavSidebar.cs
|   |   |   +-- ParcelPickerControl.cs
|   |   |   +-- ParcelPickerControl.Designer.cs
|   |   |   +-- PipelineColumnControl.cs
|   |   |   +-- PipelineColumnControl.Designer.cs
|   |   |   +-- RecipientCardControl.cs
|   |   |   +-- ReminderBell.cs
|   |   |   +-- ReminderPopup.cs
|   |   |   +-- RoundedPanel.cs
|   |   |   +-- StatTile.cs
|   |   |   +-- StatusChip.cs
|   |   |   +-- StatusPill.cs
|   |   |   +-- StyledButton.cs
|   |   |   \-- SummaryTile.cs
|   |   +-- Dialogs/
|   |   |   +-- ConfirmationDialog.cs
|   |   |   +-- DialogBase.cs
|   |   |   \-- ReasonDialog.cs
|   |   +-- Forms/
|   |   |   +-- FieldRow.cs
|   |   |   +-- FormHelpers.cs
|   |   |   \-- ValidationRules.cs
|   |   +-- Infrastructure/
|   |   |   +-- AppLog.cs
|   |   |   +-- AsyncUiEvent.cs
|   |   |   +-- DocumentTempFiles.cs
|   |   |   +-- IScreenView.cs
|   |   |   \-- MenuLifetime.cs
|   |   +-- Layout/
|   |   |   +-- FilterCardLayout.cs
|   |   |   +-- ListScreenLayout.cs
|   |   |   +-- OrderedSlotPanel.cs
|   |   |   \-- StateOverlay.cs
|   |   +-- Maps/
|   |   |   +-- IParcelMapControl.cs
|   |   |   +-- LeafletMapControl.cs
|   |   |   +-- LeafletMapControl.Designer.cs
|   |   |   +-- MapTileOptions.cs
|   |   |   \-- ParcelMapPresentation.cs
|   |   +-- Presentation/
|   |   |   +-- CommissionPresentation.cs
|   |   |   +-- ContactDetailPresentation.cs
|   |   |   +-- ContactsDetailPresentation.cs
|   |   |   +-- ContactsListState.cs
|   |   |   +-- DealActionPresentation.cs
|   |   |   +-- LeadStagePresentation.cs
|   |   |   +-- PipelineSummaryPresentation.cs
|   |   |   +-- PipelineSummaryState.cs
|   |   |   \-- ReminderText.cs
|   |   \-- Theme/
|   |       +-- ButtonKind.cs
|   |       +-- ParcelColors.cs
|   |       +-- StatusStyleRegistry.cs
|   |       \-- Theme.cs
|   +-- Views/
|   |   +-- Admin/
|   |   |   \-- Admin/
|   |   |       +-- AdminReviewView.cs
|   |   |       +-- AdminReviewView.Designer.cs
|   |   |       +-- StaffAccountDialog.cs
|   |   |       +-- TeamAdminView.cs
|   |   |       \-- TeamAdminView.Designer.cs
|   |   +-- Auth/
|   |   |   +-- LoginForm.cs
|   |   |   +-- LoginForm.Designer.cs
|   |   |   \-- LoginForm.resx
|   |   +-- Public/
|   |   |   \-- Registration/
|   |   |       +-- RegisterBusinessDialog.cs
|   |   |       \-- RegisterBusinessDialog.Designer.cs
|   |   +-- Shared/
|   |   |   +-- Actions/
|   |   |   |   +-- ActionRulesDialog.cs
|   |   |   |   +-- ActionRulesDialog.Designer.cs
|   |   |   |   +-- ActionRulesDialog.resx
|   |   |   |   +-- ActionsView.cs
|   |   |   |   \-- ActionsView.Designer.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   +-- BiChartDetailDialog.cs
|   |   |   |   +-- BiChartDetailDialog.Designer.cs
|   |   |   |   +-- BiDrilldownDialog.cs
|   |   |   |   +-- BiDrilldownDialog.Designer.cs
|   |   |   |   +-- BusinessIntelligenceView.cs
|   |   |   |   \-- BusinessIntelligenceView.Designer.cs
|   |   |   +-- Campaigns/
|   |   |   |   +-- CampaignAudienceDialog.cs
|   |   |   |   +-- CampaignDeletionDialog.cs
|   |   |   |   +-- CampaignDialog.cs
|   |   |   |   +-- CampaignDialog.Designer.cs
|   |   |   |   +-- CampaignsView.cs
|   |   |   |   \-- CampaignsView.Designer.cs
|   |   |   +-- Common/
|   |   |   |   +-- AccountDialog.cs
|   |   |   |   +-- CompanyProfileDialog.cs
|   |   |   |   +-- CompanyProfileDialog.Designer.cs
|   |   |   |   +-- DocumentsDialog.cs
|   |   |   |   \-- DocumentsDialog.Designer.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- ChangePriceDialog.cs
|   |   |   |   +-- ChangePriceDialog.Designer.cs
|   |   |   |   +-- ContactDialog.cs
|   |   |   |   +-- ContactDialog.Designer.cs
|   |   |   |   +-- ContactDialog.resx
|   |   |   |   +-- ContactImportDialog.cs
|   |   |   |   +-- ContactImportDialog.Designer.cs
|   |   |   |   +-- ContactImportDialog.resx
|   |   |   |   +-- ContactsView.cs
|   |   |   |   +-- ContactsView.Designer.cs
|   |   |   |   +-- ContactsView.resx
|   |   |   |   +-- OwnerDialog.cs
|   |   |   |   +-- OwnerDialog.Designer.cs
|   |   |   |   +-- ParcelDialog.cs
|   |   |   |   +-- ParcelDialog.Designer.cs
|   |   |   |   +-- ParcelMapView.cs
|   |   |   |   +-- ParcelMapView.Designer.cs
|   |   |   |   +-- ParcelMapView.resx
|   |   |   |   +-- PhotoViewerDialog.cs
|   |   |   |   +-- PhotoViewerDialog.Designer.cs
|   |   |   |   +-- ReassignDialog.cs
|   |   |   |   \-- ReassignDialog.Designer.cs
|   |   |   +-- DealsPayments/
|   |   |   |   +-- CommissionRulesDialog.cs
|   |   |   |   +-- CommissionRulesDialog.Designer.cs
|   |   |   |   +-- CommissionsView.cs
|   |   |   |   +-- CommissionsView.Designer.cs
|   |   |   |   +-- CommissionsView.resx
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
|   |   |   \-- MainTransaction/
|   |   |       +-- AddLeadDialog.cs
|   |   |       +-- AddLeadDialog.Designer.cs
|   |   |       +-- AttachLeadDialog.cs
|   |   |       +-- AttachLeadDialog.Designer.cs
|   |   |       +-- AttachLeadDialog.resx
|   |   |       +-- LeadFileDialog.cs
|   |   |       +-- LeadFileDialog.Designer.cs
|   |   |       +-- LeadScoringRulesDialog.cs
|   |   |       +-- LeadScoringRulesDialog.Designer.cs
|   |   |       +-- LogInteractionDialog.cs
|   |   |       +-- LogInteractionDialog.Designer.cs
|   |   |       +-- LogInteractionDialog.resx
|   |   |       +-- MoveStageDialog.cs
|   |   |       +-- MoveStageDialog.Designer.cs
|   |   |       +-- PipelineStagesDialog.cs
|   |   |       +-- PipelineStagesDialog.Designer.cs
|   |   |       +-- PipelineSummaryView.cs
|   |   |       +-- PipelineSummaryView.Designer.cs
|   |   |       +-- PipelineView.cs
|   |   |       +-- PipelineView.Designer.cs
|   |   |       +-- ServiceCaseDialog.cs
|   |   |       +-- ServiceCaseDialog.Designer.cs
|   |   |       +-- SwitchLotDialog.cs
|   |   |       \-- SwitchLotDialog.Designer.cs
|   |   +-- Shell/
|   |   |   +-- MainShell.cs
|   |   |   +-- MainShell.Designer.cs
|   |   |   \-- MainShell.resx
|   |   \-- SuperAdmin/
|   |       \-- AdminPanel/
|   |           +-- AdminPanelDialogs.cs
|   |           +-- AdminPanelView.cs
|   |           \-- AdminPanelView.Designer.cs
|   +-- appsettings.json
|   +-- Program.cs
|   +-- WayPlot.csproj
|   \-- WayPlot.slnx
+-- WayPlot.api/
|   +-- Auth/
|   |   \-- JwtSetup.cs
|   +-- Controllers/
|   |   +-- Admin/
|   |   |   +-- Admin/
|   |   |   |   +-- CompanyProfileController.cs
|   |   |   |   \-- StaffController.cs
|   |   |   +-- Branching/
|   |   |   |   \-- BranchesController.cs
|   |   |   +-- DealsPayments/
|   |   |   |   \-- LandownerPayoutsController.cs
|   |   |   \-- MainTransaction/
|   |   |       \-- PipelineConfigController.cs
|   |   +-- Public/
|   |   |   +-- Auth/
|   |   |   |   \-- AuthController.cs
|   |   |   \-- Registration/
|   |   |       \-- RegistrationsController.cs
|   |   +-- Staff/
|   |   |   +-- Actions/
|   |   |   |   \-- ActionsController.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- BusinessIntelligenceController.cs
|   |   |   +-- Campaigns/
|   |   |   |   \-- CampaignsController.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- ContactsController.cs
|   |   |   |   +-- ParcelPhotosController.cs
|   |   |   |   \-- ParcelsController.cs
|   |   |   +-- DealsPayments/
|   |   |   |   +-- CommissionsController.cs
|   |   |   |   +-- DealsController.cs
|   |   |   |   \-- DocumentsController.cs
|   |   |   \-- MainTransaction/
|   |   |       +-- InteractionsController.cs
|   |   |       +-- LeadsController.cs
|   |   |       \-- ServiceCasesController.cs
|   |   \-- SuperAdmin/
|   |       \-- AdminPanel/
|   |           \-- AdminPanelController.cs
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
|   |   +-- Diagnostics/
|   |   |   +-- SensitiveValueRedactor.cs
|   |   |   \-- TimingLog.cs
|   |   +-- Exceptions/
|   |   |   +-- ActiveDealConflictException.cs
|   |   |   +-- CampaignConcurrencyConflictException.cs
|   |   |   +-- ContactDuplicateConflictException.cs
|   |   |   +-- DealLifecycleConcurrencyConflictException.cs
|   |   |   +-- DocumentConcurrencyConflictException.cs
|   |   |   +-- ParcelConcurrencyConflictException.cs
|   |   |   +-- ParcelLabelConflictException.cs
|   |   |   +-- ReceiptNumberConflictException.cs
|   |   |   +-- ServiceCaseConcurrencyConflictException.cs
|   |   |   \-- SettingConcurrencyConflictException.cs
|   |   +-- Security/
|   |   |   +-- Roles.cs
|   |   |   +-- TenantAccessPolicy.cs
|   |   |   \-- TenantReadOnlyPolicy.cs
|   |   +-- BaseEntity.cs
|   |   +-- Enums.cs
|   |   +-- RuleResult.cs
|   |   \-- ServiceResult.cs
|   +-- Contracts/
|   |   +-- Admin/
|   |   |   +-- Admin/
|   |   |   |   +-- AdminApiContracts.cs
|   |   |   |   +-- BranchContracts.cs
|   |   |   |   +-- CompanyProfileContracts.cs
|   |   |   |   \-- StaffContracts.cs
|   |   |   \-- DealsPayments/
|   |   |       \-- LandownerPayoutContracts.cs
|   |   +-- Common/
|   |   |   +-- ApiEnvelope.cs
|   |   |   \-- AuthContracts.cs
|   |   +-- Staff/
|   |   |   +-- Actions/
|   |   |   |   \-- ActionApiContracts.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- BiContracts.cs
|   |   |   +-- Campaigns/
|   |   |   |   +-- CampaignApiContracts.cs
|   |   |   |   \-- CampaignContracts.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- ContactListItem.cs
|   |   |   |   +-- DataCollectionContracts.cs
|   |   |   |   +-- ParcelPhotoApiContracts.cs
|   |   |   |   \-- PeopleContracts.cs
|   |   |   +-- DealsPayments/
|   |   |   |   +-- CommissionContracts.cs
|   |   |   |   +-- DealApiContracts.cs
|   |   |   |   +-- DealContracts.cs
|   |   |   |   +-- DealSummaryContracts.cs
|   |   |   |   \-- DocumentContracts.cs
|   |   |   \-- MainTransaction/
|   |   |       +-- LeadAndInteractionContracts.cs
|   |   |       +-- LeadApiContracts.cs
|   |   |       +-- PipelineAndServiceCaseContracts.cs
|   |   |       \-- PipelineStageContracts.cs
|   |   \-- SuperAdmin/
|   |       \-- Platform/
|   |           \-- PlatformAdminContracts.cs
|   +-- Entities/
|   |   +-- Admin/
|   |   |   \-- TenantWorkspace.cs
|   |   +-- Campaigns/
|   |   |   \-- Campaigns.cs
|   |   +-- DataCollection/
|   |   |   +-- DataCollection.cs
|   |   |   \-- DuplicateInquiry.cs
|   |   +-- DealsPayments/
|   |   |   \-- DealsPayments.cs
|   |   \-- MainTransaction/
|   |       +-- MainTransaction.cs
|   |       \-- ServiceCase.cs
|   +-- Events/
|   |   \-- Events.cs
|   +-- Interfaces/
|   |   +-- IMessageSender.cs
|   |   \-- Interfaces.cs
|   +-- Master/
|   |   \-- MasterEntities.cs
|   +-- Repositories/
|   |   +-- Admin/
|   |   |   +-- Admin/
|   |   |   |   \-- IAdminRepositories.cs
|   |   |   \-- DealsPayments/
|   |   |       \-- ILandownerPayoutRepository.cs
|   |   +-- Staff/
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- IBusinessIntelligenceQueries.cs
|   |   |   +-- Campaigns/
|   |   |   |   \-- ICampaignRepositories.cs
|   |   |   +-- DataCollection/
|   |   |   |   \-- IDataCollectionRepositories.cs
|   |   |   +-- DealsPayments/
|   |   |   |   \-- IDealsPaymentsRepositories.cs
|   |   |   \-- MainTransaction/
|   |   |       \-- IMainTransactionRepositories.cs
|   |   +-- SuperAdmin/
|   |   |   \-- Platform/
|   |   |       \-- IPlatformUnitOfWork.cs
|   |   \-- ITenantUnitOfWork.cs
|   +-- Services/
|   |   +-- Admin/
|   |   |   +-- Admin/
|   |   |   |   +-- BranchService.cs
|   |   |   |   +-- CompanyProfileService.cs
|   |   |   |   +-- IBranchService.cs
|   |   |   |   +-- ICompanyProfileService.cs
|   |   |   |   +-- IPipelineConfigService.cs
|   |   |   |   +-- IStaffService.cs
|   |   |   |   +-- PipelineConfigService.cs
|   |   |   |   +-- StaffService.cs
|   |   |   |   \-- TenantFeatures.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- IParcelAdminService.cs
|   |   |   |   +-- ParcelAdminService.cs
|   |   |   |   \-- ParcelArchiveRules.cs
|   |   |   \-- DealsPayments/
|   |   |       +-- ILandownerPayoutService.cs
|   |   |       +-- LandownerPayoutRules.cs
|   |   |       \-- LandownerPayoutService.cs
|   |   +-- Staff/
|   |   |   +-- Actions/
|   |   |   |   +-- ActionInbox.cs
|   |   |   |   +-- ActionInboxService.cs
|   |   |   |   +-- ActionRulesService.cs
|   |   |   |   +-- IActionInboxService.cs
|   |   |   |   \-- IActionRulesService.cs
|   |   |   +-- BusinessIntelligence/
|   |   |   |   +-- BiCalculator.cs
|   |   |   |   +-- BiCampaignSeedBuilder.cs
|   |   |   |   +-- BiRangeRules.cs
|   |   |   |   +-- BiReportCsv.cs
|   |   |   |   +-- BiRowAnalysis.cs
|   |   |   |   +-- BusinessIntelligenceService.cs
|   |   |   |   +-- IBusinessIntelligenceService.cs
|   |   |   |   +-- ILeadScoringRulesService.cs
|   |   |   |   +-- LeadScoring.cs
|   |   |   |   +-- LeadScoringRulesService.cs
|   |   |   |   \-- ParcelRegion.cs
|   |   |   +-- Campaigns/
|   |   |   |   +-- CampaignAudience.cs
|   |   |   |   +-- CampaignGoalRules.cs
|   |   |   |   +-- CampaignOrigin.cs
|   |   |   |   +-- CampaignScoringRules.cs
|   |   |   |   +-- CampaignService.cs
|   |   |   |   +-- ICampaignService.cs
|   |   |   |   +-- IMessageService.cs
|   |   |   |   \-- MessageService.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- ContactDuplicateConflictDetector.cs
|   |   |   |   +-- ContactImportService.cs
|   |   |   |   +-- ContactService.cs
|   |   |   |   +-- IContactService.cs
|   |   |   |   +-- IParcelPhotoService.cs
|   |   |   |   +-- IParcelService.cs
|   |   |   |   +-- ParcelGeometry.cs
|   |   |   |   +-- ParcelPhotoService.cs
|   |   |   |   +-- ParcelService.cs
|   |   |   |   +-- ParcelUtilityNames.cs
|   |   |   |   \-- PhoneNormalizer.cs
|   |   |   +-- DealsPayments/
|   |   |   |   +-- CommissionService.cs
|   |   |   |   +-- DealScheduleBuilder.cs
|   |   |   |   +-- DealService.cs
|   |   |   |   +-- DocumentService.cs
|   |   |   |   +-- ICommissionService.cs
|   |   |   |   +-- IDealService.cs
|   |   |   |   +-- IDocumentService.cs
|   |   |   |   +-- LatePenaltyRules.cs
|   |   |   |   +-- PaymentReversalRules.cs
|   |   |   |   \-- StatementOfAccountBuilder.cs
|   |   |   \-- MainTransaction/
|   |   |       +-- IInteractionService.cs
|   |   |       +-- ILeadService.cs
|   |   |       +-- InteractionService.cs
|   |   |       +-- IServiceCaseService.cs
|   |   |       +-- LeadService.cs
|   |   |       +-- PipelineRules.cs
|   |   |       +-- QuickLogPresets.cs
|   |   |       +-- ServiceCaseArchiveRules.cs
|   |   |       \-- ServiceCaseService.cs
|   |   \-- SuperAdmin/
|   |       \-- Platform/
|   |           +-- IPlatformAdminService.cs
|   |           +-- PlatformAdminService.cs
|   |           \-- PlatformRules.cs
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
|   |   |   +-- 20261211063649_AddTenantRegistrations.cs
|   |   |   +-- 20261211063649_AddTenantRegistrations.Designer.cs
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
|   |       +-- 20261210153514_Phase5MessageLogKindTarget.cs
|   |       +-- 20261210153514_Phase5MessageLogKindTarget.Designer.cs
|   |       +-- 20261211034814_CampaignRedesign.cs
|   |       +-- 20261211034814_CampaignRedesign.Designer.cs
|   |       \-- TenantDbContextModelSnapshot.cs
|   +-- Repositories/
|   |   +-- Admin/
|   |   |   +-- Admin/
|   |   |   |   +-- ActionDismissalRepository.cs
|   |   |   |   +-- BranchRepository.cs
|   |   |   |   +-- SettingRepository.cs
|   |   |   |   \-- StaffRepository.cs
|   |   |   \-- DealsPayments/
|   |   |       \-- LandownerPayoutRepository.cs
|   |   +-- Staff/
|   |   |   +-- BusinessIntelligence/
|   |   |   |   \-- BusinessIntelligenceQueries.cs
|   |   |   +-- Campaigns/
|   |   |   |   \-- CampaignRepositories.cs
|   |   |   +-- DataCollection/
|   |   |   |   +-- ContactRepository.cs
|   |   |   |   +-- DuplicateInquiryRepository.cs
|   |   |   |   +-- ExternalReferrerRepository.cs
|   |   |   |   +-- OwnerRepository.cs
|   |   |   |   +-- ParcelPhotoRepository.cs
|   |   |   |   +-- ParcelRepository.cs
|   |   |   |   \-- UtilityRepository.cs
|   |   |   +-- DealsPayments/
|   |   |   |   +-- CommissionRepository.cs
|   |   |   |   +-- CommissionRuleRepository.cs
|   |   |   |   +-- DealRepository.cs
|   |   |   |   +-- DocumentRepository.cs
|   |   |   |   +-- PaymentRepository.cs
|   |   |   |   \-- ReferralBonusRepository.cs
|   |   |   \-- MainTransaction/
|   |   |       +-- InteractionRepository.cs
|   |   |       +-- LeadRepository.cs
|   |   |       +-- ServiceCaseRepository.cs
|   |   |       \-- StageHistoryRepository.cs
|   |   +-- MasterPlatformUnitOfWork.cs
|   |   \-- TenantUnitOfWork.cs
|   +-- Tenancy/
|   |   +-- ConfiguredPipelineStageProvider.cs
|   |   +-- MasterTenantLoginProvisioner.cs
|   |   +-- SessionContext.cs
|   |   +-- SessionStarter.cs
|   |   +-- TenantApiExtensions.cs
|   |   +-- TenantClientExtensions.cs
|   |   +-- TenantConnection.cs
|   |   +-- TenantDbContextFactory.cs
|   |   +-- TenantMigrator.cs
|   |   +-- TenantRequestIdentity.cs
|   |   \-- TenantSession.cs
|   +-- DependencyInjection.cs
|   \-- WayPlot.infrastructure.csproj
+-- WayPlot.Tests/
|   +-- Actions/
|   |   +-- ActionDismissTests.cs
|   |   +-- ActionInboxTests.cs
|   |   +-- ActionRulesTests.cs
|   |   +-- ReminderBellTests.cs
|   |   \-- ReminderPopupTests.cs
|   +-- Admin/
|   |   +-- StaffRolePolicyTests.cs
|   |   +-- TeamStaffCompanyProfileApiTests.cs
|   |   \-- TenantFeaturesTests.cs
|   +-- BusinessIntelligence/
|   |   +-- BiAnalysisAndRangeTests.cs
|   |   +-- BiReportCsvTests.cs
|   |   +-- BiTests.cs
|   |   +-- BusinessIntelligenceActionsCampaignsApiTests.cs
|   |   +-- BusinessIntelligenceScopeTests.cs
|   |   +-- LeadScoringRulesTests.cs
|   |   \-- LeadScoringTests.cs
|   +-- Campaigns/
|   |   +-- CampaignOriginTests.cs
|   |   +-- CampaignsScreenStateTests.cs
|   |   +-- CampaignsViewLayoutTests.cs
|   |   +-- CampaignTests.cs
|   |   \-- MessageLogConstraintTests.cs
|   +-- Common/
|   |   +-- ApiJsonSetConverterTests.cs
|   |   +-- Db1InvariantTests.cs
|   |   +-- SensitiveValueRedactorTests.cs
|   |   \-- TenantReadOnlyPolicyTests.cs
|   +-- DataCollection/
|   |   +-- ApprovedContactVisibilityTests.cs
|   |   +-- ContactApiContractTests.cs
|   |   +-- ContactDetailPresentationTests.cs
|   |   +-- ContactDuplicateConflictDetectorTests.cs
|   |   +-- ContactsM3Tests.cs
|   |   +-- ContactsScreenTests.cs
|   |   +-- ParcelApiContractTests.cs
|   |   +-- ParcelMapTests.cs
|   |   \-- ParcelPhotosApiTests.cs
|   +-- DealsPayments/
|   |   +-- CommissionPresentationTests.cs
|   |   +-- CommissionRulesSaveTests.cs
|   |   +-- CommissionRulesSerializationTests.cs
|   |   +-- CommissionSlotHostTests.cs
|   |   +-- CommissionViewTests.cs
|   |   +-- DealActionPresentationTests.cs
|   |   +-- DealMoneyRulesTests.cs
|   |   +-- DealsCommissionsPayoutsDocumentsApiTests.cs
|   |   +-- DealSlotHostTests.cs
|   |   +-- DealsM6Tests.cs
|   |   +-- DealStatusRefreshEventTests.cs
|   |   +-- DocumentFileRulesTests.cs
|   |   +-- Fix2L1Tests.cs
|   |   +-- Fix2L2Tests.cs
|   |   \-- LandownerPayoutRulesTests.cs
|   +-- MainTransaction/
|   |   +-- ClosedLeadSaleRuleTests.cs
|   |   +-- Fix2L3Tests.cs
|   |   +-- Fix2L4Tests.cs
|   |   +-- InteractionDirectionTests.cs
|   |   +-- LeadsPipelineInteractionsServiceCasesApiTests.cs
|   |   +-- PipelineStageConfigurationTests.cs
|   |   +-- PipelineSummaryTests.cs
|   |   \-- ServiceCaseTests.cs
|   +-- Platform/
|   |   \-- PlatformAdminTests.cs
|   +-- UI/
|   |   +-- FieldRowTests.cs
|   |   +-- Fix1UiTests.cs
|   |   +-- Fix3UiTests.cs
|   |   +-- M8DialogTests.cs
|   |   +-- ModuleAccessTests.cs
|   |   +-- ScreenExtensionHostTests.cs
|   |   +-- ScreenExtensionTests.cs
|   |   +-- ShellExtensionSlotTests.cs
|   |   +-- ShellM2Tests.cs
|   |   +-- ShellTestDoubles.cs
|   |   +-- ShellVisibilityCharacterizationTests.cs
|   |   +-- StatusStyleRegistryTests.cs
|   |   +-- StructuralSmokeTests.cs
|   |   \-- ValidationRulesTests.cs
|   \-- WayPlot.Tests.csproj
+-- .gitignore
+-- AGENTS.md
+-- tenant_schema.sql
+-- wayplot_context.txt
+-- WayPlot_CRM_Documentation_v3txt.txt
\-- wayplot_ui_context.txt
