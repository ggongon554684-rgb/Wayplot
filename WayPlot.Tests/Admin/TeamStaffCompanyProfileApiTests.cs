using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;
using WayPlot.Api.Admin;
using WayPlot.Api.Auth;
using WayPlot.api.Controllers.Shared.Admin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Presenters.Admin.Admin;

namespace WayPlot.Tests.Admin;

/// <summary>
/// Phase 2c contracts: JWT role refusal on Staff and CompanyProfile controllers, API client routes
/// and payloads, Team/AdminReview interface wiring, and request-scoped API DI.
/// </summary>
public sealed class TeamStaffCompanyProfileApiTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private const string TenantConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantA;Trusted_Connection=True";

    // ---- Controller role refusal tests ---------------------------------------------------------

    [Theory]
    // StaffController
    [InlineData(typeof(StaffController), nameof(StaffController.ListStaffAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListStaffAsync), Roles.Agent, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListStaffAsync), Roles.BranchManager, true)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListStaffAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListBranchesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListBranchesAsync), Roles.Agent, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListBranchesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ListBranchesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(StaffController), nameof(StaffController.DeactivateAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.DeactivateAsync), Roles.Agent, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.DeactivateAsync), Roles.BranchManager, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.DeactivateAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(StaffController), nameof(StaffController.ReactivateAsync), Roles.BranchManager, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ReactivateAsync), Roles.Agent, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ReactivateAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(StaffController), nameof(StaffController.ChangeBranchAsync), Roles.BranchManager, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ChangeBranchAsync), Roles.Agent, false)]
    [InlineData(typeof(StaffController), nameof(StaffController.ChangeBranchAsync), Roles.TenantAdmin, true)]
    // CompanyProfileController
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.GetAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.GetAsync), Roles.Agent, true)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.GetAsync), Roles.BranchManager, true)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.GetAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.SaveAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.SaveAsync), Roles.Agent, false)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.SaveAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CompanyProfileController), nameof(CompanyProfileController.SaveAsync), Roles.TenantAdmin, true)]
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

        var principal = Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.C, role, "user.test");
        var result = await authService.AuthorizeAsync(principal, null, policy!);

        Assert.Equal(expectedAllowed, result.Succeeded);
    }

    // ---- API client contract tests -------------------------------------------------------------

    [Fact]
    public async Task ApiStaffService_maps_routes_versions_and_forbidden_responses()
    {
        var staffId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var listSent = new CapturedRequest();
        var member = new StaffListItem(staffId, "ana.b", "Ana Santos", Roles.Agent, null, true, 2, 3, 1, 4);
        var listClient = new ApiStaffService(
            HttpReturning(ServiceResult<IReadOnlyList<StaffListItem>>.Success([member]), listSent),
            EmptyAuth());
        var listed = await listClient.ListStaffAsync();
        Assert.True(listed.Ok);
        Assert.Single(listed.Value!);
        Assert.Equal(HttpMethod.Get, listSent.Method);
        Assert.Equal("/api/v1/staff", listSent.Path);

        var deactivateSent = new CapturedRequest();
        var deactivateClient = new ApiStaffService(
            HttpReturning(ServiceResult<bool>.Success(true, "Staff account deactivated."), deactivateSent),
            EmptyAuth());
        var deactivated = await deactivateClient.DeactivateAsync(staffId, 4);
        Assert.True(deactivated.Ok);
        Assert.Equal(HttpMethod.Post, deactivateSent.Method);
        Assert.Equal($"/api/v1/staff/{staffId}/deactivate", deactivateSent.Path);
        Assert.Contains("\"expectedVersion\":4", deactivateSent.Body);

        var branchSent = new CapturedRequest();
        var branchClient = new ApiStaffService(
            HttpReturning(ServiceResult<bool>.Success(true, "Staff branch changed."), branchSent),
            EmptyAuth());
        var changed = await branchClient.ChangeBranchAsync(staffId, branchId, 5);
        Assert.True(changed.Ok);
        Assert.Equal(HttpMethod.Put, branchSent.Method);
        Assert.Equal($"/api/v1/staff/{staffId}/branch", branchSent.Path);
        Assert.Contains(branchId.ToString(), branchSent.Body);
        Assert.Contains("\"expectedVersion\":5", branchSent.Body);

        var forbiddenClient = new ApiStaffService(
            new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))))
            {
                BaseAddress = new Uri("http://127.0.0.1:5039/")
            },
            EmptyAuth());
        var forbidden = await forbiddenClient.ListBranchesAsync();
        Assert.False(forbidden.Ok);
        Assert.Equal("You do not have permission to do that.", forbidden.Message);
    }

    [Fact]
    public async Task ApiCompanyProfileService_maps_get_and_put_routes()
    {
        var version = new CompanyProfileVersion(
            2, DateTime.UtcNow, "admin.b", "WayPlot Realty", "0917-123-4567", "hello@wayplot.test", "Makati City");
        var snapshot = new CompanyProfileSnapshot(version);

        var getSent = new CapturedRequest();
        var getClient = new ApiCompanyProfileService(
            HttpReturning(ServiceResult<CompanyProfileSnapshot>.Success(snapshot), getSent),
            EmptyAuth());
        var loaded = await getClient.GetAsync();
        Assert.True(loaded.Ok);
        Assert.Equal("WayPlot Realty", loaded.Value!.Current!.Name);
        Assert.Equal(HttpMethod.Get, getSent.Method);
        Assert.Equal("/api/v1/company-profile", getSent.Path);

        var putSent = new CapturedRequest();
        var putClient = new ApiCompanyProfileService(
            HttpReturning(ServiceResult<CompanyProfileSnapshot>.Success(snapshot, "Company profile saved as version 2."), putSent),
            EmptyAuth());
        var saved = await putClient.SaveAsync(new CompanyProfileRequest(
            "WayPlot Realty", "0917-123-4567", "hello@wayplot.test", "Makati City", 1));
        Assert.True(saved.Ok);
        Assert.Equal(HttpMethod.Put, putSent.Method);
        Assert.Equal("/api/v1/company-profile", putSent.Path);
        Assert.Contains("\"expectedVersion\":1", putSent.Body);
    }

    [Fact]
    public void Team_and_AdminReview_presenters_depend_only_on_service_interfaces()
    {
        var teamParams = typeof(TeamAdminPresenter).GetConstructors().Single().GetParameters()
            .Select(p => p.ParameterType).ToArray();
        Assert.Contains(typeof(IStaffService), teamParams);
        Assert.Contains(typeof(ILeadService), teamParams);
        Assert.Contains(typeof(IContactService), teamParams);
        Assert.Contains(typeof(IParcelService), teamParams);
        Assert.Contains(typeof(ICompanyProfileService), teamParams);

        var reviewParams = typeof(AdminReviewPresenter).GetConstructors().Single().GetParameters()
            .Select(p => p.ParameterType).ToArray();
        Assert.Contains(typeof(IStaffService), reviewParams);
        Assert.Contains(typeof(IServiceCaseService), reviewParams);
        Assert.DoesNotContain(typeof(StaffService), reviewParams);
    }

    [Fact]
    public async Task Scoped_api_graph_resolves_all_phase_2c_services_per_request()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
            .Apply(TenantRequestIdentity.FromClaims(
                Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.C, Roles.TenantAdmin, "admin.c"),
                branchId: null,
                readOnly: false));
        scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(TenantConnectionString);

        Assert.IsType<StaffService>(scope.ServiceProvider.GetRequiredService<IStaffService>());
        Assert.IsType<CompanyProfileService>(scope.ServiceProvider.GetRequiredService<ICompanyProfileService>());
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static HttpClient HttpReturning<T>(ServiceResult<T> result, CapturedRequest sent)
    {
        var json = JsonSerializer.Serialize(ServiceResultEnvelope<T>.From(result), ApiJson.Options);
        return new HttpClient(new StubHandler(async request =>
        {
            sent.Method = request.Method;
            sent.Path = request.RequestUri?.AbsolutePath;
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
        public string? Body { get; set; }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }
}
