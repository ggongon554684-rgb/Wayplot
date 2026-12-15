using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.infrastructure;
using WayPlot.UI;
using WayPlot.Api.Auth;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.Presenters.Admin.Admin;
using WayPlot.Presenters.Shared.Actions;
using WayPlot.Presenters.Shared.Branching;
using WayPlot.Presenters.Shared.BusinessIntelligence;
using WayPlot.Presenters.Shared.Campaigns;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Presenters.Shared.DealsPayments;
using WayPlot.Presenters.Shared.MainTransaction;
using WayPlot.UI.Access;
using WayPlot.UI.Maps;
using WayPlot.Views.Admin.Admin;
using WayPlot.Views.Shared.Actions;
using WayPlot.Views.Shared.Branching;
using WayPlot.Views.Shared.BusinessIntelligence;
using WayPlot.Views.Shared.Campaigns;
using WayPlot.Views.Shared.Common;
using WayPlot.Views.Shared.DataCollection;
using WayPlot.Views.Shared.DealsPayments;
using WayPlot.Views.Shared.MainTransaction;
using WayPlot.Views.SuperAdmin.AdminPanel;

namespace WayPlot.Shell;

/// <summary>
/// The one registration place for Tier A shell modules. Factories are the existing Program.cs
/// factories, moved here unchanged; keys are exactly the existing view keys.
/// </summary>
public static class AppModules
{
    public static IReadOnlyList<AppModuleDescriptor> Build(
        IServiceProvider services,
        MapTileOptions mapTileOptions) =>
    [
        AppModuleDescriptor.Create(
                "parcel-map", "Parcel map", NavSection.Main, 10, Tier.A,
                () =>
                {
                    var view = new ParcelMapView();
                    view.ConfigureMapTiles(mapTileOptions);
                    view.Presenter = new ParcelMapPresenter(
                        view, services.GetRequiredService<IParcelService>(), services.GetRequiredService<ILeadService>(),
                        services.GetRequiredService<IDealService>(),
                        services.GetRequiredService<IContactService>(), services.GetRequiredService<IInteractionService>(),
                        services.GetRequiredService<IParcelPhotoService>(),
                        services.GetRequiredService<IDocumentService>(),
                        services.GetRequiredService<TenantAccessPolicy>(),
                        services.GetRequiredService<ICurrentUser>(),
                        services.GetRequiredService<ITenantFeatures>(),
                        services.GetRequiredService<ICampaignService>(),
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<IParcelAdminService>());
                    view.DocumentsDialogFactory = () => services.GetRequiredService<DocumentsDialog>();
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager, Roles.Agent)
            .WithFeature(features => features.Parcels && features.DataCollection),

        AppModuleDescriptor.Create(
                "contacts", "Contacts", NavSection.Main, 20, Tier.A,
                () =>
                {
                    var view = new ContactsView();
                    view.Presenter = new ContactsPresenter(
                        view,
                        services.GetRequiredService<IContactService>(),
                        services.GetRequiredService<ContactImportService>(),
                        services.GetRequiredService<ILeadService>(),
                        services.GetRequiredService<IParcelService>(),
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<IDealService>(),
                        services.GetRequiredService<IDocumentService>(),
                        services.GetRequiredService<ICurrentUser>(),
                        services.GetRequiredService<ITenantFeatures>(),
                        services.GetRequiredService<TenantAccessPolicy>(),
                        services.GetRequiredService<IPipelineStageProvider>(),
                        services.GetRequiredService<ICampaignService>(),
                        services.GetRequiredService<IServiceCaseService>());
                    view.DocumentsDialogFactory = () => services.GetRequiredService<DocumentsDialog>();
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager, Roles.Agent)
            .WithFeature(features => features.Contacts && features.DataCollection),

        AppModuleDescriptor.Create(
                "pipeline-summary", "Pipeline summary", NavSection.Main, 30, Tier.A,
                () =>
                {
                    var view = new PipelineSummaryView();
                    view.Presenter = new PipelineSummaryPresenter(
                        view,
                        services.GetRequiredService<ILeadService>(),
                        services.GetRequiredService<IParcelService>(),
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<IPipelineConfigService>(),
                        services.GetRequiredService<ILeadScoringRulesService>(),
                        services.GetRequiredService<ICurrentUser>(),
                        services.GetRequiredService<ITenantFeatures>(),
                        services.GetRequiredService<IServiceCaseService>());
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager, Roles.Agent)
            .WithFeature(features => features.Pipeline && features.MainTransaction),

        AppModuleDescriptor.Create(
                "deals", "Deals & payments", NavSection.Main, 40, Tier.A,
                () =>
                {
                    var view = new DealsView();
                    view.Presenter = new DealsPresenter(
                        view,
                        services.GetRequiredService<IDealService>(),
                        services.GetRequiredService<ILandownerPayoutService>(),
                        services.GetRequiredService<IDocumentService>(),
                        services.GetRequiredService<ICurrentUser>(),
                        services.GetRequiredService<IPipelineStageProvider>(),
                        services.GetRequiredService<ITenantFeatures>(),
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<ICompanyProfileService>());
                    view.DocumentsDialogFactory = () => services.GetRequiredService<DocumentsDialog>();
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager)
            .WithFeature(features => features.Deals && features.DealsPayments),

        AppModuleDescriptor.Create(
                "commissions", "Commissions", NavSection.Main, 50, Tier.A,
                () =>
                {
                    var view = new CommissionsView();
                    view.Presenter = new CommissionsPresenter(
                        view,
                        services.GetRequiredService<ICommissionService>(),
                        services.GetRequiredService<ICurrentUser>(),
                        services.GetRequiredService<ITenantFeatures>(),
                        services.GetRequiredService<ICompanyProfileService>(),
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<IParcelService>());
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager, Roles.Agent)
            .WithFeature(features => features.Commissions && features.DealsPayments),

        AppModuleDescriptor.Create(
                "intelligence", "Business intelligence", NavSection.Intelligence, 10, Tier.B,
                () =>
                {
                    var view = new BusinessIntelligenceView();
                    view.ConfigureMapTiles(mapTileOptions);
                    view.Presenter = new BusinessIntelligencePresenter(
                        view,
                        services.GetRequiredService<IBusinessIntelligenceService>());
                    // Drafting a campaign is Agent work, so a Tenant Admin is not offered the
                    // dashboard's "Create campaign from this" at all.
                    view.CanCreateCampaign =
                        services.GetRequiredService<TenantAccessPolicy>().CanOperationalWork;
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager)
            .WithFeature(features => features.BusinessIntelligence),

        // The Agent's reduced dashboard. Same view and calculator, forced to the caller by the service,
        // with no agent filter and no "Top agents" chart.
        AppModuleDescriptor.Create(
                "my-performance", "My performance", NavSection.Intelligence, 20, Tier.B,
                () =>
                {
                    var view = new BusinessIntelligenceView { Personal = true };
                    view.ConfigureMapTiles(mapTileOptions);
                    view.Presenter = new BusinessIntelligencePresenter(
                        view,
                        services.GetRequiredService<IBusinessIntelligenceService>());
                    // An Agent drafts campaigns, so the hand-off works on their own dashboard.
                    view.CanCreateCampaign =
                        services.GetRequiredService<TenantAccessPolicy>().CanOperationalWork;
                    return view;
                },
                Roles.Agent)
            .WithFeature(features => features.BusinessIntelligence),

        AppModuleDescriptor.Create(
                "actions", "Actions", NavSection.Actions, 10, Tier.B,
                () =>
                {
                    var view = new ActionsView();
                    view.Presenter = new ActionInboxPresenter(
                        view,
                        services.GetRequiredService<IActionInboxService>(),
                        services.GetRequiredService<IActionRulesService>(),
                        services.GetRequiredService<IMessageService>());
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager, Roles.Agent)
            .WithFeature(features => features.Actions && features.ActionInbox),

        AppModuleDescriptor.Create(
                "campaigns", "Campaigns", NavSection.Actions, 20, Tier.B,
                () =>
                {
                    var view = new CampaignsView();
                    view.Presenter = new CampaignsPresenter(
                        view,
                        services.GetRequiredService<ICampaignService>(),
                        services.GetRequiredService<IParcelService>());
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager, Roles.Agent)
            .WithFeature(features => features.Campaigns && features.Actions),

        AppModuleDescriptor.Create(
                "branches", "Branches & splits", NavSection.Branches, 10, Tier.C,
                () =>
                {
                    var view = new BranchesView();
                    view.Presenter = new BranchesPresenter(
                        view,
                        services.GetRequiredService<IBranchService>());
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager)
            .WithFeature(features => features.Branching),

        AppModuleDescriptor.Create(
                "team", "Team", NavSection.Admin, 10, Tier.A,
                () =>
                {
                    var view = new TeamAdminView();
                    view.Presenter = new TeamAdminPresenter(
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<ILeadService>(),
                        services.GetRequiredService<IContactService>(),
                        services.GetRequiredService<IParcelService>(),
                        services.GetRequiredService<ICompanyProfileService>(),
                        services.GetRequiredService<ITenantFeatures>().Branching,
                        services.GetRequiredService<ICurrentUser>().UserId,
                        services.GetRequiredService<ICurrentUser>().Role == Roles.TenantAdmin);
                    view.CurrentUsername = services.GetRequiredService<ICurrentUser>().UserName;
                    if (services.GetService<AuthClient>() is { } auth)
                        view.AddUserHandler = request => auth.CreateStaffAccountAsync(request);
                    return view;
                },
                Roles.TenantAdmin, Roles.BranchManager)
            .WithFeature(features => features.Team && features.DataCollection),

        AppModuleDescriptor.Create(
                "review", "Review", NavSection.Admin, 20, Tier.A,
                () =>
                {
                    var view = new AdminReviewView();
                    view.Presenter = new AdminReviewPresenter(
                        services.GetRequiredService<IDealService>(),
                        services.GetRequiredService<ICommissionService>(),
                        services.GetRequiredService<IPipelineStageProvider>(),
                        services.GetRequiredService<IServiceCaseService>(),
                        services.GetRequiredService<IStaffService>(),
                        services.GetRequiredService<IDocumentService>());
                    view.DocumentsDialogFactory = () => services.GetRequiredService<DocumentsDialog>();
                    return view;
                },
                Roles.TenantAdmin)
            .WithFeature(features => features.AdminReview && features.DealsPayments),

        AppModuleDescriptor.Create(
                "admin-panel", "Admin Panel", NavSection.Admin, 30, Tier.A,
                () =>
                {
                    var view = new AdminPanelView();
                    view.Service = services.GetRequiredService<IPlatformAdminService>();
                    return view;
                },
                Roles.SuperAdmin)
            .WithPlatformOnly()
    ];
}
