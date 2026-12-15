using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WayPlot.domain.Common;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Events;
using WayPlot.infrastructure.Messaging;
using WayPlot.infrastructure.Repositories;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Repositories.SuperAdmin.Platform;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.infrastructure.Repositories.Staff.BusinessIntelligence;

namespace WayPlot.infrastructure.Tenancy;

/// <summary>
/// The request-scoped service graph for WayPlot.api. Nothing registered here holds a user, a tenant
/// or a connection between requests: the HTTP middleware fills one <see cref="ApiCurrentUser"/> and
/// one <see cref="TenantRequestState"/> per request, and every tenant object is built from those.
/// </summary>
public static class TenantApiExtensions
{
    public static IServiceCollection AddWayPlotTenantApi(this IServiceCollection services)
    {
        // One identity and one connection string per request, never shared.
        services.AddScoped<ApiCurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<ApiCurrentUser>());
        services.AddScoped<TenantRequestState>();

        // AddWayPlotInfrastructure registers a singleton context factory for startup work. A singleton
        // that captures ICurrentUser cannot coexist with the request-scoped user, and the container
        // validates shadowed descriptors too, so the singleton is replaced rather than overlapped.
        services.RemoveAll<ITenantDbContextFactory>();

        // The context and unit of work are scoped to the request's identity and its tenant.
        services.AddScoped<ITenantDbContextFactory>(sp => new TenantDbContextFactory(
            sp.GetRequiredService<ICurrentUser>(),
            sp.GetRequiredService<IClock>()));
        services.AddScoped<ITenantUnitOfWorkFactory>(sp => new ApiTenantUnitOfWorkFactory(
            sp.GetRequiredService<ITenantDbContextFactory>(),
            sp.GetRequiredService<TenantRequestState>()));

        services.AddScoped<TenantAccessPolicy>();
        services.AddScoped<ITenantFeatures>(sp => new TenantFeatures(sp.GetRequiredService<ICurrentUser>()));

        // A scoped stage provider keeps its cache for the length of one request only, so no stage
        // name from one tenant can be served to another.
        services.AddScoped<ConfiguredPipelineStageProvider>();
        services.AddScoped<IPipelineStageProvider>(sp => sp.GetRequiredService<ConfiguredPipelineStageProvider>());
        services.AddScoped<IDomainEventHandler<PipelineConfigChanged>>(
            sp => sp.GetRequiredService<ConfiguredPipelineStageProvider>());
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        services.AddScoped<ParcelService>();
        services.AddScoped<IParcelService>(sp => sp.GetRequiredService<ParcelService>());
        services.AddScoped<ParcelAdminService>();
        services.AddScoped<IParcelAdminService>(sp => sp.GetRequiredService<ParcelAdminService>());

        // The contacts screen's service. Same scoped collaborators as ParcelService, so the row
        // scope an Agent or Branch Manager gets is the one their own request identity produces.
        services.AddScoped<ContactService>();
        services.AddScoped<IContactService>(sp => sp.GetRequiredService<ContactService>());

        // Phase 2a: Leads, pipeline configuration/scoring rules, interactions, and ServiceCases.
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<LeadService>();
        services.AddScoped<ILeadService>(sp => sp.GetRequiredService<LeadService>());
        services.AddScoped<PipelineConfigService>();
        services.AddScoped<IPipelineConfigService>(sp => sp.GetRequiredService<PipelineConfigService>());
        services.AddScoped<LeadScoringRulesService>();
        services.AddScoped<ILeadScoringRulesService>(sp => sp.GetRequiredService<LeadScoringRulesService>());
        services.AddScoped<InteractionService>();
        services.AddScoped<IInteractionService>(sp => sp.GetRequiredService<InteractionService>());
        services.AddScoped<ServiceCaseService>();
        services.AddScoped<IServiceCaseService>(sp => sp.GetRequiredService<ServiceCaseService>());

        // Phase 2b: Deals, payments, commissions, landowner payouts, and documents.
        services.AddScoped<CommissionService>();
        services.AddScoped<ICommissionService>(sp => sp.GetRequiredService<CommissionService>());
        services.AddScoped<DealService>();
        services.AddScoped<IDealService>(sp => sp.GetRequiredService<DealService>());
        services.AddScoped<LandownerPayoutService>();
        services.AddScoped<ILandownerPayoutService>(sp => sp.GetRequiredService<LandownerPayoutService>());
        services.AddScoped<DocumentService>();
        services.AddScoped<IDocumentService>(sp => sp.GetRequiredService<DocumentService>());

        // Phase 2c: Team/staff, branches, and company profile (Admin Review & reassignment compose
        // IDealService, ICommissionService, IServiceCaseService, ILeadService, IParcelService, and IStaffService).
        services.AddScoped<StaffService>();
        services.AddScoped<IStaffService>(sp => sp.GetRequiredService<StaffService>());
        services.AddScoped<BranchService>();
        services.AddScoped<IBranchService>(sp => sp.GetRequiredService<BranchService>());
        services.AddScoped<CompanyProfileService>();
        services.AddScoped<ICompanyProfileService>(sp => sp.GetRequiredService<CompanyProfileService>());

        // Phase 2d: Business Intelligence, Actions (inbox, rules, manual reminder hand-off), and Campaigns.
        services.AddScoped<IBusinessIntelligenceQueries, ApiBusinessIntelligenceQueries>();
        services.AddScoped<BusinessIntelligenceService>();
        services.AddScoped<IBusinessIntelligenceService>(sp => sp.GetRequiredService<BusinessIntelligenceService>());
        services.AddScoped<ActionInboxService>();
        services.AddScoped<IActionInboxService>(sp => sp.GetRequiredService<ActionInboxService>());
        services.AddScoped<ActionRulesService>();
        services.AddScoped<IActionRulesService>(sp => sp.GetRequiredService<ActionRulesService>());
        services.AddScoped<MessageService>();
        services.AddScoped<IMessageService>(sp => sp.GetRequiredService<MessageService>());
        services.AddScoped<IMessageSender, ManualHandoffSender>();
        services.AddScoped<ICampaignScoringRules, CampaignScoringRules>();
        services.AddScoped<CampaignService>();
        services.AddScoped<ICampaignService>(sp => sp.GetRequiredService<CampaignService>());

        // Phase 2e: Parcel photos.
        services.AddScoped<ParcelPhotoService>();
        services.AddScoped<IParcelPhotoService>(sp => sp.GetRequiredService<ParcelPhotoService>());

        // Run SA1: the Admin Panel. Master only: no tenant database is opened by these services,
        // and every method except the public registration refuses every role but Super Admin.
        services.AddScoped<IPlatformUnitOfWorkFactory, MasterPlatformUnitOfWorkFactory>();
        services.AddScoped<ITenantProvisioner, TenantProvisioner>();
        services.AddScoped<ITenantLoginProvisioner, MasterTenantLoginProvisioner>();
        services.AddScoped<IPlatformAdminService>(sp => new PlatformAdminService(
            sp.GetRequiredService<IPlatformUnitOfWorkFactory>(),
            sp.GetRequiredService<ITenantProvisioner>(),
            sp.GetRequiredService<ITenantLoginProvisioner>(),
            sp.GetRequiredService<ICurrentUser>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<IConfiguration>()["Tenancy:ServerName"] ?? "(localdb)\\MSSQLLocalDB",
            TenantMigrator.LatestSchemaVersion));

        // TenantMigrator runs at startup, in its own scope, before any request exists. It keeps the
        // identity startup has always used: the (still empty) SessionContext singleton, not a
        // per-request user. This is why the scoped graph above does not change startup behavior.
        services.AddScoped<TenantMigrator>(sp => new TenantMigrator(
            sp.GetRequiredService<MasterDbContext>(),
            new TenantDbContextFactory(sp.GetRequiredService<SessionContext>(), sp.GetRequiredService<IClock>()),
            sp.GetRequiredService<ILogger<TenantMigrator>>()));

        return services;
    }
}

/// <summary>The mutable per-request session. Filled once by the tenant resolution middleware.</summary>
public sealed class ApiCurrentUser : ICurrentUser
{
    private TenantRequestIdentity? _identity;

    public void Apply(TenantRequestIdentity identity) => _identity = identity;

    public Guid? UserId => _identity?.UserId;
    public string UserName => _identity?.UserName ?? "anonymous";
    public Guid? TenantId => _identity?.TenantId;
    public Guid? BranchId => _identity?.BranchId;
    public string Role => _identity?.Role ?? string.Empty;
    public Tier? Tier => _identity?.Tier;
    public bool IsAuthenticated => _identity is not null;
    public bool ReadOnly => _identity?.ReadOnly ?? false;
    public bool IsSystemOperation => false;
}

/// <summary>The tenant database this request may open. Set by the middleware from the Master row.</summary>
public sealed class TenantRequestState
{
    private string? _connectionString;

    public string? ConnectionString => _connectionString;

    public void Start(string connectionString) => _connectionString = connectionString;

    public string RequireConnectionString() => _connectionString
        ?? throw new InvalidOperationException(
            "No tenant database is open for this request. Sign in and send the bearer token.");
}

/// <summary>One unit of work per operation, opened on this request's tenant connection.</summary>
internal sealed class ApiTenantUnitOfWorkFactory(
    ITenantDbContextFactory dbFactory,
    TenantRequestState state)
    : ITenantUnitOfWorkFactory
{
    public ITenantUnitOfWork Create() =>
        new TenantUnitOfWork(dbFactory.Create(state.RequireConnectionString()));
}

/// <summary>Request-scoped BI query runner bound to this request's tenant connection.</summary>
internal sealed class ApiBusinessIntelligenceQueries(
    ITenantDbContextFactory dbFactory,
    TenantRequestState state)
    : IBusinessIntelligenceQueries
{
    public Task<BiRecords> LoadAsync(
        TenantDataScope scope, Guid? caseAgentFilter = null, Guid? excludedCaseSubjectStaffId = null) =>
        BusinessIntelligenceQueries.LoadCoreAsync(
            dbFactory, state.RequireConnectionString(), scope, caseAgentFilter, excludedCaseSubjectStaffId);
}
