using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;
using WayPlot.Api.Admin;
using WayPlot.Api.Auth;
using WayPlot.Api.BusinessIntelligence;
using WayPlot.api.Controllers.Admin.MainTransaction;
using WayPlot.api.Controllers.Shared.MainTransaction;
using WayPlot.Api.MainTransaction;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.Tests.MainTransaction;

/// <summary>
/// Phase 2a contracts: JWT role refusal on Leads, PipelineConfig, Interactions and ServiceCases
/// controllers, API client routes and enum-as-text serialization, and request-scoped API DI.
/// </summary>
public sealed class LeadsPipelineInteractionsServiceCasesApiTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private const string TenantConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantA;Trusted_Connection=True";

    // ---- Controller role refusal tests ---------------------------------------------------------

    [Theory]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ListAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ListAsync), Roles.BranchManager, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ListAsync), Roles.Agent, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ListAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.GetPipelineBoardAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.GetPipelineBoardAsync), Roles.BranchManager, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.AttachAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.AttachAsync), Roles.BranchManager, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.AttachAsync), Roles.Agent, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.AttachAsync), Roles.TenantAdmin, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.MoveStageAsync), Roles.BranchManager, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.MoveStageAsync), Roles.Agent, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ReassignLeadAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ReassignLeadAsync), Roles.BranchManager, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ReassignLeadAsync), Roles.Agent, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ReassignLeadAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ReassignAllAsync), Roles.Agent, false)]
    [InlineData(typeof(LeadsController), nameof(LeadsController.ReassignAllAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.GetAllForAdminAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.GetAllForAdminAsync), Roles.BranchManager, false)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.GetAllForAdminAsync), Roles.Agent, false)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.GetAllForAdminAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.SaveScoringRulesAsync), Roles.Agent, false)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.SaveScoringRulesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(PipelineConfigController), nameof(PipelineConfigController.SaveScoringRulesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.ListAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.ListAsync), Roles.BranchManager, true)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.LogAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.LogAsync), Roles.BranchManager, false)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.LogAsync), Roles.Agent, true)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.GetContactChannelAsync), Roles.BranchManager, false)]
    [InlineData(typeof(InteractionsController), nameof(InteractionsController.GetContactChannelAsync), Roles.Agent, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ListForPartyAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ListForPartyAsync), Roles.BranchManager, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.RecordAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.RecordAsync), Roles.Agent, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ListArchivedCasesAsync), Roles.Agent, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ListArchivedCasesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ListArchivedCasesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.StartReviewAsync), Roles.Agent, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.StartReviewAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.AssignAsync), Roles.Agent, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ReopenAsync), Roles.Agent, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ArchiveAsync), Roles.Agent, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ArchiveAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ResolveAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ResolveAsync), Roles.Agent, true)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ConvertInquiryToLeadAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ServiceCasesController), nameof(ServiceCasesController.ConvertInquiryToLeadAsync), Roles.Agent, true)]
    public async Task Controllers_enforce_jwt_roles_and_refuse_wrong_roles(
        Type controllerType, string actionName, string role, bool expectedAllowed)
    {
        var method = controllerType.GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        var authorizeAttributes = controllerType.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(method!.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            .ToArray();
        Assert.NotEmpty(authorizeAttributes);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        await using var provider = services.BuildServiceProvider();
        var authService = provider.GetRequiredService<IAuthorizationService>();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();
        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, authorizeAttributes);
        Assert.NotNull(policy);

        var principal = Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.B, role, "user.test");
        var result = await authService.AuthorizeAsync(principal, null, policy!);

        Assert.Equal(expectedAllowed, result.Succeeded);
    }

    [Fact]
    public async Task LeadsController_refuses_mismatched_route_id_on_move_stage()
    {
        var service = new ThrowingLeadService();
        var controller = new LeadsController(service);

        var envelope = await controller.MoveStageAsync(
            Guid.NewGuid(),
            new MoveStageRequest(Guid.NewGuid(), LeadStage.Negotiation, "Note"));

        Assert.False(envelope.Ok);
        Assert.Equal("The lead in the address does not match the lead in the request.", envelope.Message);
    }

    // ---- API client contract tests -------------------------------------------------------------

    [Fact]
    public async Task ApiLeadService_serializes_enums_as_text_and_maps_routes()
    {
        var leadId = Guid.NewGuid();
        var sent = new CapturedRequest();
        var expected = new LeadDto(
            leadId, Guid.NewGuid(), "Ana Cruz", "09171234567", null, LeadSource.WalkIn,
            true, false, Guid.NewGuid(), "Lot 1", LeadStage.Negotiation, "Negotiation",
            false, 500000m, null, DateTime.UtcNow);
        var client = new ApiLeadService(
            HttpReturning(ServiceResult<LeadDto>.Success(expected, "Stage updated."), sent),
            EmptyAuth());

        var moved = await client.MoveStageAsync(new MoveStageRequest(leadId, LeadStage.Negotiation, "Ready"));

        Assert.True(moved.Ok);
        Assert.Equal("Stage updated.", moved.Message);
        Assert.Equal(LeadStage.Negotiation, moved.Value!.Stage);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal($"/api/v1/leads/{leadId}/move-stage", sent.Path);
        Assert.Contains("\"Negotiation\"", sent.Body);

        var boardSent = new CapturedRequest();
        var boardClient = new ApiLeadService(
            HttpReturning(ServiceResult<PipelineBoardDto>.Success(new PipelineBoardDto([])), boardSent),
            EmptyAuth());
        await boardClient.GetPipelineBoardAsync(new PipelineFilter(
            Temperature: LeadTemperature.Hot, HotFirst: true));

        Assert.Equal(HttpMethod.Post, boardSent.Method);
        Assert.Equal("/api/v1/leads/board", boardSent.Path);
        Assert.Contains("\"Hot\"", boardSent.Body);
    }

    [Fact]
    public async Task ApiLeadService_maps_403_forbidden_to_clear_permission_message()
    {
        var http = new HttpClient(new StubHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
        var client = new ApiLeadService(http, EmptyAuth());

        var result = await client.ReassignLeadAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.False(result.Ok);
        Assert.Equal("You do not have permission to do that.", result.Message);
    }

    [Fact]
    public async Task ApiPipelineConfig_and_scoring_rules_clients_hit_admin_routes()
    {
        var configSent = new CapturedRequest();
        var configClient = new ApiPipelineConfigService(
            HttpReturning(ServiceResult<PipelineStageAdminSnapshot>.Success(
                new PipelineStageAdminSnapshot(1, [])), configSent),
            EmptyAuth());

        var adminStages = await configClient.GetAllForAdminAsync();
        Assert.True(adminStages.Ok);
        Assert.Equal(HttpMethod.Get, configSent.Method);
        Assert.Equal("/api/v1/pipeline/config/admin", configSent.Path);

        var rulesSent = new CapturedRequest();
        var rulesSnapshot = new LeadScoringRulesSnapshot(LeadScoringRules.Default, 2, DateTime.UtcNow, "admin.b");
        var adminUser = new StubCurrentUser(Roles.TenantAdmin, Tier.B);
        var rulesClient = new ApiLeadScoringRulesService(
            HttpReturning(ServiceResult<LeadScoringRulesSnapshot>.Success(rulesSnapshot, "Saved."), rulesSent),
            EmptyAuth(),
            adminUser,
            new TenantFeatures(Tier.B));

        Assert.True(rulesClient.CanEdit);
        Assert.Null(rulesClient.EditUnavailableReason);

        var saved = await rulesClient.SaveAsync(new LeadScoringRulesRequest(10, 15, 5, 10, 20, 10, 7, 30, 60, 1));
        Assert.True(saved.Ok);
        Assert.Equal(HttpMethod.Put, rulesSent.Method);
        Assert.Equal("/api/v1/pipeline/config/scoring-rules", rulesSent.Path);

        var agentRulesClient = new ApiLeadScoringRulesService(
            HttpReturning(ServiceResult<LeadScoringRulesSnapshot>.Success(rulesSnapshot), new CapturedRequest()),
            EmptyAuth(),
            new StubCurrentUser(Roles.Agent, Tier.B),
            new TenantFeatures(Tier.B));
        Assert.False(agentRulesClient.CanEdit);
        Assert.Equal(LeadScoringRulesService.NotTenantAdminMessage, agentRulesClient.EditUnavailableReason);
    }

    [Fact]
    public async Task ApiInteractionService_serializes_direction_and_channel_as_text()
    {
        var leadId = Guid.NewGuid();
        var sent = new CapturedRequest();
        var loggedItem = new InteractionListItem(
            Guid.NewGuid(), leadId, DateTime.UtcNow, "Ana Cruz", "Lot 1",
            InteractionType.Inquiry, InteractionChannel.Call, "Called back", null, null,
            InteractionDirection.CustomerToUs);
        var client = new ApiInteractionService(
            HttpReturning(ServiceResult<InteractionListItem>.Success(loggedItem, "Interaction logged."), sent),
            EmptyAuth());

        var logged = await client.LogAsync(new LogInteractionRequest(
            leadId, InteractionLogKinds.Call, InteractionChannel.Call,
            DateTime.UtcNow, "Called back", null, InteractionDirection.CustomerToUs));

        Assert.True(logged.Ok);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/v1/interactions", sent.Path);
        Assert.Contains("\"Call\"", sent.Body);
        Assert.Contains("\"CustomerToUs\"", sent.Body);

        var channelSent = new CapturedRequest();
        var channelClient = new ApiInteractionService(
            HttpReturning(ServiceResult<string>.Success("09171234567"), channelSent),
            EmptyAuth());
        var channel = await channelClient.GetContactChannelAsync(leadId, InteractionChannel.Sms);
        Assert.True(channel.Ok);
        Assert.Equal("09171234567", channel.Value);
        Assert.Equal($"/api/v1/interactions/contact-channel?leadId={leadId}&channel=Sms", channelSent.PathAndQuery);
    }

    [Fact]
    public async Task ApiServiceCaseService_serializes_kind_and_routes_archive_and_convert()
    {
        var caseId = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var parcelId = Guid.NewGuid();
        var sent = new CapturedRequest();
        var item = new ServiceCaseListItem(
            caseId, ServiceCaseKind.Complaint, ServiceCaseStatus.Open,
            contactId, "Ana Cruz", null, null, null, parcelId, "Lot 1", null,
            InteractionChannel.Call, DateTime.UtcNow, 0, "Delayed update", "Details",
            null, Guid.NewGuid(), null, null, null, null, null, 1);

        var recordClient = new ApiServiceCaseService(
            HttpReturning(ServiceResult<ServiceCaseListItem>.Success(item, "Case recorded."), sent),
            EmptyAuth());
        var recorded = await recordClient.RecordAsync(new RecordServiceCaseRequest(
            ServiceCaseKind.Complaint, contactId, null, null, parcelId, null,
            InteractionChannel.Call, DateTime.UtcNow, "Delayed update", "Details", null, null));

        Assert.True(recorded.Ok);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/v1/service-cases", sent.Path);
        Assert.Contains("\"Complaint\"", sent.Body);
        Assert.Contains("\"Call\"", sent.Body);

        var archiveSent = new CapturedRequest();
        var archiveClient = new ApiServiceCaseService(
            HttpReturning(ServiceResult<bool>.Success(true, "Case archived."), archiveSent),
            EmptyAuth());
        var archived = await archiveClient.ArchiveCaseAsync(caseId, "Duplicate entry");
        Assert.True(archived.Ok);
        Assert.Equal($"/api/v1/service-cases/{caseId}/archive", archiveSent.Path);
        Assert.Contains("Duplicate entry", archiveSent.Body);

        var partySent = new CapturedRequest();
        var partyClient = new ApiServiceCaseService(
            HttpReturning(ServiceResult<IReadOnlyList<ServiceCaseListItem>>.Success([item]), partySent),
            EmptyAuth());
        var listed = await partyClient.ListForPartyAsync(contactId, null);
        Assert.True(listed.Ok);
        Assert.Equal($"/api/v1/service-cases/party?contactId={contactId}", partySent.PathAndQuery);
    }

    [Fact]
    public async Task Scoped_api_graph_resolves_all_phase_2a_services_per_request()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
            .Apply(TenantRequestIdentity.FromClaims(
                Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.B, Roles.Agent, "ana.b"),
                branchId: null,
                readOnly: false));
        scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(TenantConnectionString);

        Assert.IsType<LeadService>(scope.ServiceProvider.GetRequiredService<ILeadService>());
        Assert.IsType<PipelineConfigService>(scope.ServiceProvider.GetRequiredService<IPipelineConfigService>());
        Assert.IsType<LeadScoringRulesService>(scope.ServiceProvider.GetRequiredService<ILeadScoringRulesService>());
        Assert.IsType<InteractionService>(scope.ServiceProvider.GetRequiredService<IInteractionService>());
        Assert.IsType<ServiceCaseService>(scope.ServiceProvider.GetRequiredService<IServiceCaseService>());
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static HttpClient HttpReturning<T>(ServiceResult<T> result, CapturedRequest sent)
    {
        var json = JsonSerializer.Serialize(ServiceResultEnvelope<T>.From(result), ApiJson.Options);
        return new HttpClient(new StubHandler(async request =>
        {
            sent.Method = request.Method;
            sent.Path = request.RequestUri?.AbsolutePath;
            sent.PathAndQuery = request.RequestUri?.PathAndQuery;
            sent.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
    }

    private static AuthClient EmptyAuth() =>
        new(new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)))));

    private static ClaimsPrincipal Principal(
        Guid userId, Guid tenantId, Tier tier, string role, string username) =>
        new(new ClaimsIdentity(
        [
            new Claim(TenantRequestIdentity.SubjectClaim, userId.ToString()),
            new Claim(TenantRequestIdentity.NameClaim, username),
            new Claim(TenantRequestIdentity.RoleClaim, role),
            new Claim(TenantRequestIdentity.TenantIdClaim, tenantId.ToString()),
            new Claim(TenantRequestIdentity.TierClaim, tier.ToString())
        ], "Bearer", TenantRequestIdentity.NameClaim, TenantRequestIdentity.RoleClaim));

    private sealed class CapturedRequest
    {
        public HttpMethod? Method { get; set; }
        public string? Path { get; set; }
        public string? PathAndQuery { get; set; }
        public string? Body { get; set; }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }

    private sealed class StubCurrentUser(string role, Tier tier) : ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid();
        public string UserName => "user.test";
        public Guid? TenantId => Guid.NewGuid();
        public Guid? BranchId => null;
        public string Role => role;
        public Tier? Tier => tier;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class ThrowingLeadService : ILeadService
    {
        public Task<ServiceResult<LeadDto>> AttachContactToParcelAsync(AttachLeadRequest request) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<LeadDto>>> ListByParcelAsync(Guid parcelId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<ContactLeadCardDto>>> ListByContactAsync(Guid contactId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<LeadListItem>>> ListAsync(LeadStage? stage, string? search) => throw new NotImplementedException();
        public Task<ServiceResult<LeadFileDto>> GetFileAsync(Guid leadId) => throw new NotImplementedException();
        public Task<ServiceResult<Guid>> AddLeadForContactAsync(Guid contactId, Guid parcelId, string? note = null, Guid? assignToStaffId = null) => throw new NotImplementedException();
        public Task<ServiceResult<Guid>> SwitchLotAsync(Guid leadId, Guid newParcelId, string? reason = null) => throw new NotImplementedException();
        public Task<ServiceResult<PipelineBoardDto>> GetPipelineBoardAsync(PipelineFilter filter) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid leadId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<TimelineItemDto>>> GetLeadTimelineAsync(Guid leadId) => throw new NotImplementedException();
        public Task<ServiceResult<bool>> SetAppointmentAsync(Guid leadId, DateTime? localDateTime) => throw new NotImplementedException();
        public Task<ServiceResult<bool>> ReassignLeadAsync(Guid leadId, Guid toStaffId, string? note = null) => throw new NotImplementedException();
        public Task<ServiceResult<bool>> ReassignContactAsync(Guid contactId, Guid toStaffId, bool includeOpenLeads) => throw new NotImplementedException();
        public Task<ServiceResult<ReassignmentSummary>> ReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId) => throw new NotImplementedException();
        public Task<ServiceResult<ReassignmentSummary>> PreviewReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId) => throw new NotImplementedException();
        public Task<ServiceResult<LeadDto>> MoveStageAsync(MoveStageRequest request) => throw new NotImplementedException();
    }
}
