using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.api.Controllers.Shared.BusinessIntelligence;
using WayPlot.api.Controllers.Shared.Campaigns;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;
using WayPlot.Api.Actions;
using WayPlot.Api.Auth;
using WayPlot.Api.BusinessIntelligence;
using WayPlot.Api.Campaigns;
using WayPlot.api.Controllers.Shared.Actions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// Phase 2d contracts: JWT role refusal on BusinessIntelligence, Actions and Campaigns controllers,
/// API client routes and enum-as-text serialization, and request-scoped API DI (including per-request
/// BI queries without TenantSession).
/// </summary>
public sealed class BusinessIntelligenceActionsCampaignsApiTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private const string TenantConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantB;Trusted_Connection=True";

    // ---- Controller role refusal tests ---------------------------------------------------------

    [Theory]
    // BusinessIntelligenceController
    [InlineData(typeof(BusinessIntelligenceController), nameof(BusinessIntelligenceController.LoadAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(BusinessIntelligenceController), nameof(BusinessIntelligenceController.LoadAsync), Roles.BranchManager, true)]
    [InlineData(typeof(BusinessIntelligenceController), nameof(BusinessIntelligenceController.LoadAsync), Roles.Agent, true)]
    [InlineData(typeof(BusinessIntelligenceController), nameof(BusinessIntelligenceController.LoadAsync), Roles.TenantAdmin, true)]
    // ActionsController
    [InlineData(typeof(ActionsController), nameof(ActionsController.LoadInboxAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.LoadInboxAsync), Roles.BranchManager, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.LoadInboxAsync), Roles.Agent, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.LoadInboxAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.DismissAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.DismissAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.DismissAsync), Roles.Agent, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.DismissAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.RestoreAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.RestoreAsync), Roles.Agent, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.GetRulesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.GetRulesAsync), Roles.BranchManager, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.SaveRulesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.SaveRulesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.SaveRulesAsync), Roles.Agent, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.SaveRulesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.PreparePaymentReminderAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.PreparePaymentReminderAsync), Roles.Agent, true)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.MarkPaymentReminderTextedAsync), Roles.BranchManager, false)]
    [InlineData(typeof(ActionsController), nameof(ActionsController.MarkPaymentReminderTextedAsync), Roles.TenantAdmin, false)]
    // CampaignsController
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadAsync), Roles.BranchManager, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.GetAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.GetAsync), Roles.BranchManager, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.SaveCampaignAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.SaveCampaignAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.PreviewAudienceAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.PreviewAudienceAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.SubmitAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.SubmitAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ApproveAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ApproveAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ApproveAsync), Roles.Agent, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ApproveAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.RejectAsync), Roles.Agent, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.RejectAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.RejectAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ExportAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ExportAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.MarkSentAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.MarkSentAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.CancelAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.CancelAsync), Roles.TenantAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ArchiveAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.ArchiveAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadMessagesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadMessagesAsync), Roles.BranchManager, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadContactMessagesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadContactMessagesAsync), Roles.Agent, true)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadParcelCampaignsAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CampaignsController), nameof(CampaignsController.LoadParcelCampaignsAsync), Roles.Agent, true)]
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

    // ---- API client contract tests -------------------------------------------------------------

    [Fact]
    public async Task ApiBusinessIntelligenceService_serializes_period_as_text_and_tracks_personal_scope()
    {
        var sent = new CapturedRequest();
        var snapshot = new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null),
            "Last 30 days",
            [], [], [], [], []);
        var agentClient = new ApiBusinessIntelligenceService(
            HttpReturning(ServiceResult<BiSnapshot>.Success(snapshot), sent),
            EmptyAuth(),
            new StubCurrentUser(Roles.Agent, Tier.B));

        Assert.True(agentClient.IsPersonalScope);
        var loaded = await agentClient.LoadAsync(new BiFilter(BiPeriod.Last30Days, null));
        Assert.True(loaded.Ok);
        Assert.Equal(BiPeriod.Last30Days, loaded.Value!.Filter.Period);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/v1/business-intelligence/load", sent.Path);
        Assert.Contains("\"Last30Days\"", sent.Body);

        var adminClient = new ApiBusinessIntelligenceService(
            HttpReturning(ServiceResult<BiSnapshot>.Success(snapshot), new CapturedRequest()),
            EmptyAuth(),
            new StubCurrentUser(Roles.TenantAdmin, Tier.B));
        Assert.False(adminClient.IsPersonalScope);
    }

    [Fact]
    public async Task ApiActions_clients_map_inbox_rules_and_payment_reminder_routes()
    {
        var adminUser = new StubCurrentUser(Roles.TenantAdmin, Tier.B);
        var access = new TenantAccessPolicy(adminUser);
        var features = new TenantFeatures(adminUser);

        var inboxSent = new CapturedRequest();
        var inboxData = new ActionInbox([], ActionRules.Default, "0 reminders");
        var inboxClient = new ApiActionInboxService(
            HttpReturning(ServiceResult<ActionInbox>.Success(inboxData, "0 reminders"), inboxSent),
            EmptyAuth(),
            access);
        Assert.True(inboxClient.DismissPermission().Ok);
        var loaded = await inboxClient.LoadAsync();
        Assert.True(loaded.Ok);
        Assert.Equal(HttpMethod.Get, inboxSent.Method);
        Assert.Equal("/api/v1/actions/inbox", inboxSent.Path);

        var dismissSent = new CapturedRequest();
        var dismissClient = new ApiActionInboxService(
            HttpReturning(ServiceResult<bool>.Success(true, "Dismissed."), dismissSent),
            EmptyAuth(),
            access);
        await dismissClient.DismissAsync("sig-123");
        Assert.Equal(HttpMethod.Post, dismissSent.Method);
        Assert.Equal("/api/v1/actions/inbox/dismiss", dismissSent.Path);
        Assert.Contains("sig-123", dismissSent.Body);

        var rulesSent = new CapturedRequest();
        var rulesSnapshot = new ActionRulesSnapshot(ActionRules.Default, 2, DateTime.UtcNow, "admin.b");
        var rulesClient = new ApiActionRulesService(
            HttpReturning(ServiceResult<ActionRulesSnapshot>.Success(rulesSnapshot, "Saved."), rulesSent),
            EmptyAuth(),
            adminUser,
            features);
        Assert.True(rulesClient.CanEdit);
        Assert.Null(rulesClient.EditUnavailableReason);
        await rulesClient.SaveAsync(new ActionRulesRequest(5, 7, 7, 1));
        Assert.Equal(HttpMethod.Put, rulesSent.Method);
        Assert.Equal("/api/v1/actions/rules", rulesSent.Path);

        var agentRulesClient = new ApiActionRulesService(
            HttpReturning(ServiceResult<ActionRulesSnapshot>.Success(rulesSnapshot), new CapturedRequest()),
            EmptyAuth(),
            new StubCurrentUser(Roles.Agent, Tier.B),
            new TenantFeatures(Tier.B));
        Assert.False(agentRulesClient.CanEdit);
        Assert.Equal(ActionRulesService.NotTenantAdminMessage, agentRulesClient.EditUnavailableReason);

        var messageSent = new CapturedRequest();
        var reminder = new PaymentReminderText(Guid.NewGuid(), Guid.NewGuid(), "09171234567", "Hi Ana");
        // Preparing a reminder is Agent work, so the client asks as an Agent.
        var agentAccess = new TenantAccessPolicy(new StubCurrentUser(Roles.Agent, Tier.B));
        var messageClient = new ApiMessageService(
            HttpReturning(ServiceResult<PaymentReminderText>.Success(reminder, "Ready."), messageSent),
            EmptyAuth(),
            agentAccess,
            features);
        Assert.True(messageClient.TextPermission().Ok);
        var adminMessageClient = new ApiMessageService(
            HttpReturning(ServiceResult<PaymentReminderText>.Success(reminder, "Ready."), new CapturedRequest()),
            EmptyAuth(),
            access,
            features);
        Assert.False(adminMessageClient.TextPermission().Ok);
        var prepared = await messageClient.PreparePaymentReminderAsync("pay-sig");
        Assert.True(prepared.Ok);
        Assert.Equal(HttpMethod.Post, messageSent.Method);
        Assert.Equal("/api/v1/actions/payment-reminders/prepare", messageSent.Path);
    }

    [Fact]
    public async Task ApiCampaignService_serializes_enums_as_text_and_maps_routes()
    {
        var campaignId = Guid.NewGuid();
        var adminUser = new StubCurrentUser(Roles.TenantAdmin, Tier.B);
        var access = new TenantAccessPolicy(adminUser);
        var features = new TenantFeatures(adminUser);

        var draftSent = new CapturedRequest();
        var detail = new CampaignDetail(
            campaignId, "Summer Promo", null, "5% off", DateTime.UtcNow, DateTime.UtcNow.AddDays(10),
            CampaignChannel.Sms, null, "Limited offer!", new CampaignAudienceFilter([LeadTemperature.Hot]),
            CampaignStatus.Draft, null, 0, 1, ["5% off"]);
        // Drafting is Agent work and review is Tenant Admin work, so the two answers come from two users.
        var agentAccess = new TenantAccessPolicy(new StubCurrentUser(Roles.Agent, Tier.B));
        var draftClient = new ApiCampaignService(
            HttpReturning(ServiceResult<CampaignDetail>.Success(detail, "Saved."), draftSent),
            EmptyAuth(),
            agentAccess,
            features);
        Assert.True(draftClient.CanWrite);
        Assert.False(draftClient.CanReview);
        var adminDraftClient = new ApiCampaignService(
            HttpReturning(ServiceResult<CampaignDetail>.Success(detail, "Saved."), new CapturedRequest()),
            EmptyAuth(),
            access,
            features);
        Assert.False(adminDraftClient.CanWrite);
        Assert.True(adminDraftClient.CanReview);
        var saved = await draftClient.SaveCampaignAsync(new CampaignDraft(
            null, "Summer Promo", null, "5% off", DateTime.UtcNow, DateTime.UtcNow.AddDays(10),
            CampaignChannel.Sms, null, "Limited offer!", new CampaignAudienceFilter([LeadTemperature.Hot])));
        Assert.True(saved.Ok);
        Assert.Equal(HttpMethod.Post, draftSent.Method);
        // One save path: the editor's draft, promotions and audience travel in a single request.
        Assert.Equal("/api/v1/campaigns/save", draftSent.Path);
        Assert.Contains("\"Sms\"", draftSent.Body);
        Assert.Contains("\"Hot\"", draftSent.Body);

        var listSent = new CapturedRequest();
        var listClient = new ApiCampaignService(
            HttpReturning(ServiceResult<IReadOnlyList<CampaignListItem>>.Success([]), listSent),
            EmptyAuth(),
            access,
            features);
        await listClient.LoadAsync(deletedOnly: true);
        Assert.Equal("/api/v1/campaigns?archivedOnly=true", listSent.PathAndQuery);

        var rejectSent = new CapturedRequest();
        var rejectClient = new ApiCampaignService(
            HttpReturning(ServiceResult<bool>.Success(true, "Rejected."), rejectSent),
            EmptyAuth(),
            access,
            features);
        await rejectClient.RejectAsync(campaignId, 2, "Clarify terms");
        Assert.Equal($"/api/v1/campaigns/{campaignId}/reject", rejectSent.Path);
        Assert.Contains("Clarify terms", rejectSent.Body);

        var forbiddenClient = new ApiCampaignService(
            new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))))
            {
                BaseAddress = new Uri("http://127.0.0.1:5039/")
            },
            EmptyAuth(),
            access,
            features);
        var forbidden = await forbiddenClient.ApproveAsync(campaignId, 2);
        Assert.False(forbidden.Ok);
        Assert.Equal("You do not have permission to do that.", forbidden.Message);
    }

    [Fact]
    public async Task Scoped_api_graph_resolves_all_phase_2d_services_per_request()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
            .Apply(TenantRequestIdentity.FromClaims(
                Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.B, Roles.TenantAdmin, "admin.b"),
                branchId: null,
                readOnly: false));
        scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(TenantConnectionString);

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IBusinessIntelligenceQueries>());
        Assert.IsType<BusinessIntelligenceService>(scope.ServiceProvider.GetRequiredService<IBusinessIntelligenceService>());
        Assert.IsType<ActionInboxService>(scope.ServiceProvider.GetRequiredService<IActionInboxService>());
        Assert.IsType<ActionRulesService>(scope.ServiceProvider.GetRequiredService<IActionRulesService>());
        Assert.IsType<MessageService>(scope.ServiceProvider.GetRequiredService<IMessageService>());
        Assert.IsType<CampaignService>(scope.ServiceProvider.GetRequiredService<ICampaignService>());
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
}
