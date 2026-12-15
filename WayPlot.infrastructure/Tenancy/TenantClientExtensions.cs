using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.infrastructure.Common;
using WayPlot.infrastructure.Data.Seed;
using WayPlot.infrastructure.Events;
using WayPlot.infrastructure.Messaging;
using WayPlot.infrastructure.Repositories;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.infrastructure.Repositories.Staff.BusinessIntelligence;

namespace WayPlot.infrastructure.Tenancy;

public static class TenantClientExtensions
{
    /// <summary>Registers only what the WinForms app needs. No Master connection string, no Identity, no migrator.
    /// serverName comes from "Tenancy:ServerName" in the app's appsettings.json.</summary>
    public static IServiceCollection AddWayPlotTenantClient(this IServiceCollection services, string serverName)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<SessionContext>();
        services.AddSingleton<ICurrentUser>(sp => sp.GetRequiredService<SessionContext>());
        services.AddSingleton<ConfiguredPipelineStageProvider>();
        services.AddSingleton<IPipelineStageProvider>(sp =>
            sp.GetRequiredService<ConfiguredPipelineStageProvider>());
        services.AddSingleton<IDomainEventHandler<PipelineConfigChanged>>(sp =>
            sp.GetRequiredService<ConfiguredPipelineStageProvider>());
        services.AddSingleton<TenantAccessPolicy>();
        services.AddSingleton(new TenantSession(serverName));
        services.AddSingleton<ITenantDbContextFactory, TenantDbContextFactory>();
        services.AddSingleton<ITenantUnitOfWorkFactory, TenantUnitOfWorkFactory>();
        services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddSingleton<SessionStarter>();

        // The plan's feature switches. Bound to the live session, so the tier is read on every access
        // instead of being captured when a singleton service is constructed (before or after login).
        services.AddTransient<ITenantFeatures>(sp =>
            new TenantFeatures(sp.GetRequiredService<ICurrentUser>()));

        // The services keep no state: each operation opens its own unit of work.
        services.AddSingleton<ContactService>();
        services.AddSingleton<ContactImportService>();
        services.AddSingleton<ParcelService>();
        services.AddSingleton<ParcelAdminService>();
        services.AddSingleton<ParcelPhotoService>();
        services.AddSingleton<DocumentService>();
        services.AddSingleton<LeadService>();
        services.AddSingleton<InteractionService>();
        services.AddSingleton<ServiceCaseService>();
        services.AddSingleton<CommissionService>();
        services.AddSingleton<LandownerPayoutService>();
        services.AddSingleton<PipelineConfigService>();
        services.AddSingleton<DealService>();
        services.AddSingleton<StaffService>();
        services.AddSingleton<BranchService>();
        services.AddSingleton<CompanyProfileService>();
        services.AddSingleton<IBusinessIntelligenceQueries, BusinessIntelligenceQueries>();
        services.AddSingleton<BusinessIntelligenceService>();
        services.AddSingleton<LeadScoringRulesService>();
        services.AddSingleton<ActionInboxService>();
        services.AddSingleton<ActionRulesService>();
        services.AddSingleton<IMessageSender, ManualHandoffSender>();
        services.AddSingleton<ICampaignScoringRules, CampaignScoringRules>();
        services.AddSingleton<CampaignService>();
        services.AddSingleton<MessageService>();
        services.AddSingleton<TenantSeeder>();
        return services;
    }
}
