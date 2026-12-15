using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.Api.Admin;
using WayPlot.Api.Auth;
using WayPlot.Api.DataCollection;
using WayPlot.Api.Platform;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Contracts.SuperAdmin.Platform;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using WayPlot.Shell;
using WayPlot.UI.Maps;
using Xunit;

namespace WayPlot.Tests.Common;

/// <summary>
/// Pins the API-switches-on configuration, interface-only presenter wiring, API-down failure
/// wording, pipeline stage cache invalidation, and request-scoped DI resolution in WayPlot.api.
/// </summary>
public sealed class ApiSwitchesAndOutageTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private static readonly string[] ExpectedApiFlags =
    [
        "UseParcelApi",
        "UseContactsApi",
        "UseLeadsApi",
        "UsePipelineApi",
        "UseInteractionsApi",
        "UseServiceCasesApi",
        "UseDealsApi",
        "UseCommissionsApi",
        "UsePayoutsApi",
        "UseDocumentsApi",
        "UseStaffApi",
        "UseCompanyProfileApi",
        "UseBusinessIntelligenceApi",
        "UseActionsApi",
        "UseCampaignsApi",
        "UseParcelPhotosApi",
        "UseBranchesApi"
    ];

    [Fact]
    public void Desktop_appsettings_enables_all_sixteen_api_switches_and_valid_base_url()
    {
        var path = Path.Combine(FindRepoRoot(), "WayPlot", "appsettings.json");
        Assert.True(File.Exists(path), $"Expected desktop config at {path}.");

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var api = document.RootElement.GetProperty("Api");

        var baseUrl = api.GetProperty("BaseUrl").GetString();
        Assert.True(Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri));
        Assert.True(uri!.Scheme is "http" or "https");

        foreach (var flag in ExpectedApiFlags)
        {
            Assert.True(api.TryGetProperty(flag, out var value), $"Missing Api:{flag} in appsettings.json.");
            Assert.Equal(JsonValueKind.True, value.ValueKind);
        }
    }

    [Fact]
    public void Every_registered_module_builds_from_interfaces_without_concrete_parcel_service()
    {
        var user = new FakeCurrentUser(Roles.TenantAdmin, Tier.C);
        var features = new FakeTenantFeatures();
        var access = new TenantAccessPolicy(user);

        // Register ONLY the I*Service interfaces (and intentionally direct ContactImportService).
        // Concrete ParcelService and all other flagged concrete services are omitted so any presenter
        // that bypasses its Api:Use*Api interface immediately fails this test.
        var services = new Dictionary<Type, object>
        {
            [typeof(ICurrentUser)] = user,
            [typeof(ITenantFeatures)] = features,
            [typeof(TenantAccessPolicy)] = access,
            [typeof(IPipelineStageProvider)] = new DefaultPipelineStageProvider(),
            [typeof(ContactImportService)] = RuntimeHelpers.GetUninitializedObject(typeof(ContactImportService)),
            [typeof(IParcelService)] = RuntimeHelpers.GetUninitializedObject(typeof(ParcelService)),
            [typeof(IParcelAdminService)] = RuntimeHelpers.GetUninitializedObject(typeof(ParcelAdminService)),
            [typeof(IContactService)] = RuntimeHelpers.GetUninitializedObject(typeof(ContactService)),
            [typeof(ILeadService)] = RuntimeHelpers.GetUninitializedObject(typeof(LeadService)),
            [typeof(IPipelineConfigService)] = RuntimeHelpers.GetUninitializedObject(typeof(PipelineConfigService)),
            [typeof(ILeadScoringRulesService)] = new LeadScoringRulesService(null!, user, access, null!, features, null!),
            [typeof(IInteractionService)] = RuntimeHelpers.GetUninitializedObject(typeof(InteractionService)),
            [typeof(IServiceCaseService)] = RuntimeHelpers.GetUninitializedObject(typeof(ServiceCaseService)),
            [typeof(IDealService)] = RuntimeHelpers.GetUninitializedObject(typeof(DealService)),
            [typeof(ICommissionService)] = RuntimeHelpers.GetUninitializedObject(typeof(CommissionService)),
            [typeof(ILandownerPayoutService)] = RuntimeHelpers.GetUninitializedObject(typeof(LandownerPayoutService)),
            [typeof(IDocumentService)] = RuntimeHelpers.GetUninitializedObject(typeof(DocumentService)),
            [typeof(IStaffService)] = RuntimeHelpers.GetUninitializedObject(typeof(StaffService)),
            [typeof(IBranchService)] = new BranchService(null!, user, access, features, null!, null!),
            [typeof(ICompanyProfileService)] = RuntimeHelpers.GetUninitializedObject(typeof(CompanyProfileService)),
            [typeof(IBusinessIntelligenceService)] = RuntimeHelpers.GetUninitializedObject(typeof(BusinessIntelligenceService)),
            [typeof(IActionInboxService)] = RuntimeHelpers.GetUninitializedObject(typeof(ActionInboxService)),
            [typeof(IActionRulesService)] = new ActionRulesService(null!, user, access, null!, features, null!),
            [typeof(IMessageService)] = RuntimeHelpers.GetUninitializedObject(typeof(MessageService)),
            [typeof(ICampaignService)] = RuntimeHelpers.GetUninitializedObject(typeof(CampaignService)),
            [typeof(IParcelPhotoService)] = RuntimeHelpers.GetUninitializedObject(typeof(ParcelPhotoService)),
            [typeof(IPlatformAdminService)] = RuntimeHelpers.GetUninitializedObject(typeof(PlatformAdminService))
        };

        var modules = AppModules.Build(new DictionaryServices(services), MapTileOptions.Default);
        Assert.NotEmpty(modules);
        foreach (var module in modules)
        {
            using var view = module.Factory();
            Assert.NotNull(view);
        }
    }

    [Fact]
    public async Task ApiPipelineConfigService_invalidates_stage_cache_only_after_successful_save()
    {
        var stages = new SpyPipelineStageProvider();
        var request = new PipelineStageSaveRequest(1, PipelineStageDefinition.Defaults);

        var okJson = JsonSerializer.Serialize(
            ServiceResultEnvelope<PipelineStageConfigSnapshot>.From(
                ServiceResult<PipelineStageConfigSnapshot>.Success(
                    new PipelineStageConfigSnapshot(null, []), "Pipeline stages saved.")),
            ApiJson.Options);
        var okService = new ApiPipelineConfigService(
            HttpReturning(_ => JsonOk(okJson)), DummyAuth(), stages);

        var saved = await okService.SaveAsync(request);
        Assert.True(saved.Ok);
        Assert.Equal(1, stages.InvalidateCount);

        var failJson = JsonSerializer.Serialize(
            ServiceResultEnvelope<PipelineStageConfigSnapshot>.From(
                ServiceResult<PipelineStageConfigSnapshot>.Fail("Version conflict.")),
            ApiJson.Options);
        var failService = new ApiPipelineConfigService(
            HttpReturning(_ => JsonOk(failJson)), DummyAuth(), stages);

        var failed = await failService.SaveAsync(request);
        Assert.False(failed.Ok);
        Assert.Equal(1, stages.InvalidateCount);

        // Also confirm DI resolves IPipelineStageProvider into ApiPipelineConfigService.
        var collection = new ServiceCollection();
        collection.AddSingleton(HttpReturning(_ => JsonOk(okJson)));
        collection.AddSingleton(DummyAuth());
        collection.AddSingleton<IPipelineStageProvider>(stages);
        collection.AddSingleton<ApiPipelineConfigService>();
        await using var provider = collection.BuildServiceProvider();
        var resolved = provider.GetRequiredService<ApiPipelineConfigService>();

        var diSaved = await resolved.SaveAsync(request);
        Assert.True(diSaved.Ok);
        Assert.Equal(2, stages.InvalidateCount);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task ApiCall_maps_gateway_outage_statuses_to_unreachable(HttpStatusCode status)
    {
        var client = new ApiParcelService(
            HttpReturning(_ => Task.FromResult(new HttpResponseMessage(status))),
            DummyAuth());

        var result = await client.ListAsync();

        Assert.False(result.Ok);
        Assert.Equal("Could not reach the server. Check the connection and try again.", result.Message);
    }

    [Fact]
    public async Task ApiCall_maps_timeout_forbidden_unauthorized_and_network_errors_cleanly()
    {
        var timedOut = new ApiParcelService(
            HttpReturning(_ => throw new TaskCanceledException("Simulated timeout.")),
            DummyAuth());
        var timeoutResult = await timedOut.ListAsync();
        Assert.False(timeoutResult.Ok);
        Assert.Equal("Could not reach the server. Check the connection and try again.", timeoutResult.Message);

        var refused = new ApiParcelService(
            HttpReturning(_ => throw new HttpRequestException("Connection refused.")),
            DummyAuth());
        var refusedResult = await refused.ListAsync();
        Assert.False(refusedResult.Ok);
        Assert.Equal("Could not reach the server. Check the connection and try again.", refusedResult.Message);

        var forbidden = new ApiParcelService(
            HttpReturning(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))),
            DummyAuth());
        Assert.Equal("You do not have permission to do that.", (await forbidden.ListAsync()).Message);

        var expired = new ApiParcelService(
            HttpReturning(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))),
            DummyAuth());
        Assert.Equal("Your session expired. Sign in again.", (await expired.ListAsync()).Message);
    }

    [Fact]
    public async Task RegistrationClient_and_AuthClient_fail_cleanly_when_api_is_down()
    {
        var offlineRegistration = new RegistrationClient(
            HttpReturning(_ => throw new HttpRequestException("Connection refused.")));
        var plansResult = await offlineRegistration.LoadPlansAsync();
        Assert.False(plansResult.Ok);
        Assert.Equal("Could not reach the server. Check the connection and try again.", plansResult.Message);

        var registrationRequest = new TenantRegistrationRequest(
            "Acme Realty", "Ana Cruz", "ana@acme.test", "09171234567", Guid.NewGuid(), "PAY-100");
        var timedOutRegistration = new RegistrationClient(
            HttpReturning(_ => throw new OperationCanceledException("Simulated timeout.")));
        var submitResult = await timedOutRegistration.SubmitAsync(registrationRequest);
        Assert.False(submitResult.Ok);
        Assert.Equal("Could not reach the server. Check the connection and try again.", submitResult.Message);

        var rateLimited = new RegistrationClient(
            HttpReturning(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests))));
        var limitedResult = await rateLimited.SubmitAsync(registrationRequest);
        Assert.False(limitedResult.Ok);
        Assert.Equal("Too many registration requests. Wait a few minutes and try again.", limitedResult.Message);

        var offlineAuth = new AuthClient(
            HttpReturning(_ => throw new TaskCanceledException("Simulated timeout.")));
        var createResult = await offlineAuth.CreateStaffAccountAsync(
            new CreateStaffAccountRequest("admin.a", "Secret123!", "new.a", "New User", Roles.Agent, "Temp1234!"));
        Assert.False(createResult.Ok);
        Assert.Equal("Could not reach the server. Start the API and try again.", createResult.Message);
    }

    [Fact]
    public async Task WayPlot_api_request_scoped_graph_resolves_every_service_interface()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();

        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();

        Type[] expectedInterfaces =
        [
            typeof(IParcelService),
            typeof(IParcelAdminService),
            typeof(IContactService),
            typeof(ILeadService),
            typeof(IPipelineConfigService),
            typeof(ILeadScoringRulesService),
            typeof(IInteractionService),
            typeof(IServiceCaseService),
            typeof(IDealService),
            typeof(ICommissionService),
            typeof(ILandownerPayoutService),
            typeof(IDocumentService),
            typeof(IStaffService),
            typeof(IBranchService),
            typeof(ICompanyProfileService),
            typeof(IBusinessIntelligenceService),
            typeof(IActionInboxService),
            typeof(IActionRulesService),
            typeof(IMessageService),
            typeof(ICampaignService),
            typeof(IParcelPhotoService),
            typeof(IPlatformAdminService)
        ];

        foreach (var serviceType in expectedInterfaces)
        {
            var resolved = scope.ServiceProvider.GetRequiredService(serviceType);
            Assert.NotNull(resolved);
        }
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static HttpClient HttpReturning(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) =>
        new(new StubHandler(respond)) { BaseAddress = new Uri("http://127.0.0.1:5039/") };

    private static AuthClient DummyAuth() =>
        new(HttpReturning(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))));

    private static Task<HttpResponseMessage> JsonOk(string json) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "WayPlot", "appsettings.json")))
                return directory.FullName;
            directory = directory.Parent;
        }
        throw new InvalidOperationException(
            $"Could not locate repository root from {AppContext.BaseDirectory}.");
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request);
    }

    private sealed class SpyPipelineStageProvider : IPipelineStageProvider
    {
        public int InvalidateCount { get; private set; }
        public Task EnsureLoadedAsync() => Task.CompletedTask;
        public IReadOnlyList<PipelineStageInfo> GetStages() => PipelineStageDefinition.GetStages(PipelineStageDefinition.Defaults);
        public IReadOnlyList<PipelineStageSetting> GetConfiguration() => PipelineStageDefinition.Defaults;
        public string GetDisplayName(LeadStage stage) => PipelineStageDefinition.GetDisplayName(stage, PipelineStageDefinition.Defaults);
        public LeadStage ClosingStage => PipelineStageDefinition.ClosingStage(PipelineStageDefinition.Defaults);
        public Task<IReadOnlyList<PipelineStageAdminInfo>> GetAllForAdminAsync() =>
            Task.FromResult<IReadOnlyList<PipelineStageAdminInfo>>([]);
        public void Invalidate() => InvalidateCount++;
        public void ClearCache() => InvalidateCount++;
    }

    private sealed class DictionaryServices(IReadOnlyDictionary<Type, object> values) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            values.TryGetValue(serviceType, out var value) ? value : null;
    }

    private sealed class FakeCurrentUser(string role, Tier? tier) : ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid();
        public string UserName => "tester";
        public Guid? TenantId => Guid.NewGuid();
        public Guid? BranchId => Guid.NewGuid();
        public string Role => role;
        public Tier? Tier => tier;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class FakeTenantFeatures : ITenantFeatures
    {
        public bool DataCollection => true;
        public bool MainTransaction => true;
        public bool DealsPayments => true;
        public bool BusinessIntelligence => true;
        public bool Actions => true;
        public bool Branching => true;
        public bool Parcels => true;
        public bool Contacts => true;
        public bool Leads => true;
        public bool Pipeline => true;
        public bool Deals => true;
        public bool Commissions => true;
        public bool Campaigns => true;
        public bool ActionInbox => true;
        public bool AdminReview => true;
        public bool Team => true;
        public bool ServiceCases => true;
    }
}
